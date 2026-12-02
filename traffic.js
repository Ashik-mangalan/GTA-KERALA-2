// ---------- Traffic signals + AI traffic (left-hand driving, follows lanes, obeys lights) ----------
import { N, ROAD, PITCH, HALF, WATER_ROW, line, clamp, wrapAngle, nearestIdx, DIRS, leftOf, lanePoint, rand, pick, dist2 } from './config.js';
import { spawnVehicle, removeVehicle } from './vehicles.js';

// ===== Signals =====
// Cycle (s): 0-9 axis X green | 9-11 X yellow | 11-13 all red | 13-22 axis Z green | 22-24 Z yellow | 24-26 all red
const CYCLE = 26;
export function signalState(i, j, axis, t) {
  const c = (t + ((i * 7 + j * 3) % 13)) % CYCLE;
  if (axis === 'x') return c < 9 ? 'green' : c < 11 ? 'yellow' : 'red';
  return c >= 13 && c < 22 ? 'green' : c >= 22 && c < 24 ? 'yellow' : 'red';
}
const COL = { green: 0x22dd44, yellow: 0xffc400, red: 0xff2222 };
const DARK = 0x222222;
export function updateSignals(G) {
  const sg = G.world.signals, t = G.clock; let k = 0; const tmp = G._tmpColor || (G._tmpColor = new G.THREE.Color());
  for (let i = 0; i <= N; i++) for (let j = 0; j <= N; j++) {
    const sx = signalState(i, j, 'x', t), sz = signalState(i, j, 'z', t);
    sg.mesh.setColorAt(k++, tmp.setHex(COL[sx])); sg.mesh.setColorAt(k++, tmp.setHex(COL[sz]));
  }
  sg.mesh.instanceColor.needsUpdate = true;
}

// ===== Traffic AI =====
const CIVIL = ['hatch', 'hatch', 'sedan', 'sedan', 'taxi', 'auto', 'auto', 'bike', 'bus', 'truck'];
function inGrid(i, j) { return i >= 0 && i <= N && j >= 0 && j <= N; }
// an edge exists unless it crosses the river between rows WATER_ROW and WATER_ROW+1 off a bridge (bridges are every column, so all vertical edges exist)
function edgeOk(i, j, d) { return inGrid(i + d[0], j + d[1]); }
const dirKey = (d) => (d[0] === 1 ? 0 : d[0] === -1 ? 1 : d[1] === 1 ? 2 : 3);

export function initTraffic(G) {
  G.traffic = { list: [], spawnCd: 0, target: 0 };
}

function chooseNext(a) {
  const opts = [];
  for (const d of DIRS) {
    if (d[0] === -a.d[0] && d[1] === -a.d[1]) continue;
    if (edgeOk(a.i, a.j, d)) opts.push(d);
  }
  if (!opts.length) return [-a.d[0], -a.d[1]];
  // prefer straight
  const straight = opts.find((d) => d[0] === a.d[0] && d[1] === a.d[1]);
  if (straight && Math.random() < 0.55) return straight;
  return pick(opts);
}

export function spawnTrafficCar(G, key) {
  const p = G.player;
  for (let tries = 0; tries < 12; tries++) {
    const i = (Math.random() * (N + 1)) | 0, j = (Math.random() * (N + 1)) | 0, d = pick(DIRS);
    if (!edgeOk(i, j, d)) continue;
    const t = rand(0.15, 0.85), [lx, lz] = lanePoint(i, j, d), [nx, nz] = lanePoint(i + d[0], j + d[1], d);
    const x = lx + (nx - lx) * t, z = lz + (nz - lz) * t;
    const dp = dist2(x, z, p.x, p.z);
    if (dp < 90 * 90 || dp > 330 * 330) continue;
    if (G.vehicles.some((v) => dist2(v.x, v.z, x, z) < 100)) continue;
    // not on bridge crest / water
    const type = key || pick(CIVIL);
    const v = spawnVehicle(G, type, x, z, Math.atan2(d[0], d[1]), 'traffic');
    v.ai = { i, j, d, dnext: null, targetI: i + d[0], targetJ: j + d[1], cruise: (v.d.max * rand(0.38, 0.55)) / (v.d.heavy ? 1.1 : 1), stopT: 0, stuck: 0 };
    v.ai.dnext = chooseNext({ i: v.ai.targetI, j: v.ai.targetJ, d });
    v.speed = v.ai.cruise * 0.6; G.traffic.list.push(v);
    return v;
  }
  return null;
}

function aiDrive(G, v, dt) {
  const a = v.ai, d = v.d;
  if (v.panic > 0) { v.panic -= dt; }
  const [tx, tz] = lanePoint(a.targetI, a.targetJ, a.d);
  const sn = Math.sin(v.yaw), cs = Math.cos(v.yaw);
  // pure pursuit with look-ahead along current lane
  const ahead = clamp(v.speed * 0.5, 4, 14);
  let aimX = tx, aimZ = tz;
  const distT = Math.hypot(tx - v.x, tz - v.z);
  if (distT > ahead) {
    const f = ahead / distT;
    aimX = v.x + (tx - v.x) * f; aimZ = v.z + (tz - v.z) * f;
    // blend toward the lane centre line to correct lateral drift
    if (a.d[0] !== 0) aimZ += (tz - v.z) * 0.6; else aimX += (tx - v.x) * 0.6;
  }
  let want = Math.atan2(aimX - v.x, aimZ - v.z), err = wrapAngle(want - v.yaw);
  if (distT < 3.0 && a.dnext) {
    // arrived: pick next segment
    a.i = a.targetI; a.j = a.targetJ; a.d = a.dnext; a.targetI = a.i + a.d[0]; a.targetJ = a.j + a.d[1];
    a.dnext = chooseNext({ i: a.targetI, j: a.targetJ, d: a.d });
    if (!inGrid(a.targetI, a.targetJ)) { a.d = [-a.d[0], -a.d[1]]; a.targetI = a.i + a.d[0]; a.targetJ = a.j + a.d[1]; }
  }
  // After a corner, the lane target changes; err handles turning.
  v.input.steer = -clamp(err * 2.0, -1, 1);   // vehicles use steerL = -steer, so +yaw error -> negative input

  // speed control
  let target = a.cruise * (v.d.heavy ? 0.9 : 1);
  if (Math.abs(err) > 0.5) target *= 0.5;
  const dToInter = Math.hypot(line(a.targetI) - v.x, line(a.targetJ) - v.z);
  // intersection control
  if (dToInter < 26 && dToInter > ROAD / 2 + 1) {
    const axis = a.d[0] !== 0 ? 'x' : 'z', st = signalState(a.targetI, a.targetJ, axis, G.clock);
    const stopDist = dToInter - ROAD / 2 - 2.5, brakeDist = (v.speed * v.speed) / (2 * 7) + 3;
    if (st === 'red' || (st === 'yellow' && stopDist > 3 && stopDist < brakeDist + 4)) {
      target = stopDist < 1.2 ? 0 : Math.min(target, Math.sqrt(Math.max(0, 2 * 5 * (stopDist - 0.5))));
    }
  }
  // obstacle ahead (vehicles, player on foot, pedestrians)
  let gap = 999;
  const fx = sn, fz = cs;
  for (const o of G.vehicles) {
    if (o === v || !o.near) continue;
    const dx = o.x - v.x, dz = o.z - v.z, f = dx * fx + dz * fz;
    if (f < 0.5 || f > 40) continue;
    const l = Math.abs(dx * fz - dz * fx);
    const parked = o.kind === 'parked' && Math.abs(o.speed) < 0.5;
    if (l > (o.d.w + v.d.w) / 2 + (parked ? -0.3 : 0.6)) continue;
    gap = Math.min(gap, f - (o.d.len + v.d.len) / 2);
  }
  const pl = G.player;
  if (!pl.veh) {
    const dx = pl.x - v.x, dz = pl.z - v.z, f = dx * fx + dz * fz, l = Math.abs(dx * fz - dz * fx);
    if (f > 0.5 && f < 28 && l < v.d.w / 2 + 1.0) gap = Math.min(gap, f - v.d.len / 2 - 0.8);
  }
  for (const n of G.npcs.list) {
    if (!n.active || n.hidden) continue;
    const dx = n.x - v.x, dz = n.z - v.z, f = dx * fx + dz * fz;
    if (f < 0.5 || f > 22) continue; const l = Math.abs(dx * fz - dz * fx);
    if (l < v.d.w / 2 + 0.8) gap = Math.min(gap, f - v.d.len / 2 - 0.8);
  }
  if (gap < 999) {
    const safe = Math.max(0, (gap - 2.2)) * 0.9;
    target = Math.min(target, Math.sqrt(Math.max(0, 2 * 7 * safe)), safe * 2.4);
  }
  if (v.panic > 0) target = Math.max(target, a.cruise * 1.2);
  if (v.health <= 0) target = 0;
  const diff = target - v.speed;
  v.input.throttle = clamp(diff * 0.8, -1, 1) * (diff > 0 ? 1 : 0.0);
  v.input.brake = diff < -0.8 ? clamp(-diff * 0.25, 0, 1) : 0;
  if (target === 0 && v.speed < 0.6) { v.input.brake = 1; }
  // unstick
  if (v.speed < 0.4 && target > 2 && gap > 6) a.stuck += dt; else a.stuck = 0;
  if (a.stuck > 8) { v.x += Math.sin(v.yaw) * -2; a.stuck = 0; v.ex += -Math.sin(v.yaw) * 2; }
  if (a.stuck > 14) a.dead = true;
}

export function updateTraffic(G, dt) {
  const T = G.traffic, p = G.player, targets = [10, 20, 32];
  T.target = targets[G.settings.pop] * (G.world.ready ? 1 : 0);
  T.spawnCd -= dt;
  const drivers = T.list.filter((v) => v.driver === 'ai');
  if (T.spawnCd <= 0 && drivers.length < T.target) { T.spawnCd = 0.25; spawnTrafficCar(G); }
  for (let k = T.list.length - 1; k >= 0; k--) {
    const v = T.list[k];
    if (v.driver !== 'ai' && v.driver !== null && v.driver !== 'player') continue;
    if (v.driver === 'player' || !v.ai) { T.list.splice(k, 1); continue; }  // carjacked → no longer AI
    const d2 = dist2(v.x, v.z, p.x, p.z);
    if (v.near) aiDrive(G, v, dt);
    if (d2 > 380 * 380 || v.ai.dead || (v.health <= 0 && v.deadT > 25 && d2 > 70 * 70)) { removeVehicle(G, v); T.list.splice(k, 1); }
  }
}
