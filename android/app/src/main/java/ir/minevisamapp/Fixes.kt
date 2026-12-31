package ir.minevisamapp

import android.accessibilityservice.AccessibilityService
import android.annotation.SuppressLint
import android.graphics.Color
import android.text.SpannableStringBuilder
import android.text.style.ForegroundColorSpan
import android.text.style.StyleSpan
import android.view.View
import android.view.ViewGroup.LayoutParams.MATCH_PARENT
import android.view.ViewGroup.LayoutParams.WRAP_CONTENT
import android.widget.Button
import android.widget.LinearLayout
import android.widget.TextView
import kotlin.concurrent.thread

/** What was just said, kept in memory to be read once more by the other model. */
class Heard {
    val all = ArrayList<FloatArray>()
    private var n = 0
    /** Too long: that would take longer than anybody looks. */
    val whole get() = n in 1..MOST

    /** The thread of the microphone. */
    fun add(x: FloatArray) {
        n += x.size
        if (whole) all += x else all.clear()
    }

    private companion object { const val MOST = 120 * Dictation.RATE }
}

/** A text with a few doubtful words, each of which can be swapped with what the other model heard, and back. */
class Fixes(text: String, all: List<Doubt>) {
    var text = text
        private set
    private val all = all.take(MOST).toMutableList()
    val count get() = all.size
    val doubts: List<Doubt> get() = all.toList()

    /** The reader has decided about it. */
    fun drop(d: Doubt) { all.remove(d) }
    fun swap(d: Doubt) = swap(all.indexOf(d))

    /** The words around it, itself, and what can be put there. */
    class Row(val before: String, val now: String, val after: String, val other: String)

    fun row(k: Int): Row {
        val d = all[k]
        val from = if (d.start <= NEAR) 0 else text.lastIndexOf(' ', d.start - NEAR) + 1
        val to = (if (d.end + NEAR >= text.length) -1 else text.indexOf(' ', d.end + NEAR)).let { if (it < 0) text.length else it }
        fun one(s: String) = s.replace('\n', ' ')
        return Row((if (from > 0) "…" else "") + one(text.substring(from, d.start)), text.substring(d.start, d.end), one(text.substring(d.end, to)) + if (to < text.length) "…" else "", d.other)
    }

    /** The text as it was, and as it is now. */
    fun swap(k: Int): Pair<String, String> {
        val old = text
        val d = all[k]
        val by = d.other.length - (d.end - d.start)
        text = old.replaceRange(d.start, d.end, d.other)
        for (i in k + 1 until all.size) all[i] = all[i].let { it.copy(start = it.start + by, end = it.end + by) }
        all[k] = Doubt(d.start, d.end + by, old.substring(d.start, d.end))
        return old to text
    }

    companion object {
        /** More of them beside a button would be a list to work through. */
        const val MOST = 3
        private const val NEAR = 18

        /** Of [all] in the [whole] text, those in its end, the [tail], which can still be changed; null: none. */
        fun of(whole: String, tail: String, all: List<Doubt>): Fixes? {
            if (tail.isEmpty() || !whole.endsWith(tail)) return null
            val at = whole.length - tail.length
            return all.filter { it.start >= at }.map { it.copy(start = it.start - at, end = it.end - at) }.takeIf { it.isNotEmpty() }?.let { Fixes(tail, it) }
        }
    }
}

/** Opened from the [Dot]. Asks about them beside the floating button. [put] writes the text as it is now, on a worker thread; false: it could not. */
@SuppressLint("ViewConstructor")
class DoubtCard(s: AccessibilityService, onLeft: Boolean, private val f: Fixes, private val put: (String, String) -> Boolean) : Card(s, onLeft) {
    private var busy = false

    private fun words(sp: Float, font: Int) = TextView(s).apply {
        look(sp, font)
        textDirection = TEXT_DIRECTION_FIRST_STRONG
        textAlignment = TEXT_ALIGNMENT_VIEW_START
    }

    init {
        addView(words(15f, R.font.vazirmatn_bold).apply { text = tr("این کلمه‌ها درستن؟", "Are these words right?"); setPadding(dp(16), dp(10), dp(16), 0) })
        addView(words(13f, R.font.vazirmatn_regular).apply { text = tr("اگه نه، بزن روش تا عوض بشه.", "If not, tap one to change it."); alpha = 0.72f; setPadding(dp(16), dp(2), dp(16), dp(8)) })
        val fill = mutableListOf<() -> Unit>()
        for (k in 0 until f.count) {
            rule()
            val here = words(14f, R.font.vazirmatn_regular).apply { textDirection = TEXT_DIRECTION_RTL }
            val instead = words(16f, R.font.vazirmatn_regular).apply { textDirection = TEXT_DIRECTION_RTL }
            addView(object : LinearLayout(s) { override fun getAccessibilityClassName(): CharSequence = Button::class.java.name }.apply {
                orientation = VERTICAL
                setPadding(dp(16), dp(9), dp(16), dp(9))
                minimumHeight = dp(48)
                background = touch()
                addView(here)
                addView(instead)
                setOnClickListener {
                    if (busy || !attached) return@setOnClickListener
                    busy = true
                    val (old, now) = f.swap(k)
                    thread(name = "fix") {
                        val ok = runCatching { put(old, now) }.getOrDefault(false)
                        post { busy = false; if (ok) { fill.forEach { it() }; stay() } else close() }
                    }
                }
                fill += {
                    val r = f.row(k)
                    here.text = SpannableStringBuilder().append(r.before, ForegroundColorSpan(PALE), 0).append(SpannableStringBuilder(r.now).apply {
                        setSpan(ForegroundColorSpan(COLOUR), 0, length, 0); setSpan(StyleSpan(android.graphics.Typeface.BOLD), 0, length, 0)
                    }).append(r.after, ForegroundColorSpan(PALE), 0)
                    instead.text = SpannableStringBuilder().append(tr("بشه: ", "to: "), ForegroundColorSpan(PALE), 0).append(r.other, StyleSpan(android.graphics.Typeface.BOLD), 0)
                    contentDescription = tr("${r.now}، بشه ${r.other}", "${r.now}, change to ${r.other}")
                }
            }, LayoutParams(MATCH_PARENT, WRAP_CONTENT))
        }
        fill.forEach { it() }
    }

    private companion object {
        val PALE = Color.argb(0xB8, 255, 255, 255)
        val COLOUR = Color.rgb(0xF2, 0xB6, 0x5C)
    }
}
