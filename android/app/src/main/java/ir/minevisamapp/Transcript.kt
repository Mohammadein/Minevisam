package ir.minevisamapp

import android.app.ActivityManager
import android.content.Context
import android.media.AudioRecord
import android.net.Uri
import android.os.Build
import android.os.Handler
import android.os.Looper
import android.os.PowerManager
import android.os.Process
import android.os.SystemClock
import android.provider.OpenableColumns
import android.util.Log
import java.util.concurrent.CopyOnWriteArraySet
import kotlin.concurrent.thread

/** The text of files, several at the same time, or of what the phone plays. Goes on while other apps are in front; [TranscriptService] keeps it alive. */
object Transcript : Dictation.Listener {
    enum class State { Idle, Device, Files }
    enum class Step { Waiting, Working, Stopping, Done }

    /** One file; or, without one, what the phone plays. */
    class Item(val name: String, internal val file: Uri? = null, internal val speech: Speech? = null) {
        val id = ++last
        var step = Step.Waiting
            internal set
        /** How much of the file is read; -1: not known. */
        var progress = -1f
            internal set
        var final = ""
            internal set
        var partial = ""
            internal set
        /** Why it has no text, or not all of it. */
        var message = ""
            internal set
        var translated: Translated? = null
        @Volatile internal var stop = false
        val done get() = step == Step.Done
        val text get() = LiveText.plain(final)

        private companion object { var last = 0 }
    }

    // all of it on the main thread
    var state = State.Idle
        internal set
    var items = listOf<Item>()
        internal set
    /** What is wrong with all of it. */
    var message = ""
        internal set
    val voice = Voice()
    val changed = CopyOnWriteArraySet<() -> Unit>()
    /** For the service: it is over. */
    var over: () -> Unit = {}

    val busy get() = state != State.Idle
    /** Something can be done with these already. */
    val written get() = items.filter { it.done && it.final.isNotBlank() }
    fun find(id: Int) = items.firstOrNull { it.id == id }

    private val main = Handler(Looper.getMainLooper())
    private var app: Context? = null
    private var dictation: Dictation? = null
    private var began = 0L
    private var lastText = 0L
    @Volatile private var silent = true

    internal fun tell() { for (f in changed) f() }

    /** False: the microphone or another text is in use. */
    private fun begin(c: Context, s: State): Boolean {
        if (Talk.current != null) {
            if (!busy) message = tr("اول باید نوشتن با صدا تموم بشه.", "Voice typing has to finish first.")
            tell()
            return false
        }
        Talk.main.removeCallbacks(Talk.release)
        Talk.current = this
        app = c.applicationContext
        state = s
        message = ""
        return true
    }

    fun device(c: Context, source: () -> AudioRecord): Boolean {
        if (!begin(c, State.Device)) return false
        val time = android.icu.text.SimpleDateFormat("HH:mm", Lang.locale).format(java.util.Date())
        val i = Item(tr("صدای گوشی، ", "The phone's sound, ") + time)
        i.step = Step.Working
        items = items + i
        silent = true
        began = SystemClock.elapsedRealtime()
        lastText = began
        val d = Dictation(c.applicationContext, this, Settings(c).plainStyle, source)
        voice.start()
        try {
            d.start()
        } catch (e: Exception) {
            Log.w("Minevisam", "device sound", e)
            finished(i, tr("گوشی اجازه نداد صداش رو بگیرم. دوباره امتحان کن.", "The phone did not give its sound. Try again."))
            return false
        }
        dictation = d
        main.postDelayed(watch, 1000)
        tell()
        return true
    }

    /** They join those that are there already. */
    fun files(c: Context, files: List<Uri>): Boolean {
        if (files.isEmpty() || state != State.Files && !begin(c, State.Files)) return false
        val s = Settings(c)
        val speech = s.speech(s.plainStyle + " file")
        items = items + files.map { Item(name(c, it), it, speech) }
        next()
        return true
    }

    private fun name(c: Context, f: Uri): String = runCatching {
        c.contentResolver.query(f, arrayOf(OpenableColumns.DISPLAY_NAME), null, null, null)?.use { if (it.moveToFirst()) it.getString(0) else null }
    }.getOrNull() ?: f.lastPathSegment?.substringAfterLast('/') ?: tr("فایل", "File")

    /** How many files are read at the same time. Two are done sooner than one after the other; a third only makes the phone warm. */
    private fun atOnce(c: Context): Int {
        val hot = Build.VERSION.SDK_INT >= 29 && c.getSystemService(PowerManager::class.java).currentThermalStatus >= PowerManager.THERMAL_STATUS_MODERATE
        return if (hot || Engine.slow || Runtime.getRuntime().availableProcessors() < 6 || c.getSystemService(ActivityManager::class.java).isLowRamDevice) 1 else 2
    }

    private fun next() {
        val c = app!!
        val room = atOnce(c) - items.count { it.step == Step.Working || it.step == Step.Stopping }
        for (i in items.filter { it.step == Step.Waiting }.take(maxOf(room, 0))) {
            i.step = Step.Working
            thread(name = "file") { read(c, i) }
        }
        tell()
    }

    private fun read(c: Context, i: Item) {
        Process.setThreadPriority(5) // what the user does on the phone goes first
        val text = StringBuilder()
        var error: Throwable? = null
        var session = 0L
        fun give(json: String, at: Float) {
            val u = Update(json)
            text.setLength(text.length - u.back)
            text.append(u.commit)
            val t = if (u.changed) text.toString() else null
            main.post { if (!i.done) { i.progress = at; if (t != null) i.final = t; tell() } }
        }
        try {
            val f = c.contentResolver.openFileDescriptor(i.file!!, "r") ?: throw java.io.IOException("not open")
            f.use {
                session = Engine.session(c, i.speech!!)
                Sound.read(c, it, { i.stop }) { x, at -> give(Engine.push(session, x, x.size), at) }
            }
            give(Engine.finish(session), 1f)
        } catch (e: Throwable) {
            Log.w("Minevisam", "file", e)
            error = e
        } finally {
            if (session != 0L) Engine.end(session)
        }
        done(i, text.toString(), error)
    }

    /** It could not even begin. */
    fun failed(why: String) {
        if (busy) return
        message = why
        tell()
    }

    /** What is there so far stays. */
    fun stop(i: Item) {
        when (i.step) {
            Step.Waiting -> { i.step = Step.Done; i.message = NOT }
            Step.Working -> {
                i.step = Step.Stopping
                i.stop = true
                if (i.file == null) { voice.stop(); dictation?.stop() }
            }
            else -> return
        }
        tell()
    }

    fun stopAll() { for (i in items.sortedBy { it.step }) stop(i) }

    /** Away with the texts. */
    fun clear() {
        if (busy) return
        for (i in items) i.translated?.cancel()
        items = listOf(); message = ""
        tell()
    }

    private val watch = object : Runnable {
        override fun run() {
            val i = items.lastOrNull()
            if (state != State.Device || i?.step != Step.Working) return
            val now = SystemClock.elapsedRealtime()
            val hint = if (silent && now - began > 12_000) tr("هنوز صدایی نیومده. یه چیزی پخش کن؛ اگه داره پخش می‌شه، اون برنامه نمی‌ذاره صداش رو بگیرم.",
                "No sound yet. Play something; if it is playing, that app does not let its sound be taken.") else ""
            if (hint != i.message) { i.message = hint; tell() }
            // forgotten
            if (now - lastText > 5 * 60_000) stop(i) else main.postDelayed(this, 1000)
        }
    }

    override fun text(final: String, partial: String) {
        main.post {
            val i = items.last()
            i.final = final; i.partial = partial
            lastText = SystemClock.elapsedRealtime()
            tell()
        }
    }

    override fun sound(x: FloatArray) {
        if (silent && x.any { it != 0f }) silent = false
        voice.hear(x)
    }

    override fun done(final: String, error: Throwable?) = done(items.last(), final, error)

    private fun done(i: Item, final: String, error: Throwable?) {
        val t = LiveText.plain(final)
        app?.let { if (t.isNotEmpty() && Settings(it).history) History.add(it, t) }
        main.post {
            i.final = final
            finished(i, when {
                error is Sound.Nothing -> tr("این فایل صدا نداره.", "There is no sound in this file.")
                error != null && t.isEmpty() -> tr("نتونستم این رو بخونم. شاید این نوع فایل رو بلد نیستم.", "I could not read this. Its type may not be supported.")
                error != null -> tr("وسط کار یه مشکلی پیش اومد. متن تا همین‌جا مونده.", "Something went wrong on the way. The text so far is here.")
                i.stop && i.file != null -> if (t.isEmpty()) tr("قبل از این‌که چیزی بنویسم متوقفش کردی.", "You stopped it before anything was written.") else tr("تا همین‌جا نوشتم، بقیه‌اش نه.", "Written down to here, not the rest.")
                t.isEmpty() -> tr("حرفی نشنیدم.", "I heard no words.")
                else -> ""
            })
        }
    }

    private fun finished(i: Item, why: String) {
        i.step = Step.Done
        i.partial = ""
        i.message = why
        if (items.any { !it.done }) return next()
        // a recording with nothing in it is no text to keep; the page says why
        if (i.file == null && i.final.isBlank()) { items = items - i; message = why }
        dictation = null
        voice.stop()
        Talk.current = null
        Talk.main.postDelayed(Talk.release, 5 * 60_000)
        state = State.Idle
        tell()
        over()
    }

    private val NOT get() = tr("این یکی رو ننوشتم.", "Not written down.")
}
