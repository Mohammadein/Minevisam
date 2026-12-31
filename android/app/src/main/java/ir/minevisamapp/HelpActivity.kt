package ir.minevisamapp

import android.content.Context
import android.content.Intent
import android.os.Bundle
import android.view.ViewGroup.LayoutParams.MATCH_PARENT
import android.view.ViewGroup.LayoutParams.WRAP_CONTENT
import android.widget.LinearLayout
import org.json.JSONArray
import org.json.JSONObject

/** One subject of the help. The texts are design/help.json, the same as on the website; the videos are only there. */
class Help(val id: String, val title: String, val paragraphs: List<String>) {
    val icon get() = when (id) {
        "start" -> R.drawable.i_download
        "denied", "offline" -> R.drawable.i_lock
        "button" -> R.drawable.i_button
        "menu" -> R.drawable.i_menu
        "phrases" -> R.drawable.i_phrases
        "language" -> R.drawable.i_speech
        "marks" -> R.drawable.i_marks
        "words" -> R.drawable.i_words
        "files" -> R.drawable.i_files
        "sound" -> R.drawable.i_sound
        "translate" -> R.drawable.i_translate
        "history" -> R.drawable.i_history
        "widget" -> R.drawable.i_widget
        "keyboard" -> R.drawable.i_keyboard
        "look" -> R.drawable.i_size
        else -> R.drawable.i_help
    }

    val address get() = "$SITE/$id"

    companion object {
        const val SITE = "https://minevisamapp.ir/#help/android"
        /** What somebody new should see before the rest. */
        val FIRST = listOf("button", "menu")

        fun all(c: Context): List<Help> {
            val all = JSONObject(c.assets.open("help.json").bufferedReader().use { it.readText() }).getJSONArray("android")
            fun JSONArray.words() = List(length()) { getString(it).replace("ه\u200cی ", "هٔ ") }
            return List(all.length()) { i -> all.getJSONObject(i).run { getJSONArray(if (Lang.en) "en" else "fa").words().let { Help(getString("id"), it[0], it.drop(1)) } } }
        }
    }
}

/** What the app can do, subject by subject; or one of them. */
class HelpActivity : Page() {
    override fun onCreate(state: Bundle?) {
        super.onCreate(state)
        val all = Help.all(this)
        val one = all.find { it.id == intent.getStringExtra(ID) }
        if (one == null) show(column(
            title(tr("راهنما", "Help")),
            column(
                menuCard(Settings(this), tr("مهم‌ترینش همین دکمه‌ست.\nبزن روش و حرف بزن.\nنگهش دار تا منوی دورش باز بشه.", "The button matters most.\nTap it and speak.\nHold it, and the menu around it opens.")),
                *all.filter { it.id in Help.FIRST }.map(::topic).toTypedArray(),
                label(tr("بقیهٔ کارهایی که بلدم", "What else I can do"), 14f, R.color.mut, 700).apply { layoutParams = size(MATCH_PARENT, WRAP_CONTENT, top = 22, bottom = 8) },
                *all.filter { it.id !in Help.FIRST }.map(::topic).toTypedArray(),
                // also for videos that are newer than this app
                ruled(row(R.drawable.i_play, tr("ویدیوهای راهنما توی سایت", "Help videos on the website")) { browse(Help.SITE) }.first),
            ).apply { pad(24, 6, 24, 28) },
        ))
        else show(column(
            title(one.title),
            column(
                *one.paragraphs.map { p -> label(p, 16.5f, line = 1.75f).apply { layoutParams = size(MATCH_PARENT, WRAP_CONTENT, bottom = 12) } }.toTypedArray(),
                pill(tr("ویدیوش رو ببین", "Watch the video"), R.drawable.ic_play) { browse(one.address) }.apply { layoutParams = LinearLayout.LayoutParams(WRAP_CONTENT, WRAP_CONTENT).apply { topMargin = dp(6) } },
                label(tr("ویدیوها توی سایت باز می‌شن و برای دیدنشون اینترنت لازمه.", "The videos open on the website, and need the internet."), 14f, R.color.mut).apply { layoutParams = size(MATCH_PARENT, WRAP_CONTENT, top = 14) },
            ).apply { pad(24, 10, 24, 28) },
        ))
    }

    private fun topic(h: Help) = ruled(row(h.icon, h.title) { startActivity(of(this, h.id)) }.first)

    companion object {
        const val ID = "id"
        fun of(c: Context, id: String): Intent = Intent(c, HelpActivity::class.java).putExtra(ID, id)
    }
}
