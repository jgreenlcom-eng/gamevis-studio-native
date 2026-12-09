// Generates the GameVis icon (256/128/64/48/32/16) at BOTH locations the build needs:
//   assets/gamevis.ico              - used by installer/GameVis.iss
//   src/GameVis/assets/gamevis.ico  - used by GameVis.csproj (<ApplicationIcon>)
// Pure Node, no dependencies. Run from the repository root.
const fs = require('fs');
const zlib = require('zlib');
const path = require('path');

const CT = new Uint32Array(256).map((_, n) => {
  let c = n;
  for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1;
  return c >>> 0;
});
function crc(b) { let c = 0xffffffff; for (const x of b) c = CT[(c ^ x) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; }
function chunk(type, data) {
  const len = Buffer.alloc(4); len.writeUInt32BE(data.length);
  const td = Buffer.concat([Buffer.from(type), data]);
  const c = Buffer.alloc(4); c.writeUInt32BE(crc(td));
  return Buffer.concat([len, td, c]);
}
function cov(d) { return Math.max(0, Math.min(1, Math.round((d + 0.5) * 255) / 255)); }

function render(S) {
  const buf = Buffer.alloc(S * (S * 4 + 1));
  const u = S / 512;
  const margin = 24 * u, radius = 112 * u;
  const center = S / 2;
  const ringInner = 112 * u, ringOuter = 178 * u;

  for (let y = 0; y < S; y++) {
    buf[y * (S * 4 + 1)] = 0;
    for (let x = 0; x < S; x++) {
      const o = y * (S * 4 + 1) + 1 + x * 4;
      const qx = Math.abs(x + 0.5 - center) - (S / 2 - margin - radius);
      const qy = Math.abs(y + 0.5 - center) - (S / 2 - margin - radius);
      const sd = Math.hypot(Math.max(qx, 0), Math.max(qy, 0)) + Math.min(Math.max(qx, qy), 0) - radius;
      const a = cov(-sd);

      const t = (x + y) / (2 * S);
      let R = 0, G = Math.round(162 + 38 * t), B = Math.round(255 - 172 * t);

      const dx = x + 0.5 - center, dy = y + 0.5 - (center + 6 * u);
      const rad = Math.hypot(dx, dy);
      const ang = Math.atan2(dy, dx) * 180 / Math.PI;
      let gm = cov(Math.min(rad - ringInner, ringOuter - rad));
      if (ang > -50 && ang < 4) gm = 0;
      const bar = Math.min(dx - 4 * u, 176 * u - dx, dy + 14 * u, 36 * u - dy);
      gm = Math.max(gm, cov(bar));

      R = Math.round(R + (255 - R) * gm);
      G = Math.round(G + (255 - G) * gm);
      B = Math.round(B + (255 - B) * gm);
      buf[o] = R; buf[o + 1] = G; buf[o + 2] = B; buf[o + 3] = Math.round(a * 255);
    }
  }

  const ihdr = Buffer.alloc(13);
  ihdr.writeUInt32BE(S, 0); ihdr.writeUInt32BE(S, 4); ihdr[8] = 8; ihdr[9] = 6;
  return Buffer.concat([
    Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]),
    chunk('IHDR', ihdr),
    chunk('IDAT', zlib.deflateSync(buf, { level: 9 })),
    chunk('IEND', Buffer.alloc(0))
  ]);
}

function ico(entries) {
  const header = Buffer.alloc(6);
  header.writeUInt16LE(0, 0); header.writeUInt16LE(1, 2); header.writeUInt16LE(entries.length, 4);
  const dir = Buffer.alloc(16 * entries.length);
  let offset = 6 + 16 * entries.length;
  entries.forEach((e, i) => {
    const o = i * 16;
    dir[o] = e.size >= 256 ? 0 : e.size;
    dir[o + 1] = e.size >= 256 ? 0 : e.size;
    dir.writeUInt16LE(1, o + 4);
    dir.writeUInt16LE(32, o + 6);
    dir.writeUInt32LE(e.data.length, o + 8);
    dir.writeUInt32LE(offset, o + 12);
    offset += e.data.length;
  });
  return Buffer.concat([header, dir, ...entries.map(e => e.data)]);
}

const sizes = [256, 128, 64, 48, 32, 16];
const entries = sizes.map(size => ({ size, data: render(size) }));
const icon = ico(entries);

const targets = [
  path.join('assets', 'gamevis.ico'),
  path.join('src', 'GameVis', 'assets', 'gamevis.ico')
];

for (const target of targets) {
  fs.mkdirSync(path.dirname(target), { recursive: true });
  fs.writeFileSync(target, icon);
  console.log('wrote ' + target + ' (' + icon.length + ' bytes)');
}
