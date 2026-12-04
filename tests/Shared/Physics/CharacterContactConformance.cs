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

/// <summary>
/// Solids given to one move (<see cref="PhysicsCapabilities.MoveSolids"/>): rectangles in the filter that block the
/// move and are no shape of the world.
/// </summary>
public abstract class MoveSolidsConformance : CapabilityConformance
{
    protected override PhysicsCapabilities Capability => PhysicsCapabilities.MoveSolids;

    protected RectF Area(IPhysicsWorld2D world, float x0, float x1, float h0, float h1)
    {
        Vector2 a = At(world, x0, h0), b = At(world, x1, h1);
        return new RectF(MathF.Min(a.X, b.X), MathF.Min(a.Y, b.Y), MathF.Abs(b.X - a.X), MathF.Abs(b.Y - a.Y));
    }

    [TestMethod]
    public void A_move_stops_at_its_own_solids_and_says_which()
    {
        var world = CreateWorld();
        Box(world, BodyDescription.Static(), -200, 200, -16, 0);
        var (player, _) = Box(world, BodyDescription.Kinematic(default), -6, 6, 0, 14);
        // A door at x 40..44 and a pot at x 80..90, the game's own objects.
        var solids = new List<RectF> { Area(world, 80, 90, 0, 10), Area(world, 40, 44, 0, 40) };
        var filter = new QueryFilter { Solids = solids };

        var stopped = world.Move(player, By(world, 100, 0), filter);
        Assert.AreEqual(34, XOf(stopped.Position), Tolerance(world), "the door stops it");
        Assert.IsTrue(stopped.StoppedGoing(Vector2.UnitX));
        bool named = false;
        foreach (var contact in stopped.Contacts)
        {
            if (contact.Solid is not { } index) continue;
            Assert.AreEqual(1, index, "the door is the second rectangle");
            Assert.IsTrue(contact.Shape.IsNone && contact.Stopped);
            named = true;
        }
        Assert.IsTrue(named, "the contact says which solid");

        // The door opens: the game leaves it out of the list. The pot is next.
        solids.RemoveAt(1);
        var on = world.Move(player, By(world, 100, 0), filter);
        Assert.AreEqual(74, XOf(on.Position), Tolerance(world), "the pot stops it");
        // The pot breaks.
        solids.Clear();
        var free = world.Move(player, By(world, 30, 0), filter);
        Assert.AreEqual(104, XOf(free.Position), Tolerance(world));
        Assert.AreEqual(0, free.TotalContacts - (free.OnGround ? 1 : 0), "nothing but the floor");
    }

    [TestMethod]
    public void A_solid_can_be_stood_on_and_one_the_body_starts_inside_does_not_hold_it()
    {
        var world = CreateWorld();
        var (player, _) = Box(world, BodyDescription.Kinematic(default), -6, 6, 20, 34);
        var crate = new List<RectF> { Area(world, -20, 20, 0, 10) };
        var filter = new QueryFilter { Solids = crate };
        var fall = world.Move(player, By(world, 0, -30), filter);
        AssertResting(world, Bottom(world, player, 14) - 10, "on the crate");
        Assert.IsTrue(fall.OnGround && fall.Ground.IsNone, "the ground is the solid: no shape");
        var rest = world.Move(player, Vector2.Zero, filter);
        Assert.IsTrue(rest.OnGround, "and a move of no length says so too");
        Assert.IsFalse(world.Move(player, Vector2.Zero).OnGround, "without the list there is nothing there");

        // Inside a solid when the move starts: it walks out, as out of any shape.
        world.SetPosition(player, At(world, 0, 5));
        var out_ = world.Move(player, By(world, 50, 0), filter);
        Assert.AreEqual(50, XOf(out_.Position), Rounding);
    }

    [TestMethod]
    public void A_character_takes_its_solids_from_its_filter_and_queries_do_not_see_them()
    {
        var world = CreateWorld();
        Box(world, BodyDescription.Static(), -200, 200, -16, 0);
        var solids = new List<RectF> { Area(world, 40, 44, 0, 40) };
        var hero = TopDownController2D.Create(world, default, At(world, 0, 7), new Vector2(12, 14) * Scale, new TopDownMotion { MoveSpeed = 90 * Scale });
        hero.Filter = hero.Filter with { Solids = solids };
        for (int i = 0; i < 60; i++) hero.Step(1 / 60f, Vector2.UnitX);
        Assert.AreEqual(34, XOf(hero.Position), Tolerance(world), "the door stops the character");
        Assert.AreEqual(0, XOf(hero.Velocity), 1e-3f, "and takes its speed");

        Assert.IsFalse(world.RayCast(At(world, 0, 20), At(world, 100, 20), hero.Filter, out _), "a ray does not see a move's solids");
        Assert.AreEqual(0, world.Overlap(Area(world, 41, 50, 5, 30), hero.Filter, []), "nor does an overlap");
    }
}
