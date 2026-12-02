// ---------- UI: HUD, minimap, toasts, menus (pause, settings, missions, outfit), help ----------
import { N, ROAD, PITCH, HALF, EXTENT, WATER_ROW, line, blockX, blockZ, BLOCK, clamp, OUTFIT_COLORS, IS_MOBILE } from './config.js';
import { setOutfit, xpForLevel } from './player.js';
import { WEATHER } from './env.js';
import { routineLabel } from './npcs.js';
import { kmh } from './vehicles.js';

const $ = (id) => document.getElementById(id);
const hex = (n) => '#' + n.toString(16).padStart(6, '0');

export function createUI(G) {
  const ui = G.ui = { menu: null, bigmap: false, _c: {} };
  const set = (id, key, val, fn) => { if (ui._c[key] !== val) { ui._c[key] = val; fn(val, $(id)); } };

  // ---- toasts / banner ----
  ui.toast = (msg, kind = 'info') => {
    const box = $('toasts'); const el = document.createElement('div'); el.className = 'toast ' + kind; el.textContent = msg; box.appendChild(el);
    while (box.children.length > 4) box.removeChild(box.firstChild);
    setTimeout(() => el.remove(), 3600);
  };
  ui.banner = (title, sub, color = '#fff') => {
    const b = $('banner'); const c = b.cloneNode(true); c.classList.remove('hidden'); c.id = 'banner';
    c.querySelector('#bnTitle').textContent = title; c.querySelector('#bnTitle').style.color = color; c.querySelector('#bnSub').textContent = sub || '';
    b.replaceWith(c); c.style.animation = 'none'; void c.offsetWidth; c.style.animation = '';
  };

  // ---- minimap ----
  const mm = $('minimap'), mctx = mm.getContext('2d'), big = $('bigmapCanvas'), bctx = big.getContext('2d');
  const SIZE = Math.round(EXTENT * 2), layer = document.createElement('canvas'); layer.width = layer.height = SIZE;
  const mx = (x) => EXTENT - x, my = (z) => EXTENT - z;
  function drawLayer() {
    const c = layer.getContext('2d');
    c.fillStyle = '#2b4a2b'; c.fillRect(0, 0, SIZE, SIZE);
    for (let i = 0; i < N; i++) for (let j = 0; j < N; j++) {
      const t = G.world.blockType[i + ',' + j], x = blockX(i), z = blockZ(j);
      c.fillStyle = t === 'water' ? '#2b7a96' : t === 'park' || t === 'fishnet' ? '#3d7a3d' : '#5c5a55';
      c.fillRect(mx(x) - BLOCK / 2, my(z) - BLOCK / 2, BLOCK, BLOCK);
    }
    c.fillStyle = '#2b7a96'; const zA = line(WATER_ROW) + ROAD / 2, zB = line(WATER_ROW + 1) - ROAD / 2; c.fillRect(0, my(zB), SIZE, zB - zA);
    c.fillStyle = '#9a9aa0';
    for (let k = 0; k <= N; k++) { c.fillRect(0, my(line(k)) - ROAD / 2, SIZE, ROAD); c.fillRect(mx(line(k)) - ROAD / 2, 0, ROAD, SIZE); }
    c.fillStyle = '#2b7a96'; // river over vertical roads except bridges
    for (let k = 0; k <= N; k++) { /* bridges keep the road colour */ }
    c.fillStyle = '#2b7a96'; c.fillRect(0, my(zB), SIZE, 0);
    // redraw bridges
    c.fillStyle = '#c9b46a'; for (let k = 0; k <= N; k++) c.fillRect(mx(line(k)) - ROAD / 2, my(zB), ROAD, zB - zA);
    c.strokeStyle = '#ffffff22'; c.lineWidth = 1;
  }
  ui.drawLayer = drawLayer;

  function drawBlips(c, scale, rot, R, clampEdge) {
    const p = G.player, M = G.missions;
    const icon = (x, z, col, r, sq) => {
      let X = mx(x), Y = my(z);
      c.fillStyle = col; c.beginPath(); if (sq) c.rect(X - r, Y - r, r * 2, r * 2); else c.arc(X, Y, r, 0, 6.283); c.fill(); c.strokeStyle = '#000a'; c.lineWidth = r * 0.25; c.stroke();
    };
    const r = 5 / scale * (clampEdge ? 1 : 1.9);
    for (const h of G.world.hubs) icon(h.x, h.z, '#ffd24a', r * 1.1);
    for (const s of G.world.pois) icon(s.x, s.z, hex(s.color), r * 0.9, true);
    for (const l of G.world.landmarks) if (!M.discovered[l.id]) { c.fillStyle = '#66ddff'; c.font = `${r * 2.6}px sans-serif`; c.textAlign = 'center'; c.fillText('?', mx(l.x), my(l.z) + r); }
    const pl = G.world.places.police; if (pl) icon(pl.x, pl.z, '#5f8dff', r, true);
    for (const t of G.world.tokens) if (!t.taken && (!clampEdge || Math.hypot(t.x - p.x, t.z - p.z) < R)) icon(t.x, t.z, '#ffc400', r * 0.55);
    const flashRed = Math.floor(G.clock * 4) % 2 === 0;
    for (const u of G.police.units) icon(u.x, u.z, flashRed ? '#ff2244' : '#2a5bff', r * 1.0);
    // mission target
    const t = M.target && M.target();
    if (t) {
      let X = mx(t.x), Y = my(t.z);
      if (clampEdge) {
        const dx = t.x - p.x, dz = t.z - p.z, d = Math.hypot(dx, dz);
        if (d > R * 0.88) { const f = (R * 0.88) / d; X = mx(p.x + dx * f); Y = my(p.z + dz * f); }
      }
      c.fillStyle = '#ffe14a'; c.beginPath(); c.arc(X, Y, r * 1.5, 0, 6.283); c.fill(); c.strokeStyle = '#000'; c.lineWidth = r * 0.35; c.stroke();
    }
    // player arrow
    const yaw = p.veh ? p.veh.yaw : p.yaw, px = mx(p.x), py = my(p.z);
    c.save(); c.translate(px, py); c.rotate(-yaw); c.fillStyle = '#fff'; c.strokeStyle = '#000'; c.lineWidth = r * 0.3;
    c.beginPath(); c.moveTo(0, -r * 2.2); c.lineTo(r * 1.5, r * 1.6); c.lineTo(0, r * 0.7); c.lineTo(-r * 1.5, r * 1.6); c.closePath(); c.fill(); c.stroke(); c.restore();
  }
  function drawMinimap() {
    const p = G.player, R = (p.veh ? 90 + Math.min(80, kmh(p.veh) * 0.6) : 90), s = mm.width / (2 * R);
    mctx.clearRect(0, 0, mm.width, mm.height); mctx.save();
    mctx.translate(mm.width / 2, mm.height / 2); mctx.scale(s, s); mctx.rotate(G.cam.yaw);
    mctx.translate(-mx(p.x), -my(p.z)); mctx.drawImage(layer, 0, 0);
    drawBlips(mctx, s, true, R, true); mctx.restore();
  }
  function drawBigMap() {
    bctx.clearRect(0, 0, big.width, big.height); bctx.save(); const s = big.width / SIZE; bctx.scale(s, s);
    bctx.drawImage(layer, 0, 0); drawBlips(bctx, s, false, 0, false); bctx.restore();
  }
  ui.toggleMap = () => { ui.bigmap = !ui.bigmap; $('bigmap').classList.toggle('hidden', !ui.bigmap); if (ui.bigmap) drawBigMap(); };
  $('bigmap').addEventListener('pointerdown', () => { if (ui.bigmap) ui.toggleMap(); });

  // ---- HUD update ----
  let mmT = 0;
  ui.updateHud = (dt) => {
    const p = G.player, v = p.veh, M = G.missions, P = G.police;
    set('hpFill', 'hp', Math.round(p.health), (val, el) => { el.style.width = (val / p.maxHealth * 100) + '%'; $('hpText').textContent = val; });
    set('stFill', 'st', Math.round(p.stamina), (val, el) => { el.style.width = (val / p.maxStamina * 100) + '%'; el.style.background = p.exhausted ? '#ff8a3a' : ''; });
    set('cash', 'cash', p.cash, (val, el) => { el.textContent = '$' + val.toLocaleString(); });
    set('xpFill', 'xp', p.level + ':' + p.xp, (val, el) => { el.style.width = (p.xp / xpForLevel(p.level) * 100) + '%'; $('lvl').firstChild.textContent = 'LV ' + p.level + ' '; });
    const w = WEATHER[G.env.weather];
    set('clock', 'clk', G.env.timeString() + w.icon + G.env.day, (val, el) => { el.textContent = `Day ${G.env.day} · ${G.env.timeString()} ${w.icon}`; });
    set('place', 'rt', routineLabel(G.env.hour), (val, el) => { el.textContent = 'City: ' + val; });
    set('stars', 'stars', P.stars + P.state, (val, el) => {
      el.innerHTML = [1, 2, 3, 4, 5].map((k) => `<span class="${k <= P.stars ? 'on' : ''}">★</span>`).join('');
      el.classList.toggle('flash', P.state === 'chase' && P.stars > 0);
      if (P.state === 'search') el.title = 'Searching';
    });
    const obj = M.objectiveText();
    set('objective', 'obj', obj ? obj.title + obj.text : '', () => {
      $('objective').classList.toggle('hidden', !obj); if (obj) { $('objTitle').textContent = (obj.side ? 'Job · ' : 'Mission · ') + obj.title; $('objText').textContent = obj.text; }
    });
    if (obj) {
      $('objDist').textContent = obj.dist !== null ? Math.round(obj.dist) + ' m' : '';
      const tm = $('objTimer'); tm.textContent = obj.timer !== null ? '⏱ ' + Math.max(0, Math.ceil(obj.timer)) + 's' : ''; tm.classList.toggle('low', obj.timer !== null && obj.timer < 15);
    }
    if (P.state === 'search') $('place').textContent = 'Police searching… stay hidden';
    // speedometer
    set('speedo', 'inv', !!v, (val) => { $('speedo').classList.toggle('hidden', !val); document.body.classList.toggle('invehicle', val); $('btnJump').textContent = val ? 'BRAKE' : 'JUMP'; });
    if (v) { $('speedVal').textContent = Math.round(kmh(v)); $('vehHp').style.width = v.health + '%'; $('vehName').textContent = v.d.name + (v.health <= 0 ? ' · WRECKED' : ''); }
    // prompt
    const pr = G.prompt; set('prompt', 'prm', pr || '', (val, el) => { el.classList.toggle('hidden', !val); el.innerHTML = val ? `<b>${IS_MOBILE ? 'E' : 'E'}</b>${val}` : ''; });
    const bp = G.bustProgress || 0; set('bust', 'bust', Math.round(bp * 20), () => { $('bust').classList.toggle('hidden', bp < 0.02); $('bustFill').style.width = bp * 100 + '%'; });
    // damage flash
    const hurt = clamp(1 - (G.clock - p.lastHurt) * 2.2, 0, 1) + (p.health < 25 ? 0.35 : 0); set('flash', 'fl', Math.round(hurt * 10), () => { $('flash').style.opacity = clamp(hurt, 0, 0.9); });
    mmT -= dt; if (mmT <= 0) { mmT = 0.05; drawMinimap(); }
    if (ui.bigmap) drawBigMap();
  };

  // ---- menus ----
  const panel = $('menuPanel'), menuEl = $('menu');
  ui.isOpen = () => !!ui.menu || ui.bigmap;
  ui.closeMenu = () => { ui.menu = null; menuEl.classList.add('hidden'); G.paused = false; };
  function open(name, html) { ui.menu = name; panel.innerHTML = html; menuEl.classList.remove('hidden'); G.paused = true; }
  const btn = (act, label, cls = '', extra = '') => `<button class="${cls}" data-act="${act}" ${extra}>${label}</button>`;
  const stat = (k, v) => `<div class="row"><span>${k}</span><b>${v}</b></div>`;

  ui.openPause = () => {
    open('pause', `<h2>PAUSED</h2>${btn('resume', 'Resume')}${btn('save', 'Save game', 'alt')}${btn('load', 'Load game', 'alt')}
      ${btn('stats', 'Progress & stats', 'alt')}${btn('settings', 'Settings', 'alt')}${btn('help', 'Controls', 'alt')}${btn('quit', 'Quit to title', 'alt')}`);
  };
  ui.openStats = () => {
    const p = G.player, M = G.missions, S = G.stats;
    open('stats', `<h2>PROGRESS</h2>
      ${stat('Level', p.level + ' (' + p.xp + '/' + xpForLevel(p.level) + ' XP)')}
      ${stat('Story', Math.min(M.storyIdx, G.storyCount) + ' / ' + G.storyCount + ' missions')}
      ${stat('Jobs & missions done', S.missions)}
      ${stat('Landmarks discovered', Object.keys(M.discovered).length + ' / ' + G.world.landmarks.length)}
      ${stat('Kerala Coins', M.tokenCount + ' / ' + G.world.tokens.length)}
      ${stat('Times wasted / busted', S.deaths + ' / ' + S.busts)}
      ${stat('Play time', Math.floor(G.clock / 60) + ' min')}
      ${btn('back', 'Back', 'alt')}`);
  };
  ui.openSettings = (from) => {
    const s = G.settings;
    open('settings', `<h2>SETTINGS</h2>
      <div class="row"><span>Volume</span><input id="sVol" type="range" min="0" max="1" step="0.05" value="${s.volume}"></div>
      <div class="row"><span>Shadows</span><select id="sShadow"><option value="1" ${s.shadows ? 'selected' : ''}>On</option><option value="0" ${!s.shadows ? 'selected' : ''}>Off</option></select></div>
      <div class="row"><span>Draw distance</span><select id="sDraw">${['Low', 'Medium', 'High'].map((n, i) => `<option value="${i}" ${s.draw === i ? 'selected' : ''}>${n}</option>`).join('')}</select></div>
      <div class="row"><span>Traffic & crowds</span><select id="sPop">${['Low', 'Medium', 'High'].map((n, i) => `<option value="${i}" ${s.pop === i ? 'selected' : ''}>${n}</option>`).join('')}</select></div>
      <div class="row"><span>Camera sensitivity</span><input id="sSens" type="range" min="0.4" max="2.5" step="0.1" value="${s.sens}"></div>
      <div class="row"><span>Invert camera Y</span><select id="sInv"><option value="0" ${!s.invertY ? 'selected' : ''}>No</option><option value="1" ${s.invertY ? 'selected' : ''}>Yes</option></select></div>
      <div class="row"><span>Day length</span><select id="sDay"><option value="480">Normal (8 min)</option><option value="240">Fast (4 min)</option><option value="960">Slow (16 min)</option></select></div>
      <div class="row"><span>Weather</span><select id="sWeather">${Object.entries(WEATHER).map(([k, w]) => `<option value="${k}" ${G.env.weather === k ? 'selected' : ''}>${w.label}</option>`).join('')}</select></div>
      ${btn(from === 'title' ? 'title' : 'back', 'Back', 'alt')}`);
    const on = (id, fn) => $(id).addEventListener('input', fn);
    on('sVol', (e) => { s.volume = +e.target.value; G.audio.setVolume(s.volume); G.saveSettings(); });
    on('sShadow', (e) => { s.shadows = e.target.value === '1'; G.applyShadows(); G.saveSettings(); });
    on('sDraw', (e) => { s.draw = +e.target.value; G.env.setDraw(s.draw); G.saveSettings(); });
    on('sPop', (e) => { s.pop = +e.target.value; G.saveSettings(); });
    on('sSens', (e) => { s.sens = +e.target.value; G.saveSettings(); });
    on('sInv', (e) => { s.invertY = e.target.value === '1'; G.saveSettings(); });
    on('sDay', (e) => { G.env.speed = 24 / +e.target.value; });
    on('sWeather', (e) => { G.env.setWeather(e.target.value); });
  };
  ui.openHelp = (from) => {
    open('help', `<h2>HOW TO PLAY</h2><div class="help">
      <p><b>On foot:</b> <kbd>WASD</kbd> move · <kbd>Shift</kbd> run · <kbd>Space</kbd> jump · mouse drag / <kbd>Q</kbd><kbd>R</kbd> camera · <kbd>E</kbd> interact / enter car</p>
      <p><b>Driving:</b> <kbd>W</kbd><kbd>S</kbd> gas / reverse · <kbd>A</kbd><kbd>D</kbd> steer · <kbd>Space</kbd> brake / handbrake · <kbd>H</kbd> horn · <kbd>E</kbd> exit · <kbd>C</kbd> camera distance</p>
      <p><b>Other:</b> <kbd>M</kbd> big map · <kbd>Esc</kbd> pause</p>
      <p><b>Phone:</b> left joystick = move / steer & throttle · drag anywhere else to look · E = interact/enter · JUMP / BRAKE · RUN toggles sprint · tap the minimap for the big map.</p>
      <p><b>Goals:</b> Start the story at <b>Chaya Kada</b> (gold pillar). Earn cash from deliveries (Spice Market) and races (Onam Garage). Find coins and landmarks. Cause trouble and the police chase you — break line of sight and hide to lose them. Traffic drives on the left and obeys the lights.</p>
      <p><b>Shops:</b> Lotus Hospital heals · Chaya Kada sells chai · Kasavu Boutique changes outfit · Onam Garage repairs (drive in and stop).</p></div>
      ${btn(from === 'title' ? 'title' : 'back', 'Back', 'alt')}`);
  };
  ui.openOutfit = () => {
    const o = G.player.outfit; G._outfitBackup = { ...o };
    const sw = (key, cols) => `<div class="row"><span>${key[0].toUpperCase() + key.slice(1)}</span><div class="swatches">${cols.map((c) => `<div class="sw ${o[key] === c ? 'sel' : ''}" data-act="col" data-k="${key}" data-c="${c}" style="background:${hex(c)}"></div>`).join('')}</div></div>`;
    open('outfit', `<h2>KASAVU BOUTIQUE</h2>${sw('shirt', OUTFIT_COLORS.shirt)}${sw('pants', OUTFIT_COLORS.pants)}${sw('skin', OUTFIT_COLORS.skin)}${sw('hair', OUTFIT_COLORS.hair)}
      ${btn('outfitOk', 'Confirm look ($40)')}${btn('outfitCancel', 'Cancel', 'alt')}`);
  };
  ui.openMissions = (hub) => {
    const items = G.missions.hubMenu(hub.id); G._menuItems = items;
    const title = hub.id === 'chaya' ? 'STORY' : hub.id === 'spice' ? 'DELIVERY JOBS' : 'DRIVING CHALLENGES';
    const body = items.map((it, k) => `<div class="item"><h3>${it.title}</h3><p>${it.desc}</p>${it.reward ? `<span class="rw">$${it.reward.cash} · ${it.reward.xp} XP</span>` : ''}${it.type !== 'info' ? `<button class="sm" data-act="start" data-k="${k}">Start</button>` : ''}</div>`).join('');
    open('missions', `<h2>${title}</h2>${G.missions.active ? '<p style="font:600 12px sans-serif;color:#ffd24a">Starting a new job cancels your current one.</p>' : ''}${body}${btn('back0', 'Close', 'alt')}`);
  };
  ui.openTitleSettings = () => ui.openSettings('title');

  panel.addEventListener('click', (e) => {
    const t = e.target.closest('[data-act]'); if (!t) return; const a = t.dataset.act;
    if (a === 'resume' || a === 'back0') ui.closeMenu();
    else if (a === 'back') ui.openPause();
    else if (a === 'save') { G.save(); ui.toast('Game saved', 'good'); ui.closeMenu(); }
    else if (a === 'load') { ui.closeMenu(); G.load(); }
    else if (a === 'stats') ui.openStats();
    else if (a === 'settings') ui.openSettings();
    else if (a === 'help') ui.openHelp();
    else if (a === 'quit') { ui.closeMenu(); G.save(true); G.toTitle(); }
    else if (a === 'title') { ui.closeMenu(); G.paused = false; }
    else if (a === 'start') G.missions.start(G._menuItems[+t.dataset.k].def);
    else if (a === 'col') {
      const o = G.player.outfit; o[t.dataset.k] = +t.dataset.c; setOutfit(G.player.h, o);
      t.parentNode.querySelectorAll('.sw').forEach((s) => s.classList.toggle('sel', s === t));
    } else if (a === 'outfitOk') {
      if (G.player.cash < 40) { ui.toast('Not enough cash ($40)', 'bad'); return; }
      G.player.cash -= 40; ui.closeMenu(); ui.toast('Looking sharp!', 'good'); G.audio.pickup(); G.missions.onOutfitChanged();
    } else if (a === 'outfitCancel') { Object.assign(G.player.outfit, G._outfitBackup); setOutfit(G.player.h, G.player.outfit); ui.closeMenu(); }
  });
  // title screen buttons need settings/help too
  $('btnHow').addEventListener('click', () => { ui.openHelp('title'); });
  return ui;
}
