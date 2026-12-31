package ir.minevisamapp

import android.annotation.SuppressLint
import android.app.Activity
import android.content.Intent
import android.content.res.ColorStateList
import android.graphics.drawable.GradientDrawable
import android.graphics.drawable.RippleDrawable
import android.media.projection.MediaProjectionConfig
import android.media.projection.MediaProjectionManager
import android.net.Uri
import android.os.Build
import android.os.Bundle
import android.text.TextUtils
import android.view.View
import android.view.ViewGroup.LayoutParams.MATCH_PARENT
import android.view.ViewGroup.LayoutParams.WRAP_CONTENT
import android.widget.LinearLayout
import android.widget.TextView

/** Files, and what the phone plays, to text: a card for each, several at work at the same time. */
class TranscriptActivity : Paper() {
    private var waiting = false
    /** The next one that comes is shown in full: how many there are before it; -1: not so. */
    private var openAfter = -1
    private lateinit var intro: View
    private lateinit var status: TextView
    private lateinit var language: TextView
    private lateinit var begin: View
    private lateinit var tools: Flow
    private lateinit var cards: LinearLayout
    private lateinit var tip: View
    private lateinit var doubts: View
    private lateinit var doubtNote: View
    private lateinit var clear: View
    private lateinit var sound: View
    private lateinit var stopAll: View
    private lateinit var add: View
    private lateinit var together: List<View>
    private var due = false
    private val changed: () -> Unit = { if (!due) { due = true; root.postDelayed({ due = false; update() }, 80) } }

    override fun onCreate(state: Bundle?) {
        super.onCreate(state)
        waiting = state?.getBoolean("waiting") ?: false
        page()
        refresh = { if (waiting && mic) { waiting = false; askSound() }; update() }
        if (state == null) shared(intent)
    }

    override fun onNewIntent(i: Intent) {
        super.onNewIntent(i)
        shared(i)
    }

    override fun onStart() { super.onStart(); Transcript.changed += changed; update() }
    override fun onStop() { Transcript.changed -= changed; super.onStop() }

    override fun onSaveInstanceState(o: Bundle) {
        super.onSaveInstanceState(o)
        o.putBoolean("waiting", waiting)
    }

    /** «Share» in another app, with this one. */
    @Suppress("DEPRECATION")
    private fun shared(i: Intent) {
        if (i.flags and Intent.FLAG_ACTIVITY_LAUNCHED_FROM_HISTORY != 0) return
        if (i.action == Intent.ACTION_SEND) files(listOfNotNull(i.getParcelableExtra(Intent.EXTRA_STREAM)))
        if (i.action == Intent.ACTION_SEND_MULTIPLE) files(i.getParcelableArrayListExtra<Uri>(Intent.EXTRA_STREAM).orEmpty())
    }

    private fun files(f: List<Uri>) {
        if (f.isEmpty()) return
        if (Transcript.state == Transcript.State.Device) return offer(tr("هنوز دارم صدای گوشی رو می‌نویسم. اول اون رو تموم کن.", "The phone's sound is still being written down. Finish that first."))
        openAfter = if (f.size == 1 && Transcript.items.isEmpty()) 0 else -1
        // an app may share a file without letting others read it
        try { TranscriptService.files(this, f) } catch (_: SecurityException) { offer(tr("اون برنامه اجازه نداد فایلش رو باز کنم.", "That app did not let me open its file.")) }
    }

    override fun parts(which: Int): List<Papers.Part> {
        val all = if (which < 0) Transcript.written else listOfNotNull(Transcript.find(which))
        return all.flatMap { parts(if (which < 0) it.name else "", it.text, it.translated) }
    }

    override fun name(which: Int) = Transcript.find(which)?.takeIf { it.file != null }?.name.orEmpty()

    // ---- what is shown

    private fun page() {
        val names = listOf("fa" to tr("فارسی", "Persian"), "en" to tr("انگلیسی", "English"))
        fun now() = names.first { it.first == settings.language }.second
        val r = row(R.drawable.i_speech, tr("زبان گفتار", "Speech language"), now()) { pick(tr("توی این صدا به چه زبانی حرف می‌زنن؟", "Which language is spoken?"), names, settings.language) { settings.language = it; language.text = now(); update() } }
        language = r.second
        intro = label(tr("ویدیو، پادکست یا ویس بده تا متنش رو برات بنویسم. همه‌اش هم روی گوشی خودت.", "Writes down a video, a podcast or a voice message, all on this phone."), 16f, R.color.mut).apply { pad(0, 0, 0, 14) }
        status = label("", 15f, R.color.mut).apply { pad(0, 0, 0, 12); accessibilityLiveRegion = View.ACCESSIBILITY_LIVE_REGION_POLITE }
        begin = column(
            go(tr("انتخاب فایل‌ها", "Choose files"), R.drawable.i_folder) { choose() },
            quiet(tr("نوشتن صدای خود گوشی", "Write down the phone's own sound"), R.drawable.i_sound) { explainSound() }.apply { visible(this, Build.VERSION.SDK_INT >= 29) },
        )
        stopAll = pill(tr("توقف همه", "Stop all"), R.drawable.ic_stop) { Transcript.stopAll() }
        sound = pill(tr("صدای گوشی", "Phone's sound"), R.drawable.i_sound) { explainSound() }
        together = listOf(
            pill(tr("کپی همه", "Copy all"), R.drawable.ic_copy) { copy(parts(-1)) },
            pill(tr("ذخیرهٔ همه", "Save all"), R.drawable.ic_save) { ask(-1) },
        )
        add = pill(tr("اضافه کردن فایل", "Add files"), R.drawable.ic_plus) { choose() }
        doubts = ruled(toggle(R.drawable.i_doubt, tr("کلمه‌های مشکوک رو رنگی کن", "Colour doubtful words"), settings.doubts) { t ->
            t.isChecked = !t.isChecked
            settings.doubts = t.isChecked
            if (!t.isChecked) Transcript.unmark() else if (Transcript.written.any { it.file != null }) TranscriptService.check(this)
        }.first)
        doubtNote = note(tr("هر فایل فارسی رو یه بار دیگه با یه مدل دیگه هم می‌خونم. جاهایی که دو تا مدل یه چیز نشنیدن رنگی می‌شن تا خودت نگاه کنی. متن زودتر آماده‌ست، ولی کار گوشی حدوداً دو برابر می‌شه.",
            "Each file in Persian is read once more by another model. Where the two did not hear the same, the words get a colour, for you to look at. The text is ready before that, but the phone has about twice as much to do."))
        tools = Flow(this, dp(8)).apply {
            pad(0, 16, 0, 16)
            addView(add)
            addView(sound)
            addView(stopAll)
            for (v in together) addView(v)
        }
        cards = column()
        tip = label(tr("هر چند تا فایل خواستی با هم انتخاب کن؛ چند تاشون هم‌زمان نوشته می‌شن. برای ویس راه سریع‌تری هم هست: توی همون برنامه «اشتراک‌گذاری» رو بزن و Minevisam رو انتخاب کن.",
            "Choose as many files as you like; several are written down at the same time. Quicker for a voice message: tap “Share” in that app, and choose Minevisam."), 14f, R.color.mut).apply { pad(0, 16, 0, 0) }
        clear = quiet(tr("پاک کردن لیست", "Clear the list"), R.drawable.i_delete) { Transcript.clear() }
        show(column(title(tr("صدا و فایل به متن", "Sound and files to text")), column(intro, status, ruled(r.first), doubts, doubtNote, rule(), begin, tools, cards, tip, clear).apply { pad(24, 14, 24, 28) }))
    }

    private fun update() {
        if (isDestroyed) return
        val t = Transcript
        if (openAfter in 0 until t.items.size) { openAfter = -1; startActivity(TextActivity.of(this, t.items.last())) }
        val some = t.items.isNotEmpty()
        val ready = t.written.size
        val atWork = t.items.count { it.step == Transcript.Step.Working || it.step == Transcript.Step.Stopping }
        val behind = t.items.count { it.step == Transcript.Step.Waiting }
        fun n(i: Int) = String.format(Lang.locale, "%d", i)
        status.text = when {
            t.message.isNotEmpty() -> t.message
            t.state == Transcript.State.Files && t.items.size > 1 -> tr("${n(atWork)} تا داره نوشته می‌شه", "$atWork being written") + (if (behind > 0) tr("، ${n(behind)} تا توی صفه", ", $behind waiting") else "") + tr(". می‌تونی بری سراغ کارهای دیگه‌ات.", ". You can do other things meanwhile.")
            else -> ""
        }
        visible(status, status.text.isNotEmpty())
        visible(intro, !some)
        visible(begin, !some)
        visible(tip, !some)
        val can = settings.language == "fa" && !Engine.small(this)
        visible(doubts, can)
        visible(doubtNote, can && !some)
        visible(tools, some)
        visible(sound, !t.busy && Build.VERSION.SDK_INT >= 29)
        visible(add, t.state != Transcript.State.Device)
        visible(stopAll, t.busy && atWork + behind > 1)
        for (v in together) visible(v, ready > 1)
        visible(clear, some && !t.busy)
        while (cards.childCount > t.items.size) cards.removeViewAt(cards.childCount - 1)
        for ((k, i) in t.items.withIndex()) (cards.getChildAt(k) as? Card ?: Card().also { cards.addView(it) }).show(i)
    }

    /** One file: how far it is, the last words, and what can be done with it. A tap shows all of it. */
    @SuppressLint("ViewConstructor")
    private inner class Card : LinearLayout(this@TranscriptActivity) {
        private var item: Transcript.Item? = null
        private val name = label("", 16f, weight = 700).apply { isSingleLine = true; ellipsize = TextUtils.TruncateAt.MIDDLE; textDirection = View.TEXT_DIRECTION_FIRST_STRONG }
        private val how = label("", 14f, R.color.mut)
        private val bar = Bar(context).apply { layoutParams = size(MATCH_PARENT, WRAP_CONTENT, top = 8, bottom = 6) }
        private val words = label("", 15f, line = 1.7f).apply { pad(0, 6, 0, 0); maxLines = 3; ellipsize = TextUtils.TruncateAt.END }
        private val stop = pill(tr("توقف", "Stop"), R.drawable.ic_stop) { item?.let(Transcript::stop) }
        private val written = listOf(
            pill(tr("کپی", "Copy"), R.drawable.ic_copy) { item?.let { copy(it.text) } },
            pill(tr("ذخیره", "Save"), R.drawable.ic_save) { item?.let { ask(it.id) } },
            pill(tr("ترجمه", "Translate"), R.drawable.ic_translate) { item?.let { startActivity(TextActivity.of(context, it, translate = true)) } },
        )
        private val tools = Flow(context, dp(8)).apply { pad(0, 12, 0, 0); addView(stop); for (v in written) addView(v) }

        init {
            orientation = VERTICAL
            pad(18, 14, 18, 16)
            layoutParams = size(MATCH_PARENT, WRAP_CONTENT, bottom = 12)
            background = RippleDrawable(ColorStateList.valueOf(RIPPLE), GradientDrawable().apply { setColor(getColor(R.color.bg)); cornerRadius = dp(20).toFloat(); setStroke(dp(1), getColor(R.color.off)) }, null)
            for (v in listOf(name, how, bar, words, tools)) addView(v)
            setOnClickListener { item?.let { startActivity(TextActivity.of(context, it)) } }
        }

        fun show(i: Transcript.Item) {
            item = i
            if (name.text.toString() != i.name) name.text = i.name
            val t = if (i.translated?.working == true) tr("دارم ترجمه می‌کنم…", "Translating…") else how(i).ifEmpty { if (i.translated?.done == true) tr("نوشته و ترجمه شد", "Written and translated") else tr("نوشته شد", "Written") }
            if (how.text.toString() != t) how.text = t
            visible(bar, !i.done && i.progress >= 0)
            bar.at = i.progress
            // the end of it while it grows, and then how it begins
            val some = if (i.done) i.final.take(400) else (i.final + i.partial).takeLast(400)
            val w = LiveText.plain(some).replace('\n', ' ').let { if (i.done || it.length < 90) it else "…" + it.takeLast(90).substringAfter(' ') }
            if (words.text.toString() != w) { turn(words, w); words.text = w }
            visible(words, w.isNotEmpty())
            visible(stop, i.step == Transcript.Step.Waiting || i.step == Transcript.Step.Working)
            for (v in written) visible(v, i.done && w.isNotEmpty())
            visible(tools, i.step != Transcript.Step.Stopping && (!i.done || w.isNotEmpty()))
        }
    }

    // ---- the phone's own sound

    private fun explainSound() {
        if (!mic) { waiting = true; return askMic() }
        askSound()
    }

    private fun askSound() = open(
        tr("صدای خود گوشی", "The phone's own sound"),
        label(tr("الان اندروید می‌پرسه اجازهٔ ضبط یا اشتراک‌گذاری صفحه رو می‌دی یا نه. برای گرفتن صدا راه دیگه‌ای نداره. من فقط صدا رو می‌گیرم؛ صفحه‌ات رو نمی‌بینم و صدا رو هم نگه نمی‌دارم.",
            "Android now asks whether you allow recording or sharing the screen. It has no other way to give its sound. This app takes only the sound: it does not see your screen, and does not keep the sound."), 15.5f, R.color.mut).apply { pad(0, 0, 0, 10) },
        label(tr("بعضی برنامه‌ها، و همهٔ تماس‌ها، نمی‌ذارن صداشون گرفته بشه.", "Some apps, and all calls, do not let their sound be taken."), 15.5f, R.color.mut).apply { pad(0, 0, 0, 10) },
        go(tr("فهمیدم، شروع کن", "I see, start")) { close(); consent() },
        quiet(tr("الان نه", "Not now")) { close() },
    )

    private fun consent() {
        val m = getSystemService(MediaProjectionManager::class.java)
        // of the whole phone: one app alone would give only its own sound
        startActivityForResult(if (Build.VERSION.SDK_INT >= 34) m.createScreenCaptureIntent(MediaProjectionConfig.createConfigForDefaultDisplay()) else m.createScreenCaptureIntent(), SOUND)
    }

    // ---- files

    private fun choose() = safely { startActivityForResult(Intent(Intent.ACTION_OPEN_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE).setType("*/*").putExtra(Intent.EXTRA_ALLOW_MULTIPLE, true).putExtra(Intent.EXTRA_MIME_TYPES, arrayOf("audio/*", "video/*", "application/ogg")), FILE) }

    @Deprecated("Deprecated in Java")
    override fun onActivityResult(asked: Int, result: Int, i: Intent?) {
        @Suppress("DEPRECATION")
        super.onActivityResult(asked, result, i)
        if (result != Activity.RESULT_OK || i == null) return
        when (asked) {
            SOUND -> { openAfter = Transcript.items.size; TranscriptService.device(this, i) }
            FILE -> files(i.clipData?.let { c -> (0 until c.itemCount).mapNotNull { c.getItemAt(it).uri } } ?: listOfNotNull(i.data))
        }
    }

    private companion object {
        const val SOUND = 10
        const val FILE = 11
    }
}
