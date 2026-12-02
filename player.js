// ---------- Humanoid models + third-person player controller ----------
import * as THREE from 'three';
import { clamp, wrapAngle, EXTENT } from './config.js';
import { resolveCircle, groundY, lam } from './world.js';
import { input, consume } from './input.js';

const bgeo = new Map();
function bx(w, h, d) { const k = w + ',' + h + ',' + d; let g = bgeo.get(k); if (!g) { g = new THREE.BoxGeometry(w, h, d); bgeo.set(k, g); } return g; }

// own=true -> private materials (player, recolourable); lite=true -> no hair/extra meshes (NPCs)
export function makeHumanoid(o, { own = false, lite = false } = {}) {
  const mk = (c) => (own ? new THREE.MeshLambertMaterial({ color: c }) : lam(c));
  const mats = { skin: mk(o.skin), shirt: mk(o.shirt), pants: mk(o.pants), hair: mk(o.hair) };
  const g = new THREE.Group();
  const part = (geo, mat, x, y, z, parent = g) => { const m = new THREE.Mesh(geo, mat); m.position.set(x, y, z); m.castShadow = true; parent.add(m); return m; };
  part(bx(0.5, 0.62, 0.26), mats.shirt, 0, 1.12, 0);
  part(bx(0.28, 0.3, 0.28), mats.skin, 0, 1.6, 0);
  if (!lite) part(bx(0.3, 0.13, 0.3), mats.hair, 0, 1.77, -0.01);
  const limb = (px, py, w, h, mat, parent = g) => {
    const piv = new THREE.Group(); piv.position.set(px, py, 0); parent.add(piv);
    const m = new THREE.Mesh(bx(w, h, w), mat); m.position.y = -h / 2 + 0.04; m.castShadow = true; piv.add(m); return piv;
  };
  const armL = limb(0.34, 1.4, 0.14, 0.56, mats.shirt), armR = limb(-0.34, 1.4, 0.14, 0.56, mats.shirt);
  const legL = limb(0.13, 0.82, 0.17, 0.82, mats.pants), legR = limb(-0.13, 0.82, 0.17, 0.82, mats.pants);
  return { group: g, armL, armR, legL, legR, mats };
}
export function animateHumanoid(h, phase, amp) {
  const s = Math.sin(phase) * amp;
  h.legL.rotation.x = s; h.legR.rotation.x = -s; h.armL.rotation.x = -s * 0.9; h.armR.rotation.x = s * 0.9;
}
export function setOutfit(h, o) {
  h.mats.skin.color.setHex(o.skin); h.mats.shirt.color.setHex(o.shirt); h.mats.pants.color.setHex(o.pants); h.mats.hair.color.setHex(o.hair);
}

export function createPlayer(G) {
  const outfit = { shirt: 0xe53935, pants: 0x263238, skin: 0xc68642, hair: 0x111111 };
  const h = makeHumanoid(outfit, { own: true });
  G.scene.add(h.group);
  const sp = G.world.spawn;
  const p = G.player = {
    x: sp.x, y: 0, z: sp.z, yaw: Math.PI, vx: 0, vz: 0, vy: 0, ex: 0, ez: 0, onGround: true,
    health: 100, maxHealth: 100, stamina: 100, maxStamina: 100, exhausted: false,
    cash: 300, xp: 0, level: 1, outfit, h, mesh: h.group, veh: null, phase: 0, speed: 0, lastHurt: -99,
    seated: false,
  };
  h.group.castShadow = true;
  return p;
}

export function xpForLevel(l) { return Math.round(120 * Math.pow(l, 1.45)); }

export function hurtPlayer(G, amt) {
  const p = G.player; if (p.health <= 0 || amt <= 0) return;
  p.health = Math.max(0, p.health - amt); p.lastHurt = G.clock; G.shake = Math.max(G.shake, Math.min(1, amt / 25));
}

export function updatePlayerOnFoot(G, dt) {
  const p = G.player;
  const mx = input.moveX, my = input.moveY, len = Math.min(1, Math.hypot(mx, my));
  const c = G.cam.yaw, sn = Math.sin(c), cs = Math.cos(c);
  let dx = my * sn - mx * cs, dz = my * cs + mx * sn; const dl = Math.hypot(dx, dz) || 1; dx /= dl; dz /= dl;
  const wantsRun = input.sprint && len > 0.2 && !p.exhausted && p.stamina > 0;
  const top = wantsRun ? 6.9 : 3.5;
  const tx = len > 0.08 ? dx * top * Math.max(0.35, len) : 0, tz = len > 0.08 ? dz * top * Math.max(0.35, len) : 0;
  const k = Math.min(1, dt * (p.onGround ? 11 : 2.5));
  p.vx += (tx - p.vx) * k; p.vz += (tz - p.vz) * k;
  if (wantsRun) p.stamina = Math.max(0, p.stamina - 20 * dt); else p.stamina = Math.min(p.maxStamina, p.stamina + (len > 0.1 ? 9 : 16) * dt);
  if (p.stamina <= 0) p.exhausted = true; if (p.exhausted && p.stamina > 25) p.exhausted = false;
  if (consume('jump') && p.onGround) { p.vy = 7.4; p.onGround = false; p.stamina = Math.max(0, p.stamina - 6); }

  p.ex *= Math.exp(-6 * dt); p.ez *= Math.exp(-6 * dt);
  let nx = p.x + (p.vx + p.ex) * dt, nz = p.z + (p.vz + p.ez) * dt;
  const r = resolveCircle(nx, nz, 0.45); nx = r.x; nz = r.z;
  p.x = clamp(nx, -EXTENT, EXTENT); p.z = clamp(nz, -EXTENT, EXTENT);

  const gy = groundY(p.x, p.z);
  if (!p.onGround) { p.vy -= 22 * dt; p.y += p.vy * dt; if (p.y <= gy) { p.y = gy; p.vy = 0; p.onGround = true; } }
  else { p.y = gy; }

  p.speed = Math.hypot(p.vx, p.vz);
  if (p.speed > 0.4) p.yaw += wrapAngle(Math.atan2(p.vx, p.vz) - p.yaw) * Math.min(1, dt * 13);
  if (G.clock - p.lastHurt > 8 && p.health < p.maxHealth && p.health > 0) p.health = Math.min(p.maxHealth, p.health + 1.5 * dt);
  renderPlayer(G, dt);
}

export function renderPlayer(G, dt) {
  const p = G.player, h = p.h;
  p.mesh.visible = !p.veh || p.seated;
  if (!p.veh) {
    p.mesh.position.set(p.x, p.y, p.z); p.mesh.rotation.y = p.yaw;
    p.phase += p.speed * dt * 2.7;
    const amp = p.onGround ? Math.min(0.95, p.speed * 0.16) : 0.5;
    animateHumanoid(h, p.phase, amp);
    if (!p.onGround) { h.armL.rotation.x = -2.4; h.armR.rotation.x = -2.4; }
  }
}
