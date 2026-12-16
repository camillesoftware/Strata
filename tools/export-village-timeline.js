'use strict';
// node tools/export-village-timeline.js [--verify] [new-filename.bin]
// Read-only --verify repeats the entire simulation and compares uncompressed observations.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const {gzipSync, gunzipSync} = require('node:zlib');
const {founding, snapshot} = require('./export-village-atlas');
const Generations = require('../generations');

const output = path.join(__dirname, '../clients/godot/edrin_timeline.bin');
const magic = 'EDRIN001';
const start = 26, end = 185, count = end - start + 1;
const headerSize = 20 + 4 * (count + 1);

// EDRIN001, seed, first year, count and absolute block offsets including EOF.
// All integers signed little-endian 32-bit. One gzip member per annual observation.
function open(data) {
  assert(data.length >= headerSize && data.toString('utf8', 0, 8) === magic, 'Invalid Edrin timeline');
  assert.equal(data.readInt32LE(8), 5062);
  assert.equal(data.readInt32LE(12), start);
  assert.equal(data.readInt32LE(16), count);
  const offsets = Array.from({length:count+1}, (_, i) => data.readInt32LE(20 + i * 4));
  assert.equal(offsets[0], headerSize);
  assert.equal(offsets[count], data.length);
  for (let i = 0; i < count; ++i) assert(offsets[i] < offsets[i+1], 'Invalid annual offsets');
  return year => {
    assert(Number.isInteger(year) && year >= start && year <= end, 'Year outside simulation');
    const n = year - start;
    return gunzipSync(data.subarray(offsets[n], offsets[n+1]), {maxOutputLength: 16 * 1024 * 1024});
  };
}

function run(file, verify) {
  const now = Date.now();
  if (!verify) assert(!fs.existsSync(file), 'Choose a fresh output filename or --verify');
  const read = verify ? open(fs.readFileSync(file)) : null;
  const {country, first:world, seed} = founding();
  const header = Buffer.alloc(headerSize);
  header.write(magic);
  header.writeInt32LE(seed, 8);
  header.writeInt32LE(start, 12);
  header.writeInt32LE(count, 16);
  const buffers = [header];
  let bytes = headerSize, maxPage = 0;
  for (let year = start; year <= end; ++year) {
    if (year > start) Generations.year(country, world);
    const report = year === start || year === start+1 || year % 10 === 0 || year === end;
    const page = snapshot(country, world, year, report);
    assert.equal(page.Towns.length, 56);
    const raw = Buffer.from(JSON.stringify(page));
    maxPage = Math.max(maxPage, raw.length);
    if (verify) {
      assert(read(year).equals(raw), 'Observation differs in year ' + year);
    } else {
      header.writeInt32LE(bytes, 20 + 4 * (year-start));
      const block = gzipSync(raw, {level:6});
      buffers.push(block);
      bytes += block.length;
    }
    if (report) {
      const town = page.Towns.find(t => t.Name === 'Heatherwood');
      console.log(`  Heatherwood · ${town.Population} people · ${town.Farm.Harvest} farm rations · ${(Date.now()-now)/1000} s`);
    }
  }
  if (!verify) {
    header.writeInt32LE(bytes, 20 + 4 * count);
    const data = Buffer.concat(buffers);
    open(data);
    fs.writeFileSync(file, data, {flag:'wx'});
  }
  console.log(`${verify ? 'Verified' : 'Exported'} ${count} years · ${file} · ${fs.statSync(file).size} bytes · largest year ${maxPage} bytes`);
}

module.exports = {open, output, start, end};
if (require.main === module) {
  const args = process.argv.slice(2);
  const names = args.filter(s => s !== '--verify');
  assert(names.length <= 1 && !names.some(s => s.startsWith('-')), 'Expected [--verify] [new-filename.bin]');
  run(names[0] || output, args.includes('--verify'));
}
