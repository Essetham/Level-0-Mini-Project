// Capture clean 1024x768 Three.js storyboard frames from the v1.4 HTML build.
// Uses the real app runtime with a local instrumented copy that exposes the internal scene engine.
// This avoids audio/ASL interaction stalls while still using the authentic Three.js story states.
import { spawn } from "node:child_process";
import { mkdirSync, rmSync, writeFileSync } from "node:fs";
import { join } from "node:path";

const EDGE = "C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe";
const HTML = "file:///D:/Makee/vala_level_0/Logs/sb_runtime/ValaL014_capture.html";
const PORT = 9871;
const OUT = process.argv[2] || "D:/Makee/vala_level_0/Assets/Level 0 Assets/Art/FromV14/Storyboards";
const PROFILE = join(OUT, "_edge_profile");
mkdirSync(OUT, { recursive: true });
rmSync(PROFILE, { recursive: true, force: true });

const proc = spawn(EDGE, [
  "--headless=new", "--disable-gpu", "--hide-scrollbars", "--mute-audio",
  "--autoplay-policy=no-user-gesture-required",
  `--remote-debugging-port=${PORT}`,
  `--user-data-dir=${PROFILE}`,
  "--window-size=1024,768", "--no-first-run", "--no-default-browser-check", HTML,
], { stdio: "ignore" });

const sleep = ms => new Promise(r => setTimeout(r, ms));
async function target() {
  for (let i = 0; i < 120; i++) {
    try {
      const list = await (await fetch(`http://127.0.0.1:${PORT}/json/list`)).json();
      const page = list.find(t => t.type === "page" && t.url.includes("Vala"));
      if (page?.webSocketDebuggerUrl) return page.webSocketDebuggerUrl;
    } catch {}
    await sleep(350);
  }
  throw new Error("no CDP target");
}
const ws = new WebSocket(await target());
await new Promise((res, rej) => { ws.onopen = res; ws.onerror = rej; });
let seq = 0;
const pending = new Map();
ws.onmessage = ev => {
  const msg = JSON.parse(ev.data);
  if (msg.id && pending.has(msg.id)) {
    const p = pending.get(msg.id);
    pending.delete(msg.id);
    msg.error ? p.rej(new Error(JSON.stringify(msg.error))) : p.res(msg.result);
  }
};
const send = (method, params = {}) => {
  const id = ++seq;
  ws.send(JSON.stringify({ id, method, params }));
  return new Promise((res, rej) => pending.set(id, { res, rej }));
};
await send("Page.enable");
await send("Runtime.enable");
await send("Input.enable").catch(() => {});
await send("Emulation.setDeviceMetricsOverride", { width: 1024, height: 768, deviceScaleFactor: 1, mobile: false });

async function evaluate(expression) {
  const r = await send("Runtime.evaluate", { expression, returnByValue: true, awaitPromise: true });
  if (r.exceptionDetails) throw new Error((r.exceptionDetails.text || "eval failed") + " " + (r.exceptionDetails.exception?.description || ""));
  return r.result?.value;
}
async function click(sel) {
  return await evaluate(`(()=>{const e=document.querySelector(${JSON.stringify(sel)}); if(!e) return 'MISS'; e.click(); return 'OK'})()`);
}
async function shot(file, state) {
  const r = await send("Page.captureScreenshot", { format: "png" });
  writeFileSync(join(OUT, file), Buffer.from(r.data, "base64"));
  console.log("shot", file, JSON.stringify(state));
}
async function mouseClick(x, y) {
  await send("Input.dispatchMouseEvent", { type: "mousePressed", x, y, button: "left", buttons: 1, pointerType: "mouse", clickCount: 1 });
  await send("Input.dispatchMouseEvent", { type: "mouseReleased", x, y, button: "left", buttons: 0, pointerType: "mouse", clickCount: 1 });
}
async function clickHotspot(target) {
  const h = await evaluate(`(()=>{
    const r=window.lunaLessonReview||{}; const hs=r.hotspots||[];
    return hs.find(h=>h.id===${JSON.stringify(target)}&&h.visible) || hs.find(h=>h.id===${JSON.stringify(target)}) || null;
  })()`);
  if (!h) return false;
  await mouseClick(Math.round(h.x * 1024), Math.round(h.y * 768));
  return true;
}

async function trustedClick(sel) {
  const rect = await evaluate(`(()=>{const e=document.querySelector(${JSON.stringify(sel)}); if(!e) return null; const r=e.getBoundingClientRect(); return [r.left+r.width/2,r.top+r.height/2,r.width,r.height]})()`);
  if (!rect) return false;
  await mouseClick(rect[0], rect[1]);
  return true;
}
async function waitFor(expr, timeout = 20000) {
  const start = Date.now();
  while (Date.now() - start < timeout) {
    if (await evaluate(expr)) return true;
    await sleep(350);
  }
  return false;
}

const HIDE_CSS = `
header,.story-header,.story-tools,#narration,.knowledge-strip,#speech-turn,#wake-choices,#paused-note,dialog,.bk-dialog,.wake-book-nav,.book-ceremony,#hover-label,#footer-note,.wake-hotspot{
  opacity:0!important;pointer-events:none!important;
}
dialog::backdrop,.bk-dialog::backdrop{background:transparent!important;}
`;
async function hideChrome() {
  await evaluate(`(()=>{
    let s=document.getElementById('storyboard-hide-ui');
    if(!s){s=document.createElement('style');s.id='storyboard-hide-ui';document.head.append(s)}
    s.textContent=${JSON.stringify(HIDE_CSS)};
    return true;
  })()`);
}

const stories = {
  lesson1: [
    { file: "sb_lesson1_1_morning.png", actions: [], note: "initial sleeping morning" },
    { file: "sb_lesson1_2_sun.png", actions: [["curtain-open", 2600], ["sunshine-bed", 1500]], note: "curtains open sunshine" },
    { file: "sb_lesson1_3_toys.png", actions: [["wake-toy-bear", 5800], ["wake-bear-bird", 5000]], note: "toys and bear awake" },
    { file: "sb_lesson1_4_awake.png", actions: [["wake-response-two", 4200], ["wake-response-three", 5200]], note: "Luna awake finale" },
  ],
  lesson2: [
    { file: "sb_lesson2_1_opening.png", actions: [], note: "daytime opening dog bear ball" },
    { file: "sb_lesson2_2_play.png", actions: [["relay-demo-walk", 6800], ["relay-demo-run", 6000]], note: "walk and run play" },
    { file: "sb_lesson2_3_finale.png", actions: [["relay-pass", 8500], ["relay-luna-play", 7500]], note: "puppy play finale" },
  ],
  story3: [
    { file: "sb_story3_1_evening.png", actions: [["bedtime-open-curtain", 3800]], note: "evening curtains open" },
    { file: "sb_story3_2_closed.png", actions: [["bedtime-close-curtain", 5000]], note: "curtains closed dim bedroom" },
    { file: "sb_story3_3_sleep.png", actions: [["bedtime-show-sleep", 5200], ["bedtime-luna-bed", 7600], ["bedtime-goodnight", 8500]], note: "Luna and toys asleep" },
  ],
};

async function engineState() {
  return await evaluate(`(()=>{try{const e=window.__sbCap&&window.__sbCap.engine();return e&&e.getStoryState?e.getStoryState():null}catch(e){return {error:String(e)}}})()`);
}
async function playAction(action, timeoutMs) {
  const result = await evaluate(`(async()=>{
    try{
      const eng=window.__sbCap.engine();
      if(!eng)return {started:false,error:'no engine'};
      const task=eng.animate('story:'+${JSON.stringify(action)});
      if(!task)return {started:false,error:'unknown action'};
      if(task&&typeof task.then==='function')await Promise.race([task,new Promise(r=>setTimeout(r,${timeoutMs}))]);
      await new Promise(r=>setTimeout(r,${timeoutMs}+260));
      return {started:true,story:document.body.dataset.story,state:eng.getStoryState?eng.getStoryState():null};
    }catch(e){return {started:false,error:String(e&&e.stack||e)}}
  })()`);
  console.log("action", action, result.started ? "ok" : "failed", result.error || "");
  return result;
}

try {
  console.log("booting instrumented html");
  const ready = await waitFor(`!!(window.__sbCap&&window.__sbCap.engine&&window.__sbCap.engine())`, 45000);
  if (!ready) throw new Error("instrumented story engine unavailable");
  await sleep(1000);

  for (const [storyId, frames] of Object.entries(stories)) {
    console.log("story", storyId);
    const boot = await evaluate(`(()=>{
      try{
        window.__sbCap.init(window.__sbCap.stories[${JSON.stringify(storyId)}]);
        window.__sbCap.showScreen('lesson');
        return {ok:true};
      }catch(e){return {ok:false,error:String(e&&e.stack||e)}}
    })()`);
    if (!boot.ok) throw new Error(`${storyId} init failed: ${boot.error}`);
    await hideChrome();
    await sleep(1400);

    for (const frame of frames) {
      console.log("frame", frame.file, frame.note);
      for (const [action, ms] of frame.actions) await playAction(action, ms);
      await hideChrome();
      await sleep(350);
      await shot(frame.file, await engineState());
    }
  }
  console.log("STORYBOARD_CAPTURE_DONE");
} finally {
  try { proc.kill(); } catch {}
  await sleep(800);
  try { rmSync(PROFILE, { recursive: true, force: true }); } catch {}
}
