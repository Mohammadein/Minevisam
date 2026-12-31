package ir.minevisamapp

import android.content.ClipData
import android.content.ClipboardManager
import android.content.Context
import android.os.Handler
import android.os.Looper
import android.os.SystemClock
import android.util.Log
import kotlin.concurrent.thread

/** From one tap to the last word, for the floating button and for the keyboard. Main thread, except where noted. */
class Talk(private val c: Context, private val ui: Ui) : Dictation.Listener {
    enum class State { Idle, Recording, Finishing }

    interface Ui {
        fun state(s: State)
        /** A short message; the state is Idle again. */
        fun say(t: String)
        /** Is there a text field to write into? */
        val hasField: Boolean
        /** Is it written in the other language? */
        val translates: Boolean get() = false
        /** Does it ask about doubtful words when all is written? */
        val asks: Boolean get() = false
        /** Shows them, as long as the text is [untouched]; [put] writes another text in the place of the first. Both on a worker thread. */
        fun ask(f: Fixes, untouched: () -> Boolean, put: (String, String) -> Boolean) {}
        /** Can it be stopped when the text field is gone? Then it goes on without one, and the text is copied at the end. */
        val waits: Boolean get() = false
    }

    val voice = Voice()
    private var dictation: Dictation? = null
    private var writer: Writer? = null
    @Volatile private var heard: Heard? = null
    private var speech: Speech? = null
    @Volatile private var lastText = 0L
    private var fieldLost = 0L
    /** Began where nothing can be written: the words are copied. */
    private var free = false
    private val settings by lazy { Settings(c) }
    private val hush by lazy { Hush(c) }

    val busy get() = dictation != null
    /** Milliseconds without a new word after which it is over, once something was said; 0: only the setting counts. */
    var pause = 0L
    private var any = false

    fun start(w: Writer) {
        if (current is Transcript) return ui.say(tr("اول باید «صدا و فایل به متن» تموم بشه.", "“Sound and files to text” has to finish first."))
        if (current != null) return
        main.removeCallbacks(release)
        val translates = ui.translates
        val d = if (translates) Dictation(c, this, settings.markedStyle) else Dictation(c, this)
        // only where it is quick, and the phone has room for both models
        val again = ui.asks && ui.hasField && !translates && settings.language == "fa" && !settings.saving && !Engine.slow && !Engine.small(c)
        heard = if (again) Heard() else null
        speech = settings.speech()
        if (settings.hush) hush.start()
        voice.start()
        try {
            d.start()
        } catch (e: Exception) {
            Log.w(TAG, "microphone", e)
            hush.stop()
            return ui.say(tr("به میکروفون دسترسی ندارم. شاید یه برنامهٔ دیگه داره ازش استفاده می‌کنه.", "The microphone is not available. Another app may be using it."))
        }
        current = this
        free = !ui.hasField
        val place = if (free) Nowhere else if (settings.live || translates || w is Practice) w else Sentences(w)
        writer = if (!translates) place else {
            val toPersian = settings.language == "en"
            thread { runCatching { Translation.of(c, "", toPersian) } } // ready before the first sentence is
            Translating(place) { Translation.of(c, it, toPersian) }
        }
        dictation = d
        lastText = SystemClock.elapsedRealtime()
        fieldLost = 0
        any = false
        ui.state(State.Recording)
        main.postDelayed(watch, 200)
    }

    fun stop() {
        val d = dictation ?: return
        voice.stop()
        ui.state(State.Finishing)
        d.stop()
    }

    /** Never leave the microphone on by mistake. */
    private val watch = object : Runnable {
        override fun run() {
            if (dictation == null) return
            val now = SystemClock.elapsedRealtime()
            if (free || ui.waits || ui.hasField) fieldLost = 0 else if (fieldLost == 0L) fieldLost = now
            if (pause > 0 && any && now - lastText > pause || now - lastText > settings.silence * 1000 || (fieldLost != 0L && now - fieldLost > 400)) stop()
            else main.postDelayed(this, 200)
        }
    }

    override fun text(final: String, partial: String) {
        lastText = SystemClock.elapsedRealtime()
        any = true
        writer?.show(final, partial)
    }

    override fun sound(x: FloatArray) {
        voice.hear(x)
        heard?.add(x)
    }

    /** Reads it once more with the other model, and asks where the two do not agree. Nothing waits for it. */
    private fun recheck(h: Heard, first: Speech, w: Writer, whole: String) = thread(name = "recheck") {
        val until = SystemClock.elapsedRealtime() + LATE
        fun over() = current != null || SystemClock.elapsedRealtime() > until
        try {
            val s = Engine.session(c, first.copy(model = if (first.model == "fa") "en-fa" else "fa", style = first.style + " file", saving = false))
            val text = StringBuilder()
            fun give(json: String) = Update(json).let { text.setLength((text.length - it.back).coerceAtLeast(0)); text.append(it.commit) }
            try {
                for (some in h.all.chunked(10)) {
                    if (over()) return@thread
                    val x = FloatArray(some.sumOf { it.size })
                    var at = 0
                    for (p in some) { p.copyInto(x, at); at += p.size }
                    give(Engine.push(s, x, x.size))
                }
                if (over()) return@thread
                give(Engine.finish(s))
            } finally {
                Engine.end(s)
            }
            val tail = w.tail
            val f = Fixes.of(whole, tail, Engine.compare(whole, LiveText.plain(text.toString()))) ?: return@thread
            if (over() || !w.untouched()) return@thread
            val before = whole.removeSuffix(tail)
            main.post {
                if (current == null && ui.hasField) ui.ask(f, { current == null && w.untouched() }) { old, new ->
                    (current == null && w.swap(new)).also { if (it) History.corrected(c, before + old, before + new) }
                }
            }
        } catch (e: Throwable) {
            Log.w(TAG, "recheck", e)
        }
    }

    override fun done(final: String, error: Throwable?) {
        val w = writer
        val rest = w?.finish(final).orEmpty()
        val text = LiveText.plain(final)
        val other = writer as? Translating
        if (settings.history && text.isNotEmpty()) History.add(c, text, other?.text.orEmpty())
        History.wrote(other?.text?.takeIf { it.isNotEmpty() && !other.failed } ?: text)
        main.post {
            val h = heard
            heard = null
            dictation = null
            writer = null
            current = null
            hush.stop()
            main.postDelayed(release, 5 * 60_000)
            if (error != null) Log.e(TAG, "dictation", error)
            // the field was closed, and what was written there perhaps went with it: all of it is copied
            val left = if (other?.failed == true) rest else if (rest.isNotEmpty() || ui.waits && !ui.hasField) other?.text ?: text else ""
            if (left.isNotEmpty()) c.getSystemService(ClipboardManager::class.java).setPrimaryClip(ClipData.newPlainText("", left))
            ui.state(State.Idle)
            if (h != null && h.whole && error == null && rest.isEmpty() && w != null && w.tail.isNotEmpty()) recheck(h, speech!!, w, text)
            when {
                error != null -> ui.say(tr("یه مشکلی پیش اومد. دوباره امتحان کن.", "Something went wrong. Try again."))
                other?.failed == true -> ui.say(tr("نتونستم ترجمه کنم. حرف خودت رو کپی کردم.", "I could not translate it. Your own words are copied."))
                left.isNotEmpty() -> ui.say(if (other != null) tr("ترجمه کپی شد", "Translation copied") else tr("متنت کپی شد", "Text copied"))
                final.isEmpty() && (free || ui.hasField) -> ui.say(tr("چیزی نشنیدم. دوباره بزن.", "I heard nothing. Tap again."))
            }
        }
    }

    companion object {
        private const val TAG = "Minevisam"
        /** After so many milliseconds nobody looks at doubtful words any more. */
        private const val LATE = 6000
        val main = Handler(Looper.getMainLooper())
        /** There is one microphone and one model: one recording at a time in the whole app. */
        @Volatile var current: Any? = null
        /** The model takes over 100 MB of memory: give it back when dictation has not been used for a while. */
        val release = Runnable { if (current == null) Engine.release() }
    }
}
