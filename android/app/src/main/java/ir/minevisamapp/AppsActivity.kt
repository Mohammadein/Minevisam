package ir.minevisamapp

import android.content.Intent
import android.graphics.drawable.Drawable
import android.os.Bundle
import android.view.View
import android.widget.ImageView
import android.widget.LinearLayout
import java.text.Collator
import kotlin.concurrent.thread

/** The apps in which the floating button stays away. */
class AppsActivity : Page() {
    private class App(val id: String, val name: String, val icon: Drawable)

    override fun onCreate(state: Bundle?) {
        super.onCreate(state)
        val settings = Settings(this)
        val list = column(label(tr("یه لحظه…", "One moment…"), 15f, R.color.mut))
        show(column(
            title(tr("توی این برنامه‌ها نباشه", "Hide in these apps")),
            column(label(tr("هر برنامه‌ای رو که اینجا روشن کنی، دکمه دیگه توش پیداش نمی‌شه.", "The button does not show in the apps you turn on here."), 15f, R.color.mut).apply { pad(0, 0, 0, 14) }, list).apply { pad(24, 10, 24, 28) },
        ))
        thread {
            val away = settings.hiddenApps
            val order = Collator.getInstance(Lang.locale)
            val apps = packageManager.queryIntentActivities(Intent(Intent.ACTION_MAIN).addCategory(Intent.CATEGORY_LAUNCHER), 0)
                .distinctBy { it.activityInfo.packageName }.filter { it.activityInfo.packageName != packageName }
                .map { App(it.activityInfo.packageName, it.loadLabel(packageManager).toString(), it.loadIcon(packageManager)) }
                .sortedWith(compareByDescending<App> { it.id in away }.thenBy(order) { it.name })
            runOnUiThread {
                if (isDestroyed) return@runOnUiThread
                list.removeAllViews()
                for (a in apps) list.addView(ruled(toggle(0, a.name, a.id in away) {
                    it.isChecked = !it.isChecked
                    settings.hiddenApps = if (it.isChecked) settings.hiddenApps + a.id else settings.hiddenApps - a.id
                    ButtonService.instance?.changed()
                }.first.also { r -> (r as LinearLayout).addView(ImageView(this).apply { setImageDrawable(a.icon); importantForAccessibility = View.IMPORTANT_FOR_ACCESSIBILITY_NO }, 0, LinearLayout.LayoutParams(dp(32), dp(32)).apply { marginEnd = dp(14) }) }))
            }
        }
    }
}
