"use strict";
const assert = require("node:assert/strict");
const test = require("node:test");
const {score} = require("./score-playtest.js");

// Synthetic boundary cases only, never observations.
function fixture() {
  const rows = [];
  for (let i = 0; i < 5; i++) {
    const sample = {attempt: 1, clueSeconds: 5, explanation: "fixture", failedApproaches: "none",
      alternatives: "none", assisted: false, developerOverlay: false};
    rows.push({...sample, code: "A"+i, cohort: "first", task: "crossing", correct: i !== 0},
      {...sample, code: "A"+i, cohort: "first", task: "supplier", correct: i !== 1},
      {...sample, code: "B"+i, cohort: "replay", task: "interception", correct: i !== 0,
        recovered: i !== 1, questArrow: false});
  }
  return rows;
}

test("independent group thresholds and incomplete studies", () => {
  assert.equal(score([]).status, "incomplete");
  const rows = fixture();
  assert.equal(score(rows).status, "met");
  assert.equal(score(rows.slice(1)).status, "incomplete");
  for (const field of ["assisted", "developerOverlay", "questArrow"]) {
    const copy = fixture();
    copy[8][field] = true;
    assert.equal(score(copy).status, "missed");
  }
  rows[1].clueSeconds = null;
  assert.equal(score(rows).status, "missed");
  rows.push({...rows[1], attempt: 2, clueSeconds: 42});
  assert.deepEqual(score(rows).totals.supplier, {scored: 5, successes: 3, retries: 1});
});

test("reject overlapping groups, duplicated attempts, missing notes and cherry-picked retries", () => {
  const rows = fixture();
  assert.throws(() => score([...rows, {...rows[2], code: "A0"}]), /both groups/);
  assert.throws(() => score([...rows, rows[1]]), /duplicated/);
  assert.throws(() => score([{...rows[1], explanation: ""}]), /observation/);
  assert.throws(() => score([{...rows[1], attempt: 2}]), /unordered/);
});
