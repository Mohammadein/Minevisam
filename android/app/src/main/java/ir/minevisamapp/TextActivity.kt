package ir.minevisamapp

import android.content.Context
import android.content.Intent
import android.icu.text.SimpleDateFormat
import android.icu.util.ULocale
import android.os.Bundle
import android.text.Spannable
import android.text.SpannableString
import android.text.style.ForegroundColorSpan
import android.util.TypedValue
import android.view.View
import android.view.ViewGroup.LayoutParams.MATCH_PARENT
import android.widget.LinearLayout
import android.widget.ScrollView
import android.view.inputmethod.EditorInfo
import android.widget.TextView
import java.util.Date

/** One text in full, with its translation: of a file, also while it is being written down, or something said before. */
class TextActivity : Paper() {
    private var item: Transcript.Item? = null
    private var past: History.Said? = null
    /** Of what was said before; a file keeps its own. */
    private var mine: Translated? = null
    private var other: Translated?
        get() = item?.let { it.translated } ?: mine
        set(t) { item?.let { it.translated = t } ?: run { mine = t } }
    override val time get() = past?.time ?: super.time

    private lateinit var state: TextView
    private lateinit var bar: Bar
    private lateinit var talk: TalkButton
    private lateinit var stop: View
    private lateinit var tools: Flow
    private lateinit var translate: TextView
    private lateinit var copyOther: View
    private lateinit var warning: View
    private lateinit var body: LinearLayout
    private var due = false
    private val changed: () -> Unit = {
        // hundreds a second, with fast phones and several files
        if (!due) { due = true; root.postDelayed({ due = false; update() }, 80) }
    }

    override fun onCreate(state: Bundle?) {
        super.onCreate(state)
        item = Transcript.find(intent.getIntExtra(ITEM, 0))
        if (item == null) past = intent.getLongExtra(TIME, 0).let { t -> History.read(this).firstOrNull { it.time == t } }
        if (item == null && past == null) return finish()
        mine = past?.let { if (it.translation.isEmpty()) null else Translated(it.text, it.translation) }
        page()
        update()
        if (state == null && intent.getBooleanExtra(TRANSLATE, false)) translate()
    }

    override fun onStart() { super.onStart(); if (item != null) { Transcript.changed += changed; update() } }
    override fun onStop() { Transcript.changed -= changed; super.onStop() }
    override fun onDestroy() { mine?.cancel(); super.onDestroy() }

    private val text get() = item?.text ?: past?.text.orEmpty()
    override fun parts(which: Int) = parts("", text, other)
    override fun name(which: Int) = item?.takeIf { it.file != null }?.name.orEmpty()

    private fun translate() {
        val t = other ?: Translated(text).also { other = it }
        t.start(this) { if (!isDestroyed) changed() }
    }

    private fun page() {
        state = label("", 15f, R.color.mut).apply { pad(0, 0, 0, 12); accessibilityLiveRegion = View.ACCESSIBILITY_LIVE_REGION_POLITE }
        bar = Bar(this).apply { layoutParams = size(MATCH_PARENT, android.view.ViewGroup.LayoutParams.WRAP_CONTENT, bottom = 16) }
        talk = TalkButton(this, Transcript.voice).apply { state = Talk.State.Recording; layoutParams = size(MATCH_PARENT, 76, bottom = 14); setOnClickListener { item?.let(Transcript::stop) } }
        stop = Flow(this, dp(8)).apply { pad(0, 0, 0, 18); addView(pill(tr("توقف", "Stop"), R.drawable.ic_stop) { item?.let(Transcript::stop) }) }
        translate = pill(tr("ترجمه", "Translate"), R.drawable.ic_translate) { translate() }
        copyOther = pill(tr("کپی ترجمه", "Copy translation"), R.drawable.ic_copy) { other?.let { copy(it.translation) } }
        tools = Flow(this, dp(8)).apply {
            pad(0, 0, 0, 18)
            addView(pill(tr("کپی", "Copy"), R.drawable.ic_copy) { copy(text) })
            addView(translate)
            addView(copyOther)
            addView(pill("Word", R.drawable.ic_page) { save("docx", 0) })
            addView(pill("PDF", R.drawable.ic_page) { save("pdf", 0) })
        }
        warning = label(CAUTION, 14f, R.color.mut).apply { pad(0, 0, 0, 14) }
        body = column()
        val title = item?.name ?: SimpleDateFormat(if (Lang.en) "d MMMM, HH:mm" else "d MMMM، HH:mm", ULocale(if (Lang.en) "en" else "fa_IR@calendar=persian")).format(Date(past!!.time))
        show(column(title(title), column(state, bar, talk, stop, tools, warning, body).apply { pad(24, 14, 24, 28) }))
    }

    private fun update() {
        if (isDestroyed || !::body.isInitialized) return
        val i = item
        val t = other
        // a recording with nothing in it goes from the list; its reason is told there
        if (i != null && Transcript.find(i.id) == null) return finish()
        val live = i != null && !i.done
        state.text = when {
            t?.working == true -> tr("دارم ترجمه می‌کنم… ", "Translating… ") + percent(t.to.size.toFloat() / t.from.size)
            t?.failed == true -> tr("نتونستم ترجمه‌اش کنم. دوباره امتحان کن.", "I could not translate it. Try again.")
            i != null && i.doubts.isNotEmpty() -> how(i) + tr(". بزن روی کلمهٔ رنگی و درستش رو انتخاب کن.", ". Tap a coloured word and choose the right one.")
            i != null -> how(i)
            else -> ""
        }
        visible(state, state.text.isNotEmpty())
        val at = if (t?.working == true) t.to.size.toFloat() / t.from.size else if (live) i.progress else -1f
        visible(bar, at >= 0)
        bar.at = at
        visible(talk, live && i.file == null)
        if (live && i.step == Transcript.Step.Stopping) talk.state = Talk.State.Finishing
        visible(stop, live && i.file != null && i.step != Transcript.Step.Stopping)
        visible(tools, !live && text.isNotEmpty())
        visible(translate, t == null || t.failed)
        visible(copyOther, t?.done == true)
        visible(warning, t != null && t.to.isNotEmpty())

        val scroll = root.getChildAt(0) as? ScrollView
        val atEnd = scroll != null && scroll.getChildAt(0).let { it.bottom - scroll.height - scroll.scrollY < dp(80) }
        val partial = if (live) LiveText.plain(i.final + i.partial).drop(text.length) else ""
        write(text, partial, t?.to.orEmpty(), if (live) emptyList() else i?.doubts.orEmpty())
        if (atEnd && live) scroll?.post { scroll.scrollTo(0, scroll.getChildAt(0).height) }
    }

    /** One view for each paragraph (long texts stay light), with its translation under it. */
    private fun write(text: String, partial: String, other: List<String>, doubts: List<Doubt>) {
        val all = Papers.paragraphs(text).ifEmpty { if (partial.isNotBlank()) listOf("") else emptyList() }
        val places = Doubt.of(text, all, doubts)
        // sentence by sentence, by the floating button: not in the same paragraphs
        val whole = other.isNotEmpty() && other.size > all.size
        while (body.childCount > all.size) body.removeViewAt(body.childCount - 1)
        for ((k, p) in all.withIndex()) {
            val v = body.getChildAt(k) as? LinearLayout ?: column(Paragraph(this, ::ask).apply { look(18f, line = 1.8f); pad(0, 0, 0, 14); setTextIsSelectable(true) }, translation()).also { body.addView(it) }
            val more = if (k == all.lastIndex) partial else ""
            (v.getChildAt(0) as Paragraph).run { if (show(p, more, places[k])) turn(this, p + more) }
            val b = if (!whole) other.getOrNull(k).orEmpty() else if (k == all.lastIndex) other.joinToString("\n") else ""
            put(v.getChildAt(1), b)
        }
    }

    // ---- doubtful words

    /** What stands there, and what the other model heard: neither is said to be the right one. */
    private fun ask(d: Doubt) {
        val i = item ?: return
        if (d !in i.doubts) return
        val t = i.text
        val word = t.substring(d.start, d.end)
        fun way(w: String, what: String) = ruled((row(0, w, what) { settle(i, d, w) }.first as LinearLayout).apply {
            (getChildAt(0) as TextView).run { setTextSize(TypedValue.COMPLEX_UNIT_SP, 21f); typeface = weight(600) }
            removeViewAt(2) // it leads nowhere
        })
        open(tr("کدوم درسته؟", "Which one is right?"), around(t, d),
            way(word, tr("همین که نوشته شده", "As it is written")),
            way(d.other, tr("حدس دوم", "Second guess")),
            ruled(quiet(tr("خودم می‌نویسم", "I'll write it"), R.drawable.i_writing) { own(i, d, word) }),
        )
    }

    /** The words before and after it. */
    private fun around(t: String, d: Doubt): TextView {
        val from = t.lastIndexOf(' ', maxOf(d.start - 40, 0)).let { if (d.start <= 40) 0 else it + 1 }
        val to = t.indexOf(' ', minOf(d.end + 40, t.length)).let { if (it < 0) t.length else it }
        val before = (if (from > 0) "…" else "") + t.substring(from, d.start)
        val s = SpannableString((before + t.substring(d.start, to) + if (to < t.length) "…" else "").replace('\n', ' '))
        s.setSpan(ForegroundColorSpan(getColor(R.color.doubt)), before.length, before.length + d.end - d.start, Spannable.SPAN_EXCLUSIVE_EXCLUSIVE)
        return label("", 15.5f, R.color.mut).apply { turn(this, s.toString()); text = s; pad(0, 0, 0, 12) }
    }

    private fun own(i: Transcript.Item, d: Doubt, word: String) {
        val f = field(word).apply { layoutParams = size(MATCH_PARENT, 56, top = 8); isSingleLine = true; imeOptions = EditorInfo.IME_ACTION_DONE; setText(word); setSelection(word.length); contentDescription = tr("درستش", "The right words") }
        fun done() { val w = LiveText.words(f.text.toString().replace('\n', ' ')).joinToString(" "); if (w.isNotEmpty()) settle(i, d, w) }
        f.setOnEditorActionListener { _, _, _ -> done(); true }
        open(tr("درستش رو بنویس", "Write it as it should be"), around(i.text, d), f, go(tr("بذار جاش", "Put it in")) { done() })
        f.requestFocus()
        f.postDelayed({ getSystemService(android.view.inputmethod.InputMethodManager::class.java).showSoftInput(f, 0) }, 350)
    }

    private fun settle(i: Transcript.Item, d: Doubt, w: String) {
        close()
        if (d !in i.doubts) return
        val same = i.text.substring(d.start, d.end) == w
        val back = Transcript.settle(this, i, d, w)
        if (!same) offer(tr("عوض شد", "Changed")) { back() }
    }

    companion object {
        private const val ITEM = "item"
        private const val TIME = "time"
        private const val TRANSLATE = "translate"

        fun of(c: Context, i: Transcript.Item, translate: Boolean = false) = Intent(c, TextActivity::class.java).putExtra(ITEM, i.id).putExtra(TRANSLATE, translate)
        fun of(c: Context, s: History.Said) = Intent(c, TextActivity::class.java).putExtra(TIME, s.time)
    }
}
