package ir.minevisamapp

import android.animation.AnimatorInflater
import android.animation.ValueAnimator
import android.annotation.SuppressLint
import android.app.Activity
import android.app.Dialog
import android.content.ClipData
import android.content.ClipboardManager
import android.content.Context
import android.content.Intent
import android.content.res.ColorStateList
import android.content.res.Configuration
import android.graphics.Canvas
import android.graphics.Paint
import android.graphics.Typeface
import android.graphics.drawable.ColorDrawable
import android.graphics.drawable.Drawable
import android.graphics.drawable.GradientDrawable
import android.graphics.drawable.RippleDrawable
import android.net.Uri
import android.os.Build
import android.os.Bundle
import android.util.TypedValue
import android.view.Gravity
import android.view.View
import android.view.ViewGroup
import android.view.ViewGroup.LayoutParams.MATCH_PARENT
import android.view.ViewGroup.LayoutParams.WRAP_CONTENT
import android.view.WindowInsets
import android.view.accessibility.AccessibilityNodeInfo
import android.view.animation.PathInterpolator
import android.widget.Button
import android.widget.CompoundButton
import android.widget.EditText
import android.widget.FrameLayout
import android.widget.ImageView
import android.widget.LinearLayout
import android.widget.RadioButton
import android.widget.ScrollView
import android.widget.Switch
import android.widget.TextView

/** The opening animation of the website. */
const val INTRO = "https://minevisamapp.ir/#intro"

/** The curve of everything that opens, slides or folds. */
val EASE = PathInterpolator(0.32f, 0.72f, 0f, 1f)

fun View.dp(v: Float) = v * resources.displayMetrics.density
fun View.dp(v: Int) = (v * resources.displayMetrics.density + 0.5f).toInt()

/** A scrolling page, and what the app's pages are built from. */
abstract class Page : Activity() {
    /** Covers the page; things that float over it go in here. */
    protected lateinit var root: FrameLayout
        private set

    private val shownIn by lazy { Lang.en to Settings(this).theme }

    override fun attachBaseContext(c: Context) {
        super.attachBaseContext(c)
        // the page is as its language is read, whatever the phone's language is
        applyOverrideConfiguration(Configuration().apply {
            setLocale(Lang.locale)
            when (Settings(c).theme) {
                "dark" -> uiMode = Configuration.UI_MODE_NIGHT_YES
                "light" -> uiMode = Configuration.UI_MODE_NIGHT_NO
            }
        })
    }

    override fun onResume() {
        super.onResume()
        if (shownIn != Lang.en to Settings(this).theme) recreate()
    }

    /** Changes the language of the app. */
    protected fun speak(language: String) {
        if (Settings(this).appLanguage == language) return
        Settings(this).appLanguage = language
        Lang.en = language == "en"
        recreate()
    }

    override fun onCreate(state: Bundle?) {
        super.onCreate(state)
        shownIn
        root = FrameLayout(this).apply { layoutDirection = Lang.direction }
        // from Android 15 on the app is drawn under the system bars and the keyboard
        if (Build.VERSION.SDK_INT >= 30) root.setOnApplyWindowInsetsListener { v, i ->
            val b = i.getInsets(WindowInsets.Type.systemBars() or WindowInsets.Type.ime() or WindowInsets.Type.displayCutout())
            v.setPadding(b.left, b.top, b.right, b.bottom)
            WindowInsets.CONSUMED
        }
        setContentView(root)
    }

    /** [still]: its parts come by themselves. */
    protected fun show(page: View, still: Boolean = false) {
        root.removeAllViews()
        root.addView(ScrollView(this).apply {
            isFillViewport = true
            addView(page)
        }, FrameLayout.LayoutParams(MATCH_PARENT, MATCH_PARENT))
        if (still) return
        page.alpha = 0f
        page.animate().alpha(1f).setDuration(220)
    }

    /**
     * The first look at a page, as on the website: one after the other from the side where reading begins, with less and less between
     * them; and the lines above the rows are drawn.
     */
    protected fun arrive(rows: List<View>) {
        val from = root.dp(if (Lang.en) -18f else 18f)
        // they come out of the page's margin
        for (r in rows) { (r as? ViewGroup)?.clipChildren = false; (r.parent as ViewGroup).run { clipChildren = false; clipToPadding = false } }
        for ((i, row) in rows.filter { it.visibility == View.VISIBLE }.withIndex()) {
            val after = 400L + 2 * AFTER[minOf(i, AFTER.size - 1)]
            fun come(v: View) {
                v.alpha = 0f; v.translationX = from
                v.animate().alpha(1f).translationX(0f).setStartDelay(after).setDuration(600).setInterpolator(OUT)
            }
            if (row !is LinearLayout || row.childCount < 2 || row.getChildAt(0).background !is ColorDrawable) { come(row); continue }
            row.getChildAt(0).run {
                scaleX = 0f
                addOnLayoutChangeListener { v, l, _, r, _, _, _, _, _ -> v.pivotX = if (Lang.en) 0f else (r - l).toFloat() }
                animate().scaleX(1f).setStartDelay(after - 50).setDuration(900).setInterpolator(OUT)
            }
            for (k in 1 until row.childCount) come(row.getChildAt(k))
        }
    }

    protected fun dp(v: Int) = root.dp(v)
    protected fun View.pad(start: Int, top: Int, end: Int, bottom: Int) = setPaddingRelative(dp(start), dp(top), dp(end), dp(bottom))
    protected fun size(w: Int, h: Int, top: Int = 0, side: Int = 0, bottom: Int = 0) = LinearLayout.LayoutParams(if (w > 0) dp(w) else w, if (h > 0) dp(h) else h).apply {
        setMargins(dp(side), dp(top), dp(side), dp(bottom))
    }

    protected fun column(vararg views: View) = LinearLayout(this).apply {
        orientation = LinearLayout.VERTICAL
        for (v in views) addView(v, v.layoutParams ?: LinearLayout.LayoutParams(MATCH_PARENT, WRAP_CONTENT))
    }

    /** The way back, and the name of the page. */
    protected fun title(name: String) = LinearLayout(this).apply {
        gravity = Gravity.CENTER_VERTICAL
        pad(10, 12, 24, 0)
        addView(iconButton(R.drawable.ic_back, tr("برگشت", "Back"), R.color.fg) { finish() }.apply { if (Lang.en) scaleX = -1f }, LinearLayout.LayoutParams(dp(48), dp(48)).apply { marginEnd = dp(10) })
        addView(label(name, 17f, weight = 700).apply { if (Build.VERSION.SDK_INT >= 28) isAccessibilityHeading = true })
    }

    /** [mirrored]: it points along the lines, so English turns it around. */
    protected fun icon(id: Int, color: Int, mirrored: Boolean = false) = ImageView(this).apply {
        setImageResource(id)
        imageTintList = ColorStateList.valueOf(getColor(color))
        if (mirrored && Lang.en) scaleX = -1f
    }

    protected fun iconButton(icon: Int, name: String, color: Int, act: () -> Unit) = ImageView(this).apply {
        setImageResource(icon)
        imageTintList = ColorStateList.valueOf(getColor(color))
        scaleType = ImageView.ScaleType.CENTER
        contentDescription = name
        background = RippleDrawable(ColorStateList.valueOf(RIPPLE), null, null)
        setOnClickListener { act() }
    }

    /** [line]: the height of a line, as a part of the size of the text. */
    protected fun label(t: String, sp: Float, color: Int = R.color.fg, weight: Int = 400, line: Float = 1.7f) = TextView(this).apply {
        text = t
        textAlignment = View.TEXT_ALIGNMENT_VIEW_START // Latin names stand where the Persian ones do
        look(sp, color, weight, line)
    }

    protected fun TextView.look(sp: Float, color: Int = R.color.fg, weight: Int = 400, line: Float = 1.7f) {
        typeface = weight(weight)
        setTextSize(TypedValue.COMPLEX_UNIT_SP, sp)
        setTextColor(getColor(color))
        val m = paint.fontMetrics
        includeFontPadding = false
        setLineSpacing(textSize * line - (m.descent - m.ascent), 1f)
    }

    protected fun weight(w: Int): Typeface = resources.getFont(when (w) {
        300 -> R.font.vazirmatn_light
        500 -> R.font.vazirmatn_medium
        600 -> R.font.vazirmatn_semibold
        700 -> R.font.vazirmatn_bold
        else -> R.font.vazirmatn_regular
    })

    private fun button(t: String, icon: Int = 0) = Lone(this, if (icon == 0) null else getDrawable(icon)).apply {
        text = t
        gravity = Gravity.CENTER
        isClickable = true
        isFocusable = true
    }

    /** Something to type in. */
    protected fun field(example: String) = EditText(this).apply {
        hint = example
        typeface = weight(400)
        setTextSize(TypedValue.COMPLEX_UNIT_SP, 16f)
        setTextColor(getColor(R.color.fg))
        setHintTextColor(getColor(R.color.mut))
        textAlignment = View.TEXT_ALIGNMENT_VIEW_START
        gravity = Gravity.CENTER_VERTICAL or Gravity.START
        background = GradientDrawable().apply { setColor(getColor(R.color.bg)); cornerRadius = dp(14).toFloat(); setStroke(dp(1), getColor(R.color.off)) }
        pad(14, 0, 14, 0)
    }

    /** The one main button. */
    protected fun go(t: String, icon: Int = 0, act: () -> Unit) = button(t, icon).apply {
        look(17f, R.color.bg, 700)
        val shape = GradientDrawable().apply { setColor(getColor(R.color.fg)); cornerRadius = dp(28).toFloat() }
        background = RippleDrawable(ColorStateList.valueOf(RIPPLE), shape, null)
        stateListAnimator = AnimatorInflater.loadStateListAnimator(context, R.animator.press)
        minHeight = dp(56)
        pad(if (icon == 0) 20 else 54, 6, 20, 6)
        layoutParams = size(MATCH_PARENT, WRAP_CONTENT, top = 14, bottom = 4)
        setOnClickListener { act() }
    }

    /** The button under it, that only is a word. */
    protected fun quiet(t: String, icon: Int = 0, act: () -> Unit) = button(t, icon).apply {
        if (icon != 0) pad(34, 0, 0, 0)
        look(16f, weight = 600)
        background = RippleDrawable(ColorStateList.valueOf(RIPPLE), null, GradientDrawable().apply { setColor(-1); cornerRadius = dp(25).toFloat() })
        minHeight = dp(50)
        layoutParams = size(MATCH_PARENT, WRAP_CONTENT)
        setOnClickListener { act() }
    }

    /** A small button with a frame, for what can be done with a text. */
    protected fun pill(t: String, icon: Int, act: () -> Unit) = label(t, 15f, weight = 600).apply {
        gravity = Gravity.CENTER
        minHeight = dp(44)
        pad(16, 0, 18, 0)
        compoundDrawablePadding = dp(8)
        background = RippleDrawable(ColorStateList.valueOf(RIPPLE), GradientDrawable().apply { setColor(getColor(R.color.bg)); cornerRadius = dp(22).toFloat(); setStroke(dp(1), getColor(R.color.off)) }, null)
        compoundDrawableTintList = ColorStateList.valueOf(getColor(R.color.fg))
        setCompoundDrawablesRelativeWithIntrinsicBounds(icon, 0, 0, 0)
        layoutParams = LinearLayout.LayoutParams(WRAP_CONTENT, WRAP_CONTENT)
        setOnClickListener { act() }
    }

    protected fun link(t: String, act: () -> Unit) = Link(this).apply {
        text = t
        look(15f, weight = 600)
        rule = getColor(R.color.mut)
        gravity = Gravity.CENTER_VERTICAL
        minHeight = dp(48)
        layoutParams = LinearLayout.LayoutParams(WRAP_CONTENT, WRAP_CONTENT)
        setOnClickListener { act() }
    }

    /** What was just done, with five seconds to take it back. */
    protected fun offer(t: String, act: String = tr("برگردان", "Undo"), back: (() -> Unit)? = null) {
        undo?.let(root::removeView)
        val bar = LinearLayout(this).apply {
            gravity = Gravity.CENTER_VERTICAL
            minimumHeight = dp(52)
            pad(22, 0, 12, 0)
            background = GradientDrawable().apply { setColor(getColor(R.color.fg)); cornerRadius = dp(26).toFloat() }
            accessibilityLiveRegion = View.ACCESSIBILITY_LIVE_REGION_POLITE
            addView(label(t, 15f, R.color.bg), LinearLayout.LayoutParams(0, WRAP_CONTENT, 1f))
        }
        fun close() { root.removeView(bar); if (undo === bar) undo = null }
        if (back != null) bar.addView((quiet(act) { back(); close() } as TextView).apply { look(15f, R.color.bg, 700); pad(10, 0, 10, 0) }, LinearLayout.LayoutParams(WRAP_CONTENT, dp(48)))
        undo = bar
        root.addView(bar, FrameLayout.LayoutParams(MATCH_PARENT, WRAP_CONTENT, Gravity.BOTTOM).apply { setMargins(dp(16), 0, dp(16), dp(16)) })
        bar.postDelayed(::close, if (back != null) 5000 else 2000)
    }
    private var undo: View? = null

    // ---- texts and their translations

    protected fun copy(t: String) {
        getSystemService(ClipboardManager::class.java).setPrimaryClip(ClipData.newPlainText("", t))
        offer(tr("کپی شد", "Copied"))
    }

    protected fun percent(x: Float) = String.format(Lang.locale, "%d", (x * 100).toInt()) + tr("\u200F٪", "%")

    /** Each language from its own side. */
    protected fun turn(v: TextView, t: String) {
        v.textDirection = if (Papers.isPersian(t)) View.TEXT_DIRECTION_RTL else View.TEXT_DIRECTION_LTR
        v.textAlignment = View.TEXT_ALIGNMENT_TEXT_START
    }

    /** Room for a translation, to be filled by [put]: beside a green line. */
    protected fun translation() = LinearLayout(this).apply {
        visibility = View.GONE
        pad(0, 0, 0, 20)
        addView(View(context).apply { background = GradientDrawable().apply { setColor(getColor(R.color.on)); cornerRadius = dp(2).toFloat() } }, LinearLayout.LayoutParams(dp(3), MATCH_PARENT))
        addView(label("", 17f, line = 1.75f).apply { pad(13, 0, 13, 0); setTextIsSelectable(true) }, LinearLayout.LayoutParams(0, WRAP_CONTENT, 1f))
    }

    protected fun put(v: View, t: String) {
        val text = (v as LinearLayout).getChildAt(1) as TextView
        v.visibility = if (t.isEmpty()) View.GONE else View.VISIBLE
        if (text.text.toString() == t) return
        v.layoutDirection = if (Papers.isPersian(t)) View.LAYOUT_DIRECTION_RTL else View.LAYOUT_DIRECTION_LTR
        turn(text, t)
        text.text = t
    }

    /** The translation of a short text, under it. */
    protected inner class Under : LinearLayout(this@Page) {
        private var now: Translated? = null
        private val how = label("", 14f, R.color.mut).apply { accessibilityLiveRegion = View.ACCESSIBILITY_LIVE_REGION_POLITE }
        private val copy = iconButton(R.drawable.ic_copy, tr("کپی ترجمه", "Copy translation"), R.color.fg) { now?.let { copy(it.translation) } }
        private val text = translation()

        init {
            orientation = VERTICAL
            visibility = GONE
            addView(text)
            addView(LinearLayout(context).apply {
                gravity = Gravity.CENTER_VERTICAL
                minimumHeight = dp(48)
                addView(how, LayoutParams(0, WRAP_CONTENT, 1f))
                addView(copy, LayoutParams(dp(48), dp(48)))
            })
        }

        fun show(t: Translated?) {
            now = t
            visibility = if (t == null) GONE else VISIBLE
            if (t == null) return
            put(text, t.translation)
            text.setPaddingRelative(0, 0, 0, 0)
            how.text = if (t.failed) tr("نتونستم ترجمه‌اش کنم. دوباره امتحان کن.", "I could not translate it. Try again.") else if (t.done) tr("ترجمه‌ست؛ ممکنه اشتباه داشته باشه.", "A translation; it may contain mistakes.") else tr("دارم ترجمه می‌کنم…", "Translating…")
            copy.visibility = if (t.done) VISIBLE else GONE
        }
    }

    // ---- rows of settings

    /** Explains the row above it. */
    protected fun note(t: String) = label(t, 14f, R.color.mut, line = 1.65f).apply { pad(0, 0, 0, 16) }

    protected fun rule() = View(this).apply {
        setBackgroundColor(getColor(R.color.rule))
        layoutParams = LinearLayout.LayoutParams(MATCH_PARENT, maxOf(1, dp(1)))
    }

    /** The floating button with its menu open, and [says] at its side. */
    protected fun menuCard(settings: Settings, shape: MenuShape, says: TextView) = LinearLayout(this).apply {
        gravity = Gravity.CENTER_VERTICAL
        background = GradientDrawable().apply { setColor(getColor(R.color.rule)); cornerRadius = dp(20).toFloat() }
        // the button stands at the side of the screen where the user has put it
        layoutDirection = if (settings.onLeft) View.LAYOUT_DIRECTION_LTR else View.LAYOUT_DIRECTION_RTL
        addView(shape)
        addView(says.apply { pad(8, 0, 20, 0); textDirection = if (Lang.en) View.TEXT_DIRECTION_LTR else View.TEXT_DIRECTION_RTL; textAlignment = View.TEXT_ALIGNMENT_TEXT_START }, LinearLayout.LayoutParams(0, WRAP_CONTENT, 1f))
    }

    protected fun menuCard(settings: Settings, text: String) = menuCard(settings, MenuShape(this, settings), label(text, 16f)).apply { layoutParams = size(MATCH_PARENT, WRAP_CONTENT, bottom = 12) }

    /** In the user's browser: the app itself does not go online. */
    protected fun browse(address: String) = runCatching { startActivity(Intent(Intent.ACTION_VIEW, Uri.parse(address))) }
        .onFailure { offer(tr("مرورگر باز نشد.", "The browser did not open.")) }.isSuccess

    /** A line, and under it the row. */
    protected fun ruled(row: View) = column(rule(), row)

    /** [icon]: what belongs to it, of design/icons; 0: none. */
    private fun line(icon: Int, title: String, height: Int, act: () -> Unit) = LinearLayout(this).apply {
        gravity = Gravity.CENTER_VERTICAL
        minimumHeight = dp(height)
        background = RippleDrawable(ColorStateList.valueOf(RIPPLE), null, GradientDrawable().apply { setColor(-1) })
        if (icon != 0) addView(icon(icon, R.color.fg), LinearLayout.LayoutParams(dp(22), dp(22)).apply { marginEnd = dp(12) })
        addView(label(title, 16f, weight = 500), LinearLayout.LayoutParams(0, WRAP_CONTENT, 1f).apply { marginEnd = dp(12) })
        setOnClickListener { act() }
    }

    /** Leads somewhere; the second is its value, to change later. */
    protected fun row(icon: Int, title: String, value: String = "", act: () -> Unit): Pair<View, TextView> {
        val v = label(value, 15f, R.color.mut)
        return line(icon, title, 57, act).apply {
            addView(v, LinearLayout.LayoutParams(WRAP_CONTENT, WRAP_CONTENT).apply { marginEnd = dp(12) })
            addView(icon(R.drawable.ic_chevron, R.color.fg, mirrored = true), LinearLayout.LayoutParams(dp(20), dp(20)))
        } to v
    }

    protected fun toggle(icon: Int, title: String, on: Boolean, act: (Toggle) -> Unit): Pair<View, Toggle> {
        val t = Toggle(this).apply { isChecked = on; jumpDrawablesToCurrentState(); importantForAccessibility = View.IMPORTANT_FOR_ACCESSIBILITY_NO }
        return line(icon, title, 57) { act(t) }.apply {
            addView(t)
            says(title, Switch::class.java) { t.isChecked }
        } to t
    }

    /** One of a few choices. */
    protected fun choice(title: String, on: Boolean, act: () -> Unit) = line(0, title, 59, act).apply {
        (getChildAt(0) as TextView).setTextSize(TypedValue.COMPLEX_UNIT_SP, 17f)
        addView(View(this@Page).apply {
            background = GradientDrawable().apply { shape = GradientDrawable.OVAL; setStroke(dp(if (on) 7 else 2), getColor(if (on) R.color.on else R.color.off)) }
        }, LinearLayout.LayoutParams(dp(24), dp(24)))
        says(title, RadioButton::class.java) { on }
    }

    /** What a screen reader tells about a row that is one control. */
    private fun View.says(name: String, kind: Class<*>, checked: () -> Boolean) {
        contentDescription = name
        accessibilityDelegate = object : View.AccessibilityDelegate() {
            @Suppress("DEPRECATION")
            override fun onInitializeAccessibilityNodeInfo(v: View, i: AccessibilityNodeInfo) {
                super.onInitializeAccessibilityNodeInfo(v, i)
                i.className = kind.name
                i.isCheckable = true
                i.isChecked = checked()
            }
        }
    }

    protected companion object {
        const val RIPPLE = 0x337F8D85
        private val AFTER = longArrayOf(0, 50, 90, 130, 160, 190, 210, 230, 240)
        private val OUT = PathInterpolator(0.23f, 1f, 0.32f, 1f)
        val CAUTION get() = tr("ترجمه ممکنه اشتباه داشته باشه؛ جاهای مهم رو با متن اصلی مقایسه کن.", "Translations can contain mistakes: compare what matters with the original.")
    }
}

/** A button whose picture stands right beside the text, and not at the edge; the room for it is in the padding. */
@SuppressLint("ViewConstructor", "AppCompatCustomView")
class Lone(c: Context, private val picture: Drawable?) : Button(c, null, 0) {
    override fun onDraw(c: Canvas) {
        super.onDraw(c)
        val p = picture ?: return
        val l = layout ?: return
        val wide = (0 until l.lineCount).maxOf { l.getLineWidth(it) }
        val middle = (compoundPaddingLeft + width - compoundPaddingRight) / 2f
        val side = dp(22)
        val x = (if (layoutDirection == LAYOUT_DIRECTION_RTL) middle + wide / 2 + dp(12) else middle - wide / 2 - dp(12) - side).toInt()
        val y = (height - side) / 2
        p.setTint(currentTextColor)
        p.setBounds(x, y, x + side, y + side)
        p.draw(c)
    }
}

/** Text with a thin line under it. */
@SuppressLint("AppCompatCustomView")
class Link(c: Context) : TextView(c) {
    private val pen = Paint()
    var rule: Int
        get() = pen.color
        set(v) { pen.color = v }

    override fun getAccessibilityClassName(): CharSequence = Button::class.java.name

    override fun onDraw(c: Canvas) {
        super.onDraw(c)
        val y = baseline + dp(8f)
        c.drawRect(0f, y, width.toFloat(), y + dp(1f), pen)
    }
}

/** A switch; on is at the end of the line. */
class Toggle(c: Context) : CompoundButton(c) {
    private val paint = Paint(Paint.ANTI_ALIAS_FLAG)
    private var at = 0f
    private var move: ValueAnimator? = null

    init {
        isClickable = false
        isFocusable = false
        background = null
    }

    override fun setChecked(on: Boolean) {
        val was = isChecked
        super.setChecked(on)
        if (was == on) return
        move?.cancel()
        move = ValueAnimator.ofFloat(at, if (on) 1f else 0f).apply {
            duration = 240
            interpolator = EASE
            addUpdateListener { at = it.animatedValue as Float; invalidate() }
            start()
        }
    }

    override fun jumpDrawablesToCurrentState() {
        super.jumpDrawablesToCurrentState()
        move?.cancel()
        at = if (isChecked) 1f else 0f
        invalidate()
    }

    override fun getAccessibilityClassName(): CharSequence = Switch::class.java.name
    override fun onMeasure(w: Int, h: Int) = setMeasuredDimension(dp(48), dp(28))

    override fun onDraw(c: Canvas) {
        val h = height.toFloat()
        paint.color = blend(context.getColor(R.color.off), context.getColor(R.color.on), at)
        c.drawRoundRect(0f, 0f, width.toFloat(), h, h / 2, h / 2, paint)
        paint.color = -1
        val on = if (layoutDirection == LAYOUT_DIRECTION_RTL) 1 - at else at
        c.drawCircle(mix(h / 2, width - h / 2, on), h / 2, dp(11f), paint)
    }

    private fun blend(a: Int, b: Int, t: Float): Int {
        fun part(s: Int) = mix((a shr s and 255).toFloat(), (b shr s and 255).toFloat(), t).toInt() shl s
        return -0x1000000 or part(16) or part(8) or part(0)
    }
}

/** One after the other, and on a new line where there is no more room. */
@SuppressLint("ViewConstructor")
class Flow(c: Context, private val gap: Int) : ViewGroup(c) {
    private fun place(width: Int, at: (View, Int, Int) -> Unit): Int {
        var x = 0; var y = 0; var high = 0
        for (i in 0 until childCount) {
            val v = getChildAt(i)
            if (v.visibility == GONE) continue
            if (x > 0 && x + v.measuredWidth > width) { x = 0; y += high + gap; high = 0 }
            at(v, x, y)
            x += v.measuredWidth + gap
            high = maxOf(high, v.measuredHeight)
        }
        return y + high
    }

    override fun onMeasure(w: Int, h: Int) {
        val room = MeasureSpec.getSize(w) - paddingLeft - paddingRight
        for (i in 0 until childCount) getChildAt(i).measure(MeasureSpec.makeMeasureSpec(room, MeasureSpec.AT_MOST), MeasureSpec.UNSPECIFIED)
        setMeasuredDimension(MeasureSpec.getSize(w), place(room) { _, _, _ -> } + paddingTop + paddingBottom)
    }

    override fun onLayout(changed: Boolean, l: Int, t: Int, r: Int, b: Int) {
        val room = width - paddingLeft - paddingRight
        place(room) { v, x, y ->
            val left = paddingLeft + if (layoutDirection == LAYOUT_DIRECTION_RTL) room - x - v.measuredWidth else x
            v.layout(left, paddingTop + y, left + v.measuredWidth, paddingTop + y + v.measuredHeight)
        }
    }
}

/** Shows [child] as far as it is open. */
@SuppressLint("ViewConstructor")
class Fold(c: Context, private val child: View) : FrameLayout(c) {
    private var at = 0f
    private var move: ValueAnimator? = null
    private var isOpen = false

    init { addView(child); child.visibility = INVISIBLE; child.alpha = 0f }

    fun open(on: Boolean, animate: Boolean) {
        if (on == isOpen) return
        isOpen = on
        move?.cancel()
        if (on) child.visibility = VISIBLE
        val to = if (on) 1f else 0f
        fun set(v: Float) {
            at = v
            if (v == 0f && !on) child.visibility = INVISIBLE
            requestLayout()
        }
        if (!animate) { child.alpha = to; return set(to) }
        child.animate().alpha(to).setDuration(250)
        move = ValueAnimator.ofFloat(at, to).apply {
            duration = 380
            interpolator = EASE
            addUpdateListener { set(it.animatedValue as Float) }
            start()
        }
    }

    override fun onMeasure(w: Int, h: Int) {
        child.measure(w, MeasureSpec.makeMeasureSpec(0, MeasureSpec.UNSPECIFIED))
        setMeasuredDimension(MeasureSpec.getSize(w), (child.measuredHeight * at).toInt())
    }

    override fun onLayout(changed: Boolean, l: Int, t: Int, r: Int, b: Int) = child.layout(0, 0, r - l, child.measuredHeight)
}

/** Comes up from the bottom of the screen over a shade. */
class Sheet(c: Context, content: View) : Dialog(c, R.style.Sheet) {
    private val shade = View(c).apply { setBackgroundColor(c.getColor(R.color.scrim)); alpha = 0f; setOnClickListener { dismiss() } }
    private val sheet = object : ScrollView(c) {
        override fun onMeasure(w: Int, h: Int) = super.onMeasure(w, MeasureSpec.makeMeasureSpec((MeasureSpec.getSize(h) * 0.92f).toInt(), MeasureSpec.AT_MOST))
    }
    private var leaving = false

    init {
        val r = sheet.dp(28f)
        sheet.background = GradientDrawable().apply { setColor(c.getColor(R.color.bg)); cornerRadii = floatArrayOf(r, r, r, r, 0f, 0f, 0f, 0f) }
        sheet.isClickable = true
        sheet.addView(content)
        val all = FrameLayout(c).apply {
            layoutDirection = Lang.direction
            addView(shade, FrameLayout.LayoutParams(MATCH_PARENT, MATCH_PARENT))
            addView(sheet, FrameLayout.LayoutParams(MATCH_PARENT, WRAP_CONTENT, Gravity.BOTTOM))
        }
        if (Build.VERSION.SDK_INT >= 30) all.setOnApplyWindowInsetsListener { _, i ->
            val b = i.getInsets(WindowInsets.Type.systemBars() or WindowInsets.Type.ime() or WindowInsets.Type.displayCutout())
            sheet.setPadding(b.left, 0, b.right, b.bottom)
            WindowInsets.CONSUMED
        }
        setContentView(all, FrameLayout.LayoutParams(MATCH_PARENT, MATCH_PARENT))
        window?.setLayout(MATCH_PARENT, MATCH_PARENT)
        sheet.visibility = View.INVISIBLE
        sheet.post {
            sheet.translationY = sheet.height.toFloat()
            sheet.visibility = View.VISIBLE
            sheet.animate().translationY(0f).setDuration(320).setInterpolator(EASE)
            shade.animate().alpha(1f).setDuration(220)
        }
    }

    override fun dismiss() {
        if (leaving) return
        leaving = true
        shade.animate().alpha(0f).setDuration(220)
        sheet.animate().translationY(sheet.height.toFloat()).setDuration(260).setInterpolator(EASE).withEndAction(::gone)
    }

    /** At once: the page under it goes away. */
    fun gone() { leaving = true; super.dismiss() }
}
