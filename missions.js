// ---------- Missions: story chain, delivery jobs, driving challenges, exploration, rewards ----------
import * as THREE from 'three';
import { N, line, PITCH, rand, pick, dist2, randi, clamp } from './config.js';
import { createMarker } from './world.js';
import { xpForLevel } from './player.js';
import { spawnVehicle } from './vehicles.js';

// Step kinds:  goto {x,z,r,veh:'any'|'foot'|'must', text, onEnter}   wait_clear {text}   (more are easy to add)
const STORY = [
  {
    id: 's1', title: 'Welcome to Kayalpuram', desc: 'Get a fresh look at the boutique.', reward: { cash: 200, xp: 60 },
    steps: (G) => [
      { kind: 'goto', place: 'boutique', r: 5, veh: 'foot', text: 'Walk to Kasavu Boutique (gold marker)', onDone: () => G.ui.toast('Tip: press E at the shop marker to change your outfit', 'info') },
      { kind: 'custom', text: 'Change your outfit at the boutique', flag: 'outfit' },
    ],
  },
  {
    id: 's2', title: 'Wheels', desc: 'Find a ride and head to the Spice Market.', reward: { cash: 250, xp: 80 },
    steps: (G) => [
      { kind: 'goto', place: 'spice', r: 7, veh: 'must', text: 'Drive to the Spice Market in any vehicle' },
    ],
  },
  {
    id: 's3', title: 'Package for the Padre', desc: 'Deliver spices to the Heritage Church before they spoil.', reward: { cash: 450, xp: 140 }, time: 170,
    steps: (G) => [
      { kind: 'goto', place: 'spice', r: 6, veh: 'any', text: 'Pick up the spice crate at the Market', onDone: () => G.ui.toast('Crate collected — to the church!', 'good') },
      { kind: 'goto', place: 'church', r: 8, veh: 'any', text: 'Deliver the crate to Heritage Church' },
    ],
  },
  {
    id: 's4', title: 'Lighthouse Run', desc: 'Race through the checkpoints out to the lighthouse.', reward: { cash: 600, xp: 200 }, time: 150, vehicle: 'sedan',
    steps: (G) => [
      { kind: 'goto', place: 'garage', r: 7, veh: 'any', text: 'Meet your contact at Onam Garage' },
      { kind: 'goto', place: 'fishnet', r: 9, veh: 'must', text: 'Drive to the Chinese Fishing Nets' },
      { kind: 'goto', place: 'lighthouse', r: 9, veh: 'must', text: 'Race on to the Lighthouse' },
    ],
  },
  {
    id: 's5', title: 'Lose the Law', desc: 'Pull a stunt, attract police attention, then escape.', reward: { cash: 1200, xp: 400 },
    steps: (G) => [
      { kind: 'goto', place: 'park', r: 8, veh: 'must', text: 'Drive to Central Park', onDone: () => { G.police.setStars(3, 'Mission'); G.ui.toast('Cops spotted you! Lose them!', 'bad'); } },
      { kind: 'wait_clear', text: 'Lose the police (break line of sight and stay hidden)' },
      { kind: 'goto', place: 'chaya', r: 8, veh: 'any', text: 'Return to Chaya Kada for your reward' },
    ],
  },
];

const DELIVERY_PLACES = ['church', 'temple', 'hospital', 'boutique', 'garage', 'chaya', 'park', 'lighthouse', 'fishnet', 'police'];

export function initMissions(G) {
  const M = G.missions = {
    storyIdx: 0, active: null, step: 0, timer: 0, marker: null, completed: 0, flags: {}, cpMarkers: [],
    hudText: '', menu: null, cooldown: 0, discovered: {}, tokenCount: 0,
    byPlace(id) { return G.world.places[id]; },

    available() {
      const list = [];
      if (M.storyIdx < STORY.length) list.push({ type: 'story', id: STORY[M.storyIdx].id, title: STORY[M.storyIdx].title, desc: STORY[M.storyIdx].desc, reward: STORY[M.storyIdx].reward, def: STORY[M.storyIdx] });
      return list;
    },
    hubMenu(hubId) {
      const items = [];
      if (hubId === 'chaya') {
        if (M.storyIdx < STORY.length) { const s = STORY[M.storyIdx]; items.push({ type: 'story', title: `Story ${M.storyIdx + 1}/${STORY.length}: ${s.title}`, desc: s.desc, reward: s.reward, def: s }); }
        else items.push({ type: 'info', title: 'Story complete!', desc: 'You are now a Kayalpuram legend. Try the jobs at the Spice Market and Onam Garage.', reward: null });
      }
      if (hubId === 'spice') for (let k = 0; k < 3; k++) items.push(M.makeDelivery(k));
      if (hubId === 'garage') { items.push(M.makeRace('sprint')); items.push(M.makeRace('circuit')); items.push(M.makeRace('bridge')); }
      return items;
    },
    makeDelivery(k) {
      const from = G.world.places.spice, ids = DELIVERY_PLACES.filter((x) => G.world.places[x]);
      const dest = G.world.places[ids[(M.deliverySeed + k * 3) % ids.length]];
      const d = Math.hypot(dest.x - from.x, dest.z - from.z), time = Math.round(25 + d / 7.5), pay = Math.round(80 + d * 0.9);
      const heavy = k === 2;
      return {
        type: 'delivery', title: `${heavy ? 'Heavy ' : ''}Delivery → ${dest.name}`, desc: `${Math.round(d)} m away · ${time}s limit${heavy ? ' · cargo truck provided' : ''}`,
        reward: { cash: pay * (heavy ? 2 : 1), xp: Math.round(30 + d / 12) },
        def: { id: 'd' + k, title: `Delivery to ${dest.name}`, time, reward: { cash: pay * (heavy ? 2 : 1), xp: Math.round(30 + d / 12) }, vehicle: heavy ? 'truck' : null, side: true,
          steps: () => [{ kind: 'goto', place: dest.id, r: 8, veh: 'any', text: `Deliver the goods to ${dest.name}` }] },
      };
    },
    makeRace(kind) {
      const garage = G.world.places.garage, n = kind === 'sprint' ? 4 : kind === 'circuit' ? 7 : 5;
      const pts = [];
      if (kind === 'bridge') {
        const zA = line(3), zB = line(4);
        const cols = [1, 3, 5, 7, 4].slice(0, n);
        cols.forEach((c, idx) => pts.push([line(c), idx % 2 ? zB + 14 : zA - 14]));
      } else {
        let ci = Math.round(garage.x / PITCH + N / 2), cj = Math.round(garage.z / PITCH + N / 2);
        for (let k = 0; k < n; k++) {
          let ni, nj, tries = 0;
          do { ni = clamp(ci + randi(-3, 3), 0, N); nj = clamp(cj + randi(-3, 3), 0, N); tries++; } while ((ni === ci && nj === cj) && tries < 10);
          ci = ni; cj = nj; pts.push([line(ci), line(cj)]);
        }
      }
      let len = 0, px = garage.x, pz = garage.z; for (const [x, z] of pts) { len += Math.hypot(x - px, z - pz); px = x; pz = z; }
      const time = Math.round(len / (kind === 'bridge' ? 11 : 12) + 14), pay = Math.round(150 + len * 0.45);
      const titles = { sprint: 'Downtown Sprint', circuit: 'Kayalpuram Circuit', bridge: 'Bridge Dash' };
      return {
        type: 'race', title: titles[kind], desc: `${n} checkpoints · ${time}s · drive a vehicle`, reward: { cash: pay, xp: Math.round(50 + len / 14) },
        def: { id: 'r' + kind, title: titles[kind], time, reward: { cash: pay, xp: Math.round(50 + len / 14) }, vehicle: 'sedan', side: true, race: true,
          steps: () => pts.map(([x, z], idx) => ({ kind: 'goto', x, z, r: 11, veh: 'must', text: `Checkpoint ${idx + 1}/${n}`, cp: true })) },
      };
    },

    start(def) {
      if (M.active) M.fail('Another job is active', true);
      G.ui.closeMenu();
      M.active = def; M.step = 0; M.steps = def.steps(G); M.timer = def.time || 0; M.startCash = G.player.cash; M.failed = false;
      if (def.vehicle) {
        const place = G.world.places[def.id === 's4' ? 'garage' : 'spice'] || G.player;
        const hub = def.side ? (def.race ? G.world.places.garage : G.world.places.spice) : G.world.places.chaya;
        const pv = G.player.veh;
        if (!pv || pv.type !== def.vehicle) {
          const hx = (def.race ? G.world.places.garage.x : G.world.places.spice.x) - 14, hz = (def.race ? G.world.places.garage.z : G.world.places.spice.z) + 2;
          const near = def.id === 's4' ? { x: G.world.places.chaya.x - 14, z: G.world.places.chaya.z + 8 } : { x: hx, z: hz };
          const v = spawnVehicle(G, def.vehicle, near.x, near.z, 0, 'parked'); v.mission = true; M.vehicle = v;
          G.ui.toast(`A ${v.d.name} is waiting for you nearby`, 'info');
        }
      }
      M.placeMarker(); G.ui.banner(def.side ? 'JOB STARTED' : 'MISSION', def.title, '#ffd24a');
      G.audio.chime(); M.checkInstant();
    },
    cur() { return M.active ? M.steps[M.step] : null; },
    target() {
      const s = M.cur(); if (!s) return null;
      if (s.place) { const p = G.world.places[s.place]; return { x: p.x, z: p.z }; }
      if (s.x !== undefined) return { x: s.x, z: s.z };
      return null;
    },
    placeMarker() {
      if (!M.marker) { M.marker = createMarker(0xffe14a, 3, 26); G.scene.add(M.marker); }
      if (!M.cp2) { M.cp2 = createMarker(0x66ddff, 2, 16); G.scene.add(M.cp2); }
      const t = M.target(), s = M.cur();
      M.marker.visible = !!t;
      if (t) M.marker.position.set(t.x, 0, t.z);
      // preview next checkpoint for races
      const nx = M.steps && M.steps[M.step + 1], tn = nx && (nx.x !== undefined ? { x: nx.x, z: nx.z } : nx.place ? G.world.places[nx.place] : null);
      M.cp2.visible = !!(tn && s && s.cp); if (M.cp2.visible) M.cp2.position.set(tn.x, 0, tn.z);
    },
    checkInstant() {
      const s = M.cur(); if (s && s.kind === 'custom' && M.flags[s.flag]) M.advance();
    },
    advance() {
      const s = M.cur(); if (s && s.onDone) s.onDone();
      M.step++; G.audio.pickup();
      if (M.step >= M.steps.length) return M.complete();
      M.placeMarker(); const n = M.cur(); if (n) G.ui.toast(n.text, 'info');
    },
    complete() {
      const def = M.active, r = def.reward || { cash: 0, xp: 0 };
      let bonus = 0; if (def.time && M.timer > 0) bonus = Math.round(M.timer * 1.5);
      G.player.cash += r.cash + bonus; M.addXp(r.xp);
      G.ui.banner('MISSION PASSED', `${def.title}  +$${r.cash + bonus}  +${r.xp} XP` + (bonus ? `  (time bonus $${bonus})` : ''), '#44ff99');
      G.audio.chime(); M.completed++; G.stats.missions++;
      if (!def.side) M.storyIdx++;
      M.clearActive();
    },
    fail(why, silent) {
      if (!M.active) return;
      if (!silent) { G.ui.banner('MISSION FAILED', why, '#ff4455'); G.audio.fail(); }
      M.clearActive();
    },
    clearActive() { M.active = null; M.steps = null; M.timer = 0; if (M.marker) M.marker.visible = false; if (M.cp2) M.cp2.visible = false; M.vehicle = null; },
    onPlayerReset(why) { if (M.active) M.fail(why === 'WASTED' ? 'You were wasted' : 'You were busted'); },
    addXp(x) {
      const p = G.player; p.xp += x;
      while (p.xp >= xpForLevel(p.level)) {
        p.xp -= xpForLevel(p.level); p.level++; p.maxHealth = 100 + (p.level - 1) * 10; p.health = p.maxHealth; p.maxStamina = 100 + (p.level - 1) * 8;
        G.ui.banner('LEVEL UP', 'Level ' + p.level + ' — max health & stamina increased', '#ffd24a'); G.audio.chime();
      }
    },
    onFlag(f) { M.flags[f] = true; M.checkInstant(); },
    onOutfitChanged() { M.onFlag('outfit'); },
    deliverySeed: 0,

    update(dt) {
      const p = G.player;
      M.cooldown -= dt;
      // collectibles & landmarks
      for (const t of G.world.tokens) {
        if (t.taken) continue;
        if (dist2(t.x, t.z, p.x, p.z) < 2.6 * 2.6 && Math.abs(p.y + 1 - t.y) < 4) {
          t.taken = true; M.tokenCount++; const c = 25; p.cash += c; M.addXp(10); G.audio.pickup(); G.stats.tokens++;
          G.ui.toast(`Kerala Coin ${M.tokenCount}/${G.world.tokens.length}  +$${c}`, 'good');
          if (M.tokenCount === G.world.tokens.length) { p.cash += 1000; M.addXp(300); G.ui.banner('ALL COINS FOUND', '+$1000 bonus', '#ffd24a'); }
        }
      }
      for (const L of G.world.landmarks) {
        if (M.discovered[L.id]) continue;
        if (dist2(L.x, L.z, p.x, p.z) < L.r * L.r) {
          M.discovered[L.id] = true; p.cash += 150; M.addXp(50); G.audio.chime();
          const total = G.world.landmarks.length, found = Object.keys(M.discovered).length;
          G.ui.banner('DISCOVERED', `${L.name}  (${found}/${total})  +$150`, '#66ddff');
          if (found === total) { p.cash += 1000; M.addXp(300); G.ui.toast('All landmarks discovered! +$1000', 'good'); }
        }
      }
      if (!M.active) { if (M.marker) M.marker.visible = false; return; }
      const def = M.active, s = M.cur();
      if (def.time) {
        M.timer -= dt; if (M.timer <= 0) return M.fail('Time ran out');
      }
      // vehicle-lost fail: story vehicle wrecked while required
      if (M.marker && M.marker.visible) {
        const pulse = 1 + Math.sin(G.clock * 4) * 0.06; M.marker.userData.ring.scale.set(pulse, pulse, 1); M.marker.userData.pillar.rotation.y += dt;
      }
      if (!s) return;
      const t = M.target();
      if (s.kind === 'goto' && t) {
        const inVeh = !!p.veh, ok = s.veh === 'must' ? inVeh : s.veh === 'foot' ? !inVeh : true;
        const px = inVeh ? p.veh.x : p.x, pz = inVeh ? p.veh.z : p.z;
        if (dist2(px, pz, t.x, t.z) < s.r * s.r) {
          if (ok) M.advance(); else if (G.clock - (M.hintT || 0) > 4) { M.hintT = G.clock; G.ui.toast(s.veh === 'must' ? 'You need to be in a vehicle' : 'Get out of the vehicle', 'warn'); }
        }
      } else if (s.kind === 'wait_clear') {
        if (G.police.stars === 0) M.advance();
      }
    },
    objectiveText() {
      const s = M.cur(); if (!M.active || !s) return null;
      const t = M.target(), p = G.player, px = p.veh ? p.veh.x : p.x, pz = p.veh ? p.veh.z : p.z;
      return { title: M.active.title, text: s.text, dist: t ? Math.hypot(t.x - px, t.z - pz) : null, timer: M.active.time ? M.timer : null, side: !!M.active.side };
    },
    save() { return { storyIdx: M.storyIdx, flags: M.flags, discovered: M.discovered, tokens: G.world.tokens.filter((t) => t.taken).map((t) => t.id), completed: M.completed }; },
    load(o) {
      if (!o) return; M.storyIdx = o.storyIdx || 0; M.flags = o.flags || {}; M.discovered = o.discovered || {}; M.completed = o.completed || 0;
      const taken = new Set(o.tokens || []); M.tokenCount = 0; for (const t of G.world.tokens) { t.taken = taken.has(t.id); if (t.taken) M.tokenCount++; }
    },
  };
  M.deliverySeed = randi(0, 20);
  return M;
}
export const STORY_COUNT = STORY.length;
