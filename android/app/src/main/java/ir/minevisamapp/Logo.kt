package ir.minevisamapp

import android.annotation.SuppressLint
import android.content.Context
import android.content.res.Configuration
import android.graphics.Canvas
import android.graphics.LinearGradient
import android.graphics.Paint
import android.graphics.Path
import android.graphics.PathMeasure
import android.graphics.Shader
import android.os.SystemClock
import android.view.View
import android.view.animation.PathInterpolator

/** «می‌نویسم» as the logo; [write] writes it as a pen goes, and then come its dots. As on the website. */
@SuppressLint("ViewConstructor")
class Logo(c: Context, private val baselineAt: Float) : View(c) {
    private val way = path(c.getString(R.string.logo_pen))
    private val measure = PathMeasure(way, false)
    private val part = Path()
    private val dark = resources.configuration.uiMode and Configuration.UI_MODE_NIGHT_MASK == Configuration.UI_MODE_NIGHT_YES
    private val ease = PathInterpolator(0.45f, 0.1f, 0.35f, 1f)
    private var from = 0L

    private fun pen(width: Float, colors: IntArray, at: FloatArray) = Paint(Paint.ANTI_ALIAS_FLAG).apply {
        style = Paint.Style.STROKE
        strokeCap = Paint.Cap.ROUND
        strokeJoin = Paint.Join.ROUND
        strokeWidth = width
        shader = LinearGradient(910f, 0f, 122f, 0f, colors, at, Shader.TileMode.CLAMP)
    }
    private val pens =
        if (dark) listOf(pen(25f, intArrayOf(GREEN, WHITE, WHITE, RED), floatArrayOf(0.203f, 0.247f, 0.47f, 0.546f)))
        // the white part has a colored edge on a white page
        else listOf(pen(25f, intArrayOf(GREEN, RED), floatArrayOf(0.47f, 0.546f)), pen(16.5f, intArrayOf(CLEAR, WHITE, WHITE, CLEAR), floatArrayOf(0.203f, 0.247f, 0.47f, 0.546f)))
    private val dot = Paint(Paint.ANTI_ALIAS_FLAG)

    init { contentDescription = "می‌نویسم" }

    /** Begins [after] so many milliseconds. */
    fun write(after: Long) {
        from = if (calm) 0 else SystemClock.uptimeMillis() + after
        invalidate()
    }

    override fun getBaseline() = (measuredHeight * baselineAt).toInt() // asked for before it has its place

    override fun onDraw(c: Canvas) {
        val t = if (from == 0L) Float.MAX_VALUE else (SystemClock.uptimeMillis() - from).toFloat()
        c.scale(width / 815f, width / 815f)
        c.translate(-108f, 155f)
        val done = ease.getInterpolation((t / 1250).coerceIn(0f, 1f))
        if (done > 0) {
            val line = if (done >= 1) way else part.apply { rewind(); measure.getSegment(0f, measure.length * done, this, true) }
            for (p in pens) c.drawPath(line, p)
        }
        val dots = ((t - 1150) / 180).coerceIn(0f, 1f)
        fun dot(x: Float, y: Float, r: Float, color: Int) { dot.color = color; dot.alpha = (dots * 255).toInt(); c.drawCircle(x, y, r, dot) }
        if (dots > 0) {
            dot(789f, 56f, 15.5f, GREEN); dot(751f, 56f, 15.5f, GREEN)
            dot(452f, 62f, 15.5f, RED); dot(414f, 62f, 15.5f, RED)
            dot(694f, -136f, 15.5f, if (dark) WHITE else GREEN)
            if (!dark) dot(694f, -136f, 11f, WHITE)
        }
        if (t < 1400) postInvalidateOnAnimation() else from = 0
    }

    private companion object {
        const val GREEN = 0xFF1FA35B.toInt()
        const val RED = 0xFFE0393E.toInt()
        const val WHITE = -1
        const val CLEAR = 0x00FFFFFF

        /** Only M and C, all absolute. */
        fun path(d: String) = Path().apply {
            for (m in Regex("([MC])([^MC]+)").findAll(d)) {
                val n = m.groupValues[2].trim().split(' ').map { it.toFloat() }
                if (m.groupValues[1] == "M") moveTo(n[0], n[1]) else cubicTo(n[0], n[1], n[2], n[3], n[4], n[5])
            }
        }
    }
}
