package ir.minevisamapp

import android.content.res.ColorStateList
import android.graphics.Typeface
import android.os.Build
import android.os.Bundle
import android.text.Editable
import android.text.InputType
import android.text.TextWatcher
import android.view.Gravity
import android.view.View
import android.view.ViewGroup.LayoutParams.MATCH_PARENT
import android.view.ViewGroup.LayoutParams.WRAP_CONTENT
import android.view.inputmethod.EditorInfo
import android.view.inputmethod.InputMethodManager
import android.widget.EditText
import android.widget.LinearLayout
import android.widget.ScrollView
import android.widget.TextView

/** Words that are not written as they should be, and the English ones the app knows by itself. */
class WordsActivity : Page() {
    private val settings by lazy { Settings(this) }
    private var words = emptyList<Words.Word>()
    private lateinit var list: LinearLayout
    private lateinit var known: LinearLayout
    private lateinit var search: EditText
    /** Those that stay Persian come first, but do not jump while one is tapped. */
    private var order = emptyList<Words.Known>()
    private var most = SOME
    private var instead: (String) -> Unit = {}

    override fun onCreate(state: Bundle?) {
        super.onCreate(state)
        words = Words.read(settings.words)
        val heard = input("فیگما", false)
        val written = input("figma", true)
        fun add() {
            val w = Words.word(heard.text.toString(), written.text.toString()) ?: return written.requestFocus().let {}
            save(listOf(w) + words)
            heard.setText("")
            written.setText("")
            heard.requestFocus()
        }
        written.setOnEditorActionListener { _, _, _ -> add(); true }
        fun named(t: String, e: EditText) = column(label(t, 14f, R.color.mut).apply { labelFor = e.id; maxLines = 1 }, e)
        list = column()
        known = column()
        order = english().let { all -> settings.persianWords.let { p -> all.sortedBy { it.english !in p } } }
        search = input(tr("مثلاً deadline یا ددلاین", "deadline or ددلاین, for example"), true).apply {
            imeOptions = EditorInfo.IME_ACTION_SEARCH
            contentDescription = tr("جست‌وجو توی کلمه‌های پیش‌فرض", "Search the default words")
            compoundDrawablePadding = dp(10)
            compoundDrawableTintList = ColorStateList.valueOf(getColor(R.color.mut))
            setCompoundDrawablesRelativeWithIntrinsicBounds(R.drawable.i_search, 0, 0, 0)
            layoutParams = size(MATCH_PARENT, 52, top = 4, bottom = 12)
            addTextChangedListener(object : TextWatcher {
                override fun afterTextChanged(e: Editable) { most = SOME; look() }
                override fun beforeTextChanged(s: CharSequence, a: Int, b: Int, c: Int) {}
                override fun onTextChanged(s: CharSequence, a: Int, b: Int, c: Int) {}
            })
            // what is found has to fit above the keyboard
            setOnFocusChangeListener { _, on -> if (on) postDelayed({ up() }, 250) }
        }
        // what is not there goes into the fields above
        instead = { t ->
            val latin = t.any { it in 'a'..'z' || it in 'A'..'Z' }
            (if (latin) written else heard).setText(t)
            (if (latin) heard else written).run { requestFocus(); getSystemService(InputMethodManager::class.java).showSoftInput(this, 0) }
        }
        val page = column(
            title(tr("کلمه‌های من", "My words")),
            column(
                label(tr("اگه یه کلمه رو درست ننوشتم، اینجا بگو باید چی باشه.", "If a word is not written as it should be, say here what it must be."), 15f, R.color.mut),
                LinearLayout(this).apply {
                    addView(named(tr("الان چی می‌نویسه", "Written in Persian"), heard), LinearLayout.LayoutParams(0, WRAP_CONTENT, 1f).apply { marginEnd = dp(10) })
                    addView(named(tr("باید چی بنویسه", "Should be"), written), LinearLayout.LayoutParams(0, WRAP_CONTENT, 1f))
                    layoutParams = size(MATCH_PARENT, WRAP_CONTENT, top = 16)
                },
                go(tr("اضافه کن", "Add"), R.drawable.i_add, ::add),
                list.apply { layoutParams = size(MATCH_PARENT, WRAP_CONTENT, top = 14) },
                label(tr("کلمه‌های پیش‌فرض", "Default words"), 19f, weight = 700).apply { layoutParams = size(MATCH_PARENT, WRAP_CONTENT, top = 26); if (Build.VERSION.SDK_INT >= 28) isAccessibilityHeading = true },
                note(if (settings.english) tr("این‌ها رو وسط فارسی به انگلیسی می‌نویسم. هر کدوم رو خاموش کنی، از این به بعد فارسی نوشته می‌شه.", "These are written in English inside Persian. Turn one off, and it is written in Persian letters from now on.")
                    else tr("الان همهٔ این‌ها فارسی نوشته می‌شن، چون «کلمه‌های انگلیسی وسط فارسی» توی صفحهٔ اول خاموشه.", "All of these are written in Persian now, because “English words inside Persian” is off on the first page.")),
                search,
                known,
            ).apply { pad(24, 6, 24, 28) },
        )
        // do not open the keyboard at once
        page.isFocusableInTouchMode = true
        fill()
        look()
        show(page)
        page.requestFocus()
    }

    private fun input(example: String, last: Boolean) = field(example).apply {
        id = View.generateViewId()
        inputType = InputType.TYPE_CLASS_TEXT or InputType.TYPE_TEXT_FLAG_NO_SUGGESTIONS
        setTypeface(weight(400), Typeface.NORMAL) // the kind of input has changed it
        imeOptions = if (last) EditorInfo.IME_ACTION_DONE else EditorInfo.IME_ACTION_NEXT
        layoutParams = size(MATCH_PARENT, 52, top = 2)
    }

    private fun save(w: List<Words.Word>) {
        words = w
        settings.words = Words.write(w)
        fill()
    }

    private fun fill() {
        list.removeAllViews()
        for ((i, w) in words.withIndex()) list.addView(ruled(LinearLayout(this).apply {
            gravity = Gravity.CENTER_VERTICAL
            minimumHeight = dp(55)
            addView(label(w.written, 16f, weight = 600), LinearLayout.LayoutParams(WRAP_CONTENT, WRAP_CONTENT).apply { marginEnd = dp(10) })
            addView(label(w.heard, 16f, R.color.mut), LinearLayout.LayoutParams(0, WRAP_CONTENT, 1f))
            addView(iconButton(R.drawable.ic_close, tr("حذف ${w.written}", "Remove ${w.written}"), R.color.mut) {
                save(words.filterIndexed { k, _ -> k != i })
                offer(tr("حذف شد", "Removed")) { save(words.toMutableList().apply { add(i.coerceAtMost(size), w) }) }
            }, LinearLayout.LayoutParams(dp(48), dp(48)).apply { marginEnd = dp(-14) })
        }))
    }

    private fun up() {
        val s = generateSequence(search.parent) { it.parent }.firstOrNull { it is ScrollView } as? ScrollView ?: return
        s.smoothScrollTo(0, (search.parent as View).top + search.top - dp(12))
    }

    /** The default words that fit the search. */
    private fun look() {
        val t = search.text.toString().trim()
        val found = Words.search(order, t)
        val persian = settings.persianWords
        known.removeAllViews()
        known.minimumHeight = if (t.isEmpty()) 0 else resources.displayMetrics.heightPixels // the search stays where it is
        for (w in found.take(most)) known.addView(ruled((toggle(0, w.english, w.english !in persian) {
            it.isChecked = !it.isChecked
            settings.persianWords = if (it.isChecked) settings.persianWords - w.english else settings.persianWords + w.english
        }.first as LinearLayout).apply {
            (getChildAt(0) as TextView).layoutParams = LinearLayout.LayoutParams(WRAP_CONTENT, WRAP_CONTENT).apply { marginEnd = dp(10) }
            addView(label(w.spellings[0], 16f, R.color.mut), 1, LinearLayout.LayoutParams(0, WRAP_CONTENT, 1f).apply { marginEnd = dp(12) })
        }))
        if (found.size > most) known.addView(ruled(quiet(tr("بیشتر", "More"), R.drawable.i_add) { most += 60; look() }))
        if (found.isEmpty() && t.isNotEmpty()) {
            known.addView(note(tr("«$t» توی لیست نیست. می‌تونی خودت اضافه‌اش کنی.", "“$t” is not in the list. You can add it yourself.")))
            known.addView(pill(tr("اضافه‌اش کن", "Add it"), R.drawable.i_add) { instead(t) })
        }
    }

    companion object {
        private const val SOME = 30
        /** The tests have no engine. */
        internal var english: () -> List<Words.Known> = { runCatching { Engine.english }.getOrDefault(emptyList()) }
    }
}
