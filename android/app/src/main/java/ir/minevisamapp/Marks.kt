package ir.minevisamapp

import android.accessibilityservice.AccessibilityService
import android.annotation.SuppressLint
import android.content.Context
import android.graphics.Canvas
import android.graphics.Color
import android.graphics.Paint
import android.graphics.PixelFormat
import android.graphics.Rect
import android.graphics.RectF
import android.graphics.drawable.GradientDrawable
import android.os.Build
import android.os.Bundle
import android.os.Parcelable
import android.os.SystemClock
import android.text.TextUtils
import android.util.TypedValue
import android.view.Gravity
import android.view.MotionEvent
import android.view.View
import android.view.WindowManager
import android.view.accessibility.AccessibilityManager
import android.view.accessibility.AccessibilityNodeInfo
import android.widget.LinearLayout
import android.widget.TextView
import kotlin.concurrent.thread

/** Where words are on the screen, as the app that shows them tells it. Worker thread. */
object Spots {
    private const val PLACES = "accessibility.extra.DATA_TEXT_CHARACTER_LOCATION_"

    /** The text field that is written in. A browser names only itself at first: then it is looked for in the page. */
    fun field(s: AccessibilityService): AccessibilityNodeInfo? {
        val all = ArrayDeque(listOfNotNull(s.findFocus(AccessibilityNodeInfo.FOCUS_INPUT)))
        var n = 0
        while (all.isNotEmpty() && n++ < 500) {
            val one = all.removeFirst()
            if (one.isEditable && one.isFocused) return one.takeIf { it.refresh() }
            for (i in 0 until one.childCount) one.getChild(i)?.let(all::add)
        }
        return null
    }

    /** For each of the [doubts] in [tail], which is just before the cursor, its parts, one a line; null: the text is another one, or its place is not told. */
    fun find(n: AccessibilityNodeInfo, tail: String, doubts: List<Doubt>): List<List<Rect>>? {
        val at = place(n.text, n.textSelectionEnd, tail) ?: return null
        val seen = Rect().also { n.getBoundsInScreen(it) }
        // the system's name for it; web pages and some newer apps know it by the name of a library
        val key = n.availableExtraData.firstOrNull { it.endsWith(PLACES + "KEY") } ?: return null
        return doubts.map { d ->
            val ask = Bundle()
            for (by in listOf(key.removeSuffix("KEY"), AccessibilityNodeInfo.EXTRA_DATA_TEXT_CHARACTER_LOCATION_KEY.removeSuffix("KEY")).distinct()) {
                ask.putInt(by + "ARG_START_INDEX", at + d.start)
                ask.putInt(by + "ARG_LENGTH", d.end - d.start)
            }
            if (!n.refreshWithExtraData(key, ask)) return null
            @Suppress("DEPRECATION") val all: Array<Parcelable?>? = n.extras.getParcelableArray(key)
            lines(all.orEmpty().filterIsInstance<RectF>()).filter { Rect.intersects(it, seen) }
        }
    }

    /** Where [tail] begins in [text], if it is what stands before the [cursor]. */
    fun place(text: CharSequence?, cursor: Int, tail: String): Int? {
        val before = text?.subSequence(0, (if (cursor < 0) text.length else cursor).coerceAtMost(text.length))?.trimEnd() ?: return null
        val t = tail.trimEnd()
        return if (t.isNotEmpty() && before.endsWith(t)) before.length - t.length else null
    }

    /** The letters of one line as one part. */
    fun lines(letters: List<RectF>): List<Rect> {
        val all = mutableListOf<RectF>()
        for (l in letters) {
            if (l.height() < 4) continue
            val same = all.lastOrNull()?.takeIf { l.centerY() > it.top && l.centerY() < it.bottom }
            if (same != null) same.union(l) else all += RectF(l)
        }
        return all.filter { it.width() >= 4 }.map { r -> Rect().also { r.roundOut(it) } }
    }
}

/** A small window of ours over other apps, at a place of the screen in pixels. */
@SuppressLint("RtlHardcoded")
private fun WindowManager.put(v: View, at: Rect): WindowManager.LayoutParams {
    val lp = WindowManager.LayoutParams(at.width(), at.height(), at.left, at.top, WindowManager.LayoutParams.TYPE_ACCESSIBILITY_OVERLAY,
        WindowManager.LayoutParams.FLAG_NOT_FOCUSABLE or WindowManager.LayoutParams.FLAG_NOT_TOUCH_MODAL or WindowManager.LayoutParams.FLAG_WATCH_OUTSIDE_TOUCH or
            WindowManager.LayoutParams.FLAG_LAYOUT_IN_SCREEN or WindowManager.LayoutParams.FLAG_LAYOUT_NO_LIMITS, PixelFormat.TRANSLUCENT)
    lp.gravity = Gravity.TOP or Gravity.LEFT
    if (Build.VERSION.SDK_INT >= 28) lp.layoutInDisplayCutoutMode = WindowManager.LayoutParams.LAYOUT_IN_DISPLAY_CUTOUT_MODE_SHORT_EDGES
    if (Build.VERSION.SDK_INT >= 30) lp.fitInsetsTypes = 0
    addView(v, lp)
    v.alpha = 0f
    v.animate().alpha(1f).setDuration(200)
    return lp
}

private fun Context.dp(v: Int) = (v * resources.displayMetrics.density + 0.5f).toInt()

private const val YELLOW = 0xFFF5B32E.toInt()
private const val DARK = 0xFF0E1512.toInt()

/** The thin yellow line under a word in another app; all of the word can be tapped. */
@SuppressLint("ViewConstructor")
class Mark(c: Context) : View(c) {
    private val paint = Paint(Paint.ANTI_ALIAS_FLAG).apply { color = YELLOW; strokeWidth = dp(2.5f); strokeCap = Paint.Cap.ROUND }
    override fun onDraw(c: Canvas) = paint.strokeWidth.let { c.drawLine(it, height - it / 2, width - it, height - it / 2, paint) }
}

/** What can be put in the place of a word, right over it. */
@SuppressLint("ViewConstructor")
class Choice(c: Context, now: String, other: String, chosen: (Boolean) -> Unit) : LinearLayout(c) {
    var outside: () -> Unit = {}

    init {
        layoutDirection = Lang.direction
        background = GradientDrawable().apply { setColor(DARK); cornerRadius = dp(14f); setStroke(dp(1), 0x38FFFFFF) }
        clipToOutline = true
        fun add(t: String, name: String, change: Boolean) = addView(TextView(c).apply {
            text = t
            contentDescription = name
            typeface = resources.getFont(if (change) R.font.vazirmatn_bold else R.font.vazirmatn_regular)
            setTextSize(TypedValue.COMPLEX_UNIT_SP, 15f)
            setTextColor(if (change) Color.WHITE else 0xC0FFFFFF.toInt())
            maxLines = 1
            ellipsize = TextUtils.TruncateAt.END
            maxWidth = dp(180)
            minHeight = dp(44)
            gravity = Gravity.CENTER
            setPadding(dp(16), 0, dp(16), 0)
            background = context.getDrawable(android.util.TypedValue().also { context.theme.resolveAttribute(android.R.attr.selectableItemBackground, it, true) }.resourceId)
            setOnClickListener { chosen(change) }
        })
        add(other, tr("بشه $other", "Change to $other"), true)
        addView(View(c).apply { setBackgroundColor(0x30FFFFFF) }, LayoutParams(dp(1), dp(24)).apply { gravity = Gravity.CENTER_VERTICAL })
        add(tr("✓ همین درسته", "✓ It is right"), tr("$now درسته", "$now is right"), false)
    }

    @SuppressLint("ClickableViewAccessibility")
    override fun onTouchEvent(e: MotionEvent): Boolean {
        if (e.actionMasked == MotionEvent.ACTION_OUTSIDE) outside()
        return true
    }
}

/**
 * The lines under the doubtful words of what was just written. They go by themselves, and when the user goes on.
 * [put] writes the text as it is now; [untouched]: nothing was typed since. Both on a worker thread. Made on the main thread.
 * [none]: the app does not tell where its words are.
 */
class Marks(private val s: AccessibilityService, private val f: Fixes, private val put: (String, String) -> Boolean, private val untouched: () -> Boolean, private val none: () -> Unit) {
    private val windows = s.getSystemService(WindowManager::class.java)
    private val shown = mutableMapOf<Doubt, MutableList<Pair<Mark, WindowManager.LayoutParams>>>()
    private var choice: Choice? = null
    @Volatile private var over = false
    /** While a word is written: its text is not that of [f]. */
    @Volatile private var busy = false
    @Volatile private var until = 0L
    /** Reads too, so that nothing that was seen before a change is shown after it. */
    @Volatile private var round = 0

    init {
        thread(name = "marks") {
            var missed = 0
            var any = false
            while (!over) {
                if (!busy) {
                    val now = round
                    val text = f.text
                    val all = f.doubts
                    val there = runCatching { untouched() }.getOrDefault(false)
                    val spots = if (!there) null else runCatching { Spots.field(s)?.let { Spots.find(it, text, all) } }.getOrNull()
                    val whole = spots != null && spots.all { it.isNotEmpty() }
                    if (whole) { missed = 0; if (!any) { any = true; until = SystemClock.uptimeMillis() + wait() } }
                    // it takes a moment until the app tells of what was just written
                    else if (now == round && !busy && ++missed >= if (any) 12 else 6) {
                        Talk.main.post { if (!over) { close(); if (!any && there) none() } }
                        break
                    }
                    if (any && spots != null) Talk.main.post { if (!over && !busy && now == round) show(all, spots) }
                    if (any && (!there && now == round || choice == null && SystemClock.uptimeMillis() > until)) Talk.main.post { if (now == round) close() }
                }
                Thread.sleep(90)
            }
        }
    }

    private fun wait(): Long = if (Build.VERSION.SDK_INT >= 29) s.getSystemService(AccessibilityManager::class.java).getRecommendedTimeoutMillis(WAIT, AccessibilityManager.FLAG_CONTENT_CONTROLS).toLong() else WAIT.toLong()

    private fun show(all: List<Doubt>, spots: List<List<Rect>>) {
        val below = s.dp(3)
        for ((d, parts) in all.zip(spots)) {
            val there = shown.getOrPut(d) { mutableListOf() }
            while (there.size > parts.size) remove(there.removeAt(there.size - 1).first)
            parts.forEachIndexed { i, p ->
                val r = Rect(p.left, p.top, p.right, p.bottom + below)
                if (i == there.size) {
                    val word = f.text.substring(d.start, d.end)
                    val m = Mark(s).apply { contentDescription = tr("به «$word» شک دارم", "Not sure of “$word”"); setOnClickListener { ask(d) } }
                    there += m to windows.put(m, r)
                } else there[i].let { (m, lp) ->
                    if (lp.x != r.left || lp.y != r.top || lp.width != r.width() || lp.height != r.height()) {
                        lp.x = r.left; lp.y = r.top; lp.width = r.width(); lp.height = r.height()
                        windows.updateViewLayout(m, lp)
                    }
                }
            }
        }
    }

    private fun ask(d: Doubt) {
        val (m, at) = shown[d]?.firstOrNull() ?: return
        if (over || busy) return
        unask()
        val c = Choice(s, f.text.substring(d.start, d.end), d.other) { settle(d, it) }
        c.measure(View.MeasureSpec.UNSPECIFIED, View.MeasureSpec.UNSPECIFIED)
        val wide = if (Build.VERSION.SDK_INT >= 30) windows.maximumWindowMetrics.bounds.width() else s.resources.displayMetrics.widthPixels
        val x = (at.x + m.width / 2 - c.measuredWidth / 2).coerceIn(s.dp(8), maxOf(s.dp(8), wide - c.measuredWidth - s.dp(8)))
        // over the word: under it is the finger, and often the keyboard
        val y = (at.y - c.measuredHeight - s.dp(6)).let { if (it < s.dp(36)) at.y + at.height + s.dp(6) else it }
        c.outside = ::unask
        choice = c
        windows.put(c, Rect(x, y, x + c.measuredWidth, y + c.measuredHeight))
    }

    private fun unask() {
        choice?.let(::remove)
        if (choice != null) until = maxOf(until, SystemClock.uptimeMillis() + 4000)
        choice = null
    }

    private fun settle(d: Doubt, change: Boolean) {
        if (over || busy) return
        busy = true
        round++
        unask()
        clear()
        val (old, now) = if (change) f.swap(d) else "" to ""
        // after a change it is in the list as its own reverse
        if (change) f.doubts.firstOrNull { it.start == d.start }?.let(f::drop) else f.drop(d)
        thread(name = "fix") {
            val ok = !change || runCatching { put(old, now) }.getOrDefault(false)
            Talk.main.post { if (!ok || f.count == 0) close() else { until = SystemClock.uptimeMillis() + wait(); round++; busy = false } }
        }
    }

    private fun clear() {
        for (m in shown.values.flatten()) remove(m.first)
        shown.clear()
    }

    private fun remove(v: View) {
        v.setOnClickListener(null)
        v.animate().alpha(0f).setDuration(180).withEndAction { runCatching { windows.removeViewImmediate(v) } }
    }

    fun close() {
        if (over) return
        over = true
        unask()
        clear()
    }

    private companion object { const val WAIT = 9000 }
}

/** How many doubtful words there are, at the edge of the floating button, where an app does not tell the places of its words. */
@SuppressLint("ViewConstructor")
class Dot(private val s: AccessibilityService, private val n: Int, tapped: () -> Unit) : View(s) {
    private val windows = s.getSystemService(WindowManager::class.java)
    private var there = false
    private val over = Runnable { close() }
    private val paint = Paint(Paint.ANTI_ALIAS_FLAG).apply { textAlign = Paint.Align.CENTER; typeface = resources.getFont(R.font.vazirmatn_bold); textSize = dp(13f) }

    init {
        contentDescription = tr("به $n کلمه شک دارم. بزن تا ببینی.", "I am not sure of $n words. Tap to see them.")
        setOnClickListener { close(); tapped() }
    }

    /** With its middle here, in pixels of the screen. */
    fun open(x: Int, y: Int) {
        val r = dp(20)
        windows.put(this, Rect(x - r, y - r, x + r, y + r))
        there = true
        postDelayed(over, 8000)
    }

    override fun onDraw(c: Canvas) {
        val x = width / 2f
        paint.color = DARK; c.drawCircle(x, x, dp(12.5f), paint)
        paint.color = YELLOW; c.drawCircle(x, x, dp(11f), paint)
        paint.color = DARK
        c.drawText(if (Lang.en) "$n" else "${'۰' + n}", x, x - (paint.ascent() + paint.descent()) / 2, paint)
    }

    fun close() {
        if (!there) return
        there = false
        removeCallbacks(over)
        animate().alpha(0f).setDuration(150).withEndAction { runCatching { windows.removeViewImmediate(this) } }
    }
}
