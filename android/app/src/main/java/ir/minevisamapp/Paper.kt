package ir.minevisamapp

import android.annotation.SuppressLint
import android.app.Activity
import android.content.ClipData
import android.content.Context
import android.content.Intent
import android.graphics.Canvas
import android.graphics.Paint
import android.icu.text.SimpleDateFormat
import android.icu.util.ULocale
import android.net.Uri
import android.os.Bundle
import android.view.View
import java.util.Date
import kotlin.concurrent.thread

/** A page with texts that can be copied, and kept as Word or PDF. */
abstract class Paper : Access() {
    private var saving = ""

    override fun onCreate(state: Bundle?) {
        super.onCreate(state)
        saving = state?.getString("saving").orEmpty()
    }

    override fun onSaveInstanceState(o: Bundle) {
        super.onSaveInstanceState(o)
        o.putString("saving", saving)
    }

    /** The texts, with their translations; [which]: one of them, or all together (-1). */
    protected abstract fun parts(which: Int): List<Papers.Part>
    /** The name of the file for them; "": the date. */
    protected abstract fun name(which: Int): String

    /** A text, and its translation if there is one. */
    protected fun parts(title: String, text: String, t: Translated?) = listOf(Papers.Part(title, text)) +
        listOfNotNull(t?.takeIf { it.done }?.let { Papers.Part(if (title.isEmpty()) tr("ترجمه", "Translation") else tr("ترجمهٔ ", "Translation of ") + title, it.translation) })

    /** How one of [Transcript] is coming along; "": it is all there. */
    protected fun how(i: Transcript.Item) = when {
        i.step == Transcript.Step.Stopping -> tr("یه لحظه…", "One moment…")
        i.message.isNotEmpty() -> i.message
        i.checking >= 0 -> tr("متن آماده‌ست. دارم دنبال کلمه‌های مشکوک می‌گردم… ", "The text is ready. Looking for doubtful words… ") + percent(i.checking)
        i.done && i.doubts.isNotEmpty() -> String.format(Lang.locale, tr("%d تا کلمهٔ مشکوک", "Doubtful words: %d"), i.doubts.size)
        i.done && i.compared -> tr("کلمهٔ مشکوکی نیست.", "No doubtful words.")
        i.done -> ""
        i.step == Transcript.Step.Waiting -> tr("توی صفه", "Waiting")
        i.file == null -> tr("حالا ویدیو یا صدا رو پخش کن. می‌تونی بری توی یه برنامهٔ دیگه؛ من به نوشتن ادامه می‌دم.", "Now play the video or the sound. You can go to another app; the text goes on.")
        i.progress >= 0 -> percent(i.progress) + tr(" نوشته شده", " written")
        else -> tr("دارم می‌نویسم…", "Writing…")
    }

    protected fun copy(parts: List<Papers.Part>) = copy(if (parts.size == 1) parts[0].text else parts.joinToString("\n\n") { it.title + "\n" + it.text })

    protected fun ask(which: Int) = open(
        tr("ذخیره", "Save"),
        go("Word") { close(); save("docx", which) },
        go("PDF") { close(); save("pdf", which) },
        quiet(tr("بی‌خیال", "Cancel")) { close() },
    )

    protected open val time: Long get() = System.currentTimeMillis()

    protected fun save(kind: String, which: Int) {
        saving = "$kind $which"
        val date = SimpleDateFormat("yyyy-MM-dd HH.mm", ULocale(if (Lang.en) "en" else "fa_IR@calendar=persian;numbers=latn")).format(Date(time))
        val name = name(which).substringBeforeLast('.').replace(Regex("[/\\\\:*?\"<>|]"), ".").ifBlank { "${tr("متن", "Text")} $date" }
        safely { startActivityForResult(Intent(Intent.ACTION_CREATE_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE).setType(TYPES.getValue(kind)).putExtra(Intent.EXTRA_TITLE, "$name.$kind"), SAVE) }
    }

    protected fun safely(go: () -> Unit) { runCatching(go).onFailure { offer(tr("این گوشی برنامه‌ای برای باز کردن فایل‌ها نداره.", "The phone has no app for files.")) } }

    @Deprecated("Deprecated in Java")
    override fun onActivityResult(asked: Int, result: Int, i: Intent?) {
        if (asked == SAVE && result == Activity.RESULT_OK) i?.data?.let(::put)
    }

    private fun put(to: Uri) {
        val (kind, which) = saving.split(" ")
        val all = parts(which.toInt())
        if (all.isEmpty()) return
        val c = applicationContext
        thread {
            val ok = runCatching { c.contentResolver.openOutputStream(to, "wt")!!.use { if (kind == "pdf") Papers.pdf(c, all, it) else Papers.word(all, it) } }.isSuccess
            runOnUiThread {
                if (isDestroyed) return@runOnUiThread
                if (!ok) offer(tr("ذخیره نشد. یه جای دیگه رو امتحان کن.", "Not saved. Try another place."))
                else offer(tr("ذخیره شد", "Saved"), tr("فرستادن", "Send")) {
                    val send = Intent(Intent.ACTION_SEND).setType(TYPES.getValue(kind)).putExtra(Intent.EXTRA_STREAM, to).addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION)
                    send.clipData = ClipData.newRawUri("", to)
                    safely { startActivity(Intent.createChooser(send, null)) }
                }
            }
        }
    }

    private companion object {
        const val SAVE = 12
        val TYPES = mapOf("docx" to "application/vnd.openxmlformats-officedocument.wordprocessingml.document", "pdf" to "application/pdf")
    }
}

/** How much is done, 0..1. */
@SuppressLint("ViewConstructor")
class Bar(c: Context) : View(c) {
    private val pen = Paint(Paint.ANTI_ALIAS_FLAG)
    var at = 0f
        set(v) { if (field != v) { field = v; invalidate() } }

    init { importantForAccessibility = IMPORTANT_FOR_ACCESSIBILITY_NO }

    override fun onMeasure(w: Int, h: Int) = setMeasuredDimension(MeasureSpec.getSize(w), dp(4f).toInt())

    override fun onDraw(c: Canvas) {
        val w = width.toFloat(); val h = height.toFloat()
        pen.color = context.getColor(R.color.rule)
        c.drawRoundRect(0f, 0f, w, h, h / 2, h / 2, pen)
        if (at <= 0) return
        pen.color = context.getColor(R.color.on)
        val to = maxOf(h, w * at.coerceAtMost(1f))
        if (layoutDirection == LAYOUT_DIRECTION_RTL) c.drawRoundRect(w - to, 0f, w, h, h / 2, h / 2, pen) else c.drawRoundRect(0f, 0f, to, h, h / 2, h / 2, pen)
    }
}
