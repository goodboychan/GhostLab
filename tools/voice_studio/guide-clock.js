/* A deterministic timeline; delayed timers pause instead of firing a burst of stale cues. */
'use strict';
class ShotClock {
  constructor(cues, now = () => performance.now()) {
    this.now = now;
    this.cues = cues.map(c => ({...c}));
    this.state = 'idle'; this.position = 0; this.origin = 0; this.current = -1; this.next = 0;
  }
  get elapsed() { return this.position + (this.state === 'running' ? (this.now() - this.origin) / 1000 : 0); }
  start() { this.position = 0; this.current = -1; this.next = 0; this.origin = this.now(); this.state = 'running'; }
  pause() { if (this.state === 'running') { this.position = this.elapsed; this.state = 'paused'; } }
  resume() { if (this.state === 'paused') { this.origin = this.now(); this.state = 'running'; } }
  stop() { this.position = this.elapsed; this.state = 'stopped'; }
  tick() {
    if (this.state !== 'running' || this.next >= this.cues.length) return null;
    const elapsed = this.elapsed;
    if (elapsed < this.cues[this.next].at) return null;
    if (this.next + 1 < this.cues.length && elapsed >= this.cues[this.next + 1].at) {
      this.pause(); this.position = this.cues[this.next].at;
      return {interrupted: true};
    }
    this.current = this.next++;
    const cue = this.cues[this.current];
    if (this.next === this.cues.length) { this.position = cue.at; this.state = 'done'; }
    return cue;
  }
  seek(index) {
    if (index < 0 || index >= this.cues.length) return null;
    const running = this.state === 'running';
    this.current = index; this.next = index + 1; this.position = this.cues[index].at; this.origin = this.now();
    this.state = this.next === this.cues.length ? 'done' : running ? 'running' : 'paused';
    return this.cues[index];
  }
  delay(seconds) {
    if (!['running', 'paused'].includes(this.state) || this.next >= this.cues.length) return;
    for (let i = this.next; i < this.cues.length; i++) this.cues[i].at += seconds;
  }
}
if (typeof module !== 'undefined') module.exports = {ShotClock};
if (typeof window !== 'undefined') window.ShotClock = ShotClock;
