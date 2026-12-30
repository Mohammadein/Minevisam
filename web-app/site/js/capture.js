// Hands the sound on in pieces of about 20 ms.
class Capture extends AudioWorkletProcessor {
  constructor() { super(); this.n = 0; this.b = new Float32Array(1024); this.on = true; this.port.onmessage = () => { this.on = false; this.port.postMessage(this.b.slice(0, this.n)); this.port.postMessage(null) } }
  process([input]) {
    if (!this.on) return false
    const k = input[0]?.length || 0
    for (let i = 0; i < k; i++) {
      let s = 0
      for (const c of input) s += c[i]
      this.b[this.n++] = s / input.length
      if (this.n == this.b.length) { this.port.postMessage(this.b, [this.b.buffer]); this.b = new Float32Array(1024); this.n = 0 }
    }
    return true
  }
}
registerProcessor('capture', Capture)
