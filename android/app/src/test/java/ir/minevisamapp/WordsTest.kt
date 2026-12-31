package ir.minevisamapp

import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Test

class WordsTest {
    @Test fun oldTextIsKept() {
        val old = "figma = فیگما, فیگ ما\nمی‌نویسم\n\n = خالی"
        val w = Words.read(old)
        assertEquals(listOf(Words.Word("فیگما, فیگ ما", "figma"), Words.Word("", "می‌نویسم")), w)
        assertEquals("figma = فیگما, فیگ ما\nمی‌نویسم", Words.write(w))
    }

    @Test fun typedWordsStayOneLine() {
        assertEquals(Words.Word("گیت هاب", "GitHub x"), Words.word(" گیت\nهاب ", "GitHub = x"))
        assertNull(Words.word("فیگما", " = "))
    }

    @Test fun findsKnownWords() {
        val all = Words.known("effort\tافورت\nupdate\tآپدیت,اپ دیت\nproject\tپراجکت\nup\tآپ\n")
        fun found(t: String) = Words.search(all, t).map { it.english }
        assertEquals(4, found(" ").size)
        assertEquals(listOf("up", "update"), found("UP"))
        assertEquals(listOf("up", "update"), found("اپ"))
        assertEquals(listOf("update"), found("اپ‌دیت"))
        assertEquals(listOf("project"), found("جکت"))
        assertEquals(emptyList<String>(), found("سلام"))
    }

    @Test fun turnedBackToPersian() {
        assertEquals("", Words.all("", emptySet()))
        assertEquals("figma = فیگما\n-effort\n-team lead", Words.all("figma = فیگما", linkedSetOf("effort", "team lead")))
        assertEquals("-effort", Words.all("", setOf("effort")))
    }
}
