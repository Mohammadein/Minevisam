package ir.minevisamapp

import android.appwidget.AppWidgetManager
import android.content.ComponentName
import android.content.Intent
import android.os.Bundle
import android.graphics.drawable.GradientDrawable
import android.view.Gravity
import android.view.View
import android.view.ViewGroup.LayoutParams.WRAP_CONTENT
import android.widget.LinearLayout
import android.widget.TextView

/** What is set once: a short list, and behind it a page for each subject. */
class SettingsActivity : Access() {
    override fun onCreate(state: Bundle?) {
        super.onCreate(state)
        when (intent.getStringExtra(PAGE)) {
            SPEECH -> speech()
            BUTTON -> floating()
            MENU -> menu()
            WRITING -> writing()
            else -> all()
        }
    }

    private fun page(name: String, vararg rows: View) = show(column(title(name), column(*rows).apply { pad(24, 10, 24, 28) }))

    private fun lead(icon: Int, name: String, to: String) = ruled(row(icon, name) { startActivity(Intent(this, SettingsActivity::class.java).putExtra(PAGE, to)) }.first)

    private fun flag(icon: Int, name: String, on: Boolean, set: (Boolean) -> Unit) = ruled(toggle(icon, name, on) { it.isChecked = !it.isChecked; set(it.isChecked) }.first)

    /** A row with a few choices, the first of each pair is what is saved. */
    private fun <T> choices(icon: Int, name: String, all: List<Pair<T, String>>, get: () -> T, set: (T) -> Unit): View {
        fun now() = all.firstOrNull { it.first == get() }?.second.orEmpty()
        lateinit var value: TextView
        val r = row(icon, name, now()) {
            pick(name, all.mapIndexed { i, a -> "$i" to a.second }, "${all.indexOfFirst { it.first == get() }}") { set(all[it.toInt()].first); value.text = now() }
        }
        value = r.second
        return ruled(r.first)
    }

    private fun changed() = ButtonService.instance?.changed()

    private fun all() {
        // each in its own language, for whoever cannot read the other
        val languages = listOf("fa" to "فارسی", "en" to "English")
        val keep = toggle(R.drawable.i_keep, tr("نگه داشتن سابقهٔ گفته‌ها", "Keep a history of what I say"), settings.history) { t ->
            t.isChecked = !t.isChecked
            settings.history = t.isChecked
            if (!t.isChecked && History.read(this).isNotEmpty()) open(
                tr("حرف‌های قبلی هم پاک بشه؟", "Delete what is already kept, too?"),
                go(tr("همه رو پاک کن", "Delete all"), R.drawable.i_delete) { History.write(this, emptyList()); close() },
                quiet(tr("نه، بمونه", "Keep them")) { close() },
            )
        }.first
        page(tr("تنظیمات", "Settings"),
            choices(R.drawable.i_language, tr("زبان برنامه", "App language"), languages, { settings.appLanguage }) { speak(it) },
            choices(R.drawable.i_look, tr("ظاهر", "Appearance"), listOf("" to tr("مثل گوشی", "As the phone"), "light" to tr("روشن", "Light"), "dark" to tr("تیره", "Dark")), { settings.theme }) { settings.theme = it; recreate() },
            flag(R.drawable.i_animation, tr("انیمیشن‌های میکروفون", "Microphone animations"), settings.greets) { settings.greets = it; changed() },
            note(tr("میکروفون گاهی دست تکون می‌ده، خمیازه می‌کشه یا می‌رقصه. اگه حواست رو پرت می‌کنه، خاموشش کن.", "Now and then the microphone waves, yawns or dances. Turn it off if it distracts you.")),
            lead(R.drawable.i_speech, tr("گفتار", "Speech"), SPEECH),
            lead(R.drawable.i_button, tr("دکمهٔ شناور", "Floating button"), BUTTON),
            lead(R.drawable.i_menu, tr("منوی دکمهٔ شناور", "Menu of the floating button"), MENU),
            lead(R.drawable.i_writing, tr("نوشتن", "Writing"), WRITING),
            ruled(row(R.drawable.i_phrases, tr("عبارت‌های پرکاربرد", "Phrases I use a lot")) { startActivity(Intent(this, PhrasesActivity::class.java)) }.first),
            ruled(row(R.drawable.i_widget, tr("ویجت صفحهٔ اصلی گوشی", "Home screen widget")) { widget() }.first),
            note(tr("یه میکروفون روی صفحهٔ اصلی گوشیت: می‌زنی، حرف می‌زنی، متنش خودش کپی می‌شه.", "A microphone on your home screen: tap, speak, and the text is copied by itself.")),
            ruled(keep),
            note(tr("متن حرف‌هات فقط روی گوشی خودت می‌مونه. صدات رو هم هیچ‌وقت نگه نمی‌دارم.", "The text of what you say stays on this phone only. Your voice is never kept.")),
            ruled(row(R.drawable.i_play, tr("دیدن انیمیشن معرفی", "Watch the opening animation")) {
                runCatching { startActivity(Intent(Intent.ACTION_VIEW, android.net.Uri.parse("https://minevisamapp.ir/#intro"))) }.onFailure { offer(tr("مرورگر باز نشد.", "The browser did not open.")) }
            }.first),
            note(tr("توی مرورگرت باز می‌شه و اینترنت می‌خواد.", "It opens in your browser, and needs the internet.")),
            ruled(row(R.drawable.i_about, tr("درباره و مجوزها", "About and licenses")) { startActivity(Intent(this, AboutActivity::class.java)) }.first),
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
        flag(R.drawable.i_punctuation, tr("علامت‌گذاری خودکار", "Automatic punctuation"), settings.punctuation) { settings.punctuation = it },
        note(tr("نقطه و ویرگول و علامت سؤال رو خودم می‌ذارم.", "Puts full stops, commas and question marks by itself.")),
        flag(R.drawable.i_newline, tr("رفتن به خط بعد با صدا", "Say “new line”"), settings.lines) { settings.lines = it },
        note(tr("بگو «خط جدید» یا «پاراگراف جدید» تا برم خط بعد.", "“New line” or “new paragraph” moves on to the next line. In Persian: «خط\u00A0جدید» and «پاراگراف\u00A0جدید».")),
        flag(R.drawable.i_marks, tr("گذاشتن علامت‌ها با صدا", "Say the marks"), settings.marks) { settings.marks = it },
        note(tr("بگو «ویرگول» (یا «کاما»)، «نقطه»، «علامت سؤال» یا «علامت تعجب» تا خود علامت رو بذارم.", "“Comma”, “full stop”, “question mark” and “exclamation mark” are written as marks.")),
        choices(R.drawable.i_digits, tr("شکل عددها", "Digits"), listOf("" to tr("خودکار", "Automatic"), "fa" to "۱۲۳", "latin" to "123"), { settings.digits }) { settings.digits = it },
        choices(R.drawable.i_timer, tr("اگه ساکت بودی، خاموش بشه بعد از", "Turn off after silence"), listOf(10f to tr("۱۰ ثانیه", "10 seconds"), 30f to tr("۳۰ ثانیه", "30 seconds"), 60f to tr("۱ دقیقه", "1 minute"), 300f to tr("۵ دقیقه", "5 minutes")), { settings.silence }) { settings.silence = it },
        flag(R.drawable.i_saving, tr("کم‌مصرف", "Save battery"), settings.saving) { settings.saving = it },
        note(tr("کار کمتری از گوشی می‌کشه، ولی متن یه کم دیرتر از حرفت میاد. برای گوشی‌های ضعیف خوبه.", "Less work for the phone, but the text follows your voice a little later. Good for slower phones.")),
        flag(R.drawable.i_model, tr("مدل مخصوص فارسی", "Persian-only model"), settings.accurate) { settings.accurate = it },
        note(tr("مدل عادی هم فارسی بلده هم انگلیسی، و بیشتر وقت‌ها همون خوبه. این یکی فقط فارسی بلده. توی آزمایش ما یه کم کمتر اشتباه می‌کرد، برای همین فایل‌های فارسی همیشه با این نوشته می‌شن. این تنظیم برای وقتیه که خودت حرف می‌زنی: اگه خوب نوشته نمی‌شه، روشنش کن ببین بهتر می‌شه یا نه. وقتی انگلیسی حرف می‌زنی، همیشه مدل عادی کار می‌کنه.",
            "The normal model knows both Persian and English, and is right for most uses. This one knows only Persian. In our test it made slightly fewer mistakes, so files in Persian always use it. This setting is for when you speak yourself: if that is not written well, turn it on and compare. While the speech language is English, the normal model is always used.")),
    )

    private fun floating() {
        // only Android itself can turn it on and off
        val (on, isOn) = toggle(R.drawable.i_button, tr("دکمهٔ شناور", "Floating button"), button) { if (button) openAccessibility() else explain() }
        val (away, count) = row(R.drawable.i_hide, tr("توی این برنامه‌ها نباشه", "Hide in these apps")) { startActivity(Intent(this, AppsActivity::class.java)) }
        page(tr("دکمهٔ شناور", "Floating button"),
            ruled(on),
            flag(R.drawable.i_translate, tr("ترجمه با دکمهٔ شناور", "Translate with the floating button"), settings.translate) { settings.translate = it; changed() },
            note(tr("فارسی حرف بزن، انگلیسیش نوشته می‌شه؛ انگلیسی حرف بزنی، فارسیش. هر جمله که تموم شد می‌نویسمش. تا وقتی روشنه، روی دکمه FA→EN یا EN→FA می‌بینی. حرف خودت هم توی سابقه می‌مونه. ترجمه ممکنه اشتباه داشته باشه، قبل از فرستادن یه نگاه بهش بنداز.",
                "Speak Persian, and it is written in English; speak English, and it is written in Persian, each sentence once it is complete. While this is on, the button shows FA→EN or EN→FA. Your own words stay in the history. Translations can contain mistakes: have a look before you send them.")),
            choices(R.drawable.i_show, tr("کی دیده بشه", "When to show it"), listOf(false to tr("موقع نوشتن", "While writing"), true to tr("همیشه", "Always")), { settings.always }) { settings.always = it; changed() },
            note(tr("اگه «همیشه» باشه، جایی که کادر نوشتن نیست متن کپی می‌شه تا هر جا خواستی بچسبونیش.", "When it is always there, what you say outside a text field is copied, to paste where you like.")),
            choices(R.drawable.i_size, tr("اندازه", "Size"), listOf(0.85f to tr("کوچیک", "Small"), 1f to tr("معمولی", "Normal"), 1.25f to tr("بزرگ", "Large")), { settings.scale }) { settings.scale = it; changed() },
            choices(R.drawable.i_opacity, tr("پررنگی دکمه", "Opacity"), listOf(1f to tr("کامل", "Full"), 0.75f to tr("یه کم شفاف", "Slightly see-through"), 0.5f to tr("شفاف", "See-through")), { settings.opacity }) { settings.opacity = it; changed() },
            ruled(away),
        )
        refresh = {
            isOn.isChecked = button
            count.text = settings.hiddenApps.size.let { if (it == 0) tr("هیچ‌کدام", "None") else String.format(Lang.locale, "%d", it) }
        }
        refresh(false)
    }

    /** What opens around the button when it is held; its picture stays in sight above the switches. */
    private fun menu() {
        val shape = MenuShape(this, settings)
        val says = label("", 15f, R.color.mut, line = 1.65f)
        fun tell() {
            says.text = if (settings.menu) tr("دکمه رو که نگه داری، منو این شکلی باز می‌شه.", "Hold the button, and the menu opens like this.")
                else tr("همه رو خاموش کردی. دکمه رو نگه داری، چیزی باز نمی‌شه.", "All of them are off: nothing opens when you hold the button.")
        }
        tell()
        val card = LinearLayout(this).apply {
            gravity = Gravity.CENTER_VERTICAL
            background = GradientDrawable().apply { setColor(getColor(R.color.rule)); cornerRadius = dp(20).toFloat() }
            // the button stands at the side of the screen where the user has put it
            layoutDirection = if (settings.onLeft) View.LAYOUT_DIRECTION_LTR else View.LAYOUT_DIRECTION_RTL
            addView(shape)
            addView(says.apply { pad(8, 0, 20, 0); textDirection = if (Lang.en) View.TEXT_DIRECTION_LTR else View.TEXT_DIRECTION_RTL; textAlignment = View.TEXT_ALIGNMENT_TEXT_START }, LinearLayout.LayoutParams(0, WRAP_CONTENT, 1f))
        }
        val top = column(card).apply { setBackgroundColor(getColor(R.color.bg)); pad(0, 0, 0, 14); translationZ = 1f; outlineProvider = null }
        fun part(icon: Int, name: String, on: Boolean, set: (Boolean) -> Unit) = flag(icon, name, on) { set(it); changed(); shape.changed(); tell() }
        page(tr("منوی دکمهٔ شناور", "Menu of the floating button"),
            top,
            part(R.drawable.i_copy, tr("کپی متن", "Copy the text"), settings.menuCopy) { settings.menuCopy = it },
            part(R.drawable.i_again, tr("دوباره نوشتن آخرین متن", "Write the last text again"), settings.menuAgain) { settings.menuAgain = it },
            note(tr("آخرین چیزی که گفتی، همون‌جا که داری می‌نویسی دوباره نوشته می‌شه.", "What you said last is written once more, where you are writing now.")),
            part(R.drawable.i_phrases, tr("عبارت‌های پرکاربرد", "Phrases I use a lot"), settings.menuPhrases) { settings.menuPhrases = it },
            part(R.drawable.i_speech, tr("تغییر زبان گفتار", "Switch the speech language"), settings.menuLanguage) { settings.menuLanguage = it },
            part(R.drawable.i_translate, tr("ترجمهٔ متن", "Translate the text"), settings.menuTranslate) { settings.menuTranslate = it },
            part(R.drawable.i_share, tr("اشتراک‌گذاری متن", "Share the text"), settings.menuShare) { settings.menuShare = it },
            note(tr("کپی، ترجمه و اشتراک‌گذاری با متنی کار می‌کنن که توی کادر نوشته شده.", "Copy, translate and share work with the text that is in the field.")),
        )
        val scroll = root.getChildAt(0)
        // not where it would take most of the screen
        scroll.setOnScrollChangeListener { _, _, y, _, _ -> top.translationY = if (scroll.height > top.height * 2) maxOf(0, y - (top.parent as View).top - top.top).toFloat() else 0f }
    }

    private fun writing() = page(tr("نوشتن", "Writing"),
        flag(R.drawable.i_live, tr("هم‌زمان با حرف زدن بنویسه", "While I speak"), settings.live) { settings.live = it },
        note(tr("کلمه‌ها همون موقع میان و شاید یه کم عوض بشن. اگه خاموش باشه، هر جمله وقتی تموم شد نوشته می‌شه.", "Words appear at once, and may still change a little. When off, each sentence is written once it is complete.")),
        flag(R.drawable.i_doubt, tr("نشون دادن کلمه‌های مشکوک", "Show doubtful words"), settings.liveDoubts) { settings.liveDoubts = it },
        note(tr("حرفت با دکمهٔ شناور که تموم شد، یه بار دیگه هم گوشش می‌دم. اگه به کلمه‌ای شک کنم، زیرش یه خط زرد می‌کشم؛ بزن روش تا پیشنهادم رو ببینی. اگه نزنی، خودش می‌ره. فقط برای فارسیه و متنت رو معطل نمی‌کنه. وقتی «کم‌مصرف» روشنه، کار نمی‌کنه.",
            "When you have finished speaking with the floating button, it listens once more. A word it is not sure of gets a thin yellow line; tap it to see what else it could be. Else the line goes away by itself. Only for Persian; your text does not wait for it. Not while “Save battery” is on.")),
        flag(R.drawable.i_vibrate, tr("لرزش موقع زدن دکمه", "Vibrate on touch"), settings.vibrate) { settings.vibrate = it; changed() },
        flag(R.drawable.i_music, tr("قطع شدن آهنگ موقع حرف زدن", "Pause music"), settings.hush) { settings.hush = it },
        note(tr("تا وقتی حرف می‌زنی آهنگ یا ویدیو وایمیسته، بعدش خودش ادامه پیدا می‌کنه.", "Music or a video stops while you speak, and goes on afterwards.")),
    )

    companion object {
        const val PAGE = "page"
        const val SPEECH = "speech"
        const val BUTTON = "button"
        const val MENU = "menu"
        const val WRITING = "writing"
    }
}
