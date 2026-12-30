package ir.minevisamapp

import org.junit.Assert.assertEquals
import org.junit.Test

class LiveTextTest {
    /** A field with the caret at the end. */
    private class Field(var text: String = "") {
        val live = LiveText().apply { leave(LiveText.needsNoSpace(text)) }
        fun next(final: String, partial: String, last: Boolean = false) {
            val e = live.next(final, partial, last)
            text = text.dropLast(e.back) + e.add
        }
    }

    @Test fun wordsAppearOnceAgreedOn() {
        val f = Field()
        f.next("", "سلام")
        assertEquals("", f.text)
        f.next("", "سلام حالت")
        assertEquals("سلام", f.text)
        f.next("سلام", " حالت چطوره")
        assertEquals("سلام حالت", f.text)
        f.next("سلام حالت چطوره؟", "", true)
        assertEquals("سلام حالت چطوره؟", f.text)
    }

    @Test fun correctsOnlyWhatChanged() {
        val f = Field("خب")
        f.next("", "من می‌روم خانه")
        f.next("", "من می‌روم خانه")
        assertEquals("خب من می‌روم خانه", f.text)
        f.next("من می‌روم خونه.", "", true)
        assertEquals("خب من می‌روم خونه.", f.text)
    }

    @Test fun nothingIsRepeatedAfterTheCaretMoved() {
        val f = Field()
        f.next("یک دو", " سه")
        assertEquals("یک دو", f.text)
        f.text = "" // the message was sent
        f.live.leave(true)
        f.next("یک دو سه چهار", "", true)
        assertEquals("سه چهار", f.text)
    }

    @Test fun newLinesHaveNoSpacesAroundThem() {
        val f = Field("خب")
        f.next("سلام خط", "")
        f.next("سلام \n", " حالت")
        f.next("سلام \n حالت چطوره؟ \n\n", " خوبم", true)
        assertEquals("خب سلام\nحالت چطوره؟\n\n", f.text)
        f.live.leave(LiveText.needsNoSpace(f.text))
        f.next("سلام \n حالت چطوره؟ \n\n خوبم", "", true)
        assertEquals("خب سلام\nحالت چطوره؟\n\nخوبم", f.text)
        assertEquals("نان\nپنیر", LiveText.plain(" نان \n پنیر"))
    }

    @Test fun sentences() {
        val got = mutableListOf<String>()
        val w = Sentences(object : Writer {
            override fun show(final: String, partial: String, last: Boolean): Boolean { got += "$final|$partial"; return true }
            override fun finish(final: String) = ""
        })
        w.show("یک.", " دو")
        assertEquals(listOf("یک.|"), got)
    }

    @Test fun restIsWhatWasNotWritten() {
        val f = Field()
        f.next("یک دو", "")
        assertEquals("سه", f.live.rest("یک دو سه"))
    }
}

class CaretWriterTest {
    private class Fake(var text: String = "", override var field: Any? = "a") : Caret {
        override fun before(n: Int): CharSequence = text.takeLast(n)
        override fun replace(back: Int, add: String) { text = text.dropLast(back) + add }
    }

    @Test fun writesCorrectsAndFinishes() {
        val f = Fake("خب")
        val w = CaretWriter(f)
        w.show("", "سلام چطوری")
        w.show("", "سلام چطوری")
        assertEquals("خب سلام چطوری", f.text)
        assertEquals("", w.finish("سلام، چطوری؟"))
        assertEquals("خب سلام، چطوری؟", f.text)
    }

    @Test fun leavesTheUsersOwnTypingAlone() {
        val f = Fake()
        val w = CaretWriter(f)
        w.show("یک", "")
        f.text += "!"
        w.finish("یک دو")
        assertEquals("یک! دو", f.text)
    }

    @Test fun givesBackWhatFoundNoPlace() {
        val f = Fake()
        val w = CaretWriter(f)
        w.show("یک", "")
        f.field = null
        assertEquals("دو", w.finish("یک دو"))
    }
}
