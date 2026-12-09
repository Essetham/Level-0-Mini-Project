// Extract the Mini World / Small Theater inline SVG scenes from Vala L0 1.4,
// remove their opaque rectangular backing plate, and render transparent 2x PNGs.
import { spawn } from "node:child_process";
import { writeFileSync } from "node:fs";

const EDGE = "C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe";
const HTML = "file:///C:/Users/wo4su/Downloads/L0%20Demo%20HTML/Vala%20L0%201.4.html";
const PORT = 9449;
const OUT = "D:/Makee/vala_level_0/Assets/Level 0 Assets/Art/HtmlSprites/outer";
const PROFILE = "C:/Users/wo4su/AppData/Local/Temp/l0_outer_svg_profile";

const proc = spawn(EDGE, [
  "--headless=new", "--disable-gpu", "--mute-audio", "--hide-scrollbars",
  `--remote-debugging-port=${PORT}`, `--user-data-dir=${PROFILE}`,
  "--window-size=1024,768", "--no-first-run", "--no-default-browser-check", HTML,
], { stdio: "ignore" });

const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
async function target() {
  for (let i = 0; i < 60; i++) {
    try {
      const list = await (await fetch(`http://127.0.0.1:${PORT}/json/list`)).json();
      const page = list.find((t) => t.type === "page");
      if (page?.webSocketDebuggerUrl) return page.webSocketDebuggerUrl;
    } catch {}
    await sleep(400);
  }
  throw new Error("no CDP target");
}

const ws = new WebSocket(await target());
await new Promise((res, rej) => { ws.onopen = res; ws.onerror = rej; });
let seq = 0;
const pending = new Map();
ws.onmessage = (ev) => {
  const msg = JSON.parse(ev.data);
  if (!msg.id || !pending.has(msg.id)) return;
  const x = pending.get(msg.id);
  pending.delete(msg.id);
  msg.error ? x.rej(new Error(JSON.stringify(msg.error))) : x.res(msg.result);
};
function send(method, params = {}) {
  const id = ++seq;
  ws.send(JSON.stringify({ id, method, params }));
  return new Promise((res, rej) => pending.set(id, { res, rej }));
}
async function evaluate(expression) {
  const r = await send("Runtime.evaluate", { expression, returnByValue: true, awaitPromise: true });
  if (r.exceptionDetails) throw new Error(JSON.stringify(r.exceptionDetails).slice(0, 500));
  return r.result?.value;
}

await send("Page.enable");
await send("Runtime.enable");
await send("Emulation.setDeviceMetricsOverride", { width: 1024, height: 768, deviceScaleFactor: 1, mobile: false });
await sleep(11000);

for (let i = 0; i < 8; i++) {
  const ready = await evaluate(`(()=>/Stories|Play Park|故事|游乐/.test(document.body.innerText||''))()`);
  if (ready) break;
  await evaluate(`(()=>{const e=document.querySelector('.bk-parcel-sealed')||document.querySelector('.bk-parcel-tap');if(e)e.click();return 1})()`);
  await sleep(1800);
}

const scenes = await evaluate(`(()=>[...document.querySelectorAll('.bk-parcel-feature')].map(f=>{
  const s=f.querySelector('.bk-parcel-visual svg');
  return {cls:f.className,html:s?s.outerHTML:''};
}))()`);
if (!scenes?.[0]?.html || !scenes?.[1]?.html) throw new Error("feature scene SVGs not found");
const stripPlate = (svg) => svg.replace(/<rect x="0" y="0" width="360" height="240" rx="22" fill="#[0-9a-fA-F]{6}"><\/rect>/, "");
const pages = [
  ["mini_world_art", stripPlate(scenes[0].html)],
  ["theater_art", stripPlate(scenes[1].html)],
];

function renderPage(svg) {
  return "data:text/html;charset=utf-8," + encodeURIComponent(`<!doctype html><html><head><style>html,body{margin:0;width:360px;height:240px;overflow:hidden;background:transparent}svg{width:360px;height:240px;display:block}</style></head><body>${svg}</body></html>`);
}

await send("Emulation.setDeviceMetricsOverride", { width: 360, height: 240, deviceScaleFactor: 2, mobile: false });
await send("Emulation.setDefaultBackgroundColorOverride", { color: { r: 0, g: 0, b: 0, a: 0 } });
for (const [name, svg] of pages) {
  await send("Page.navigate", { url: renderPage(svg) });
  await sleep(1200);
  const shot = await send("Page.captureScreenshot", { format: "png", omitBackground: true });
  writeFileSync(`${OUT}/${name}.png`, Buffer.from(shot.data, "base64"));
  console.log(`${name}.png written`);
}
ws.close();
proc.kill();
process.exit(0);
