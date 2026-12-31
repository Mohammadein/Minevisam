package ir.minevisamapp

import android.content.Context
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Test
import org.junit.runner.RunWith
import org.robolectric.RobolectricTestRunner

/** What «write the last text again» writes. */
@RunWith(RobolectricTestRunner::class)
class LastTest {
    private val c: Context = org.robolectric.RuntimeEnvironment.getApplication()

    @Test fun lastText() {
        History.write(c, emptyList())
        assertEquals("", History.newest(c))
        // without a history: in memory, and in no file
        History.wrote("سلام فردا میتین دارم")
        assertEquals("سلام فردا میتین دارم", History.newest(c))
        assertTrue(History.read(c).isEmpty())
        History.corrected(c, "سلام فردا میتین دارم", "سلام فردا میتینگ دارم")
        assertEquals("سلام فردا میتینگ دارم", History.newest(c))
        // nothing heard: it stays
        History.wrote("")
        assertEquals("سلام فردا میتینگ دارم", History.newest(c))
        // with one: what is deleted there is gone here, too
        History.add(c, "یک"); History.wrote("یک")
        History.add(c, "دو", "two"); History.wrote("two")
        assertEquals("two", History.newest(c))
        History.write(c, History.read(c).drop(1))
        assertEquals("یک", History.newest(c))
        History.write(c, emptyList())
        assertEquals("", History.newest(c))
    }

    @Test fun newInTheMenu() {
        val s = Settings(c)
        assertTrue(s.menuAgain)
        assertEquals(listOf(true, true, true, false, false), listOf(s.menuCopy, s.menuPhrases, s.menuLanguage, s.menuTranslate, s.menuShare))
        s.menuCopy = false; s.menuPhrases = false; s.menuLanguage = false; s.menuTranslate = false; s.menuShare = false
        assertFalse(s.menu) // whoever has no menu gets none
        s.menuAgain = true
        assertTrue(s.menu)
    }

    /** Until 3.3 all of the menu was on. */
    @Test fun menuOfBefore() {
        val p = c.getSharedPreferences("settings", android.content.Context.MODE_PRIVATE)
        fun after(vararg said: Pair<String, Boolean>): List<Boolean> {
            p.edit().clear().apply { for ((k, v) in said) putBoolean(k, v) }.commit()
            Settings(c)
            return Settings(c).run { listOf(menuCopy, menuTranslate, menuShare) }
        }
        assertEquals(listOf(true, false, false), after())
        assertEquals(listOf(false, true, true), after("menu copy" to false))
        assertEquals(listOf(true, true, false), after("menu share" to false))
        p.edit().clear().commit()
    }
}
