# 0078 — A character acts on what stopped it; the tile world touches what a box is flush with; a move takes solids of its own

Status: Accepted (2026-12-04). The SDK is in Alpha: public API changes carry no compatibility commitment. Extends
[0075](0075-character-feel-in-one-motion.md) (`MoveContact.Stopped`, the three doors) and
[0068](0068-physics-contract-version-2.md) (the contract and its capabilities). Evidence:
[GAPS2-CONTACT](../evaluations/gaps2-contact.md). Issue NastMz/MicroEngine#218, second round.

## Context

The demos tried to adopt the pieces of ADR 0075 and measured what still kept them on their own movers.

- Meadow Run's mover and `CharacterController2D`, with the same input: 0 of 94,860 steps apart on the autopilot and
  27 of 841,346 apart under 40 seeds of random input. All 27 came from two tolerances of the tile world where the
  game's `TileMotion` is exact: a surface within 0.01 units of the box counted as touched, and the controller took
  speed for any touched wall or ceiling (a step early); and a move that would end less than 0.001 units inside a
  surface was not stopped. Neon Rift measured the same tolerance from another side: 113 of 25,849 steps apart in
  height, under 0.0001 units.
- A solid written with `CharacterController2D.Solid` that depends on where the character is (a hidden block found
  only from its own column) was skirted by the corner correction, which retries the rise from a few units to the
  side and asked the rule again from there.
- Courtyard Key's moves are identical on the tile world, and it kept `TileMotion` anyway: its doors and pots are
  objects of the game, `TileMotion.Move` takes their boxes as a list, and `IPhysicsWorld2D.Move` took none, so each
  would be a body kept in step by hand.
- `AirTime` after `StandOn` counted the step the game ended on the ground as part of the flight; a landing made by
  a step does not.

The tolerances had two origins. The contact distance of 0.01 was the tile world's ground probe, copied from the
shape of a backend with a skin. The allowance of 0.001 exists because a flush position is computed (the surface's
edge minus the box's size) and may round a few ulps into the surface; it is needed on an edge that is a sum, and
not on an edge that is a number the caller keeps.

## Decision

- **A character acts on what stopped it, by default, on both backends.** `CharacterController2D` takes sideways
  speed for a wall, and ends a rise for a ceiling (`HitCeiling`, the rebound), only when that surface stopped the
  move of the step (`MoveContact.Stopped`). A surface that is near takes nothing. `IsOnWall`, `IsGrounded` and
  `MoveResult.HitWall`/`HitCeiling`/`OnGround` keep meaning "touched". It is the default and not an option because
  it is simply the correct rule (a wall that was not reached has stopped nothing), the controller has not been in a
  published SDK, and an option would leave the wrong rule as what a new game gets. Box2D keeps its skin: a surface
  within it is a contact that is touched and not `Stopped`.
- **The tile world touches what a box is flush with.** `Move` reports as contacts the surfaces the box is where
  they would stop it, not those within 0.01 units. `TilePhysicsWorld2D.ContactDistance` remains only as the
  distance at which a body rides a solid that pushes. `Skin` stays 0.
- **The tile world counts tiles with `TileMotion`'s arithmetic.** For a body whose origin is its box's top-left
  corner, the left and top edges are the position itself and carry no allowance: a tile stops a move that would
  enter it by any amount on those sides, and a touch is the exact number a stop gives. Right and bottom edges, and
  every edge of a body with another origin, are sums and keep the 0.001 allowance. Such a body moves as
  `TileMotion.Move` moves a box, bit for bit, tiles and rectangles; the helper's sub-steps and its lift onto a
  risen rectangle are not the world's.
- **A move takes solids of its own.** `QueryFilter.Solids` is a list of rectangles that block that `Move` and are
  no shape of the world; `MoveContact.Solid` is the index of the rectangle a contact is. Capability
  `PhysicsCapabilities.MoveSolids`: the tile backend declares it, Box2D refuses a move whose filter has any with
  `PhysicsCapabilityException`. The list is read during the move and never kept; queries do not see it. It is in
  the filter and not a new `Move` overload so that a controller takes it through its `Filter` and the contract's
  version does not change shape.
- **A corner correction keeps the answers of the move it corrects.** The tries are part of the move the ceiling
  cut: each shape keeps what `Solid` answered for that move. The rule is still asked before the move, with the
  character where the step found it; the manual says when a game writes its rule after the step instead.
- **`AirTime` after `StandOn`** is the flight up to the step the game ended on the ground. The air time before the
  latest step is part of the controller's state (`Snapshot`, the state hash).

## Declined

- **A settable contact distance, or an "exact" switch on the controller.** One more number per demo quirk, and the
  default would stay the rule that is wrong.
- **Per-move solids on Box2D.** A rectangle that exists for one cast would be a shape created and destroyed around
  each move, or a second collision routine beside Box2D's; on that backend an obstacle is a body, switched with
  `QueryFilter.Where` or a layer, and the manual says so.
- **A predicate over cells as per-move solids.** `grid.Blocking(flags)` (ADR 0075) already gives tiles that block
  some movers; what was missing is obstacles that are not cells.
- **An "obstacle" shape whose solidity is a flag.** It is a body kept in step by hand under another name: the game
  still creates, moves and destroys it.
- **`Solid` asked after the sideways movement.** A step is one `Move`; asking in the middle of it would make the
  rule's answer depend on the backend's order of axes.

## Consequences

- Meadow Run's differential: 0 of 841,346 steps apart with 40 seeds, 0 landings with another `AirTime` (was 27
  steps and 132 landings). Neon Rift's: 0 of 25,849 (was 113). Courtyard Key's 13,513 moves are identical with the
  game's own list of solids in the filter and no body per actor.
- Breaking, recorded in `docs/migrations.md`: a body 0.005 units over a floor on the tile backend is no longer
  `OnGround`; bodies with the corner as origin can end elsewhere in the two cases above; the controller loses speed
  in the step a wall cuts; the controller's state hash has one more value; `PhysicsCapabilities` has a new flag.
- Neon Rift's differential test (on its branch) asserts that the two movers still differ; with this change they do
  not, and that test's last assertion is to be turned around by whoever moves Vela.
