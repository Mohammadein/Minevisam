package ir.minevisamapp

import android.accessibilityservice.AccessibilityService
import android.annotation.SuppressLint
import android.graphics.Bitmap
import android.graphics.Canvas
import android.graphics.Paint
import android.graphics.PixelFormat
import android.graphics.Point
import android.os.Build
import android.os.SystemClock
import android.text.Layout
import android.text.StaticLayout
import android.text.TextDirectionHeuristics
import android.text.TextPaint
import android.view.Gravity
import android.view.HapticFeedbackConstants
import android.view.MotionEvent
import android.view.VelocityTracker
import android.view.View
import android.view.WindowInsets
import android.view.WindowManager
import android.widget.Button
import kotlin.math.abs
import kotlin.math.ceil
import kotlin.math.hypot

/** The floating button: a microphone, which opens into the voice while recording, or a short message. */
@SuppressLint("ViewConstructor")
class Bubble(private val s: AccessibilityService, private val voice: Voice, private val tap: () -> Unit, private val hold: () -> Unit) : View(s) {
    enum class Mode { Idle, Recording, Busy, Message }

    private val settings = Settings(s)
    private val NAME get() = (if (settings.translate) tr("نوشتن ترجمهٔ حرف‌هات.", "Write the translation of what you say.") else tr("نوشتن با صدا.", "Write by voice.")) +
        if (settings.menu) tr(" برای منو نگهش دار.", " Hold for the menu.") else ""
    private val windows = s.getSystemService(WindowManager::class.java)
    private val dp get() = resources.displayMetrics.density * scale
    /** Its size: 1 is normal. */
    private var scale = settings.scale
    private val lp = WindowManager.LayoutParams(
        WindowManager.LayoutParams.WRAP_CONTENT, WindowManager.LayoutParams.WRAP_CONTENT,
        WindowManager.LayoutParams.TYPE_ACCESSIBILITY_OVERLAY,
        WindowManager.LayoutParams.FLAG_NOT_FOCUSABLE, PixelFormat.TRANSLUCENT,
    ).apply {
        // at the right edge a wider window begins further left: Android would slide the whole button over to there and back
        if (Build.VERSION.SDK_INT >= 34) setCanPlayMoveAnimation(false)
        else @Suppress("DiscouragedPrivateApi") runCatching {
            val f = WindowManager.LayoutParams::class.java.getField("privateFlags")
            f.setInt(this, f.getInt(this) or 0x40) // PRIVATE_FLAG_NO_MOVE_ANIMATION
        }
    }
    private var attached = false

    var mode = Mode.Idle
        set(v) {
            field = v
            removeCallbacks(messageOver)
            rest()
            contentDescription = when (v) {
                Mode.Idle -> NAME
                Mode.Recording -> tr("تموم شد، بنویس", "Done, write it")
                Mode.Busy -> tr("یه لحظه", "One moment")
                Mode.Message -> message
            }
            wake()
        }

    private var message = ""
    /** A message is shown that has to be read, also after the field is gone. */
    val telling get() = mode == Mode.Message
    private var text: StaticLayout? = null
    private val messageOver = Runnable { mode = Mode.Idle }

    /** The language just chosen, in the place of the microphone: the button keeps its size and its place under the finger. */
    private var word = ""
    private var naming = false
    private val named = Spring(0f, 420f, 38f)
    private val nameOver = Runnable { naming = false; wake() }

    // the pill, in dp
    private val open = Spring(0f, 170f, 24f)
    /** The microphone is a wheel while the menu is open. */
    private val gear = Spring(0f, 240f, 22f)
    private val wide = Spring(SIZE, 320f, 31f)
    private val high = Spring(SIZE, 320f, 31f)
    private val saying = Spring(0f, 300f, 34f)
    private val touched = Spring(0f, 300f, 34f)
    /** Its distance from the edge it belongs to, and from the top, in pixels. */
    private val across = Spring(0f, 300f, 30f)
    private val down = Spring(0f, 300f, 30f)
    private var target = 0f
    private val clock = Clock()
    private var awake = false
    /** The window's size without its margins, in dp: never smaller than the pill now and at the end of its way. */
    private var roomW = SIZE
    private var roomH = SIZE

    private val fill = Paint(Paint.ANTI_ALIAS_FLAG)
    private val ink = TextPaint(Paint.ANTI_ALIAS_FLAG).apply {
        color = 0xFFFFFFFF.toInt()
        textSize = 14 * resources.displayMetrics.scaledDensity
        typeface = resources.getFont(R.font.vazirmatn_regular)
    }

    /** Says that English is spoken now. */
    private val badge = Paint(Paint.ANTI_ALIAS_FLAG).apply {
        color = -1
        textSize = 9.5f
        textAlign = Paint.Align.CENTER
        typeface = resources.getFont(R.font.vazirmatn_bold)
    }

    init {
        contentDescription = NAME
        isHapticFeedbackEnabled = settings.vibrate
        setLayerType(LAYER_TYPE_SOFTWARE, null) // for the shadow
        setOnClickListener { tap() }
        setOnLongClickListener { if (!closing) { held = true; hold() }; true }
        isLongClickable = settings.menu
        defaultFocusHighlightEnabled = false // with a hardware keyboard it was a gray box around the disc
    }

    /** The settings of its looks were changed. */
    fun look() {
        isHapticFeedbackEnabled = settings.vibrate
        isLongClickable = settings.menu
        if (mode == Mode.Idle) contentDescription = NAME
        scale = settings.scale
        requestLayout()
        place()
        rest()
        wake()
    }

    // ---- the window

    fun show() {
        animate().cancel()
        if (!attached) {
            val moves = settings.greets && !calm
            val now = SystemClock.uptimeMillis()
            came = if (moves) now else 0
            alpha = if (moves) 1f else 0f
            place()
            windows.addView(this, lp)
            attached = true
            rest(true)
            // it greets, but not at every field of one conversation
            if (moves && now - gone > 60_000) postDelayed(greet, Entrance.WAVE)
            wake()
        }
        animate().alpha(1f).setDuration(150).withEndAction(null)
    }

    /** When it began to come, 0: it is there. When it went. */
    private var came = 0L
    private var gone = -60_001L
    private val greet = Runnable { if (attached && mode == Mode.Idle && settings.greets && !isPressed && !dragging && !naming && menu == null && list == null) performer.play(Act.Wave) }

    fun hide() {
        dot?.close()
        menu?.close()
        list?.close()
        if (attached) animate().alpha(0f).setDuration(90).withEndAction { remove() }
    }

    fun remove() {
        dot?.close()
        menu?.close()
        list?.close()
        if (attached) { windows.removeView(this); gone = SystemClock.uptimeMillis() }
        attached = false
        came = 0
        removeCallbacks(greet)
        mode = Mode.Idle
        for ((spring, x) in listOf(open to 0f, wide to SIZE, high to SIZE, saying to 0f, touched to 0f, named to 0f, gear to 0f)) spring.jump(x)
        roomW = SIZE
        roomH = SIZE
        removeCallbacks(frame)
        removeCallbacks(nameOver)
        naming = false
        awake = false
    }

    // ---- the menu around it

    private var menu: Menu? = null
    /** When the menu or the list went away: the tap that closed it does nothing else. */
    private var left = 0L
    private var closing = false

    fun open(all: List<Menu.Entry>) {
        if (!attached || all.isEmpty()) return
        menu?.close()
        rest()
        val at = IntArray(2).also { getLocationOnScreen(it) }
        val x = at[0] + if (settings.onLeft) (EDGE + SIZE / 2) * dp else width - (EDGE + SIZE / 2) * dp
        val high = if (Build.VERSION.SDK_INT >= 30) windows.maximumWindowMetrics.bounds.height() else resources.displayMetrics.heightPixels
        menu = Menu(s, scale, settings.onLeft, settings.vibrate) { menu = null; left = SystemClock.uptimeMillis(); rest(); wake() }.apply { open(x.toInt(), (at[1] + (ABOVE + SIZE / 2) * dp).toInt(), 0, high, all) }
        wake()
    }

    private var list: Card? = null

    /** The user's phrases next to it, to choose one. */
    fun list(all: List<String>, act: (String) -> Unit) = beside(PhraseList(s, settings.onLeft, all, act))

    /** Words it is not sure of. It goes with the next touch anywhere; the button works as if it was not there. */
    fun doubts(f: Fixes, put: (String, String) -> Boolean) = beside(DoubtCard(s, settings.onLeft, f, put))

    private var dot: Dot? = null

    /** The same, where the words themselves cannot be marked: only how many there are, and a tap shows them. */
    fun count(f: Fixes, put: (String, String) -> Boolean) {
        dot?.close()
        if (!attached || mode != Mode.Idle) return
        val at = IntArray(2).also { getLocationOnScreen(it) }
        val inner = (EDGE + SIZE - 5) * dp
        val x = at[0] + if (settings.onLeft) inner else width - inner
        dot = Dot(s, f.count) { doubts(f, put) }.also { it.open(x.toInt(), (at[1] + (ABOVE + 5) * dp).toInt()) }
    }

    /** The text field is another one now, or somebody speaks again. */
    fun elsewhere() { (list as? DoubtCard)?.close(); dot?.close() }

    private fun beside(card: Card) {
        if (!attached) return
        menu?.close()
        list?.close()
        val at = IntArray(2).also { getLocationOnScreen(it) }
        val screen = if (Build.VERSION.SDK_INT >= 30) windows.maximumWindowMetrics.bounds.let { Point(it.width(), it.height()) } else resources.displayMetrics.let { Point(it.widthPixels, it.heightPixels) }
        val away = ((EDGE + SIZE + 8) * dp).toInt() + if (settings.onLeft) at[0] else screen.x - at[0] - width
        card.closed = {
            if (list === card) list = null
            if (card !is DoubtCard) left = SystemClock.uptimeMillis()
            rest(true)
            wake()
        }
        list = card
        card.open(away, (at[1] + (ABOVE + SIZE / 2) * dp).toInt(), screen.x, screen.y)
        rest()
        wake()
    }

    /** Shows [name] for a moment, without changing the window; [whole] is for those who listen. */
    fun tongue(name: String, whole: String) {
        word = name
        naming = true
        rest()
        announceForAccessibility(whole)
        removeCallbacks(nameOver)
        postDelayed(nameOver, 1300)
        wake()
    }

    fun say(t: String) {
        message = t
        val w = minOf(ceil(ink.measureText(t)), 228 * dp).toInt()
        text = StaticLayout.Builder.obtain(t, 0, t.length, ink, w)
            .setAlignment(Layout.Alignment.ALIGN_NORMAL).setTextDirection(TextDirectionHeuristics.FIRSTSTRONG_RTL).setIncludePad(false).build()
        mode = Mode.Message
        announceForAccessibility(t)
        postDelayed(messageOver, MESSAGE_TIME)
    }

    // ---- what the microphone does by itself

    private val performer = Performer(this, IGNORED, 20_000L..45_000L) { !isPressed && !dragging && !naming && menu == null && list == null }

    /** [anew]: after a touch, or when it has just come. */
    private fun rest(anew: Boolean = false) {
        if (attached && mode == Mode.Idle && settings.greets) performer.rest(anew) else performer.stop()
    }

    /** At its saved side and height. */
    fun place() {
        dot?.close()
        menu?.close()
        list?.close()
        target = settings.height * area().y
        across.jump(0f)
        down.jump(target)
        move()
    }

    /** What the system bars leave of the screen, in pixels. */
    private fun area(): Point {
        if (Build.VERSION.SDK_INT < 30) return resources.displayMetrics.let { Point(it.widthPixels, it.heightPixels) }
        val m = windows.currentWindowMetrics
        val i = m.windowInsets.getInsetsIgnoringVisibility(WindowInsets.Type.systemBars() or WindowInsets.Type.displayCutout())
        return Point(m.bounds.width() - i.left - i.right, m.bounds.height() - i.top - i.bottom)
    }

    @SuppressLint("RtlHardcoded") // the edges of the screen, not of the text
    private fun move() {
        lp.gravity = Gravity.TOP or if (settings.onLeft) Gravity.LEFT else Gravity.RIGHT
        lp.x = across.x.toInt()
        lp.y = down.x.toInt()
        if (attached) windows.updateViewLayout(this, lp)
    }

    // ---- motion: one clock, asleep when nothing moves

    private val frame = Runnable { step() }

    private fun wake() {
        if (awake) return
        awake = true
        postOnAnimation(frame)
    }

    private fun step() {
        awake = false
        if (!attached) return
        val t = text.takeIf { mode == Mode.Message }
        val live = mode == Mode.Recording || mode == Mode.Busy
        val w = if (t != null) t.width / dp + 32 else if (live) 136f else SIZE
        val h = if (t != null) maxOf(SIZE, t.height / dp + 20) else SIZE
        val dt = clock.tick()
        val comes = came != 0L && !Entrance.since(came).over && mode == Mode.Idle
        if (!comes) came = 0
        var moving = live || comes
        moving = open.step(if (live) 1f else 0f, dt) || moving
        moving = wide.step(w, dt) || moving
        moving = high.step(h, dt) || moving
        moving = saying.step(if (t != null) 1f else 0f, dt) || moving
        moving = touched.step(if (isPressed || dragging) 1f else 0f, dt) || moving
        moving = gear.step(if (settings.greets && (menu != null || list is PhraseList)) 1f else 0f, dt) || moving
        moving = named.step(if (naming) 1f else 0f, dt) || moving
        // the window takes its new size at once when it grows, and at the end when it shrinks
        val rw = maxOf(w, ceil(wide.x))
        val rh = maxOf(h, ceil(high.x))
        if (rw > roomW || rh > roomH || (!moving && (rw != roomW || rh != roomH))) {
            roomW = maxOf(rw, if (moving) roomW else 0f)
            roomH = maxOf(rh, if (moving) roomH else 0f)
            requestLayout()
        }
        if (!dragging && (across.x != 0f || down.x != target)) {
            val a = across.step(0f, dt)
            val b = down.step(target, dt)
            if (abs(across.x) < 0.5f && abs(across.v) < 10) across.jump(0f)
            if (abs(down.x - target) < 0.5f && abs(down.v) < 10) down.jump(target)
            move()
            moving = a || b || moving
        }
        invalidate()
        if (moving) wake() else clock.rest()
    }

    // ---- touch

    private var downX = 0f
    private var downY = 0f
    private var grabX = 0f
    private var grabY = 0f
    private var dragging = false
    /** This touch has switched the language: it moves nothing any more, however the finger trembles. */
    private var held = false
    private var speed: VelocityTracker? = null

    /** The window moves under the finger, so the speed is measured on the screen. */
    private fun track(e: MotionEvent) {
        val m = MotionEvent.obtain(e)
        m.setLocation(e.rawX, e.rawY)
        speed?.addMovement(m)
        m.recycle()
    }

    @SuppressLint("ClickableViewAccessibility", "RtlHardcoded") // super handles the click
    override fun onTouchEvent(e: MotionEvent): Boolean {
        when (e.actionMasked) {
            MotionEvent.ACTION_DOWN -> {
                closing = menu != null || list is PhraseList || SystemClock.uptimeMillis() - left < 250
                menu?.close()
                list?.close()
                downX = e.rawX; downY = e.rawY
                // where the window is now, even if it is still on its way to the edge
                grabX = if (settings.onLeft) e.rawX - across.x else e.rawX - (area().x - width - across.x)
                grabY = e.rawY - down.x
                dragging = false
                held = false
                rest(true)
                speed = VelocityTracker.obtain()
                track(e)
            }
            MotionEvent.ACTION_MOVE -> {
                track(e)
                if (held) menu?.slide(e.rawX, e.rawY)
                if (!dragging && !held && hypot(e.rawX - downX, e.rawY - downY) > SLOP * dp) {
                    dragging = true
                    cancelLongPress()
                    isPressed = false
                }
                if (dragging) {
                    lp.gravity = Gravity.TOP or Gravity.LEFT
                    lp.x = (e.rawX - grabX).toInt()
                    lp.y = (e.rawY - grabY).toInt()
                    windows.updateViewLayout(this, lp)
                    return true
                }
            }
            MotionEvent.ACTION_UP, MotionEvent.ACTION_CANCEL -> {
                if (held && e.actionMasked == MotionEvent.ACTION_UP) menu?.lift()
                val v = speed
                speed = null
                if (dragging) {
                    track(e)
                    v?.computeCurrentVelocity(1000)
                    val vx = v?.xVelocity ?: 0f
                    val vy = v?.yVelocity ?: 0f
                    v?.recycle()
                    val a = area()
                    settings.onLeft = lp.x + width / 2 + vx * 0.12f < a.x / 2
                    target = (lp.y + vy * 0.12f).coerceIn(a.y * 0.02f, a.y * 0.88f)
                    settings.height = target / a.y
                    across.x = if (settings.onLeft) lp.x.toFloat() else (a.x - width - lp.x).toFloat()
                    across.v = if (settings.onLeft) vx else -vx
                    down.x = lp.y.toFloat()
                    down.v = vy
                    dragging = false
                    wake()
                    return true
                }
                v?.recycle()
            }
        }
        return super.onTouchEvent(e)
    }

    override fun setPressed(on: Boolean) {
        super.setPressed(on)
        if (attached) wake()
    }

    override fun performClick(): Boolean {
        if (closing) { closing = false; return true }
        when (mode) {
            Mode.Busy -> return true
            Mode.Message -> { mode = Mode.Idle; return true }
            else -> performHapticFeedback(HapticFeedbackConstants.VIRTUAL_KEY)
        }
        return super.performClick()
    }

    override fun getAccessibilityClassName(): CharSequence = Button::class.java.name

    // ---- the looks

    override fun onMeasure(w: Int, h: Int) =
        setMeasuredDimension(ceil((roomW + EDGE + INNER) * dp).toInt(), ceil((roomH + ABOVE + BELOW) * dp).toInt())

    /** The disc without the microphone, while it moves. */
    private var still: Bitmap? = null

    override fun onDraw(c: Canvas) {
        // see-through only while nothing happens
        val solid = mix(settings.opacity, 1f, maxOf(open.x, saying.x, maxOf(touched.x, named.x, gear.x)).coerceIn(0f, 1f))
        val e = Entrance.since(came)
        val before = c.save()
        c.scale(dp, dp)
        fun layer(alpha: Float) = c.saveLayerAlpha(0f, 0f, width / dp, height / dp, (alpha * 255).toInt())
        val left = settings.onLeft
        val w = wide.x
        val h = high.x
        val x0 = if (left) EDGE else width / dp - EDGE - w
        val r = SIZE / 2
        fun ground(c: Canvas) {
            fill.color = 0x38FFFFFF
            c.drawRoundRect(x0 - 1, ABOVE - 1, x0 + w + 1, ABOVE + h + 1, r + 1, r + 1, fill)
            fill.color = 0xFF0E1512.toInt()
            fill.setShadowLayer(9.5f, 0f, 4f, 0x61060E0A)
            c.drawRoundRect(x0, ABOVE, x0 + w, ABOVE + h, r, r, fill)
            fill.clearShadowLayer()
        }
        if (performer.pose != Act.STILL) {
            // only the microphone moves: the disc and its shadow, most of the work, are drawn once for the whole act
            val b = still ?: Bitmap.createBitmap(width, height, Bitmap.Config.ARGB_8888).also { still = it; Canvas(it).run { scale(dp, dp); ground(this) } }
            fill.color = ((solid * 255).toInt() shl 24) or 0xFFFFFF
            c.save(); c.scale(1 / dp, 1 / dp); c.drawBitmap(b, 0f, 0f, fill); c.restore()
        } else {
            still = null
            val a = solid * e.disc
            if (a < 1) layer(a)
            ground(c)
            if (a < 1) c.restore()
        }
        if (solid < 1) layer(mix(solid, 1f, 0.6f)) // the microphone stays clear on any background

        /** From the side at the screen's edge. */
        fun at(d: Float) = if (left) x0 + d else x0 + w - d
        val shown = (1 - saying.x.coerceIn(0f, 1f)) * e.there
        val a = at(44f)
        val b = at(w - 17)
        val live = mode == Mode.Recording || mode == Mode.Busy
        // the microphone becomes the line, which grows out of its place
        val m = open.x.coerceIn(0f, 1f)
        val n = named.x.coerceIn(0f, 1f)
        val x1 = mix(at(22f), minOf(a, b), m)
        val x2 = mix(at(22f), maxOf(a, b), m)
        Line.draw(c, x1, x2, ABOVE + r, 14f, 4f, 3f, if (live) voice else null, 0f, smooth((m - 0.5f) / 0.35f) * shown)
        if (!settings.greets) Line.mic(c, at(22f), ABOVE + r, 1f, (1 - m * 2.5f).coerceAtLeast(0f) * shown * (1 - n))
        else if (m > 0.001f) Line.melt(c, at(22f), ABOVE + r, x2, x1, m, shown * (1 - n))
        else Line.mic(c, at(22f), ABOVE + r, e.size, shown * (1 - n), performer.pose, gear.x)
        if (n > 0.01f) {
            badge.color = -1
            badge.textSize = if (word.length > 6) 10.5f else 12.5f
            badge.alpha = (n * (1 - m * 2.2f).coerceIn(0f, 1f) * shown * 255).toInt()
            c.drawText(word, at(22f), ABOVE + r + 4, badge)
            badge.textSize = 9.5f
        }
        val english = settings.language == "en"
        if (settings.translate) {
            // also while speaking: nobody is to send a translation without knowing
            fill.color = ((shown * 255).toInt() shl 24) or 0xFFFFFF
            c.drawRoundRect(at(22f) - 21, ABOVE + 32, at(22f) + 21, ABOVE + 46, 7f, 7f, fill)
            badge.color = 0xFF0E1512.toInt()
            badge.alpha = (shown * 255).toInt()
            c.drawText(if (english) "EN→FA" else "FA→EN", at(22f), ABOVE + 42.4f, badge)
        } else if (english && m < 0.4f) {
            val chip = (1 - m * 2.5f) * shown * (1 - n)
            fill.color = ((chip * 255).toInt() shl 24) or 0x158347
            c.drawRoundRect(at(22f) + 5, ABOVE + 32, at(22f) + 24, ABOVE + 45, 6.5f, 6.5f, fill)
            badge.color = -1
            badge.alpha = (chip * 255).toInt()
            c.drawText("EN", at(22f) + 14.5f, ABOVE + 42, badge)
        }
        Line.stop(c, at(23f), ABOVE + r, 12f, (open.x * 2 - 1) * shown)
        val t = text
        if (t != null && saying.x > 0.01f) {
            c.clipRect(x0, ABOVE, x0 + w, ABOVE + h)
            c.scale(1 / dp, 1 / dp)
            c.translate((x0 + w / 2) * dp - t.width / 2f, (ABOVE + h / 2) * dp - t.height / 2f)
            ink.alpha = (saying.x.coerceIn(0f, 1f) * 255).toInt()
            t.draw(c)
        }
        c.restoreToCount(before)
    }

    companion object {
        private const val SIZE = 44f
        /** Room around the pill: the distance from the screen's edge, and for the shadow. */
        private const val EDGE = 8f
        private const val INNER = 12f
        private const val ABOVE = 8f
        private const val BELOW = 16f
        const val MESSAGE_TIME = 4000L
        /** So long nobody has touched the button before the microphone moves by itself; the user asked for 30 seconds. */
        const val IGNORED = 30_000L
        /** So far a finger may go before the button follows it. */
        private const val SLOP = 11f
    }
}
