package ir.minevisamapp

import android.app.Application
import android.view.View

/** The language of the app itself (not of the speech): Persian, or English. */
object Lang {
    var en = false
    val direction get() = if (en) View.LAYOUT_DIRECTION_LTR else View.LAYOUT_DIRECTION_RTL
    val locale: java.util.Locale get() = java.util.Locale.forLanguageTag(if (en) "en" else "fa")
}

fun tr(fa: String, en: String) = if (Lang.en) en else fa

class App : Application() {
    override fun onCreate() {
        super.onCreate()
        Lang.en = Settings(this).appLanguage == "en"
    }
}
