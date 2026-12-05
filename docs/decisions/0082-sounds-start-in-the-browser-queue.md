# 0082 — In browsers a sound starts inside the queued audio, on the audio clock

Status: Proposed (2026-12-05). Issue #253. Amends [ADR 0033](0033-one-mixer-over-pcm-sinks.md): its sink contract
gains an optional second interface, and a sound no longer always starts after everything a sink has queued.

## Context

In the browser demos a sound effect is heard well after the action that plays it (issue #253). The browser sink of
ADR 0033 is a queue the page fills once per frame, on the page's only thread, up to 100 ms ahead of an AudioWorklet
that plays it on Web Audio's thread. The mixer starts a sound at its step's frame plus a delay of at least the sink's
latency, and `AudioEngine.Follow` keeps the steps on what the sink has rendered less that latency: in real time a sound
starts right after the audio already queued. So a key press waits for the whole queue (measured on the published
site: median 71 ms, 60-92 ms), then for the browser's own output (10 ms base plus 48-64 ms on the machine measured),
about 140-180 ms in all.

The queue cannot simply be shorter. Only the page's thread renders, so the queue has to outlast the longest frame:
measured in headless Chrome with injected slow frames, a 100 ms queue plays every frame up to 70 ms slow and a 40 ms
queue plays silence from 30 ms slow frames on (issue #253, third comment). The build before the managed mixer (raylib,
v0.4.0) mixed inside a `ScriptProcessorNode` callback, on the audio clock, with one 43 ms buffer; it was not
clearly faster (121-166 ms) but its delay did not grow with the longest frame.

So two quantities ADR 0033 tied together need to come apart: **how much audio is queued** (safety against slow
frames) and **how long a new sound waits** (latency).

## Options

1. **A shorter queue.** Saves the queue's length minus the new length, and plays slow frames as gaps (above).
   Rejected on the measurements.
2. **The mixer on the audio clock.** The worklet asks for audio and the mixer renders it there, or a worker renders
   into a `SharedArrayBuffer` ring the worklet reads. .NET's runtime does not run inside an `AudioWorkletGlobalScope`,
   and rendering on another thread needs the multithreaded .NET wasm runtime (experimental), SDL built with pthreads,
   and cross-origin isolation (COOP/COEP headers) on every host that serves a game: itch.io offers it as an opt-in
   setting, Vercel can send the headers, GitHub Pages cannot without a service worker. A collection still stops every
   .NET thread, so the ring must still outlast a collection. A large change for every game's hosting, kept for later.
3. **Messages instead of animation frames.** The worklet asks the page for audio each few quanta and the page renders
   in the message handler, between frames. The queue then has to outlast the longest busy period instead of a frame
   plus it: saves at most a frame, and keeps the queue as the delay.
4. **Start a sound inside the queued audio** (chosen). The queue stays 100 ms long, and stays the safety margin. A
   sound that starts is mixed alone for the frames already queued and *added* to them, from the first frame the worklet
   has not reached yet; the mixer continues it from the end of the queue as usual. The worklet plays the sum. The
   delay of a sound becomes the margin the addition needs to arrive (the output's own period plus two render quanta,
   about 15 ms at 48 kHz on Chrome), whatever the queue's length.

## Decision

- **`IAudioOverlaySink`** (platform contracts, beside `IAudioSink`), optional: `OverlayFrom`, the first rendered frame
  an addition made now still reaches (frames played plus a margin), and `Overlay(frame, samples)`, which adds samples
  to queued audio. Both are called by the render function, on the rendering thread; frames the device has played by
  the time the addition arrives are dropped. `IAudioSink` v1 is unchanged; a sink that does not implement the new
  interface behaves as before.
- **The mixer starts sounds in the queue** when its sink implements it, in real time only (`Deterministic` runs are
  unchanged, so recordings and tests that compare samples are too). In each block it renders, the first sound starts
  at `OverlayFrom` and the others of the same block keep their spacing after it (the steps of a slow frame stay a step
  apart). Its frames up to the block are mixed alone, through the volumes of its buses, and given to the sink; the
  block mixes the rest, so no frame is heard twice or skipped at the seam.
- **Only sounds whose way to the output is volumes alone** are added: none of the buses on the way is mixed in a buffer
  of its own (effects, or a bus fade in progress), "master" has no effects, and the limiter (on by default on every
  device) is not limiting: it has no look-ahead and leaves samples untouched at a gain of 1, so adding a sound to what
  it let through is what it would have let through while the sum stays within full scale, which the sink keeps (it
  clamps each sum to -1..1). Anything else is not linear, so adding it afterwards would not be what the mix would have
  been; it starts after the queue, as before.
  Music streams too (their decoding runs ahead of the queue's end, and a song's start is not a reaction to a key).
- **The browser sink implements it**: the page reports the worklet's position on the audio clock (`audio.reach`), and
  `audio.add` posts the samples, which the worklet adds into the chunks it holds (`audio-worklet.js`). The queue
  target stays 100 ms. Desktop sinks (SDL feeder, raylib feeder) do not implement it: their queue is a device's, not
  editable, and they are unchanged.

## Consequences

- In browsers a sound effect waits for the addition's margin instead of the queue. Measured with Trail Duel (title
  menu, music volume set to 0 in both builds so the onset is the effect alone), headless Chrome, Windows 11, 48 kHz,
  three runs of 20 menu moves per build, alternated in the same window while other builds ran on the machine: from
  the key event to the worklet playing the effect (audio clock, before the browser's 10 + 56-72 ms output latency),
  median 117-128 ms before, 35 ms after (21-64 ms); frames played as silence under injected slow frames are the same
  (none up to 70 ms frames, 2,496-4,608 frames per eight 100 ms frames, 22,016-23,296 per eight 150 ms frames, in both);
  no addition arrived late. End to end that is about 190 ms before and 100 ms after on this machine.
- A sound that takes the voice of another (the voice limit) replaces it at the end of the queue, not at its own start:
  for the length of the queue both are heard. Changes to a sound in the same update as its start (volume, pan, a stop)
  take effect at the end of the queue too. These only touch the first ~70 ms of a sound, in browsers.
- A sound's position on the main thread (`HeardPosition`, the end the mixer computes for a voice) is counted from the
  frame it was scheduled at, not the earlier frame it started at: up to the queue's length late, in browsers.
- An addition that arrives after its first frames were played loses those frames (the worklet counts them as `late`).
  The margin is the output's period plus two quanta; a page that stalls between rendering the block and posting it
  cannot, since both happen in the same call.
- When a game puts effects on the sound bus, or while the limiter is limiting, its sounds wait for the queue again. Making
  effects addable (rendering the queued frames of a bus again) is not done.
- Option 2 remains the way to shorten the queue itself; nothing here prevents it.
