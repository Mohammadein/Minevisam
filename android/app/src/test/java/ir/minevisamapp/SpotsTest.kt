package ir.minevisamapp

import android.graphics.Rect
import android.graphics.RectF
import org.junit.Assert.assertEquals
import org.junit.Test
import org.junit.runner.RunWith
import org.robolectric.RobolectricTestRunner

@RunWith(RobolectricTestRunner::class)
class SpotsTest {
    @Test fun findsTheTail() {
        assertEquals(5, Spots.place("سلام فردا میتین دارم ", 21, "فردا میتین دارم"))
        assertEquals(0, Spots.place("فردا بعدش", 4, "فردا"))
        assertEquals(null, Spots.place("فردا بیا", 8, "فردا"))
        assertEquals(null, Spots.place(null, 0, "فردا"))
        assertEquals(null, Spots.place("", 0, ""))
    }

    @Test fun oneSpotForEachLine() {
        // right to left; the word goes on in the next line
        val l = listOf(RectF(90f, 10f, 100f, 40f), RectF(80f, 10f, 90f, 40f), RectF(0f, 0f, 0f, 0f), RectF(190f, 45f, 200f, 75f), RectF(178.5f, 45f, 190f, 75f))
        assertEquals(listOf(Rect(80, 10, 100, 40), Rect(178, 45, 200, 75)), Spots.lines(l))
        assertEquals(emptyList<Rect>(), Spots.lines(emptyList()))
    }

    @Test fun settledOneByOne() {
        val f = Fixes("یک دو سه", listOf(Doubt(0, 2, "یکی"), Doubt(6, 8, "سی")))
        val first = f.doubts[0]
        assertEquals("یک دو سه" to "یکی دو سه", f.swap(first))
        f.drop(f.doubts.first { it.start == first.start })
        assertEquals(listOf(Doubt(7, 9, "سی")), f.doubts)
    }
}
