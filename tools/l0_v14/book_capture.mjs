// Capture HTML Book (shelf) screen: screenshot at exactly 1024x768 + full DOM metrics dump.
import { spawn } from "node:child_process";
import { mkdirSync, writeFileSync } from "node:fs";
import { join } from "node:path";

const EDGE = "C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe";
const HTML = "file:///C:/Users/wo4su/Downloads/L0%20Demo%20HTML/Vala%20L0%201.4.html";
const PORT = 9334;
const outDir = "D:/Makee/vala_level_0/Logs/book_diff";
mkdirSync(outDir, { recursive: true });

const proc = spawn(EDGE, [
  "--headless=new", "--disable-gpu", "--hide-scrollbars", "--mute-audio",
  `--remote-debugging-port=${PORT}`,
  `--user-data-dir=${join(outDir, "profile2")}`,
  "--window-size=1024,768", "--force-device-scale-factor=1",
  "--no-first-run", "--no-default-browser-check",
  HTML,
], { stdio: "ignore" });

const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

async function target() {
  for (let i = 0; i < 60; i++) {
    try {
      const r = await fetch(`http://127.0.0.1:${PORT}/json/list`);
      const list = await r.json();
      const page = list.find((t) => t.type === "page");
      if (page && page.webSocketDebuggerUrl) return page.webSocketDebuggerUrl;
    } catch {}
    await sleep(500);
  }
  throw new Error("no CDP target");
}

const ws = new WebSocket(await target());
await new Promise((res, rej) => { ws.onopen = res; ws.onerror = rej; });

let seq = 0;
const pending = new Map();
ws.onmessage = (ev) => {
  const msg = JSON.parse(ev.data);
  if (msg.id && pending.has(msg.id)) {
    const { res, rej } = pending.get(msg.id);
    pending.delete(msg.id);
    msg.error ? rej(new Error(JSON.stringify(msg.error))) : res(msg.result);
  }
};
function send(method, params = {}) {
  const id = ++seq;
  ws.send(JSON.stringify({ id, method, params }));
  return new Promise((res, rej) => pending.set(id, { res, rej }));
}

await send("Page.enable");
await send("Runtime.enable");
await send("Emulation.setDeviceMetricsOverride", { width: 1024, height: 768, deviceScaleFactor: 1, mobile: false });
await sleep(12000);

async function evaluate(expr) {
  const r = await send("Runtime.evaluate", { expression: expr, returnByValue: true, awaitPromise: true });
  if (r.exceptionDetails) throw new Error(JSON.stringify(r.exceptionDetails).slice(0, 500));
  return r.result?.value;
}

// unwrap the parcel: click until the book content (stories/play park) shows
for (let i = 0; i < 8; i++) {
  const state = await evaluate(`(() => {
    const txt = document.body.innerText || '';
    const parcel = document.querySelector('.bk-parcel-sealed');
    return { hasBook: /Stories|Play Park|故事|游乐/.test(txt), parcelVisible: !!parcel && parcel.offsetParent !== null, txtLen: txt.length };
  })()`);
  console.log("unwrap step", i, JSON.stringify(state));
  if (state.hasBook) break;
  const r = await evaluate(`(() => {
    const e = document.querySelector('.bk-parcel-sealed') || document.querySelector('.bk-parcel-tap');
    if (!e) return 'MISS';
    e.click(); return 'clicked';
  })()`);
  console.log("click:", r);
  await sleep(2200);
}

const screen = await evaluate("document.body.dataset.screen");
console.log("screen:", screen);

// keyword probe to confirm this is the Book screen
const probe = await evaluate(`(() => {
  const txt = document.body.innerText;
  return {
    hasStories: txt.includes('Stories') || txt.includes('故事'),
    hasPlayPark: /Play Park|游乐/.test(txt),
    hasMiniWorld: /Mini World|迷你世界/.test(txt),
    hasTheater: /Theater|剧场/.test(txt),
    hasUnit: /Unit 1|Warm Cocoon|Cocoon/i.test(txt),
    innerTextSample: txt.slice(0, 400)
  };
})()`);
console.log("probe:", JSON.stringify(probe, null, 1));

const dump = await evaluate(`(() => {
  const props = ['fontFamily','fontSize','fontWeight','color','backgroundColor','backgroundImage','border','borderRadius','boxShadow','opacity','letterSpacing','padding','textTransform'];
  const out = [];
  const walk = (el, depth) => {
    if (!(el instanceof HTMLElement)) return;
    const r = el.getBoundingClientRect();
    const cs = getComputedStyle(el);
    const visible = r.width > 0 && r.height > 0 && cs.display !== 'none' && cs.visibility !== 'hidden' && cs.opacity !== '0';
    if (visible) {
      const style = {};
      for (const p of props) {
        let v = cs[p];
        if (p === 'backgroundImage' && v && v.length > 200) v = v.slice(0, 120) + '...len' + v.length;
        if (p === 'fontFamily' && v && v.length > 150) v = v.slice(0, 150);
        style[p] = v;
      }
      out.push({
        tag: el.tagName.toLowerCase(),
        id: el.id || '',
        cls: typeof el.className === 'string' ? el.className : '',
        text: (el.childNodes.length && [...el.childNodes].some(n => n.nodeType === 3)) ? (el.childNodes[0].nodeValue || '').trim().slice(0, 80) : (el.children.length === 0 ? (el.textContent || '').trim().slice(0, 80) : ''),
        depth,
        x: +r.x.toFixed(2), y: +r.y.toFixed(2), w: +r.width.toFixed(2), h: +r.height.toFixed(2),
        style
      });
    }
    for (const c of el.children) walk(c, depth + 1);
  };
  const shelf = document.getElementById('story-shelf');
  walk(shelf, 0);
  // also walk any fixed overlays outside shelf (header/footer if not inside)
  for (const el of document.body.children) {
    if (el.id !== 'story-shelf' && el.id !== 'lesson') walk(el, 0);
  }
  return { screen: document.body.dataset.screen, viewport: { w: innerWidth, h: innerHeight }, count: out.length, elements: out };
})()`);

writeFileSync(join(outDir, "html_book_dom.json"), JSON.stringify(dump, null, 1));
console.log("dom elements:", dump.count, "viewport:", JSON.stringify(dump.viewport));

const shot = await send("Page.captureScreenshot", { format: "png" });
writeFileSync(join(outDir, "html_book.png"), Buffer.from(shot.data, "base64"));
console.log("shot saved");

ws.close();
proc.kill();
process.exit(0);
