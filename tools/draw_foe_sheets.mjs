// Draws the animated sheets of the Fly and the Turret (assets/enemies/*_sheet.png), our own pixel art.
//   node tools/draw_foe_sheets.mjs
// Frames of 32 x 32, shown at double size like the art packs. Rows: down, up, left, right for each state in the order of the lists below.
import { deflateSync } from 'node:zlib';
import { writeFileSync } from 'node:fs';

const F = 32;
const hex = s => [0, 2, 4].map(i => parseInt(s.slice(i, i + 2), 16));

function sheet(cols, rows) {
  const w = cols * F, h = rows * F, px = new Uint8Array(w * h * 4);
  const frame = (col, row) => {
    const put = (x, y, color, alpha = 255) => {
      x = Math.round(x); y = Math.round(y);
      if (x < 1 || y < 1 || x > F - 2 || y > F - 2) return;   // one free pixel for the outline
      px.set([...hex(color), alpha], ((row * F + y) * w + col * F + x) * 4);
    };
    const oval = (cx, cy, rx, ry, color, alpha = 255) => {
      for (let y = Math.floor(cy - ry); y <= cy + ry; y++)
        for (let x = Math.floor(cx - rx); x <= cx + rx; x++)
          if (((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1) put(x, y, typeof color === 'function' ? color(x, y) : color, alpha);
    };
    return { put, oval };
  };
  const save = path => {
    const raw = Buffer.alloc((w * 4 + 1) * h);
    for (let y = 0; y < h; y++) Buffer.from(px.buffer, y * w * 4, w * 4).copy(raw, y * (w * 4 + 1) + 1);
    const crcOf = b => { let c = ~0; for (const v of b) { c ^= v; for (let k = 0; k < 8; k++) c = c & 1 ? (c >>> 1) ^ 0xedb88320 : c >>> 1; } return ~c >>> 0; };
    const chunk = (type, data) => {
      const body = Buffer.concat([Buffer.from(type), data]), out = Buffer.alloc(body.length + 8);
      out.writeUInt32BE(data.length); body.copy(out, 4); out.writeUInt32BE(crcOf(body), body.length + 4);
      return out;
    };
    const head = Buffer.alloc(13);
    head.writeUInt32BE(w, 0); head.writeUInt32BE(h, 4); head.set([8, 6, 0, 0, 0], 8);
    writeFileSync(path, Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', head), chunk('IDAT', deflateSync(raw)), chunk('IEND', Buffer.alloc(0))]));
    console.log(path, w + 'x' + h);
  };
  return { frame, save };
}

const DIRS = ['down', 'up', 'left', 'right'];

// ── Fly: a fat dark body, amber eyes, two pale wings that beat ──
{
  const { frame, save } = sheet(6, 12);
  const wing = (f, side, cx, cy, lift, alpha = 190) => {
    // from the shoulder outwards; lift 1 up, 0 flat, -1 down
    for (let i = 1; i <= 11; i++) {
      const wide = Math.max(1, 3.4 * Math.sin((i + 1.5) / 13 * Math.PI));
      for (let j = -wide; j <= wide; j++)
        f.put(cx + side * (i + 2), cy - lift * i * 0.75 + j, Math.abs(j) > wide - 1 || i === 11 ? '8fb4d8' : i % 4 === 0 ? 'a9c9e6' : 'd5e8f7', alpha);
    }
  };
  const body = (f, dir, cx, cy, squash, eye) => {
    f.oval(cx, cy, 6.6 + squash, 6.2 - squash, (x, y) => {
      if (dir !== 'down' && (y - Math.round(cy)) % 3 === 0) return '3c1230';
      return y < cy - 3 ? 'a8435f' : x > cx + 3 || y > cy + 3 ? '4e1a35' : '7d2a48';
    });
    const eyes = { down: [[-3, 0], [3, 0]], up: [], left: [[-4, -1]], right: [[4, -1]] }[dir];
    for (const [x, y] of eyes) {
      if (!eye) { for (let i = -2; i <= 2; i++) f.put(cx + x + i, cy + y, '2a0d20'); continue; }
      f.oval(cx + x, cy + y, 2.6, 2.6, 'f0a52e');
      f.oval(cx + x, cy + y, 1.2, 1.2, '7a2a10');
      f.put(cx + x - 1, cy + y - 1, 'fff2c0');
    }
    if (dir === 'down') { f.put(cx - 1, cy + 4, 'e8d9c8'); f.put(cx + 1, cy + 4, 'e8d9c8'); }      // two teeth
    for (const s of [-1, 0, 1]) f.put(cx + s * 4, cy + 7, '2a0d20');      // legs
  };
  DIRS.forEach((dir, d) => {
    const side = dir === 'left' ? 1 : dir === 'right' ? -1 : 0;           // seen from the side both wings lie behind
    for (let i = 0; i < 4; i++) {
      const f = frame(i, d), lift = [1, 0.2, -0.6, 0.2][i], y = 15 + [0, 0, 1, 1][i];
      f.oval(16, 28, 6, 2, '000000', 80);
      const flap = () => side === 0 ? (wing(f, -1, 16, y - 3, lift), wing(f, 1, 16, y - 3, lift)) : (wing(f, side, 13 + (side < 0 ? 5 : 0), y - 3, lift + 0.5), wing(f, side, 15 + (side < 0 ? 1 : 0), y - 4, lift + 1));
      if (dir !== 'up') flap();
      body(f, dir, 16, y, 0, true);
      if (dir === 'up') flap();
    }
    for (let i = 0; i < 3; i++) {                                          // hurt: eyes shut, wings up
      const f = frame(i, 4 + d);
      f.oval(16, 28, 6, 2, '000000', 80);
      for (const s of side === 0 ? [-1, 1] : [side]) wing(f, s, 16, 12, 1.3 - i * 0.3);
      body(f, dir, 16, 15, [1.4, 0.8, 0.3][i], false);
    }
    for (let i = 0; i < 6; i++) {                                          // death: it drops, the wings sail down after it
      const f = frame(i, 8 + d), y = Math.min(25, 15 + i * 3), fade = 255 - i * 25;
      f.oval(16, 28, 6, 2, '000000', 80);
      for (const s of [-1, 1]) wing(f, s, 16 + s * i, 12 + i * 2, 0.8 - i * 0.35, Math.round(190 * (1 - i / 7)));
      if (i < 5) body(f, dir, 16, y, i, false);
      else f.oval(16, 27, 8, 2, '4e1a35', fade);
    }
  });
  save('assets/enemies/fly_sheet.png');
}

// ── Turret: a squat stone pillar with one great eye ──
{
  const { frame, save } = sheet(6, 16);
  const stone = (x, y, cx) => x < cx - 5 ? '8a8399' : x > cx + 4 ? '3f3a4d' : y % 6 === 0 ? '4a4459' : '655e76';
  const pillar = (f, cx, top, glow, holes = 0) => {
    for (let y = top; y <= 28; y++) {
      const half = y < top + 2 ? 8 : y >= 25 ? 11 : y >= 23 ? 10 : 9;      // a rounded head and a wide foot
      for (let x = cx - half; x <= cx + half; x++) {
        if (holes && ((x >> 1) * 37 + (y >> 1) * 57 + (x >> 1) * (y >> 1) * 11) % 10 < holes) continue;   // it crumbles in small lumps
        f.put(x, y, stone(x, y, cx));
      }
    }
    const rune = ['7a3a22', 'c25a2a', 'ff9a4a', 'ffd9a0'][glow];
    for (const x of [-7, -4, 4, 7]) { f.put(cx + x, 24, rune); f.put(cx + x, 25, rune); }
    for (const x of [-1, 0, 1]) f.put(cx + x, 26, rune);
  };
  const LOOK = { down: [0, 2], up: [0, -2], left: [-3, 0], right: [3, 0] };
  const eye = (f, dir, cx, cy, open, glow) => {
    f.oval(cx, cy, 7.4, open + 1.4, '2b2536');
    if (open < 1) { for (let x = -6; x <= 6; x++) f.put(cx + x, cy, '15111d'); return; }
    f.oval(cx, cy, 6.4, open, glow > 2 ? 'fff0c8' : 'e9dcc4');
    const [lx, ly] = LOOK[dir];
    f.oval(cx + lx, cy + ly * open / 5, 3.2, Math.min(3.2, open), glow > 1 ? 'ff8a2a' : 'e0641e');
    f.oval(cx + lx, cy + ly * open / 5, 1.2, Math.min(2.4, open), '200a08');
    f.put(cx + lx - 1, cy + ly * open / 5 - 1, 'ffffff');
  };
  DIRS.forEach((dir, d) => {
    const shadow = f => f.oval(16, 28, 13, 2.4, '000000', 80);
    for (let i = 0; i < 4; i++) { const f = frame(i, d); shadow(f); pillar(f, 16, 5, [0, 1, 1, 0][i]); eye(f, dir, 16, 14, 4.4, 0); }
    for (let i = 0; i < 4; i++) { const f = frame(i, 4 + d); shadow(f); pillar(f, 16, 5, [3, 3, 2, 1][i]); eye(f, dir, 16, 14, [5.6, 5.2, 4.8, 4.4][i], [3, 3, 2, 1][i]); }
    for (let i = 0; i < 3; i++) { const f = frame(i, 8 + d); shadow(f); pillar(f, 16 + [1, -1, 0][i], 5, 0); eye(f, dir, 16 + [1, -1, 0][i], 14, [0, 0, 2][i], 0); }
    for (let i = 0; i < 6; i++) { const f = frame(i, 12 + d); shadow(f); pillar(f, 16, Math.min(24, 5 + i * 4), 0, i * 1.6); if (i < 3) eye(f, dir, 16, 14 + i * 4, 0, 0); }
  });
  save('assets/enemies/turret_sheet.png');
}
