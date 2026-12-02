// ---------- Synthesised audio (WebAudio, no asset files) ----------
let ctx = null, master = null, eng = null, siren = null, rainSrc = null, rainGain = null, noiseBuf = null;
let volume = 0.6, sirenPhase = 0;

function noise() {
  if (noiseBuf) return noiseBuf;
  noiseBuf = ctx.createBuffer(1, ctx.sampleRate * 2, ctx.sampleRate);
  const d = noiseBuf.getChannelData(0); for (let i = 0; i < d.length; i++) d[i] = Math.random() * 2 - 1;
  return noiseBuf;
}
function tone(freq, dur, type = 'sine', vol = 0.2, when = 0) {
  if (!ctx) return;
  const o = ctx.createOscillator(), g = ctx.createGain(); o.type = type; o.frequency.value = freq;
  const t = ctx.currentTime + when; g.gain.setValueAtTime(0, t); g.gain.linearRampToValueAtTime(vol, t + 0.02); g.gain.exponentialRampToValueAtTime(0.0001, t + dur);
  o.connect(g); g.connect(master); o.start(t); o.stop(t + dur + 0.05);
}

export const audio = {
  init() {
    if (ctx) return;
    const AC = window.AudioContext || window.webkitAudioContext; if (!AC) return;
    try {
      ctx = new AC(); master = ctx.createGain(); master.gain.value = volume; master.connect(ctx.destination);
      // engine
      const o1 = ctx.createOscillator(), o2 = ctx.createOscillator(), f = ctx.createBiquadFilter(), g = ctx.createGain();
      o1.type = 'sawtooth'; o2.type = 'square'; f.type = 'lowpass'; f.frequency.value = 500; g.gain.value = 0;
      o1.connect(f); o2.connect(f); f.connect(g); g.connect(master); o1.start(); o2.start(); eng = { o1, o2, f, g };
      // siren
      const so = ctx.createOscillator(), sg = ctx.createGain(); so.type = 'triangle'; so.frequency.value = 700; sg.gain.value = 0;
      so.connect(sg); sg.connect(master); so.start(); siren = { o: so, g: sg };
      // rain
      rainSrc = ctx.createBufferSource(); rainSrc.buffer = noise(); rainSrc.loop = true;
      const bp = ctx.createBiquadFilter(); bp.type = 'bandpass'; bp.frequency.value = 3200; bp.Q.value = 0.4;
      rainGain = ctx.createGain(); rainGain.gain.value = 0; rainSrc.connect(bp); bp.connect(rainGain); rainGain.connect(master); rainSrc.start();
    } catch (e) { ctx = null; }
  },
  resume() { if (ctx && ctx.state === 'suspended') ctx.resume(); },
  setVolume(v) { volume = v; if (master) master.gain.value = v; },
  update(dt, s) {
    if (!ctx) return;
    const t = ctx.currentTime;
    if (s.inVehicle) {
      const base = s.bike ? 70 : s.heavy ? 38 : 52, f = base + s.speed01 * 150 + Math.max(0, s.throttle) * 25;
      eng.o1.frequency.setTargetAtTime(f, t, 0.05); eng.o2.frequency.setTargetAtTime(f * 0.5, t, 0.05);
      eng.f.frequency.setTargetAtTime(300 + s.speed01 * 900, t, 0.1);
      eng.g.gain.setTargetAtTime(s.engineOn ? 0.05 + s.speed01 * 0.05 : 0, t, 0.1);
    } else eng.g.gain.setTargetAtTime(0, t, 0.1);
    sirenPhase += dt * 3.2;
    siren.o.frequency.setTargetAtTime(760 + Math.sin(sirenPhase) * 220, t, 0.03);
    siren.g.gain.setTargetAtTime(s.sirenVol * 0.05, t, 0.2);
    rainGain.gain.setTargetAtTime(s.rain * 0.09, t, 0.5);
  },
  horn() { tone(392, 0.28, 'square', 0.09); tone(494, 0.28, 'square', 0.07); },
  chime() { tone(660, 0.18, 'sine', 0.18); tone(880, 0.22, 'sine', 0.18, 0.12); tone(1175, 0.3, 'sine', 0.18, 0.26); },
  fail() { tone(220, 0.3, 'sawtooth', 0.14); tone(165, 0.45, 'sawtooth', 0.14, 0.25); },
  pickup() { tone(880, 0.1, 'triangle', 0.18); tone(1320, 0.14, 'triangle', 0.18, 0.07); },
  crash(power = 1) {
    if (!ctx) return; const s = ctx.createBufferSource(); s.buffer = noise();
    const g = ctx.createGain(), f = ctx.createBiquadFilter(); f.type = 'lowpass'; f.frequency.value = 1200;
    g.gain.setValueAtTime(Math.min(0.5, 0.15 * power), ctx.currentTime); g.gain.exponentialRampToValueAtTime(0.0001, ctx.currentTime + 0.35);
    s.connect(f); f.connect(g); g.connect(master); s.start(); s.stop(ctx.currentTime + 0.4);
  },
  thunder() { this.crash(2.5); },
};
