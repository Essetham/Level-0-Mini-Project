// Minimal CDP driver for the L0 1.4 HTML build (Edge headless).
// Usage: node html_shots.mjs <outDir> <step> [step...]
//   step: dump | shot:<name> | click:<selector> | eval:<js> | wait:<ms>
import { spawn } from "node:child_process";
import { mkdirSync, writeFileSync } from "node:fs";
import { join } from "node:path";

const EDGE = "C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe";
const HTML = "file:///C:/Users/wo4su/Downloads/L0%20Demo%20HTML/Vala%20L0%201.4.html";
const PORT = 9333;

const outDir = process.argv[2] || "D:/Makee/vala_level_0/Logs/html";
const steps = process.argv.slice(3);
mkdirSync(outDir, { recursive: true });

const proc = spawn(EDGE, [
  "--headless=new", "--disable-gpu", "--hide-scrollbars", "--mute-audio",
  `--remote-debugging-port=${PORT}`,
  `--user-data-dir=${join(outDir, "profile")}`,
  "--window-size=1024,768",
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
await sleep(12000); // boot the 260MB bundle + first screen

async function evaluate(expr) {
  const r = await send("Runtime.evaluate", { expression: expr, returnByValue: true, awaitPromise: true });
  return r.result?.value;
}

async function shot(name) {
  const r = await send("Page.captureScreenshot", { format: "png" });
  const file = join(outDir, name + ".png");
  writeFileSync(file, Buffer.from(r.data, "base64"));
  console.log("shot", file);
}

for (const step of steps) {
  if (step === "dump") {
    const info = await evaluate(`(() => ({
      screen: document.body.dataset.screen,
      story: document.body.dataset.story || null,
      visibleIds: [...document.querySelectorAll('[id]')].filter(e => e.offsetParent !== null).map(e => e.id),
      buttons: [...document.querySelectorAll('button')].filter(b => b.offsetParent !== null).map(b => ({id:b.id, cls:String(b.className).slice(0,40), txt:(b.textContent||'').trim().slice(0,24)}))
    }))()`);
    console.log(JSON.stringify(info, null, 1));
  } else if (step.startsWith("shot:")) {
    await shot(step.slice(5));
  } else if (step.startsWith("click:")) {
    const sel = step.slice(6);
    const r = await evaluate(`(() => { const e = document.querySelector(${JSON.stringify(sel)}); if (!e) return 'MISS'; e.click(); return 'OK'; })()`);
    console.log("click", sel, r);
    await sleep(1500);
  } else if (step.startsWith("eval:")) {
    const r = await evaluate(step.slice(5));
    console.log("eval =>", typeof r === "string" ? r : JSON.stringify(r));
    await sleep(500);
  } else if (step.startsWith("wait:")) {
    await sleep(parseInt(step.slice(5), 10));
  }
}

ws.close();
proc.kill();
