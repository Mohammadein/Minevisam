package ir.minevisamapp

import android.annotation.SuppressLint
import android.content.Context
import android.graphics.Canvas
import android.graphics.Paint
import android.os.Handler
import android.os.Looper
import android.os.SystemClock
import android.text.SpannableString
import android.text.style.ForegroundColorSpan
import android.view.View
import android.widget.TextView

/** The text that is said on the app's own pages: a hint, the words with a caret, or a short message. */
@SuppressLint("AppCompatCustomView", "ViewConstructor")
class Said(c: Context, private val hint: String) : TextView(c) {
    private val pen = Paint()
    var words = ""
        private set
    /** Words are coming: show the caret. */
    var live = false
        set(v) { field = v; if (words.isEmpty()) put(if (v) "" else hint, R.color.mut); invalidate() }
    private val messageOver = Runnable { if (!live) put(words.ifEmpty { hint }, if (words.isEmpty()) R.color.mut else R.color.fg) }

    /** Whether there is something to read here, or the caret. */
    var filled: (Boolean) -> Unit = {}

    init { textAlignment = TEXT_ALIGNMENT_TEXT_START }

    private fun put(t: CharSequence, color: Int) {
        setTextColor(context.getColor(color))
        textDirection = if (t.isNotEmpty() && t.none { it in '\u0600'..'\u06ff' }) TEXT_DIRECTION_LTR else TEXT_DIRECTION_RTL
        text = t
        filled(live || t.isNotEmpty())
    }

    /** The hint again. */
    fun clear() { words = ""; put(hint, R.color.mut) }

    fun show(final: String, partial: String) {
        words = LiveText.plain(final + partial)
        val s = SpannableString(words)
        val from = LiveText.plain(final).length.coerceAtMost(words.length)
        val c = context.getColor(R.color.fg)
        if (from < words.length) s.setSpan(ForegroundColorSpan(c and 0xFFFFFF or (0x8C shl 24)), from, words.length, 0)
        put(s, R.color.fg)
    }

    fun say(t: String) {
        put(t, R.color.mut)
        announceForAccessibility(t)
        removeCallbacks(messageOver)
        postDelayed(messageOver, 4000)
    }

    override fun onDraw(c: Canvas) {
        super.onDraw(c)
        if (!live) return
        val l = layout ?: return
        val at = l.lineCount - 1
        val rtl = l.getParagraphDirection(at) < 0
        if (calm || SystemClock.uptimeMillis() / 550 % 2 == 0L) {
            val x = compoundPaddingLeft + if (text.isEmpty()) (if (rtl) l.width.toFloat() else 0f) else l.getPrimaryHorizontal(text.length)
            val y = extendedPaddingTop + l.getLineBaseline(at).toFloat()
            val gap = dp(3f)
            pen.color = context.getColor(R.color.fg)
            if (rtl) c.drawRect(x - gap - dp(2f), y - textSize * 0.9f, x - gap, y + textSize * 0.25f, pen)
            else c.drawRect(x + gap, y - textSize * 0.9f, x + gap + dp(2f), y + textSize * 0.25f, pen)
        }
        if (!calm) postInvalidateDelayed(100)
    }
}

/** Dictation inside the app: a text and the wide button. [changed]: it began, or it is over. */
class Practice(c: Context, private val said: Said, private val changed: (live: Boolean, heard: Boolean) -> Unit) : Talk.Ui, Writer {
    private val main = Handler(Looper.getMainLooper())
    private val talk = Talk(c, this)
    val button = TalkButton(c, talk.voice)
    override val hasField = true
    private var heard = false
    var pause by talk::pause

    fun toggle() = if (talk.busy) talk.stop() else { heard = false; talk.start(this) }
    fun stop() = talk.stop()

    override fun state(s: Talk.State) {
        if (s == Talk.State.Recording) said.clear()
        button.state = s
        said.live = s != Talk.State.Idle
        changed(s != Talk.State.Idle, heard)
    }

    override fun say(t: String) = said.say(t)

    override fun show(final: String, partial: String, last: Boolean): Boolean {
        main.post {
            if ((final + partial).isNotBlank()) heard = true
            said.show(final, partial)
        }
        return true
    }

    override fun finish(final: String): String { show(final, "", true); return "" }
}
