package ir.minevisamapp

import org.junit.Assert.assertEquals
import org.junit.Test
import org.junit.runner.RunWith
import org.robolectric.RobolectricTestRunner

@RunWith(RobolectricTestRunner::class)
class DoubtTest {
    private fun at(t: String, w: String, other: String) = t.indexOf(w).let { Doubt(it, it + w.length, other) }

    @Test fun reads() = assertEquals(listOf(Doubt(17, 25, "a\"b")), Doubt.read("""[{"s":17,"e":25,"o":"a\"b"}]"""))

    @Test fun theOthersKeepTheirWords() {
        val t = "یک گل سرخ و یک دل تنگ و بس"
        val all = listOf(at(t, "گل", "گلاب"), at(t, "دل", "گل"), at(t, "بس", "پس"))
        val (longer, left) = Doubt.settle(t, all, all[0], "گلاب")
        assertEquals("یک گلاب سرخ و یک دل تنگ و بس", longer)
        assertEquals(listOf("دل", "بس"), left.map { longer.substring(it.start, it.end) })
        val (shorter, last) = Doubt.settle(longer, left, left[1], "ب")
        assertEquals("یک گلاب سرخ و یک دل تنگ و ب", shorter)
        assertEquals(listOf("دل"), last.map { shorter.substring(it.start, it.end) })
        assertEquals(t to all - all[1], Doubt.settle(t, all, all[1], "دل"))
    }

    @Test fun paragraphs() {
        val t = LiveText.plain("گل سرخ است. ".repeat(80) + "\n گل زرد")
        val parts = Papers.paragraphs(t)
        val all = Regex("گل").findAll(t).map { Doubt(it.range.first, it.range.last + 1, "دل") }.toList()
        val places = Doubt.of(t, parts, all)
        assertEquals(81, places.sumOf { it.size })
        for ((p, w) in parts.zip(places)) for ((r, _) in w) assertEquals("گل", p.substring(r))
    }

    /** An app's field with the caret at the end. */
    private class Place(var text: String) : Caret {
        override var field: Any? = "field"
        override fun before(n: Int) = text.takeLast(n)
        override fun replace(back: Int, add: String) { text = text.dropLast(back) + add }
    }

    @Test fun fixesInTheField() {
        val whole = "یک گل سرخ و یک دل تنگ و بس"
        val p = Place("خب")
        val w = CaretWriter(p)
        assertEquals("", w.finish(whole))
        assertEquals("خب $whole", p.text)
        assertEquals(whole, w.tail)
        val f = Fixes.of(whole, w.tail, listOf(at(whole, "گل", "گلاب"), at(whole, "دل", "گل"), at(whole, "بس", "پس")))!!
        for (k in listOf(2, 0, 1)) assertEquals(true, f.swap(k).let { (old, new) -> old != new && w.swap(new) })
        assertEquals("خب یک گلاب سرخ و یک گل تنگ و پس", p.text)
        assertEquals("دل", f.row(1).other)
        for (k in listOf(1, 2, 0)) w.swap(f.swap(k).second)
        assertEquals("خب $whole", p.text)
        // the user has typed, or gone to another field
        p.text += "!"
        assertEquals(false, w.swap("هیچ"))
        p.text = p.text.dropLast(1)
        assertEquals(true, w.untouched())
        p.field = "other"
        assertEquals(false, w.swap("هیچ"))
        assertEquals("خب $whole", p.text)
    }

    @Test fun onlyTheEndCanBeFixed() {
        val whole = "یک گل سرخ و یک دل تنگ"
        val all = listOf(at(whole, "گل", "گلاب"), at(whole, "دل", "گل"))
        assertEquals("دل", Fixes.of(whole, "و یک دل تنگ", all)!!.row(0).now)
        assertEquals(null, Fixes.of(whole, "تنگ", all))
        assertEquals(null, Fixes.of(whole, "", all))
        assertEquals(null, Fixes.of(whole, "چیز دیگر", all))
    }

    @Test fun aLongRecordingIsNotKept() {
        val h = Heard()
        repeat(119) { h.add(FloatArray(16000)) }
        assertEquals(true, h.whole)
        repeat(3) { h.add(FloatArray(16000)) }
        assertEquals(false, h.whole)
        assertEquals(0, h.all.size)
    }
}
