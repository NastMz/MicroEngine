using System.Numerics;
using MicroEngine.Physics;

namespace MicroEngine.Testing.Physics;

// What a character does with the surfaces of a move: it loses speed to the one that stopped it, a solid that depends
// on how it is met keeps its answer through a corner correction, and a landing the game decides counts the flight as
// a landing made by a step does.
public abstract partial class CharacterControllerConformance
{
    [TestMethod]
    public void A_wall_and_a_ceiling_take_its_speed_in_the_step_they_cut()
    {
        // Runs at the wall at x 100 from many distances: the step that takes the speed is one the wall stopped.
        int stops = 0;
        for (int start = 0; start < 12; start++)
        {
            var world = Level();
            var hero = Standing(world, x: 60 + start * 0.37f, motion: Motion(m => m with { Acceleration = 600 * Scale }));
            for (int i = 0; i < 60; i++)
            {
                float before = Run(hero);
                hero.Step(Dt, new CharacterInput(1));
                if (before <= 0 || Run(hero) != 0) continue;
                Assert.IsTrue(hero.LastMove.StoppedGoing(Vector2.UnitX), $"start {start}, step {i}: the speed went without a wall stopping the move");
                stops++;
            }
            Assert.IsTrue(hero.IsOnWall, $"start {start}: it ends against the wall");
        }
        Assert.IsTrue(stops >= 12, $"{stops} stops");

        // The same for a ceiling at many heights.
        int bumps = 0;
        for (int height = 0; height < 12; height++)
        {
            var world = Level();
            Box(world, BodyDescription.Static(), -40, 40, 30 + height * 0.37f, 50, owner: LevelOwner);
            var hero = Standing(world, motion: Motion(m => m with { CeilingReboundSpeed = 20 * Scale }));
            hero.Step(Dt, new CharacterInput(0, JumpPressed: true, JumpHeld: true));
            for (int i = 0; i < 40; i++)
            {
                float before = Rise(hero);
                hero.Step(Dt, new CharacterInput(0, JumpHeld: true));
                bool event_ = (hero.Events & CharacterEvents.HitCeiling) != 0;
                if (event_) bumps++;
                Assert.AreEqual(event_, before > 0 && hero.LastMove.StoppedGoing(world.Up), $"height {height}, step {i}: the event is the step the ceiling cut");
            }
        }
        Assert.AreEqual(12, bumps);
    }

    [TestMethod]
    public void A_corner_correction_does_not_skirt_a_solid_that_depends_on_where_the_character_is()
    {
        var world = Level();
        if ((world.Capabilities & PhysicsCapabilities.FilterPredicates) == 0) Assert.Inconclusive("the backend has no filter predicates");
        // A hidden block at x 30..46: solid for a head that comes up from under it while the character's middle is
        // in its column. The character stands with its middle 2 units inside the column: 8 units of its head are
        // under the block, more than a correction of 4 can clear.
        var (_, block) = Box(world, BodyDescription.Static(), 30, 46, 30, 46, owner: LevelOwner);
        var hero = Standing(world, x: 32, motion: Classic());
        int asked = 0;
        hero.Solid = (character, shape) =>
        {
            if (shape != block) return true;
            asked++;
            float middle = XOf(character.Position), head = HeightOf(world, character.Position) + 7;
            return middle >= 30 && middle < 46 && HeightOf(world, character.Velocity) > 0 && head <= 30 + Tolerance(world);
        };
        var events = Steps(hero, 1, new CharacterInput(0, JumpPressed: true, JumpHeld: true));
        events |= Steps(hero, 25, new CharacterInput(0, JumpHeld: true));
        Assert.IsTrue(asked > 0);
        Assert.IsTrue((events & CharacterEvents.HitCeiling) != 0, $"the head found the block: {events}");
        Assert.AreEqual(CharacterEvents.None, events & CharacterEvents.CornerCorrected, "the correction's tries did not ask the block again from the side");
        Assert.AreEqual(32, X(hero), Rounding, "it was not moved sideways");
        Assert.IsTrue(Bottom(hero) + 14 <= 30 + Tolerance(world), $"it never rose past the block: head {Bottom(hero) + 14}");

        // A real corner is still corrected with a rule set: the block is a block for everyone here.
        var plain = Level();
        Box(plain, BodyDescription.Static(), 3, 40, 30, 46, owner: LevelOwner);
        var nudged = Standing(plain, motion: Classic());
        nudged.Solid = (_, _) => true;
        events = Steps(nudged, 1, new CharacterInput(0, JumpPressed: true, JumpHeld: true));
        events |= Steps(nudged, 20, new CharacterInput(0, JumpHeld: true));
        Assert.IsTrue((events & CharacterEvents.CornerCorrected) != 0, $"it was nudged: {events}");
    }

    [TestMethod]
    public void A_landing_the_game_decides_counts_the_flight_as_a_landing_by_a_step_does()
    {
        // A fall that a step ends on the floor: the flight is every step in the air, the landing step not among them.
        var world = Level();
        var faller = Hero(world, 0, 60);
        int steps = 0;
        while ((faller.Events & CharacterEvents.Landed) == 0 && steps < 200)
        {
            faller.Step(Dt, default);
            steps++;
        }
        Assert.IsTrue(steps > 8);
        float flight = faller.AirTime;
        Assert.AreEqual((steps - 1) * Dt, flight, 1e-5f);

        // The same fall, ended by the game in the same step with StandOn: the same flight, bit for bit.
        var other = Level();
        var (_, shape) = Box(other, BodyDescription.Static(), 200, 220, 0, 4, owner: PlatformOwner);
        var placed = Hero(other, 0, 60 + 40);
        for (int i = 0; i < steps; i++) placed.Step(Dt, default);
        Assert.IsFalse(placed.IsGrounded, "still in the air after as many steps");
        placed.StandOn(shape, placed.Position);
        Assert.IsTrue((placed.Events & CharacterEvents.Landed) != 0);
        Assert.AreEqual(flight, placed.AirTime, "the step the game ended on the ground is the landing, not part of the flight");

        // A state put back keeps it.
        var again = Hero(other, 40, 100);
        for (int i = 0; i < steps; i++) again.Step(Dt, default);
        var kept = again.Snapshot();
        again.Step(Dt, default);
        again.Restore(kept);
        again.StandOn(shape, again.Position);
        Assert.AreEqual(flight, again.AirTime);
        again.Step(Dt, default);
    }
}
