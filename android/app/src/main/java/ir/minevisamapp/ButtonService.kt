package ir.minevisamapp

import android.Manifest
import android.accessibilityservice.AccessibilityService
import android.accessibilityservice.InputMethod
import android.annotation.TargetApi
import android.app.KeyguardManager
import android.content.ClipData
import android.content.ClipboardManager
import android.content.Intent
import android.content.pm.PackageManager
import android.content.res.Configuration
import android.os.Build
import android.os.Handler
import android.os.Looper
import android.text.InputType
import android.view.accessibility.AccessibilityEvent
import android.view.accessibility.AccessibilityNodeInfo
import android.view.accessibility.AccessibilityWindowInfo
import android.view.inputmethod.EditorInfo
import kotlin.concurrent.thread

/** Shows the button while a text field is in use, and writes what is said into that field. */
class ButtonService : AccessibilityService(), Talk.Ui {
    private val main = Handler(Looper.getMainLooper())
    private lateinit var bubble: Bubble
    private val talk = Talk(this, this)
    private var node: AccessibilityNodeInfo? = null

    /** Tells one text field from another; null when none is in use. */
    @Volatile var field: Any? = null
        private set
    override val hasField get() = field != null
    override val translates get() = settings.translate
    override val asks get() = settings.liveDoubts
    override val waits get() = true

    private var marks: Marks? = null
    override fun ask(f: Fixes, untouched: () -> Boolean, put: (String, String) -> Boolean) {
        marks?.close()
        marks = Marks(this, f, put, untouched) { bubble.count(f, put) }
    }

    override fun onServiceConnected() {
        bubble = Bubble(this, talk.voice, ::toggle, ::menu)
        instance = this
        if (!keyboardLike) findField()
        refresh()
    }

    /** Something about the button was changed in the settings. */
    fun changed() {
        if (!::bubble.isInitialized) return
        bubble.look()
        refresh()
    }

    /** A password is typed: stay away, whatever the settings say. */
    @Volatile private var secret = false

    // ---- which field is in use

    override fun onCreateInputMethod(): InputMethod = FieldWatcher(this)

    fun fieldChanged(id: Any?, secret: Boolean = false) {
        if (id != field && ::bubble.isInitialized) { bubble.elsewhere(); marks?.close() }
        field = id
        this.secret = secret
        refresh()
    }

    /** Shows or hides the button. Our own keyboard has its own microphone. */
    fun refresh() {
        if (!::bubble.isInitialized) return
        main.removeCallbacks(hide)
        if (wanted()) bubble.show()
        // moving between fields, and sending a message, lose the field for an instant
        else main.postDelayed(hide, if (bubble.telling) Bubble.MESSAGE_TIME else 60)
    }

    private val settings by lazy { Settings(this) }

    private fun wanted(): Boolean {
        if (VoiceKeyboard.shown || secret) return false
        val here = field != null && keyboardUp()
        // not over the lock screen
        if (!here && !(settings.always && !getSystemService(KeyguardManager::class.java).isKeyguardLocked)) return false
        val away = settings.hiddenApps
        return away.isEmpty() || app() !in away
    }

    /** The package of the app in front. */
    private fun app(): String? = when (val f = field) {
        is String -> f.substringBefore('/')
        is AccessibilityNodeInfo -> f.packageName?.toString()
        else -> rootInActiveWindow?.packageName?.toString()
    }

    private var keyboardSeen = false

    /**
     * Whether a keyboard is on the screen: a field keeps the focus after its keyboard is closed, but nobody writes then.
     * Always true until one was seen, for tablets with real keys and for phones that do not tell.
     */
    private fun keyboardUp(): Boolean {
        val up = windows.any { it.type == AccessibilityWindowInfo.TYPE_INPUT_METHOD }
        if (up) keyboardSeen = true
        return up || !keyboardSeen
    }

    private val hide = Runnable { if (!talk.busy) bubble.hide() }

    /** Keyboards that come and go; and before Android 13, the focus. */
    override fun onAccessibilityEvent(e: AccessibilityEvent) {
        if (e.eventType == AccessibilityEvent.TYPE_WINDOWS_CHANGED || e.eventType == AccessibilityEvent.TYPE_WINDOW_STATE_CHANGED) refresh()
        if (keyboardLike || !::bubble.isInitialized) return
        main.removeCallbacks(look)
        main.postDelayed(look, 60)
    }

    private val look = Runnable { findField() }

    private fun findField() {
        val focus = findFocus(AccessibilityNodeInfo.FOCUS_INPUT)?.takeIf { it.isEditable && it.isVisibleToUser }
        val hides = focus?.isPassword == true
        val n = focus?.takeIf { !hides }
        if (n != node || hides != secret) {
            node = n
            fieldChanged(n, hides)
        }
        // nothing is announced when a field goes away
        if (focus != null) {
            main.removeCallbacks(look)
            main.postDelayed(look, 400)
        }
    }

    // ---- dictation

    private fun toggle() = when {
        talk.busy -> talk.stop()
        checkSelfPermission(Manifest.permission.RECORD_AUDIO) != PackageManager.PERMISSION_GRANTED -> openApp()
        else -> talk.start(if (keyboardLike) CaretWriter(ServiceCaret(this)) else NodeWriter(node))
    }

    // ---- the menu, by holding the button

    private fun menu() {
        if (talk.busy) return talk.stop()
        val back = undo?.takeIf { it.first == field }
        bubble.open(listOfNotNull(
            Menu.Entry(tr("کپی متن", "Copy the text"), icon = R.drawable.ic_copy) { text { t, _ -> main.post { copy(t); bubble.tongue(tr("کپی شد", "Copied"), tr("متن کپی شد", "The text is copied")) } } }.takeIf { settings.menuCopy },
            Menu.Entry(tr("دوباره نوشتن آخرین متن", "Write the last text again"), icon = R.drawable.i_again) { again() }.takeIf { settings.menuAgain },
            Menu.Entry(tr("عبارت‌های پرکاربرد", "Phrases I use a lot"), icon = R.drawable.ic_star) { phrases() }.takeIf { settings.menuPhrases },
            Menu.Entry(if (settings.language == "fa") tr("تغییر زبان گفتار به انگلیسی", "Switch the speech to English") else tr("تغییر زبان گفتار به فارسی", "Switch the speech to Persian"),
                word = if (settings.language == "fa") "EN" else "فا") { switchLanguage() }.takeIf { settings.menuLanguage },
            (if (back != null) Menu.Entry(tr("برگردوندن متن قبل از ترجمه", "Bring back the text before the translation"), icon = R.drawable.ic_undo) { undoTranslation() }
            else Menu.Entry(tr("ترجمهٔ متن", "Translate the text"), icon = R.drawable.ic_translate) { translate() }).takeIf { settings.menuTranslate },
            Menu.Entry(tr("اشتراک‌گذاری متن", "Share the text"), icon = R.drawable.ic_share) { text { t, _ -> main.post { share(t) } } }.takeIf { settings.menuShare },
        ))
    }

    /** Writes one of the user's phrases at the caret; nothing is sent. */
    private fun phrases() {
        val all = Phrases.read(settings.phrases).filter { it.isNotEmpty() }
        if (all.isEmpty()) return startActivity(Intent(this, PhrasesActivity::class.java).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK))
        bubble.list(all) { t ->
            write(t)
        }
    }

    /** What was said last, once more. */
    private fun again() {
        val t = History.newest(this)
        if (t.isEmpty()) say(tr("هنوز چیزی نگفتی که دوباره بنویسمش.", "You have not said anything yet.")) else write(t)
    }

    /** Writes it at the caret, or copies it where there is none. */
    private fun write(t: String) {
        if (field == null) { copy(t); return say(tr("کپی شد. هر جا خواستی بچسبونش.", "Copied. Paste it where you like.")) }
        val node = node
        thread(name = "phrase") {
            val w = if (keyboardLike) CaretWriter(ServiceCaret(this)) else NodeWriter(node)
            val left = runCatching { w.finish(t) }.getOrDefault(t)
            if (left.isNotEmpty()) main.post { copy(t); say(tr("نتونستم بنویسمش، برای همین کپیش کردم.", "I could not write it here, so it is copied.")) }
        }
    }

    /** The field whose text was translated, that text, and what it was before. */
    private var undo: Triple<Any?, String, String>? = null

    private fun copy(t: String) = getSystemService(ClipboardManager::class.java).setPrimaryClip(ClipData.newPlainText("", t))

    private fun share(t: String) {
        val i = Intent(Intent.ACTION_SEND).setType("text/plain").putExtra(Intent.EXTRA_TEXT, t)
        runCatching { startActivity(Intent.createChooser(i, null).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)) }
            .onFailure { say(tr("پنجرهٔ اشتراک‌گذاری باز نشد.", "The share window did not open.")) }
    }

    /** What is in the field now; [use] runs on a worker thread, and only if there is something. */
    private fun text(use: (String, Field) -> Unit) {
        if (field == null) return say(tr("اول بزن روی یه جای نوشتن.", "Tap a text field first."))
        val f = if (keyboardLike) CaretField(this) else NodeField(this)
        thread(name = "field") {
            val t = runCatching { f.read() }.getOrNull()
            if (t == null) main.post { say(tr("این برنامه متنش رو بهم نشون نمی‌ده.", "This app does not show me its text.")) }
            else if (t.isBlank()) main.post { say(tr("هنوز چیزی اینجا ننوشتی.", "There is no text here yet.")) }
            else use(t, f)
        }
    }

    /** Puts [new] into the field; what does not get there is copied. */
    private fun put(f: Field, old: String, new: String): Boolean {
        runCatching { f.write(old, new) }
        // some apps take a moment, some refuse
        for (i in 1..5) { if (runCatching { f.read() }.getOrNull()?.trim() == new.trim()) return true; Thread.sleep(80) }
        return false
    }

    private fun translate() {
        val id = field
        text { t, f ->
            val toPersian = !Papers.isPersian(t)
            val new = runCatching { Translation.of(this, t, toPersian) }.getOrNull()
            if (new.isNullOrBlank()) return@text main.post { say(tr("نتونستم ترجمه‌اش کنم. متنت دست نخورده.", "I could not translate it. Your text is as it was.")) }.let {}
            if (settings.history) { History.add(this, t, new) }
            val ok = put(f, t, new)
            main.post {
                if (ok) { undo = Triple(id, new, t); bubble.tongue(tr("ترجمه شد", "Translated"), tr("متن ترجمه شد", "The text is translated")) }
                else { copy(new); say(tr("این برنامه نذاشت متن رو عوض کنم. ترجمه رو کپی کردم.", "This app did not let me change the text. The translation is copied.")) }
            }
        }
    }

    private fun undoTranslation() {
        val (_, new, old) = undo ?: return
        undo = null
        text { t, f ->
            // it was changed since: then it is their text, and the old one is only copied
            val ok = t.trim() == new.trim() && put(f, t, old)
            main.post {
                if (ok) bubble.tongue(tr("برگشت", "Undone"), tr("متن قبلی برگشت", "The text is as it was"))
                else { copy(old); say(tr("متن عوض شده بود، برای همین قبلی رو کپی کردم.", "The text had changed, so the earlier one is copied.")) }
            }
        }
    }

    /** Between Persian and English speech. */
    private fun switchLanguage() {
        settings.language = if (settings.language == "fa") "en" else "fa"
        val fa = settings.language == "fa"
        bubble.tongue(if (fa) "فارسی" else "English", if (!settings.translate) (if (fa) "فارسی" else "English") else if (fa) tr("فارسی به انگلیسی", "Persian to English") else tr("انگلیسی به فارسی", "English to Persian"))
    }

    override fun state(s: Talk.State) {
        if (s == Talk.State.Recording) { bubble.elsewhere(); marks?.close() }
        bubble.mode = when (s) {
            Talk.State.Idle -> Bubble.Mode.Idle
            Talk.State.Recording -> Bubble.Mode.Recording
            Talk.State.Finishing -> Bubble.Mode.Busy
        }
        if (s == Talk.State.Idle) refresh()
    }

    override fun say(t: String) {
        bubble.say(t)
        refresh()
    }

    // ---- the rest

    private fun openApp() = startActivity(Intent(this, MainActivity::class.java).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK))

    override fun onConfigurationChanged(c: Configuration) {
        super.onConfigurationChanged(c)
        keyboardSeen = false // real keys may have come
        if (::bubble.isInitialized) bubble.place()
    }

    override fun onInterrupt() {}

    override fun onUnbind(i: Intent?): Boolean {
        instance = null
        talk.stop()
        main.removeCallbacksAndMessages(null)
        marks?.close()
        if (::bubble.isInitialized) bubble.remove()
        return super.onUnbind(i)
    }

    companion object {
        /** The running service, if the user has turned it on. */
        var instance: ButtonService? = null
            private set
        /** Android 13 lets an accessibility service write like a keyboard. */
        val keyboardLike = Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU
    }
}

/** A field to dictate into: text, and not a password. */
fun wantsText(e: EditorInfo) = e.inputType and InputType.TYPE_MASK_CLASS == InputType.TYPE_CLASS_TEXT && !isSecret(e)

fun isSecret(e: EditorInfo): Boolean {
    val kind = e.inputType and InputType.TYPE_MASK_VARIATION
    return when (e.inputType and InputType.TYPE_MASK_CLASS) {
        InputType.TYPE_CLASS_TEXT -> kind == InputType.TYPE_TEXT_VARIATION_PASSWORD || kind == InputType.TYPE_TEXT_VARIATION_VISIBLE_PASSWORD || kind == InputType.TYPE_TEXT_VARIATION_WEB_PASSWORD
        InputType.TYPE_CLASS_NUMBER -> kind == InputType.TYPE_NUMBER_VARIATION_PASSWORD
        else -> false
    }
}

@TargetApi(Build.VERSION_CODES.TIRAMISU)
private class FieldWatcher(private val s: ButtonService) : InputMethod(s) {
    override fun onStartInput(e: EditorInfo, restarting: Boolean) {
        super.onStartInput(e, restarting)
        s.fieldChanged(if (wantsText(e)) "${e.packageName}/${e.fieldId}" else null, isSecret(e))
    }

    override fun onFinishInput() {
        super.onFinishInput()
        s.fieldChanged(null)
    }
}
