#!/usr/bin/env node
// Where CI's wall-clock time goes (docs/ci.md, "Measuring time"; docs/evaluations/ci-time-1.md). The repository is
// public, so runner minutes are free; what costs is the time a change waits: its run's wall clock and the time its jobs
// wait in the queue, which grows with the number of jobs every run starts (a public repository gets a fixed number of
// concurrent jobs, and fewer macOS ones).
//
//   node .github/scripts/ci-time.mjs --since <YYYY-MM-DD> [--until <YYYY-MM-DD>] [--save <file.json>]
//       fetches every run created in that window and its jobs from the GitHub API (needs `gh`, authenticated) and prints
//       the report; --save keeps the fetched data
//   node .github/scripts/ci-time.mjs --data <file.json>
//       the report from data saved earlier
//
// The report: per workflow and event, the runs' wall clock, the queue before their first job and the jobs they ran;
// per job family (callers and matrix entries folded together), how often it ran, its duration and its queue; and per
// day, the pull request runs' jobs, wall clock and longest queue, which is where a change in the pipeline shows.
import fs from 'node:fs';
import { execFile } from 'node:child_process';
import { promisify } from 'node:util';
import { fileURLToPath } from 'node:url';

const time = text => (text ? Date.parse(text) : NaN);
export const seconds = (from, to) => (time(to) - time(from)) / 1000;

/** The p-quantile (0..1) of the finite values, or NaN when there are none. */
export function quantile(values, p) {
  const sorted = values.filter(Number.isFinite).sort((a, b) => a - b);
  return sorted.length ? sorted[Math.min(sorted.length - 1, Math.floor(p * sorted.length))] : NaN;
}

/** Whether a job ran (a skipped job, or one cancelled before it started, did not). */
export const ran = job => Boolean(job.started_at && job.completed_at && job.conclusion !== 'skipped' && seconds(job.started_at, job.completed_at) > 0);

/**
 * A job's family: its name with the runtime identifier of a native library's matrix entry folded, so the same work
 * started by several callers or runtimes reads as one row ("Checks / SDL packages / sdl <rid>").
 */
export function family(name) {
  return name.replace(/\b([a-z0-9-]+) (android|ios|iossimulator|osx|linux|win|browser)-[a-z0-9]+$/, '$1 <rid>');
}

const minutes = value => (Number.isFinite(value) ? (value / 60).toFixed(1) : '-');
const whole = value => (Number.isFinite(value) ? String(Math.round(value)) : '-');

/** Per workflow and event: runs, wall clock (finished, not cancelled), queue before the first job, jobs that ran. */
export function runTable(runs) {
  const groups = new Map();
  for (const run of runs) {
    const key = `${run.workflow}|${run.event}`;
    if (!groups.has(key)) groups.set(key, []);
    groups.get(key).push(run);
  }
  const rows = [];
  for (const [key, group] of [...groups].sort(([a], [b]) => a.localeCompare(b))) {
    const [workflow, event] = key.split('|');
    const done = group.filter(run => run.status === 'completed' && run.conclusion !== 'cancelled');
    const wall = done.map(run => seconds(run.run_started_at, run.updated_at));
    const queue = group.map(run => {
      const starts = run.jobs.map(job => time(job.started_at)).filter(Number.isFinite);
      return starts.length ? (Math.min(...starts) - time(run.run_started_at)) / 1000 : NaN;
    });
    const jobs = done.map(run => run.jobs.filter(ran).length);
    rows.push({ workflow, event, runs: group.length, success: done.filter(run => run.conclusion === 'success').length,
      wall50: quantile(wall, 0.5), wall90: quantile(wall, 0.9), queue50: quantile(queue, 0.5), queue90: quantile(queue, 0.9),
      jobs50: quantile(jobs, 0.5) });
  }
  return rows;
}

/** Per job family of one workflow: how often it ran or was skipped, its duration, its queue and its runner time. */
export function jobTable(runs, workflow) {
  const families = new Map();
  for (const run of runs.filter(r => r.workflow === workflow)) {
    for (const job of run.jobs) {
      const name = family(job.name);
      if (!families.has(name)) families.set(name, { name, ran: 0, skipped: 0, durations: [], queues: [], total: 0 });
      const row = families.get(name);
      if (!ran(job)) { row.skipped++; continue; }
      const duration = seconds(job.started_at, job.completed_at);
      row.ran++;
      row.durations.push(duration);
      row.queues.push(seconds(job.created_at, job.started_at));
      row.total += duration;
    }
  }
  return [...families.values()].filter(row => row.ran > 0).sort((a, b) => b.total - a.total)
    .map(row => ({ name: row.name, ran: row.ran, skipped: row.skipped, duration50: quantile(row.durations, 0.5),
      duration90: quantile(row.durations, 0.9), queue50: quantile(row.queues, 0.5), queue90: quantile(row.queues, 0.9), total: row.total }));
}

/** Per day, the pull request runs of `ci`: how many, their jobs, wall clock and longest job queue (medians, max). */
export function dayTable(runs) {
  const days = new Map();
  for (const run of runs.filter(r => r.workflow === 'ci' && r.event === 'pull_request')) {
    const day = run.created_at.slice(0, 10);
    if (!days.has(day)) days.set(day, []);
    days.get(day).push(run);
  }
  return [...days].sort(([a], [b]) => a.localeCompare(b)).map(([day, group]) => {
    const done = group.filter(run => run.status === 'completed' && run.conclusion !== 'cancelled');
    const queues = group.map(run => Math.max(0, ...run.jobs.filter(ran).map(job => seconds(job.created_at, job.started_at))));
    return { day, runs: group.length, jobs50: quantile(done.map(run => run.jobs.filter(ran).length), 0.5),
      wall50: quantile(done.map(run => seconds(run.run_started_at, run.updated_at)), 0.5), queueMax50: quantile(queues, 0.5),
      queueMax: Math.max(0, ...queues) };
  });
}

export function report(runs, { jobs = 40 } = {}) {
  const lines = ['## Runs', '', '| Workflow | Event | Runs | Success | Wall p50 (min) | Wall p90 | First job queue p50 | p90 | Jobs ran p50 |',
    '| --- | --- | --- | --- | --- | --- | --- | --- | --- |'];
  for (const r of runTable(runs)) lines.push(`| ${r.workflow} | ${r.event} | ${r.runs} | ${r.success} | ${minutes(r.wall50)} | ${minutes(r.wall90)} | ${minutes(r.queue50)} | ${minutes(r.queue90)} | ${whole(r.jobs50)} |`);
  lines.push('', '## Pull request runs of ci, by day', '', '| Day | Runs | Jobs ran p50 | Wall p50 (min) | Longest job queue p50 (min) | max |', '| --- | --- | --- | --- | --- | --- |');
  for (const d of dayTable(runs)) lines.push(`| ${d.day} | ${d.runs} | ${whole(d.jobs50)} | ${minutes(d.wall50)} | ${minutes(d.queueMax50)} | ${minutes(d.queueMax)} |`);
  lines.push('', `## Jobs of ci (top ${jobs} by runner time)`, '', '| Job | Ran | Skipped | Duration p50 (s) | p90 | Queue p50 (s) | p90 | Runner time (min) |', '| --- | --- | --- | --- | --- | --- | --- | --- |');
  for (const j of jobTable(runs, 'ci').slice(0, jobs)) lines.push(`| ${j.name} | ${j.ran} | ${j.skipped} | ${whole(j.duration50)} | ${whole(j.duration90)} | ${whole(j.queue50)} | ${whole(j.queue90)} | ${whole(j.total / 60)} |`);
  return lines.join('\n');
}

async function collect(since, until) {
  const run = promisify(execFile);
  const gh = async args => JSON.parse((await run('gh', args, { maxBuffer: 1 << 28 })).stdout);
  const repo = (await gh(['repo', 'view', '--json', 'nameWithOwner'])).nameWithOwner;
  const listed = await gh(['run', 'list', '-L', '2000', '--created', until ? `${since}..${until}` : `>=${since}`, '--json', 'databaseId']);
  const out = [];
  let next = 0;
  const worker = async () => {
    while (next < listed.length) {
      const id = listed[next++].databaseId;
      try {
        const detail = await gh(['api', `repos/${repo}/actions/runs/${id}`]);
        const pages = await gh(['api', '--paginate', '--slurp', `repos/${repo}/actions/runs/${id}/jobs?filter=all&per_page=100`]);
        out.push({ id, workflow: detail.name, event: detail.event, status: detail.status, conclusion: detail.conclusion,
          branch: detail.head_branch, sha: detail.head_sha, created_at: detail.created_at, run_started_at: detail.run_started_at,
          updated_at: detail.updated_at, attempts: detail.run_attempt,
          jobs: pages.flatMap(page => page.jobs).map(job => ({ name: job.name, status: job.status, conclusion: job.conclusion,
            created_at: job.created_at, started_at: job.started_at, completed_at: job.completed_at, labels: job.labels })) });
      } catch (error) {
        console.error(`run ${id}: ${error.message.split('\n')[0]}`);
      }
    }
  };
  await Promise.all(Array.from({ length: 8 }, worker));
  return out;
}

async function main(args) {
  const value = name => { const i = args.indexOf(name); return i >= 0 ? args[i + 1] : undefined; };
  let runs;
  if (value('--data')) runs = JSON.parse(fs.readFileSync(value('--data'), 'utf8'));
  else if (value('--since')) {
    runs = await collect(value('--since'), value('--until'));
    if (value('--save')) fs.writeFileSync(value('--save'), JSON.stringify(runs));
  } else {
    console.log('usage: ci-time.mjs --since <YYYY-MM-DD> [--until <YYYY-MM-DD>] [--save <file.json>] | --data <file.json>');
    process.exit(2);
  }
  console.log(report(runs));
}

if (process.argv[1] && fileURLToPath(import.meta.url) === fs.realpathSync(process.argv[1])) await main(process.argv.slice(2));
