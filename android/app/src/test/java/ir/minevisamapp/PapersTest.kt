package ir.minevisamapp

import android.app.Application
import android.graphics.Bitmap
import android.graphics.Canvas
import java.io.ByteArrayInputStream
import java.io.ByteArrayOutputStream
import java.io.File
import java.util.zip.ZipInputStream
import javax.xml.parsers.DocumentBuilderFactory
import kotlin.math.PI
import kotlin.math.abs
import kotlin.math.sin
import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test
import org.junit.runner.RunWith
import org.robolectric.RobolectricTestRunner
import org.robolectric.RuntimeEnvironment
import org.robolectric.annotation.Config
import org.robolectric.annotation.GraphicsMode

@RunWith(RobolectricTestRunner::class)
@GraphicsMode(GraphicsMode.Mode.NATIVE)
@Config(sdk = [36])
class PapersTest {
    private val folder: String? = System.getProperty("screens")
    private val sentence = "این پروژه تا دوشنبه deadline داره و باید نسخهٔ جدید GitHub Actions را هم امتحان کنیم؛ ساعت ۱۰:۳۰ جلسه است. "
    private val long = (sentence.repeat(60) + "\n\nThe meeting is at ten tomorrow & it is <short>. " + sentence.repeat(3)).trim()

    @Test fun paragraphs() {
        assertEquals(listOf("یک.", "دو."), Papers.paragraphs("یک. \n\n دو."))
        val all = Papers.paragraphs(long)
        assertEquals(LiveText.words(long.replace('\n', ' ')), all.flatMap(LiveText::words))
        assertTrue(all.all { it.length < 560 })
        // what is there does not change when more comes
        assertEquals(all.take(3), Papers.paragraphs(all.take(4).joinToString(" ")).take(3))
        assertTrue(Papers.paragraphs("بله ".repeat(1000)).all { it.length <= 905 })
    }

    @Test fun runs() {
        assertEquals(listOf("سلام " to true, "pull request" to false, "، بله ۱۲ " to true, "v2" to false, "." to true), Papers.runs("سلام pull request، بله ۱۲ v2.", true))
    }

    @Test fun word() {
        val b = ByteArrayOutputStream().also { Papers.word(long + "\u0001", it) }.toByteArray()
        folder?.let { File(it, "matn.docx").writeBytes(b) }
        val z = ZipInputStream(ByteArrayInputStream(b))
        var text = ""
        generateSequence { z.nextEntry }.forEach { e ->
            val x = DocumentBuilderFactory.newInstance().newDocumentBuilder().parse(ByteArrayInputStream(z.readBytes()))
            if (e.name == "word/document.xml") text = x.documentElement.textContent
        }
        assertEquals(Papers.paragraphs(long).joinToString(""), text)
        folder?.let { d -> File(d, "chand.docx").outputStream().use { Papers.word(listOf(Papers.Part("ویس اول.ogg", sentence), Papers.Part("Meeting 2.mp4", sentence)), it) } }
    }

    @Test fun sheets() {
        val app = RuntimeEnvironment.getApplication() as Application
        var n = 0
        Papers.sheets(app, listOf(Papers.Part("ویس اول.ogg", long), Papers.Part("Meeting 2.mp4", "سلام، این هم متن فایل دوم است."))) { draw ->
            val b = Bitmap.createBitmap(1190, 1684, Bitmap.Config.ARGB_8888)
            b.eraseColor(-1)
            val c = Canvas(b)
            c.scale(2f, 2f)
            draw(c)
            // nothing on the edges of the paper
            for (x in 0 until 1190 step 3) for (y in listOf(60, 1684 - 60)) assertEquals(-1, b.getPixel(x, y))
            folder?.let { File(it, "paper-${++n}.png").outputStream().use { o -> b.compress(Bitmap.CompressFormat.PNG, 100, o) } }
        }
        val pdf = runCatching { ByteArrayOutputStream().also { Papers.pdf(app, listOf(Papers.Part("", long)), it) }.toByteArray() }
        folder?.let { d -> pdf.onSuccess { File(d, "matn.pdf").writeBytes(it) }.onFailure { File(d, "pdf.txt").writeText(it.toString()) } }
    }

    @Test fun resampler() {
        for (rate in listOf(8000, 11025, 22050, 44100, 48000)) {
            fun tone(hz: Double, rate: Int, n: Int) = FloatArray(n) { sin(2 * PI * hz * it / rate).toFloat() }
            val x = tone(440.0, rate, rate)
            val whole = Resampler(rate, 16000).push(x)
            val r = Resampler(rate, 16000)
            val parts = x.toList().chunked(777).flatMap { r.push(it.toFloatArray()).toList() }
            assertEquals(whole.toList(), parts)
            assertTrue("$rate: ${whole.size}", whole.size in 15900..16000)
            val want = tone(440.0, 16000, 16000)
            for (i in 300 until 15600) assertTrue("$rate at $i: ${whole[i]} ${want[i]}", abs(whole[i] - want[i]) < 0.02)
            // what 16 kHz cannot hold is gone, and not folded back
            if (rate > 32000) assertTrue(Resampler(rate, 16000).push(tone(11000.0, rate, rate)).drop(300).all { abs(it) < 0.02 })
        }
    }
}
