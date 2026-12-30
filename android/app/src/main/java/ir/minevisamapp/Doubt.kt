package ir.minevisamapp

import android.annotation.SuppressLint
import android.content.Context
import android.graphics.Canvas
import android.graphics.DashPathEffect
import android.graphics.Paint
import android.graphics.Path
import android.graphics.RectF
import android.os.Bundle
import android.text.SpannableString
import android.text.TextPaint
import android.text.method.ArrowKeyMovementMethod
import android.text.method.LinkMovementMethod
import android.text.style.ClickableSpan
import android.text.style.ForegroundColorSpan
import android.view.View
import android.view.accessibility.AccessibilityNodeInfo
import android.widget.TextView
import org.json.JSONArray

/** A place in a text where the two models heard different things: from [start] to [end] it is shown, [other] is what the second one heard. */
data class Doubt(val start: Int, val end: Int, val other: String) {
    companion object {
        fun read(json: String) = JSONArray(json).let { a -> (0 until a.length()).map { i -> a.getJSONObject(i).let { Doubt(it.getInt("s"), it.getInt("e"), it.getString("o")) } } }

        /** The reader has decided about [d]: the text with [word] there, and the doubts that are left, in their new places. */
        fun settle(text: String, all: List<Doubt>, d: Doubt, word: String): Pair<String, List<Doubt>> {
            val by = word.length - (d.end - d.start)
            return text.replaceRange(d.start, d.end, word) to (all - d).map { if (it.start >= d.end) it.copy(start = it.start + by, end = it.end + by) else it }
        }

        /** Those of each of [parts], which stand in [text] one after the other, in places of that part. */
        fun of(text: String, parts: List<String>, all: List<Doubt>): List<List<Pair<IntRange, Doubt>>> {
            var at = 0
            return parts.map { p ->
                val from = text.indexOf(p, at)
                if (from < 0) return@map emptyList()
                at = from + p.length
                all.filter { it.start >= from && it.end <= at }.map { it.start - from until it.end - from to it }
            }
        }
    }
}

/** A paragraph; its doubtful words have a colour and a dotted line, and can be tapped. */
@SuppressLint("ViewConstructor", "AppCompatCustomView")
class Paragraph(c: Context, private val tap: (Doubt) -> Unit) : TextView(c) {
    private var shown: List<Any> = emptyList()
    private var words = emptyList<Pair<IntRange, Doubt>>()
    private val path = Path()
    private val box = RectF()
    private val pen = Paint(Paint.ANTI_ALIAS_FLAG).apply {
        style = Paint.Style.STROKE
        strokeWidth = dp(2f)
        strokeCap = Paint.Cap.ROUND
        pathEffect = DashPathEffect(floatArrayOf(0.1f, dp(4f)), 0f)
        color = c.getColor(R.color.doubt)
    }

    /** [more]: may still change. False: it is as it was. */
    fun show(t: String, more: String, w: List<Pair<IntRange, Doubt>>): Boolean {
        if (shown == listOf(t, more, w)) return false
        shown = listOf(t, more, w)
        words = w
        val s = SpannableString(t + more)
        if (more.isNotEmpty()) s.setSpan(ForegroundColorSpan(context.getColor(R.color.fg) and 0xFFFFFF or (0x8C shl 24)), t.length, s.length, 0)
        for ((r, d) in w) s.setSpan(object : ClickableSpan() {
            override fun onClick(v: View) = tap(d)
            override fun updateDrawState(p: TextPaint) { p.color = pen.color }
        }, r.first, r.last + 1, 0)
        // a text that can be selected, and tapped where there is something to tap
        movementMethod = if (w.isEmpty()) ArrowKeyMovementMethod.getInstance() else LinkMovementMethod.getInstance()
        text = s
        return true
    }

    override fun onDraw(c: Canvas) {
        super.onDraw(c)
        val l = layout ?: return
        c.save()
        c.translate(totalPaddingLeft.toFloat(), totalPaddingTop.toFloat())
        for ((r, _) in words) for (n in l.getLineForOffset(r.first)..l.getLineForOffset(r.last)) {
            val from = maxOf(r.first, l.getLineStart(n)); val to = minOf(r.last + 1, l.getLineVisibleEnd(n))
            if (from >= to) continue
            path.reset()
            l.getSelectionPath(from, to, path)
            path.computeBounds(box, true)
            val y = l.getLineBaseline(n) + dp(8f)
            c.drawLine(box.left + dp(1f), y, box.right - dp(1f), y, pen)
        }
        c.restore()
    }

    // for a screen reader each is an action of the paragraph
    override fun onInitializeAccessibilityNodeInfo(i: AccessibilityNodeInfo) {
        super.onInitializeAccessibilityNodeInfo(i)
        for ((k, w) in words.withIndex()) i.addAction(AccessibilityNodeInfo.AccessibilityAction(FIRST + k, tr("کلمهٔ مشکوک: ", "Doubtful: ") + text.substring(w.first)))
    }

    override fun performAccessibilityAction(action: Int, args: Bundle?): Boolean {
        val w = words.getOrNull(action - FIRST) ?: return super.performAccessibilityAction(action, args)
        tap(w.second)
        return true
    }

    // apart from the numbers of Android (0x01) and of the app (0x7F)
    private companion object { const val FIRST = 0x7E000000 }
}
