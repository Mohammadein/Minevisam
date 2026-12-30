package ir.minevisamapp

import android.annotation.SuppressLint
import android.content.Context
import android.graphics.Canvas
import android.graphics.LinearGradient
import android.graphics.Paint
import android.graphics.PorterDuff
import android.graphics.PorterDuffXfermode
import android.graphics.Shader
import android.os.SystemClock
import android.view.animation.PathInterpolator
import android.widget.TextView

/** Words that appear as they are written, from the side where reading begins. */
@SuppressLint("AppCompatCustomView")
class Ink(c: Context) : TextView(c) {
    private val mask = Paint().apply { xfermode = PorterDuffXfermode(PorterDuff.Mode.DST_IN) }
    private val ease = PathInterpolator(0.45f, 0.1f, 0.35f, 1f)
    private var from = 0L
    private var time = 1L

    fun write(after: Long, time: Long) {
        from = if (calm) 0 else SystemClock.uptimeMillis() + after
        this.time = time
        invalidate()
    }

    override fun onDraw(c: Canvas) {
        val t = if (from == 0L) 1f else (SystemClock.uptimeMillis() - from).toFloat() / time
        if (t >= 1) { from = 0; super.onDraw(c); return }
        postInvalidateOnAnimation()
        if (t <= 0) return
        val w = width.toFloat()
        val soft = w * 0.2f
        val at = ease.getInterpolation(t) * (w + soft)
        val s = c.saveLayer(0f, 0f, w, height.toFloat(), null)
        super.onDraw(c)
        mask.shader = if (Lang.en) LinearGradient(at - soft, 0f, at, 0f, -1, 0, Shader.TileMode.CLAMP) else LinearGradient(w - at + soft, 0f, w - at, 0f, -1, 0, Shader.TileMode.CLAMP)
        c.drawRect(0f, 0f, w, height.toFloat(), mask)
        c.restoreToCount(s)
    }
}
