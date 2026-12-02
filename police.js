// ---------- Police: wanted level, patrol units, chase, search/evade, busted & wasted ----------
import { N, line, clamp, wrapAngle, DIRS, lanePoint, rand, pick, dist2 } from './config.js';
import { spawnVehicle, removeVehicle, damageVehicle } from './vehicles.js';
import { groundY } from './world.js';

const UNITS = [0, 1, 2, 3, 5, 7];                  // cruisers per star level
const STAR_AT = [0, 8, 28, 52, 76, 96];             // heat needed for each star level

export function initPolice(G) {
  const P = G.police = {
    heat: 0, stars: 0, state: 'none', units: [], timers: [], chaseT: 0, engaged: false, spawnCd: 0, unseenT: 0, bustT: 0, flash: 0, sirenVol: 0, lastReason: '',
    addHeat(amount, reason) {
      if (amount <= 0 || G.player.health <= 0 || G.cutscene) return;
      // witnesses: nearby cop or pedestrian; unseen petty crime counts less
      let w = 0.3;
      for (const u of P.units) if (dist2(u.x, u.z, G.player.x, G.player.z) < 160 * 160) { w = 1; break; }
      if (w < 1) for (const n of G.npcs.list) if (n.active && n.state !== 'down' && dist2(n.x, n.z, G.player.x, G.player.z) < 45 * 45) { w = 0.85; break; }
      P.heat = clamp(P.heat + amount * w, 0, 100); P.lastReason = reason; P.unseenT = 0;
      const s = P.starsFor(P.heat);
      if (s > P.stars) { P.stars = s; G.ui.toast('WANTED ' + '★'.repeat(s) + ' — ' + reason, 'bad'); }
      if (P.state === 'none' && P.stars > 0) { P.state = 'chase'; P.chaseT = 0; P.engaged = false; }
      if (P.state === 'search') P.state = 'chase';
    },
    starsFor(h) { let s = 0; for (let k = 1; k <= 5; k++) if (h >= STAR_AT[k]) s = k; return s; },
    setStars(s, reason) { P.heat = Math.max(P.heat, STAR_AT[s]); P.stars = s; if (P.state === 'none') { P.chaseT = 0; P.engaged = false; } P.state = 'chase'; P.unseenT = 0; P.lastReason = reason || ''; },
    clear(silent) {
      P.heat = 0; P.stars = 0; P.state = 'none'; P.unseenT = 0; P.bustT = 0; P.chaseT = 0; P.engaged = false;
      for (const u of P.units) { u.ai = null; u.pol = null; u.kind = 'parked'; u.driver = null; u.input = { throttle: 0, steer: 0, brake: 1 }; u.sirenOn = false; u.leaving = true; }
      if (!silent) G.ui.toast('Wanted level cleared', 'good');
    },
  };
  P.leaving = [];
  return P;
}

function spawnUnit(G, near) {
  const p = G.player;
  for (let tries = 0; tries < 14; tries++) {
    const i = (Math.random() * (N + 1)) | 0, j = (Math.random() * (N + 1)) | 0, d = pick(DIRS);
    if (i + d[0] < 0 || i + d[0] > N || j + d[1] < 0 || j + d[1] > N) continue;
    const t = rand(0.2, 0.8), [lx, lz] = lanePoint(i, j, d), [nx, nz] = lanePoint(i + d[0], j + d[1], d);
    const x = lx + (nx - lx) * t, z = lz + (nz - lz) * t, dp = dist2(x, z, p.x, p.z);
    if (dp < (near ? 75 : 110) ** 2 || dp > (near ? 170 : 240) ** 2) continue;
    if (G.vehicles.some((v) => dist2(v.x, v.z, x, z) < 64)) continue;
    const v = spawnVehicle(G, 'police', x, z, Math.atan2(d[0], d[1]), 'police');
    v.sirenOn = true; v.mission = false;
    v.pol = { i, j, d, tI: i + d[0], tJ: j + d[1], stuckT: 0, reverseT: 0, bump: 0, rv: rand(0.88, 1.0), lastDist: 0 };
    v.speed = 6; return v;
  }
  return null;
}

function chooseDir(v, tgt) {
  const a = v.pol, opts = [];
  for (const d of DIRS) {
    if (d[0] === -a.d[0] && d[1] === -a.d[1]) continue;
    const ni = a.tI + d[0], nj = a.tJ + d[1]; if (ni < 0 || ni > N || nj < 0 || nj > N) continue;
    const dd = dist2(line(ni), line(nj), tgt.x, tgt.z); opts.push([d, dd + rand(0, 4000)]);
  }
  if (!opts.length) return [-a.d[0], -a.d[1]];
  opts.sort((p, q) => p[1] - q[1]); return opts[0][0];
}

function driveUnit(G, v, dt, tgt, tgtVeh) {
  const a = v.pol, d = v.d, inp = v.input;
  const dx = tgt.x - v.x, dz = tgt.z - v.z, dist = Math.hypot(dx, dz);
  let aimX, aimZ;
  const direct = dist < 38;
  if (direct) { aimX = tgt.x + (tgtVeh ? Math.sin(tgtVeh.yaw) * tgtVeh.speed * 0.4 : 0); aimZ = tgt.z + (tgtVeh ? Math.cos(tgtVeh.yaw) * tgtVeh.speed * 0.4 : 0); a.dir = true; }
  else {
    const [tx, tz] = lanePoint(a.tI, a.tJ, a.d, 0.0);
    if (Math.hypot(tx - v.x, tz - v.z) < 7) { a.i = a.tI; a.j = a.tJ; a.d = chooseDir(v, tgt); a.tI = a.i + a.d[0]; a.tJ = a.j + a.d[1]; }
    // aim at the road centre of the next node, offset a little ahead to cut corners
    const [ax, az] = lanePoint(a.tI, a.tJ, a.d, 0.0); aimX = ax; aimZ = az;
    // keep on current road's centre line while approaching
    if (a.d[0] !== 0) aimZ = line(a.j) + (aimZ - line(a.j)) * 0 ; else aimX = line(a.i);
    a.dir = false;
  }
  const want = Math.atan2(aimX - v.x, aimZ - v.z), err = wrapAngle(want - v.yaw);
  let steer = -clamp(err * 2.2, -1, 1);
  let thr = 1, brake = 0, topSpd = d.max * a.rv * (G.police.stars >= 4 ? 1.05 : 0.9);
  if (Math.abs(err) > 0.7) topSpd *= 0.45;
  if (direct && dist < 12 && tgtVeh) topSpd = Math.max(8, Math.abs(tgtVeh.speed) + 4);
  if (direct && !tgtVeh) topSpd = Math.min(topSpd, 14);
  if (v.speed > topSpd) { thr = 0; brake = clamp((v.speed - topSpd) * 0.2, 0, 1); }
  // stuck handling: back up and re-aim
  if (a.reverseT > 0) {
    a.reverseT -= dt; thr = -1; brake = 0; steer = -steer; if (a.reverseT <= 0) { a.stuckT = 0; }
  } else {
    if (Math.abs(v.speed) < 1.2 && dist > 5) a.stuckT += dt; else a.stuckT = Math.max(0, a.stuckT - dt);
    if (a.stuckT > 1.4) { a.reverseT = 1.3; }
  }
  if (v.health <= 0) { thr = 0; brake = 1; }
  inp.throttle = thr; inp.steer = steer; inp.brake = brake;
}

function respawnPlayer(G, where, penalty, title, sub) {
  const p = G.player, P = G.police;
  if (p.veh) G.exitVehicle();
  const r = where === 'police' ? G.world.respawn.police : G.world.respawn.hospital;
  p.x = r.x; p.z = r.z; p.y = 0; p.vx = p.vz = 0; p.ex = p.ez = 0; p.health = p.maxHealth; p.stamina = p.maxStamina;
  const loss = Math.min(p.cash, penalty); p.cash -= loss;
  P.clear(true); G.cam.yaw = Math.PI; G.camMode = 'foot';
  G.ui.banner(title, sub + (loss ? ` (−$${loss})` : ''), where === 'police' ? '#5f8dff' : '#ff5577');
  G.missions.onPlayerReset(title);
  G.stats.deaths += title === 'WASTED' ? 1 : 0; G.stats.busts += title === 'BUSTED' ? 1 : 0;
}

export function updatePolice(G, dt) {
  const P = G.police, p = G.player;
  P.flash += dt;
  for (let k = P.timers.length - 1; k >= 0; k--) if (G.clock >= P.timers[k].at) { const t = P.timers[k]; P.timers.splice(k, 1); t.fn(); }
  if (p.health <= 0 && !G.respawning) {
    G.respawning = true; G.audio.fail();
    G.ui.banner('WASTED', 'You were taken to Lotus Hospital', '#ff3355');
    P.timers.push({ at: G.clock + 2.2, fn: () => { respawnPlayer(G, 'hospital', 150, 'WASTED', 'Treated at Lotus Hospital'); G.respawning = false; } });
  }
  // despawn units that were released
  for (let k = G.vehicles.length - 1; k >= 0; k--) {
    const v = G.vehicles[k]; if (v.type !== 'police' || v.kind === 'police') continue;
    if (v.driver === 'player') continue;
    if (v.leaving) { v.leaveT = (v.leaveT || 0) + dt; if (v.leaveT > 6 && dist2(v.x, v.z, p.x, p.z) > 45 * 45) removeVehicle(G, v); }
  }
  P.units = G.vehicles.filter((v) => v.kind === 'police' && v.pol);
  // keep released units driving away on the traffic AI
  if (P.stars === 0 && P.state === 'none') { P.sirenVol = 0; return; }

  const tgt = p.veh ? p.veh : p, tgtVeh = p.veh;
  const wantUnits = UNITS[P.stars];
  P.spawnCd -= dt;
  if (P.state !== 'search' && P.units.length < wantUnits && P.spawnCd <= 0 && !G.respawning) { P.spawnCd = P.stars >= 4 ? 2.2 : 4; spawnUnit(G, P.units.length === 0); }

  let nearest = 1e9, closeCount = 0;
  for (const u of P.units) {
    const d2 = dist2(u.x, u.z, p.x, p.z); nearest = Math.min(nearest, d2);
    if (d2 < 110 * 110) closeCount++;
    driveUnit(G, u, dt, tgt, tgtVeh);
    // cars that fall far behind teleport closer ahead of the player (rubber banding)
    if (d2 > 330 * 330) removeVehicle(G, u);
    u.sirenOn = P.state === 'chase';
  }
  P.sirenVol = Math.sqrt(1 / Math.max(1, Math.sqrt(nearest) / 40)) * (P.units.length ? 1 : 0);
  if (P.state === 'search') P.sirenVol *= 0.4;

  // evading: no cop within sight range for a while -> search -> clear
  if (P.state === 'chase') {
    P.chaseT += dt; if (nearest < 75 * 75) P.engaged = true;
    if (!(P.engaged || P.chaseT > 30)) P.unseenT = 0;
    else if (nearest > 75 * 75) P.unseenT += dt; else P.unseenT = Math.max(0, P.unseenT - dt * 2);
    const need = 7 + P.stars * 1.5;
    if (P.unseenT > need) { P.state = 'search'; P.unseenT = 0; G.ui.toast('Lost them — stay out of sight…', 'warn'); }
  } else if (P.state === 'search') {
    if (nearest < 55 * 55) { P.state = 'chase'; P.unseenT = 0; G.ui.toast('Spotted again!', 'bad'); }
    else {
      P.unseenT += dt; P.heat = Math.max(0, P.heat - dt * (3.5 + P.stars * 0.8));
      const s = P.starsFor(P.heat); if (s < P.stars) P.stars = s;
      if (P.stars === 0 || P.heat <= 0.5 || P.unseenT > 28) { P.clear(false); return; }
    }
  }

  // busted: cop touching you while you're slow / on foot
  const slow = !p.veh ? true : Math.abs(p.veh.speed) < 4;
  if (P.state === 'chase' && slow && p.health > 0) {
    let cop = false; for (const u of P.units) if (dist2(u.x, u.z, p.x, p.z) < 8 * 8) { cop = true; break; }
    if (cop) P.bustT += dt; else P.bustT = Math.max(0, P.bustT - dt * 1.5);
    if (P.bustT > 3.2 && !G.respawning) {
      G.respawning = true; G.audio.fail(); G.ui.banner('BUSTED', 'Taken to Kayalpuram Police HQ', '#5f8dff');
      P.timers.push({ at: G.clock + 2.2, fn: () => { respawnPlayer(G, 'police', Math.round(Math.min(p.cash, Math.max(100, p.cash * 0.1))), 'BUSTED', 'Fined and released'); G.respawning = false; } });
    }
  } else P.bustT = Math.max(0, P.bustT - dt * 2);
  G.bustProgress = clamp(P.bustT / 3.2, 0, 1);

  // officers also ram unaware/slow AI traffic out of the way: ignored for simplicity
}
