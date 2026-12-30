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
    }

    val voice = Voice()
    private var dictation: Dictation? = null
    private var writer: Writer? = null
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
            if (free || ui.hasField) fieldLost = 0 else if (fieldLost == 0L) fieldLost = now
            if (pause > 0 && any && now - lastText > pause || now - lastText > settings.silence * 1000 || (fieldLost != 0L && now - fieldLost > 400)) stop()
            else main.postDelayed(this, 200)
        }
    }

    override fun text(final: String, partial: String) {
        lastText = SystemClock.elapsedRealtime()
        any = true
        writer?.show(final, partial)
    }

    override fun sound(x: FloatArray) = voice.hear(x)

    override fun done(final: String, error: Throwable?) {
        val rest = writer?.finish(final).orEmpty()
        val text = LiveText.plain(final)
        val other = writer as? Translating
        if (settings.history && text.isNotEmpty()) History.add(c, text, other?.text.orEmpty())
        main.post {
            dictation = null
            writer = null
            current = null
            hush.stop()
            main.postDelayed(release, 5 * 60_000)
            if (error != null) Log.e(TAG, "dictation", error)
            if (rest.isNotEmpty()) c.getSystemService(ClipboardManager::class.java).setPrimaryClip(ClipData.newPlainText("", rest))
            ui.state(State.Idle)
            when {
                error != null -> ui.say(tr("یه مشکلی پیش اومد. دوباره امتحان کن.", "Something went wrong. Try again."))
                other?.failed == true -> ui.say(tr("نتونستم ترجمه کنم. حرف خودت رو کپی کردم.", "I could not translate it. Your own words are copied."))
                rest.isNotEmpty() && other != null && free -> ui.say(tr("ترجمه کپی شد، هر جا خواستی بچسبون.", "The translation is copied: paste it where you like."))
                rest.isNotEmpty() && free -> ui.say(tr("متن کپی شد، هر جا خواستی بچسبون.", "The text is copied: paste it where you like."))
                rest.isNotEmpty() -> ui.say(tr("جای نوشتن بسته شد. بقیهٔ متن رو کپی کردم، هر جا خواستی بچسبون.", "The text field was closed. The rest is copied: paste it where you like."))
                final.isEmpty() && (free || ui.hasField) -> ui.say(tr("چیزی نشنیدم. دوباره بزن.", "I heard nothing. Tap again."))
            }
        }
    }

    companion object {
        private const val TAG = "Minevisam"
        val main = Handler(Looper.getMainLooper())
        /** There is one microphone and one model: one recording at a time in the whole app. */
        @Volatile var current: Any? = null
        /** The model takes over 100 MB of memory: give it back when dictation has not been used for a while. */
        val release = Runnable { if (current == null) Engine.release() }
    }
}
