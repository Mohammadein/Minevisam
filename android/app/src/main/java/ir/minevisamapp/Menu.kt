package ir.minevisamapp

import android.accessibilityservice.AccessibilityService
import android.annotation.SuppressLint
import android.content.Context
import android.graphics.Canvas
import android.graphics.Paint
import android.graphics.PixelFormat
import android.graphics.drawable.Drawable
import android.os.Build
import android.view.Gravity
import android.view.HapticFeedbackConstants
import android.view.MotionEvent
import android.view.View
import android.view.ViewGroup
import android.view.WindowInsets
import android.view.WindowManager
import android.view.accessibility.AccessibilityManager
import android.view.animation.PathInterpolator
import android.widget.Button
import kotlin.math.PI
import kotlin.math.acos
import kotlin.math.asin
import kotlin.math.ceil
import kotlin.math.cos
import kotlin.math.hypot
import kotlin.math.sin

/**
 * Up to six small buttons in an arc around the floating button, open to the inside of the screen. In a window of its own, so that
 * the button itself stays as it is. The finger that holds the button may slide to one of them, or lift and tap.
 */
@SuppressLint("ViewConstructor", "RtlHardcoded")
class Menu(private val s: AccessibilityService, private val scale: Float, private val onLeft: Boolean, private val vibrate: Boolean, private val closed: () -> Unit) : ViewGroup(s) {
    /** [word] or [icon] is shown, [name] is read out. */
    class Entry(val name: String, val word: String = "", val icon: Int = 0, val act: () -> Unit)

    private val windows = s.getSystemService(WindowManager::class.java)
    private val dp = resources.displayMetrics.density * scale
    private var side = 0
    private var centerX = 0
    private var centerY = 0
    private var arc = Arc(RADIUS, 0f, 0f)
    private var attached = false
    private var chosen: Disc? = null
    private val over = Runnable { close() }

    init { isHapticFeedbackEnabled = vibrate }

    /** Around the point ([x], [y]) of the screen, which has room from [top] to [bottom]. */
    fun open(x: Int, y: Int, top: Int, bottom: Int, all: List<Entry>) {
        centerX = x
        centerY = y
        arc = arc((y - top) / dp, (bottom - y) / dp, all.size)
        side = ceil((arc.radius + SIZE / 2 + ROOM) * 2 * dp).toInt()
        for (e in all) addView(Disc(e))
        val lp = WindowManager.LayoutParams(side, side, x - side / 2, y - side / 2, WindowManager.LayoutParams.TYPE_ACCESSIBILITY_OVERLAY,
            WindowManager.LayoutParams.FLAG_NOT_FOCUSABLE or WindowManager.LayoutParams.FLAG_NOT_TOUCH_MODAL or WindowManager.LayoutParams.FLAG_WATCH_OUTSIDE_TOUCH or
                WindowManager.LayoutParams.FLAG_LAYOUT_IN_SCREEN or WindowManager.LayoutParams.FLAG_LAYOUT_NO_LIMITS, PixelFormat.TRANSLUCENT)
        lp.gravity = Gravity.TOP or Gravity.LEFT
        if (Build.VERSION.SDK_INT >= 28) lp.layoutInDisplayCutoutMode = WindowManager.LayoutParams.LAYOUT_IN_DISPLAY_CUTOUT_MODE_SHORT_EDGES
        if (Build.VERSION.SDK_INT >= 30) lp.fitInsetsTypes = 0
        windows.addView(this, lp)
        attached = true
        stay()
    }

    fun close() {
        if (!attached) return
        attached = false
        removeCallbacks(over)
        closed()
        animate().alpha(0f).setDuration(90).withEndAction { windows.removeViewImmediate(this) }
    }

    /** Without a choice it goes by itself. */
    private fun stay() {
        removeCallbacks(over)
        val long = if (Build.VERSION.SDK_INT >= 29) s.getSystemService(AccessibilityManager::class.java).getRecommendedTimeoutMillis(WAIT, AccessibilityManager.FLAG_CONTENT_CONTROLS) else WAIT
        postDelayed(over, long.toLong())
    }

    private fun choose(d: Disc) {
        if (!attached) return
        performHapticFeedback(HapticFeedbackConstants.VIRTUAL_KEY)
        close()
        d.e.act()
    }

    private val discs get() = (0 until childCount).map { getChildAt(it) as Disc }

    // ---- the finger that still holds the floating button, on the screen

    fun slide(x: Float, y: Float) {
        val at = IntArray(2).also { getLocationOnScreen(it) }
        val now = discs.firstOrNull { hypot(at[0] + it.left + it.width / 2f - x, at[1] + it.top + it.height / 2f - y) < (SIZE / 2 + 5) * dp }
        if (now == chosen) return
        chosen = now
        for (d in discs) d.isPressed = d == now
        if (now != null) performHapticFeedback(HapticFeedbackConstants.CLOCK_TICK)
        stay()
    }

    /** It was lifted. */
    fun lift() { chosen?.let { choose(it) } }

    @SuppressLint("ClickableViewAccessibility")
    override fun onTouchEvent(e: MotionEvent): Boolean {
        if (e.actionMasked == MotionEvent.ACTION_DOWN || e.actionMasked == MotionEvent.ACTION_OUTSIDE) close()
        return true
    }

    // ---- places

    override fun onMeasure(w: Int, h: Int) {
        val d = MeasureSpec.makeMeasureSpec((SIZE * dp).toInt(), MeasureSpec.EXACTLY)
        for (v in discs) v.measure(d, d)
        setMeasuredDimension(side, side)
    }

    override fun onLayout(changed: Boolean, l: Int, t: Int, r: Int, b: Int) {
        // wherever the system has put this window, the arc is around the button
        val at = IntArray(2).also { getLocationOnScreen(it) }
        val cx = if (isAttachedToWindow) centerX - at[0] else width / 2
        val cy = if (isAttachedToWindow) centerY - at[1] else height / 2
        for ((i, v) in discs.withIndex()) {
            val (x, y) = place(i, childCount, arc, onLeft)
            val px = cx + (x * dp).toInt()
            val py = cy + (y * dp).toInt()
            v.layout(px - v.measuredWidth / 2, py - v.measuredHeight / 2, px + v.measuredWidth / 2, py + v.measuredHeight / 2)
            if (!v.came) {
                v.came = true
                v.alpha = 0f; v.scaleX = 0.6f; v.scaleY = 0.6f
                v.translationX = -x * dp * 0.5f; v.translationY = -y * dp * 0.5f
                v.animate().alpha(1f).scaleX(1f).scaleY(1f).translationX(0f).translationY(0f).setDuration(220).setStartDelay(i * 25L).setInterpolator(PathInterpolator(0.23f, 1f, 0.32f, 1f))
            }
        }
    }

    inner class Disc(val e: Entry) : View(s) {
        var came = false
        private val look = Look(s, e.word, e.icon)

        init {
            contentDescription = e.name
            setLayerType(LAYER_TYPE_SOFTWARE, null) // for the shadow
            setOnClickListener { choose(this) }
        }

        override fun setPressed(on: Boolean) { super.setPressed(on); invalidate() }
        override fun getAccessibilityClassName(): CharSequence = Button::class.java.name

        override fun onDraw(c: Canvas) {
            c.scale(dp, dp)
            c.translate(SIZE / 2, SIZE / 2)
            look.draw(c, isPressed)
        }
    }

    /** What one of them looks like: a [word], or an [icon]. */
    class Look(c: Context, private val word: String, icon: Int) {
        private val fill = Paint(Paint.ANTI_ALIAS_FLAG)
        private val ink = Paint(Paint.ANTI_ALIAS_FLAG).apply { color = -1; textAlign = Paint.Align.CENTER; textSize = 15f; typeface = c.resources.getFont(R.font.vazirmatn_bold) }
        private val icon: Drawable? = if (icon == 0) null else c.getDrawable(icon)

        /** Around the middle of the canvas, in dp. */
        fun draw(c: Canvas, lit: Boolean = false) {
            val r = FACE / 2
            fill.color = 0x38FFFFFF
            c.drawCircle(0f, 0f, r + 1, fill)
            fill.color = if (lit) 0xFF158347.toInt() else 0xFF0E1512.toInt()
            fill.setShadowLayer(3.5f, 0f, 1.5f, 0x61060E0A)
            c.drawCircle(0f, 0f, r, fill)
            fill.clearShadowLayer()
            if (icon != null) {
                c.save()
                c.translate(-10f, -10f)
                c.scale(0.1f, 0.1f) // whole pixels are too coarse for its edges
                icon.setBounds(0, 0, 200, 200)
                icon.draw(c)
                c.restore()
            } else c.drawText(word, 0f, 5.2f, ink)
        }
    }

    /** Degrees from one to the next, and by how much all of it is turned, positive is downwards. */
    data class Arc(val radius: Float, val step: Float, val turn: Float)

    companion object {
        const val RADIUS = 62f
        /** Of one button, with the room for its shadow; [FACE] is what is seen. */
        const val SIZE = 48f
        const val FACE = 42f
        private const val ROOM = 6f
        private const val WAIT = 5000

        /**
         * So that nothing goes under the top of the screen or below its end: turned, and in a corner, where only a quarter of the circle
         * is on the screen, wider. [above] and [below] are the room from the middle of the button, in dp.
         */
        fun arc(above: Float, below: Float, n: Int): Arc {
            var last: Arc? = null
            for (r in listOf(RADIUS, 84f, 104f, 124f, 146f, 160f)) {
                val step = if (r > RADIUS) (2 * asin(24 / r) * 180 / PI).toFloat() else if (n < 4) 58f else if (n == 4) 48f else 45f
                val half = step * (n - 1) / 2
                val most = (acos(-6.4 / r) * 180 / PI).toFloat() - half // further, the last one leaves the side of the screen
                fun fits(t: Float) = r * sin((half - t) * PI / 180) + SIZE / 2 <= above && r * sin((half + t) * PI / 180) + SIZE / 2 <= below
                (0..most.toInt()).flatMap { listOf(it.toFloat(), -it.toFloat()) }.firstOrNull(::fits)?.let { return Arc(r, step, it) }
                if (last == null) last = Arc(r, step, if (above < below) most else -most)
            }
            return last!!
        }

        /** Where the button [i] of [n] is, in dp from the middle. */
        fun place(i: Int, n: Int, arc: Arc, onLeft: Boolean): Pair<Float, Float> {
            val a = ((i - (n - 1) / 2f) * arc.step + arc.turn) * PI / 180
            val x = (arc.radius * cos(a)).toFloat()
            return (if (onLeft) x else -x) to (arc.radius * sin(a)).toFloat()
        }
    }
}
