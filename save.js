// ---------- Save / load (localStorage) ----------
import { spawnVehicle, enterVehicle } from './vehicles.js';
import { setOutfit } from './player.js';

const KEY = 'gta-kerala-save-v1', SKEY = 'gta-kerala-settings-v1';

export function hasSave() { try { return !!localStorage.getItem(KEY); } catch (e) { return false; } }

export function loadSettings(defaults) {
  try { const s = JSON.parse(localStorage.getItem(SKEY) || 'null'); return Object.assign({}, defaults, s || {}); } catch (e) { return { ...defaults }; }
}
export function saveSettings(s) { try { localStorage.setItem(SKEY, JSON.stringify(s)); } catch (e) { /* ignore */ } }

export function saveGame(G) {
  const p = G.player, v = p.veh;
  const data = {
    v: 1, t: Date.now(),
    player: { x: p.x, z: p.z, yaw: p.yaw, health: p.health, cash: p.cash, xp: p.xp, level: p.level, outfit: p.outfit },
    vehicle: v ? { type: v.type, x: v.x, z: v.z, yaw: v.yaw, health: v.health, color: v.parts.baseColor } : null,
    env: G.env.get(), missions: G.missions.save(), stats: G.stats, clock: G.clock,
  };
  try { localStorage.setItem(KEY, JSON.stringify(data)); return true; } catch (e) { return false; }
}

export function loadGame(G) {
  let d; try { d = JSON.parse(localStorage.getItem(KEY) || 'null'); } catch (e) { d = null; }
  if (!d) return false;
  const p = G.player;
  if (p.veh) G.exitVehicle();
  Object.assign(p, { x: d.player.x, z: d.player.z, yaw: d.player.yaw, cash: d.player.cash, xp: d.player.xp, level: d.player.level, vx: 0, vz: 0, ex: 0, ez: 0, y: 0 });
  p.maxHealth = 100 + (p.level - 1) * 10; p.maxStamina = 100 + (p.level - 1) * 8; p.health = Math.max(20, d.player.health); p.stamina = p.maxStamina;
  Object.assign(p.outfit, d.player.outfit); setOutfit(p.h, p.outfit);
  G.police.clear(true); G.missions.clearActive(); G.missions.load(d.missions); G.env.set(d.env);
  Object.assign(G.stats, d.stats || {}); G.clock = d.clock || G.clock;
  if (d.vehicle) {
    const v = spawnVehicle(G, d.vehicle.type, d.vehicle.x, d.vehicle.z, d.vehicle.yaw, 'parked', d.vehicle.color);
    v.health = d.vehicle.health; p.x = v.x; p.z = v.z; enterVehicle(G, v);
  }
  G.cam.yaw = d.player.yaw; G.camMode = p.veh ? 'veh' : 'foot';
  return true;
}
