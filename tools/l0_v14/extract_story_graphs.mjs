// Extracts the pure v1.4 story-data graph from the monolithic HTML without
// printing or transmitting the HTML itself. Usage: node extract_story_graphs.mjs [html] [out]
import fs from 'node:fs';
import path from 'node:path';
import vm from 'node:vm';

const htmlPath = process.argv[2] || 'C:/Users/wo4su/Downloads/L0 Demo HTML/Vala L0 1.4.html';
const outPath = process.argv[3] || 'D:/Makee/vala_level_0/Assets/Level 0 Assets/Data/FromV14/story_graphs_raw.json';
const src = fs.readFileSync(htmlPath, 'utf8');

const startMarker = 'const pB=';
const start = src.indexOf(startMarker);
if (start < 0) throw new Error('story data start marker not found: ' + startMarker);
const cwMarker = 'CW=Object.freeze({id:"story3"';
const cw = src.indexOf(cwMarker, start);
if (cw < 0) throw new Error('CW marker not found');
const close = src.indexOf('),UQ=', cw);
if (close < 0) throw new Error('CW close marker not found');
const end = close + 1; // include the final ')' of Object.freeze(...), exclude ',UQ='

const dataJs = src.slice(start, end);
const wrapped = dataJs + `\n;({
  kU:{id:"lesson1",title:{en:"Wake up, Luna!",zh:"Luna，起床啦！"},words:["sleep","sun","bear","wake-up"],nodes:wc,lines:ic},
  mc:mc,
  CW:CW
});`;

const result = vm.runInNewContext(wrapped, Object.create(null), {
  timeout: 5000,
  displayErrors: true
});
if (!result || !result.kU || !result.mc || !result.CW) throw new Error('story graph evaluation incomplete');
fs.mkdirSync(path.dirname(outPath), { recursive: true });
fs.writeFileSync(outPath, JSON.stringify(result, null, 1));
console.log(JSON.stringify({
  out: outPath,
  sliceStart: start,
  sliceEnd: end,
  sliceChars: dataJs.length,
  lesson1Nodes: result.kU.nodes.length,
  lesson1Lines: result.kU.lines.length,
  lesson2Nodes: result.mc.nodes.length,
  lesson2Lines: result.mc.lines.length,
  story3Nodes: result.CW.nodes.length,
  story3Lines: result.CW.lines.length
}));
