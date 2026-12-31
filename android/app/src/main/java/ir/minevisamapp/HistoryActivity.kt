package ir.minevisamapp

import android.content.res.ColorStateList
import android.graphics.drawable.GradientDrawable
import android.graphics.drawable.RippleDrawable
import android.icu.text.SimpleDateFormat
import android.icu.util.ULocale
import android.os.Bundle
import android.text.TextUtils
import android.view.Gravity
import android.view.View
import android.view.ViewGroup.LayoutParams.MATCH_PARENT
import android.view.ViewGroup.LayoutParams.WRAP_CONTENT
import android.widget.LinearLayout
import java.util.Date

/** What was said before: to copy again, or to delete. */
class HistoryActivity : Access() {
    private var all = emptyList<History.Said>()
    private var most = 40
    private lateinit var list: LinearLayout
    private val date by lazy { SimpleDateFormat("d MMMM، HH:mm".let { if (Lang.en) "d MMMM, HH:mm" else it }, ULocale(if (Lang.en) "en" else "fa_IR@calendar=persian")) }

    override fun onCreate(state: Bundle?) {
        super.onCreate(state)
        list = column()
        show(column(title(tr("سابقهٔ گفته‌ها", "What I said")), list.apply { pad(24, 10, 24, 28) }))
        refresh = { fill() }
    }

    private fun save(a: List<History.Said>) {
        History.write(this, a)
        fill()
    }

    private fun fill() {
        all = History.read(this)
        list.removeAllViews()
        if (!settings.history) list.addView(column(
            label(tr("این بخش خاموشه و حرف‌های تازه‌ات اینجا نمی‌مونه.", "The history is off: nothing new is kept."), 15f, R.color.mut),
            link(tr("روشنش کن", "Turn it on")) { settings.history = true; fill() },
        ))
        else if (all.isEmpty()) list.addView(label(tr("هنوز چیزی اینجا نیست. هر چی بگی اینجا می‌مونه، فقط هم روی گوشی خودت.", "Nothing yet. What you say is kept here, on this phone only."), 15f, R.color.mut))
        else list.addView(label(tr("این‌ها فقط روی گوشی خودته. اگه نخواستی، از تنظیمات خاموشش کن.", "On this phone only. You can turn it off in the settings."), 14f, R.color.mut).apply { pad(0, 0, 0, 14) })
        for (s in all.take(most)) list.addView(ruled(item(s)))
        if (all.size > most) list.addView(ruled(quiet(tr("بیشتر", "More"), R.drawable.i_add) { most += 40; fill() }))
        if (all.isNotEmpty()) list.addView(ruled(quiet(tr("پاک کردن همه", "Delete all"), R.drawable.i_delete) { ask() }))
    }

    private fun item(s: History.Said): View {
        val under = Under()
        if (s.translation.isNotEmpty()) under.show(Translated(s.text, s.translation))
        return item(s, under)
    }

    private fun item(s: History.Said, under: Under) = column(
        label(s.text, 16f).apply { textDirection = View.TEXT_DIRECTION_FIRST_STRONG; maxLines = 5; ellipsize = TextUtils.TruncateAt.END },
        LinearLayout(this).apply {
            gravity = Gravity.CENTER_VERTICAL
            addView(label(date.format(Date(s.time)), 13.5f, R.color.mut), LinearLayout.LayoutParams(0, WRAP_CONTENT, 1f))
            if (s.translation.isEmpty()) addView(iconButton(R.drawable.ic_translate, tr("ترجمه", "Translate"), R.color.fg) {
                val t = Translated(s.text)
                t.start(this@HistoryActivity) {
                    if (isDestroyed) return@start
                    if (t.done) all = all.map { if (it.time == s.time && it.text == s.text) it.copy(translation = t.translation) else it }
                    if (t.done) save(all) else under.show(t)
                }
            }, LinearLayout.LayoutParams(dp(48), dp(48)))
            addView(iconButton(R.drawable.ic_copy, tr("کپی", "Copy"), R.color.fg) { copy(s.text) }, LinearLayout.LayoutParams(dp(48), dp(48)))
            val often = s.text.trim() in Phrases.read(settings.phrases)
            addView(iconButton(if (often) R.drawable.ic_star_on else R.drawable.ic_star, if (often) tr("دیگه عبارت پرکاربرد نباشه", "Remove from my phrases") else tr("بشه عبارت پرکاربرد", "Add to my phrases"), if (often) R.color.done else R.color.fg) { star(s.text.trim()) }, LinearLayout.LayoutParams(dp(48), dp(48)))
            addView(iconButton(R.drawable.ic_close, tr("پاک کردن", "Delete"), R.color.mut) {
                val was = all
                save(all.filter { it.time != s.time || it.text != s.text })
                offer(tr("پاک شد", "Deleted")) { save((was + History.read(this@HistoryActivity)).distinct().sortedByDescending { it.time }) }
            }, LinearLayout.LayoutParams(dp(48), dp(48)).apply { marginEnd = dp(-14) })
        },
        under,
    ).apply {
        pad(0, 12, 0, 2)
        // the whole text, and Word and PDF
        background = RippleDrawable(ColorStateList.valueOf(RIPPLE), null, GradientDrawable().apply { setColor(-1) })
        setOnClickListener { startActivity(TextActivity.of(this@HistoryActivity, s)) }
    }

    /** Makes it one of the phrases of the button, or takes it back from them. */
    private fun star(t: String) {
        val was = settings.phrases
        val all = Phrases.read(was)
        fun put(i: Int, new: String, said: String) {
            settings.phrases = Phrases.write(all.mapIndexed { k, p -> if (k == i) new else p })
            fill()
            offer(said) { settings.phrases = was; fill() }
        }
        val at = all.indexOf(t)
        val free = all.indexOf("")
        if (at >= 0) put(at, "", tr("از عبارت‌های پرکاربرد برداشته شد", "Removed from your phrases"))
        else if (free >= 0) put(free, t, tr("شد عبارت پرکاربرد", "Added to your phrases"))
        else open(
            tr("هر ۵ تا جا پره. جای کدوم بذارمش؟", "All 5 places are taken. Which one should it replace?"),
            column(*all.mapIndexed { i, p -> ruled(choice(p.replace('\n', ' ').let { if (it.length > 60) it.take(60) + "…" else it }, false) { close(); put(i, t, tr("شد عبارت پرکاربرد", "Added to your phrases")) }) }.toTypedArray()),
            quiet(tr("بی‌خیال", "Cancel")) { close() },
        )
    }

    private fun ask() = open(
        tr("همه‌اش پاک بشه؟", "Delete everything you said?"),
        label(tr("دیگه نمی‌شه برشون گردوند.", "This cannot be undone."), 15.5f, R.color.mut).apply { layoutParams = size(MATCH_PARENT, WRAP_CONTENT) },
        go(tr("همه رو پاک کن", "Delete all"), R.drawable.i_delete) { save(emptyList()); close() },
        quiet(tr("نه", "No")) { close() },
    )
}
