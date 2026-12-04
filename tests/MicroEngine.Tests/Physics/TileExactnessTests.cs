using System.Numerics;
using MicroEngine.Physics;
using MicroEngine.Physics.Tiles;
using MicroEngine.World;

namespace MicroEngine.Tests.Physics;

/// <summary>
/// The tile world is exact for a body whose origin is its box's top-left corner: a surface stops a move that would
/// cross it by any amount, a surface is touched only by a box that is flush with it, and every move ends where
/// <see cref="TileMotion.Move"/> ends it. A character acts on what stopped it, not on what is near.
/// </summary>
[TestClass]
public sealed class TileExactnessTests
{
    private const float Dt = 1 / 60f;
    private static readonly Vector2 Size = new(12, 14);

    /// <summary>A room of 16-unit tiles: '#' solid, '-' one-way.</summary>
    private sealed class Rows(params string[] rows) : ICollisionGrid
    {
        public int TileSize => 16;
        public TileFlags FlagsAt(int x, int y) =>
            y < 0 || y >= rows.Length || x < 0 || x >= rows[y].Length ? TileFlags.None
            : rows[y][x] == '#' ? TileFlags.Solid : rows[y][x] == '-' ? TileFlags.OneWay : TileFlags.None;
    }

    // Walls at x 16 and 144, the ceiling's underside at y 16, the floor's top at y 64, a ledge at x 48..64 with its top at y 48.
    private static readonly Rows Room = new(
        "##########",
        "#........#",
        "#........#",
        "#..#.....#",
        "##########");

    private static (TilePhysicsWorld2D World, BodyId Body) Box(Vector2 corner)
    {
        var world = new TilePhysicsWorld2D();
        world.AddTiles(world.CreateBody(default, BodyDescription.Static()), Room);
        var body = world.CreateBody(default, BodyDescription.Kinematic(corner));
        world.AddShape(body, ShapeDescription.Box(Size, Size / 2));
        return (world, body);
    }

    private static CharacterController2D Hero(Vector2 corner, CharacterMotion motion)
    {
        var world = new TilePhysicsWorld2D();
        world.AddTiles(world.CreateBody(default, BodyDescription.Static()), Room);
        return CharacterController2D.Create(world, default, corner, Size, motion, offset: Size / 2);
    }

    [TestMethod]
    public void A_move_that_would_end_a_hair_inside_a_wall_is_stopped_at_the_wall()
    {
        // Toward smaller coordinates the box's edge is its position: nothing rounds, so nothing is let in.
        var (world, body) = Box(new Vector2(18, 30));
        var left = world.Move(body, new Vector2(-2.0005f, 0));
        Assert.AreEqual(16f, left.Position.X, "flush with the wall at its left");
        Assert.IsTrue(left.StoppedGoing(-Vector2.UnitX));

        (world, body) = Box(new Vector2(30, 18));
        var up = world.Move(body, new Vector2(0, -2.0005f));
        Assert.AreEqual(16f, up.Position.Y, "flush with the ceiling");
        Assert.IsTrue(up.StoppedGoing(-Vector2.UnitY));
    }

    [TestMethod]
    public void A_surface_is_touched_by_a_box_flush_with_it_and_not_by_one_that_is_near()
    {
        var (world, body) = Box(new Vector2(30, 50 - 0.005f));
        var near = world.Move(body, Vector2.Zero);
        Assert.IsFalse(near.OnGround, "five thousandths over the floor is in the air");
        Assert.AreEqual(0, near.TotalContacts);

        world.SetPosition(body, new Vector2(16.005f, 16.005f));
        var corner = world.Move(body, Vector2.Zero);
        Assert.IsFalse(corner.HitWall || corner.HitCeiling, "and so is a box near a wall and a ceiling");

        world.SetPosition(body, new Vector2(16, 50));
        var flush = world.Move(body, Vector2.Zero);
        Assert.IsTrue(flush.OnGround && flush.HitWall, "flush with the floor and the wall at its left");
        world.SetPosition(body, new Vector2(132, 16));
        flush = world.Move(body, Vector2.Zero);
        Assert.IsTrue(flush.HitCeiling && flush.HitWall, "flush with the ceiling and the wall at its right");
        foreach (var contact in flush.Contacts) Assert.IsFalse(contact.Stopped, "touched, not stopped by");
    }

    [TestMethod]
    public void A_ledge_holds_a_box_by_any_amount_of_its_left_edge_as_TileMotion_says()
    {
        // The box's left edge is half a thousandth inside the ledge's column.
        var corner = new Vector2(64 - 0.0005f, 20);
        var (world, body) = Box(corner);
        var fall = world.Move(body, new Vector2(0, 20));
        var helper = TileMotion.Move(new RectF(corner.X, corner.Y, Size.X, Size.Y), new Vector2(0, 20), Room);
        Assert.IsTrue(helper.HitFloor, "the helper lands the box on the ledge");
        Assert.AreEqual(helper.Position, fall.Position);
        Assert.AreEqual(34f, fall.Position.Y);
        Assert.IsTrue(fall.StoppedGoing(Vector2.UnitY));
    }

    [TestMethod]
    public void A_character_keeps_its_speed_beside_a_wall_it_did_not_reach()
    {
        var hero = Hero(new Vector2(130.495f, 50), new CharacterMotion { MoveSpeed = 90 });
        hero.Step(Dt, default);
        Assert.IsTrue(hero.IsGrounded);
        hero.Step(Dt, new CharacterInput(1));
        float gap = 144 - (hero.Position.X + Size.X);
        Assert.IsTrue(gap > 0.001f && gap < 0.009f, $"the step ended {gap} short of the wall");
        Assert.AreEqual(90f, hero.Velocity.X, "a wall it has not reached takes nothing from it");
        Assert.IsFalse(hero.IsOnWall);
        Assert.AreEqual(CharacterEvents.None, hero.Events & CharacterEvents.HitWall);

        hero.Step(Dt, new CharacterInput(1));
        Assert.AreEqual(132f, hero.Position.X, "the next step is cut by the wall");
        Assert.AreEqual(0f, hero.Velocity.X);
        Assert.IsTrue(hero.IsOnWall && (hero.Events & CharacterEvents.HitWall) != 0);
    }

    [TestMethod]
    public void A_character_does_not_bounce_off_a_ceiling_it_did_not_reach()
    {
        var hero = Hero(new Vector2(80, 17.005f), new CharacterMotion { Gravity = 0, CeilingReboundSpeed = 20 });
        hero.Launch(new Vector2(0, -60));
        hero.Step(Dt, default);
        float gap = hero.Position.Y - 16;
        Assert.IsTrue(gap > 0.001f && gap < 0.009f, $"the step ended {gap} under the ceiling");
        Assert.AreEqual(-60f, hero.Velocity.Y, "it still rises");
        Assert.AreEqual(CharacterEvents.None, hero.Events & CharacterEvents.HitCeiling);

        hero.Step(Dt, default);
        Assert.AreEqual(16f, hero.Position.Y);
        Assert.AreEqual(20f, hero.Velocity.Y, "the step the ceiling cuts is the one that sends it down");
        Assert.IsTrue((hero.Events & CharacterEvents.HitCeiling) != 0);
    }

    [TestMethod]
    public void A_landing_within_reach_closes_the_whole_way_to_the_floor()
    {
        var hero = Hero(new Vector2(80, 50 - 0.256f), new CharacterMotion { LandingReach = 1 });
        hero.Step(Dt, default);
        float gap = 50 - hero.Position.Y;
        Assert.IsTrue(hero.IsGrounded && gap > 0.001f && gap < 0.009f, $"landed {gap} over the floor");
        hero.Step(Dt, default);
        hero.Step(Dt, default);
        Assert.AreEqual(50f, hero.Position.Y, "and sank onto it");
        Assert.IsTrue(hero.IsGrounded && hero.LastMove.OnGround);
    }

    // ------------------------------------------------------------------ a move's allowance and a touch agree

    /// <summary>A floor from row <paramref name="floorRow"/> down and, optionally, a wall from a column on.</summary>
    private sealed class Ground(int tileSize, int floorRow, int wallColumn = int.MaxValue) : ICollisionGrid
    {
        public int TileSize => tileSize;
        public TileFlags FlagsAt(int x, int y) => y >= floorRow || x >= wallColumn ? TileFlags.Solid : TileFlags.None;
    }

    private static readonly float[] StepRates = [60, 100, 120, 240];

    /// <summary>The body's origin for a box whose top-left corner is <paramref name="corner"/>: the corner itself, or the box's centre.</summary>
    private static (Vector2 Origin, Vector2 Offset) Placed(bool cornerOrigin, Vector2 corner, Vector2 size) =>
        cornerOrigin ? (corner, size / 2) : (corner + size / 2, Vector2.Zero);

    [TestMethod]
    public void A_character_on_tiles_of_one_unit_stays_on_the_ground_at_any_step_rate()
    {
        var size = new Vector2(0.7f, 1.9f);
        foreach (bool cornerOrigin in new[] { true, false })
        foreach (float hz in StepRates)
        {
            float dt = 1 / hz;
            var world = new TilePhysicsWorld2D();
            world.AddTiles(world.CreateBody(default, BodyDescription.Static()), new Ground(1, 10));
            var (origin, offset) = Placed(cornerOrigin, new Vector2(5.3f, 10 - size.Y - 0.2f), size);
            var hero = CharacterController2D.Create(world, default, origin, size,
                new CharacterMotion { Gravity = 9.8f, MoveSpeed = 3, JumpSpeed = 5, MaxFallSpeed = 30, GroundSnap = 0 }, offset: offset);
            for (int i = 0; i < 400 && !hero.IsGrounded; i++) hero.Step(dt, default);
            int jumps = 0, landed = 0, left = 0;
            for (int i = 0; i < 10000; i++)
            {
                bool jump = i % 400 == 399;
                if (jump) jumps++;
                hero.Step(dt, new CharacterInput(i / 300 % 2 == 0 ? 1 : -1, jump));
                if ((hero.Events & CharacterEvents.Landed) != 0) landed++;
                if ((hero.Events & CharacterEvents.LeftGround) != 0) left++;
            }
            string which = $"{hz} Hz, {(cornerOrigin ? "corner" : "centre")} origin";
            Assert.AreEqual(jumps, left, $"{which}: it leaves the ground when it jumps and at no other time");
            Assert.AreEqual(jumps - 1, landed, $"{which}: one landing for each jump that came down");
        }
    }

    [TestMethod]
    public void A_box_moved_by_hand_stays_on_the_ground_when_a_step_of_fall_is_under_the_allowance()
    {
        // v += g dt; Move; if (OnGround) v = 0. With metres at 120 Hz, or a slow gravity on 16-unit tiles.
        foreach (bool cornerOrigin in new[] { true, false })
        foreach (var (gravity, hz, tile) in new[] { (9.8f, 60f, 1), (9.8f, 100f, 1), (9.8f, 120f, 1), (9.8f, 240f, 1), (3f, 60f, 16), (900f, 60f, 16) })
        foreach (var size in new[] { new Vector2(12, 14), new Vector2(0.7f, 1.9f) })
        {
            float dt = 1 / hz, floor = 10 * tile;
            var world = new TilePhysicsWorld2D();
            world.AddTiles(world.CreateBody(default, BodyDescription.Static()), new Ground(tile, 10));
            var (origin, offset) = Placed(cornerOrigin, new Vector2(20.3f, floor - size.Y - 0.25f), size);
            var body = world.CreateBody(default, BodyDescription.Kinematic(origin));
            world.AddShape(body, ShapeDescription.Box(size, offset));
            float fall = 0;
            int landedAt = -1, air = 0;
            for (int i = 0; i < 5000; i++)
            {
                fall += gravity * dt;
                var move = world.Move(body, new Vector2(0, fall * dt));
                if (move.OnGround)
                {
                    fall = 0;
                    if (landedAt < 0) landedAt = i;
                }
                else if (landedAt >= 0) air++;
            }
            string which = $"gravity {gravity} at {hz} Hz, tiles of {tile}, size {size}, {(cornerOrigin ? "corner" : "centre")} origin";
            Assert.IsTrue(landedAt >= 0, $"{which}: it lands");
            Assert.AreEqual(0, air, $"{which}: steps in the air after landing");
        }
    }

    [TestMethod]
    public void A_box_pushed_slowly_into_a_tile_wall_touches_it_in_every_step_once_it_has_reached_it()
    {
        var size = new Vector2(12, 14);
        foreach (bool cornerOrigin in new[] { true, false })
        foreach (float step in new[] { 0.0005f, 0.0003f, 0.00017f, 0.001f })
        foreach (int direction in new[] { 1, -1 })
        {
            // Walls at x 160 (going right) and, mirrored, a wall whose face is at x 0 (going left).
            var world = new TilePhysicsWorld2D();
            ICollisionGrid grid = direction > 0 ? new Ground(16, 10, wallColumn: 10) : new Mirrored();
            world.AddTiles(world.CreateBody(default, BodyDescription.Static()), grid);
            float x = direction > 0 ? 160 - size.X - 0.01f : 0.01f;
            var (origin, offset) = Placed(cornerOrigin, new Vector2(x, 160 - size.Y), size);
            var body = world.CreateBody(default, BodyDescription.Kinematic(origin));
            world.AddShape(body, ShapeDescription.Box(size, offset));
            int reachedAt = -1, apart = 0;
            for (int i = 0; i < 2000; i++)
            {
                var move = world.Move(body, new Vector2(direction * step, 0));
                if (move.HitWall && reachedAt < 0) reachedAt = i;
                else if (!move.HitWall && reachedAt >= 0) apart++;
            }
            string which = $"step {step} going {(direction > 0 ? "right" : "left")}, {(cornerOrigin ? "corner" : "centre")} origin";
            Assert.IsTrue(reachedAt >= 0, $"{which}: it reaches the wall");
            Assert.AreEqual(0, apart, $"{which}: steps without the wall after reaching it");
        }
    }

    [TestMethod]
    public void A_one_way_tile_catches_a_box_within_its_slack_as_TileMotion_says()
    {
        // A one-way row whose top is at y 48; the box's bottom starts up to a hundredth under it.
        var planks = new Rows(
            "..........",
            "..........",
            "..........",
            ".--------.",
            "##########");
        foreach (float under in new[] { 0f, 0.0005f, 0.002f, 0.005f, 0.0099f, 0.02f })
        foreach (float fall in new[] { 0.0004f, 0.3f, 2f, 7.5f })
        {
            var corner = new Vector2(40, 48 - Size.Y + under);
            var world = new TilePhysicsWorld2D();
            world.AddTiles(world.CreateBody(default, BodyDescription.Static()), planks);
            var body = world.CreateBody(default, BodyDescription.Kinematic(corner));
            world.AddShape(body, ShapeDescription.Box(Size, Size / 2));
            var move = world.Move(body, new Vector2(0, fall));
            var helper = TileMotion.Move(new RectF(corner.X, corner.Y, Size.X, Size.Y), new Vector2(0, fall), planks);
            Assert.AreEqual(helper.Position, move.Position, $"{under} under the plank, falling {fall}");
            Assert.AreEqual(helper.HitFloor, move.StoppedGoing(Vector2.UnitY), $"{under} under the plank, falling {fall}: stopped");
        }
    }

    /// <summary>A floor from row 10 down and a wall in the columns left of 0.</summary>
    private sealed class Mirrored : ICollisionGrid
    {
        public int TileSize => 16;
        public TileFlags FlagsAt(int x, int y) => y >= 10 || x < 0 ? TileFlags.Solid : TileFlags.None;
    }
}
