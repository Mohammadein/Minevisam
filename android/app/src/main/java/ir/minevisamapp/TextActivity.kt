package ir.minevisamapp

import android.content.Context
import android.content.Intent
import android.icu.text.SimpleDateFormat
import android.icu.util.ULocale
import android.os.Bundle
import android.text.SpannableString
import android.text.style.ForegroundColorSpan
import android.view.View
import android.view.ViewGroup.LayoutParams.MATCH_PARENT
import android.widget.LinearLayout
import android.widget.ScrollView
import android.widget.TextView
import java.util.Date

/** One text in full, with its translation: of a file, also while it is being written down, or something said before. */
class TextActivity : Paper() {
    private var item: Transcript.Item? = null
    private var past: History.Said? = null
    private var other: Translated? = null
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
        other = item?.translated ?: past?.let { if (it.translation.isEmpty()) null else Translated(it.text, it.translation) }
        page()
        update()
        if (state == null && intent.getBooleanExtra(TRANSLATE, false)) translate()
    }

    override fun onStart() { super.onStart(); if (item != null) { Transcript.changed += changed; update() } }
    override fun onStop() { Transcript.changed -= changed; super.onStop() }
    override fun onDestroy() { if (item == null) other?.cancel(); super.onDestroy() }

    private val text get() = item?.text ?: past?.text.orEmpty()
    override fun parts(which: Int) = parts("", text, other)
    override fun name(which: Int) = item?.takeIf { it.file != null }?.name.orEmpty()

    private fun translate() {
        val t = other ?: Translated(text).also { other = it; item?.translated = it }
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
        write(Papers.paragraphs(text), partial, t?.to.orEmpty())
        if (atEnd && live) scroll?.post { scroll.scrollTo(0, scroll.getChildAt(0).height) }
    }

    /** One view for each paragraph (long texts stay light), with its translation under it. */
    private fun write(text: List<String>, partial: String, other: List<String>) {
        val all = if (text.isEmpty() && partial.isNotBlank()) listOf("") else text
        // sentence by sentence, by the floating button: not in the same paragraphs
        val whole = other.isNotEmpty() && other.size > all.size
        while (body.childCount > all.size) body.removeViewAt(body.childCount - 1)
        for ((k, p) in all.withIndex()) {
            val v = body.getChildAt(k) as? LinearLayout ?: column(label("", 18f, line = 1.8f).also { it.pad(0, 0, 0, 14); it.setTextIsSelectable(true) }, translation()).also { body.addView(it) }
            val a = v.getChildAt(0) as TextView
            val more = if (k == all.lastIndex) partial else ""
            if (a.text.toString() != p + more) {
                turn(a, p + more)
                a.text = SpannableString(p + more).apply { if (more.isNotEmpty()) setSpan(ForegroundColorSpan(getColor(R.color.fg) and 0xFFFFFF or (0x8C shl 24)), p.length, length, 0) }
            }
            val b = if (!whole) other.getOrNull(k).orEmpty() else if (k == all.lastIndex) other.joinToString("\n") else ""
            put(v.getChildAt(1), b)
        }
    }

    companion object {
        private const val ITEM = "item"
        private const val TIME = "time"
        private const val TRANSLATE = "translate"

        fun of(c: Context, i: Transcript.Item, translate: Boolean = false) = Intent(c, TextActivity::class.java).putExtra(ITEM, i.id).putExtra(TRANSLATE, translate)
        fun of(c: Context, s: History.Said) = Intent(c, TextActivity::class.java).putExtra(TIME, s.time)
    }
}
