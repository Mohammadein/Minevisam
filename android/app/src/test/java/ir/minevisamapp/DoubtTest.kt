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
}
