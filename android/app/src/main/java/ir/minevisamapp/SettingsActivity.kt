package ir.minevisamapp

import android.appwidget.AppWidgetManager
import android.content.ComponentName
import android.content.Intent
import android.os.Bundle
import android.view.View
import android.widget.TextView

/** What is set once: a short list, and behind it a page for each subject. */
class SettingsActivity : Access() {
    override fun onCreate(state: Bundle?) {
        super.onCreate(state)
        when (intent.getStringExtra(PAGE)) {
            SPEECH -> speech()
            BUTTON -> floating()
            WRITING -> writing()
            else -> all()
        }
    }

    private fun page(name: String, vararg rows: View) = show(column(title(name), column(*rows).apply { pad(24, 10, 24, 28) }))

    private fun lead(name: String, to: String) = ruled(row(name) { startActivity(Intent(this, SettingsActivity::class.java).putExtra(PAGE, to)) }.first)

    private fun flag(name: String, on: Boolean, set: (Boolean) -> Unit) = ruled(toggle(name, on) { it.isChecked = !it.isChecked; set(it.isChecked) }.first)

    /** A row with a few choices, the first of each pair is what is saved. */
    private fun <T> choices(name: String, all: List<Pair<T, String>>, get: () -> T, set: (T) -> Unit): View {
        fun now() = all.firstOrNull { it.first == get() }?.second.orEmpty()
        lateinit var value: TextView
        val r = row(name, now()) {
            pick(name, all.mapIndexed { i, a -> "$i" to a.second }, "${all.indexOfFirst { it.first == get() }}") { set(all[it.toInt()].first); value.text = now() }
        }
        value = r.second
        return ruled(r.first)
    }

    private fun changed() = ButtonService.instance?.changed()

    private fun all() {
        // each in its own language, for whoever cannot read the other
        val languages = listOf("fa" to "فارسی", "en" to "English")
        val keep = toggle(tr("نگه داشتن سابقهٔ گفته‌ها", "Keep a history of what I say"), settings.history) { t ->
            t.isChecked = !t.isChecked
            settings.history = t.isChecked
            if (!t.isChecked && History.read(this).isNotEmpty()) open(
                tr("حرف‌های قبلی هم پاک بشه؟", "Delete what is already kept, too?"),
                go(tr("همه رو پاک کن", "Delete all")) { History.write(this, emptyList()); close() },
                quiet(tr("نه، بمونه", "Keep them")) { close() },
            )
        }.first
        page(tr("تنظیمات", "Settings"),
            choices(tr("زبان برنامه", "App language"), languages, { settings.appLanguage }) { speak(it) },
            choices(tr("ظاهر", "Appearance"), listOf("" to tr("مثل گوشی", "As the phone"), "light" to tr("روشن", "Light"), "dark" to tr("تیره", "Dark")), { settings.theme }) { settings.theme = it; recreate() },
            lead(tr("گفتار", "Speech"), SPEECH),
            lead(tr("دکمهٔ شناور", "Floating button"), BUTTON),
            lead(tr("نوشتن", "Writing"), WRITING),
            ruled(row(tr("عبارت‌های پرکاربرد", "Phrases I use a lot")) { startActivity(Intent(this, PhrasesActivity::class.java)) }.first),
            ruled(row(tr("ویجت صفحهٔ اصلی گوشی", "Home screen widget")) { widget() }.first),
            note(tr("یه میکروفون روی صفحهٔ اصلی گوشیت: می‌زنی، حرف می‌زنی، متنش خودش کپی می‌شه.", "A microphone on your home screen: tap, speak, and the text is copied by itself.")),
            ruled(keep),
            note(tr("متن حرف‌هات فقط روی گوشی خودت می‌مونه. صدات رو هم هیچ‌وقت نگه نمی‌دارم.", "The text of what you say stays on this phone only. Your voice is never kept.")),
            ruled(row(tr("درباره و مجوزها", "About and licenses")) { startActivity(Intent(this, AboutActivity::class.java)) }.first),
        )
    }

    private fun widget() {
        val m = getSystemService(AppWidgetManager::class.java)
        if (m == null || !m.isRequestPinAppWidgetSupported || !m.requestPinAppWidget(ComponentName(this, Widget::class.java), null, null)) open(
            tr("ویجت صفحهٔ اصلی گوشی", "Home screen widget"),
            label(tr("انگشتت رو روی یه جای خالی صفحهٔ اصلی گوشی نگه دار، «ویجت‌ها» رو بزن و Minevisam رو پیدا کن.", "Hold an empty place on your home screen, tap “Widgets” and find Minevisam."), 15.5f, R.color.mut),
            go(tr("باشه", "OK")) { close() },
        )
    }

    private fun speech() = page(tr("گفتار", "Speech"),
        flag(tr("علامت‌گذاری خودکار", "Automatic punctuation"), settings.punctuation) { settings.punctuation = it },
        note(tr("نقطه و ویرگول و علامت سؤال رو خودم می‌ذارم.", "Puts full stops, commas and question marks by itself.")),
        flag(tr("رفتن به خط بعد با صدا", "Say “new line”"), settings.lines) { settings.lines = it },
        note(tr("بگو «خط جدید» یا «پاراگراف جدید» تا برم خط بعد.", "“New line” or “new paragraph” moves on to the next line. In Persian: «خط\u00A0جدید» and «پاراگراف\u00A0جدید».")),
        flag(tr("گذاشتن علامت‌ها با صدا", "Say the marks"), settings.marks) { settings.marks = it },
        note(tr("بگو «ویرگول» (یا «کاما»)، «نقطه»، «علامت سؤال» یا «علامت تعجب» تا خود علامت رو بذارم.", "“Comma”, “full stop”, “question mark” and “exclamation mark” are written as marks.")),
        choices(tr("شکل عددها", "Digits"), listOf("" to tr("خودکار", "Automatic"), "fa" to "۱۲۳", "latin" to "123"), { settings.digits }) { settings.digits = it },
        choices(tr("اگه ساکت بودی، خاموش بشه بعد از", "Turn off after silence"), listOf(10f to tr("۱۰ ثانیه", "10 seconds"), 30f to tr("۳۰ ثانیه", "30 seconds"), 60f to tr("۱ دقیقه", "1 minute"), 300f to tr("۵ دقیقه", "5 minutes")), { settings.silence }) { settings.silence = it },
        flag(tr("کم‌مصرف", "Save battery"), settings.saving) { settings.saving = it },
        note(tr("کار کمتری از گوشی می‌کشه، ولی متن یه کم دیرتر از حرفت میاد. برای گوشی‌های ضعیف خوبه.", "Less work for the phone, but the text follows your voice a little later. Good for slower phones.")),
        flag(tr("مدل مخصوص فارسی", "Persian-only model"), settings.accurate) { settings.accurate = it },
        note(tr("مدل عادی هم فارسی بلده هم انگلیسی، و بیشتر وقت‌ها همون خوبه. این یکی فقط فارسی بلده. توی آزمایش ما یه کم کمتر اشتباه می‌کرد، برای همین فایل‌های فارسی همیشه با این نوشته می‌شن. این تنظیم برای وقتیه که خودت حرف می‌زنی: اگه خوب نوشته نمی‌شه، روشنش کن ببین بهتر می‌شه یا نه. وقتی انگلیسی حرف می‌زنی، همیشه مدل عادی کار می‌کنه.",
            "The normal model knows both Persian and English, and is right for most uses. This one knows only Persian. In our test it made slightly fewer mistakes, so files in Persian always use it. This setting is for when you speak yourself: if that is not written well, turn it on and compare. While the speech language is English, the normal model is always used.")),
    )

    private fun floating() {
        // only Android itself can turn it on and off
        val (on, isOn) = toggle(tr("دکمهٔ شناور", "Floating button"), button) { if (button) openAccessibility() else explain() }
        val (away, count) = row(tr("توی این برنامه‌ها نباشه", "Hide in these apps")) { startActivity(Intent(this, AppsActivity::class.java)) }
        page(tr("دکمهٔ شناور", "Floating button"),
            ruled(on),
            flag(tr("ترجمه با دکمهٔ شناور", "Translate with the floating button"), settings.translate) { settings.translate = it; changed() },
            note(tr("فارسی حرف بزن، انگلیسیش نوشته می‌شه؛ انگلیسی حرف بزنی، فارسیش. هر جمله که تموم شد می‌نویسمش. تا وقتی روشنه، روی دکمه FA→EN یا EN→FA می‌بینی. حرف خودت هم توی سابقه می‌مونه. ترجمه ممکنه اشتباه داشته باشه، قبل از فرستادن یه نگاه بهش بنداز.",
                "Speak Persian, and it is written in English; speak English, and it is written in Persian, each sentence once it is complete. While this is on, the button shows FA→EN or EN→FA. Your own words stay in the history. Translations can contain mistakes: have a look before you send them.")),
            choices(tr("کی دیده بشه", "When to show it"), listOf(false to tr("موقع نوشتن", "While writing"), true to tr("همیشه", "Always")), { settings.always }) { settings.always = it; changed() },
            note(tr("اگه «همیشه» باشه، جایی که کادر نوشتن نیست متن کپی می‌شه تا هر جا خواستی بچسبونیش.", "When it is always there, what you say outside a text field is copied, to paste where you like.")),
            choices(tr("اندازه", "Size"), listOf(0.85f to tr("کوچیک", "Small"), 1f to tr("معمولی", "Normal"), 1.25f to tr("بزرگ", "Large")), { settings.scale }) { settings.scale = it; changed() },
            choices(tr("پررنگی دکمه", "Opacity"), listOf(1f to tr("کامل", "Full"), 0.75f to tr("یه کم شفاف", "Slightly see-through"), 0.5f to tr("شفاف", "See-through")), { settings.opacity }) { settings.opacity = it; changed() },
            flag(tr("کپی توی منو", "Copy in the menu"), settings.menuCopy) { settings.menuCopy = it; changed() },
            flag(tr("عبارت‌های پرکاربرد توی منو", "Phrases in the menu"), settings.menuPhrases) { settings.menuPhrases = it; changed() },
            flag(tr("تغییر زبان توی منو", "Language in the menu"), settings.menuLanguage) { settings.menuLanguage = it; changed() },
            flag(tr("ترجمه توی منو", "Translate in the menu"), settings.menuTranslate) { settings.menuTranslate = it; changed() },
            flag(tr("اشتراک‌گذاری توی منو", "Share in the menu"), settings.menuShare) { settings.menuShare = it; changed() },
            note(tr("دکمه رو نگه داری، این‌ها دورش باز می‌شن. کپی، ترجمه و اشتراک‌گذاری با متنی کار می‌کنن که توی کادر نوشته شده. ستاره عبارت‌های پرکاربردت رو میاره. هر کدوم رو خاموش کنی دیگه نمیاد؛ همه رو خاموش کنی، منو هم نمیاد.",
                "Hold the button, and these open around it. Copy, translate and share work with the text that is in the field. The star has your phrases. What you turn off is not shown; with all of them off there is no menu.")),
            flag(tr("بازیگوشی میکروفون", "A playful microphone"), settings.greets) { settings.greets = it; changed() },
            note(tr("نیم دقیقه که بهش دست نزنی، شروع می‌کنه: گاهی دست تکون می‌ده، گاهی خمیازه می‌کشه، چشمک می‌زنه یا می‌پره. موقع گوش دادن و توی حالت کم‌مصرف باتری تکون نمی‌خوره.", "After half a minute without a touch it starts to move now and then: it waves, yawns, winks or hops. It keeps still while it listens and while the battery saver is on.")),
            ruled(away),
        )
        refresh = {
            isOn.isChecked = button
            count.text = settings.hiddenApps.size.let { if (it == 0) tr("هیچ‌کدام", "None") else String.format(Lang.locale, "%d", it) }
        }
        refresh(false)
    }

    private fun writing() = page(tr("نوشتن", "Writing"),
        flag(tr("هم‌زمان با حرف زدن بنویسه", "While I speak"), settings.live) { settings.live = it },
        note(tr("کلمه‌ها همون موقع میان و شاید یه کم عوض بشن. اگه خاموش باشه، هر جمله وقتی تموم شد نوشته می‌شه.", "Words appear at once, and may still change a little. When off, each sentence is written once it is complete.")),
        flag(tr("لرزش موقع زدن دکمه", "Vibrate on touch"), settings.vibrate) { settings.vibrate = it; changed() },
        flag(tr("قطع شدن آهنگ موقع حرف زدن", "Pause music"), settings.hush) { settings.hush = it },
        note(tr("تا وقتی حرف می‌زنی آهنگ یا ویدیو وایمیسته، بعدش خودش ادامه پیدا می‌کنه.", "Music or a video stops while you speak, and goes on afterwards.")),
    )

    companion object {
        const val PAGE = "page"
        const val SPEECH = "speech"
        const val BUTTON = "button"
        const val WRITING = "writing"
    }
}
