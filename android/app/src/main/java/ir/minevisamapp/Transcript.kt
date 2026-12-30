package ir.minevisamapp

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
        /** Words that may be wrong, for the reader to look at; see [check]. */
        var doubts = listOf<Doubt>()
            internal set
        /** How much of the file is read for the second time, to find them; -1: it is not. */
        var checking = -1f
            internal set
        var checked = false
            internal set
        /** It was read to its end for the second time; without [doubts] there is nothing to look at. */
        var compared = false
            internal set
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
    /** Files are read for the second time. The microphone and other files go first. */
    val checking get() = items.any { it.checking >= 0 }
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
        leave()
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
        val speech = Settings(c).fileSpeech()
        items = items + files.map { Item(name(c, it), it, speech) }
        next()
        return true
    }

    private fun name(c: Context, f: Uri): String = runCatching {
        c.contentResolver.query(f, arrayOf(OpenableColumns.DISPLAY_NAME), null, null, null)?.use { if (it.moveToFirst()) it.getString(0) else null }
    }.getOrNull() ?: f.lastPathSegment?.substringAfterLast('/') ?: tr("فایل", "File")

    /** How many files are read at the same time. Two are done sooner than one after the other; a third only makes the phone warm. */
    private fun atOnce(c: Context): Int {
        return if (hot(c) || Engine.slow || Runtime.getRuntime().availableProcessors() < 6 || Engine.small(c)) 1 else 2
    }

    private fun hot(c: Context) = Build.VERSION.SDK_INT >= 29 && c.getSystemService(PowerManager::class.java).currentThermalStatus >= PowerManager.THERMAL_STATUS_MODERATE

    private fun next() {
        val c = app!!
        val room = atOnce(c) - items.count { it.step == Step.Working || it.step == Step.Stopping }
        for (i in items.filter { it.step == Step.Waiting }.take(maxOf(room, 0))) {
            i.step = Step.Working
            thread(name = "file") { read(c, i) }
        }
        tell()
    }

    /** The text of a file, also of one that was not read to its end. [told]: how far it is, and the text if it has changed. */
    private fun hear(c: Context, file: Uri, speech: Speech, stop: () -> Boolean, told: (Float, String?) -> Unit): Pair<String, Throwable?> {
        val text = StringBuilder()
        var error: Throwable? = null
        var session = 0L
        fun give(json: String, at: Float) {
            val u = Update(json)
            text.setLength(text.length - u.back)
            text.append(u.commit)
            told(at, if (u.changed) text.toString() else null)
        }
        try {
            val f = c.contentResolver.openFileDescriptor(file, "r") ?: throw java.io.IOException("not open")
            f.use {
                session = Engine.session(c, speech)
                Sound.read(c, it, stop) { x, at -> give(Engine.push(session, x, x.size), at) }
            }
            give(Engine.finish(session), 1f)
        } catch (e: Throwable) {
            Log.w("Minevisam", "file", e)
            error = e
        } finally {
            if (session != 0L) Engine.end(session)
        }
        return text.toString() to error
    }

    private fun read(c: Context, i: Item) {
        Process.setThreadPriority(5) // what the user does on the phone goes first
        val (text, error) = hear(c, i.file!!, i.speech!!, { i.stop }) { at, t -> main.post { if (!i.done) { i.progress = at; if (t != null) i.final = t; tell() } } }
        done(i, text, error)
    }

    // ---- doubtful words

    /** Goes up when nobody wants the second readings any more. */
    @Volatile private var round = 0
    private var checker = false

    private fun fits(i: Item) = i.done && !i.checked && i.checking < 0 && i.speech?.language == "fa" && i.message.isEmpty() && i.final.isNotBlank()

    /** Reads the files that are done once more, with the other model. Where the two do not agree, one of them is wrong. False: there is nothing to do. */
    fun check(c: Context): Boolean {
        app = c.applicationContext
        for (i in items) if (fits(i)) i.checking = 0f
        look()
        tell()
        return checking
    }

    /** No colours, and no work for them. */
    fun unmark() {
        leave()
        for (i in items) { i.doubts = emptyList(); i.checked = false; i.compared = false }
        tell()
        if (!busy) over()
    }

    private fun leave() {
        round++
        checker = false
        for (i in items) if (i.checking >= 0) { i.checking = -1f; i.checked = false }
    }

    private fun look() {
        if (busy || checker) return
        val i = items.firstOrNull { it.checking >= 0 } ?: return
        val c = app!!
        // the texts are complete without it
        if (hot(c) || Engine.small(c)) return leave()
        checker = true
        i.checked = true
        val mine = round
        val shown = i.text
        thread(name = "check") {
            Process.setThreadPriority(Process.THREAD_PRIORITY_BACKGROUND)
            val (text, error) = hear(c, i.file!!, i.speech!!.copy(model = "en-fa"), {
                while (Talk.current != null && round == mine) Thread.sleep(200)
                round != mine
            }) { at, _ -> main.post { if (round == mine) { i.checking = at; tell() } } }
            val found = if (error != null || round != mine) null else runCatching { Engine.compare(shown, LiveText.plain(text)) }.onFailure { Log.w("Minevisam", "compare", it) }.getOrNull()
            main.post {
                if (round != mine) return@post
                checker = false
                i.checking = -1f
                // the places count in the text as it is read
                if (found != null && i.text == shown) { i.final = shown; i.doubts = found; i.compared = true }
                look()
                tell()
                if (!busy && !checking) { Talk.main.postDelayed(Talk.release, 5 * 60_000); over() }
            }
        }
    }

    /** The reader has decided what stands there. Gives the way back. */
    fun settle(c: Context, i: Item, d: Doubt, word: String): () -> Unit {
        val old = i.text
        val doubts = i.doubts
        val translated = i.translated
        val (new, left) = Doubt.settle(old, doubts, d, word)
        i.final = new
        i.doubts = left
        if (new != old) {
            translated?.cancel()
            i.translated = null
            History.corrected(c, old, new)
        }
        tell()
        return {
            // not over a later decision
            if (i.text == new && i.doubts == left) {
                i.final = old
                i.doubts = doubts
                if (new != old) {
                    i.translated?.cancel()
                    i.translated = translated?.takeIf { it.done }
                    History.corrected(c, new, old, i.translated?.translation.orEmpty())
                }
                tell()
            }
        }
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

    fun stopAll() {
        leave()
        for (i in items.sortedBy { it.step }) stop(i)
        tell()
        if (!busy) over()
    }

    /** Away with the texts. */
    fun clear() {
        if (busy) return
        leave()
        for (i in items) i.translated?.cancel()
        items = listOf(); message = ""
        tell()
        over()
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
        if (fits(i) && app?.let { Settings(it).doubts } == true) i.checking = 0f
        if (items.any { !it.done }) return next()
        // a recording with nothing in it is no text to keep; the page says why
        if (i.file == null && i.final.isBlank()) { items = items - i; message = why }
        dictation = null
        voice.stop()
        Talk.current = null
        Talk.main.postDelayed(Talk.release, 5 * 60_000)
        state = State.Idle
        look()
        tell()
        if (!checking) over()
    }

    private val NOT get() = tr("این یکی رو ننوشتم.", "Not written down.")
}
