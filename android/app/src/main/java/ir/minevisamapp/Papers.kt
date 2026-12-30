package ir.minevisamapp

import android.content.Context
import android.graphics.pdf.PdfDocument
import android.text.Layout
import android.text.StaticLayout
import android.text.TextDirectionHeuristics
import android.text.TextPaint
import java.io.OutputStream
import java.util.zip.ZipEntry
import java.util.zip.ZipOutputStream

/** Texts as a Word file or a PDF. */
object Papers {
    /** One text, with a title where there are several. */
    class Part(val title: String, val text: String)
    private class Paragraph(val text: String, val title: Boolean)

    private fun all(parts: List<Part>) = parts.flatMap { p -> listOfNotNull(p.title.ifEmpty { null }?.let { Paragraph(it, true) }) + paragraphs(p.text).map { Paragraph(it, false) } }

    /** Long speech has no paragraphs of its own: a new one begins after a sentence, once there is enough. */
    fun paragraphs(t: String): List<String> {
        val all = mutableListOf<String>()
        for (part in t.split('\n')) {
            val p = StringBuilder()
            for (w in LiveText.words(part)) {
                if (p.isNotEmpty()) p.append(' ')
                p.append(w)
                if (p.length >= 350 && w.last() in ".!?؟…" || p.length >= 900) { all += p.toString(); p.clear() }
            }
            if (p.isNotEmpty()) all += p.toString()
        }
        return all
    }

    fun isPersian(t: String) = t.count { it in '\u0600'..'\u06ff' } * 2 >= t.count { it.isLetter() }

    // ---- Word

    fun word(text: String, to: OutputStream) = word(listOf(Part("", text)), to)

    fun word(parts: List<Part>, to: OutputStream) = ZipOutputStream(to).use { z ->
        fun put(name: String, xml: String) { z.putNextEntry(ZipEntry(name)); z.write(("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n$xml").toByteArray()); z.closeEntry() }
        val w = "xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\""
        val pack = "http://schemas.openxmlformats.org/package/2006"
        val doc = "http://schemas.openxmlformats.org/officeDocument/2006/relationships"
        val kind = "application/vnd.openxmlformats-officedocument.wordprocessingml"
        put("[Content_Types].xml", "<Types xmlns=\"$pack/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
            "<Override PartName=\"/word/document.xml\" ContentType=\"$kind.document.main+xml\"/><Override PartName=\"/word/styles.xml\" ContentType=\"$kind.styles+xml\"/></Types>")
        put("_rels/.rels", "<Relationships xmlns=\"$pack/relationships\"><Relationship Id=\"rId1\" Type=\"$doc/officeDocument\" Target=\"word/document.xml\"/></Relationships>")
        put("word/_rels/document.xml.rels", "<Relationships xmlns=\"$pack/relationships\"><Relationship Id=\"rId1\" Type=\"$doc/styles\" Target=\"styles.xml\"/></Relationships>")
        put("word/styles.xml", "<w:styles $w><w:docDefaults><w:rPrDefault><w:rPr><w:rFonts w:ascii=\"Calibri\" w:hAnsi=\"Calibri\" w:cs=\"Tahoma\"/><w:sz w:val=\"24\"/><w:szCs w:val=\"24\"/><w:lang w:val=\"en-US\" w:bidi=\"fa-IR\"/></w:rPr></w:rPrDefault>" +
            "<w:pPrDefault><w:pPr><w:spacing w:after=\"200\" w:line=\"360\" w:lineRule=\"auto\"/></w:pPr></w:pPrDefault></w:docDefaults><w:style w:type=\"paragraph\" w:default=\"1\" w:styleId=\"Normal\"><w:name w:val=\"Normal\"/></w:style></w:styles>")
        val body = all(parts).joinToString("") { p ->
            val rtl = isPersian(p.text)
            val bold = if (p.title) "<w:b/><w:bCs/><w:sz w:val=\"30\"/><w:szCs w:val=\"30\"/>" else ""
            "<w:p><w:pPr>" + (if (p.title) "<w:keepNext/>" else "") + (if (rtl) "<w:bidi/>" else "") + "</w:pPr>" + runs(p.text, rtl).joinToString("") { (t, right) ->
                "<w:r><w:rPr>$bold" + (if (right) "<w:rtl/>" else "") + "</w:rPr>" + "<w:t xml:space=\"preserve\">${escape(t)}</w:t></w:r>"
            } + "</w:p>"
        }
        put("word/document.xml", "<w:document $w><w:body>$body<w:sectPr><w:pgSz w:w=\"11906\" w:h=\"16838\"/><w:pgMar w:top=\"1440\" w:right=\"1440\" w:bottom=\"1440\" w:left=\"1440\" w:header=\"708\" w:footer=\"708\" w:gutter=\"0\"/>" +
            (if (isPersian(parts.joinToString(" ") { it.text })) "<w:bidi/>" else "") + "</w:sectPr></w:body></w:document>")
    }

    private val latin = Regex("[A-Za-z][A-Za-z0-9'’.@/_-]*(?: +[A-Za-z][A-Za-z0-9'’.@/_-]*)*")

    /** Word has to be told which parts are Latin; the marks around them belong to the Persian. */
    fun runs(p: String, rtl: Boolean): List<Pair<String, Boolean>> {
        if (!rtl) return listOf(p to false)
        val all = mutableListOf<Pair<String, Boolean>>()
        var at = 0
        for (m in latin.findAll(p)) {
            val end = m.range.first + m.value.trimEnd('.', '-', '\'', '’', '/').length
            if (m.range.first > at) all += p.substring(at, m.range.first) to true
            all += p.substring(m.range.first, end) to false
            at = end
        }
        if (at < p.length) all += p.substring(at) to true
        return all
    }

    /** Without the few signs XML does not allow. */
    private fun escape(t: String) = t.filter { it >= ' ' }.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")

    // ---- PDF

    private const val W = 595
    private const val H = 842
    private const val EDGE = 62

    fun pdf(c: Context, parts: List<Part>, to: OutputStream) {
        val d = PdfDocument()
        try {
            var page: PdfDocument.Page? = null
            var n = 0
            sheets(c, parts) { lines ->
                page?.let(d::finishPage)
                page = d.startPage(PdfDocument.PageInfo.Builder(W, H, ++n).create())
                lines(page.canvas)
            }
            page?.let(d::finishPage)
            d.writeTo(to)
        } finally { d.close() }
    }

    /** Lays the text out; [sheet] gets what to draw on each page of the paper. */
    fun sheets(c: Context, parts: List<Part>, sheet: ((android.graphics.Canvas) -> Unit) -> Unit) {
        val ink = TextPaint().apply { isAntiAlias = true; textSize = 12.5f; typeface = c.resources.getFont(R.font.vazirmatn_regular); color = 0xFF000000.toInt() }
        val bold = TextPaint(ink).apply { textSize = 15f; typeface = c.resources.getFont(R.font.vazirmatn_bold) }
        fun lay(t: String, title: Boolean): StaticLayout = (if (title) bold else ink).let { i -> StaticLayout.Builder.obtain(t, 0, t.length, i, W - 2 * EDGE)
            .setTextDirection(if (isPersian(t)) TextDirectionHeuristics.RTL else TextDirectionHeuristics.LTR)
            .setAlignment(Layout.Alignment.ALIGN_NORMAL).setIncludePad(false).setLineSpacing(i.textSize * 1.85f - (i.fontMetrics.descent - i.fontMetrics.ascent), 1f).build() }
        val on = mutableListOf<Pair<Float, StaticLayout>>()
        fun turn() {
            val lines = on.toList()
            on.clear()
            sheet { c -> for ((y, l) in lines) { c.save(); c.translate(EDGE.toFloat(), y); l.draw(c); c.restore() } }
        }
        var y = EDGE.toFloat()
        val bottom = (H - EDGE).toFloat()
        for (p in all(parts)) {
            var rest = p.text
            // some room between the texts, and no title alone at the bottom
            if (p.title && y > EDGE) { y += 14; if (y > bottom - 80) { turn(); y = EDGE.toFloat() } }
            while (rest.isNotEmpty()) {
                val l = lay(rest, p.title)
                val fit = (0 until l.lineCount).count { y + l.getLineBottom(it) <= bottom }
                if (fit == l.lineCount) { on += y to l; y += l.height + 9; break }
                if (fit > 0) {
                    val end = l.getLineEnd(fit - 1)
                    on += y to lay(rest.substring(0, end).trimEnd(), p.title)
                    rest = rest.substring(end).trimStart()
                }
                turn()
                y = EDGE.toFloat()
            }
        }
        if (on.isNotEmpty()) turn()
    }
}
