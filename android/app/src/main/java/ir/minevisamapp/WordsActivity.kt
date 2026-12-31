package ir.minevisamapp

import android.graphics.Typeface
import android.os.Bundle
import android.text.InputType
import android.view.Gravity
import android.view.View
import android.view.ViewGroup.LayoutParams.MATCH_PARENT
import android.view.ViewGroup.LayoutParams.WRAP_CONTENT
import android.view.inputmethod.EditorInfo
import android.widget.EditText
import android.widget.LinearLayout

/** Words that are not written as they should be. */
class WordsActivity : Page() {
    private val settings by lazy { Settings(this) }
    private var words = emptyList<Words.Word>()
    private lateinit var list: LinearLayout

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
            ).apply { pad(24, 6, 24, 28) },
        )
        // do not open the keyboard at once
        page.isFocusableInTouchMode = true
        fill()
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
}
