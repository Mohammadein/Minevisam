package ir.minevisamapp

import org.junit.Assert.assertTrue
import org.junit.Test
import kotlin.math.hypot

/** The places around the floating button, in dp. */
class MenuTest {
    @Test fun staysOnTheScreen() {
        val high = 700f
        for (n in 1..5) for (left in listOf(true, false)) for (y in 74..676) {
            val arc = Menu.arc(y.toFloat(), high - y, n)
            val all = (0 until n).map { Menu.place(it, n, arc, left) }
            for ((x, dy) in all) {
                // the middle of the button is 30 from the side of the screen
                assertTrue("side $n $y", 30 + (if (left) x else -x) - Menu.FACE / 2 >= 0)
                if (n >= 4 || y in 90..610) assertTrue("top $n $y", y + dy - Menu.FACE / 2 >= 0)
                if (y <= 620) assertTrue("bottom $n $y", y + dy + Menu.FACE / 2 <= high)
                assertTrue("not over the button", hypot(x, dy) >= 22 + Menu.FACE / 2)
            }
            for ((a, b) in all.zipWithNext()) assertTrue("apart", hypot(a.first - b.first, a.second - b.second) >= Menu.FACE + 4)
        }
    }
}
