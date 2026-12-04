using System.Numerics;
using MicroEngine;
using MicroEngine.Graphics;
using MicroEngine.Kernel;
using MicroEngine.Physics;
using MicroEngine.Physics.Tiles;
using MicroEngine.Scenes;
using MicroEngine.World;

namespace PhysicsPlayground;

/// <summary>
/// A top-down room on the tile backend whose obstacles are the game's own objects, not bodies: a door that is solid
/// while it is closed and pots that are solid until they break. The game gathers the boxes of what is solid now into
/// one list, and the character's moves stop at them; nothing is created, moved or destroyed in the physics world when
/// a door opens or a pot breaks.
/// </summary>
public sealed class RoomScene : Scene
{
    private const int Tile = 16;
    private static readonly Vector2 Size = new(12, 12);

    // Two rooms and a doorway two tiles tall between them.
    private static readonly string[] Rows =
    [
        "####################",
        "#.........#........#",
        "#.........#........#",
        "#.........#........#",
        "#..................#",
        "#..................#",
        "#.........#........#",
        "#.........#........#",
        "#.........#........#",
        "#.........#........#",
        "####################",
    ];

    private readonly TileGrid _grid = new(TileLayer.Parse(Rows, new Dictionary<char, int> { ['#'] = 1 }), Tile, new Dictionary<int, TileFlags> { [1] = TileFlags.Solid });

    #region things
    /// <summary>An object of the game with a box of its own: it is no body of the physics world.</summary>
    private sealed class Thing(RectF box, bool isDoor)
    {
        public RectF Box { get; } = box;
        public bool IsDoor { get; } = isDoor;
        /// <summary>An open door, a broken pot.</summary>
        public bool Gone { get; set; }
    }

    private readonly List<Thing> _things =
    [
        new(new RectF(160, 64, 16, 32), isDoor: true),
        new(new RectF(60, 30, 12, 12), isDoor: false),
        new(new RectF(84, 120, 12, 12), isDoor: false),
        new(new RectF(230, 70, 12, 12), isDoor: false),
    ];

    // The boxes that are solid for the character now, and which thing each one is. One list, kept and refilled.
    private readonly List<RectF> _solids = [];
    private readonly List<int> _which = [];
    private int _against = -1;
    #endregion

    /// <summary>The character.</summary>
    public TopDownController2D Hero { get; private set; } = null!;
    /// <summary>Whether the door is open.</summary>
    public bool DoorOpen => _things[0].Gone;
    /// <summary>How many pots are whole.</summary>
    public int PotsLeft => _things.Count(t => !t.IsDoor && !t.Gone);

    public override void Enter()
    {
        #region world
        // This scene's world is the tile backend: a grid, a character, and nothing else.
        var world = new TilePhysicsWorld2D();
        Systems.Add(new ScenePhysics(world) { SyncTransforms = false });
        world.AddTiles(world.CreateBody(default, BodyDescription.Static()), _grid, _grid.Layer.Width, _grid.Layer.Height);
        // The character's position is its box's top-left corner: on the tile backend such a body is placed exactly.
        Hero = Physics.Track(TopDownController2D.Create(world, default, new Vector2(40, 74), Size, new TopDownMotion { MoveSpeed = 80 }, offset: Size / 2));
        // Its moves stop at the list too. The list is read at each move, so the filter is set once.
        Hero.Filter = Hero.Filter with { Solids = _solids };
        #endregion
    }

    public override void Update(float dt)
    {
        if (Input.Pressed("pause")) { Game.Scenes.Pop(); return; }

        #region step
        // What is solid for the character in this step: every thing that is still there.
        _solids.Clear();
        _which.Clear();
        for (int i = 0; i < _things.Count; i++)
        {
            if (_things[i].Gone) continue;
            _solids.Add(_things[i].Box);
            _which.Add(i);
        }
        var move = Hero.Step(dt, new Vector2(Input.Axis("left", "right"), Input.Axis("up", "down")));

        // The thing the character is against: a contact with one of the move's solids says which.
        _against = -1;
        foreach (ref readonly var contact in move.Contacts)
            if (contact.Solid is { } index) _against = _which[index];

        // A strike opens the door or breaks the pot. From the next move on it is not in the list.
        if (Input.Pressed("confirm") && _against >= 0) _things[_against].Gone = true;
        #endregion
    }

    /// <summary>The scene's own state (the world and the character hash themselves).</summary>
    public override void HashState(StateHasher hash)
    {
        foreach (var thing in _things) hash.Add(thing.Gone);
        hash.Add(_against);
    }

    public override void Draw(IRenderer r)
    {
        for (int y = 0; y < _grid.Layer.Height; y++)
        for (int x = 0; x < _grid.Layer.Width; x++)
            if (_grid.Layer[x, y] != 0) r.FillRect(new RectF(x * Tile, y * Tile, Tile, Tile), Color.Hex("566c86"));
        for (int i = 0; i < _things.Count; i++)
        {
            var thing = _things[i];
            if (thing.Gone)
            {
                // An open door is its frame; a broken pot is its shards.
                if (thing.IsDoor) r.FillRect(thing.Box with { Width = 3 }, Color.Hex("73eff7"));
                else r.FillRect(new RectF(thing.Box.X + 2, thing.Box.Bottom - 3, thing.Box.Width - 4, 3), Color.Hex("5d275d"));
                continue;
            }
            var color = thing.IsDoor ? Color.Hex("73eff7") : Color.Hex("ffcd75");
            r.FillRect(thing.Box, i == _against ? Color.Hex("f4f4f4") : color);
        }
        r.FillRect(new RectF(Hero.Position.X, Hero.Position.Y, Size.X, Size.Y), Color.Hex("41a6f6"));
        Font.Draw(r, "MOVE: ARROWS   STRIKE WHAT YOU ARE AGAINST: Z", new Vector2(20, 4), Color.White);
    }
}
