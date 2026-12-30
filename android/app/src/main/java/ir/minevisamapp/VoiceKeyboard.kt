package ir.minevisamapp

import android.Manifest
import android.annotation.SuppressLint
import android.content.Context
import android.content.Intent
import android.content.pm.PackageManager
import android.content.res.ColorStateList
import android.graphics.drawable.GradientDrawable
import android.graphics.drawable.RippleDrawable
import android.inputmethodservice.InputMethodService
import android.os.Build
import android.util.TypedValue
import android.view.Gravity
import android.view.HapticFeedbackConstants
import android.view.KeyEvent
import android.view.MotionEvent
import android.view.View
import android.view.WindowInsets
import android.view.inputmethod.EditorInfo
import android.view.inputmethod.InputMethodManager
import android.widget.ImageView
import android.widget.LinearLayout
import android.widget.TextView

/** A keyboard with one big button for the voice: the way to dictate without the accessibility permission. */
class VoiceKeyboard : InputMethodService(), Talk.Ui, Caret {
    private val talk = Talk(this, this)
    private var button: TalkButton? = null
    private var shownIn = false
    @Volatile override var field: Any? = null
        private set
    override val hasField get() = field != null && shown

    // ---- the field

    override fun onStartInput(e: EditorInfo, restarting: Boolean) {
        super.onStartInput(e, restarting)
        field = if (wantsText(e)) "${e.packageName}/${e.fieldId}" else null
    }

    override fun onFinishInput() {
        super.onFinishInput()
        field = null
    }

    override fun before(n: Int): CharSequence? = currentInputConnection?.getTextBeforeCursor(n, 0)

    override fun replace(back: Int, add: String) {
        val c = currentInputConnection ?: return
        c.beginBatchEdit()
        c.finishComposingText()
        if (back > 0) c.deleteSurroundingText(back, 0)
        if (add.isNotEmpty()) c.commitText(add, 1)
        c.endBatchEdit()
    }

    override fun onStartInputView(e: EditorInfo, restarting: Boolean) {
        super.onStartInputView(e, restarting)
        shown = true
        if (shownIn != Lang.en) setInputView(onCreateInputView())
        ButtonService.instance?.refresh()
        if (!talk.busy) button?.message = if (field != null) "" else tr("من اینجا فقط متن می‌نویسم، نه رمز و عدد.", "I only write text here, no passwords or numbers.")
    }

    override fun onFinishInputView(finishing: Boolean) {
        super.onFinishInputView(finishing)
        shown = false
        ButtonService.instance?.refresh()
        talk.stop()
    }

    override fun onDestroy() {
        shown = false
        talk.stop()
        super.onDestroy()
    }

    override fun onEvaluateFullscreenMode() = false

    // ---- dictation

    private fun toggle() {
        when {
            talk.busy -> talk.stop()
            checkSelfPermission(Manifest.permission.RECORD_AUDIO) != PackageManager.PERMISSION_GRANTED -> openApp()
            field != null -> talk.start(CaretWriter(this))
        }
    }

    override fun state(s: Talk.State) { button?.state = s }

    override fun say(t: String) { button?.message = t }

    private fun openApp() = startActivity(Intent(this, MainActivity::class.java).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK))

    /** Back to the keyboard used before. */
    private fun leave() {
        if (Build.VERSION.SDK_INT < 28 || !switchToPreviousInputMethod()) getSystemService(InputMethodManager::class.java).showInputMethodPicker()
    }

    private fun enter() {
        if (!sendDefaultEditorAction(true)) currentInputConnection?.commitText("\n", 1)
    }

    // ---- the looks

    private fun dp(v: Int) = (v * resources.displayMetrics.density).toInt()

    override fun onCreateInputView(): View {
        window?.window?.navigationBarColor = BACK
        shownIn = Lang.en
        val persian = Settings(this).language == "fa"
        val t = TalkButton(this, talk.voice, stacked = true).apply {
            accessibilityLiveRegion = View.ACCESSIBILITY_LIVE_REGION_POLITE
            setOnClickListener { tick(it); toggle() }
        }
        button = t
        val keys = LinearLayout(this).apply { isBaselineAligned = false }
        fun add(v: View, weight: Float = 1f) = keys.addView(v, LinearLayout.LayoutParams(0, dp(52), weight).apply { if (keys.childCount > 0) marginStart = dp(6) })
        add(key(R.drawable.ic_keyboard, tr("برگشت به کیبورد خودت", "Back to your keyboard")) { leave() })
        (if (persian) "،" else ",").let { add(key(it, tr("ویرگول", "Comma")) { put(it) }) }
        add(key(tr("فاصله", "Space"), tr("فاصله", "Space"), 15f) { put(" ") }, 2.4f)
        add(key(".", tr("نقطه", "Full stop")) { put(".") })
        (if (persian) "؟" else "?").let { add(key(it, tr("علامت سؤال", "Question mark")) { put(it) }) }
        add(key(R.drawable.ic_backspace, tr("پاک کردن", "Delete"), repeat = true) { sendDownUpKeyEvents(KeyEvent.KEYCODE_DEL) })
        add(key(R.drawable.ic_enter, tr("خط بعد یا فرستادن", "New line or send")) { enter() })
        return LinearLayout(this).apply {
            orientation = LinearLayout.VERTICAL
            layoutDirection = Lang.direction
            setBackgroundColor(BACK)
            setPadding(dp(10), dp(12), dp(10), dp(12))
            addView(t, LinearLayout.LayoutParams(LinearLayout.LayoutParams.MATCH_PARENT, dp(128)))
            addView(keys, LinearLayout.LayoutParams(LinearLayout.LayoutParams.MATCH_PARENT, dp(52)).apply { topMargin = dp(8) })
            // from Android 15 on the keyboard is drawn under the navigation bar
            if (Build.VERSION.SDK_INT >= 30) setOnApplyWindowInsetsListener { v, i ->
                v.setPadding(dp(10), dp(12), dp(10), dp(12) + i.getInsets(WindowInsets.Type.navigationBars()).bottom)
                i
            }
        }
    }

    private fun put(t: String) { currentInputConnection?.commitText(t, 1) }

    private fun tick(v: View) { if (Settings(this).vibrate) v.performHapticFeedback(HapticFeedbackConstants.KEYBOARD_TAP) }

    private fun key(t: String, name: String, sp: Float = 18f, act: () -> Unit) = key(TextView(this).apply {
        text = t
        gravity = Gravity.CENTER
        setTextColor(0xFFFFFFFF.toInt())
        setTextSize(TypedValue.COMPLEX_UNIT_SP, sp)
        typeface = resources.getFont(R.font.vazirmatn)
    }, name, false, act)

    private fun key(icon: Int, name: String, repeat: Boolean = false, act: () -> Unit) = key(ImageView(this).apply {
        setImageResource(icon)
        imageTintList = ColorStateList.valueOf(-1)
        scaleType = ImageView.ScaleType.CENTER
    }, name, repeat, act)

    @SuppressLint("ClickableViewAccessibility") // only adds repeating to the normal click
    private fun key(v: View, name: String, repeat: Boolean, act: () -> Unit) = v.apply {
        contentDescription = name
        fun shape(color: Int) = GradientDrawable().apply { setColor(color); cornerRadius = dp(14).toFloat() }
        background = RippleDrawable(ColorStateList.valueOf(0x40FFFFFF), shape(0xFF1A2520.toInt()), shape(-1))
        setOnClickListener { tick(it); act() }
        if (repeat) {
            val again = object : Runnable {
                override fun run() { act(); postDelayed(this, 60) }
            }
            setOnLongClickListener { again.run(); true }
            setOnTouchListener { _, e ->
                if (e.actionMasked == MotionEvent.ACTION_UP || e.actionMasked == MotionEvent.ACTION_CANCEL) removeCallbacks(again)
                false
            }
        }
    }

    companion object {
        /** On the screen now. */
        var shown = false
            private set
        private const val BACK = 0xFF0E1512.toInt()
    }
}
