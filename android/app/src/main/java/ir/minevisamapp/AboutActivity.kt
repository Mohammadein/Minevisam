package ir.minevisamapp

import android.content.Intent
import android.net.Uri
import android.os.Build
import android.os.Bundle
import android.view.View

/** The version, what happens to the user's data, and the licenses of what the app is made of. */
class AboutActivity : Page() {
    override fun onCreate(state: Bundle?) {
        super.onCreate(state)
        val licenses = label("", 11f, R.color.mut).apply { textDirection = View.TEXT_DIRECTION_LTR; visibility = View.GONE; setTextIsSelectable(true) }
        show(column(
            title(tr("درباره و مجوزها", "About and licenses")),
            column(
                label(tr("${getString(R.string.title)}، نسخهٔ ", "Minevisam, version ") + packageManager.getPackageInfo(packageName, 0).versionName, 15f, R.color.mut),
                head(tr("سازنده", "Made by")),
                label(tr("محمدحسین جدیدی", "Mohammadhossein Jadidi"), 17f, weight = 600),
                // in the phone's browser: the app itself has no internet access
                link("mohammadhosseinjadidi.ir") { runCatching { startActivity(Intent(Intent.ACTION_VIEW, Uri.parse("https://mohammadhosseinjadidi.ir"))) } }.apply { textDirection = View.TEXT_DIRECTION_LTR },
                head(tr("حریم خصوصی", "Privacy")),
                label(text(tr("privacy-android.txt", "privacy-android.en.txt")), 15f, R.color.mut),
                head(tr("ابزارها و مجوزها", "Credits and licenses")),
                label(text(tr("credits.txt", "credits.en.txt")), 15f, R.color.mut),
                link(tr("متن کامل مجوزها (انگلیسی)", "Full text of the licenses")) {
                    if (licenses.text.isEmpty()) licenses.text = text("licenses.txt")
                    licenses.visibility = if (licenses.visibility == View.GONE) View.VISIBLE else View.GONE
                },
                licenses,
            ).apply { pad(24, 6, 24, 28) },
        ))
    }

    private fun head(t: String) = label(t, 19f, weight = 700).apply {
        pad(0, 24, 0, 6)
        if (Build.VERSION.SDK_INT >= 28) isAccessibilityHeading = true
    }

    private fun text(file: String) = assets.open(file).bufferedReader().use { it.readText().trim() }
}
