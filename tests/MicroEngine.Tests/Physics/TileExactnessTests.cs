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
}
