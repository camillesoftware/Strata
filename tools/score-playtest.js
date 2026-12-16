"use strict";

// An observer supplies the judgments. Keep all retries in the source file.
const fs = require("node:fs");
const assert = require("node:assert/strict");
const tasks = {first: ["crossing", "supplier"], replay: ["interception"]};
const counts = {crossing: 4, supplier: 4, interception: 3};

function score(rows) {
  assert(Array.isArray(rows), "Expected an array of observations");
  const people = new Map();
  const attempts = new Map();
  const totals = Object.fromEntries(Object.keys(counts).map(k => [k, {scored: 0, successes: 0, retries: 0}]));
  for (const row of rows) {
    const {code, cohort, task, attempt, clueSeconds, explanation, failedApproaches, alternatives} = row;
    assert(typeof code === "string" && /^[A-Z][A-Z0-9-]{1,19}$/.test(code), "Use a consistent anonymous uppercase code");
    assert(Object.hasOwn(tasks, cohort) && tasks[cohort].includes(task), code + " unexpected task or group");
    assert(!people.has(code) || people.get(code) === cohort, code + " cannot enter both groups");
    people.set(code, cohort);
    const key = code + "/" + task;
    assert(attempt === (attempts.get(key) || 0) + 1, key + " missing, duplicated or unordered attempt");
    attempts.set(key, attempt);
    assert(clueSeconds === null || (Number.isFinite(clueSeconds) && clueSeconds >= 0), key + " invalid clue time");
    for (const note of [explanation, failedApproaches, alternatives])
      assert(typeof note === "string" && note.trim(), key + " missing observation");
    const flags = ["assisted", "developerOverlay", "correct"];
    if (task === "interception") flags.push("recovered", "questArrow");
    for (const flag of flags) assert(typeof row[flag] === "boolean", key + " missing " + flag);
    const result = totals[task];
    if (attempt !== 1) { result.retries++; continue; }
    result.scored++;
    if (!row.assisted && !row.developerOverlay && row.correct && clueSeconds !== null &&
        (task !== "interception" || (row.recovered && !row.questArrow))) result.successes++;
  }
  for (const cohort of Object.keys(tasks))
    assert([...people.values()].filter(g => g === cohort).length <= 5, "More than five participants in " + cohort);
  const complete = Object.values(totals).every(r => r.scored === 5);
  const met = Object.entries(counts).every(([task, target]) => totals[task].successes >= target);
  return {status: !complete ? "incomplete" : met ? "met" : "missed", participants: people.size, totals};
}

module.exports = {score};
if (require.main === module) {
  const report = score(JSON.parse(fs.readFileSync(process.argv[2], "utf8")));
  console.log(JSON.stringify(report, null, 2));
  if (report.status !== "met") process.exitCode = 1;
}
