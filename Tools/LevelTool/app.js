// Snow Trails Level Tool. Reads and writes Assets/SnowTrails/Resources/SnowTrails/levels.json directly
// (File System Access API), keeps a backup of every save in LevelEditorBackups/, and uses rules.js (a 1:1 port of SnowRules.cs).
"use strict";
const $ = (id) => document.getElementById(id);
const ART = "../../Assets/SnowTrails/Resources/SnowTrails/";
const CATALOG_PATH = ["Assets", "SnowTrails", "Resources", "SnowTrails", "levels.json"];
const BACKUP_DIR = "LevelEditorBackups";
const EDITOR_LIMIT = 1000000, HINT_LIMIT = 120000;
const FIELD_ORDER = ["id", "name", "rows", "lesson", "tutorial", "difficulty", "solution", "steps", "states", "foodCount", "pushes", "fills"];

// ---------- Art (same crops as SnowArt in SnowUiView.cs) ----------
const SPRITES = {
  fish: ["Images/icons-transparent.png", 1254, 1254, 638, 85, 298, 225],
  carrot: ["Images/icons-transparent.png", 1254, 1254, 959, 44, 273, 282],
  home0: ["Images/icons-transparent.png", 1254, 1254, 18, 351, 292, 298],
  home1: ["Images/icons-transparent.png", 1254, 1254, 334, 391, 300, 259],
  home2: ["Images/seal-home-soft.png", 1254, 1254, 30, 193, 1195, 866],
  snowball: ["Images/icons-transparent.png", 1254, 1254, 971, 390, 271, 257],
  rock: ["Images/icons-transparent.png", 1254, 1254, 661, 384, 276, 264],
};
const ANIMALS = [
  ["Images/penguin-4-directions.png", 1254, 1254, [[70, 35, 520, 540], [650, 35, 550, 540], [75, 635, 550, 565], [650, 635, 550, 565]]],
  ["Images/rabbit-4-directions-clean.png", 1536, 1024, [[305, 77, 331, 422], [872, 79, 350, 406], [283, 558, 432, 362], [823, 558, 428, 363]]],
  ["Images/seal-4-directions-clean.png", 1330, 1182, [[153, 148, 418, 419], [758, 168, 418, 413], [106, 757, 520, 321], [714, 759, 521, 319]]],
];
const AVATARS = ["Native/avatar-penguin.png", "Native/avatar-rabbit.png", "Native/avatar-seal.png"];
const CHAR_NAMES = ["Chim cánh cụt", "Thỏ tuyết", "Hải cẩu"];
function spriteHtml(def, box, scale = 1) {
  const [file, W, H, x, y, w, h] = def, s = Math.min(box / w, box / h) * scale;
  return `<div class="sprite" style="width:${w * s}px;height:${h * s}px;background-image:url('${ART}${file}');background-size:${W * s}px ${H * s}px;background-position:${-x * s}px ${-y * s}px"></div>`;
}
const animalDef = (ch, dir) => { const a = ANIMALS[ch], r = a[3][dir]; return [a[0], a[1], a[2], r[0], r[1], r[2], r[3]]; };
const foodDef = (ch) => SPRITES[ch === 1 ? "carrot" : "fish"];

// ---------- Tools by step ----------
const ARROW_GLYPH = { "^": "↑", v: "↓", "<": "←", ">": "→" };
const TOOLS = [
  { step: 0, ch: ".", name: "Băng", desc: "Ô băng thường. Đi qua là tan." },
  { step: 0, ch: "~", name: "Hố", desc: "Ô trống, không có băng từ đầu." },
  { step: 1, ch: "S", name: "Xuất phát", desc: "Chỗ nhân vật đứng lúc bắt đầu. Chỉ 1 ô." },
  { step: 1, ch: "H", name: "Nhà", desc: "Về nhà sau khi nhặt hết đồ ăn. Chỉ 1 ô." },
  { step: 1, ch: "F", name: "Đồ ăn", desc: "Cá (thỏ thì là cà rốt). Phải nhặt hết." },
  { step: 2, ch: "#", name: "Đá", desc: "Chặn đường, không đi qua được." },
  { step: 2, ch: "O", name: "Cầu tuyết", desc: "Đẩy được; rơi vào ô đã tan thì lấp lại băng." },
  { step: 2, ch: "^", name: "Mũi tên ↑", desc: "Rời ô này chỉ theo hướng mũi tên." },
  { step: 2, ch: ">", name: "Mũi tên →", desc: "Rời ô này chỉ theo hướng mũi tên." },
  { step: 2, ch: "v", name: "Mũi tên ↓", desc: "Rời ô này chỉ theo hướng mũi tên." },
  { step: 2, ch: "<", name: "Mũi tên ←", desc: "Rời ô này chỉ theo hướng mũi tên." },
];
const STEP_INFO = [
  { title: "Bàn chơi", sub: "Kích thước bàn và ô băng / hố", help: "Chọn kích thước, rồi tô <b>Hố</b> ở những chỗ không có băng. Bàn tối đa 6×6." },
  { title: "Vật phẩm", sub: "Điểm xuất phát, nhà và đồ ăn", help: "Đặt <b>1 Xuất phát</b>, <b>1 Nhà</b> và ít nhất <b>1 Đồ ăn</b>. Đặt lại Xuất phát/Nhà sẽ tự dời chỗ cũ." },
  { title: "Chướng ngại", sub: "Đá, cầu tuyết, mũi tên", help: "Bấm lại vào ô mũi tên để xoay hướng. Phím R đổi hướng mũi tên đang chọn." },
];

// ---------- State ----------
const S = {
  dir: null, file: null, loadedText: "", crlf: true, levels: [], cur: 0, step: 0, tool: [0, 1, 0],
  showRoute: false, painting: false, strokeSaved: false, dragFrom: -1,
};
// level = { json, e:{name,lesson,tutorial,difficulty,solution,rows}, dirty, undo:[], redo:[], res }
const snap = (e) => JSON.stringify(e);
const curLevel = () => S.levels[S.cur];
const anyDirty = () => !!S.removed || S.levels.some((l) => l.dirty);

// ---------- Folder access ----------
const idb = () => new Promise((ok, no) => { const r = indexedDB.open("snowtrails-level-tool", 1); r.onupgradeneeded = () => r.result.createObjectStore("kv"); r.onsuccess = () => ok(r.result); r.onerror = () => no(r.error); });
async function kvGet(k) { const db = await idb(); return new Promise((ok) => { const r = db.transaction("kv").objectStore("kv").get(k); r.onsuccess = () => ok(r.result); r.onerror = () => ok(null); }); }
async function kvSet(k, v) { const db = await idb(); return new Promise((ok) => { const t = db.transaction("kv", "readwrite"); t.objectStore("kv").put(v, k); t.oncomplete = ok; t.onerror = ok; }); }
async function catalogHandle(dir) { let d = dir; for (const p of CATALOG_PATH.slice(0, -1)) d = await d.getDirectoryHandle(p); return d.getFileHandle(CATALOG_PATH[CATALOG_PATH.length - 1]); }
function showConnect(msg, resume) {
  $("connect").classList.remove("hidden"); $("connectMsg").textContent = msg || "";
  $("connectBtn").textContent = resume ? "▶ Tiếp tục với thư mục SnowTrails" : "📁 Chọn thư mục SnowTrails";
  $("connectBtn").onclick = async () => {
    try {
      let dir = resume;
      if (dir) { if ((await dir.requestPermission({ mode: "readwrite" })) !== "granted") throw new Error("Chưa được cho phép sửa file."); }
      else dir = await window.showDirectoryPicker({ id: "snowtrails", mode: "readwrite" });
      await connect(dir);
    } catch (e) { if (e.name !== "AbortError") showConnect("Không mở được: " + e.message + " — hãy chọn đúng thư mục SnowTrails (thư mục có Assets bên trong).", null); }
  };
}
async function connect(dir) {
  let file; try { file = await catalogHandle(dir); } catch (e) { throw new Error("Không thấy Assets/SnowTrails/Resources/SnowTrails/levels.json trong thư mục \"" + dir.name + "\""); }
  S.dir = dir; S.file = file; await kvSet("dir", dir).catch(() => {}); await loadCatalog(); $("connect").classList.add("hidden");
}
async function boot() {
  if (!window.showDirectoryPicker) { showConnect("Trình duyệt này không hỗ trợ sửa file trực tiếp. Hãy mở tool bằng file \"Snow Trails Level Tool.cmd\" trong thư mục SnowTrails (Chrome hoặc Edge)."); $("connectBtn").disabled = true; return; }
  const saved = await kvGet("dir").catch(() => null);
  if (saved) {
    try { if ((await saved.queryPermission({ mode: "readwrite" })) === "granted") { await connect(saved); return; } showConnect("", saved); return; } catch (e) { /* fall through */ }
  }
  showConnect("", null);
}

// ---------- Load / save ----------
async function readCatalogText() { return await (await S.file.getFile()).text(); }
function parseLevels(text) {
  let t = JSON.parse(text.replace(/^﻿/, ""));
  if (!Array.isArray(t)) { if (!t || !Array.isArray(t.levels)) throw new Error("File cần là danh sách level hoặc { \"schema\":1, \"levels\":[...] }."); t = t.levels; }
  return t;
}
function makeLevel(json, dirty) {
  const e = { name: json.name || "", lesson: json.lesson || "", tutorial: json.tutorial || "", difficulty: json.difficulty || "Easy", solution: json.solution || "", rows: (json.rows || []).slice() };
  return { json, e, dirty: !!dirty, undo: [], redo: [], res: null };
}
async function loadCatalog() {
  const text = await readCatalogText(); const arr = parseLevels(text);
  S.removed = false; S.loadedText = text; S.crlf = text.includes("\r\n"); S.levels = arr.map((j) => makeLevel(j, false));
  S.cur = Math.min(+localStorage.getItem("lt.cur") || 0, S.levels.length - 1); if (S.cur < 0) S.cur = 0;
  renderAll(); scheduleSolve();
}
function recordOf(lv, index) { return { id: index + 1, name: lv.e.name, lesson: lv.e.lesson, tutorial: lv.e.tutorial, difficulty: lv.e.difficulty, solution: lv.e.solution, rows: lv.e.rows }; }
function outputJson(lv, index) {
  const r = lv.res, o = {}, src = lv.json || {};
  const vals = { id: index + 1, name: lv.e.name, rows: lv.e.rows.slice(), lesson: lv.e.lesson, tutorial: lv.e.tutorial, difficulty: lv.e.difficulty,
    solution: r.route, steps: r.route.length, states: r.explored, foodCount: r.food, pushes: r.pushes, fills: r.fills };
  for (const k of Object.keys(src)) o[k] = k in vals ? vals[k] : src[k];
  for (const k of FIELD_ORDER) if (!(k in o)) o[k] = vals[k];
  return o;
}
function serialize(objs) { const t = JSON.stringify(objs, null, 2); return S.crlf ? t.replace(/\n/g, "\r\n") : t; }
function firstProblem(list) {
  for (let i = 0; i < list.length; i++) { const lv = list[i]; solveNow(lv, i); if (lv.res.status !== "solved") return i; }
  return -1;
}
async function save() {
  if (!S.file) return;
  const bad = firstProblem(S.levels);
  if (bad >= 0) { select(bad); openTab("check"); return toast2("Chưa lưu được: Lv" + (bad + 1) + " " + problemText(S.levels[bad].res)); }
  const text = serialize(S.levels.map(outputJson));
  try {
    const disk = await readCatalogText();
    if (disk !== S.loadedText && !(await confirmBox("File level đã bị sửa ở chỗ khác", "levels.json đã thay đổi từ lúc tool mở (có thể bạn sửa trong Unity). Lưu đè bằng bản trong tool?", "Lưu đè", "Hủy"))) return;
    if (disk !== text) {
      const bdir = await S.dir.getDirectoryHandle(BACKUP_DIR, { create: true });
      const stamp = new Date().toISOString().replace(/[-:]/g, "").replace("T", "-").replace(".", "-").replace("Z", "");
      const bf = await bdir.getFileHandle("levels-" + stamp + ".json", { create: true }); const bw = await bf.createWritable(); await bw.write(disk); await bw.close();
      const w = await S.file.createWritable(); await w.write(text); await w.close();
    }
    S.removed = false; S.loadedText = text; S.levels.forEach((lv, i) => { lv.json = outputJson(lv, i); lv.e.solution = lv.res.route; lv.dirty = false; });
    renderAll(); toast2("Đã lưu " + S.levels.length + " level vào game ✓  (Unity tự nhận khi bạn quay lại cửa sổ Unity)");
  } catch (e) { alertBox("Lưu thất bại", "Không ghi được file, dữ liệu trong game chưa đổi.\n" + e.message); }
}

// ---------- Solving ----------
function analyze(lv, index) {
  const rec = recordOf(lv, index); let l;
  const counts = countTiles(lv.e.rows);
  if (counts.S !== 1) return { status: "invalid", error: counts.S ? "Chỉ được có 1 điểm xuất phát." : "Chưa đặt điểm xuất phát.", step: 1 };
  if (counts.H !== 1) return { status: "invalid", error: counts.H ? "Chỉ được có 1 nhà." : "Chưa đặt nhà.", step: 1 };
  if (!counts.F) return { status: "invalid", error: "Chưa có đồ ăn nào.", step: 1 };
  if (!String(rec.name).trim()) return { status: "invalid", error: "Level cần có tên.", step: -1 };
  try { l = levelFromRecord(rec); } catch (e) { return { status: "invalid", error: e.message, step: 0 }; }
  return { status: "searching", level: l, solver: new Solver(l, initialState(l), EDITOR_LIMIT) };
}
function finish(lv, res) {
  const l = res.level, s = res.solver; res.explored = s.explored; res.food = Bits.count(l.food);
  if (s.status !== "solved") { res.status = s.status; res.solver = null; return; }
  res.shortest = s.path.length; const authored = replay(l, lv.e.solution);
  res.route = authored ? lv.e.solution : routeString(s.path); res.authored = !!authored;
  const st = replay(l, res.route); res.pushes = st.pushes; res.fills = st.fills; res.status = "solved"; res.solver = null;
}
function solveNow(lv, index) {
  if (!lv.res || lv.res.index !== index) { lv.res = analyze(lv, index); lv.res.index = index; }
  if (lv.res.status === "searching") { lv.res.solver.run(); finish(lv, lv.res); }
  return lv.res;
}
let solveTimer = 0;
function scheduleSolve() { if (!solveTimer) solveTimer = setTimeout(solveTick, 0); }
function solveTick() {
  solveTimer = 0; const until = performance.now() + 14;
  const order = [S.cur, ...S.levels.map((_, i) => i).filter((i) => i !== S.cur)];
  for (const i of order) {
    const lv = S.levels[i];
    if (!lv.res || lv.res.index !== i) { lv.res = analyze(lv, i); lv.res.index = i; }
    while (lv.res.status === "searching" && performance.now() < until) { lv.res.solver.step(3000); if (lv.res.solver.status !== "searching") { finish(lv, lv.res); updateStatus(i); } }
    if (lv.res.status === "searching") { if (i === S.cur) updateStatusBusy(); scheduleSolve(); return; }
    if (i !== S.cur) updateThumb(i);
  }
}
function invalidate(lv) { lv.res = null; scheduleSolve(); }
function problemText(res) {
  if (!res) return "đang kiểm tra…";
  if (res.status === "invalid") return res.error;
  if (res.status === "nosolution") return "Không có cách thắng nếu không dùng booster.";
  if (res.status === "limit") return "Màn quá phức tạp để kiểm tra (trên 1 triệu trạng thái).";
  if (res.status === "searching") return "đang giải thử…";
  return "";
}
function countTiles(rows) { const c = { ".": 0, "~": 0, S: 0, H: 0, F: 0, "#": 0, O: 0, arrows: 0 }; for (const r of rows) for (const ch of r) { if (ARROW_GLYPH[ch]) c.arrows++; else c[ch]++; } return c; }

// ---------- Editing ----------
function pushUndo(lv) { lv.undo.push(snap(lv.e)); if (lv.undo.length > 200) lv.undo.shift(); lv.redo = []; }
function changed(lv) { lv.dirty = true; invalidate(lv); renderBoard(); renderSide(); updateThumb(S.cur); updateSteps(); }
function edit(fn, record = true) { const lv = curLevel(); if (record) pushUndo(lv); fn(lv.e); changed(lv); }
function undo() { const lv = curLevel(); if (!lv.undo.length) return; lv.redo.push(snap(lv.e)); lv.e = JSON.parse(lv.undo.pop()); lv.dirty = true; invalidate(lv); renderAll(); }
function redo() { const lv = curLevel(); if (!lv.redo.length) return; lv.undo.push(snap(lv.e)); lv.e = JSON.parse(lv.redo.pop()); lv.dirty = true; invalidate(lv); renderAll(); }
function setCell(e, x, y, ch) { const a = e.rows[y].split(""); a[x] = ch; e.rows[y] = a.join(""); }
function paint(x, y, ch, rightClick) {
  const lv = curLevel(), cur = lv.e.rows[y][x];
  if (!rightClick && ARROW_GLYPH[ch] && ARROW_GLYPH[cur] && !S.painting) ch = "^>v<"["^>v<".indexOf(cur) + 1 & 3];
  if (cur === ch) return;
  if (!S.strokeSaved) { pushUndo(lv); S.strokeSaved = true; }
  if (ch === "S" || ch === "H") lv.e.rows = lv.e.rows.map((r) => r.split(ch).join("."));
  setCell(lv.e, x, y, ch); changed(lv);
}
function resize(w, h) {
  w = Math.max(2, Math.min(6, w)); h = Math.max(2, Math.min(6, h)); const e = curLevel().e;
  if (w === e.rows[0].length && h === e.rows.length) return;
  edit((e) => { const out = []; for (let y = 0; y < h; y++) { let r = ""; for (let x = 0; x < w; x++) r += (e.rows[y] && e.rows[y][x]) || "."; out.push(r); } e.rows = out; });
}
function shift(dx, dy) {
  edit((e) => { const W = e.rows[0].length, H = e.rows.length, out = []; for (let y = 0; y < H; y++) { let r = ""; for (let x = 0; x < W; x++) { const sx = x - dx, sy = y - dy; r += sx >= 0 && sx < W && sy >= 0 && sy < H ? e.rows[sy][sx] : "."; } out.push(r); } e.rows = out; });
}

// ---------- Rendering: board ----------
function cellSize(stage, W, H) { const r = stage.getBoundingClientRect(); return Math.max(40, Math.min(112, Math.floor(Math.min((r.width - 60) / W, (r.height - 40) / H)))); }
function boardHtml(rows, cs, opt) {
  const W = rows[0].length, H = rows.length, ch = opt.character || 0; let html = "";
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    const i = y * W + x; let c = rows[y][x];
    const st = opt.state, melted = st && Bits.has(st.melted, i);
    const empty = c === "~" || melted;
    let obj = "", extra = "";
    if (st) { // play view uses the live board state instead of authored objects
      if (c === "F" || c === "O" || c === "S") c = ".";
      if (Bits.has(st.food, i)) c = "F"; if (Bits.has(st.balls, i)) c = c === "F" ? c : "O";
      if (melted && ARROW_GLYPH[c]) c = ".";
    }
    if (c === "#") obj = spriteHtml(SPRITES.rock, cs * 0.94);
    else if (c === "F") obj = spriteHtml(foodDef(ch), cs * 0.74);
    else if (c === "H") obj = spriteHtml(SPRITES["home" + ch], cs * 0.96);
    else if (c === "O") obj = spriteHtml(SPRITES.snowball, cs * 0.76);
    else if (c === "S") { obj = spriteHtml(animalDef(ch, Dir.Right), cs * 0.86); extra += `<div class="tag">BẮT ĐẦU</div>`; }
    if (ARROW_GLYPH[c] && !empty) extra += `<div class="arrow" style="font-size:${cs * 0.5}px">${ARROW_GLYPH[c]}</div>`;
    if (opt.nums && opt.nums[i]) extra += `<div class="num">${opt.nums[i].join(",")}</div>`;
    if (opt.coords) extra += `<div class="coord">${String.fromCharCode(65 + x)}${y + 1}</div>`;
    html += `<div class="cell${opt.meltNow === i ? " melt" : ""}" data-i="${i}" data-x="${x}" data-y="${y}" style="width:${cs}px;height:${cs}px"><div class="tile" style="background-image:url('${ART}Native/${empty ? "tile-empty" : "tile-ice"}.png')"></div><div class="obj">${obj}</div>${extra}</div>`;
  }
  return html;
}
function routeNumbers(lv) {
  const r = lv.res; if (!S.showRoute || !r || r.status !== "solved") return null;
  const nums = {}; let b = initialState(r.level), n = 0;
  for (const c of r.route) { const m = tryMove(r.level, b, DIR_CHARS.indexOf(c)); if (!m.valid) break; n++; (nums[m.to] = nums[m.to] || []).push(n); b = m.next; }
  return nums;
}
function renderBoard() {
  const lv = curLevel(); if (!lv) return; const rows = lv.e.rows, W = rows[0].length, H = rows.length, cs = cellSize($("stage"), W, H);
  const b = $("board"); b.classList.add("editing"); b.style.gridTemplateColumns = `repeat(${W},${cs}px)`;
  b.innerHTML = boardHtml(rows, cs, { nums: routeNumbers(lv), coords: true, character: 0 });
  $("sizeChip").textContent = `Lv${S.cur + 1} · ${W}×${H}`;
}

// ---------- Rendering: panels ----------
function renderLibrary() {
  const info = STEP_INFO[S.step], e = curLevel().e, c = countTiles(e.rows);
  $("libTitle").innerHTML = `${S.step + 1}. ${info.title}<small>${info.sub}</small>`;
  let html = "";
  if (S.step === 0) {
    const W = e.rows[0].length, H = e.rows.length;
    html += `<div class="group">Kích thước</div><div class="sizebox">
      <span>Ngang</span><div class="stepperctl"><button data-size="-1,0">−</button><b>${W}</b><button data-size="1,0">+</button></div>
      <span>Dọc</span><div class="stepperctl"><button data-size="0,-1">−</button><b>${H}</b><button data-size="0,1">+</button></div></div>
      <div class="presets">${["4×4", "5×4", "5×5", "5×6", "6×5", "6×6"].map((p) => `<button data-preset="${p}">${p}</button>`).join("")}</div>
      <div class="group">Dịch cả bàn</div><div class="presets"><button data-shift="0,-1">↑</button><button data-shift="0,1">↓</button><button data-shift="-1,0">←</button><button data-shift="1,0">→</button><button data-fill="1">Tô băng toàn bộ</button></div>`;
  }
  html += `<div class="group">${S.step === 0 ? "Loại ô" : S.step === 1 ? "Vật phẩm" : "Chướng ngại"}</div><div class="tools">`;
  TOOLS.forEach((t, k) => {
    if (t.step !== S.step) return; const n = TOOLS.filter((x) => x.step === S.step).indexOf(t);
    const on = S.tool[S.step] === n ? " on" : "", cnt = ARROW_GLYPH[t.ch] ? "" : c[t.ch] ? "×" + c[t.ch] : "";
    html += `<button class="tool${on}" data-tool="${n}" title="${t.desc}"><span class="key">${n + 1}</span><span class="cnt">${cnt}</span><span class="art">${toolArt(t.ch, 50)}</span><span class="name">${t.name}</span></button>`;
  });
  html += `</div>`;
  $("library").innerHTML = html;
  const tool = stepTools()[S.tool[S.step]];
  $("libHelp").innerHTML = `<b>${tool.name}:</b> ${tool.desc}<br><br>${info.help}`;
}
function toolArt(ch, size) {
  const tile = (img, inner) => `<div style="width:${size}px;height:${size}px;position:relative;background:url('${ART}Native/${img}.png') center/100% 100%;display:grid;place-items:center">${inner || ""}</div>`;
  if (ch === ".") return tile("tile-ice"); if (ch === "~") return tile("tile-empty");
  if (ch === "S") return tile("tile-ice", spriteHtml(animalDef(0, Dir.Right), size * 0.86));
  if (ch === "H") return spriteHtml(SPRITES.home0, size);
  if (ch === "F") return spriteHtml(SPRITES.fish, size * 0.9);
  if (ch === "#") return spriteHtml(SPRITES.rock, size);
  if (ch === "O") return spriteHtml(SPRITES.snowball, size * 0.85);
  return tile("tile-ice", `<b style="font-size:${size * 0.5}px;color:#0b5aa0">${ARROW_GLYPH[ch]}</b>`);
}
const stepTools = () => TOOLS.filter((t) => t.step === S.step);
function renderSide() {
  const lv = curLevel(), e = lv.e, c = countTiles(e.rows), W = e.rows[0].length, H = e.rows.length;
  const rows = [
    ["F", "Đồ ăn", "phải nhặt hết", c.F], ["#", "Đá", "chặn đường", c["#"]], ["O", "Cầu tuyết", "đẩy để lấp băng", c.O],
    ["^", "Mũi tên", "giới hạn hướng rời", c.arrows], ["~", "Hố", "không có băng", c["~"]], [".", "Ô băng", "ô đi được", c["."] + c.S + c.F + c.O + c.arrows],
  ];
  const total = c.F + c["#"] + c.O + c.arrows, colors = { F: "#f08a24", "#": "#8a8f98", O: "#dfe9f3", "^": "#2f7cf6" };
  let html = `<div class="bigline"><span class="big">${W}×${H}</span><span class="note">${c.F} đồ ăn · ${total - c.F} chướng ngại</span></div>`;
  html += `<div class="bar">${["F", "#", "O", "^"].map((k) => { const n = k === "^" ? c.arrows : c[k]; return n ? `<i style="flex:${n};background:${colors[k]}"></i>` : ""; }).join("")}</div>`;
  html += `<p class="note">Bấm 1 dòng để xem các ô đó trên bàn.</p>`;
  for (const [ch, name, sub, n] of rows) html += `<div class="row" data-find="${ch}"><span class="ic">${toolArt(ch, 28)}</span><span class="t"><b>${name}</b><small>${sub}</small></span><span class="n">${n}</span></div>`;
  $("tab-items").innerHTML = html;
  $("fId").value = "Lv" + (S.cur + 1) + "  (ID " + (S.cur + 1) + ")";
  if (document.activeElement !== $("fName")) $("fName").value = e.name;
  if (document.activeElement !== $("fLesson")) $("fLesson").value = e.lesson;
  $("fTut").value = e.tutorial || "";
  [...$("fDiff").children].forEach((b) => b.classList.toggle("on", b.dataset.v === e.difficulty));
  renderCheck();
}
function renderCheck() {
  const lv = curLevel(), r = lv.res, c = countTiles(lv.e.rows);
  const item = (cls, text) => `<div class="check ${cls}"><i>${cls === "ok" ? "✓" : cls === "bad" ? "✗" : cls === "warn" ? "!" : "…"}</i><span>${text}</span></div>`;
  let html = "";
  html += item(c.S === 1 ? "ok" : "bad", c.S === 1 ? "Có 1 điểm xuất phát" : c.S ? "Đang có " + c.S + " điểm xuất phát (chỉ được 1)" : "Chưa đặt điểm xuất phát");
  html += item(c.H === 1 ? "ok" : "bad", c.H === 1 ? "Có 1 nhà" : c.H ? "Đang có " + c.H + " nhà (chỉ được 1)" : "Chưa đặt nhà");
  html += item(c.F ? "ok" : "bad", c.F ? c.F + " đồ ăn" : "Chưa có đồ ăn");
  if (!r || r.status === "searching") html += item("wait", "Đang giải thử…");
  else if (r.status === "invalid") { if (c.S === 1 && c.H === 1 && c.F) html += item("bad", r.error); }
  else if (r.status === "solved") {
    html += item("ok", "Giải được, không cần booster");
    html += item(r.explored > HINT_LIMIT ? "warn" : "ok", r.explored > HINT_LIMIT ? "Gợi ý (Hint) trong game có thể không tìm ra đường từ đầu màn (quá 120.000 trạng thái)" : "Gợi ý trong game tìm được đường");
    html += `<div class="stats"><div class="stat"><b>${r.route.length}</b><small>bước${r.authored && r.route.length !== r.shortest ? " (ngắn nhất " + r.shortest + ")" : ""}</small></div><div class="stat"><b>${r.explored.toLocaleString("vi")}</b><small>trạng thái (độ rối)</small></div><div class="stat"><b>${r.pushes}</b><small>lần đẩy cầu tuyết</small></div><div class="stat"><b>${r.fills}</b><small>lần lấp băng</small></div></div>`;
    html += `<div class="note">Đường đi${r.authored ? " đã lưu" : " ngắn nhất"} (U lên · D xuống · L trái · R phải):</div><div class="route">${r.route}</div>`;
    html += `<button class="btn small" id="toggleRoute">${S.showRoute ? "Ẩn" : "Hiện"} đường đi trên bàn</button> <button class="btn small" id="watchRoute">▶ Xem chơi mẫu</button>`;
  } else html += item("bad", problemText(r));
  $("tab-check").innerHTML = html;
  const t = $("toggleRoute"); if (t) t.onclick = () => setRoute(!S.showRoute);
  const w = $("watchRoute"); if (w) w.onclick = () => { openPlay(); playAuto(); };
}
function updateStatusBusy() { const p = $("statusPill"); p.className = "pill busy"; p.textContent = "… đang giải thử"; }
function updateStatus(i) {
  if (i !== undefined && i !== S.cur) { updateThumb(i); return; }
  const r = curLevel().res, p = $("statusPill");
  if (!r || r.status === "searching") return updateStatusBusy();
  if (r.status === "solved") { p.className = "pill ok"; p.textContent = `✓ Giải được · ${r.route.length} bước`; }
  else { p.className = "pill bad"; p.textContent = "⚠ " + problemText(r); }
  p.title = p.textContent;
  renderCheck(); updateThumb(S.cur); updateSteps(); if (S.showRoute) renderBoard();
  const dirty = anyDirty(); $("saveBtn").innerHTML = (dirty ? "● Lưu" : "Lưu") + " <kbd>Ctrl+S</kbd>";
}
function updateSteps() {
  const e = curLevel().e, c = countTiles(e.rows), r = curLevel().res;
  $("step0sub").textContent = `${e.rows[0].length}×${e.rows.length}${c["~"] ? " · " + c["~"] + " hố" : ""}`;
  $("step1sub").textContent = `${c.F} đồ ăn`;
  $("step2sub").textContent = `${c["#"] + c.O + c.arrows} chướng ngại`;
  const ok = [true, c.S === 1 && c.H === 1 && c.F > 0, !!r && r.status === "solved"];
  document.querySelectorAll(".step").forEach((b, k) => { b.classList.toggle("on", k === S.step); b.classList.toggle("ok", ok[k]); b.classList.toggle("bad", !ok[k] && !(k === 2 && (!r || r.status === "searching"))); });
}
function renderPicker() {
  const sel = $("levelSelect"); sel.innerHTML = S.levels.map((lv, i) => `<option value="${i}">${lv.dirty ? "● " : ""}Lv${i + 1} · ${esc(lv.e.name)} · ${lv.e.rows[0].length}×${lv.e.rows.length} · ${diffVi(lv.e.difficulty)}</option>`).join("");
  sel.value = S.cur;
}
const diffVi = (d) => ({ Easy: "Dễ", Medium: "Vừa", Hard: "Khó" }[d] || d);
const esc = (s) => String(s).replace(/[&<>"]/g, (m) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;" }[m]));

// ---------- Bottom strip ----------
const THUMB_COLORS = { ".": "#cfeefc", "~": "#18263d", "#": "#7d828c", S: "#1fa463", H: "#f3c64b", F: "#f08a24", O: "#ffffff", "^": "#5aa4ff", v: "#5aa4ff", "<": "#5aa4ff", ">": "#5aa4ff" };
function drawThumb(canvas, rows) {
  const W = rows[0].length, H = rows.length, px = 132, cs = Math.floor(px / Math.max(W, H)), ox = (px - cs * W) / 2, oy = (px - cs * H) / 2;
  canvas.width = px; canvas.height = px; const g = canvas.getContext("2d"); g.fillStyle = "#0e2440"; g.fillRect(0, 0, px, px);
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const ch = rows[y][x]; g.fillStyle = ch === "~" ? THUMB_COLORS["~"] : THUMB_COLORS["."]; g.fillRect(ox + x * cs + 1, oy + y * cs + 1, cs - 2, cs - 2); if (ch !== "." && ch !== "~") { g.fillStyle = THUMB_COLORS[ch]; const m = ch === "#" ? 2 : cs * 0.22; g.beginPath(); if (ch === "O" || ch === "F") g.arc(ox + x * cs + cs / 2, oy + y * cs + cs / 2, cs / 2 - m, 0, 7); else g.rect(ox + x * cs + m, oy + y * cs + m, cs - 2 * m, cs - 2 * m); g.fill(); } }
}
function renderThumbs() {
  const box = $("thumbs"); box.innerHTML = "";
  S.levels.forEach((lv, i) => {
    const d = document.createElement("div"); d.className = "thumb"; d.draggable = true; d.dataset.i = i;
    d.innerHTML = `<canvas></canvas><div class="lbl"><span>Lv${i + 1}</span><span class="d"></span></div>`;
    d.onclick = () => select(i);
    d.ondragstart = (ev) => { S.dragFrom = i; ev.dataTransfer.effectAllowed = "move"; };
    d.ondragover = (ev) => { ev.preventDefault(); d.classList.add("dragover"); };
    d.ondragleave = () => d.classList.remove("dragover");
    d.ondrop = (ev) => { ev.preventDefault(); d.classList.remove("dragover"); moveLevel(S.dragFrom, i); };
    box.appendChild(d); updateThumb(i);
  });
  const add = document.createElement("div"); add.className = "thumb add"; add.innerHTML = "+<br>Level mới"; add.onclick = newLevel;
  add.ondragover = (ev) => ev.preventDefault(); add.ondrop = (ev) => { ev.preventDefault(); moveLevel(S.dragFrom, S.levels.length); };
  box.appendChild(add); $("stripCount").textContent = S.levels.length + " level";
}
function updateThumb(i) {
  const d = $("thumbs").children[i], lv = S.levels[i]; if (!d || !lv) return;
  drawThumb(d.querySelector("canvas"), lv.e.rows);
  const r = lv.res; d.classList.toggle("on", i === S.cur); d.classList.toggle("dirty", lv.dirty); d.classList.toggle("bad", !!r && r.status !== "solved" && r.status !== "searching");
  d.querySelector(".d").style.background = { Easy: "#1fa463", Medium: "#f5a524", Hard: "#e5484d" }[lv.e.difficulty] || "#888";
  d.title = `Lv${i + 1} · ${lv.e.name} · ${diffVi(lv.e.difficulty)}${r && r.status === "solved" ? " · " + r.route.length + " bước" : r ? " · " + problemText(r) : ""}`;
}
function renumberName(lv, from, to) { if (/^Lv\d+$/.test(lv.e.name) && lv.e.name === "Lv" + (from + 1)) lv.e.name = "Lv" + (to + 1); }
function reindex(oldIndexOf) { S.levels.forEach((lv, i) => { const was = oldIndexOf.get(lv); if (was !== i) { renumberName(lv, was, i); lv.dirty = true; invalidate(lv); } }); }
function moveLevel(from, to) {
  if (from < 0 || from === to || from + 1 === to) return; const before = new Map(S.levels.map((l, i) => [l, i])), cur = curLevel();
  const [lv] = S.levels.splice(from, 1); S.levels.splice(to > from ? to - 1 : to, 0, lv); reindex(before);
  S.cur = S.levels.indexOf(cur); renderAll(); toast2("Đã đổi thứ tự, ID chạy lại theo thứ tự mới. Lưu ý: quà mở booster/tutorial trong game gắn với Lv2, 4, 6, 7, 9, 15. Nhớ bấm Lưu.");
}
function newLevel() {
  const n = S.levels.length + 1;
  S.levels.push(makeLevel({ name: "Lv" + n, rows: ["S....", ".....", "..F..", ".....", "....H"], lesson: "", tutorial: "", difficulty: "Easy", solution: "" }, true));
  S.levels[n - 1].json = null; select(n - 1); setStep(0);
}
function duplicate() {
  const src = curLevel(), n = S.levels.length + 1, copy = makeLevel(JSON.parse(JSON.stringify(src.json || {})), true);
  copy.e = JSON.parse(snap(src.e)); copy.e.name = "Lv" + n; copy.json = null; S.levels.push(copy); select(n - 1); toast2("Đã nhân bản thành Lv" + n);
}
async function deleteLevel() {
  if (S.levels.length <= 1) return;
  const i = S.cur, tail = S.levels.length - 1 - i;
  if (!(await confirmBox("Xóa Lv" + (i + 1) + "?", tail ? `Các level phía sau (${tail} level) sẽ lùi lên 1 số. Chỉ thật sự mất khi bạn bấm Lưu.` : "Chỉ thật sự mất khi bạn bấm Lưu.", "Xóa", "Hủy"))) return;
  const before = new Map(S.levels.map((l, k) => [l, k])); S.levels.splice(i, 1); reindex(before); S.removed = true;
  S.cur = Math.min(i, S.levels.length - 1); renderAll();
}

// ---------- Selection, steps, tabs ----------
function select(i) { S.cur = Math.max(0, Math.min(S.levels.length - 1, i)); localStorage.setItem("lt.cur", S.cur); renderAll(); scheduleSolve(); }
function setStep(k) { S.step = k; renderLibrary(); updateSteps(); }
function setRoute(on) { S.showRoute = on; $("viewNormal").classList.toggle("on", !on); $("viewRoute").classList.toggle("on", on); renderBoard(); renderCheck(); }
function openTab(name) { document.querySelectorAll("#tabs button").forEach((b) => b.classList.toggle("on", b.dataset.tab === name)); ["items", "info", "check"].forEach((t) => $("tab-" + t).classList.toggle("hidden", t !== name)); }
function renderAll() { if (!S.levels.length) return; renderPicker(); renderLibrary(); renderBoard(); renderSide(); renderThumbs(); updateSteps(); updateStatus(); }
function flash(ch) {
  const rows = curLevel().e.rows, W = rows[0].length;
  document.querySelectorAll("#board .cell").forEach((el) => { const i = +el.dataset.i, c = rows[Math.floor(i / W)][i % W]; const hit = ch === "^" ? !!ARROW_GLYPH[c] : ch === "." ? c !== "~" && c !== "#" && c !== "H" : c === ch; el.classList.remove("flash"); if (hit) { void el.offsetWidth; el.classList.add("flash"); } });
}

// ---------- Board input ----------
function cellFromEvent(ev) { const el = ev.target.closest && ev.target.closest("#board .cell"); return el ? { x: +el.dataset.x, y: +el.dataset.y } : null; }
$("board").addEventListener("mousedown", (ev) => {
  const c = cellFromEvent(ev); if (!c) return; ev.preventDefault();
  S.strokeSaved = false; S.button = ev.button; const tool = stepTools()[S.tool[S.step]];
  paint(c.x, c.y, ev.button === 2 ? "." : tool.ch, ev.button === 2); S.painting = !(tool.ch === "S" || tool.ch === "H") || ev.button === 2;
});
$("board").addEventListener("mouseover", (ev) => {
  if (!S.painting || !(ev.buttons & 1 || ev.buttons & 2)) return; const c = cellFromEvent(ev); if (!c) return;
  const tool = stepTools()[S.tool[S.step]]; paint(c.x, c.y, S.button === 2 ? "." : tool.ch, S.button === 2);
});
window.addEventListener("mouseup", () => { S.painting = false; S.strokeSaved = false; });
$("board").addEventListener("contextmenu", (ev) => ev.preventDefault());

// ---------- Play test ----------
const P = { ch: +(localStorage.getItem("lt.char") || 0), l: null, b: null, hist: [], auto: 0, done: false, last: null };
const REASONS = { "Already home": "Đã về nhà rồi", "Follow the arrow": "Ô mũi tên: chỉ rời theo hướng mũi tên", "Edge of the ice": "Hết bàn rồi", "A rock blocks this way": "Đá chắn đường", "There is no ice here": "Không có băng ở đó", "Collect all food first": "Nhặt hết đồ ăn trước đã", "The snowball cannot move": "Cầu tuyết không đẩy được" };
function openPlay() {
  const lv = curLevel(), r = solveNow(lv, S.cur);
  if (r.status === "invalid") { toast2("Chưa chơi thử được: " + r.error); return false; }
  P.l = r.level; $("play").classList.remove("hidden"); $("playTitle").textContent = `Chơi thử · Lv${S.cur + 1} ${lv.e.name}`;
  $("chars").innerHTML = AVATARS.map((a, k) => `<button data-ch="${k}" title="${CHAR_NAMES[k]}" class="${k === P.ch ? "on" : ""}"><img src="${ART}${a}"></button>`).join("");
  restart(); return true;
}
function closePlay() { stopAuto(); $("play").classList.add("hidden"); $("banner").classList.add("hidden"); }
function restart() { stopAuto(); P.last = null; P.b = initialState(P.l); P.hist = []; P.done = false; $("banner").classList.add("hidden"); renderPlay(); }
function renderPlay(meltAt) {
  const lv = curLevel(), rows = lv.e.rows, W = rows[0].length, H = rows.length, cs = cellSize($("playStage"), W, H), b = $("playBoard");
  b.classList.remove("editing"); b.style.gridTemplateColumns = `repeat(${W},${cs}px)`;
  b.innerHTML = boardHtml(rows, cs, { state: P.b, character: P.ch, meltNow: meltAt });
  const x = P.b.player % W, y = Math.floor(P.b.player / W), def = animalDef(P.ch, P.b.facing), size = cs * 0.92;
  const actor = document.createElement("div"); actor.className = "actor"; actor.innerHTML = spriteHtml(def, size);
  const s = Math.min(size / def[5], size / def[6]); actor.style.left = 10 + x * cs + (cs - def[5] * s) / 2 + "px"; actor.style.top = 10 + y * cs + cs - def[6] * s - cs * 0.06 + "px";
  if (P.last != null) { actor.style.transition = "none"; const lx = P.last % W, ly = Math.floor(P.last / W); actor.style.left = 10 + lx * cs + (cs - def[5] * s) / 2 + "px"; actor.style.top = 10 + ly * cs + cs - def[6] * s - cs * 0.06 + "px"; b.appendChild(actor); void actor.offsetWidth; actor.style.transition = ""; actor.style.left = 10 + x * cs + (cs - def[5] * s) / 2 + "px"; actor.style.top = 10 + y * cs + cs - def[6] * s - cs * 0.06 + "px"; P.last = null; }
  else b.appendChild(actor);
  const total = Bits.count(P.l.food), left = Bits.count(P.b.food);
  $("playFood").innerHTML = `${spriteHtml(foodDef(P.ch), 16)} ${total - left}/${total}`; $("playFood").style.display = "inline-flex"; $("playFood").style.gap = "6px"; $("playFood").style.alignItems = "center";
  $("playMoves").textContent = P.b.moves + " bước";
  $("pUndo").disabled = !P.hist.length;
}
function attempt(d) {
  if (P.done) return; const m = tryMove(P.l, P.b, d);
  if (!m.valid) { toast(REASONS[m.reason] || m.reason); return; }
  P.hist.push(P.b); P.last = m.from; P.b = m.next; renderPlay(m.from);
  if (m.won) { P.done = true; stopAuto(); banner("Về nhà rồi! 🎉", `Thắng sau ${P.b.moves} bước${curLevel().res && curLevel().res.route ? " · lời giải ngắn nhất " + curLevel().res.shortest + " bước" : ""}.`, true); }
  else if (!canMove(P.l, P.b)) { P.done = true; stopAuto(); banner("Hết đường rồi 😵", "Không còn nước đi hợp lệ. Trong game đây là thua.", false); }
}
function pUndo() { if (!P.hist.length) return; stopAuto(); P.last = null; P.b = P.hist.pop(); P.done = false; $("banner").classList.add("hidden"); renderPlay(); }
function hint() {
  const s = new Solver(P.l, P.b, HINT_LIMIT); s.run();
  if (s.status !== "solved") return toast(s.status === "nosolution" ? "Từ chỗ này không thắng được nữa — Undo hoặc chơi lại" : "Không tìm được gợi ý");
  const d = s.path[0]; toast("Gợi ý: đi " + ["lên ↑", "xuống ↓", "sang trái ←", "sang phải →"][d] + ` (còn ${s.path.length} bước)`);
}
function playAuto() { restart(); const route = curLevel().res && curLevel().res.route; if (!route) return; let k = 0; P.auto = setInterval(() => { if (k >= route.length || P.done) return stopAuto(); attempt(DIR_CHARS.indexOf(route[k++])); }, 380); }
function stopAuto() { if (P.auto) clearInterval(P.auto); P.auto = 0; }
function banner(title, text, won) {
  const el = $("banner"); el.classList.remove("hidden");
  el.innerHTML = `<h2>${title}</h2><p>${text}</p>${won ? "" : `<button class="btn ghost" id="bUndo">↶ Undo</button>`}<button class="btn ghost" id="bRestart">↻ Chơi lại</button><button class="btn" id="bBack">Quay lại sửa</button>`;
  if (!won) $("bUndo").onclick = pUndo; $("bRestart").onclick = restart; $("bBack").onclick = closePlay;
}
let toastTimer = 0;
function toast(t) { const el = $("toast"); el.textContent = t; el.classList.remove("hidden"); clearTimeout(toastTimer); toastTimer = setTimeout(() => el.classList.add("hidden"), 1700); }
$("playBoard").addEventListener("mousedown", (ev) => { P.down = { x: ev.clientX, y: ev.clientY, cell: cellFromPlay(ev) }; });
window.addEventListener("mouseup", (ev) => {
  if (!P.down || $("play").classList.contains("hidden")) { P.down = null; return; }
  const dx = ev.clientX - P.down.x, dy = ev.clientY - P.down.y, cell = P.down.cell; P.down = null;
  if (Math.max(Math.abs(dx), Math.abs(dy)) > 24) return attempt(Math.abs(dx) > Math.abs(dy) ? (dx > 0 ? Dir.Right : Dir.Left) : dy > 0 ? Dir.Down : Dir.Up);
  if (cell >= 0) for (let d = 0; d < 4; d++) if (neighbor(P.l, P.b.player, d) === cell) return attempt(d);
});
function cellFromPlay(ev) { const el = ev.target.closest && ev.target.closest("#playBoard .cell"); return el ? +el.dataset.i : -1; }
$("chars").addEventListener("click", (ev) => { const b = ev.target.closest("button"); if (!b) return; P.ch = +b.dataset.ch; localStorage.setItem("lt.char", P.ch); document.querySelectorAll("#chars button").forEach((x) => x.classList.toggle("on", x === b)); renderPlay(); });
$("pUndo").onclick = pUndo; $("pRestart").onclick = restart; $("pHint").onclick = hint; $("pSolve").onclick = playAuto; $("pExit").onclick = closePlay;

// ---------- Import / export ----------
function packText(objs) { return serialize({ schema: 1, levels: objs }); }
async function exportLevels(all) {
  const list = all ? S.levels.map((_, i) => i) : [S.cur];
  for (const i of list) { const r = solveNow(S.levels[i], i); if (r.status !== "solved") { select(i); return toast2("Lv" + (i + 1) + " chưa xuất được: " + problemText(r)); } }
  const text = packText(list.map((i) => outputJson(S.levels[i], i))), name = all ? "snowtrails-levels.json" : `snowtrails-lv${S.cur + 1}.json`;
  try {
    if (window.showSaveFilePicker) { const h = await showSaveFilePicker({ suggestedName: name, types: [{ description: "Level JSON", accept: { "application/json": [".json"] } }] }); const w = await h.createWritable(); await w.write(text); await w.close(); }
    else { const a = document.createElement("a"); a.href = URL.createObjectURL(new Blob([text], { type: "application/json" })); a.download = name; a.click(); }
    toast2("Đã xuất " + list.length + " level. File này cũng nhập được bằng Debug › Import JSON trên điện thoại.");
  } catch (e) { if (e.name !== "AbortError") alertBox("Xuất thất bại", e.message); }
}
async function importFile(file) {
  let incoming; try { incoming = parseLevels(await file.text()); if (!incoming.length) throw new Error("File không có level nào."); } catch (e) { return alertBox("Không đọc được file", e.message); }
  const plan = [], count = S.levels.length; let added = 0; const used = new Set();
  for (let k = 0; k < incoming.length; k++) {
    const src = incoming[k], sid = Number.isInteger(src && src.id) ? src.id : 0, replace = sid >= 1 && sid <= count && !used.has(sid);
    const target = replace ? sid - 1 : count + added, lv = makeLevel(Object.assign({}, src), true); if (!lv.e.name || !String(lv.e.name).trim() || (!replace && /^Lv\d+$/.test(lv.e.name))) lv.e.name = "Lv" + (target + 1);
    const r = solveNow(lv, target);
    if (r.status !== "solved") { plan.push({ ok: false, text: `${esc(src && src.name || "#" + (k + 1))}: ${esc(problemText(r))}` }); continue; }
    if (replace) used.add(sid); else added++;
    plan.push({ ok: true, lv, target, replace, text: replace ? `Thay Lv${sid} bằng “${esc(lv.e.name)}”` : `Thêm “${esc(lv.e.name)}” thành Lv${target + 1}` });
  }
  const okItems = plan.filter((p) => p.ok);
  const body = `<div class="list">${plan.map((p) => `<div class="${p.ok ? "" : "err"}">${p.ok ? "✓" : "✗ Bỏ qua"} ${p.text}</div>`).join("")}</div><p class="note">Level trùng ID sẽ bị thay; level mới nối vào cuối. Chỉ ghi vào game khi bạn bấm Lưu.</p>`;
  if (!okItems.length) return alertBox("Không có level hợp lệ để nhập", body, true);
  if (!(await confirmBox("Nhập " + okItems.length + " level", body, "Nhập", "Hủy", true))) return;
  for (const p of okItems) { if (p.replace) { const old = S.levels[p.target]; pushUndo(old); old.e = p.lv.e; old.dirty = true; invalidate(old); } else { p.lv.json = Object.assign({}, p.lv.json); S.levels.push(p.lv); } }
  select(okItems[0].target); toast2("Đã nhập. Bấm Lưu để ghi vào game.");
}

// ---------- Dialogs ----------
function confirmBox(title, text, yes, no, html) {
  return new Promise((ok) => {
    $("modal").classList.remove("hidden");
    $("modalCard").innerHTML = `<h2>${esc(title)}</h2><div>${html ? text : esc(text).replace(/\n/g, "<br>")}</div><div class="actions">${no ? `<button class="btn" id="mNo">${no}</button>` : ""}<button class="btn blue" id="mYes">${yes}</button></div>`;
    const done = (v) => { $("modal").classList.add("hidden"); ok(v); };
    $("mYes").onclick = () => done(true); if (no) $("mNo").onclick = () => done(false);
  });
}
const alertBox = (title, text, html) => confirmBox(title, text, "OK", null, html);
let toast2Timer = 0;
function toast2(t) {
  let el = $("toast2"); if (!el) { el = document.createElement("div"); el.id = "toast2"; el.className = "toast"; el.style.position = "fixed"; el.style.top = "66px"; el.style.zIndex = 60; document.body.appendChild(el); }
  el.textContent = t; el.classList.remove("hidden"); clearTimeout(toast2Timer); toast2Timer = setTimeout(() => el.classList.add("hidden"), 3200);
}

// ---------- Wiring ----------
$("stepper").addEventListener("click", (ev) => { const b = ev.target.closest(".step"); if (b) setStep(+b.dataset.step); });
$("library").addEventListener("click", (ev) => {
  const t = ev.target.closest("[data-tool]"); if (t) { S.tool[S.step] = +t.dataset.tool; renderLibrary(); return; }
  const e = curLevel().e, W = e.rows[0].length, H = e.rows.length;
  const s = ev.target.closest("[data-size]"); if (s) { const [dx, dy] = s.dataset.size.split(",").map(Number); resize(W + dx, H + dy); renderLibrary(); return; }
  const p = ev.target.closest("[data-preset]"); if (p) { const [w, h] = p.dataset.preset.split("×").map(Number); resize(w, h); renderLibrary(); return; }
  const sh = ev.target.closest("[data-shift]"); if (sh) { const [dx, dy] = sh.dataset.shift.split(",").map(Number); shift(dx, dy); return; }
  if (ev.target.closest("[data-fill]")) edit((e) => { e.rows = e.rows.map((r) => ".".repeat(r.length)); });
});
$("tab-items").addEventListener("click", (ev) => { const r = ev.target.closest("[data-find]"); if (r) flash(r.dataset.find); });
$("tabs").addEventListener("click", (ev) => { const b = ev.target.closest("button"); if (b) openTab(b.dataset.tab); });
$("statusPill").onclick = () => openTab("check");
$("viewNormal").onclick = () => setRoute(false); $("viewRoute").onclick = () => setRoute(true);
$("prevLevel").onclick = () => select(S.cur - 1); $("nextLevel").onclick = () => select(S.cur + 1);
$("levelSelect").onchange = (ev) => select(+ev.target.value);
$("undoBtn").onclick = undo; $("redoBtn").onclick = redo;
$("playBtn").onclick = openPlay; $("saveBtn").onclick = save;
$("dupBtn").onclick = duplicate; $("delBtn").onclick = deleteLevel;
$("menuBtn").onclick = (ev) => { ev.stopPropagation(); $("menu").classList.toggle("open"); };
document.addEventListener("click", () => $("menu").classList.remove("open"));
$("menu").addEventListener("click", async (ev) => {
  const a = ev.target.closest("button"); if (!a) return; $("menu").classList.remove("open");
  if (a.dataset.act === "import") $("importFile").click();
  if (a.dataset.act === "exportOne") exportLevels(false);
  if (a.dataset.act === "exportAll") exportLevels(true);
  if (a.dataset.act === "reload") { if (!anyDirty() || (await confirmBox("Tải lại?", "Bỏ các thay đổi chưa lưu và đọc lại levels.json từ game?", "Tải lại", "Hủy"))) loadCatalog(); }
  if (a.dataset.act === "folder") showConnect("", null);
});
$("importFile").onchange = (ev) => { const f = ev.target.files[0]; ev.target.value = ""; if (f) importFile(f); };
const field = (id, key, ev = "input") => $(id).addEventListener(ev, () => { const lv = curLevel(); if (lv.e[key] === $(id).value) return; pushUndo(lv); lv.e[key] = $(id).value; lv.dirty = true; if (key === "name") invalidate(lv); renderPicker(); updateThumb(S.cur); });
field("fName", "name"); field("fLesson", "lesson"); field("fTut", "tutorial", "change");
$("fDiff").addEventListener("click", (ev) => { const b = ev.target.closest("button"); if (!b) return; edit((e) => (e.difficulty = b.dataset.v)); renderPicker(); });
window.addEventListener("keydown", (ev) => {
  const typing = /INPUT|TEXTAREA|SELECT/.test(document.activeElement.tagName);
  if ((ev.ctrlKey || ev.metaKey) && ev.key.toLowerCase() === "s") { ev.preventDefault(); save(); return; }
  if (!$("modal").classList.contains("hidden") || !S.levels.length) return;
  if (!$("play").classList.contains("hidden")) {
    const k = ev.key.toLowerCase(), map = { arrowup: 0, w: 0, arrowdown: 1, s: 1, arrowleft: 2, a: 2, arrowright: 3, d: 3 };
    if (k in map) { ev.preventDefault(); stopAuto(); attempt(map[k]); } else if (k === "z" || k === "backspace") pUndo(); else if (k === "r") restart(); else if (k === "h") hint(); else if (k === "escape" || k === "f5") { ev.preventDefault(); closePlay(); }
    return;
  }
  if (ev.key === "F5") { ev.preventDefault(); openPlay(); return; }
  if (typing) return;
  if ((ev.ctrlKey || ev.metaKey) && ev.key.toLowerCase() === "z") { ev.preventDefault(); ev.shiftKey ? redo() : undo(); return; }
  if ((ev.ctrlKey || ev.metaKey) && ev.key.toLowerCase() === "y") { ev.preventDefault(); redo(); return; }
  if (ev.key === "Tab") { ev.preventDefault(); setStep((S.step + (ev.shiftKey ? 2 : 1)) % 3); return; }
  if (ev.key === "PageUp") return select(S.cur - 1); if (ev.key === "PageDown") return select(S.cur + 1);
  const n = +ev.key; if (n >= 1 && n <= stepTools().length) { S.tool[S.step] = n - 1; renderLibrary(); return; }
  if (ev.key.toLowerCase() === "r" && S.step === 2) { const t = S.tool[2]; S.tool[2] = t >= 2 ? 2 + ((t - 1) % 4) : 2; renderLibrary(); }
});
window.addEventListener("resize", () => { renderBoard(); if (!$("play").classList.contains("hidden")) renderPlay(); });
window.addEventListener("beforeunload", (ev) => { if (anyDirty()) { ev.preventDefault(); ev.returnValue = ""; } });
boot();
