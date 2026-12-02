// ---------- GTA Kerala: entry point, game loop, interaction ----------
import * as THREE from 'three';
import { N, ROAD, PITCH, line, DIRS, leftOf, lerp, rand, pick, randi, dist2, IS_MOBILE, DEFAULT_SETTINGS } from './config.js';
import { buildWorld, groundY } from './world.js';
import { createEnv } from './env.js';
import { initInput, pollInput, consume, input, resetSprint } from './input.js';
import { audio } from './audio.js';
import { createPlayer, updatePlayerOnFoot, renderPlayer } from './player.js';
import { initVehicles, updateVehicles, spawnVehicle, enterVehicle, exitVehicle, repairVehicle, TYPES } from './vehicles.js';
import { initTraffic, updateTraffic, updateSignals } from './traffic.js';
import { initNpcs, updateNpcs } from './npcs.js';
import { initPolice, updatePolice } from './police.js';
import { initMissions, STORY_COUNT } from './missions.js';
import { initCamera, updateCamera } from './camera.js';
import { createUI } from './ui.js';
import { saveGame, loadGame, hasSave, loadSettings, saveSettings } from './save.js';

const $ = (id) => document.getElementById(id);
const G = (window.G = { THREE, clock: 0, running: false, paused: false, prompt: '', stats: { peds: 0, deaths: 0, busts: 0, missions: 0, tokens: 0 }, storyCount: STORY_COUNT });

function boot() {
  const canvas = $('game');
  G.settings = loadSettings(DEFAULT_SETTINGS);
  G.saveSettings = () => saveSettings(G.settings);
  const renderer = G.renderer = new THREE.WebGLRenderer({ canvas, antialias: !IS_MOBILE, powerPreference: 'high-performance' });
  G.dpr = Math.min(window.devicePixelRatio || 1, IS_MOBILE ? 1.5 : 2);
  renderer.setPixelRatio(G.dpr);
  renderer.shadowMap.enabled = true; renderer.shadowMap.type = THREE.PCFSoftShadowMap;
  G.scene = new THREE.Scene();
  G.camera = new THREE.PerspectiveCamera(62, 1, 0.3, 2400);
  const resize = () => { renderer.setSize(window.innerWidth, window.innerHeight, false); G.camera.aspect = window.innerWidth / window.innerHeight; G.camera.updateProjectionMatrix(); };
  window.addEventListener('resize', resize); window.addEventListener('orientationchange', () => setTimeout(resize, 200)); resize();
  if (IS_MOBILE) document.body.classList.add('touchmode');
  window.addEventListener('touchstart', () => document.body.classList.add('touchmode'), { once: true, passive: true });

  G.audio = audio;
  initInput(canvas);
  G.world = buildWorld(G);
  createPlayer(G);
  G.env = createEnv(G);
  G.applyShadows = () => G.env.setShadows(G.settings.shadows);
  G.applyShadows();
  initCamera(G); initVehicles(G); initTraffic(G); initNpcs(G); initPolice(G); initMissions(G);
  createUI(G); G.ui.drawLayer();
  G.exitVehicle = () => exitVehicle(G); G.resetSprint = resetSprint;
  G.save = (quiet) => saveGame(G); G.load = () => { if (loadGame(G)) { G.ui.toast('Game loaded', 'good'); updateCamera(G, 0.016, true); } else G.ui.toast('No saved game found', 'warn'); };
  G.toTitle = () => { try { sessionStorage.removeItem('gk-auto'); } catch (e) { /* ignore */ } location.reload(); };
  populateParked();
  G.world.ready = true;
  updateCamera(G, 0.016, true);
  G.env.hour = 9.0;

  // title screen
  $('loadMsg').classList.add('hidden'); $('titleBtns').classList.remove('hidden');
  $('btnContinue').style.display = hasSave() ? '' : 'none';
  $('btnNew').addEventListener('click', () => { if (hasSave()) { try { localStorage.removeItem('gta-kerala-save-v1'); } catch (e) { /* ignore */ } } startGame(false); });
  $('btnContinue').addEventListener('click', () => startGame(true));
  let auto = null; try { auto = sessionStorage.getItem('gk-auto'); } catch (e) { /* ignore */ }
  setTimeout(() => $('title').classList.add('t-ready'), 10);

  document.addEventListener('visibilitychange', () => { if (document.hidden && G.running) { saveGame(G); if (!G.ui.isOpen()) G.ui.openPause(); } });
  window.addEventListener('beforeunload', () => { if (G.running) saveGame(G); });
  window.addEventListener('error', (e) => { if (G.ui && G.running) G.ui.toast('Error: ' + e.message, 'bad'); });
  requestAnimationFrame(frame);
}

function startGame(cont) {
  audio.init(); audio.resume(); audio.setVolume(G.settings.volume);
  $('title').classList.add('hidden'); $('hud').classList.remove('hidden');
  if (IS_MOBILE) { $('touch').classList.remove('hidden'); try { document.documentElement.requestFullscreen && document.documentElement.requestFullscreen().catch(() => {}); screen.orientation && screen.orientation.lock && screen.orientation.lock('landscape').catch(() => {}); } catch (e) { /* ignore */ } }
  else $('touch').classList.remove('hidden');
  G.running = true; G.last = performance.now();
  if (cont && hasSave()) { if (loadGame(G)) G.ui.toast('Welcome back!', 'good'); }
  else {
    G.ui.toast('Welcome to Kayalpuram! Walk into the gold pillar at Chaya Kada to start.', 'info');
    G.ui.toast(IS_MOBILE ? 'Joystick to move · drag to look · E to enter cars' : 'WASD move · Shift run · E interact · mouse drag to look', 'info');
  }
  updateCamera(G, 0.016, true);
}

// parked cars along kerbs + a few starter vehicles next to the spawn point
function populateParked() {
  const types = ['hatch', 'hatch', 'sedan', 'sedan', 'taxi', 'auto', 'auto', 'bike', 'bike', 'bus', 'truck', 'hatch'];
  let placed = 0, tries = 0;
  while (placed < 44 && tries++ < 400) {
    const i = randi(0, N), j = randi(0, N), d = pick(DIRS);
    if (i + d[0] < 0 || i + d[0] > N || j + d[1] < 0 || j + d[1] > N) continue;
    if (d[1] !== 0 && (Math.min(j, j + d[1]) === 3)) continue;           // river span
    const t = rand(0.28, 0.72), l = leftOf(d), off = 6.6;
    const x = line(i) + (line(i + d[0]) - line(i)) * t + l[0] * off, z = line(j) + (line(j + d[1]) - line(j)) * t + l[1] * off;
    if (G.vehicles.some((v) => dist2(v.x, v.z, x, z) < 120)) continue;
    const type = pick(types);
    const v = spawnVehicle(G, type, x, z, Math.atan2(d[0], d[1]), 'parked'); v.near = true; placed++;
  }
  const sp = G.world.spawn, roadZ = line(5) - 6.4;
  spawnVehicle(G, 'hatch', sp.x + 14, roadZ, Math.PI / 2, 'parked', 0xc62828);
  spawnVehicle(G, 'bike', sp.x - 12, roadZ, Math.PI / 2, 'parked', 0x1565c0);
  spawnVehicle(G, 'sedan', sp.x + 30, roadZ, Math.PI / 2, 'parked', 0xf9a825);
}

// ===== interaction =====
function nearestMarker(p) {
  let best = null, bd = 4.6 * 4.6;
  for (const m of G.world.markers) {
    const d2 = dist2(m.x, m.z, p.x, p.z); if (d2 < bd) { bd = d2; best = m; }
  }
  return best;
}
let repairT = 0;
function interact(dt) {
  const p = G.player; let prompt = '';
  const act = consume('act');
  if (p.health <= 0) { G.prompt = ''; return; }
  if (p.veh) {
    // drive-in repair at the garage
    const gar = G.world.places.garage, v = p.veh;
    const inBay = dist2(v.x, v.z, gar.x - 9, gar.z) < 7 * 7;
    if (inBay && v.health < 100) {
      prompt = Math.abs(v.speed) < 1.5 ? 'Repairing…' : 'Stop here to repair ($' + Math.round((100 - v.health) * 1.2) + ')';
      if (Math.abs(v.speed) < 1.5) {
        repairT += dt;
        if (repairT > 1.6) {
          const cost = Math.round((100 - v.health) * 1.2);
          if (p.cash >= cost) { p.cash -= cost; repairVehicle(v); G.ui.toast('Vehicle repaired (−$' + cost + ')', 'good'); G.audio.pickup(); } else { G.ui.toast('Need $' + cost + ' for repairs', 'bad'); }
          repairT = -4;
        }
      } else repairT = Math.min(repairT, 0);
    } else repairT = 0;
    if (act) { if (Math.abs(v.speed) > 14) G.ui.toast('Slow down first!', 'warn'); else exitVehicle(G); }
    else if (!prompt) prompt = 'Exit vehicle';
    G.prompt = prompt; return;
  }
  const m = nearestMarker(p), v = G.nearVehicle;
  if (m) {
    const d = m.data;
    if (m.kind === 'hub') prompt = d.name;
    else if (d.kind === 'heal') prompt = p.health < p.maxHealth ? 'Treatment at ' + d.name + ' ($50)' : d.name + ' (you are healthy)';
    else if (d.kind === 'cafe') prompt = 'Buy a chai ($20)';
    else if (d.kind === 'clothes') prompt = 'Change outfit';
    else if (d.kind === 'repair') prompt = 'Drive a vehicle in to repair';
    if (act) {
      if (m.kind === 'hub') G.ui.openMissions(d);
      else if (d.kind === 'heal') { if (p.health >= p.maxHealth) G.ui.toast('You are already healthy', 'info'); else if (p.cash < 50) G.ui.toast('Need $50', 'bad'); else { p.cash -= 50; p.health = p.maxHealth; G.ui.toast('Fully healed', 'good'); G.audio.pickup(); } }
      else if (d.kind === 'cafe') { if (p.cash < 20) G.ui.toast('Need $20', 'bad'); else { p.cash -= 20; p.stamina = p.maxStamina; p.health = Math.min(p.maxHealth, p.health + 25); G.ui.toast('Hot chai! +health, stamina refilled', 'good'); G.audio.pickup(); } }
      else if (d.kind === 'clothes') G.ui.openOutfit();
      else if (d.kind === 'repair') G.ui.toast('Drive a vehicle into the bay and stop', 'info');
      G.prompt = prompt; return;
    }
  }
  if (!prompt && v) {
    prompt = (v.driver === 'ai' ? 'Carjack ' : 'Enter ') + v.d.name;
    if (act) { enterVehicle(G, v); }
  }
  G.prompt = prompt;
}

// ===== frame =====
let fpsAcc = 0, fpsN = 0, lowT = 0, saveT = 0;
function frame(now) {
  requestAnimationFrame(frame);
  const dt = Math.min(0.05, (now - (G.last || now)) / 1000); G.last = now;
  if (G.running) {
    if (G.paused) { if (consume('pause') && G.ui.menu) { if (G.ui.menu === 'pause') G.ui.closeMenu(); else G.ui.openPause(); } else if (consume('map') && G.ui.bigmap) G.ui.toggleMap(); }
    else update(dt);
    if (!G.paused || G.ui.bigmap) { /* HUD refreshed in update */ }
  }
  G.renderer.render(G.scene, G.camera);
  // adaptive quality: drop shadows then resolution if the device struggles
  if (G.running && !G.paused) {
    fpsAcc += dt; fpsN++;
    if (fpsAcc > 2) {
      const fps = fpsN / fpsAcc; fpsAcc = 0; fpsN = 0;
      if (fps < 26) { lowT++; if (lowT >= 2) { lowT = 0; if (G.settings.shadows) { G.settings.shadows = false; G.applyShadows(); G.ui.toast('Performance mode: shadows off', 'warn'); } else if (G.dpr > 0.8) { G.dpr = Math.max(0.75, G.dpr - 0.25); G.renderer.setPixelRatio(G.dpr); } } } else lowT = 0;
    }
  }
}

function update(dt) {
  pollInput();
  if (consume('pause')) { if (G.ui.bigmap) G.ui.toggleMap(); else G.ui.openPause(); return; }
  if (consume('map')) { G.ui.toggleMap(); return; }
  const p = G.player;
  if (p.health <= 0) { input.moveX = input.moveY = 0; input.pressed.jump = false; input.brake = false; }
  G.clock += dt;

  if (!p.veh) updatePlayerOnFoot(G, dt);
  updateVehicles(G, dt);
  if (p.veh) { p.x = p.veh.x; p.z = p.veh.z; p.y = p.veh.y; p.yaw = p.veh.yaw; p.speed = Math.abs(p.veh.speed); renderPlayer(G, dt); }
  interact(dt);
  updateSignals(G);
  updateTraffic(G, dt);
  updateNpcs(G, dt);
  updatePolice(G, dt);
  G.missions.update(dt);
  G.world.update(dt, p);
  updateCamera(G, dt);
  G.env.update(dt);
  const v = p.veh;
  audio.update(dt, { inVehicle: !!v, speed01: v ? Math.min(1, Math.abs(v.speed) / v.d.max) : 0, throttle: v ? v.input.throttle : 0, engineOn: !!v && v.health > 0, bike: v && v.d.bike, heavy: v && v.d.heavy, sirenVol: G.police.sirenVol || 0, rain: G.env.cur.rain });
  G.ui.updateHud(dt);
  saveT += dt; if (saveT > 45 && !G.respawning && p.health > 0) { saveT = 0; saveGame(G); }
}

try { boot(); } catch (e) { const m = $('loadMsg'); m.textContent = 'Error: ' + e.message; m.style.color = '#ff7788'; console.error(e); }
