// ---------- Vehicles: models, driving physics, damage, collisions, enter/exit ----------
import * as THREE from 'three';
import { clamp, lerp, wrapAngle, EXTENT, IS_MOBILE } from './config.js';
import { resolveCircle, groundY, lam } from './world.js';
import { input, consume } from './input.js';
import { hurtPlayer } from './player.js';

export const TYPES = {
  hatch: { name: 'Volt Hatch', len: 4.0, w: 1.72, max: 34, acc: 10, brake: 24, steer: 0.62, wb: 2.5, mass: 1, circles: [-1.1, 1.1], r: 1.0 },
  sedan: { name: 'Apex GT', len: 4.5, w: 1.8, max: 46, acc: 14, brake: 28, steer: 0.55, wb: 2.8, mass: 1.1, circles: [-1.3, 1.3], r: 1.05 },
  taxi: { name: 'Sky Cab', len: 4.4, w: 1.78, max: 36, acc: 10.5, brake: 24, steer: 0.58, wb: 2.7, mass: 1.05, circles: [-1.25, 1.25], r: 1.05 },
  auto: { name: 'Trike Pod', len: 2.7, w: 1.35, max: 19, acc: 7, brake: 16, steer: 0.85, wb: 1.8, mass: 0.55, circles: [-0.5, 0.5], r: 0.8, seated: true },
  bike: { name: 'Neon Bike', len: 2.0, w: 0.7, max: 42, acc: 15, brake: 20, steer: 0.75, wb: 1.3, mass: 0.3, circles: [-0.45, 0.45], r: 0.45, bike: true, seated: true },
  bus: { name: 'Maglev Bus', len: 10.5, w: 2.6, max: 25, acc: 5.2, brake: 16, steer: 0.4, wb: 6, mass: 4, circles: [-3.6, 0, 3.6], r: 1.4, heavy: true },
  truck: { name: 'Cargo Hauler', len: 7.8, w: 2.4, max: 29, acc: 6.2, brake: 18, steer: 0.44, wb: 4.8, mass: 3, circles: [-2.6, 0, 2.6], r: 1.3, heavy: true },
  police: { name: 'Interceptor', len: 4.5, w: 1.85, max: 48, acc: 15, brake: 28, steer: 0.58, wb: 2.8, mass: 1.1, circles: [-1.3, 1.3], r: 1.05 },
};
export const CAR_COLORS = [0xff2d75, 0x19c3ff, 0xeef4ff, 0x7c4dff, 0xffd400, 0x22e6a0, 0x2b3350, 0xff7a1a, 0x00bfa5, 0xb0b8d0];

const headMat = new THREE.MeshBasicMaterial({ color: 0x8a8a7a });
const glassMat = new THREE.MeshPhongMaterial({ color: 0x0c1a33, specular: 0x77bbff, shininess: 110, emissive: 0x06102a });
const hubMat = new THREE.MeshBasicMaterial({ color: 0x35e6ff });
const glowTex = (() => { const c = document.createElement('canvas'); c.width = c.height = 64; const x = c.getContext('2d'); const g = x.createRadialGradient(32, 32, 2, 32, 32, 31); g.addColorStop(0, 'rgba(255,255,255,0.95)'); g.addColorStop(0.6, 'rgba(255,255,255,0.35)'); g.addColorStop(1, 'rgba(255,255,255,0)'); x.fillStyle = g; x.fillRect(0, 0, 64, 64); return new THREE.CanvasTexture(c); })();
const bgeo = new Map();
const gbox = (w, h, d) => { const k = w + ',' + h + ',' + d; let g = bgeo.get(k); if (!g) { g = new THREE.BoxGeometry(w, h, d); bgeo.set(k, g); } return g; };
const wheelGeos = new Map();
function wheelGeo(r, wd) {
  const k = r + ',' + wd; let g = wheelGeos.get(k);
  if (!g) { g = new THREE.CylinderGeometry(r, r, wd, 10); g.rotateZ(Math.PI / 2); wheelGeos.set(k, g); }
  return g;
}

function buildVehicle(key, color) {
  const d = TYPES[key], g = new THREE.Group(), parts = { wheels: [], tailMat: null, bodyMat: null, hood: null, bar: null };
  const bodyMat = new THREE.MeshPhongMaterial({ color, specular: 0x556677, shininess: 75 });
  const tailMat = new THREE.MeshBasicMaterial({ color: 0x661111 });
  parts.bodyMat = bodyMat; parts.tailMat = tailMat; parts.baseColor = color;
  const add = (w, h, dd, mat, x, y, z, parent = g) => { const m = new THREE.Mesh(gbox(w, h, dd), mat); m.position.set(x, y, z); m.castShadow = true; parent.add(m); return m; };
  const wheel = (x, z, r, wd, front) => {
    const pivot = new THREE.Group(); pivot.position.set(x, r, z); g.add(pivot);
    const spin = new THREE.Mesh(wheelGeo(r, wd), lam(0x111111)); spin.castShadow = true; pivot.add(spin);
    const hub = new THREE.Mesh(gbox(wd + 0.02, r * 0.9, r * 0.25), hubMat); spin.add(hub);
    parts.wheels.push({ pivot, spin, front, r }); return pivot;
  };
  const { len, w } = d;

  if (key === 'hatch' || key === 'sedan' || key === 'taxi' || key === 'police') {
    const low = key === 'sedan';
    add(w, 0.6, len * 0.98, bodyMat, 0, 0.62, 0);
    add(w * 0.9, low ? 0.46 : 0.58, len * 0.5, glassMat, 0, low ? 1.08 : 1.15, -len * 0.04);
    const roofMat = key === 'taxi' ? lam(0x151515) : key === 'police' ? lam(0xe9eef5) : bodyMat;
    add(w * 0.86, 0.08, len * 0.46, roofMat, 0, low ? 1.34 : 1.48, -len * 0.04);
    parts.hood = add(w * 0.94, 0.1, len * 0.27, bodyMat, 0, 0.96, len * 0.33);
    add(w * 0.98, 0.18, 0.2, lam(0x222222), 0, 0.5, len / 2); add(w * 0.98, 0.18, 0.2, lam(0x222222), 0, 0.5, -len / 2);
    for (const s of [-1, 1]) { add(0.34, 0.16, 0.06, headMat, s * w * 0.32, 0.72, len / 2 + 0.02); add(0.3, 0.14, 0.06, tailMat, s * w * 0.34, 0.72, -len / 2 - 0.02); }
    if (key === 'taxi') add(0.6, 0.2, 0.3, lam(0xfff176), 0, 1.62, -len * 0.04);
    if (key === 'police') {
      add(w, 0.14, len * 0.22, lam(0x1a3a7a), 0, 0.72, 0);
      parts.barR = add(0.5, 0.14, 0.3, new THREE.MeshBasicMaterial({ color: 0xff2222 }), -0.35, 1.58, -len * 0.04);
      parts.barB = add(0.5, 0.14, 0.3, new THREE.MeshBasicMaterial({ color: 0x2255ff }), 0.35, 1.58, -len * 0.04);
    }
    const wx = w / 2 - 0.08, wz = d.wb / 2;
    wheel(wx, wz, 0.34, 0.24, true); wheel(-wx, wz, 0.34, 0.24, true); wheel(wx, -wz, 0.34, 0.24, false); wheel(-wx, -wz, 0.34, 0.24, false);
  } else if (key === 'auto') {
    add(w, 0.5, len * 0.72, lam(0x1b1b1b), 0, 0.62, -0.2);
    parts.hood = add(w * 0.7, 0.7, 0.6, bodyMat, 0, 0.8, len * 0.36);
    add(w, 0.08, len * 0.7, lam(0xf5c518), 0, 1.85, -0.2); parts.bodyMat2 = null;
    add(w * 0.9, 0.62, 0.06, glassMat, 0, 1.45, len * 0.14);
    for (const s of [-1, 1]) add(0.06, 1.0, 0.06, lam(0x333333), s * w * 0.46, 1.35, len * 0.14);
    add(w * 0.96, 0.7, 0.06, lam(0x1b1b1b), 0, 1.45, -len * 0.55);
    add(0.3, 0.14, 0.06, headMat, 0, 0.9, len * 0.5); add(0.4, 0.12, 0.06, tailMat, 0, 0.8, -len * 0.56);
    wheel(0, len * 0.38, 0.28, 0.18, true); wheel(w / 2 - 0.05, -0.65, 0.28, 0.2, false); wheel(-w / 2 + 0.05, -0.65, 0.28, 0.2, false);
    parts.seat = [0, 0.75, -0.3];
  } else if (key === 'bike') {
    add(0.22, 0.3, 1.1, lam(0x222222), 0, 0.55, 0); parts.hood = add(0.34, 0.26, 0.5, bodyMat, 0, 0.78, 0.2);
    add(0.26, 0.1, 0.55, lam(0x111111), 0, 0.78, -0.35); add(0.7, 0.05, 0.05, lam(0x222222), 0, 1.0, 0.5);
    add(0.2, 0.14, 0.06, headMat, 0, 0.88, 0.62); add(0.18, 0.1, 0.05, tailMat, 0, 0.8, -0.68);
    wheel(0, d.wb / 2, 0.33, 0.14, true); wheel(0, -d.wb / 2, 0.33, 0.16, false);
    parts.seat = [0, 0.8, -0.3];
  } else if (key === 'bus') {
    add(w, 2.3, len, bodyMat, 0, 0.7, 0);
    add(w + 0.04, 0.5, len * 0.98, lam(0xf5f0dc), 0, 1.0, 0);
    add(w + 0.03, 0.85, len * 0.9, glassMat, 0, 1.95, -0.1); add(w * 0.96, 0.1, len * 0.98, lam(0xeeeeee), 0, 3.05, 0);
    add(w * 0.9, 0.6, 0.05, glassMat, 0, 2.0, len / 2 + 0.02);
    for (const s of [-1, 1]) { add(0.4, 0.2, 0.06, headMat, s * w * 0.35, 0.95, len / 2 + 0.03); add(0.3, 0.2, 0.06, tailMat, s * w * 0.38, 1.0, -len / 2 - 0.03); }
    const wx = w / 2 - 0.05; wheel(wx, len * 0.3, 0.5, 0.3, true); wheel(-wx, len * 0.3, 0.5, 0.3, true); wheel(wx, -len * 0.3, 0.5, 0.3, false); wheel(-wx, -len * 0.3, 0.5, 0.3, false);
  } else if (key === 'truck') {
    add(w, 0.5, len, lam(0x2a2a2a), 0, 0.7, 0);
    add(w, 1.9, 2.2, bodyMat, 0, 1.2, len * 0.34); add(w * 0.9, 0.7, 0.06, glassMat, 0, 2.05, len * 0.34 + 1.12);
    add(w + 0.1, 2.5, len * 0.58, lam(0xe0e0d8), 0, 1.2, -len * 0.16);
    for (const s of [-1, 1]) { add(0.36, 0.2, 0.06, headMat, s * w * 0.32, 0.95, len / 2 + 0.03); add(0.3, 0.2, 0.06, tailMat, s * w * 0.38, 1.0, -len / 2 - 0.03); }
    const wx = w / 2 - 0.05; wheel(wx, len * 0.33, 0.45, 0.3, true); wheel(-wx, len * 0.33, 0.45, 0.3, true);
    for (const z of [-len * 0.22, -len * 0.4]) { wheel(wx, z, 0.45, 0.3, false); wheel(-wx, z, 0.45, 0.3, false); }
  }
  // futuristic extras: neon side strips + underglow
  const gc = key === 'police' ? 0x2a6bff : key === 'taxi' ? 0xffc400 : (color % 2 ? 0xff3fd0 : 0x35e6ff);
  if (!d.bike) {
    const strip = new THREE.MeshBasicMaterial({ color: gc });
    const sy = key === 'bus' ? 0.95 : key === 'truck' ? 0.78 : key === 'auto' ? 0.55 : 0.66;
    for (const s of [-1, 1]) add(0.04, 0.05, len * (key === 'auto' ? 0.55 : 0.8), strip, s * (w / 2 + 0.005), sy, key === 'truck' ? len * 0.05 : 0);
    const gl = new THREE.Mesh(new THREE.PlaneGeometry(w * 1.7, len * 1.25), new THREE.MeshBasicMaterial({ map: glowTex, color: gc, transparent: true, opacity: 0.8, blending: THREE.AdditiveBlending, depthWrite: false }));
    gl.rotation.x = -Math.PI / 2; gl.position.y = 0.07; g.add(gl);
  }
  g.rotation.order = 'YXZ';
  return { mesh: g, parts };
}

// ===== FX: smoke / fire particles =====
const FXN = IS_MOBILE ? 90 : 180;
const fx = { pos: new Float32Array(FXN * 3), col: new Float32Array(FXN * 3), vel: new Float32Array(FXN * 3), life: new Float32Array(FXN), i: 0, geo: null };
function initFx(G) {
  for (let k = 0; k < FXN; k++) fx.pos[k * 3 + 1] = -999;
  const c = document.createElement('canvas'); c.width = c.height = 32; const x = c.getContext('2d');
  const gr = x.createRadialGradient(16, 16, 1, 16, 16, 15); gr.addColorStop(0, 'rgba(255,255,255,1)'); gr.addColorStop(1, 'rgba(255,255,255,0)');
  x.fillStyle = gr; x.fillRect(0, 0, 32, 32);
  const geo = new THREE.BufferGeometry();
  geo.setAttribute('position', new THREE.BufferAttribute(fx.pos, 3)); geo.setAttribute('color', new THREE.BufferAttribute(fx.col, 3));
  const pts = new THREE.Points(geo, new THREE.PointsMaterial({ size: 2.6, map: new THREE.CanvasTexture(c), vertexColors: true, transparent: true, opacity: 0.7, depthWrite: false }));
  pts.frustumCulled = false; G.scene.add(pts); fx.geo = geo;
}
function emit(x, y, z, fire) {
  const k = fx.i++ % FXN, i3 = k * 3;
  fx.pos[i3] = x + (Math.random() - 0.5) * 0.4; fx.pos[i3 + 1] = y; fx.pos[i3 + 2] = z + (Math.random() - 0.5) * 0.4;
  fx.vel[i3] = (Math.random() - 0.5) * 0.6; fx.vel[i3 + 1] = fire ? 1.6 + Math.random() : 1 + Math.random() * 0.8; fx.vel[i3 + 2] = (Math.random() - 0.5) * 0.6;
  fx.life[k] = fire ? 0.6 : 1.8;
  if (fire) { fx.col[i3] = 1; fx.col[i3 + 1] = 0.55; fx.col[i3 + 2] = 0.1; } else { fx.col[i3] = fx.col[i3 + 1] = fx.col[i3 + 2] = 0.35; }
}
function updateFx(dt) {
  for (let k = 0; k < FXN; k++) {
    if (fx.life[k] <= 0) { fx.pos[k * 3 + 1] = -999; continue; }
    fx.life[k] -= dt; const i3 = k * 3;
    fx.pos[i3] += fx.vel[i3] * dt; fx.pos[i3 + 1] += fx.vel[i3 + 1] * dt; fx.pos[i3 + 2] += fx.vel[i3 + 2] * dt;
  }
  fx.geo.attributes.position.needsUpdate = true; fx.geo.attributes.color.needsUpdate = true;
}

// ===== Spawning =====
let vid = 1;
export function initVehicles(G) { G.vehicles = []; G.nearVehicle = null; initFx(G); }

export function spawnVehicle(G, key, x, z, yaw, kind = 'parked', color) {
  const d = TYPES[key];
  if (color === undefined) color = key === 'taxi' ? 0xf5c518 : key === 'police' ? 0xf4f6fa : key === 'bus' ? 0x7c4dff : key === 'truck' ? 0x1e66d0 : key === 'auto' ? 0x22e6a0 : CAR_COLORS[(Math.random() * CAR_COLORS.length) | 0];
  const { mesh, parts } = buildVehicle(key, color);
  const v = {
    id: vid++, type: key, d, kind, x, y: 0, z, yaw, speed: 0, ex: 0, ez: 0, steerAngle: 0, health: 100, mesh, parts,
    driver: kind === 'traffic' || kind === 'police' ? 'ai' : null, ai: null, input: { throttle: 0, steer: 0, brake: 0 },
    braking: false, roll: 0, pitch: 0, hornCd: 0, fxCd: 0, deadT: 0, lastHit: 0, yawRate: 0,
  };
  mesh.position.set(x, 0, z); mesh.rotation.y = yaw; G.scene.add(mesh); G.vehicles.push(v);
  return v;
}
export function removeVehicle(G, v) {
  G.scene.remove(v.mesh); const i = G.vehicles.indexOf(v); if (i >= 0) G.vehicles.splice(i, 1);
}
export const kmh = (v) => Math.abs(v.speed) * 3.6;
export function repairVehicle(v) { v.health = 100; v.deadT = 0; }

export function damageVehicle(G, v, amt, src) {
  if (amt <= 0) return;
  const was = v.health; v.health = Math.max(0, v.health - amt); v.lastHit = G.clock;
  if (v.driver === 'player') {
    hurtPlayer(G, amt * 0.14);
    if (was > 0 && v.health <= 0) G.ui.toast('Vehicle wrecked! Get out and find another ride.', 'bad');
  }
}

// ===== Physics step =====
export function stepVehicle(G, v, dt) {
  const d = v.d, inp = v.input, wrecked = v.health <= 0;
  const thr = wrecked ? 0 : inp.throttle, brk = wrecked ? 1 : inp.brake;
  let sp = v.speed, acc = 0;
  if (thr > 0.01) acc = sp < -0.5 ? d.brake : d.acc * thr * (1 - clamp(sp / d.max, 0, 1));
  else if (thr < -0.01) acc = sp > 0.5 ? -d.brake * -thr : d.acc * 0.6 * thr * (1 - clamp(-sp / (d.max * 0.3), 0, 1));
  acc -= sp * 0.035 + Math.sign(sp) * 0.45;
  sp += acc * dt;
  if (brk > 0.01) { const b = d.brake * 1.1 * brk * dt; sp = Math.abs(sp) <= b ? 0 : sp - Math.sign(sp) * b; }
  if (Math.abs(sp) < 0.25 && Math.abs(thr) < 0.01) sp = 0;
  v.braking = brk > 0.1 || (thr < -0.1 && sp > 0.5);

  const steerL = -clamp(inp.steer, -1, 1), maxAng = d.steer / (1 + Math.abs(sp) * 0.07);
  v.steerAngle += (steerL * maxAng - v.steerAngle) * Math.min(1, dt * 9);
  let yawRate = (sp / d.wb) * Math.tan(v.steerAngle);
  if (brk > 0.5 && Math.abs(sp) > 8 && v.driver === 'player') { yawRate *= 1.6; sp *= 1 - 0.35 * dt; }   // handbrake slide
  yawRate = clamp(yawRate, -2.4, 2.4);
  v.yawRate = yawRate; v.yaw += yawRate * dt; v.speed = sp;

  const sn = Math.sin(v.yaw), cs = Math.cos(v.yaw);
  v.ex *= Math.exp(-4 * dt); v.ez *= Math.exp(-4 * dt);
  v.x += (sn * sp + v.ex) * dt; v.z += (cs * sp + v.ez) * dt;

  // static collisions
  let px = 0, pz = 0, hits = 0, nx = 0, nz = 0;
  for (const off of d.circles) {
    const cx = v.x + sn * off, cz = v.z + cs * off, r = resolveCircle(cx, cz, d.r);
    if (r.hit) { px += r.x - cx; pz += r.z - cz; hits++; nx = r.nx; nz = r.nz; }
  }
  if (hits) {
    v.x += px / hits * 1.15; v.z += pz / hits * 1.15;
    const impact = Math.max(0, -v.speed * (nx * sn + nz * cs));
    if (impact > 1.5) {
      v.speed *= 0.45; v.ex += nx * impact * 0.25; v.ez += nz * impact * 0.25;
      if (G.clock - v.lastHit > 0.25) {
        damageVehicle(G, v, Math.pow(impact, 1.25) * 0.85 / Math.sqrt(d.mass), 'wall');
        if (v.driver === 'player') { G.shake = Math.max(G.shake, Math.min(1, impact / 18)); if (impact > 4) G.audio.crash(impact / 8); }
      }
    }
  }
  v.x = clamp(v.x, -EXTENT, EXTENT); v.z = clamp(v.z, -EXTENT, EXTENT);

  // orientation on slopes
  const fl = d.len * 0.4, gf = groundY(v.x + sn * fl, v.z + cs * fl), gb = groundY(v.x - sn * fl, v.z - cs * fl);
  v.y = (gf + gb) / 2; v.pitch = Math.atan2(gf - gb, fl * 2);
  v.roll = d.bike ? clamp(lerp(v.roll, -v.yawRate * Math.abs(sp) * 0.035, Math.min(1, dt * 6)), -0.7, 0.7) : lerp(v.roll, clamp(-v.yawRate * sp * 0.004, -0.06, 0.06), Math.min(1, dt * 4));
}

function updateVisual(G, v, dt, nearP) {
  const m = v.mesh, p = v.parts;
  m.position.set(v.x, v.y, v.z); m.rotation.y = v.yaw; m.rotation.x = -v.pitch; m.rotation.z = v.roll;
  for (const w of p.wheels) { w.spin.rotation.x += v.speed * dt / w.r; if (w.front) w.pivot.rotation.y = v.steerAngle; }
  const dmg = 1 - v.health / 100;
  p.bodyMat.color.setHex(p.baseColor); if (dmg > 0.05) p.bodyMat.color.lerp(lam(0x2b231c).color, Math.min(0.75, dmg * 0.9));
  if (p.hood) { p.hood.rotation.x = -dmg * 0.4; p.hood.position.y = (p.hood.userData.y0 ?? (p.hood.userData.y0 = p.hood.position.y)) + dmg * 0.12; }
  const night = G.env.night, lights = night > 0.35 || G.env.wet > 0.4 || G.env.cur.fog > 2;
  p.tailMat.color.setRGB(v.braking ? 1 : lights ? 0.6 : 0.4, 0.05, 0.05);
  if (p.barR) { const f = v.kind === 'police' && v.sirenOn; const ph = Math.floor(G.clock * 6) % 2; p.barR.visible = f ? ph === 0 : true; p.barB.visible = f ? ph === 1 : true; }
  if (nearP && v.health < 45) {
    v.fxCd -= dt;
    if (v.fxCd <= 0) {
      v.fxCd = v.health < 20 ? 0.07 : 0.16; const sn = Math.sin(v.yaw), cs = Math.cos(v.yaw), o = v.d.len * 0.32;
      emit(v.x + sn * o, v.y + 1.1, v.z + cs * o, v.health < 20 && Math.random() < 0.6);
    }
  }
}

// ===== Enter / exit =====
export function nearestVehicle(G, maxd = 4.8) {
  const p = G.player; let best = null, bd = maxd * maxd;
  for (const v of G.vehicles) {
    if (v.kind === 'police' || v.driver === 'player') continue;
    const dx = v.x - p.x, dz = v.z - p.z, edge = v.d.len / 2, d2 = Math.max(0, Math.hypot(dx, dz) - edge * 0.6) ** 2;
    if (d2 < bd) { bd = d2; best = v; }
  }
  return best;
}
export function enterVehicle(G, v) {
  const p = G.player;
  if (v.driver === 'ai') {
    G.npcs.spawnFleeing(v.x + Math.cos(v.yaw) * 2, v.z - Math.sin(v.yaw) * 2);
    G.police.addHeat(v.kind === 'traffic' ? 32 : 0, 'Carjacking'); v.ai = null;
    G.ui.toast('Carjacked a ' + v.d.name, 'warn');
  }
  v.driver = 'player'; v.kind = v.mission ? 'mission' : 'owned'; v.input = { throttle: 0, steer: 0, brake: 0 };
  p.veh = v; p.seated = !!v.d.seated;
  if (p.seated) {
    v.mesh.add(p.mesh); const s = v.parts.seat || [0, 0.8, -0.2]; p.mesh.position.set(s[0], s[1] - 0.45, s[2]); p.mesh.rotation.set(0, 0, 0);
    p.h.legL.rotation.x = p.h.legR.rotation.x = v.d.bike ? -1.2 : -1.45; p.h.armL.rotation.x = p.h.armR.rotation.x = v.d.bike ? -1.1 : -0.9;
  }
  p.mesh.visible = p.seated; G.resetSprint(); G.camMode = 'veh';
}
export function exitVehicle(G) {
  const p = G.player, v = p.veh; if (!v) return;
  if (p.seated) { v.mesh.remove(p.mesh); G.scene.add(p.mesh); }
  const sn = Math.sin(v.yaw), cs = Math.cos(v.yaw), side = v.d.w / 2 + 1.0;
  const cand = [[cs, -sn], [-cs, sn], [-sn, -cs], [sn, cs]];
  let best = [v.x + cand[0][0] * side, v.z + cand[0][1] * side];
  for (const c of cand) {
    const tx = v.x + c[0] * side, tz = v.z + c[1] * side, r = resolveCircle(tx, tz, 0.5);
    if (!r.hit) { best = [tx, tz]; break; }
  }
  p.x = best[0]; p.z = best[1]; p.y = groundY(p.x, p.z); p.vx = p.vz = p.vy = 0; p.onGround = true; p.yaw = v.yaw; p.veh = null; p.seated = false;
  p.h.legL.rotation.x = p.h.legR.rotation.x = 0; p.h.armL.rotation.x = p.h.armR.rotation.x = 0;
  v.driver = null; v.kind = v.mission ? 'mission' : 'parked'; v.input = { throttle: 0, steer: 0, brake: 1 }; G.camMode = 'foot';
  G.nearVehicle = null;
}

// ===== Per-frame update =====
export function updateVehicles(G, dt) {
  const p = G.player, near2 = 190 * 190;
  const night = G.env.night, lights = night > 0.35 || G.env.wet > 0.4 || G.env.cur.fog > 2;
  headMat.color.setRGB(lights ? 0.8 : 0.5, lights ? 1 : 0.55, lights ? 1 : 0.6);

  for (const v of G.vehicles) {
    const dx = v.x - p.x, dz = v.z - p.z, d2 = dx * dx + dz * dz, isPlayer = v.driver === 'player';
    v.near = d2 < near2;
    if (isPlayer) {
      v.input.throttle = input.moveY; v.input.steer = input.moveX; v.input.brake = input.brake ? 1 : 0;
      if (input.horn && v.hornCd <= 0) { v.hornCd = 0.5; G.audio.horn(); G.npcs.scare(v.x, v.z, 14); }
    }
    v.hornCd -= dt;
    if (v.health <= 0 && !isPlayer) { v.deadT += dt; v.input = { throttle: 0, steer: 0, brake: 1 }; }
    const idle = !isPlayer && v.driver !== 'ai' && Math.abs(v.speed) < 0.05 && Math.abs(v.ex) + Math.abs(v.ez) < 0.05;
    if (!idle && (v.near || isPlayer || v.kind === 'police')) stepVehicle(G, v, dt);
    v.mesh.visible = v.near;
    if (v.near) updateVisual(G, v, dt, d2 < 90 * 90);
  }

  // vehicle <-> vehicle collisions
  const L = G.vehicles;
  for (let a = 0; a < L.length; a++) {
    const A = L[a]; if (!A.near) continue;
    for (let b = a + 1; b < L.length; b++) {
      const B = L[b]; if (!B.near) continue;
      const dx = A.x - B.x, dz = A.z - B.z, rr = (A.d.len + B.d.len) / 2 + 0.5;
      if (dx * dx + dz * dz > rr * rr) continue;
      if (Math.abs(A.speed) < 0.1 && Math.abs(B.speed) < 0.1 && A.driver !== 'player' && B.driver !== 'player') continue;
      collidePair(G, A, B);
    }
  }

  // vehicles hitting pedestrians / on-foot player
  for (const v of L) {
    if (!v.near || Math.abs(v.speed) < 2.2) continue;
    const sn = Math.sin(v.yaw), cs = Math.cos(v.yaw);
    for (const n of G.npcs.list) {
      if (!n.active || n.state === 'down' || n.hidden) continue;
      const rx = n.x - v.x, rz = n.z - v.z; if (rx * rx + rz * rz > 36) continue;
      const f = rx * sn + rz * cs, l = rx * cs - rz * sn;
      if (Math.abs(f) < v.d.len / 2 + 0.3 && Math.abs(l) < v.d.w / 2 + 0.35) G.npcs.hit(n, v);
    }
    if (!p.veh && p.health > 0) {
      const rx = p.x - v.x, rz = p.z - v.z; if (rx * rx + rz * rz < 36) {
        const f = rx * sn + rz * cs, l = rx * cs - rz * sn;
        if (Math.abs(f) < v.d.len / 2 + 0.3 && Math.abs(l) < v.d.w / 2 + 0.4 && G.clock - p.lastHurt > 0.6) {
          hurtPlayer(G, Math.min(24, Math.abs(v.speed) * 0.8)); p.ex += sn * v.speed * 0.6; p.ez += cs * v.speed * 0.6; p.vy = 3; p.onGround = false; G.audio.crash(1);
        }
      }
    }
  }
  updateFx(dt);

  // nearest enterable vehicle (for the prompt)
  G.nearVehicle = p.veh ? null : nearestVehicle(G);
}

function collidePair(G, A, B) {
  const sa = Math.sin(A.yaw), ca = Math.cos(A.yaw), sb = Math.sin(B.yaw), cb = Math.cos(B.yaw);
  for (const oa of A.d.circles) for (const ob of B.d.circles) {
    const ax = A.x + sa * oa, az = A.z + ca * oa, bx = B.x + sb * ob, bz = B.z + cb * ob;
    let dx = ax - bx, dz = az - bz; const dd = Math.hypot(dx, dz), min = A.d.r + B.d.r;
    if (dd >= min) continue;
    if (dd < 1e-4) { dx = 1; dz = 0; } else { dx /= dd; dz /= dd; }
    const ov = min - dd, ma = A.d.mass, mb = B.d.mass, tot = ma + mb;
    A.x += dx * ov * (mb / tot); A.z += dz * ov * (mb / tot); B.x -= dx * ov * (ma / tot); B.z -= dz * ov * (ma / tot);
    const vax = sa * A.speed + A.ex, vaz = ca * A.speed + A.ez, vbx = sb * B.speed + B.ex, vbz = cb * B.speed + B.ez;
    const vrel = (vax - vbx) * dx + (vaz - vbz) * dz;
    if (vrel < 0) {
      const j = (-(1.25) * vrel) / (1 / ma + 1 / mb);
      A.ex += (j / ma) * dx; A.ez += (j / ma) * dz; B.ex -= (j / mb) * dx; B.ez -= (j / mb) * dz;
      A.speed *= 0.82; B.speed *= 0.82;
      const power = -vrel;
      if (power > 2.5 && G.clock - A.lastHit > 0.3 && G.clock - B.lastHit > 0.3) {
        damageVehicle(G, A, power * 1.1 * (mb / tot) * 1.6, 'veh'); damageVehicle(G, B, power * 1.1 * (ma / tot) * 1.6, 'veh');
        if (A.driver === 'player' || B.driver === 'player') {
          G.shake = Math.max(G.shake, Math.min(1, power / 16)); G.audio.crash(power / 8);
          const other = A.driver === 'player' ? B : A;
          if (other.kind === 'police') G.police.addHeat(power > 6 ? 18 : 6, 'Hit a police car');
          else if (power > 7) G.police.addHeat(14, 'Reckless driving');
          if (other.driver === 'ai') other.panic = 3;
        } else if (A.kind === 'police' || B.kind === 'police') { /* cops ramming each other: ignore */ }
      }
    }
    return;
  }
}
