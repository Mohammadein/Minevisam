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
}
