# GAPS2-CONTACT: what a character and a move do with the surfaces they meet

Evaluation of 2026-12-04 for NastMz/MicroEngine#218, second round, on `main` at a89781eb. Method of
[CONSOLIDATION-1](consolidation-1.md), section 1. Decision record:
[ADR 0078](../decisions/0078-a-character-acts-on-what-stopped-it.md). The measurements it starts from are the "Second
pass" sections of `odd/tasks/demo-modern-1/meadow-run.md` and `courtyard-key.md`, and Neon Rift's differential on
the branch `feat/demo2-neon`.

No time was measured: nothing here is decided by a frame time. Every figure is a count of steps or moves compared
exactly.

## A. The need

The demos took the pieces of the first round (ADR 0075) and three of them still kept their own movers:

1. Meadow Run: the controller is identical to Pip's mover on the autopilot (0 of 94,860 steps) and not under random
   input: 27 of 841,346 steps apart with 40 seeds. Reproduced on `main` before any change (same numbers), together
   with 132 landings whose `AirTime` differed.
2. Meadow Run: a hidden block written with `CharacterController2D.Solid` diverged in 10 of 15 bumps, up to 106
   units; written as a rule after the step it is identical.
3. Courtyard Key: 13,513 moves identical on the tile world, and the game keeps `TileMotion` because its doors and
   pots are a list of boxes that `TileMotion.Move` takes and `IPhysicsWorld2D.Move` does not.
4. `AirTime` after `StandOn` counts one step more than after a landing made by a step.
5. Neon Rift: keeping a character inside the camera each step (`Shift`), to be checked at a wall on both backends.
6. Neon Rift (added while this work ran): 113 of 25,849 steps apart in height, under 0.0001 units. Reproduced from
   that branch with `main`'s engine: 113.

## B. Today

A developer whose game has an exact mover of its own cannot replace it with the controller and keep its
recordings. One whose obstacles are objects with a box writes a body per object and keeps it where the object is.
One whose block depends on the character's column writes the rule after the step and places the character by hand.

Where the 27 steps come from, by case, as Meadow Run's record counts them:

| Case | Steps | Cause |
| --- | --- | --- |
| A wall within 0.01 units that the move did not reach zeroes the sideways speed a step early | 21 | the world's probe reports it; the controller acted on any wall contact |
| The same for a ceiling: the rebound and the bump a step early | 2 | the same |
| A move ending under 0.001 units inside a surface is not stopped | 2 | `TileSweep.Tolerance` applied to every edge |
| The last 0.01 units of a landing are never closed | 2 | the probe says "on the ground" and the next move has nothing to stop at |

Why the tolerances existed. `ContactDistance` (0.01) was the tile world's ground probe, the shape of a backend with
a skin; the tile backend's `Skin` is 0 and nothing needs it to find the ground a stopped box rests on.
`TileSweep.Tolerance` (0.001) is a rounding allowance: a flush position is the surface's edge minus the box's size,
and that sum can land a few ulps inside the surface. It is needed where an edge is a sum (the right and bottom
edges; every edge when the body's origin is not the box's corner) and not where the edge is the body's position.

## C. Alternatives looked at

None of these was run for this evaluation. The first is in the repository and the second is the library the Box2D
package wraps; the other two are described from their public documentation.

- **`TileMotion` itself** (in the repository): exact by construction, takes a list of rectangles, has no bodies, no
  sensors, no queries and no controller. It is the reference the world is measured against, not a replacement.
- **Box2D 3.2.0's character mover** (`b2World_CastMover`, `b2SolvePlanes`; MIT; the layer the package wraps): a
  mover with a skin by design; collision planes carry a "push" limit and the mover's solids are the world's shapes.
  It has no per-cast extra geometry. It confirms that "what stopped the move" is a separate fact from "what is
  within the skin", which `MoveContact.Stopped` already separates.
- **Godot 4's `CharacterBody2D`** (MIT): `move_and_slide` cancels velocity against the surfaces it
  collided with during the motion, with a `safe_margin` used only for recovery; a wall that is near and was not hit
  does not take speed. `is_on_wall` is likewise only set by a collision of the motion.
- **Celeste's and TowerFall's actor/solid model** (Maddy Thorson's published description; not code in the
  repository): integer positions, a move stops at the first solid it would enter, solids are objects with a
  `Collidable` flag. It is the model `TileMotion` and Courtyard Key follow, and the per-move list of solids is its
  "collidable now" set without the registry.
- **An option on the controller** (`ContactRule`, or a settable contact distance): declined, see H.

## D. Target experience

What the developer writes. For an exact platformer, nothing new:

```csharp
var hero = CharacterController2D.Create(world, owner, corner, size, motion, offset: size / 2);
hero.Step(dt, input);   // loses speed to the wall that stopped it; rests exactly on the floor
```

For obstacles that are the game's own objects (Courtyard Key's `PlayScene.MoveActor` builds this very list for
`TileMotion.Move(actor.Bounds, delta, grid, _solids)`):

```csharp
_solids.Clear();
foreach (var thing in _things) if (thing.IsSolidFor(actor)) _solids.Add(thing.Bounds);
var move = world.Move(body, delta, filter with { Solids = _solids });
foreach (ref readonly var contact in move.Contacts)
    if (contact is { Solid: { } index, Stopped: true }) Bump(index);
```

or, with a controller, `hero.Filter = hero.Filter with { Solids = _solids }` once.

For a block that depends on where the character is, the rule as it is written today, and the corner correction no
longer asks it again from the side.

## E. Responsibility limit

The engine moves boxes and says what stopped them and what they touch. Which objects are solid for whom, now, is
the game's rule: the list is the game's, built by the game, and the engine neither keeps it nor hashes it. A rule
about where the character will be after its sideways movement is the game's arithmetic or a rule after the step.

## F. Integration

- Contract: one new capability flag (`MoveSolids`), one new property of `QueryFilter`, one of `MoveContact`. No
  new method, so controllers, `Shift` and `ScenePhysics` take it through the filter they already pass.
- State hash: the controller hashes one more value (the air time before the latest step); `CharacterState` carries
  it. A move's solids are not world state and are not hashed: the game hashes what decides them.
- Determinism: no new source of difference between machines; the exact rule removes comparisons against a
  tolerance, it adds none. No `MathF.Sin` in the new tests' exact comparisons.
- Box2D: managed code only (one refusal); the native layer and its version are unchanged.

## G. Trade-offs

- The tile world's notion of "touching" is now strict. A body placed "near enough" to a floor is in the air. This
  changes a published behaviour (`TilePhysicsWorld2D` has shipped); it is in the migrations page.
- Exactness is promised for one origin (the box's top-left corner). With another origin every edge is a sum and
  the 0.001 allowance stays; the manual says so.
- Per-move solids exist on one backend. A game that uses them is bound to the tile backend, as one that uses
  joints is bound to Box2D; the capability says it and the refusal is typed.
- The corner correction's memory of answers is per move and not state: it does not appear in a snapshot.

## H. Decision

**Extend.** The exact rule is the default, not an option: it is the correct reading of "a wall stopped me", the
controller has not been in a published SDK (it is under "Next release"; `sdk/version.json` documents
0.6.0-alpha.1), and the conformance suites of both backends pass unchanged with it. Per-move solids are a
capability of the tile backend. Corner correction and `AirTime` are fixes. Item 5 needs nothing: the conformance
test `Shift_places_a_character_with_collision_and_keeps_its_state` already holds a camera clamp at a wall, and
passes on both backends.

## I. Validation

- Meadow Run's differential, 40 seeds: 841,346 steps, 0 apart; `AirTime` differs after 0 steps and in 0 landings.
  Autopilot 94,860 steps and the game's scripts 3,891 steps: 0 apart. The test now asserts identity.
- Neon Rift's differential: 25,849 steps, 0 apart. Its test demanded that the movers still differ; it now pins the
  identity.
- An independent verification found that a corner-origin body left the ground every other step when a step of
  fall is under 0.001 units (4,399 landings in 10,000 steps at 100 Hz with metres, where there should be 24), that
  other origins no longer moved bit for bit as before, and that one-way tiles differed from the helper. All three
  are closed: a touch uses the mover's own comparisons; other origins keep the previous sweep (0 of 3,200,000
  random moves differ from `main` byte for byte); 0 of 2,400,000 random moves differ from `TileMotion`, one-way
  tiles included.
- Courtyard Key's mover differential with the game's list in `QueryFilter.Solids` and no body per actor: 13,513
  moves, 10,069 with solid actors in the list, 367 stopped by one, 0 apart in position or sides.
- New tests seen failing on `main`'s engine before passing: the eight tile tests (`TileExactnessTests` and the
  shared corner-correction and `AirTime` tests). On Box2D the shared tests were not seen failing: the scratch copy
  of `main` had no native library and skipped them.
- Both backends' conformance suites, unchanged tests included.
- The playground's room of doors and pots: its test, and the scripted tour's three captures looked at.
