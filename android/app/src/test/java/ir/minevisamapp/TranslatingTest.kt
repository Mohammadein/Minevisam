package ir.minevisamapp

import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Test

/** Speaking in one language, writing in the other. */
class TranslatingTest {
    /** A text field, through the same edits a real one gets. */
    private class Field : Writer {
        val live = LiveText()
        var text = ""
        var taken = 0
        override fun show(final: String, partial: String, last: Boolean): Boolean {
            val e = live.next(final, partial, last)
            taken += e.back
            text = text.dropLast(e.back) + e.add
            return true
        }
        override fun finish(final: String): String { show(final, "", true); return "" }
    }

    @Test fun writesWholeSentencesOnly() {
        val f = Field()
        var asked = 0
        val w = Translating(f) { asked++; "[$it]" }
        w.show("", " سلام")
        assertEquals("", f.text)
        w.show(" سلام، خوبی؟ فردا", " ساعت")
        assertEquals("[سلام، خوبی؟]", f.text)
        w.show(" سلام، خوبی؟ فردا ساعت ده جلسه داریم.", "")
        assertEquals("[سلام، خوبی؟] [فردا ساعت ده جلسه داریم.]", f.text)
        assertEquals("", w.finish(" سلام، خوبی؟ فردا ساعت ده جلسه داریم. \n بیا"))
        assertEquals("[سلام، خوبی؟] [فردا ساعت ده جلسه داریم.]\n[بیا]", f.text)
        assertEquals(f.text, w.text)
        assertEquals("each only once", 3, asked)
        assertEquals("nothing is written and taken back", 0, f.taken)
    }

    @Test fun leavesTheRestInTheirOwnWords() {
        val f = Field()
        val w = Translating(f) { if ("دو" in it) error("no memory") else "One." }
        w.show(" یک. دو. سه.", "")
        assertEquals("دو. سه.", w.finish(" یک. دو. سه."))
        assertEquals("One.", f.text)
        assertTrue(w.failed)
    }

    @Test fun copiesWhereNothingCanBeWritten() {
        val w = Translating(Nowhere) { "Hello." }
        w.show(" سلام.", "")
        assertEquals("Hello.", w.finish(" سلام."))
        assertFalse(w.failed)
    }
}
