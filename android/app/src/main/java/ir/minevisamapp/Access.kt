package ir.minevisamapp

import android.Manifest
import android.accessibilityservice.AccessibilityServiceInfo
import android.content.Context
import android.content.Intent
import android.content.pm.PackageManager
import android.net.Uri
import android.os.Build
import android.view.View
import android.view.accessibility.AccessibilityManager
import android.view.inputmethod.InputMethodManager

/** A page that knows what Android has allowed, and explains and opens its settings. */
abstract class Access : Page() {
    protected val settings by lazy { Settings(this) }
    /** What was asked for already, and whether the setup is over. */
    protected val asked by lazy { getSharedPreferences("MainActivity", Context.MODE_PRIVATE)!! }
    /** As Android's own settings show it. */
    private val name by lazy { getString(R.string.app_name) }
    private var sheet: Sheet? = null
    /** Brings the page that is shown up to date. */
    protected var refresh: (animate: Boolean) -> Unit = {}

    protected val mic get() = checkSelfPermission(Manifest.permission.RECORD_AUDIO) == PackageManager.PERMISSION_GRANTED
    protected val button get() = getSystemService(AccessibilityManager::class.java)
        .getEnabledAccessibilityServiceList(AccessibilityServiceInfo.FEEDBACK_ALL_MASK).any { it.resolveInfo.serviceInfo.packageName == packageName }
    protected val keyboard get() = getSystemService(InputMethodManager::class.java).enabledInputMethodList.any { it.packageName == packageName }
    /** Android 13 has an extra lock for apps from outside a store. */
    protected val locks get() = Build.VERSION.SDK_INT >= 33
    protected val refused get() = locks && asked.getBoolean("button", false) && !button

    override fun onResume() {
        super.onResume()
        refresh(true)
    }

    override fun onDestroy() {
        sheet?.gone()
        super.onDestroy()
    }

    protected fun visible(v: View, on: Boolean) { v.visibility = if (on) View.VISIBLE else View.GONE }

    // ---- sheets

    /** A sheet opens over the page. */
    protected open fun covered() {}

    protected fun open(title: String, vararg content: View) {
        covered()
        sheet?.gone()
        sheet = Sheet(this, column(label(title, 21f, weight = 700, line = 1.5f).apply { pad(0, 0, 0, 6) }, *content).apply { pad(24, 26, 24, 22) }).apply { show() }
    }

    protected fun close() { sheet?.dismiss() }
    private fun text(t: String) = label(t, 15.5f, R.color.mut).apply { pad(0, 0, 0, 10) }

    protected fun pick(title: String, choices: List<Pair<String, String>>, now: String, set: (String) -> Unit) = open(title, *choices.map { (id, name) ->
        ruled(choice(name, id == now) { set(id); refresh(true); close() })
    }.toTypedArray())

    protected fun explain() = open(
        tr("دکمه چطوری کار می‌کنه؟", "How does the button work?"),
        text(tr("از «دسترس‌پذیری» اندروید کمک می‌گیره تا بفهمه کی داری می‌نویسی و متن رو همون‌جا بذاره.",
            "It uses Android's Accessibility to know when you are writing, and to put the text right there.")),
        text(tr("برای این‌که فاصله‌ها درست باشه، متن همون کادر رو هم می‌خونه. وقتی از منوش کپی، ترجمه یا اشتراک رو بزنی هم همین‌طور. نوشته‌های خودت نه ذخیره می‌شه نه جایی می‌ره. جایی هم که رمز می‌زنی، دکمه پیداش نمی‌شه.",
            "To get the spaces right it also reads the text in that field, and when you choose copy, translate or share in its menu. Your own writing is not saved or sent, and the button stays away from passwords.")),
        text(tr("توی صفحهٔ بعد «Installed apps» (برنامه‌های نصب‌شده) رو بزن، بعد «$name» رو، و روشنش کن.",
            "On the next screen tap “Installed apps”, then “$name”, and turn it on.")),
        *(if (locks && !refused) arrayOf(label(tr("احتمالاً بار اول گوشی اجازه نمی‌ده. نگران نباش، طبیعیه: برگرد همین‌جا و «گوشی اجازه نداد؟» رو بزن.",
            "Your phone will probably refuse the first time. That is normal: come back here and tap “Phone didn't allow it?”."), 15.5f, weight = 600)) else emptyArray()),
        go(tr("باشه، بریم", "I agree, continue")) {
            close()
            asked.edit().putBoolean("button", true).apply()
            openAccessibility()
        },
        if (refused) quiet(tr("گوشی اجازه نداد؟", "Phone didn't allow it?")) { restricted() } else quiet(tr("الان نه", "Not now")) { close() },
    )

    protected fun restricted() = open(
        tr("گوشی اجازه نداد؟", "Phone didn't allow it?"),
        text(tr("چیزی خراب نشده. اندروید برای برنامه‌هایی که از بیرون فروشگاه نصب شدن، یه بار اجازهٔ اضافه می‌خواد و می‌نویسه «App was denied access» یا «تنظیم محدودشده».",
            "Nothing is broken. For apps installed from outside a store, Android wants one extra permission, and says “App was denied access” or “Restricted setting”.")),
        label(tr("۱. با دکمهٔ پایین، صفحهٔ برنامه رو باز کن.\n۲. سه‌نقطهٔ بالا رو بزن و «Allow restricted settings» (مجاز کردن تنظیمات محدودشده) رو انتخاب کن.\n۳. برگرد و دکمه رو دوباره روشن کن.",
            "1. Open the app's page with the button below.\n2. Tap the three dots at the top and choose “Allow restricted settings”.\n3. Come back and turn the button on again."), 15.5f).apply { pad(0, 0, 0, 10) },
        text(tr("سه‌نقطه رو نمی‌بینی؟ اول باید یه بار توی دسترس‌پذیری روی «$name» زده باشی تا اون پیام بیاد. اگه بازم نشد، کیبورد صوتی رو روشن کن.",
            "No three dots? You first have to tap “$name” in Accessibility once, so that the message appears. If it still does not work, turn on the voice keyboard.")),
        go(tr("باز کردن صفحهٔ برنامه", "Open the app's page")) { openAppInfo() },
        quiet(tr("برگشت به دسترس‌پذیری", "Back to Accessibility")) { close(); asked.edit().putBoolean("button", true).apply(); openAccessibility() },
    )

    protected fun voiceKeyboard() {
        val on = keyboard
        open(
            tr("کیبورد صوتی", "Voice keyboard"),
            text(tr("یه کیبورد کوچیک که فقط برای حرف زدنه. اجازهٔ دسترس‌پذیری نمی‌خواد، ولی باید کیبوردت رو عوض کنی.",
                "A small keyboard that is only for speaking. It does not need Accessibility, but you have to switch keyboards.")),
            text(if (on) tr("وقتی کیبورد بازه، عوضش کن به «$name». با کلید اول ردیف پایین برمی‌گردی به کیبورد خودت.",
                    "While a keyboard is open, switch it to “$name”. The first key of the bottom row takes you back to your own keyboard.")
                else tr("توی صفحهٔ بعد «$name» رو روشن کن. اندروید برای هر کیبوردی یه هشدار نشون می‌ده؛ خیالت راحت، این برنامه اینترنت نداره و فقط چیزی رو می‌نویسه که خودت بگی.",
                    "On the next screen turn “$name” on. Android shows a warning for every keyboard; this app has no internet access and only writes what you say.")),
            if (on) go(tr("انتخاب کیبورد", "Choose keyboard")) { close(); getSystemService(InputMethodManager::class.java).showInputMethodPicker() }
            else go(tr("روشنش کن", "Turn it on")) { close(); openKeyboards() },
            if (on) quiet(tr("خاموشش کن", "Turn it off")) { close(); openKeyboards() } else quiet(tr("بستن", "Close")) { close() },
        )
    }

    // ---- Android's own pages

    protected fun askMic() {
        // after two refusals Android no longer asks: only its settings help then
        if (asked.getBoolean("mic", false) && !shouldShowRequestPermissionRationale(Manifest.permission.RECORD_AUDIO))
            return openAppInfo()
        asked.edit().putBoolean("mic", true).apply()
        requestPermissions(arrayOf(Manifest.permission.RECORD_AUDIO), 1)
    }

    private fun openAppInfo() = open(Intent(android.provider.Settings.ACTION_APPLICATION_DETAILS_SETTINGS, Uri.parse("package:$packageName")))
    protected fun openAccessibility() = open(Intent(android.provider.Settings.ACTION_ACCESSIBILITY_SETTINGS))
    private fun openKeyboards() = open(Intent(android.provider.Settings.ACTION_INPUT_METHOD_SETTINGS))
    private fun open(i: Intent) { runCatching { startActivity(i) } }
}
