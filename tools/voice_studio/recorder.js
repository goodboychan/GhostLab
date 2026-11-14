// Capture mono PCM on the audio thread. The output remains silent.
class NarrationCapture extends AudioWorkletProcessor {
  constructor() {
    super();
    this.active = false;
    this.id = null;
    this.buffer = new Float32Array(8192);
    this.used = 0;
    this.frames = 0;
    this.meterFrames = 0;
    this.port.onmessage = ({data}) => {
      if (data.type === 'begin' && !this.active) {
        this.id = data.id;
        this.used = 0;
        this.frames = 0;
        this.active = true;
        this.port.postMessage({type: 'started', id: this.id});
      } else if (data.type === 'stop' && this.active && data.id === this.id) {
        this.finish();
      }
    };
  }
  flush() {
    if (!this.used) return;
    const samples = this.buffer.slice(0, this.used);
    this.port.postMessage({type: 'samples', id: this.id, samples}, [samples.buffer]);
    this.used = 0;
  }
  finish() {
    this.flush();
    this.active = false;
    this.port.postMessage({type: 'finished', id: this.id, frames: this.frames});
  }
  process(inputs) {
    const channels = inputs[0];
    if (!channels?.length) return true;
    const count = channels[0].length;
    let peak = 0, squares = 0;
    for (let i = 0; i < count; i++) {
      let value = 0;
      for (const channel of channels) value += channel[i] || 0;
      value /= channels.length;
      peak = Math.max(peak, Math.abs(value));
      squares += value * value;
      if (this.active) {
        this.buffer[this.used++] = value;
        this.frames++;
        if (this.used === this.buffer.length) this.flush();
        if (this.frames >= sampleRate * 180) this.finish();
      }
    }
    this.meterFrames += count;
    if (this.meterFrames >= sampleRate / 15) {
      this.meterFrames = 0;
      this.port.postMessage({type: 'meter', peak, rms: Math.sqrt(squares / count)});
    }
    return true;
  }
}
registerProcessor('narration-capture', NarrationCapture);
