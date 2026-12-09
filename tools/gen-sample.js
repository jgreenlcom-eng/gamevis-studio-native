// Generates the sample recording at BOTH locations the build needs:
//   assets/sample-session.json              - alongside the installer inputs
//   src/GameVis/assets/sample-session.json  - copied next to the exe by the csproj
// Pure Node, no dependencies. Run from the repository root.
const fs = require('fs');
const path = require('path');

const NAMES = ['Nova', 'Blitz', 'Raven', 'Pixel', 'Juno', 'Onyx', 'Comet', 'Zephyr', 'Echo', 'Frost'];
const WEAPONS = ['Blaster', 'SMG', 'Rail', 'Launcher', 'Sniper', 'Bow'];
const FPS = 20, SECONDS = 30;

let seed = 42;
const rnd = () => { seed = (seed * 1664525 + 1013904223) % 4294967296; return seed / 4294967296; };

const movers = NAMES.map((name, i) => ({
  name,
  team: i % 2 === 0 ? 'Alpha' : 'Bravo',
  weapon: WEAPONS[i % WEAPONS.length],
  hx: (rnd() - 0.5) * 60,
  hz: (rnd() - 0.5) * 60,
  ph: rnd() * 6.28,
  spd: 3 + rnd() * 4
}));

const frames = [];
for (let f = 0; f < FPS * SECONDS; f++) {
  const t = f / FPS;
  frames.push({
    t: Math.round(t * 100) / 100,
    players: movers.map(m => ({
      name: m.name,
      team: m.team,
      weapon: m.weapon,
      x: Math.round(Math.max(-42, Math.min(42, m.hx + Math.sin(t * 0.21 * m.spd / 4 + m.ph) * 26)) * 100) / 100,
      z: Math.round(Math.max(-42, Math.min(42, m.hz + Math.cos(t * 0.17 * m.spd / 4 + m.ph * 1.3) * 26)) * 100) / 100,
      hp: Math.round(65 + 32 * Math.sin(t * 0.4 + m.ph))
    }))
  });
}

const json = JSON.stringify({ fps: FPS, source: 'sample', frames });
const targets = [
  path.join('assets', 'sample-session.json'),
  path.join('src', 'GameVis', 'assets', 'sample-session.json')
];

for (const target of targets) {
  fs.mkdirSync(path.dirname(target), { recursive: true });
  fs.writeFileSync(target, json);
  console.log('wrote ' + target + ' (' + frames.length + ' frames)');
}
