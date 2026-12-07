import test from 'node:test';
import assert from 'node:assert/strict';
import { family, quantile, ran, runTable, jobTable, dayTable } from './ci-time.mjs';

const job = (name, created, started, completed, conclusion = 'success') => ({ name, created_at: created, started_at: started, completed_at: completed, conclusion });
const at = s => `2026-12-06T10:${String(Math.floor(s / 60)).padStart(2, '0')}:${String(s % 60).padStart(2, '0')}Z`;

test('a native runtime job is folded into its family, whatever its caller', () => {
  assert.equal(family('Checks / SDL packages / sdl linux-x64'), 'Checks / SDL packages / sdl <rid>');
  assert.equal(family('SDK / Box2D / Box2D natives / box2d iossimulator-arm64'), 'SDK / Box2D / Box2D natives / box2d <rid>');
  assert.equal(family('Natives / spirv-cross win-x64'), 'Natives / spirv-cross <rid>');
  assert.equal(family('Checks / .NET tests (Linux)'), 'Checks / .NET tests (Linux)');
});

test('quantiles ignore values that are not numbers', () => {
  assert.equal(quantile([3, 1, NaN, 2], 0.5), 2);
  assert.ok(Number.isNaN(quantile([], 0.5)));
});

test('a skipped job, or one that never started, did not run', () => {
  assert.equal(ran(job('a', at(0), at(1), at(5))), true);
  assert.equal(ran(job('a', at(0), at(1), at(5), 'skipped')), false);
  assert.equal(ran(job('a', at(0), null, null, 'cancelled')), false);
});

const runs = [
  { workflow: 'ci', event: 'pull_request', status: 'completed', conclusion: 'success', created_at: at(0), run_started_at: at(0), updated_at: at(600),
    jobs: [job('Plan', at(0), at(10), at(40)), job('Checks / SDL packages / sdl linux-x64', at(40), at(160), at(180)), job('Site', at(40), null, null, 'skipped')] },
  { workflow: 'ci', event: 'pull_request', status: 'completed', conclusion: 'cancelled', created_at: at(1), run_started_at: at(1), updated_at: at(30),
    jobs: [job('Plan', at(1), at(2), at(20))] },
];

test('runs are summarized per workflow and event, cancelled runs left out of the wall clock', () => {
  const [row] = runTable(runs);
  assert.deepEqual([row.workflow, row.event, row.runs, row.success, row.wall50, row.jobs50], ['ci', 'pull_request', 2, 1, 600, 2]);
  assert.equal(row.queue50, 10);
});

test('jobs are summarized per family with their queue', () => {
  const rows = jobTable(runs, 'ci');
  const sdl = rows.find(r => r.name === 'Checks / SDL packages / sdl <rid>');
  assert.deepEqual([sdl.ran, sdl.duration50, sdl.queue50], [1, 20, 120]);
  assert.equal(rows.find(r => r.name === 'Site'), undefined);
});

test('days list the longest job queue of each pull request run', () => {
  const [day] = dayTable(runs);
  assert.deepEqual([day.day, day.runs, day.queueMax], ['2026-12-06', 2, 120]);
});
