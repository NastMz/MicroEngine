// The engine's audio sink on Web Audio's rendering thread: plays the interleaved stereo chunks the game posts (its
// mixer renders on the page's thread, once per frame, up to 100 ms ahead), in order, and adds the samples of a sound
// that starts ({ at, samples }) into the chunks already queued, from written frame `at` on, so the sound is not heard
// after the whole queue. With nothing queued it plays silence. Every 8 render quanta it reports how many frames it has
// played, so the page knows how much is queued, and how many added frames came too late to be played (`late`).
class MicroEngineSink extends AudioWorkletProcessor {
  constructor() {
    super();
    this.queue = [];
    this.offset = 0;
    this.played = 0;
    this.quanta = 0;
    this.late = 0;
    this.port.onmessage = e => {
      if (e.data === 'clear') { this.queue = []; this.offset = 0; this.played = 0; }
      else if (e.data instanceof Float32Array) this.queue.push(e.data);
      else this.add(e.data.at, e.data.samples);
    };
  }

  // Adds samples to the queued frames from written frame `at` on; frames already played, or not queued, are dropped.
  add(at, samples) {
    const frames = samples.length / 2;
    let base = this.played - this.offset / 2; // written frame of the first chunk's first frame
    let k = 0;
    for (let f = 0; f < frames; f++) {
      const frame = at + f;
      if (frame < this.played) { this.late++; continue; }
      while (k < this.queue.length && frame >= base + this.queue[k].length / 2) { base += this.queue[k].length / 2; k++; }
      if (k >= this.queue.length) break;
      const chunk = this.queue[k], i = (frame - base) * 2;
      // Within full scale, as the engine's limiter (not limiting when a sound is added) would keep it.
      chunk[i] = Math.max(-1, Math.min(1, chunk[i] + samples[f * 2]));
      chunk[i + 1] = Math.max(-1, Math.min(1, chunk[i + 1] + samples[f * 2 + 1]));
    }
  }

  process(inputs, outputs) {
    const [left, right] = outputs[0];
    for (let i = 0; i < left.length; i++) {
      const chunk = this.queue[0];
      if (!chunk) { left[i] = 0; right[i] = 0; continue; }
      left[i] = chunk[this.offset];
      right[i] = chunk[this.offset + 1];
      this.offset += 2;
      this.played++;
      if (this.offset >= chunk.length) { this.queue.shift(); this.offset = 0; }
    }
    if (++this.quanta % 8 === 0) this.port.postMessage({ played: this.played, time: currentTime, late: this.late });
    return true;
  }
}

registerProcessor('microengine-sink', MicroEngineSink);
