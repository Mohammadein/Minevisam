package ir.minevisamapp

import android.accessibilityservice.AccessibilityService
import android.annotation.TargetApi
import android.os.Build
import android.os.Bundle
import android.view.accessibility.AccessibilityNodeInfo

/** All of the text in the text field in use. Worker thread. */
interface Field {
    /** Null: the app does not tell it. */
    fun read(): String?
    /** Puts [t] in the place of [old], which is all there is. */
    fun write(old: String, t: String)
}

/** As a keyboard sees it. */
@TargetApi(Build.VERSION_CODES.TIRAMISU)
class CaretField(private val s: ButtonService) : Field {
    private val field = s.field
    private val c get() = if (field == null || s.field != field) null else s.inputMethod?.currentInputConnection

    override fun read(): String? {
        val t = c?.getSurroundingText(MOST, MOST, 0) ?: return null
        // a part of a very long text is not all of it
        return if (t.offset > 0 || t.text.length >= MOST) null else t.text.toString()
    }

    override fun write(old: String, t: String) {
        val c = c ?: return
        c.commitText("", 1, null).also { if (read() != old) return } // ends the keyboard's own unfinished word
        c.setSelection(0, old.length)
        c.commitText(t, 1, null)
    }

    private companion object { const val MOST = 20_000 }
}

class NodeField(private val s: AccessibilityService) : Field {
    private fun node() = s.findFocus(AccessibilityNodeInfo.FOCUS_INPUT)?.takeIf { it.isEditable && !it.isPassword }

    override fun read() = node()?.let { if (it.isShowingHintText) "" else it.text?.toString().orEmpty() }

    override fun write(old: String, t: String) {
        node()?.performAction(AccessibilityNodeInfo.ACTION_SET_TEXT, Bundle().apply { putCharSequence(AccessibilityNodeInfo.ACTION_ARGUMENT_SET_TEXT_CHARSEQUENCE, t) })
    }
}
