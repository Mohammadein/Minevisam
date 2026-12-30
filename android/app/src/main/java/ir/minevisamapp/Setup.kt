package ir.minevisamapp

import android.annotation.SuppressLint
import android.content.Context
import android.graphics.Canvas
import android.graphics.LinearGradient
import android.graphics.Paint
import android.graphics.Path
import android.graphics.PathMeasure
import android.graphics.RectF
import android.graphics.Shader
import android.view.View
import android.widget.LinearLayout
import android.widget.TextView

/** One step of the setup: its title, a word once it is done, and what to do while it is open. */
@SuppressLint("ViewConstructor")
class Step(c: Context, val title: TextView, val done: TextView, content: View) : LinearLayout(c) {
    val fold = Fold(c, content)

    init {
        orientation = VERTICAL
        addView(title)
        addView(done)
        addView(fold, LayoutParams(LayoutParams.MATCH_PARENT, LayoutParams.WRAP_CONTENT))
    }
}

/** The steps, with the logo's line running down beside them as far as they are done. */
@SuppressLint("ViewConstructor")
class Steps(c: Context, val steps: List<Step>) : LinearLayout(c) {
    private val reach = Spring(0f, 70f, 17f)
    private val clock = Clock()
    private val pen = Paint(Paint.ANTI_ALIAS_FLAG).apply {
        style = Paint.Style.STROKE
        strokeWidth = dp(5f)
        strokeCap = Paint.Cap.ROUND
        strokeJoin = Paint.Join.ROUND
    }
    private val path = Path()
    private val part = Path()
    private val measure = PathMeasure()
    private var colors: LinearGradient? = null
    /** Where each step's loop is closed, along the path. */
    private val ends = FloatArray(steps.size)

    /** How many steps' loops the line has gone through. */
    var reached = 1
        set(v) { field = v; invalidate() }

    init {
        orientation = VERTICAL
        setWillNotDraw(false)
        for (s in steps) addView(s, LayoutParams(LayoutParams.MATCH_PARENT, LayoutParams.WRAP_CONTENT))
    }

    /** Whether the line runs at the right. */
    private val right = !Lang.en

    /**
     * Keeps the texts away from the line. Set here, from the same side as the line is drawn on, and not as "start" or
     * "end": on a phone set to English the two did not agree, and the line ran through the texts.
     */
    override fun onMeasure(w: Int, h: Int) {
        for ((i, s) in steps.withIndex()) {
            val below = if (i < steps.lastIndex) dp(30) else 0
            if (right) s.setPadding(dp(24), 0, dp(GUTTER), below) else s.setPadding(dp(GUTTER), 0, dp(24), below)
        }
        super.onMeasure(w, h)
    }

    override fun onLayout(changed: Boolean, l: Int, t: Int, r: Int, b: Int) {
        super.onLayout(changed, l, t, r, b)
        val x = if (right) width - dp(26f) else dp(26f)
        val radius = dp(12.5f)
        path.rewind()
        var length = 0f
        var before = 0f
        for ((i, s) in steps.withIndex()) {
            val y = s.top + s.title.top + s.title.height / 2f
            if (i == 0) path.moveTo(x, y) else { path.lineTo(x, y); length += y - before }
            val loop = if (right) RectF(x - 2 * radius, y - radius, x, y + radius) else RectF(x, y - radius, x + 2 * radius, y + radius)
            path.arcTo(loop, if (right) 0f else 180f, if (right) 180f else -180f, false)
            path.arcTo(loop, if (right) 180f else 0f, if (right) 180f else -180f, false)
            length += 2 * Math.PI.toFloat() * radius
            ends[i] = length
            before = y
        }
        val top = steps.first().let { it.top + it.title.top + it.title.height / 2f } - radius
        val fg = context.getColor(R.color.fg)
        colors = LinearGradient(0f, top, 0f, before + radius, intArrayOf(0xFF1FA35B.toInt(), fg, fg, 0xFFE0393E.toInt()), floatArrayOf(0.22f, 0.42f, 0.72f, 0.95f), Shader.TileMode.CLAMP)
        measure.setPath(path, false)
        invalidate()
    }

    override fun onDraw(c: Canvas) {
        pen.shader = null
        pen.color = context.getColor(R.color.base)
        c.drawPath(path, pen)
        // in dp: the spring ends when it is close
        val moving = reach.step(ends[(reached - 1).coerceIn(ends.indices)] / dp(1f), clock.tick())
        part.rewind()
        measure.getSegment(0f, reach.x * dp(1f), part, true)
        pen.shader = colors
        c.drawPath(part, pen)
        if (moving) postInvalidateOnAnimation() else clock.rest()
    }

    private companion object {
        /** From the edge of the screen to the texts: the line and its loops end at 54. */
        const val GUTTER = 86
    }
}
