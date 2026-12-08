// Snow Trails rules, ported 1:1 from Assets/SnowTrails/Runtime/SnowRules.cs and LevelCatalog.FromRecord.
// Bit sets use plain numbers (max 36 cells < 2^53), so only arithmetic is used, never 32-bit bitwise operators.
"use strict";
const Dir = { Up: 0, Down: 1, Left: 2, Right: 3 };
const DIR_CHARS = "UDLR";
const TERRAIN = { Ice: 0, Rock: 1, Home: 2, Void: 3 };
const TILE_CHARS = "SFH.#~O^v<>";
const POW = []; for (let i = 0; i < 64; i++) POW.push(2 ** i);
const Bits = {
  has: (set, i) => i >= 0 && Math.floor(set / POW[i]) % 2 === 1,
  add: (set, i) => (Bits.has(set, i) ? set : set + POW[i]),
  del: (set, i) => (Bits.has(set, i) ? set - POW[i] : set),
  count: (set) => { let n = 0; while (set > 0) { if (set % 2 === 1) n++; set = Math.floor(set / 2); } return n; },
};

// Same checks and messages as LevelCatalog.FromRecord + LevelData.Validate. Throws Error on invalid data.
function levelFromRecord(rec) {
  if (!rec || !Number.isInteger(rec.id) || rec.id < 1 || !rec.name || !String(rec.name).trim()) throw new Error("Each level needs a positive ID and a name.");
  const rows = rec.rows;
  if (!Array.isArray(rows) || rows.length < 2 || rows.length > 6 || !rows[0] || rows[0].length < 2 || rows[0].length > 6) throw new Error("Grid must be between 2x2 and 6x6 in level " + rec.id);
  const width = rows[0].length, height = rows.length, count = width * height;
  const l = { id: rec.id, width, height, count, cells: new Array(count), arrows: new Array(count), food: 0, balls: 0, start: -1, goal: -1, facing: Dir.Right };
  let starts = 0, homes = 0;
  for (let y = 0; y < height; y++) {
    if (typeof rows[y] !== "string" || rows[y].length !== width) throw new Error("Unequal rows in level " + rec.id);
    for (let x = 0; x < width; x++) {
      const i = y * width + x, c = rows[y][x];
      if (TILE_CHARS.indexOf(c) < 0) throw new Error("Unknown tile " + c);
      l.arrows[i] = -1;
      l.cells[i] = c === "#" ? TERRAIN.Rock : c === "~" ? TERRAIN.Void : c === "H" ? TERRAIN.Home : TERRAIN.Ice;
      if (c === "S") { l.start = i; starts++; }
      if (c === "H") { l.goal = i; homes++; }
      if (c === "F") l.food = Bits.add(l.food, i);
      if (c === "O") l.balls = Bits.add(l.balls, i);
      if (c === "^") l.arrows[i] = Dir.Up; if (c === "v") l.arrows[i] = Dir.Down; if (c === "<") l.arrows[i] = Dir.Left; if (c === ">") l.arrows[i] = Dir.Right;
    }
  }
  if (starts !== 1 || homes !== 1) throw new Error("Each level needs one start and one home.");
  if (l.food === 0) throw new Error("Invalid start/goal/food in level " + rec.id);
  return l;
}
function neighbor(l, cell, d) {
  let x = cell % l.width, y = Math.floor(cell / l.width);
  if (d === Dir.Up) y--; else if (d === Dir.Down) y++; else if (d === Dir.Left) x--; else x++;
  return x >= 0 && x < l.width && y >= 0 && y < l.height ? y * l.width + x : -1;
}
const initialState = (l) => ({ player: l.start, facing: l.facing, food: l.food, balls: l.balls, melted: 0, moves: 0 });

function tryMove(l, b, d) {
  const r = { valid: false, won: false, collected: false, pushed: false, filled: false, reason: "", from: b.player, to: b.player, ballFrom: -1, ballTo: -1, next: b };
  if (l.cells[b.player] === TERRAIN.Home) { r.reason = "Already home"; return r; }
  if (l.arrows[b.player] !== -1 && l.arrows[b.player] !== d) { r.reason = "Follow the arrow"; return r; }
  const t = neighbor(l, b.player, d);
  if (t < 0) { r.reason = "Edge of the ice"; return r; }
  if (l.cells[t] === TERRAIN.Rock) { r.reason = "A rock blocks this way"; return r; }
  if (l.cells[t] === TERRAIN.Void || Bits.has(b.melted, t)) { r.reason = "There is no ice here"; return r; }
  if (l.cells[t] === TERRAIN.Home && b.food !== 0) { r.reason = "Collect all food first"; return r; }
  const n = { player: b.player, facing: b.facing, food: b.food, balls: b.balls, melted: b.melted, moves: b.moves };
  if (Bits.has(b.balls, t)) {
    const beyond = neighbor(l, t, d);
    if (beyond < 0 || l.cells[beyond] !== TERRAIN.Ice || Bits.has(b.balls, beyond) || Bits.has(b.food, beyond)) { r.reason = "The snowball cannot move"; return r; }
    n.balls = Bits.del(n.balls, t); r.pushed = true; r.ballFrom = t; r.ballTo = beyond;
    if (Bits.has(n.melted, beyond)) { n.melted = Bits.del(n.melted, beyond); r.filled = true; } else n.balls = Bits.add(n.balls, beyond);
  }
  n.player = t; n.facing = d; n.moves++;
  if (l.cells[b.player] === TERRAIN.Ice) n.melted = Bits.add(n.melted, b.player);
  r.collected = Bits.has(n.food, t); n.food = Bits.del(n.food, t);
  r.valid = true; r.to = t; r.next = n; r.won = t === l.goal && n.food === 0; return r;
}
function canMove(l, b) { for (let d = 0; d < 4; d++) if (tryMove(l, b, d).valid) return true; return false; }

// Breadth-first solver identical to HintSolver (same order, same limit check), so "explored" matches the game's "states".
class Solver {
  constructor(l, state, limit) {
    this.l = l; this.limit = limit || 120000; this.nodes = [{ s: state, parent: -1, dir: -1 }]; this.head = 0;
    this.visited = new Set([Solver.key(state)]); this.status = "searching"; this.path = null;
  }
  static key(s) { return s.player + "|" + s.melted + "|" + s.food + "|" + s.balls; }
  get explored() { return this.nodes.length; }
  step(budget) {
    if (this.status !== "searching") return this.status;
    const l = this.l;
    while (budget-- > 0 && this.head < this.nodes.length) {
      const index = this.head++, e = this.nodes[index];
      if (e.s.player === l.goal && e.s.food === 0) {
        const p = []; let i = index; while (i > 0) { p.push(this.nodes[i].dir); i = this.nodes[i].parent; }
        this.path = p.reverse(); this.status = "solved"; return this.status;
      }
      for (let d = 0; d < 4; d++) {
        const r = tryMove(l, e.s, d); if (!r.valid) continue;
        const k = Solver.key(r.next); if (this.visited.has(k)) continue; this.visited.add(k);
        if (this.nodes.length >= this.limit) { this.status = "limit"; return this.status; }
        this.nodes.push({ s: r.next, parent: index, dir: d });
      }
    }
    if (this.head >= this.nodes.length) this.status = "nosolution";
    return this.status;
  }
  run() { while (this.status === "searching") this.step(5000); return this.status; }
}
// Replays a "UDLR" route; returns stats when it wins from the start, otherwise null.
function replay(l, moves) {
  if (!moves) return null; let b = initialState(l), pushes = 0, fills = 0;
  for (const c of moves) { const d = DIR_CHARS.indexOf(c); if (d < 0) return null; const m = tryMove(l, b, d); if (!m.valid) return null; if (m.pushed) pushes++; if (m.filled) fills++; b = m.next; }
  return b.food === 0 && b.player === l.goal ? { pushes, fills } : null;
}
const routeString = (path) => path.map((d) => DIR_CHARS[d]).join("");
