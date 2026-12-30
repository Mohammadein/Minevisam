package ir.minevisamapp

import android.content.Context
import android.content.Intent
import android.net.Uri
import android.os.Bundle
import android.view.ViewGroup.LayoutParams.MATCH_PARENT
import android.view.ViewGroup.LayoutParams.WRAP_CONTENT
import android.widget.LinearLayout
import org.json.JSONArray
import org.json.JSONObject

/** One subject of the help. The texts are design/help.json, the same as on the website; the videos are only there. */
class Help(val id: String, val title: String, val paragraphs: List<String>) {
    val address get() = "https://minevisamapp.ir/#help/android/$id"

    companion object {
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
                label(tr("هر چی این برنامه بلده، کوتاه و ساده. ویدیوها توی سایتن.", "Everything this app can do, short and simple. The videos are on the website."), 15f, R.color.mut).apply { layoutParams = size(MATCH_PARENT, WRAP_CONTENT, bottom = 12) },
                *all.map { h -> ruled(row(h.title) { startActivity(of(this, h.id)) }.first) }.toTypedArray(),
            ).apply { pad(24, 6, 24, 28) },
        ))
        else show(column(
            title(one.title),
            column(
                *one.paragraphs.map { p -> label(p, 16.5f, line = 1.75f).apply { layoutParams = size(MATCH_PARENT, WRAP_CONTENT, bottom = 12) } }.toTypedArray(),
                pill(tr("ویدیوش رو ببین", "Watch the video"), R.drawable.ic_play) {
                    runCatching { startActivity(Intent(Intent.ACTION_VIEW, Uri.parse(one.address))) }.onFailure { offer(tr("مرورگر باز نشد.", "The browser did not open.")) }
                }.apply { layoutParams = LinearLayout.LayoutParams(WRAP_CONTENT, WRAP_CONTENT).apply { topMargin = dp(6) } },
                label(tr("ویدیوها توی سایت باز می‌شن و برای دیدنشون اینترنت لازمه.", "The videos open on the website, and need the internet."), 14f, R.color.mut).apply { layoutParams = size(MATCH_PARENT, WRAP_CONTENT, top = 14) },
            ).apply { pad(24, 10, 24, 28) },
        ))
    }

    companion object {
        const val ID = "id"
        fun of(c: Context, id: String): Intent = Intent(c, HelpActivity::class.java).putExtra(ID, id)
    }
}
