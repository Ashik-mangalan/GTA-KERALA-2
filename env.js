// ---------- Environment: day/night cycle, sky, lights, fog, weather, rain ----------
import * as THREE from 'three';
import { clamp, lerp, hexToRgb, IS_MOBILE, rand } from './config.js';

const KEYS = [
  [0, 0x050520, 0x2a1060, 0.34, 0.0, 0x8a7cff, 1],
  [5, 0x060628, 0x2c1468, 0.34, 0.0, 0x8a7cff, 1],
  [6.3, 0x2a3a9a, 0xff6fb0, 0.5, 0.55, 0xffb0c8, 0.35],
  [8, 0x1d6fe0, 0x8fe8ff, 0.74, 1.0, 0xf2fbff, 0],
  [16.5, 0x1d6fe0, 0x8fe8ff, 0.74, 1.0, 0xf2fbff, 0],
  [18.2, 0x3a2a9a, 0xff5a9a, 0.5, 0.55, 0xffa0c0, 0.35],
  [19.8, 0x070730, 0x32147a, 0.36, 0.0, 0x8a7cff, 1],
  [24, 0x050520, 0x2a1060, 0.34, 0.0, 0x8a7cff, 1],
].map((k) => ({ h: k[0], top: hexToRgb(k[1]), hor: hexToRgb(k[2]), hemi: k[3], sun: k[4], sunCol: hexToRgb(k[5]), night: k[6] }));

const mix3 = (a, b, t) => [lerp(a[0], b[0], t), lerp(a[1], b[1], t), lerp(a[2], b[2], t)];
function sample(hour) {
  let i = 0; while (i < KEYS.length - 2 && hour >= KEYS[i + 1].h) i++;
  const a = KEYS[i], b = KEYS[i + 1], t = clamp((hour - a.h) / (b.h - a.h), 0, 1);
  return { top: mix3(a.top, b.top, t), hor: mix3(a.hor, b.hor, t), hemi: lerp(a.hemi, b.hemi, t), sun: lerp(a.sun, b.sun, t), sunCol: mix3(a.sunCol, b.sunCol, t), night: lerp(a.night, b.night, t) };
}

export const WEATHER = {
  clear: { oc: 0, fog: 1, rain: 0, label: 'Clear', icon: '☀' },
  cloudy: { oc: 0.6, fog: 1.25, rain: 0, label: 'Cloudy', icon: '☁' },
  rain: { oc: 0.85, fog: 2, rain: 1, label: 'Rain', icon: '🌧' },
  fog: { oc: 0.5, fog: 5, rain: 0, label: 'Fog', icon: '🌫' },
  storm: { oc: 1, fog: 2.6, rain: 1.6, label: 'Storm', icon: '⛈' },
};
const WEIGHTS = [['clear', 40], ['cloudy', 24], ['rain', 20], ['fog', 7], ['storm', 9]];
const FOG_BASE = [200, 340, 560];

export function createEnv(G) {
  const scene = G.scene;
  const env = {
    hour: 8, day: 1, speed: 24 / 480, weather: 'clear', cur: { oc: 0, fog: 1, rain: 0 },
    night: 0, wet: 0, flash: 0, weatherTimer: 60, sunDir: [0, 1, 0],
  };

  scene.fog = new THREE.Fog(0x8fe8ff, 40, 400);
  scene.background = new THREE.Color(0x8fe8ff);

  // sky dome
  const skyMat = new THREE.ShaderMaterial({
    uniforms: { top: { value: new THREE.Color(0x3a86e0) }, bottom: { value: new THREE.Color(0xc4e4ff) } },
    vertexShader: 'varying float vH; void main(){ vH = normalize(position).y; gl_Position = projectionMatrix * modelViewMatrix * vec4(position,1.0); }',
    fragmentShader: 'uniform vec3 top; uniform vec3 bottom; varying float vH; void main(){ float t = clamp(vH*1.5,0.0,1.0); gl_FragColor = vec4(mix(bottom, top, pow(t,0.55)),1.0); }',
    side: THREE.BackSide, depthWrite: false, fog: false,
  });
  const sky = new THREE.Mesh(new THREE.SphereGeometry(600, 20, 14), skyMat);
  sky.renderOrder = -10; sky.frustumCulled = false; scene.add(sky);

  const sunDisc = new THREE.Mesh(new THREE.SphereGeometry(18, 12, 8), new THREE.MeshBasicMaterial({ color: 0xfff2c0, fog: false }));
  const moonDisc = new THREE.Mesh(new THREE.SphereGeometry(11, 12, 8), new THREE.MeshBasicMaterial({ color: 0xc9b8ff, fog: false }));
  sunDisc.frustumCulled = moonDisc.frustumCulled = false; scene.add(sunDisc); scene.add(moonDisc);

  // stars
  const sp = new Float32Array(700 * 3);
  for (let k = 0; k < 700; k++) {
    const u = Math.random() * 2 - 1, a = Math.random() * Math.PI * 2, r = Math.sqrt(1 - u * u);
    sp[k * 3] = Math.cos(a) * r * 560; sp[k * 3 + 1] = Math.abs(u) * 560 * 0.95 + 20; sp[k * 3 + 2] = Math.sin(a) * r * 560;
  }
  const sg = new THREE.BufferGeometry(); sg.setAttribute('position', new THREE.BufferAttribute(sp, 3));
  const starMat = new THREE.PointsMaterial({ color: 0xffffff, size: 2, sizeAttenuation: false, transparent: true, opacity: 0, fog: false, depthWrite: false });
  const stars = new THREE.Points(sg, starMat); stars.frustumCulled = false; scene.add(stars);

  // lights
  const hemi = new THREE.HemisphereLight(0xbfd8ff, 0x556644, 0.7); scene.add(hemi);
  const sun = new THREE.DirectionalLight(0xfff1d6, 1); scene.add(sun); scene.add(sun.target);
  sun.shadow.mapSize.set(1024, 1024);
  const sc = sun.shadow.camera; sc.left = -70; sc.right = 70; sc.top = 70; sc.bottom = -70; sc.near = 10; sc.far = 400;
  sun.shadow.bias = -0.0006;
  env.sun = sun;
  env.setShadows = (on) => {
    renderer_shadows(G, on); sun.castShadow = on;
    scene.traverse((o) => { if (o.material) { if (Array.isArray(o.material)) o.material.forEach((m) => (m.needsUpdate = true)); else o.material.needsUpdate = true; } });
  };
  function renderer_shadows(G2) { G2.renderer.shadowMap.enabled = true; }
  env.setDraw = (d) => { env.fogBase = FOG_BASE[d]; };
  env.fogBase = FOG_BASE[G.settings.draw];

  // rain
  const RAIN_MAX = IS_MOBILE ? 500 : 1100, rainPos = new Float32Array(RAIN_MAX * 6), rainLocal = new Float32Array(RAIN_MAX * 3);
  for (let k = 0; k < RAIN_MAX; k++) { rainLocal[k * 3] = rand(-35, 35); rainLocal[k * 3 + 1] = rand(0, 35); rainLocal[k * 3 + 2] = rand(-35, 35); }
  const rg = new THREE.BufferGeometry(); rg.setAttribute('position', new THREE.BufferAttribute(rainPos, 3));
  const rain = new THREE.LineSegments(rg, new THREE.LineBasicMaterial({ color: 0xaaccee, transparent: true, opacity: 0.4, fog: false }));
  rain.frustumCulled = false; rain.visible = false; scene.add(rain);

  function pickWeather() {
    let tot = 0; WEIGHTS.forEach((w) => (tot += w[1])); let r = Math.random() * tot;
    for (const [n, w] of WEIGHTS) { if ((r -= w) <= 0) return n; }
    return 'clear';
  }
  env.setWeather = (n) => { env.weather = n; env.weatherTimer = rand(70, 140); };
  env.timeString = () => {
    const h = Math.floor(env.hour), m = Math.floor((env.hour - h) * 60);
    return String(h).padStart(2, '0') + ':' + String(m).padStart(2, '0');
  };

  const col = new THREE.Color();
  env.update = (dt) => {
    env.hour += dt * env.speed;
    if (env.hour >= 24) { env.hour -= 24; env.day++; }
    env.weatherTimer -= dt;
    if (env.weatherTimer <= 0) env.setWeather(pickWeather());
    const tgt = WEATHER[env.weather], c = env.cur, k = Math.min(1, dt * 0.18);
    c.oc = lerp(c.oc, tgt.oc, k); c.fog = lerp(c.fog, tgt.fog, k); c.rain = lerp(c.rain, tgt.rain, k * 1.5);
    env.wet = clamp(c.rain, 0, 1);
    // lightning
    if (env.weather === 'storm' && Math.random() < dt * 0.12) { env.flash = 1; if (G.audio) G.audio.thunder(); }
    env.flash = Math.max(0, env.flash - dt * 3.5);

    const s = sample(env.hour), de = c.oc * 0.72, bright = (a) => (a[0] + a[1] + a[2]) / 3;
    const dull = (a) => { const b = bright(a) * 0.92; return [lerp(a[0], b, de), lerp(a[1], b, de), lerp(a[2], b, de)]; };
    let top = dull(s.top), hor = dull(s.hor);
    const fl = env.flash * 0.7; top = top.map((v) => Math.min(1, v + fl)); hor = hor.map((v) => Math.min(1, v + fl));
    skyMat.uniforms.top.value.setRGB(top[0], top[1], top[2]);
    skyMat.uniforms.bottom.value.setRGB(hor[0], hor[1], hor[2]);
    scene.fog.color.setRGB(hor[0], hor[1], hor[2]); scene.background.setRGB(hor[0], hor[1], hor[2]);
    const far = env.fogBase / c.fog; scene.fog.near = far * 0.18; scene.fog.far = far;

    const a = ((env.hour - 6) / 12) * Math.PI, ex = Math.cos(a), ey = Math.sin(a);
    const dx = ex * 0.8, dy = ey, dz = 0.35, dl = Math.hypot(dx, dy, dz);
    env.sunDir = [dx / dl, dy / dl, dz / dl];
    const isDay = ey > 0.02;
    const L = isDay ? env.sunDir : [-env.sunDir[0], -env.sunDir[1], -env.sunDir[2]];
    const P = G.player;
    sun.position.set(P.x + L[0] * 150, Math.max(20, L[1] * 150), P.z + L[2] * 150);
    sun.target.position.set(P.x, 0, P.z);
    sun.color.setRGB(s.sunCol[0], s.sunCol[1], s.sunCol[2]);
    sun.intensity = isDay ? Math.max(0.15, s.sun * (1 - 0.78 * c.oc)) : 0.42;
    hemi.intensity = s.hemi * (1 - 0.2 * c.oc) + env.flash * 1.2;
    col.setRGB(top[0] * 0.8 + 0.2, top[1] * 0.8 + 0.2, top[2] * 0.8 + 0.25); hemi.color.copy(col);
    hemi.groundColor.setRGB(0.16 + 0.1 * (1 - s.night), 0.2 + 0.1 * (1 - s.night), 0.34);

    const cam = G.camera.position;
    sky.position.copy(cam); stars.position.copy(cam);
    sunDisc.position.set(cam.x + env.sunDir[0] * 520, cam.y + env.sunDir[1] * 520, cam.z + env.sunDir[2] * 520);
    moonDisc.position.set(cam.x - env.sunDir[0] * 520, cam.y - env.sunDir[1] * 520, cam.z - env.sunDir[2] * 520);
    sunDisc.visible = env.sunDir[1] > -0.08 && c.oc < 0.8; moonDisc.visible = env.sunDir[1] < 0.08 && c.oc < 0.8;
    starMat.opacity = clamp(s.night * (1 - c.oc * 1.2), 0, 1);

    env.night = clamp(s.night + c.oc * 0.15, 0, 1);
    G.world.setNight(env.night);

    // rain
    const intensity = clamp(c.rain, 0, 1.6);
    rain.visible = intensity > 0.04;
    if (rain.visible) {
      const n = Math.floor(RAIN_MAX * clamp(intensity / 1.6 + 0.15, 0, 1));
      for (let k = 0; k < n; k++) {
        const i3 = k * 3; rainLocal[i3 + 1] -= 40 * dt; if (rainLocal[i3 + 1] < 0) { rainLocal[i3 + 1] += 35; rainLocal[i3] = rand(-35, 35); rainLocal[i3 + 2] = rand(-35, 35); }
        const x = cam.x + rainLocal[i3], y = cam.y - 8 + rainLocal[i3 + 1], z = cam.z + rainLocal[i3 + 2], i6 = k * 6;
        rainPos[i6] = x; rainPos[i6 + 1] = y; rainPos[i6 + 2] = z; rainPos[i6 + 3] = x + 0.12; rainPos[i6 + 4] = y + 0.9; rainPos[i6 + 5] = z + 0.05;
      }
      rg.setDrawRange(0, n * 2); rg.attributes.position.needsUpdate = true;
      rain.material.opacity = 0.18 + 0.22 * Math.min(1, intensity);
    }
  };
  env.get = () => ({ hour: env.hour, day: env.day, weather: env.weather });
  env.set = (o) => { if (!o) return; env.hour = o.hour ?? env.hour; env.day = o.day ?? env.day; if (o.weather) { env.weather = o.weather; env.cur = { oc: WEATHER[o.weather].oc, fog: WEATHER[o.weather].fog, rain: WEATHER[o.weather].rain }; } };
  return env;
}
