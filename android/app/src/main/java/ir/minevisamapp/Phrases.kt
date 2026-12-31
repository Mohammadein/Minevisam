package ir.minevisamapp

import android.accessibilityservice.AccessibilityService
import android.annotation.SuppressLint
import android.content.res.ColorStateList
import android.graphics.Color
import android.graphics.PixelFormat
import android.graphics.drawable.ColorDrawable
import android.graphics.drawable.GradientDrawable
import android.graphics.drawable.RippleDrawable
import android.os.Build
import android.os.Bundle
import android.text.Editable
import android.text.TextUtils
import android.text.TextWatcher
import android.util.TypedValue
import android.view.Gravity
import android.view.MotionEvent
import android.view.View
import android.view.ViewGroup.LayoutParams.MATCH_PARENT
import android.view.ViewGroup.LayoutParams.WRAP_CONTENT
import android.view.WindowManager
import android.view.accessibility.AccessibilityManager
import android.view.animation.PathInterpolator
import android.widget.Button
import android.widget.LinearLayout
import android.widget.TextView
import org.json.JSONArray

/** What the user says often, to write it with a tap: [MOST] places, "" for one that is free. */
object Phrases {
    const val MOST = 5

    fun read(s: String): List<String> {
        val a = runCatching { JSONArray(s) }.getOrElse { JSONArray() }
        return List(MOST) { a.optString(it, "") }
    }

    fun write(all: List<String>) = JSONArray(all).toString()
}

/** Something next to the floating button. In a window of its own, like the menu; it goes with the next touch elsewhere. */
@SuppressLint("ViewConstructor", "RtlHardcoded")
abstract class Card(protected val s: AccessibilityService, private val onLeft: Boolean) : LinearLayout(s) {
    private val windows = s.getSystemService(WindowManager::class.java)
    var closed: () -> Unit = {}
    protected var attached = false
        private set
    private var lp: WindowManager.LayoutParams? = null
    private var middle = 0
    private var high = 0
    private val over = Runnable { close() }

    init {
        orientation = VERTICAL
        layoutDirection = Lang.direction
        background = GradientDrawable().apply { setColor(0xFF0E1512.toInt()); cornerRadius = dp(20f); setStroke(dp(1), 0x38FFFFFF) }
        clipToOutline = true
        setPadding(0, dp(4), 0, dp(4))
    }

    /** Beside the button whose inner side is [away] from the edge of the screen and whose middle is at [y]; in pixels. */
    fun open(away: Int, y: Int, wide: Int, high: Int) {
        val w = minOf(dp(270), wide - away - dp(12))
        middle = y
        this.high = high
        measure(MeasureSpec.makeMeasureSpec(w, MeasureSpec.EXACTLY), MeasureSpec.UNSPECIFIED)
        val lp = WindowManager.LayoutParams(w, measuredHeight, away, top(), WindowManager.LayoutParams.TYPE_ACCESSIBILITY_OVERLAY,
            WindowManager.LayoutParams.FLAG_NOT_FOCUSABLE or WindowManager.LayoutParams.FLAG_NOT_TOUCH_MODAL or WindowManager.LayoutParams.FLAG_WATCH_OUTSIDE_TOUCH or
                WindowManager.LayoutParams.FLAG_LAYOUT_IN_SCREEN or WindowManager.LayoutParams.FLAG_LAYOUT_NO_LIMITS, PixelFormat.TRANSLUCENT)
        lp.gravity = Gravity.TOP or if (onLeft) Gravity.LEFT else Gravity.RIGHT
        if (Build.VERSION.SDK_INT >= 28) lp.layoutInDisplayCutoutMode = WindowManager.LayoutParams.LAYOUT_IN_DISPLAY_CUTOUT_MODE_SHORT_EDGES
        if (Build.VERSION.SDK_INT >= 30) lp.fitInsetsTypes = 0
        this.lp = lp
        windows.addView(this, lp)
        attached = true
        // it opens out of the button
        pivotX = if (onLeft) 0f else w.toFloat()
        pivotY = measuredHeight / 2f
        alpha = 0f; scaleX = 0.92f; scaleY = 0.92f
        animate().alpha(1f).scaleX(1f).scaleY(1f).setDuration(200).setInterpolator(PathInterpolator(0.23f, 1f, 0.32f, 1f))
        await()
    }

    private fun top() = (middle - measuredHeight / 2).coerceIn(dp(36), maxOf(dp(36), high - measuredHeight - dp(12)))

    /** Something in it has changed: it takes its new height, and waits again. */
    protected fun stay() {
        val lp = lp ?: return
        if (!attached) return
        measure(MeasureSpec.makeMeasureSpec(lp.width, MeasureSpec.EXACTLY), MeasureSpec.UNSPECIFIED)
        if (lp.height != measuredHeight) { lp.height = measuredHeight; windows.updateViewLayout(this, lp) }
        await()
    }

    protected fun rule() = addView(View(s).apply { background = ColorDrawable(0x24FFFFFF) }, LayoutParams(MATCH_PARENT, 1).apply { setMargins(dp(16), 0, dp(16), 0) })

    protected fun touch() = RippleDrawable(ColorStateList.valueOf(0x40FFFFFF), null, ColorDrawable(-1))

    protected fun TextView.look(sp: Float, font: Int) {
        typeface = resources.getFont(font)
        setTextSize(TypedValue.COMPLEX_UNIT_SP, sp)
        setTextColor(Color.WHITE)
    }

    private fun await() {
        removeCallbacks(over)
        val long = if (Build.VERSION.SDK_INT >= 29) s.getSystemService(AccessibilityManager::class.java).getRecommendedTimeoutMillis(WAIT, AccessibilityManager.FLAG_CONTENT_CONTROLS or AccessibilityManager.FLAG_CONTENT_TEXT) else WAIT
        postDelayed(over, long.toLong())
    }

    fun close() {
        if (!attached) return
        attached = false
        removeCallbacks(over)
        closed()
        animate().alpha(0f).setDuration(90).withEndAction { windows.removeViewImmediate(this) }
    }

    @SuppressLint("ClickableViewAccessibility")
    override fun onTouchEvent(e: MotionEvent): Boolean {
        if (e.actionMasked == MotionEvent.ACTION_OUTSIDE) close()
        return true
    }

    private companion object { const val WAIT = 10_000 }
}

/** The user's phrases, to choose one. */
@SuppressLint("ViewConstructor")
class PhraseList(s: AccessibilityService, onLeft: Boolean, all: List<String>, act: (String) -> Unit) : Card(s, onLeft) {
    init {
        for ((i, t) in all.withIndex()) {
            if (i > 0) rule()
            addView(object : TextView(s) { override fun getAccessibilityClassName(): CharSequence = Button::class.java.name }.apply {
                look(15f, R.font.vazirmatn_medium)
                text = t.replace('\n', ' ')
                maxLines = 2
                ellipsize = TextUtils.TruncateAt.END
                gravity = Gravity.CENTER_VERTICAL or Gravity.START
                textDirection = TEXT_DIRECTION_FIRST_STRONG
                textAlignment = TEXT_ALIGNMENT_VIEW_START
                minHeight = dp(48)
                setPadding(dp(16), dp(8), dp(16), dp(8))
                background = touch()
                setOnClickListener { if (attached) { close(); act(t) } }
            }, LayoutParams(MATCH_PARENT, WRAP_CONTENT))
        }
    }
}

/** Five fields; what is typed is kept at once. */
class PhrasesActivity : Page() {
    override fun onCreate(state: Bundle?) {
        super.onCreate(state)
        val settings = Settings(this)
        val all = Phrases.read(settings.phrases).toMutableList()
        val examples = if (Lang.en) listOf("Hi, how are you?", "I'll call you back in a minute.") else listOf("سلام، چطوری؟ خوبی؟", "چند دقیقه دیگه بهت زنگ می‌زنم.")
        val page = column(
            title(tr("عبارت‌های پرکاربرد", "Phrases I use a lot")),
            column(
                label(tr("چیزهایی رو که زیاد می‌گی اینجا بنویس، تا ۵ تا. بعد دکمهٔ شناور رو نگه دار، ستاره رو بزن و یکی رو انتخاب کن؛ همون‌جا که داری می‌نویسی میاد.",
                    "Write what you say often here, up to 5. Then hold the floating button, tap the star and choose one; it is written where you are."), 15f, R.color.mut),
                *Array(Phrases.MOST) { i ->
                    val n = String.format(Lang.locale, "%d", i + 1)
                    LinearLayout(this).apply {
                        gravity = Gravity.CENTER_VERTICAL
                        addView(label(n, 16f, R.color.mut, weight = 600).apply { importantForAccessibility = View.IMPORTANT_FOR_ACCESSIBILITY_NO }, LinearLayout.LayoutParams(dp(24), WRAP_CONTENT))
                        addView(field(examples.getOrElse(i) { "" }).apply {
                            contentDescription = tr("عبارت ", "Phrase ") + n
                            maxLines = 3
                            minHeight = dp(52)
                            pad(14, 9, 14, 9)
                            setText(all[i])
                            addTextChangedListener(object : TextWatcher {
                                override fun afterTextChanged(e: Editable) { all[i] = e.toString().trim(); settings.phrases = Phrases.write(all) }
                                override fun beforeTextChanged(s: CharSequence, a: Int, b: Int, c: Int) {}
                                override fun onTextChanged(s: CharSequence, a: Int, b: Int, c: Int) {}
                            })
                        }, LinearLayout.LayoutParams(0, WRAP_CONTENT, 1f))
                        layoutParams = size(MATCH_PARENT, WRAP_CONTENT, top = if (i == 0) 16 else 10)
                    }
                },
                label(tr("از «سابقهٔ گفته‌ها» هم می‌تونی با زدن ستاره، یه گفته رو بیاری اینجا.", "In “What I said”, the star brings something you said here, too."), 14f, R.color.mut).apply { layoutParams = size(MATCH_PARENT, WRAP_CONTENT, top = 16) },
            ).apply { pad(24, 6, 24, 28) },
        )
        // do not open the keyboard at once
        page.isFocusableInTouchMode = true
        show(page)
        page.requestFocus()
    }
}
