// Generates the layered main-menu background SVGs (Day and Night) for Mogul.
//
//   node design-system/main-menu-background/generate.mjs
//
// Output: game/Assets/Mogul/Content/UI/MainMenu/Background/{Day,Night}/NN-name.svg
//
// Rules (design.md §7 of openspec change game-main-menu-improvements, checked by an edit-mode test):
// - every file uses the shared 2560×1280 artboard;
// - colours come only from design-system/tokens.json, through tok(); tints come from opacity and gradients;
// - only basic shapes, paths and gradients, with presentation attributes (no CSS, filters, masks, text);
// - land layers are filled down to the bottom edge, so parallax never reveals a gap.
// Day and Night share all geometry (same random seeds); only colours and lighting differ.
// Output is deterministic: running it twice gives identical files.

import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repo = join(here, '..', '..');
const tokens = JSON.parse(readFileSync(join(repo, 'design-system', 'tokens.json'), 'utf8')).color;
const outRoot = join(repo, 'game', 'Assets', 'Mogul', 'Content', 'UI', 'MainMenu', 'Background');

export const W = 2560;
export const H = 1280;
const BOTTOM = H + 40; // fill below the artboard so no seam shows at the bottom edge

/** A token colour, e.g. tok('dusk', 'day'). Throws on an unknown token, so typos cannot sneak in a literal. */
function tok(name, theme) {
  const t = tokens[name];
  if (!t || !t[theme]) throw new Error(`Unknown token ${name}/${theme}`);
  return t[theme];
}

// ---------- small helpers ----------

function rng(seed) {
  let a = seed >>> 0;
  return () => {
    a = (a + 0x6d2b79f5) >>> 0;
    let t = a;
    t = Math.imul(t ^ (t >>> 15), t | 1);
    t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

const n = (v) => {
  const s = (Math.round(v * 10) / 10).toFixed(1);
  return s.endsWith('.0') ? s.slice(0, -2) : s;
};
const pts = (points) => points.map(([x, y]) => `${n(x)},${n(y)}`).join(' ');
const poly = (points, attrs) => `<polygon points="${pts(points)}" ${attrs}/>`;

/**
 * A small round shape as a polygon. Unity tessellates every <circle> into ~70 segments whatever its size,
 * so dots, stars and glows use just enough sides for how large they are on screen.
 */
function dot(cx, cy, r, attrs) {
  const sides = r < 3 ? 6 : r < 12 ? 10 : 16;
  const points = [];
  for (let i = 0; i < sides; i++) {
    const a = (i / sides) * Math.PI * 2;
    points.push([cx + Math.cos(a) * r, cy + Math.sin(a) * r]);
  }
  return poly(points, attrs);
}

function grad(id, stops, { x1 = 0, y1 = 0, x2 = 0, y2 = 1 } = {}) {
  const s = stops
    .map(([o, c, op = 1]) => `<stop offset="${o}" stop-color="${c}"${op < 1 ? ` stop-opacity="${op}"` : ''}/>`)
    .join('');
  return `<linearGradient id="${id}" x1="${x1}" y1="${y1}" x2="${x2}" y2="${y2}">${s}</linearGradient>`;
}

function radial(id, cx, cy, r, stops) {
  const s = stops
    .map(([o, c, op = 1]) => `<stop offset="${o}" stop-color="${c}"${op < 1 ? ` stop-opacity="${op}"` : ''}/>`)
    .join('');
  return `<radialGradient id="${id}" cx="${n(cx)}" cy="${n(cy)}" r="${n(r)}" gradientUnits="userSpaceOnUse">${s}</radialGradient>`;
}

/** Radial gradient in the shape's own box, so it fades out exactly at an ellipse's edge. */
function radialBox(id, stops) {
  const s = stops
    .map(([o, c, op = 1]) => `<stop offset="${o}" stop-color="${c}"${op < 1 ? ` stop-opacity="${op}"` : ''}/>`)
    .join('');
  return `<radialGradient id="${id}" cx="0.5" cy="0.5" r="0.5">${s}</radialGradient>`;
}

/**
 * Jagged line through key points by midpoint displacement. Returns the points and the index of each key point,
 * so lighting can find peaks and valleys.
 */
function ridge(keys, roughness, depth, random) {
  const out = [keys[0]];
  const keyIndex = [0];
  for (let k = 1; k < keys.length; k++) {
    let seg = [keys[k - 1], keys[k]];
    for (let d = 0; d < depth; d++) {
      const next = [seg[0]];
      for (let i = 1; i < seg.length; i++) {
        const [ax, ay] = seg[i - 1];
        const [bx, by] = seg[i];
        const len = Math.hypot(bx - ax, by - ay);
        const off = (random() - 0.5) * len * roughness;
        next.push([(ax + bx) / 2 + (random() - 0.5) * len * 0.08, (ay + by) / 2 + off], seg[i]);
      }
      seg = next;
    }
    out.push(...seg.slice(1));
    keyIndex.push(out.length - 1);
  }
  return { points: out, keyIndex };
}

/** Closed silhouette below a ridge line, down to below the artboard. */
const silhouette = (line) => [...line, [line[line.length - 1][0], BOTTOM], [line[0][0], BOTTOM]];

/** A jagged spine from a peak straight-ish down to depthY, offset sideways by drift. */
function spine(peak, depthY, drift, random) {
  const keys = [peak, [peak[0] + drift, depthY]];
  return ridge(keys, 0.12, 4, random).points;
}

/**
 * Face polygons on one side of each peak: from the peak along the ridge to the neighbouring valley,
 * down to depthY, and back up the peak's spine. side = 'left' or 'right'.
 */
function faces(line, keyIndex, peakKeys, side, random, depthFactor = 1) {
  const out = [];
  for (const k of peakKeys) {
    const neighbour = side === 'right' ? k + 1 : k - 1;
    if (neighbour < 0 || neighbour >= keyIndex.length) continue;
    const pi = keyIndex[k];
    const vi = keyIndex[neighbour];
    const peak = line[pi];
    const valley = line[vi];
    const depthY = Math.min(BOTTOM, peak[1] + (BOTTOM - peak[1]) * depthFactor);
    const maxDrift = Math.abs(valley[0] - peak[0]) * 0.6;
    // The spur runs down and away from the face, so the face narrows like a real ridge, not a vertical band.
    const drift = (side === 'right' ? -1 : 1) * maxDrift * (0.25 + random() * 0.35);
    const sp = spine(peak, depthY, drift, random);
    const along = side === 'right' ? line.slice(pi, vi + 1) : line.slice(vi, pi + 1).reverse();
    // along runs peak → valley; close diagonally from the valley to the spur's foot and back up the spur,
    // so the face tapers like a real slope instead of ending in a vertical edge.
    out.push([...along, ...sp.slice().reverse()]);
  }
  return out;
}

/** Ridge y at x (linear between points). */
function yAt(line, x) {
  for (let i = 1; i < line.length; i++) {
    if (line[i][0] >= x) {
      const [ax, ay] = line[i - 1];
      const [bx, by] = line[i];
      const t = bx === ax ? 0 : (x - ax) / (bx - ax);
      return ay + (by - ay) * t;
    }
  }
  return line[line.length - 1][1];
}

/** A pine outline: `tiers` stacked triangles, base at (x, y), height h. Returns body and snow-cap polygons. */
function pine(x, y, h, tiers, random, trunked = true) {
  const w = h * (0.36 + random() * 0.06);
  const trunk = h * 0.1;
  const top = y - h;
  const tierH = (h - trunk) / tiers;
  const right = [];
  const caps = [];
  for (let t = 0; t < tiers; t++) {
    const yBottom = top + tierH * (t + 1) + tierH * 0.25 * (t < tiers - 1 ? 1 : 0);
    const half = (w / 2) * ((t + 1) / tiers);
    const inner = half * 0.45;
    if (t > 0) right.push([x + inner, top + tierH * t + tierH * 0.1]);
    right.push([x + half, Math.min(yBottom, y - trunk)]);
    // snow cap: a sliver along the upper edge of each tier
    const yTop = top + tierH * t + (t === 0 ? 0 : tierH * 0.1);
    const capY = yTop + tierH * 0.45;
    caps.push([
      [x - (t === 0 ? 0 : inner * 0.7), yTop + (t === 0 ? 0 : tierH * 0.05)],
      [x + (t === 0 ? 0 : inner * 0.7), yTop + (t === 0 ? 0 : tierH * 0.05)],
      [x + half * 0.55, capY],
      [x + half * 0.2, capY - tierH * 0.12],
      [x - half * 0.2, capY - tierH * 0.06],
      [x - half * 0.5, capY + tierH * 0.04],
    ]);
  }
  // Distant trees skip the trunk: it is a few pixels at most and costs vertices.
  const outline = trunked
    ? [[x, top], ...right, [x + w * 0.06, y - trunk], [x + w * 0.06, y], [x - w * 0.06, y], [x - w * 0.06, y - trunk]]
    : [[x, top], ...right];
  const left = right.slice().reverse().map(([px, py]) => [2 * x - px, py]);
  outline.push(...left);
  const lit = [[x, top], ...right, [x, y - trunk]];
  return { outline, caps, lit };
}

function svg(defs, body) {
  return (
    `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${W} ${H}" width="${W}" height="${H}">\n` +
    (defs.length ? `<defs>${defs.join('')}</defs>\n` : '') +
    body.join('\n') +
    '\n</svg>\n'
  );
}

// ---------- shared geometry (identical for Day and Night) ----------

function geometry() {
  const g = {};

  // Far range: two ridge lines across the full width.
  let r = rng(11);
  g.farBack = ridge(
    [[-40, 690], [180, 560], [420, 640], [640, 520], [880, 650], [1500, 600], [1760, 520], [2000, 610], [2260, 540], [2600, 650]],
    0.22, 5, r).points;
  r = rng(12);
  const farFront = ridge(
    [[-40, 760], [260, 610], [520, 720], [760, 640], [1000, 760], [1620, 730], [1900, 620], [2150, 700], [2380, 610], [2600, 720]],
    0.2, 5, r);
  g.farFront = farFront;
  g.farFrontPeaks = [1, 3, 6, 8];

  // Hero peak: summit inside the central 4:3 region, well below the top crop at 21:9.
  r = rng(21);
  const hero = ridge(
    [[180, 980], [520, 760], [760, 610], [980, 420], [1180, 270], [1330, 380], [1440, 340], [1700, 560], [1880, 520], [2140, 760], [2440, 980]],
    0.14, 5, r);
  g.hero = hero;
  g.heroPeaks = [4, 6, 8];
  r = rng(22);
  // Exposed rock: jagged bands just under the steep upper crest, thicker where the crest is steepest.
  g.heroRocks = [];
  const heroLine = hero.points;
  let band = [];
  const flush = () => {
    if (band.length >= 4) {
      const under = band.map(([x, y], i) => {
        const t = i / (band.length - 1);
        const thick = (8 + r() * 26) * Math.sin(Math.PI * t) + 2;
        return [x + (r() - 0.5) * 6, y + thick];
      });
      g.heroRocks.push([...band, ...under.reverse()]);
    }
    band = [];
  };
  for (let i = 1; i < heroLine.length; i++) {
    const [ax, ay] = heroLine[i - 1];
    const [bx, by] = heroLine[i];
    const steep = Math.abs(by - ay) / Math.max(1, Math.abs(bx - ax)) > 0.55;
    if (ay < 620 && steep && r() > 0.25) {
      if (band.length === 0) band.push([ax, ay]);
      band.push([bx, by]);
      if (band.length > 9) flush();
    } else {
      flush();
    }
  }
  flush();
  g.heroStreaks = [];
  for (let i = 0; i < 9; i++) {
    const x = 860 + r() * 1000;
    const y = yAt(heroLine, x) + 20 + r() * 40;
    const len = 80 + r() * 200;
    g.heroStreaks.push([[x, y], [x + (r() - 0.5) * 60, y + len * 0.5], [x + (r() - 0.5) * 90, y + len]]);
  }

  // Clouds drifting across the hero's flanks.
  r = rng(31);
  const bank = (cx, cy, width, height, count) => {
    const parts = [];
    for (let i = 0; i < count; i++) {
      const t = (i + 0.5) / count;
      const rx = width * (0.12 + r() * 0.14) * (1 - Math.abs(t - 0.5));
      parts.push([cx + (t - 0.5) * width + (r() - 0.5) * 40, cy + (r() - 0.5) * height * 0.6, rx + 30, height * (0.25 + r() * 0.3)]);
    }
    return parts;
  };
  g.clouds = [
    bank(380, 640, 760, 70, 9),
    bank(1820, 610, 900, 90, 11),
    bank(2260, 470, 420, 40, 6),
    bank(700, 430, 380, 34, 5),
  ];

  // Mid ridges with forest: left and right, dipping in the middle so the village and the hero's base show.
  r = rng(41);
  g.mid = ridge(
    [[-40, 840], [300, 790], [640, 830], [980, 900], [1240, 960], [1560, 900], [1900, 800], [2260, 770], [2600, 820]],
    0.12, 5, r).points;
  r = rng(42);
  g.midPines = [];
  for (let i = 0; i < 170; i++) {
    const x = -30 + r() * (W + 60);
    const top = yAt(g.mid, x);
    if (x > 1080 && x < 1420) continue; // keep the valley open
    const y = top + 8 + r() * 120;
    const h = 34 + r() * 46 + (y - top) * 0.15;
    g.midPines.push([x, y, h]);
  }
  g.midPines.sort((a, b) => a[1] - b[1]);

  // Village foothill, chalets and a drag lift.
  r = rng(51);
  g.foothill = ridge(
    [[-40, 1000], [500, 975], [1000, 950], [1400, 915], [1800, 860], [2250, 770], [2600, 755]],
    0.05, 4, r).points;
  g.chalets = [];
  const chaletXs = [780, 850, 935, 1010, 1080, 1160, 1240, 1310, 1380, 905, 1045, 1205];
  chaletXs.forEach((x, i) => {
    const w = 44 + r() * 34;
    const h = 26 + r() * 18;
    const back = i >= 9;
    const ground = yAt(g.foothill, x) + (back ? -8 : 12 + r() * 16);
    g.chalets.push({ x, y: ground, w: back ? w * 0.8 : w, h: back ? h * 0.8 : h, windows: 2 + Math.floor(r() * 2), back });
  });
  g.chalets.sort((a, b) => a.y - b.y);
  g.chapel = { x: 1120, y: yAt(g.foothill, 1120) + 4 };
  g.liftBase = [1480, yAt(g.foothill, 1480) + 6];
  g.liftTop = [2260, yAt(g.foothill, 2260) + 6];
  // A road winding from the village down toward the viewer, soft wind-drift shading, a timber fence.
  g.road =
    'M1010,1000 C990,1040 900,1060 860,1100 C820,1140 860,1190 940,1240 L1060,1340 ' +
    'L1180,1340 C1030,1250 960,1190 990,1130 C1020,1080 1080,1050 1070,1000 Z';
  g.groundShades = [
    'M-40,1060 C260,1040 520,1060 760,1090 C520,1080 260,1074 -40,1090 Z',
    'M1300,1050 C1560,1010 1860,980 2200,930 C1900,996 1600,1040 1300,1066 Z',
    'M1240,1150 C1500,1120 1800,1100 2100,1080 C1820,1112 1520,1140 1240,1168 Z',
    'M300,1150 C480,1130 640,1140 760,1160 C620,1156 470,1152 300,1166 Z',
  ];
  g.fence = [];
  for (let i = 0; i < 14; i++) {
    const x = 1150 + i * 34;
    g.fence.push([x, 1000 + i * 5.5 + (r() - 0.5) * 3]);
  }
  g.piste = [
    [1460, yAt(g.foothill, 1460) + 30],
    [1700, yAt(g.foothill, 1700) + 8],
    [2000, yAt(g.foothill, 2000) - 4],
    [2240, yAt(g.foothill, 2240) + 14],
    [2280, yAt(g.foothill, 2280) + 40],
    [2010, yAt(g.foothill, 2010) + 40],
    [1720, yAt(g.foothill, 1720) + 48],
    [1480, yAt(g.foothill, 1480) + 60],
  ];

  // Near pines framing the sides, bases hidden behind the foreground bank.
  r = rng(61);
  g.nearPines = [];
  const near = [
    [-20, 330], [70, 270], [150, 360], [250, 250], [330, 300], [430, 200], [510, 160],
    [2060, 170], [2150, 230], [2240, 310], [2320, 260], [2410, 350], [2500, 290], [2580, 340],
  ];
  for (const [x, h] of near) {
    g.nearPines.push([x + (r() - 0.5) * 30, 1170 + r() * 40, h * (0.9 + r() * 0.25)]);
  }
  g.nearPines.sort((a, b) => a[2] - b[2]);

  // Foreground snow bank: lower in the middle, higher at the framed sides.
  r = rng(71);
  g.bank =
    `M-40,1120 C200,1090 420,1110 620,1150 C900,1200 1200,1196 1500,1186 ` +
    `C1800,1176 2080,1150 2300,1110 C2420,1090 2520,1096 2600,1104 L2600,${BOTTOM} L-40,${BOTTOM} Z`;
  g.drifts = [
    'M120,1170 C360,1150 520,1176 700,1206 C520,1196 330,1186 120,1170 Z',
    'M1750,1206 C1950,1184 2150,1170 2380,1150 C2200,1180 1980,1200 1750,1206 Z',
    'M900,1236 C1100,1222 1300,1226 1520,1240 C1300,1236 1100,1236 900,1236 Z',
  ];
  g.sparkles = [];
  for (let i = 0; i < 26; i++) {
    g.sparkles.push([r() * W, 1150 + r() * 120, 1 + r() * 2]);
  }

  // Night sky stars.
  r = rng(81);
  g.stars = [];
  for (let i = 0; i < 140; i++) {
    g.stars.push([r() * W, r() * 620, 0.8 + r() * 1.8, 0.3 + r() * 0.6]);
  }
  return g;
}

// ---------- layers ----------

function skyLayer(g, theme) {
  if (theme === 'day') {
    return svg(
      [
        // Golden hour lives in the opaque gradient: a warm band just above the far ridges.
        grad('sky', [[0, tok('dusk', 'day')], [0.22, tok('brand', 'day')], [0.37, tok('sky', 'day')], [0.44, tok('surface-100', 'day')], [0.51, tok('gold', 'day')], [1, tok('ember', 'day')]]),
        // Unity blends in linear space: a wide translucent warm glow over blue turns grey, so keep it tight.
        // Gold only close to the sun; the outer halo is white, which lightens blue instead of greying it.
        radial('sun-glow', 1960, 520, 380, [[0, tok('snow', 'day'), 0.95], [0.16, tok('surface-100', 'day'), 0.75], [0.3, tok('gold', 'day'), 0.35], [0.55, tok('surface-100', 'day'), 0.18], [1, tok('surface-100', 'day'), 0]]),
      ],
      [
        `<rect x="-40" y="-40" width="${W + 80}" height="${H + 80}" fill="url(#sky)"/>`,
        `<rect x="-40" y="-40" width="${W + 80}" height="${H + 80}" fill="url(#sun-glow)"/>`,
        `<circle cx="1960" cy="520" r="46" fill="${tok('snow', 'day')}" fill-opacity="0.95"/>`,
      ]);
  }
  const stars = g.stars.map(([x, y, rad, op]) => dot(x, y, rad, `fill="${tok('snow', 'night')}" fill-opacity="${n(op * 100) / 100}"`));
  return svg(
    [
      grad('sky', [[0, tok('surface-100', 'night')], [0.5, tok('dusk', 'day')], [0.8, tok('dusk', 'night')], [1, tok('sky', 'night')]]),
      radial('moon-glow', 640, 260, 420, [[0, tok('sky', 'day'), 0.35], [0.3, tok('sky', 'night'), 0.18], [1, tok('sky', 'night'), 0]]),
    ],
    [
      `<rect x="-40" y="-40" width="${W + 80}" height="${H + 80}" fill="url(#sky)"/>`,
      `<rect x="-40" y="-40" width="${W + 80}" height="${H + 80}" fill="url(#moon-glow)"/>`,
      `<g>${stars.join('')}</g>`,
      `<circle cx="640" cy="260" r="38" fill="${tok('snow', 'night')}"/>`,
      dot(626, 250, 9, `fill="${tok('surface-300', 'day')}" fill-opacity="0.7"`),
      dot(652, 274, 6, `fill="${tok('surface-300', 'day')}" fill-opacity="0.6"`),
      dot(650, 244, 4, `fill="${tok('surface-300', 'day')}" fill-opacity="0.6"`),
    ]);
}

/** Lighting per theme: Day has a low sun on the right with alpenglow; Night has moonlight from the left. */
const light = {
  day: { lit: 'right', shade: 'left' },
  night: { lit: 'left', shade: 'right' },
};

function farLayer(g, theme) {
  const d = theme === 'day';
  const back = silhouette(g.farBack);
  const front = silhouette(g.farFront.points);
  const shade = faces(g.farFront.points, g.farFront.keyIndex, g.farFrontPeaks, light[theme].shade, rng(13), 0.35);
  const defs = d
    ? [
        grad('back', [[0, tok('sky', 'day')], [1, tok('surface-200', 'day')]]),
        grad('front', [[0, tok('snow', 'day')], [0.5, tok('surface-200', 'day')], [1, tok('surface-300', 'day')]]),
        grad('glow', [[0, tok('ember', 'day'), 0.4], [0.25, tok('gold', 'day'), 0.22], [0.5, tok('gold', 'day'), 0]]),
        grad('shade', [[0, tok('sky', 'day'), 0.8], [1, tok('sky', 'day'), 0]]),
      ]
    : [
        grad('back', [[0, tok('dusk', 'night')], [1, tok('surface-200', 'night')]]),
        grad('front', [[0, tok('sky', 'night')], [0.6, tok('surface-300', 'night')], [1, tok('surface-200', 'night')]]),
        grad('glow', [[0, tok('sky', 'day'), 0.22], [0.5, tok('sky', 'day'), 0]]),
        grad('shade', [[0, tok('surface-100', 'night'), 0.6], [1, tok('surface-100', 'night'), 0]]),
      ];
  return svg(defs, [
    poly(back, `fill="url(#back)" fill-opacity="${d ? 0.85 : 0.9}"`),
    poly(front, 'fill="url(#front)"'),
    poly(front, 'fill="url(#glow)"'),
    ...shade.map((p) => poly(p, 'fill="url(#shade)"')),
  ]);
}

function heroLayer(g, theme) {
  const d = theme === 'day';
  const line = g.hero.points;
  const shape = silhouette(line);
  const shade = faces(line, g.hero.keyIndex, g.heroPeaks, light[theme].shade, rng(23), 0.42);
  const lit = faces(line, g.hero.keyIndex, g.heroPeaks, light[theme].lit, rng(24), 0.32);
  const defs = d
    ? [
        grad('snow', [[0, tok('snow', 'day')], [0.55, tok('surface-100', 'day')], [1, tok('surface-200', 'day')]]),
        grad('glow', [[0, tok('ember', 'day'), 0.55], [0.18, tok('gold', 'day'), 0.4], [0.45, tok('gold', 'day'), 0.08], [0.6, tok('gold', 'day'), 0]]),
        grad('lit', [[0, tok('gold', 'day'), 0.35], [1, tok('gold', 'day'), 0]]),
        grad('shade', [[0, tok('sky', 'day'), 0.95], [0.6, tok('sky', 'day'), 0.5], [1, tok('sky', 'day'), 0]]),
      ]
    : [
        grad('snow', [[0, tok('sky', 'night')], [0.6, tok('surface-300', 'night')], [1, tok('surface-200', 'night')]]),
        grad('glow', [[0, tok('sky', 'day'), 0.3], [0.4, tok('sky', 'day'), 0.08], [0.6, tok('sky', 'day'), 0]]),
        grad('lit', [[0, tok('sky', 'day'), 0.35], [1, tok('sky', 'day'), 0]]),
        grad('shade', [[0, tok('surface-100', 'night'), 0.75], [0.6, tok('surface-100', 'night'), 0.35], [1, tok('surface-100', 'night'), 0]]),
      ];
  const rock = d ? tok('dusk', 'day') : tok('surface-100', 'night');
  const streak = d ? tok('sky', 'day') : tok('surface-100', 'night');
  return svg(defs, [
    poly(shape, 'fill="url(#snow)"'),
    poly(shape, 'fill="url(#glow)"'),
    ...lit.map((p) => poly(p, 'fill="url(#lit)"')),
    ...shade.map((p) => poly(p, 'fill="url(#shade)"')),
    ...g.heroStreaks.map((p) => `<path d="M${pts(p).replace(/ /g, ' L')}" fill="none" stroke="${streak}" stroke-opacity="0.45" stroke-width="3" stroke-linecap="round"/>`),
    ...g.heroRocks.map((p) => poly(p, `fill="${rock}" fill-opacity="${d ? 0.55 : 0.6}"`)),
  ]);
}

function cloudLayer(g, theme) {
  const d = theme === 'day';
  const defs = d
    ? [grad('cloud', [[0, tok('snow', 'day')], [0.6, tok('surface-100', 'day')], [1, tok('sky', 'day'), 0.5]])]
    : [grad('cloud', [[0, tok('sky', 'night'), 0.55], [1, tok('surface-200', 'night'), 0.4]])];
  // Overlapping translucent ellipses: denser in the middle of each bank, wispy at the ends.
  return svg(defs, g.clouds.flat().map(([cx, cy, rx, ry]) =>
    `<ellipse cx="${n(cx)}" cy="${n(cy)}" rx="${n(rx)}" ry="${n(ry)}" fill="url(#cloud)" fill-opacity="${d ? 0.45 : 0.4}"/>`));
}

function midLayer(g, theme) {
  const d = theme === 'day';
  const shape = silhouette(g.mid);
  const defs = d
    ? [
        grad('ground', [[0, tok('snow', 'day')], [0.25, tok('surface-100', 'day')], [1, tok('surface-300', 'day')]]),
        grad('haze', [[0, tok('sky', 'day'), 0.35], [0.3, tok('sky', 'day'), 0]]),
      ]
    : [
        grad('ground', [[0, tok('sky', 'night')], [0.3, tok('surface-300', 'night')], [1, tok('surface-200', 'night')]]),
        grad('haze', [[0, tok('surface-100', 'night'), 0.3], [0.3, tok('surface-100', 'night'), 0]]),
      ];
  const r = rng(43);
  const body = d ? tok('dusk', 'day') : tok('surface-100', 'night');
  const cap = d ? tok('snow', 'day') : tok('sky', 'night');
  const trees = g.midPines.map(([x, y, h]) => {
    const p = pine(x, y, h, 2, r, false);
    const depth = (y - 760) / 260; // nearer trees darker
    const op = Math.min(0.85, 0.45 + depth * 0.4);
    const tree = poly(p.outline, `fill="${body}" fill-opacity="${n(op * 100) / 100}"`);
    return depth > 0.35 ? tree + poly(p.caps[0], `fill="${cap}" fill-opacity="0.7"`) : tree;
  });
  return svg(defs, [poly(shape, 'fill="url(#ground)"'), ...trees, poly(shape, 'fill="url(#haze)"')]);
}

function villageLayer(g, theme) {
  const d = theme === 'day';
  const shape = silhouette(g.foothill);
  const defs = d
    ? [
        grad('ground', [[0, tok('snow', 'day')], [0.3, tok('surface-100', 'day')], [1, tok('surface-300', 'day')]]),
        grad('piste', [[0, tok('snow', 'day')], [1, tok('surface-100', 'day')]], { x1: 0, y1: 0, x2: 1, y2: 0 }),
      ]
    : [
        grad('ground', [[0, tok('sky', 'night')], [0.35, tok('surface-300', 'night')], [1, tok('surface-200', 'night')]]),
        grad('piste', [[0, tok('gold', 'night'), 0.1], [0.5, tok('gold', 'night'), 0.06], [1, tok('gold', 'night'), 0.02]], { x1: 0, y1: 0, x2: 1, y2: 0 }),
        radialBox('glow-village', [[0, tok('gold', 'night'), 0.14], [0.5, tok('gold', 'night'), 0.05], [1, tok('gold', 'night'), 0]]),
      ];
  const out = [poly(shape, 'fill="url(#ground)"')];
  if (!d) out.push(`<ellipse cx="1080" cy="950" rx="520" ry="190" fill="url(#glow-village)"/>`);
  out.push(poly(g.piste, d ? 'fill="url(#piste)" fill-opacity="0.9"' : 'fill="url(#piste)"'));
  const shadeColour = d ? tok('sky', 'day') : tok('surface-100', 'night');
  for (const p of g.groundShades) out.push(`<path d="${p}" fill="${shadeColour}" fill-opacity="${d ? 0.35 : 0.45}"/>`);
  out.push(`<path d="${g.road}" fill="${d ? tok('surface-300', 'day') : tok('surface-200', 'night')}" fill-opacity="${d ? 0.85 : 0.6}"/>`);
  if (!d) out.push(`<path d="${g.road}" fill="${tok('gold', 'night')}" fill-opacity="0.03"/>`);

  const ink = d ? tok('dusk', 'day') : tok('surface-100', 'night');
  const wall = d ? tok('heading', 'day') : tok('dusk', 'day');
  const roof = d ? tok('snow', 'day') : tok('sky', 'night');
  const win = tok('gold', 'day');

  // Drag lift: stations, pylons, cable and T-bars.
  const [bx, by] = g.liftBase;
  const [tx, ty] = g.liftTop;
  const pylons = 8;
  const towerH = 34;
  const cable = [];
  for (let i = 0; i <= pylons; i++) {
    const t = i / pylons;
    const x = bx + (tx - bx) * t;
    const y = by + (ty - by) * t;
    cable.push([x, y - towerH]);
    if (i > 0 && i < pylons) {
      out.push(`<rect x="${n(x - 2)}" y="${n(y - towerH)}" width="4" height="${towerH}" fill="${ink}"/>`);
      out.push(`<rect x="${n(x - 9)}" y="${n(y - towerH - 3)}" width="18" height="4" fill="${ink}"/>`);
      if (!d) {
        out.push(dot(x, y - towerH - 6, 12, `fill="${win}" fill-opacity="0.1"`));
        out.push(dot(x, y - towerH - 6, 3, `fill="${win}"`));
      }
    }
  }
  out.push(`<path d="M${pts(cable).replace(/ /g, ' L')}" fill="none" stroke="${ink}" stroke-width="2"/>`);
  for (let i = 1; i < 16; i++) {
    const t = (i + 0.5) / 16;
    const x = bx + (tx - bx) * t;
    const y = by + (ty - by) * t - towerH + 2;
    out.push(`<path d="M${n(x)},${n(y)} L${n(x)},${n(y + 18)} M${n(x - 5)},${n(y + 18)} L${n(x + 5)},${n(y + 18)}" fill="none" stroke="${ink}" stroke-width="1.5"/>`);
  }
  out.push(`<rect x="${n(bx - 30)}" y="${n(by - 28)}" width="44" height="28" fill="${wall}"/>`);
  out.push(poly([[bx - 36, by - 28], [bx - 8, by - 46], [bx + 20, by - 28]], `fill="${roof}" stroke="${ink}" stroke-width="2"`));
  out.push(`<rect x="${n(tx - 10)}" y="${n(ty - 26)}" width="30" height="22" fill="${wall}"/>`);
  out.push(poly([[tx - 14, ty - 26], [tx + 5, ty - 38], [tx + 24, ty - 26]], `fill="${roof}" stroke="${ink}" stroke-width="2"`));

  // Timber fence along the lane out of the village.
  const fenceInk = d ? tok('heading', 'day') : tok('dusk', 'day');
  for (const [x, y] of g.fence) out.push(`<rect x="${n(x - 2)}" y="${n(y - 18)}" width="4" height="20" fill="${fenceInk}"/>`);
  const rail = (dy) => `M${g.fence.map(([x, y]) => `${n(x)},${n(y - dy)}`).join(' L')}`;
  out.push(`<path d="${rail(14)} ${rail(6)}" fill="none" stroke="${fenceInk}" stroke-width="2.5"/>`);

  // Piste marker poles along the piste edge.
  const markers = [[1600, 6], [1760, 2], [1920, -2], [2080, 0]];
  for (const [x, dy] of markers) {
    const y = yAt(g.foothill, x) + dy + 4;
    out.push(`<rect x="${n(x - 1.5)}" y="${n(y - 18)}" width="3" height="18" fill="${d ? tok('piste-blue', 'day') : tok('piste-blue', 'night')}"/>`);
  }

  // Chapel.
  const { x: cx, y: cy } = g.chapel;
  out.push(`<rect x="${n(cx - 12)}" y="${n(cy - 70)}" width="24" height="70" fill="${d ? tok('snow', 'day') : tok('surface-300', 'night')}" stroke="${ink}" stroke-width="2"/>`);
  out.push(poly([[cx - 15, cy - 70], [cx, cy - 112], [cx + 15, cy - 70]], `fill="${ink}"`));
  out.push(`<rect x="${n(cx - 4)}" y="${n(cy - 58)}" width="8" height="12" fill="${win}"${d ? ' fill-opacity="0.8"' : ''}/>`);

  // Chalets: timber walls, snow roofs, lit windows.
  for (const c of g.chalets) {
    const { x, y, w, h } = c;
    const roofH = h * 0.7;
    out.push(`<rect x="${n(x - w / 2)}" y="${n(y - h)}" width="${n(w)}" height="${n(h)}" fill="${wall}"/>`);
    out.push(`<rect x="${n(x - w / 2)}" y="${n(y - h)}" width="${n(w * 0.45)}" height="${n(h)}" fill="${ink}" fill-opacity="${d ? 0.25 : 0.35}"/>`);
    out.push(poly([[x - w / 2 - 7, y - h + 2], [x, y - h - roofH], [x + w / 2 + 7, y - h + 2]], `fill="${roof}" stroke="${ink}" stroke-width="2" stroke-linejoin="round"`));
    const ww = Math.max(5, w * 0.12);
    const gap = w / (c.windows + 1);
    for (let i = 1; i <= c.windows; i++) {
      const wx = x - w / 2 + gap * i - ww / 2;
      const wy = y - h * 0.65;
      if (!d) out.push(dot(wx + ww / 2, wy + ww * 0.7, ww * 1.5, `fill="${win}" fill-opacity="0.1"`));
      out.push(`<rect x="${n(wx)}" y="${n(wy)}" width="${n(ww)}" height="${n(ww * 1.4)}" fill="${win}"${d ? ' fill-opacity="0.7"' : ''}/>`);
    }
  }
  return svg(defs, out);
}

function nearPinesLayer(g, theme) {
  const d = theme === 'day';
  const r = rng(62);
  const body = d ? tok('dusk', 'day') : tok('surface-100', 'night');
  const cap = d ? tok('snow', 'day') : tok('sky', 'night');
  const litColour = d ? tok('gold', 'day') : tok('sky', 'day');
  const defs = [grad('lit', [[0, litColour, d ? 0.35 : 0.2], [1, litColour, 0]])];
  const out = [];
  for (const [x, y, h] of g.nearPines) {
    const p = pine(x, y, h, 4, r);
    out.push(poly(p.outline, `fill="${body}"`));
    // The lit side faces the light: right by day (sun), left by night (moon).
    const lit = d ? p.lit : p.lit.map(([px, py]) => [2 * x - px, py]);
    out.push(poly(lit, 'fill="url(#lit)"'));
    for (const c of p.caps) out.push(poly(c, `fill="${cap}" fill-opacity="0.9"`));
  }
  return svg(defs, out);
}

function foregroundLayer(g, theme) {
  const d = theme === 'day';
  const defs = d
    ? [
        grad('bank', [[0, tok('snow', 'day')], [0.4, tok('surface-100', 'day')], [1, tok('surface-300', 'day')]]),
        grad('rim', [[0, tok('gold', 'day'), 0.35], [0.12, tok('gold', 'day'), 0]]),
      ]
    : [
        grad('bank', [[0, tok('sky', 'night')], [0.4, tok('surface-300', 'night')], [1, tok('surface-200', 'night')]]),
        grad('rim', [[0, tok('sky', 'day'), 0.3], [0.12, tok('sky', 'day'), 0]]),
      ];
  const drift = d ? tok('sky', 'day') : tok('surface-100', 'night');
  const sparkle = d ? tok('gold', 'day') : tok('snow', 'night');
  return svg(defs, [
    `<path d="${g.bank}" fill="url(#bank)"/>`,
    `<path d="${g.bank}" fill="url(#rim)"/>`,
    ...g.drifts.map((p) => `<path d="${p}" fill="${drift}" fill-opacity="${d ? 0.45 : 0.5}"/>`),
    ...g.sparkles.map(([x, y, rad]) => dot(x, y, rad, `fill="${sparkle}" fill-opacity="0.75"`)),
  ]);
}

/** Layer files in depth order. The depth number is the parallax factor used by the game and the preview. */
export const LAYERS = [
  { file: '10-sky', depth: 0, build: skyLayer },
  { file: '20-far-range', depth: 0.15, build: farLayer },
  { file: '30-hero-peak', depth: 0.3, build: heroLayer },
  { file: '40-clouds', depth: 0.42, build: cloudLayer },
  { file: '50-mid-ridge-forest', depth: 0.55, build: midLayer },
  { file: '60-village-lift', depth: 0.7, build: villageLayer },
  { file: '70-near-pines', depth: 0.85, build: nearPinesLayer },
  { file: '80-foreground-snow', depth: 1, build: foregroundLayer },
];

if (process.argv[1] && fileURLToPath(import.meta.url) === process.argv[1]) {
  const g = geometry();
  for (const [theme, folder] of [['day', 'Day'], ['night', 'Night']]) {
    const dir = join(outRoot, folder);
    mkdirSync(dir, { recursive: true });
    for (const layer of LAYERS) {
      const file = join(dir, `${layer.file}.svg`);
      writeFileSync(file, layer.build(g, theme).replace(/\n/g, '\n'), 'utf8');
      console.log(`wrote ${file}`);
    }
  }
}
