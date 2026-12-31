package ir.minevisamapp

import android.Manifest
import android.accessibilityservice.AccessibilityService
import android.app.Activity
import android.app.Application
import android.content.Context
import android.graphics.Bitmap
import android.graphics.Canvas
import android.os.Looper
import android.view.View
import android.view.ViewGroup
import android.view.inputmethod.InputMethodInfo
import android.view.inputmethod.InputMethodManager
import android.widget.TextView
import java.io.File
import java.time.Duration
import java.util.concurrent.TimeUnit
import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Assume.assumeNotNull
import org.junit.Before
import org.junit.Test
import org.junit.runner.RunWith
import org.robolectric.Robolectric
import org.robolectric.RobolectricTestRunner
import org.robolectric.RuntimeEnvironment
import org.robolectric.Shadows.shadowOf
import org.robolectric.annotation.Config
import org.robolectric.annotation.GraphicsMode
import org.robolectric.shadows.ShadowChoreographer
import org.robolectric.shadows.ShadowDialog

/** The texts of the setup never touch its line; and with -Pscreens=<folder>, draws every screen into a folder, to look at. */
@RunWith(RobolectricTestRunner::class)
@GraphicsMode(GraphicsMode.Mode.NATIVE)
@Config(sdk = [36], qualifiers = "en-w390dp-h800dp-xhdpi")
class ScreensTest {
    private val folder: String? = System.getProperty("screens")
    private val app get() = RuntimeEnvironment.getApplication() as Application
    private var theme = "light"
    private var size = ""

    /** Until something on another thread is done. */
    private fun settle(ready: () -> Boolean) { for (i in 0 until 200) { if (ready()) break; Thread.sleep(10); pass(16) }; assertTrue(ready()); pass(300) }

    @Before fun frames() {
        // the tests have no engine
        Translation.stand = { s, toPersian -> if (toPersian) "جلسه فردا ساعت ده است." else "We have a meeting tomorrow at ten, please send the file to everyone.".repeat(1 + s.length / 200) }
        // frames come with the clock; otherwise a view that keeps moving never lets the test go on
        ShadowChoreographer.setPaused(true)
        ShadowChoreographer.setFrameDelay(Duration.ofMillis(16))
    }

    private fun pass(ms: Long) = repeat((ms / 16).toInt()) { shadowOf(Looper.getMainLooper()).idleFor(16, TimeUnit.MILLISECONDS) }

    private fun View.save(name: String) {
        // drawing moves the springs on: let them come to rest
        val b = Bitmap.createBitmap(width, height, Bitmap.Config.ARGB_8888)
        repeat(120) { draw(Canvas(b)); pass(16) }
        b.eraseColor(0)
        draw(Canvas(b))
        File(folder!!, "$name$size-$theme.png").outputStream().use { b.compress(Bitmap.CompressFormat.PNG, 100, it) }
    }

    private fun both(draw: () -> Unit) {
        for (t in listOf("light", "dark")) {
            theme = t
            RuntimeEnvironment.setQualifiers(if (t == "dark") "+night" else "+notnight")
            draw()
        }
    }

    private fun main(ready: Boolean): Activity {
        val c = Robolectric.buildActivity(MainActivity::class.java)
        c.get().getSharedPreferences("MainActivity", Context.MODE_PRIVATE).edit().putBoolean("ready", ready).commit()
        return c.setup().get().also { pass(3400) }
    }

    private fun Activity.save(name: String) = window.decorView.save(name)
    private fun View.find(t: String): View? = if (this is TextView && text.toString() == t || contentDescription == t) this
        else (this as? ViewGroup)?.let { g -> (0 until g.childCount).firstNotNullOfOrNull { g.getChildAt(it).find(t) } }

    private fun press(root: View, t: String) {
        var v = root.find(t) ?: error("not found: $t")
        while (!v.hasOnClickListeners()) v = v.parent as View
        v.performClick()
        pass(800)
    }

    private fun talk(v: Voice) {
        v.start()
        for (i in 0 until 16) { v.hear(FloatArray(1600) { k -> (0.1 * kotlin.math.sin(k * 0.3) * (0.3 + kotlin.math.abs(kotlin.math.sin((i * 1600 + k) / 5200.0)))).toFloat() }); pass(100) }
    }

    @Test fun setup() = both {
        assumeNotNull(folder)
        shadowOf(app).denyPermissions(Manifest.permission.RECORD_AUDIO)
        main(false).save("setup-1")
        shadowOf(app).grantPermissions(Manifest.permission.RECORD_AUDIO)
        val a = main(false)
        a.save("setup-2")
        press(a.window.decorView, "روشنش کن")
        ShadowDialog.getLatestDialog().window!!.decorView.save("setup-2-sheet")
        val keyboards = shadowOf(app.getSystemService(InputMethodManager::class.java))
        keyboards.setEnabledInputMethodInfoList(listOf(InputMethodInfo(app.packageName, "VoiceKeyboard", "x", "x")))
        val b = main(false)
        b.save("setup-3")
        press(b.window.decorView, "بزن روش و حرف بزن") // the test has no engine: this ends as a failure does
        pass(300)
        b.save("setup-3-after")
        keyboards.setEnabledInputMethodInfoList(emptyList())
    }

    /** Somebody who is ready is asked once whether they want to see the help. */
    @Test fun welcome() = both {
        assumeNotNull(folder)
        shadowOf(app).grantPermissions(Manifest.permission.RECORD_AUDIO)
        val keyboards = shadowOf(app.getSystemService(InputMethodManager::class.java))
        keyboards.setEnabledInputMethodInfoList(listOf(InputMethodInfo(app.packageName, "VoiceKeyboard", "x", "x")))
        val a = main(false)
        val go = tr("تموم شد، بریم", "Done, let's go")
        fun View.shown(): Boolean = visibility == View.VISIBLE && (parent as? View)?.shown() != false
        // nothing is heard: after a while they may go on
        for (i in 0 until 3) if (a.window.decorView.find(go)?.shown() != true) { a.window.decorView.all().filterIsInstance<TalkButton>().single().performClick(); pass(1200) }
        press(a.window.decorView, go)
        ShadowDialog.getLatestDialog()!!.window!!.decorView.save("welcome")
        press(ShadowDialog.getLatestDialog()!!.window!!.decorView, tr("راهنما رو نشونم بده", "Show me the help"))
        assertEquals(HelpActivity::class.java.name, shadowOf(a).nextStartedActivity.component!!.className)
        keyboards.setEnabledInputMethodInfoList(emptyList())
    }

    /** Every text and button of the setup, on small and large phones of both languages. */
    @Test fun textsStayOffTheLine() {
        for (phone in listOf("en", "fa")) for (app in listOf("fa", "en")) for (w in listOf(280, 320, 360, 412, 600)) for (scale in listOf(1f, 1.5f, 2f)) {
            RuntimeEnvironment.setQualifiers("$phone-w${w}dp-h640dp-xhdpi")
            RuntimeEnvironment.setFontScale(scale)
            Lang.en = app == "en"
            for (granted in listOf(false, true)) {
                shadowOf(this.app).apply { if (granted) grantPermissions(Manifest.permission.RECORD_AUDIO) else denyPermissions(Manifest.permission.RECORD_AUDIO) }
                val page = main(false).window.decorView
                val d = page.resources.displayMetrics.density
                val steps = page.all().filterIsInstance<Steps>().single()
                val at = IntArray(2).also(steps::getLocationInWindow)
                for (v in steps.all().filter { (it is TextView || it is TalkButton) && it.width > 0 }) {
                    val x = IntArray(2).also(v::getLocationInWindow)[0] - at[0]
                    val gap = if (Lang.en) x / d else (steps.width - x - v.width) / d
                    assertTrue("$phone phone, $app app, $w dp, text x$scale: $gap", gap >= 60)
                }
            }
        }
        Lang.en = false
        RuntimeEnvironment.setFontScale(1f)
    }

    private fun View.all(): List<View> = listOf(this) + ((this as? ViewGroup)?.let { g -> (0 until g.childCount).flatMap { g.getChildAt(it).all() } } ?: emptyList())

    @Test fun languages() {
        assumeNotNull(folder)
        for ((name, en, q, scale) in listOf(Four("-en", true, "+w390dp-h800dp", 1f), Four("-small", false, "+w320dp-h640dp", 1.3f), Four("-en-small", true, "+w320dp-h640dp", 1.3f))) {
            RuntimeEnvironment.setQualifiers(q)
            RuntimeEnvironment.setFontScale(scale)
            Lang.en = en
            size = name
            both {
                shadowOf(app).denyPermissions(Manifest.permission.RECORD_AUDIO)
                main(false).save("setup-1")
                shadowOf(app).grantPermissions(Manifest.permission.RECORD_AUDIO)
                main(false).save("setup-2")
                main(true).save("home")
                settings()
                transcript()
                Robolectric.buildActivity(AboutActivity::class.java).setup().get().also { pass(600) }.save("about")
                Robolectric.buildActivity(WordsActivity::class.java).setup().get().also { pass(600) }.save("words")
            }
        }
        Lang.en = false
        size = ""
        RuntimeEnvironment.setFontScale(1f)
    }

    private fun settings() {
        for (p in listOf("", SettingsActivity.SPEECH, SettingsActivity.BUTTON, SettingsActivity.MENU, SettingsActivity.WRITING)) {
            val a = Robolectric.buildActivity(SettingsActivity::class.java, android.content.Intent().putExtra(SettingsActivity.PAGE, p)).setup().get()
            pass(600)
            // the whole page, however long
            val page = (a.window.decorView.all().filterIsInstance<android.widget.ScrollView>().first()).getChildAt(0)
            page.save(if (p.isEmpty()) "settings" else "settings-$p")
        }
        val m = Robolectric.buildActivity(SettingsActivity::class.java, android.content.Intent().putExtra(SettingsActivity.PAGE, SettingsActivity.MENU)).setup().get().also { pass(600) }
        val names = listOf(tr("اشتراک‌گذاری متن", "Share the text"), tr("کپی متن", "Copy the text"), tr("ترجمهٔ متن", "Translate the text"), tr("تغییر زبان گفتار", "Switch the speech language"), tr("عبارت‌های پرکاربرد", "Phrases I use a lot"), tr("دوباره نوشتن آخرین متن", "Write the last text again"))
        for ((i, n) in names.withIndex()) { press(m.window.decorView, n); if (i in listOf(1, 3, 5)) m.save("settings-menu-off-${i + 1}") }
        for (n in names) press(m.window.decorView, n)
        val now = 1_767_100_000_000
        History.write(app, listOf("فردا ساعت ده جلسه داریم، لطفاً فایل را برای همه بفرست.", "نان\nپنیر\nشیر", "The meeting is at ten tomorrow.").mapIndexed { i, t -> History.Said(now - i * 5_000_000L, t, if (i == 0) "We have a meeting tomorrow at ten, please send the file to everyone." else "") })
        val some = listOf("سلام، چطوری؟ خوبی؟", "نان\nپنیر\nشیر", "چند دقیقه دیگه بهت زنگ می‌زنم.", "آدرس: تهران، خیابان آزادی، نرسیده به میدان، کوچهٔ سوم، پلاک ۱۲، واحد ۴، زنگ دوم", "Thanks, see you tomorrow!")
        Settings(app).phrases = Phrases.write(some)
        Robolectric.buildActivity(HelpActivity::class.java).setup().get().also { pass(600) }.save("help")
        for (id in listOf("menu", "phrases")) Robolectric.buildActivity(HelpActivity::class.java, HelpActivity.of(app, id)).setup().get().also { pass(600) }.save("help-$id")
        val h = Robolectric.buildActivity(HistoryActivity::class.java).setup().get().also { pass(600) }
        h.save("history")
        press(h.window.decorView, tr("بشه عبارت پرکاربرد", "Add to my phrases"))
        ShadowDialog.getLatestDialog()!!.window!!.decorView.save("history-star")
        ShadowDialog.getLatestDialog()?.dismiss()
        pass(400)
        Robolectric.buildActivity(PhrasesActivity::class.java).setup().get().also { pass(600) }.save("phrases")
        Settings(app).phrases = ""
        Robolectric.buildActivity(PhrasesActivity::class.java).setup().get().also { pass(600) }.save("phrases-empty")
        History.write(app, emptyList())
        Robolectric.buildActivity(HistoryActivity::class.java).setup().get().also { pass(600) }.save("history-empty")
        val apps = shadowOf(app.packageManager)
        for ((id, name) in listOf("org.telegram.messenger" to "Telegram", "com.example.bank" to "همراه بانک", "com.example.notes" to "یادداشت")) {
            val i = android.content.pm.ActivityInfo().apply { packageName = id; this.name = "Main"; nonLocalizedLabel = name; applicationInfo = android.content.pm.ApplicationInfo().apply { packageName = id } }
            @Suppress("DEPRECATION")
            apps.addResolveInfoForIntent(android.content.Intent(android.content.Intent.ACTION_MAIN).addCategory(android.content.Intent.CATEGORY_LAUNCHER), android.content.pm.ResolveInfo().apply { activityInfo = i; nonLocalizedLabel = name })
        }
        Settings(app).hiddenApps = setOf("com.example.bank")
        Robolectric.buildActivity(AppsActivity::class.java).setup().get().also { Thread.sleep(400); pass(600) }.save("apps")
        Settings(app).hiddenApps = emptySet()
    }

    private fun transcript() {
        fun item(name: String, text: String, step: Transcript.Step, at: Float = -1f, message: String = "") =
            Transcript.Item(name, if (name.contains('.')) android.net.Uri.parse("content://x/$name") else null).also { it.final = text; it.step = step; it.progress = at; it.message = message }
        fun set(state: Transcript.State, vararg all: Transcript.Item) {
            Transcript.state = state
            Transcript.items = all.toList()
            Transcript.tell()
            pass(400)
        }
        fun full(i: Transcript.Item) = Robolectric.buildActivity(TextActivity::class.java, TextActivity.of(app, i)).setup().get().also { pass(600) }
        val a = Robolectric.buildActivity(TranscriptActivity::class.java).setup().get().also { pass(600) }
        a.save("transcript")
        press(a.window.decorView, tr("نوشتن صدای خود گوشی", "Write down the phone's own sound"))
        ShadowDialog.getLatestDialog()?.window?.decorView?.save("transcript-ask")
        ShadowDialog.getLatestDialog()?.dismiss()
        pass(400)
        val text = "امروز دربارهٔ برنامه‌ریزی روزانه حرف می‌زنیم. اولین قدم این است که کارهای مهم را از کارهای فوری جدا کنیم. ".repeat(5)
        val short = "امروز دربارهٔ برنامه‌ریزی روزانه حرف می‌زنیم."
        val sound = item(tr("صدای گوشی، ۱۴:۰۵", "The phone's sound, 14:05"), text, Transcript.Step.Working).also { it.partial = " بعد باید" }
        set(Transcript.State.Device, sound)
        full(sound).save("text-sound")
        val one = item("Voice 12.ogg", text, Transcript.Step.Working, 0.35f)
        set(Transcript.State.Files, one)
        full(one).run { save("text-file"); one.step = Transcript.Step.Done; one.message = tr("تا همین‌جا نوشتم، بقیه‌اش نه.", "Written down to here, not the rest."); set(Transcript.State.Idle, one); save("text-done")
            press(window.decorView, tr("ترجمه", "Translate")); settle { one.translated?.done == true }; save("text-translated") }
        val doubtful = item("Voice 12.ogg", "امروز کلی کار دارم که باید انجام بدم. اول باید برم دانشگاه، بعدش باید یه سری خرید انجام بدم و وقتی برگشتم خونه، می‌خوام چند ساعت روی پروژه‌ام کار کنم. " + text, Transcript.Step.Done)
        fun place(w: String, other: String) = doubtful.text.indexOf(w).let { Doubt(it, it + w.length, other) }
        doubtful.checking = 0.4f
        set(Transcript.State.Idle, doubtful)
        full(doubtful).run {
            save("text-checking")
            doubtful.checking = -1f
            doubtful.doubts = listOf(place("یه سری خرید", "یه سر خرید"), place("پروژه‌ام", "پروشم"), place("کارهای مهم", "کارای محرم"))
            Transcript.tell(); pass(400)
            save("text-doubts")
            val p = window.decorView.all().filterIsInstance<Paragraph>().first()
            val spans = (p.text as android.text.Spanned).getSpans(0, p.text.length, android.text.style.ClickableSpan::class.java)
            org.junit.Assert.assertEquals(3, spans.size)
            fun sheet() = ShadowDialog.getLatestDialog().window!!.decorView
            spans.minBy { (p.text as android.text.Spanned).getSpanStart(it) }.onClick(p); pass(600)
            sheet().save("text-doubt")
            press(sheet(), tr("خودم می‌نویسم", "I'll write it"))
            sheet().save("text-doubt-own")
            press(sheet(), tr("بذار جاش", "Put it in"))
            org.junit.Assert.assertEquals(2, doubtful.doubts.size)
            window.decorView.all().filterIsInstance<Paragraph>().first().let { v -> (v.text as android.text.Spanned).getSpans(0, v.text.length, android.text.style.ClickableSpan::class.java).minBy { (v.text as android.text.Spanned).getSpanStart(it) }.onClick(v) }
            pass(600)
            press(sheet(), "پروشم")
            assertTrue("روی پروشم کار کنم" in doubtful.text)
            save("text-doubt-changed")
            press(window.decorView, tr("برگردان", "Undo"))
            assertTrue("روی پروژه‌ام کار کنم" in doubtful.text && doubtful.doubts.size == 2)
            finish()
        }
        val files = arrayOf(item("Voice 12.ogg", short, Transcript.Step.Done), item("جلسهٔ دوشنبهٔ تیم طراحی و برنامه‌نویسی.mp4", text, Transcript.Step.Working, 0.62f), item("Podcast.mp3", short, Transcript.Step.Working, 0.08f), item("Lecture 4.m4a", "", Transcript.Step.Waiting))
        set(Transcript.State.Files, *files)
        a.save("files")
        (a.window.decorView.all().filterIsInstance<android.widget.ScrollView>().first()).getChildAt(0).save("files-all")
        set(Transcript.State.Idle, item("Voice 12.ogg", short, Transcript.Step.Done), item("جلسهٔ دوشنبه.mp4", text, Transcript.Step.Done), item("mute.mp4", "", Transcript.Step.Done, message = tr("این فایل صدا نداره.", "There is no sound in this file.")))
        (a.window.decorView.all().filterIsInstance<android.widget.ScrollView>().first()).getChildAt(0).save("files-done")
        press(a.window.decorView, tr("ذخیرهٔ همه", "Save all"))
        ShadowDialog.getLatestDialog().window!!.decorView.save("files-save")
        ShadowDialog.getLatestDialog()?.dismiss()
        pass(400)
        set(Transcript.State.Idle)
        a.finish()
        val q = Robolectric.buildActivity(QuickActivity::class.java).create().start().get().also { pass(600) }
        ShadowDialog.getLatestDialog().window!!.decorView.save("quick")
        q.finish()
    }

    @Test fun widget() {
        assumeNotNull(folder)
        val d = app.getDrawable(R.drawable.widget_mic)!!
        val b = Bitmap.createBitmap(256, 256, Bitmap.Config.ARGB_8888)
        d.setBounds(0, 0, 256, 256)
        d.draw(Canvas(b))
        File(folder!!, "widget.png").outputStream().use { b.compress(Bitmap.CompressFormat.PNG, 100, it) }
    }

    /** The app's own appearance wins over the phone's. */
    @Test fun appearance() {
        for ((phone, theme, night) in listOf(Triple("+notnight", "dark", true), Triple("+night", "light", false), Triple("+night", "", true))) {
            RuntimeEnvironment.setQualifiers(phone)
            Settings(app).theme = theme
            val a = Robolectric.buildActivity(SettingsActivity::class.java).setup().get()
            assertEquals("$phone $theme", if (night) 0xFF0E1512.toInt() else -1, a.getColor(R.color.bg))
        }
        Settings(app).theme = ""
    }

    @Test fun historyKeepsTheNewest() {
        History.write(app, emptyList())
        for (i in 1..305) History.add(app, "گفتهٔ $i\nخط دو")
        val all = History.read(app)
        assertEquals(300, all.size)
        assertEquals("گفتهٔ 305\nخط دو", all[0].text)
        History.write(app, all.drop(1))
        assertEquals("گفتهٔ 304\nخط دو", History.read(app)[0].text)
        History.write(app, emptyList())
        assertTrue(app.noBackupFilesDir.listFiles()!!.none { it.name.startsWith("history") })
    }

    @Test fun historyKeepsTranslations() {
        History.write(app, emptyList())
        History.add(app, "سلام.\nخوبی؟")
        History.add(app, "دوم")
        History.translated(app, "سلام.\nخوبی؟", "Hello.\nHow are you?")
        assertEquals(listOf("", "Hello.\nHow are you?"), History.read(app).map { it.translation })
        History.write(app, emptyList())
    }

    private data class Four(val a: String, val b: Boolean, val c: String, val d: Float)

    @Test fun home() = both {
        assumeNotNull(folder)
        shadowOf(app).grantPermissions(Manifest.permission.RECORD_AUDIO)
        Settings(app).words = "figma = فیگما\nGitHub = گیت‌هاب\nSlack = اسلک\ndemo = دمو"
        main(true).finish()
        val first = Robolectric.buildActivity(MainActivity::class.java).setup().get()
        for (i in 0..7) {
            if (i == 0) pass(32)
            val v = first.window.decorView
            val b = Bitmap.createBitmap(v.width, v.height, Bitmap.Config.ARGB_8888)
            v.draw(Canvas(b))
            File(folder!!, "home-arrive-$i$size-$theme.png").outputStream().use { b.compress(Bitmap.CompressFormat.PNG, 100, it) }
            pass(400)
        }
        first.finish()
        val a = main(true)
        a.save("home")
        press(a.window.decorView, "زبان گفتار")
        ShadowDialog.getLatestDialog().window!!.decorView.save("home-language")
        val said = a.window.decorView.all().filterIsInstance<Said>().single()
        said.show("فردا ساعت ده جلسه داریم، لطفاً فایل را برای همه بفرست.", "")
        (a.window.decorView.all().filterIsInstance<TextView>().first { it.text == "کپی متن" }.parent as View).visibility = View.VISIBLE
        a.save("home-said")
        press(a.window.decorView, "کپی متن")
        assertEquals(said.words, app.getSystemService(android.content.ClipboardManager::class.java).primaryClip!!.getItemAt(0).text)
        a.save("home-copied")
        History.write(app, listOf(History.Said(1, said.words)))
        press(a.window.decorView, "ترجمه")
        settle { History.read(app).firstOrNull()?.translation.orEmpty().isNotEmpty() }
        a.save("home-translated")
        settings()
        transcript()
        press(Robolectric.buildActivity(SettingsActivity::class.java, android.content.Intent().putExtra(SettingsActivity.PAGE, SettingsActivity.SPEECH)).setup().get().also { pass(600) }.window.decorView, "شکل عددها")
        ShadowDialog.getLatestDialog().window!!.decorView.save("settings-digits")
        Robolectric.buildActivity(AboutActivity::class.java).setup().get().also { pass(600) }.save("about")
        press(a.window.decorView, "کیبورد صوتی")
        ShadowDialog.getLatestDialog().window!!.decorView.save("home-keyboard")
        WordsActivity.english = { Words.known(File("../../engine/core/src/english.tsv").readLines().filter { it.isNotEmpty() && it[0] !in "#!" }.joinToString("\n")) }
        val w = Robolectric.buildActivity(WordsActivity::class.java).setup().get()
        pass(600)
        w.save("words")
        press(w.window.decorView, "حذف GitHub")
        w.save("words-deleted")
        press(w.window.decorView, "effort")
        assertEquals(setOf("effort"), Settings(app).persianWords)
        fun whole(name: String) = w.window.decorView.all().filterIsInstance<android.widget.ScrollView>().first().getChildAt(0).save(name)
        pass(600)
        whole("words-known")
        val search = w.window.decorView.all().filterIsInstance<android.widget.EditText>().last()
        search.setText("ددلا"); pass(100)
        whole("words-search")
        search.setText("کوبرنتیز"); pass(100)
        whole("words-none")
        press(w.window.decorView, "اضافه‌اش کن")
        assertEquals("کوبرنتیز", w.window.decorView.all().filterIsInstance<android.widget.EditText>().first().text.toString())
        w.finish()
        Settings(app).persianWords = emptySet()
    }

    @Test fun keyboard() = both {
        assumeNotNull(folder)
        val s = Robolectric.buildService(VoiceKeyboard::class.java).create().get()
        val v = s.onCreateInputView()
        val d = v.resources.displayMetrics.density
        v.measure(View.MeasureSpec.makeMeasureSpec((390 * d).toInt(), View.MeasureSpec.EXACTLY), View.MeasureSpec.UNSPECIFIED)
        v.layout(0, 0, v.measuredWidth, v.measuredHeight)
        v.save("keyboard")
    }

    @Test fun lines() = both {
        assumeNotNull(folder)
        app.setTheme(R.style.App)
        fun <V : View> lay(v: V, w: Int, h: Int) = v.apply {
            val d = resources.displayMetrics.density
            measure(View.MeasureSpec.makeMeasureSpec((w * d).toInt(), View.MeasureSpec.EXACTLY), View.MeasureSpec.makeMeasureSpec((h * d).toInt(), View.MeasureSpec.EXACTLY))
            layout(0, 0, measuredWidth, measuredHeight)
        }
        for (stacked in listOf(false, true)) {
            val voice = Voice()
            val b = lay(TalkButton(app, voice, stacked), if (stacked) 370 else 342, if (stacked) 128 else 76)
            val n = if (stacked) "talk-keyboard" else "talk"
            b.save(n)
            b.state = Talk.State.Recording
            val p = Bitmap.createBitmap(b.width, b.height, Bitmap.Config.ARGB_8888)
            repeat(60) { b.draw(Canvas(p)); pass(16) }
            talk(voice)
            p.eraseColor(0)
            b.draw(Canvas(p))
            File(folder!!, "$n-recording-$theme.png").outputStream().use { p.compress(Bitmap.CompressFormat.PNG, 100, it) }
        }
    }

    class Host : AccessibilityService() {
        override fun onAccessibilityEvent(e: android.view.accessibility.AccessibilityEvent?) {}
        override fun onInterrupt() {}
    }

    /** The menu of the button, by itself. */
    private fun menus(s: Host) {
        for ((name, left, n) in listOf(Triple("five", false, 5), Triple("right", false, 4), Triple("left", true, 4), Triple("three", false, 3), Triple("one", false, 1))) {
            val m = Menu(s, 1f, left, false) {}
            m.open(500, 600, 0, 1600, listOf(Menu.Entry("", icon = R.drawable.ic_copy) {}, Menu.Entry("", icon = R.drawable.ic_star) {}, Menu.Entry("", word = "EN") {}, Menu.Entry("", icon = R.drawable.ic_translate) {}, Menu.Entry("", icon = R.drawable.ic_share) {}).take(n))
            pass(600)
            val p = Bitmap.createBitmap(m.width, m.height, Bitmap.Config.ARGB_8888)
            Canvas(p).drawColor(0xFFE7EAEE.toInt())
            m.draw(Canvas(p))
            File(folder!!, "bubble-menu-$name.png").outputStream().use { p.compress(Bitmap.CompressFormat.PNG, 100, it) }
            m.close()
            pass(200)
        }
    }

    private fun phrases(s: Host) {
        val l = PhraseList(s, false, listOf("سلام، چطوری؟ خوبی؟", "چند دقیقه دیگه بهت زنگ می‌زنم.", "آدرس: تهران، خیابان آزادی، نرسیده به میدان، کوچهٔ سوم، پلاک ۱۲، واحد ۴، زنگ دوم", "Thanks, see you tomorrow!", "دمت گرم")) {}
        l.open(120, 600, 780, 1600)
        pass(600)
        val p = Bitmap.createBitmap(l.width, l.height, Bitmap.Config.ARGB_8888)
        Canvas(p).drawColor(0xFFE7EAEE.toInt())
        l.draw(Canvas(p))
        File(folder!!, "bubble-phrases.png").outputStream().use { p.compress(Bitmap.CompressFormat.PNG, 100, it) }
        l.close()
        pass(200)
    }

    private fun doubts(s: Host) {
        val t = "فردا ساعت ده با مدیر پروژم جلسه داریم و باید گزارش رو سر وقت بفرستیم."
        fun at(w: String, o: String) = t.indexOf(w).let { Doubt(it, it + w.length, o) }
        val put = mutableListOf<String>()
        val l = DoubtCard(s, false, Fixes(t, listOf(at("پروژم", "پروژه‌ام"), at("سر وقت", "سروقت")))) { _, new -> put += new; true }
        l.open(120, 600, 780, 1600)
        pass(600)
        fun shot(name: String) {
            l.layout(0, 0, l.width, l.measuredHeight)
            val p = Bitmap.createBitmap(l.width, l.height, Bitmap.Config.ARGB_8888)
            Canvas(p).drawColor(0xFFE7EAEE.toInt())
            l.draw(Canvas(p))
            File(folder!!, "bubble-doubts$name.png").outputStream().use { p.compress(Bitmap.CompressFormat.PNG, 100, it) }
        }
        shot("")
        l.all().first { it.contentDescription?.contains("پروژه‌ام") == true }.performClick()
        Thread.sleep(200); pass(100)
        assertEquals(listOf(t.replace("پروژم", "پروژه‌ام")), put)
        shot("-fixed")
        l.close()
        pass(200)
        fun small(v: View, wide: Int, high: Int, name: String) {
            v.measure(View.MeasureSpec.makeMeasureSpec(wide, if (wide > 0) View.MeasureSpec.EXACTLY else 0), View.MeasureSpec.makeMeasureSpec(high, if (high > 0) View.MeasureSpec.EXACTLY else 0))
            v.layout(0, 0, v.measuredWidth, v.measuredHeight)
            val p = Bitmap.createBitmap(v.width, v.height, Bitmap.Config.ARGB_8888)
            Canvas(p).drawColor(0xFFE7EAEE.toInt())
            v.draw(Canvas(p))
            File(folder!!, "mark-$name.png").outputStream().use { p.compress(Bitmap.CompressFormat.PNG, 100, it) }
        }
        small(Choice(s, "پروژم", "پروژه‌ام") {}, 0, 0, "choice")
        small(Mark(s), 160, 70, "line")
        small(Dot(s, 2) {}, 80, 80, "dot")
    }

    @Test fun bubble() {
        assumeNotNull(folder)
        val s = Robolectric.buildService(Host::class.java).create().get()
        val voice = Voice()
        val b = Bubble(s, voice, {}, {})
        // the entrance
        b.show()
        fun shot(name: String) {
            val p = Bitmap.createBitmap(b.width.coerceAtLeast(1), b.height.coerceAtLeast(1), Bitmap.Config.ARGB_8888)
            Canvas(p).drawColor(0xFFE7EAEE.toInt())
            b.draw(Canvas(p))
            File(folder!!, "bubble-$name.png").outputStream().use { p.compress(Bitmap.CompressFormat.PNG, 100, it) }
        }
        for (i in 1..6) { pass(110); shot("comes-$i") }
        pass(1000); shot("idle")
        for (a in Act.entries) {
            // every act on one strip, on the disc it is drawn on
            val p = Bitmap.createBitmap(12 * 150, 150, Bitmap.Config.ARGB_8888)
            for (i in 0 until 12) Canvas(p).run {
                translate(i * 150f + 9, 9f); scale(3f, 3f)
                val ink = android.graphics.Paint(android.graphics.Paint.ANTI_ALIAS_FLAG).apply { color = 0xFF0E1512.toInt() }
                drawCircle(22f, 22f, 22f, ink)
                Line.mic(this, 22f, 22f, 1f, 1f, a.pose((i + 0.5f) / 12))
            }
            File(folder!!, "act-${a.name}.png").outputStream().use { p.compress(Bitmap.CompressFormat.PNG, 100, it) }
        }
        // the changes of shape: to the line of the voice, and to the wheel
        val p = Bitmap.createBitmap(10 * 150, 9 * 145, Bitmap.Config.ARGB_8888)
        for (i in 0..8) Canvas(p).run {
            val m = i / 8f
            translate(9f, i * 145f + 5); scale(3f, 3f)
            val ink = android.graphics.Paint(android.graphics.Paint.ANTI_ALIAS_FLAG).apply { color = 0xFF0E1512.toInt() }
            val w = mix(44f, 136f, m)
            drawRoundRect(0f, 0f, w, 44f, 22f, 22f, ink)
            Line.draw(this, mix(22f, 17f, m), mix(22f, 92f, m), 22f, 14f, 4f, 3f, null, 0.3f, smooth((m - 0.5f) / 0.35f))
            Line.melt(this, 22f, 22f, mix(22f, 92f, m), mix(22f, 17f, m), m, 1f)
            translate(170f, 0f)
            drawCircle(22f, 22f, 22f, ink)
            Line.mic(this, 22f, 22f, 1f, 1f, gear = m)
        }
        File(folder!!, "shapes.png").outputStream().use { p.compress(Bitmap.CompressFormat.PNG, 100, it) }
        File(folder!!, "bubble-on-all.png").outputStream().use { o ->
            val p = Bitmap.createBitmap(b.width * 4, b.height, Bitmap.Config.ARGB_8888)
            for ((i, back) in listOf(0xFFFFFFFF, 0xFF7FB9A0, 0xFF808890, 0xFF0B141A).withIndex()) Canvas(p).run {
                translate(b.width * i.toFloat(), 0f); clipRect(0, 0, b.width, b.height); drawColor(back.toInt()); b.draw(this)
            }
            p.compress(Bitmap.CompressFormat.PNG, 100, o)
        }
        voice.start()
        b.mode = Bubble.Mode.Recording
        for (i in 1..4) { pass(60); shot("opening-$i") }
        pass(900); talk(voice); shot("recording")
        voice.stop()
        b.mode = Bubble.Mode.Busy
        pass(500); shot("busy")
        b.say("چیزی نشنیدم. دوباره بزن.")
        pass(1000); shot("message")
        b.say("جای نوشتن بسته شد. بقیهٔ متن رو کپی کردم، هر جا خواستی بچسبون.")
        pass(1000); shot("message-long")
        pass(5000); shot("idle-again")
        Settings(app).language = "en"
        b.tongue("English", "English")
        pass(600); shot("switched")
        pass(2500); shot("idle-english")
        menus(s)
        phrases(s)
        doubts(s)
        Settings(app).translate = true
        b.look()
        pass(300); shot("translate-english")
        Settings(app).language = "fa"
        b.look()
        pass(300); shot("translate")
        voice.start()
        b.mode = Bubble.Mode.Recording
        pass(900); talk(voice); shot("translate-recording")
    }
}
