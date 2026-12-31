package ir.minevisamapp

import android.annotation.SuppressLint
import android.content.Context
import android.graphics.Canvas
import android.graphics.Paint
import android.view.View

/** The floating button with its menu open, as the settings have it now: it changes with every switch. */
@SuppressLint("ViewConstructor")
class MenuShape(c: Context, private val settings: Settings) : View(c) {
    /** One button of the menu. [here]: how much of it is seen. */
    private inner class Part(val word: String, icon: Int, val on: () -> Boolean) {
        val look = Menu.Look(context, word, icon)
        val x = Spring(0f, 260f, 26f)
        val y = Spring(0f, 260f, 26f)
        val here = Spring(0f, 300f, 30f)
    }

    private val all = listOf(
        Part("", R.drawable.ic_copy) { settings.menuCopy },
        Part("", R.drawable.i_again) { settings.menuAgain },
        Part("", R.drawable.ic_star) { settings.menuPhrases },
        Part(if (settings.language == "fa") "EN" else "فا", 0) { settings.menuLanguage },
        Part("", R.drawable.ic_translate) { settings.menuTranslate },
        Part("", R.drawable.ic_share) { settings.menuShare },
    )
    private val gear = Spring(if (settings.menu) 1f else 0f, 240f, 22f)
    private val clock = Clock()
    private val fill = Paint(Paint.ANTI_ALIAS_FLAG)
    private var fresh = true

    init {
        setLayerType(LAYER_TYPE_SOFTWARE, null) // for the shadows
        importantForAccessibility = IMPORTANT_FOR_ACCESSIBILITY_NO // the switches say the same
    }

    fun changed() = invalidate()

    override fun onMeasure(w: Int, h: Int) = setMeasuredDimension(dp(WIDE), dp(HIGH))

    override fun onDraw(c: Canvas) {
        val dt = clock.tick()
        val shown = all.filter { it.on() }
        val arc = Menu.arc(HIGH / 2f, HIGH / 2f, shown.size)
        var moving = gear.step(if (shown.isNotEmpty() && settings.greets) 1f else 0f, dt)
        for (p in all) {
            val i = shown.indexOf(p)
            // what goes returns to the button
            val (x, y) = if (i < 0) p.x.x * 0.6f to p.y.x * 0.6f else Menu.place(i, shown.size, arc, settings.onLeft)
            if (i >= 0 && (fresh || p.here.x < 0.02f)) { p.x.jump(if (fresh) x else x * 0.5f); p.y.jump(if (fresh) y else y * 0.5f) }
            if (fresh) p.here.jump(if (i < 0) 0f else 1f)
            if (i >= 0) { moving = p.x.step(x, dt) || moving; moving = p.y.step(y, dt) || moving }
            moving = p.here.step(if (i < 0) 0f else 1f, dt) || moving
        }
        fresh = false
        c.scale(dp(1f), dp(1f))
        c.translate(if (settings.onLeft) 30f else WIDE - 30f, HIGH / 2f)
        for (p in all) {
            val a = p.here.x.coerceIn(0f, 1f)
            if (a < 0.02f) continue
            c.save()
            c.translate(p.x.x, p.y.x)
            c.scale(0.6f + 0.4f * a, 0.6f + 0.4f * a)
            if (a < 1) c.saveLayerAlpha(-30f, -30f, 30f, 30f, (a * 255).toInt())
            p.look.draw(c)
            if (a < 1) c.restore()
            c.restore()
        }
        fill.color = 0x38FFFFFF
        c.drawCircle(0f, 0f, 23f, fill)
        fill.color = 0xFF0E1512.toInt()
        fill.setShadowLayer(8f, 0f, 3f, 0x61060E0A)
        c.drawCircle(0f, 0f, 22f, fill)
        fill.clearShadowLayer()
        Line.mic(c, 0f, 0f, 1f, 1f, gear = gear.x)
        if (moving) postInvalidateOnAnimation() else clock.rest()
    }

    companion object {
        const val WIDE = 150
        const val HIGH = 224
    }
}
