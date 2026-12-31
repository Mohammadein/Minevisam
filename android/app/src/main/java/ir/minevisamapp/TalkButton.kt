package ir.minevisamapp

import android.annotation.SuppressLint
import android.content.Context
import android.graphics.Canvas
import android.graphics.Paint
import android.graphics.Path
import android.os.SystemClock
import android.text.Layout
import android.text.StaticLayout
import android.text.TextDirectionHeuristics
import android.text.TextPaint
import android.view.View
import android.view.animation.DecelerateInterpolator
import android.widget.Button

/** The wide button with the line in it: in the app's pages the line and a hint beside it, on the voice keyboard with a text below it. */
@SuppressLint("ViewConstructor")
class TalkButton(c: Context, private val voice: Voice, private val stacked: Boolean = false) : View(c) {
    private val dp = resources.displayMetrics.density
    private val fill = Paint(Paint.ANTI_ALIAS_FLAG).apply { color = if (stacked) 0xFF1A2520.toInt() else c.getColor(R.color.pill) }
    private val ink = TextPaint(Paint.ANTI_ALIAS_FLAG).apply {
        color = 0xFFD5DFD9.toInt()
        textSize = 15 * resources.displayMetrics.scaledDensity
        typeface = resources.getFont(R.font.vazirmatn_medium)
    }
    /** Beside the wave, in white as it is. */
    private val hint = TextPaint(Paint.ANTI_ALIAS_FLAG).apply {
        color = -1
        textSize = 17 * resources.displayMetrics.scaledDensity / dp
        typeface = resources.getFont(R.font.vazirmatn_semibold)
    }
    private val open = Spring(0f, 220f, 28f)
    private val clock = Clock()
    private var text: StaticLayout? = null

    var state = Talk.State.Idle
        set(v) {
            field = v
            if (v != Talk.State.Idle) message = ""
            changed()
        }

    /** Shown on the keyboard in place of the usual text. */
    var message = ""
        set(v) { field = v; changed() }

    init {
        isClickable = true
        isFocusable = true
        changed()
    }

    private fun changed() {
        contentDescription = when (state) {
            Talk.State.Idle -> message.ifEmpty { if (stacked) TALK else HINT }
            Talk.State.Recording -> tr("تموم شد، بنویس", "Done, write it")
            Talk.State.Finishing -> WAIT
        }
        text = null
        invalidate()
    }

    override fun getAccessibilityClassName(): CharSequence = Button::class.java.name

    override fun setPressed(on: Boolean) {
        super.setPressed(on)
        val s = if (on && !calm) 0.98f else 1f
        animate().scaleX(s).scaleY(s).setDuration(140).setInterpolator(DecelerateInterpolator())
    }

    private fun words() = when {
        state == Talk.State.Recording -> tr("دارم گوش می‌دم. تموم شد، بزن.", "Listening. Tap to finish.")
        state == Talk.State.Finishing -> WAIT
        else -> message.ifEmpty { TALK }
    }

    private fun layout(room: Float): StaticLayout {
        text?.let { return it }
        val t = words()
        return StaticLayout.Builder.obtain(t, 0, t.length, ink, room.toInt().coerceAtLeast(1)).setTextDirection(TextDirectionHeuristics.FIRSTSTRONG_RTL)
            .setAlignment(Layout.Alignment.ALIGN_CENTER).setIncludePad(false).build().also { text = it }
    }

    private var unfolds = 0L

    /** Not there until [after] so many milliseconds; then it opens from the round mark in its middle, and its wave is drawn. */
    fun unfold(after: Long) {
        unfolds = if (calm) 0 else SystemClock.uptimeMillis() + after
        invalidate()
    }

    override fun onSizeChanged(w: Int, h: Int, ow: Int, oh: Int) { text = null }

    override fun onDraw(c: Canvas) {
        val w = width / dp
        val h = height / dp
        val live = state != Talk.State.Idle
        val dt = clock.tick()
        val moving = open.step(if (live) 1f else 0f, dt)
        val m = open.x
        val v = if (live) voice else null

        val before = c.save()
        c.scale(dp, dp)
        val r = if (stacked) 28f else h / 2
        val u = if (unfolds == 0L || live) 1f else (SystemClock.uptimeMillis() - unfolds) / 800f
        if (u < 0) { c.restoreToCount(before); return postInvalidateOnAnimation() }
        if (u < 1) {
            if (u < 0.18f) c.saveLayerAlpha(0f, 0f, w, h, (u / 0.18f * 255).toInt())
            val half = mix(h / 2, w / 2, EASE.getInterpolation(u))
            c.clipPath(Path().apply { addRoundRect(w / 2 - half, 0f, w / 2 + half, h, r, r, Path.Direction.CW) })
        }
        if (unfolds != 0L) { if (SystemClock.uptimeMillis() - unfolds > 1300) unfolds = 0 else postInvalidateOnAnimation() }
        c.drawRoundRect(0f, 0f, w, h, r, r, fill)
        // the wave is drawn from the side where reading begins
        val wave = if (unfolds == 0L || live) 1f else ((SystemClock.uptimeMillis() - unfolds - 350) / 900f).coerceIn(0f, 1f).let { 1 - (1 - it) * (1 - it) * (1 - it) }
        /** From the side where reading starts. */
        fun at(d: Float) = if (Lang.en) d else w - d
        if (stacked) {
            Line.draw(c, at(mix(w * 0.7f, w - 26, m)), at(mix(w * 0.3f, 26f, m)), h / 2 - 15, 36f, mix(4f, 8f, m), 4f, v, 0.42f * (1 - m))
        } else {
            // the wave and the hint together are in the middle; large letters get smaller before they touch the edge
            var words = hint.measureText(HINT)
            val fit = ((w - 48 - 78 - 14) / words).coerceAtMost(1f)
            words *= fit
            val from = (w - 78 - 14 - words) / 2
            val seen = (1 - m * 2.5f) * if (unfolds == 0L) 1f else ((SystemClock.uptimeMillis() - unfolds - 500) / 500f).coerceIn(0f, 1f)
            if (seen > 0) {
                hint.alpha = (seen.coerceAtMost(1f) * 255).toInt()
                val x = from + 78 + 14
                c.save()
                c.translate(if (Lang.en) x else w - x - words, h / 2)
                c.scale(fit, fit)
                c.drawText(HINT, 0f, -(hint.ascent() + hint.descent()) / 2, hint)
                c.restore()
            }
            c.save()
            if (wave < 1) { val x = (78 + 12) * wave; if (Lang.en) c.clipRect(from - 6, 0f, from - 6 + x, h) else c.clipRect(w - from + 6 - x, 0f, w - from + 6, h) }
            Line.draw(c, at(mix(from + 78, w - 26, m)), at(mix(from, 62f, m)), h / 2, h * 0.34f, mix(3.5f, 7f, m), 3.5f, v, 0.55f * (1 - m))
            c.restore()
            Line.stop(c, at(36f), h / 2, 18f, m * 2 - 1)
        }
        c.restoreToCount(before)
        if (stacked) {
            val t = layout(width - 40 * dp)
            c.save()
            c.translate(20 * dp, height - 12 * dp - t.height)
            t.draw(c)
            c.restore()
        }
        if (live || moving) postInvalidateOnAnimation() else clock.rest()
    }

    private companion object {
        val HINT get() = tr("بزن روش و حرف بزن", "Tap it and speak")
        val TALK get() = tr("بزن و حرف بزن", "Tap and speak")
        val WAIT get() = tr("یه لحظه", "One moment")
    }
}
