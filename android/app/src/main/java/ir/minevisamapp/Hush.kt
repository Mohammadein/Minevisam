package ir.minevisamapp

import android.content.Context
import android.media.AudioAttributes
import android.media.AudioFocusRequest
import android.media.AudioManager
import android.view.KeyEvent

/** Music and videos stop while somebody speaks, and go on after it. */
class Hush(c: Context) {
    private val audio = c.getSystemService(AudioManager::class.java)
    private var asked: AudioFocusRequest? = null
    private var paused = false

    fun start() {
        stop()
        if (!audio.isMusicActive) return
        val r = AudioFocusRequest.Builder(AudioManager.AUDIOFOCUS_GAIN_TRANSIENT)
            .setAudioAttributes(AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_ASSISTANT).setContentType(AudioAttributes.CONTENT_TYPE_SPEECH).build())
            .setOnAudioFocusChangeListener { }.build()
        if (audio.requestAudioFocus(r) == AudioManager.AUDIOFOCUS_REQUEST_GRANTED) asked = r
        else {
            // from Android 15 on only the app in front may ask: press "pause" instead
            press(KeyEvent.KEYCODE_MEDIA_PAUSE)
            paused = true
        }
    }

    fun stop() {
        asked?.let(audio::abandonAudioFocusRequest)
        if (paused) press(KeyEvent.KEYCODE_MEDIA_PLAY)
        asked = null
        paused = false
    }

    private fun press(key: Int) {
        for (a in listOf(KeyEvent.ACTION_DOWN, KeyEvent.ACTION_UP)) audio.dispatchMediaKeyEvent(KeyEvent(a, key))
    }
}
