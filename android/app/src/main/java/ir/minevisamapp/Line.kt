package ir.minevisamapp

import android.animation.ValueAnimator
import android.graphics.Canvas
import android.graphics.Paint
import android.graphics.Path
import android.os.SystemClock
import kotlin.math.PI
import kotlin.math.abs
import kotlin.math.cos
import kotlin.math.exp
import kotlin.math.pow
import kotlin.math.sin
import kotlin.math.sqrt

/** The user has turned the system's animations off. */
val calm get() = !ValueAnimator.areAnimatorsEnabled()

/** A value that moves like a weight on a spring, from the speed it has now. */
class Spring(var x: Float, private val stiffness: Float, private val damping: Float) {
    var v = 0f

    /** True while it moves. */
    fun step(to: Float, dt: Float): Boolean {
        if (calm) { jump(to); return false }
        repeat(4) {
            v += (stiffness * (to - x) - damping * v) * dt / 4
            x += v * dt / 4
        }
        if (abs(to - x) < 0.002f && abs(v) < 0.02f) jump(to)
        return x != to
    }

    fun jump(to: Float) { x = to; v = 0f }
}

/** Seconds between frames, never a big jump. */
class Clock {
    private var last = 0L
    fun tick(): Float {
        val now = SystemClock.uptimeMillis()
        val dt = if (last == 0L) 0.016f else ((now - last) / 1000f).coerceIn(0.001f, 0.032f)
        last = now
        return dt
    }
    fun rest() { last = 0 }
}

fun mix(a: Float, b: Float, t: Float) = a + (b - a) * t

/**
 * The app's one line, green to red, that shows the voice: it enters where reading starts and runs along as writing does.
 * Units are dp. Main thread.
 */
object Line {
    private const val N = 120
    private const val GREEN = 0x1FA35B
    private const val RED = 0xE0393E

    private val colors = IntArray(N) { i ->
        val u = i / (N - 1f)
        val a = if (u < 0.5f) ((u - 0.12f) / 0.2f).coerceIn(0f, 1f) else 1 - ((u - 0.66f) / 0.22f).coerceIn(0f, 1f)
        val c = if (u < 0.5f) GREEN else RED
        fun part(shift: Int) = mix((c shr shift and 255).toFloat(), 255f, a).toInt() shl shift
        part(16) or part(8) or part(0)
    }
    private val envelope = FloatArray(N) { sin(PI * it / (N - 1)).coerceAtLeast(0.0).pow(0.8).toFloat() }
    private val x = FloatArray(N)
    private val y = FloatArray(N)
    private val pen = Paint(Paint.ANTI_ALIAS_FLAG).apply { strokeCap = Paint.Cap.ROUND }

    /** The color with [alpha] 0..1. */
    private fun shade(rgb: Int, alpha: Float) = ((alpha.coerceIn(0f, 1f) * 255).toInt() shl 24) or (rgb and 0xFFFFFF)

    /** [x1] is where the line starts, [x0] where it ends. [voice]: null when at rest, with the height [rest]. */
    fun draw(c: Canvas, x0: Float, x1: Float, cy: Float, height: Float, waves: Float, stroke: Float, voice: Voice? = null, rest: Float = 0f, alpha: Float = 1f) {
        if (alpha <= 0) return
        val now = SystemClock.uptimeMillis()
        val phase = if (voice == null) 1.2 else if (calm) 0.0 else now / 1000.0 * 7.5
        val end = voice?.stopped ?: 0L
        val bump = if (end != 0L) (now - end) / 1000f * 1.9f % 1.3f - 0.15f else 0f
        for (i in 0 until N) {
            val u = i / (N - 1f)
            var a = rest
            if (voice != null) {
                a = voice.at(now - (u * 450).toLong())
                if (end != 0L) a += 0.3f * exp(-(u - bump) * (u - bump) * 90)
            }
            x[i] = mix(x1, x0, u)
            y[i] = cy - envelope[i] * a * height * sin(u * waves * 2 * PI - phase).toFloat()
        }
        pen.strokeWidth = stroke
        for (i in 1 until N) {
            pen.color = shade(colors[i], alpha)
            c.drawLine(x[i - 1], y[i - 1], x[i], y[i], pen)
        }
    }

    private val shape = Path()

    /**
     * The microphone of the floating button, 28 high: white with green eyes and a green smile, red below; as in design/mascot.js.
     * [gear]: how far it has become a wheel, while the menu is open; the face stays.
     */
    fun mic(c: Canvas, cx: Float, cy: Float, size: Float, alpha: Float, p: Pose = Act.STILL, gear: Float = 0f) {
        if (alpha <= 0) return
        c.save()
        c.translate(cx, cy - p.rise)
        c.scale(size, size)
        c.rotate(p.lean, 0f, 12.6f)
        c.scale(2 - p.tall, p.tall, 0f, 12.6f)
        val g = gear.coerceIn(0f, 1f)
        val rest = 1 - g
        c.save()
        c.scale(1 - 0.5f * g, 1 - 0.5f * g) // the red goes behind the wheel
        pen.color = shade(RED, alpha * rest)
        pen.strokeWidth = 2.6f
        pen.style = Paint.Style.STROKE
        // each arm is the cradle's own end: it reaches up and out, and swings from the elbow
        val lx = -mix(9.6f, 13.2f, p.leftArm) + p.leftX
        val ly = mix(-3f, -10.5f, p.leftArm) + p.handsY * p.leftArm
        val rx = mix(9.6f, 13.2f, p.rightArm) + p.rightX
        val ry = mix(-3f, -10.5f, p.rightArm) + p.handsY * p.rightArm
        shape.rewind()
        shape.moveTo(lx, ly)
        shape.quadTo(-mix(9.6f, 11.2f, p.leftArm), mix(-2.6f, -3f, p.leftArm), -9.6f, -2f)
        shape.arcTo(-9.6f, -11.6f, 9.6f, 7.6f, 180f, -180f, false)
        shape.quadTo(mix(9.6f, 11.2f, p.rightArm), mix(-2.6f, -3f, p.rightArm), rx, ry)
        c.drawPath(shape, pen)
        pen.style = Paint.Style.FILL
        c.drawLine(0f, 7.6f, 0f, 12.4f, pen)
        c.drawLine(-4.6f, 12.6f, 4.6f, 12.6f, pen)
        c.restore()
        pen.color = shade(0xFFFFFF, alpha)
        if (g > 0) { wheel(g); c.drawPath(shape, pen) } else c.drawRoundRect(-6.6f, -14f, 6.6f, 4.6f, 6.6f, 6.6f, pen)
        for ((up, x, y) in arrayOf(Triple(p.leftArm, lx, ly), Triple(p.rightArm, rx, ry))) if (up > 0.3f) {
            pen.color = shade(RED, alpha)
            c.drawCircle(x, y, mix(1.3f, 2.3f, smooth(up * 2 - 0.6f)), pen)
        }
        for (side in intArrayOf(-1, 1)) {
            val ex = side * 2.75f + p.lookX * 0.8f
            val ey = mix(-6.4f, -2.2f, g) + p.lookY
            val open = maxOf(if (side < 0) p.left else p.right, 0.24f) // a shut eye is still a line
            pen.color = shade(GREEN, alpha * (1 - p.glad))
            if (p.glad < 1) c.drawOval(ex - 1.95f, ey - 1.95f * open, ex + 1.95f, ey + 1.95f * open, pen)
            if (p.glad > 0) {
                pen.color = shade(GREEN, alpha * p.glad)
                pen.style = Paint.Style.STROKE
                pen.strokeWidth = 1.4f
                c.drawArc(ex - 2.1f, ey - 1.45f, ex + 2.1f, ey + 2.55f, 200f, 140f, false, pen)
                pen.style = Paint.Style.FILL
            }
        }
        // the mouth is one shape: a smile has its two lips in one place, a grin opens them, a yawn makes them round
        val m = p.mouth
        val x = p.lookX * 0.4f
        val y = mix(-2f, -0.7f, m) + p.lookY * 0.3f + 4.6f * g
        val w = mix(2.5f * (0.72f + 0.28f * p.smile) + 0.3f * p.grin, 1.35f, m)
        val k = w * mix(0.55f, 1f, m)
        val up = mix(mix(1.75f * p.smile, 0.5f, p.grin), -2.1f, m)
        val low = mix(mix(1.75f * p.smile, 3.9f, p.grin), 2.1f, m)
        val l = y + 0.3f * p.smirk
        val r = y - 1.1f * p.smirk
        shape.rewind()
        shape.moveTo(x - w, l)
        shape.cubicTo(x - k, l + up, x + k, r + up, x + w, r)
        shape.cubicTo(x + k, r + low, x - k, l + low, x - w, l)
        shape.close()
        pen.color = shade(GREEN, alpha)
        pen.strokeWidth = 1.3f
        pen.strokeJoin = Paint.Join.ROUND
        pen.style = if (alpha < 1) Paint.Style.STROKE else Paint.Style.FILL_AND_STROKE
        c.drawPath(shape, pen)
        pen.style = Paint.Style.FILL
        c.restore()
    }

    /** From the capsule of the microphone ([g] 0) to a wheel with eight teeth (1), into [shape]. */
    private fun wheel(g: Float) {
        shape.rewind()
        for (i in 0 until 144) {
            val a = i * 2 * PI / 144
            val dx = abs(cos(a)).toFloat()
            val dy = abs(sin(a)).toFloat()
            val flat = 6.6f / maxOf(dx, 0.001f)
            val capsule = if (flat * dy <= 2.7f) flat else 2.7f * dy + sqrt(6.6f * 6.6f - 2.7f * 2.7f * dx * dx)
            val tooth = 11.4f + 1.7f * (sin(8 * a + PI / 2 + (1 - g) * 2.4) * 2.2).coerceIn(-1.0, 1.0).toFloat() // it turns into its place
            val r = mix(capsule, tooth, g)
            val x = (r * cos(a)).toFloat()
            val y = (r * sin(a)).toFloat() - 4.7f * (1 - g)
            if (i == 0) shape.moveTo(x, y) else shape.lineTo(x, y)
        }
        shape.close()
    }

    /**
     * The microphone on its way ([m] 0..1) to the line that shows the voice, from [start] to [end]: the eyes run into its green end,
     * the body becomes the white middle, and the cradle rolls out into the red end. [draw] draws the line itself.
     */
    fun melt(c: Canvas, cx: Float, cy: Float, start: Float, end: Float, m: Float, alpha: Float) {
        val go = smooth(m / 0.85f)
        val a = alpha * (1 - smooth((m - 0.6f) / 0.35f))
        if (a <= 0) return
        fun on(u: Float) = start + (end - start) * u
        pen.color = shade(RED, a)
        pen.style = Paint.Style.STROKE
        pen.strokeWidth = mix(2.6f, 4f, go)
        pen.strokeJoin = Paint.Join.ROUND
        shape.rewind()
        for (i in 0..24) {
            val t = i / 24f
            val u = if (end < start) mix(1f, 0.62f, t) else mix(0.62f, 1f, t)
            val x = mix(cx - 9.6f * cos(PI * t).toFloat(), on(u), go)
            val y = cy + mix(-2 + 9.6f * sin(PI * t).toFloat(), 0f, go)
            if (i == 0) shape.moveTo(x, y) else shape.lineTo(x, y)
        }
        c.drawPath(shape, pen)
        pen.style = Paint.Style.FILL
        val foot = 1 - go * 2.2f
        if (foot > 0) {
            pen.color = shade(RED, a * foot)
            pen.strokeWidth = 2.6f
            c.drawLine(cx, cy + 7.6f, cx, cy + 7.6f + 4.8f * foot, pen)
            c.drawLine(cx - 4.6f * foot, cy + 7.6f + 5 * foot, cx + 4.6f * foot, cy + 7.6f + 5 * foot, pen)
        }
        pen.color = shade(0xFFFFFF, a)
        val half = mix(6.6f, 2f, go)
        c.drawRoundRect(mix(cx - 6.6f, minOf(on(0.28f), on(0.68f)), go), cy + mix(-14f, -2f, go), mix(cx + 6.6f, maxOf(on(0.28f), on(0.68f)), go), cy + mix(4.6f, 2f, go), half, half, pen)
        pen.color = shade(GREEN, a)
        val far = if (end < start) 1 else -1 // the eye that is nearer to the green end
        val x1 = mix(cx + far * 2.75f, on(0.03f), go)
        val x2 = mix(cx - far * 2.75f, on(0.24f), go)
        val y = cy + mix(-6.4f, 0f, go)
        c.drawCircle(x1, y, 1.95f, pen)
        c.drawCircle(x2, y, 1.95f, pen)
        pen.color = shade(GREEN, a * smooth(go * 2 - 0.7f))
        pen.strokeWidth = 3.9f
        c.drawLine(x1, y, x2, y, pen)
        val smile = 1 - go * 3
        if (smile > 0) {
            pen.color = shade(GREEN, a * smile)
            pen.style = Paint.Style.STROKE
            pen.strokeWidth = 1.3f
            shape.rewind()
            shape.moveTo(cx - 2.5f, cy - 2)
            shape.cubicTo(cx - 1.4f, cy - 0.25f, cx + 1.4f, cy - 0.25f, cx + 2.5f, cy - 2)
            c.drawPath(shape, pen)
            pen.style = Paint.Style.FILL
        }
    }

    /** The white stop square, growing in as [show] goes from 0 to 1. */
    fun stop(c: Canvas, cx: Float, cy: Float, size: Float, show: Float) {
        if (show <= 0) return
        val a = show.coerceAtMost(1f)
        val r = size * (0.6f + 0.4f * a) / 2
        pen.color = shade(0xFFFFFF, a)
        c.drawRoundRect(cx - r, cy - r, cx + r, cy + r, r * 0.48f, r * 0.48f, pen)
    }
}
