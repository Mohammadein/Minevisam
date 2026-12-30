package ir.minevisamapp

import android.Manifest
import android.app.PendingIntent
import android.appwidget.AppWidgetManager
import android.appwidget.AppWidgetProvider
import android.content.ClipData
import android.content.ClipboardManager
import android.content.Context
import android.content.Intent
import android.content.pm.PackageManager
import android.os.Bundle
import android.os.Handler
import android.os.Looper
import android.view.View
import android.view.ViewGroup.LayoutParams.MATCH_PARENT
import android.view.ViewGroup.LayoutParams.WRAP_CONTENT
import android.widget.RemoteViews

/** From the widget: listens at once, over whatever is on the screen; what was said is copied. */
class QuickActivity : Page() {
    private lateinit var practice: Practice
    private var sheet: Sheet? = null
    private var begun = false

    override fun onCreate(state: Bundle?) {
        super.onCreate(state)
        if (checkSelfPermission(Manifest.permission.RECORD_AUDIO) != PackageManager.PERMISSION_GRANTED) {
            startActivity(Intent(this, MainActivity::class.java).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK))
            return finish()
        }
        val said = Said(this, tr("دارم گوش می‌دم…", "I am listening…")).apply { look(24f, weight = 300, line = 1.65f); minHeight = dp(90); maxHeight = dp(300); clear() }
        val copied = label(tr("کپی شد! هر جا خواستی بچسبون.", "Copied. Paste it where you like."), 15.5f, R.color.done, 600).apply { visibility = View.INVISIBLE; accessibilityLiveRegion = View.ACCESSIBILITY_LIVE_REGION_POLITE; pad(0, 0, 0, 10) }
        practice = Practice(this, said) { live, _ ->
            copied.visibility = View.INVISIBLE
            if (!live && said.words.isNotEmpty()) {
                getSystemService(ClipboardManager::class.java).setPrimaryClip(ClipData.newPlainText("", said.words))
                copied.visibility = View.VISIBLE
                main.postDelayed(close, 1800)
            }
        }
        practice.pause = 3500
        practice.button.layoutParams = size(MATCH_PARENT, 72)
        practice.button.setOnClickListener { main.removeCallbacks(close); practice.toggle() }
        sheet = Sheet(this, column(said.apply { layoutParams = size(MATCH_PARENT, WRAP_CONTENT) }, copied, practice.button).apply { pad(24, 26, 24, 22) }).apply {
            setOnDismissListener { practice.stop(); finish() }
            show()
        }
    }

    override fun onResume() {
        super.onResume()
        if (!begun && ::practice.isInitialized) { begun = true; practice.toggle() }
    }

    /** Another app is in front: what was said so far is copied. */
    override fun onStop() {
        if (::practice.isInitialized) practice.stop()
        super.onStop()
    }

    override fun onDestroy() {
        main.removeCallbacks(close)
        sheet?.setOnDismissListener(null)
        sheet?.gone()
        super.onDestroy()
    }

    private val main = Handler(Looper.getMainLooper())
    private val close = Runnable { sheet?.dismiss() }
}

/** The microphone on the home screen of the phone. */
class Widget : AppWidgetProvider() {
    override fun onUpdate(c: Context, m: AppWidgetManager, ids: IntArray) {
        val go = PendingIntent.getActivity(c, 2, Intent(c, QuickActivity::class.java).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK or Intent.FLAG_ACTIVITY_CLEAR_TASK), PendingIntent.FLAG_IMMUTABLE)
        val v = RemoteViews(c.packageName, R.layout.widget)
        v.setOnClickPendingIntent(R.id.mic, go)
        v.setContentDescription(R.id.mic, tr("بزن و حرف بزن؛ متن کپی می‌شه", "Tap and speak; the text is copied"))
        m.updateAppWidget(ids, v)
    }
}
