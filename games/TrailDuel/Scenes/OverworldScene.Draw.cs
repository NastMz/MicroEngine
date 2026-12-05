using System.Numerics;
using MicroEngine;
using MicroEngine.Graphics;
using MicroEngine.World;
using TrailDuel.Rules;
using TrailDuel.Ui;
using TrailDuel.Visuals;
using TrailDuel.World;

namespace TrailDuel.Scenes;

/// <summary>Overworld rendering: ground, objects and characters ordered by the row they stand on, effects and HUD.</summary>
internal sealed partial class OverworldScene
{
    private const int Tile = MapDef.TileSize;
    /// <summary>Orders what stands on the ground: a row covers the rows above it, and a character the row it walks out of.</summary>
    private readonly SortedRenderer _standing = new();

    private const int WaterFrames = TileArt.WaterFrames;
    private MapDef? _treesFor;
    /// <summary>The tree drawn on each tile of the current map (null where there is none), chosen once per map.</summary>
    private TreePlacement?[] _trees = [];

    /// <summary>The trees of the current map, laid out again when the map changes.</summary>
    private void RefreshTrees()
    {
        if (_treesFor == _map.Def) return;
        _treesFor = _map.Def;
        _trees = new TreePlacement?[_map.Width * _map.Height];
        for (int y = 0; y < _map.Height; y++)
        for (int x = 0; x < _map.Width; x++)
            _trees[y * _map.Width + x] = TreeLayout.At(_map.Def, x, y);
    }

    /// <summary>The camera position drawn this frame, between the start and the end of the scene's latest step.</summary>
    internal Vector2 CameraDrawPosition => Objects.DrawPosition2D(_cameraEntity);

    public override void Draw(IRenderer r)
    {
        // The rules keep moving the camera's Position; drawing shows it where the world interpolates it between steps.
        _camera.DrawPosition = CameraDrawPosition;
        DrawWorld(r);
        DrawHud(r);
    }

    private void DrawWorld(IRenderer r)
    {
        RefreshTrees();
        var atlas = _game.Atlas;
        var view = _camera.VisibleBounds;
        int x0 = Math.Max(0, (int)MathF.Floor(view.X / Tile) - 1), x1 = Math.Min(_map.Width - 1, (int)MathF.Ceiling(view.Right / Tile) + 1);
        int y0 = Math.Max(0, (int)MathF.Floor(view.Y / Tile) - 1), y1 = Math.Min(_map.Height - 1, (int)MathF.Ceiling(view.Bottom / Tile) + 2);

        r.PushCamera(_camera);
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
            DrawGround(r, x, y);
        r.Draw(atlas[$"ground:{_map.Def.Id}"], Vector2.Zero);

        // The depth is the row: within one, tiles, then item balls, then buildings (by their bottom row), then the
        // characters whose feet are in it, the lower ones last.
        var standing = _standing.Begin(r);
        for (int y = y0; y <= y1; y++)
        {
            standing.Depth = y;
            for (int x = x0; x <= x1; x++) DrawObject(standing, x, y);
        }
        foreach (var item in _map.Def.Items)
        {
            if (item.Y < y0 || item.Y > y1 || State.Has(item.Flag)) continue;
            standing.Depth = item.Y;
            standing.Draw(_game.Sprite("itemball"), new Vector2(item.X * Tile, item.Y * Tile + MathF.Round(MathX.Wave(Age + item.X, 0.8f, 1))));
        }
        for (int i = 0; i < _map.Def.Buildings.Count; i++)
        {
            var b = _map.Def.Buildings[i];
            int row = b.Y + b.H - 1;
            if (row < y0 || row > y1) continue;
            standing.Depth = row;
            standing.Draw(atlas[$"bld:{_map.Def.Id}:{i}"], new Vector2(b.X * Tile, b.Y * Tile));
        }
        foreach (var npc in _map.Npcs) if (npc.Visible) DrawStanding(standing, npc, y0, y1);
        DrawStanding(standing, _player, y0, y1);
        _standing.End();

        foreach (var (rx, ry, time) in _rustles)
        {
            int frame = Math.Min(2, (int)((Age - time) / 0.15f));
            r.Draw(atlas[$"t:rustle{frame}"], new Vector2(rx * Tile, ry * Tile));
        }
        _dust.Draw(r);
        if (HealGlow is { IsFinished: false } glow) DrawHealGlow(r, glow.Elapsed);
        if (_bubbleOn is { } bubbleActor)
        {
            float time = _bubble!.Elapsed, pop = time < 0.12f ? time / 0.12f : 1;
            var p = bubbleActor.DrawPosition + new Vector2(2, -20 + (1 - pop) * 6);
            r.Draw(_game.Sprite("bubble"), new Vector2(MathF.Round(p.X), MathF.Round(p.Y)));
        }
        r.PopCamera();
    }

    private void DrawGround(IRenderer r, int x, int y)
    {
        var kind = _map.KindAt(x, y);
        var pos = new Vector2(x * Tile, y * Tile);
        var atlas = _game.Atlas;
        var sprite = kind switch
        {
            TileKind.Flowers => atlas[$"t:flowers{(int)(Art.Hash(x, y, 33) * TileArt.FlowerKinds) * TileArt.FlowerFrames + (int)(Age * 1.6f + x * 0.37f + y * 0.21f) % TileArt.FlowerFrames}"],
            TileKind.TallGrass => atlas[$"t:tall{(int)(Age * 0.9f + (x + y) * 0.5f) % 2}"],
            TileKind.Path => atlas[$"t:path{AutotileMask(x, y)}"],
            TileKind.Water => atlas[$"t:water{AutotileMask(x, y)}_{(int)(Age * 5f) % WaterFrames}"],
            TileKind.Ledge => atlas[$"t:ledge{(_map.KindAt(x - 1, y) == TileKind.Ledge ? 1 : 0) | (_map.KindAt(x + 1, y) == TileKind.Ledge ? 2 : 0)}"],
            TileKind.Wall => atlas[_map.KindAt(x, y + 1) == TileKind.Wall ? "t:walltop" : (x % 4 == 2 && !_map.Def.Id.Equals("hall") ? "t:wallwin" : "t:wall")],
            TileKind.Mat => atlas["t:mat"],
            TileKind.Carpet => atlas[$"t:carpet{AutotileMask(x, y)}"],
            TileKind.Rug => atlas["t:rug"],
            TileKind.Void => null,
            _ => _map.Def.Id is "hall" or "shrine" ? atlas["t:stone"] : _map.Def.Indoor ? atlas[$"t:floor{(x + y) % 2}"] : atlas[$"t:grass{(int)(Art.Hash(x, y, 31) * 4)}"],
        };
        if (sprite is not null) r.Draw(sprite, pos);
        if (kind == TileKind.Water)
        {
            // Concave corners: both edge neighbours are water but the diagonal is land.
            bool W(int tx, int ty) => _map.KindAt(tx, ty) == TileKind.Water || !Layer.InBounds(tx, ty);
            for (int c = 0; c < 4; c++)
            {
                int dx = c % 2 == 0 ? -1 : 1, dy = c < 2 ? -1 : 1;
                if (W(x + dx, y) && W(x, y + dy) && !W(x + dx, y + dy)) r.Draw(atlas[$"t:waterin{c}"], pos);
            }
        }
    }

    private const int DoorMarker = 255;
    private TileLayer? _layer;
    private int[] _masks = [];
    private MapDef? _layerFor;

    /// <summary>The map as a tile-id layer (TileKind values) for autotiling; building doors count as path.</summary>
    private TileLayer Layer
    {
        get
        {
            if (_layer is not null && _layerFor == _map.Def) return _layer;
            var layer = new TileLayer(_map.Width, _map.Height);
            for (int y = 0; y < _map.Height; y++)
            for (int x = 0; x < _map.Width; x++)
                layer[x, y] = (int)_map.KindAt(x, y);
            foreach (var b in _map.Def.Buildings) layer[b.X + b.DoorX, b.Y + b.H - 1] = DoorMarker;
            _layerFor = _map.Def;
            _layer = layer;
            _masks = AutotileMasks(layer);
            return layer;
        }
    }

    /// <summary>
    /// The autotile mask of the tile at (<paramref name="x"/>, <paramref name="y"/>): which neighbours join its path,
    /// water, carpet or counter. Maps never change while shown, so the masks are worked out once per map.
    /// </summary>
    private int AutotileMask(int x, int y)
    {
        _ = Layer; // rebuilds the layer and its masks when the map changed
        return _masks[y * _map.Width + x];
    }

    private int[] AutotileMasks(TileLayer layer)
    {
        var masks = new int[_map.Width * _map.Height];
        for (int y = 0; y < _map.Height; y++)
        for (int x = 0; x < _map.Width; x++)
            masks[y * _map.Width + x] = _map.KindAt(x, y) switch
            {
                TileKind.Path => Autotile.Mask4(layer, x, y, id => id == (int)TileKind.Path || id == DoorMarker, outsideMatches: true),
                TileKind.Water => Autotile.Mask4(layer, x, y, id => id == (int)TileKind.Water, outsideMatches: true),
                TileKind.Carpet => Autotile.Mask4(layer, x, y, id => id == (int)TileKind.Carpet || id == (int)TileKind.Mat, outsideMatches: false),
                TileKind.Counter => Autotile.Mask4(layer, x, y, id => id == (int)TileKind.Counter, outsideMatches: false),
                _ => 0,
            };
        return masks;
    }

    private void DrawObject(IRenderer r, int x, int y)
    {
        var kind = _map.KindAt(x, y);
        var pos = new Vector2(x * Tile, y * Tile);
        var atlas = _game.Atlas;
        var sprite = kind switch
        {
            TileKind.Tree or TileKind.Pine => _trees[y * _map.Width + x]?.Sprite(atlas),
            TileKind.Rock => atlas["t:rock"],
            TileKind.Bush => atlas["t:bush"],
            TileKind.Fence => atlas[$"t:fence{(_map.KindAt(x - 1, y) == TileKind.Fence ? 1 : 0) | (_map.KindAt(x + 1, y) == TileKind.Fence ? 2 : 0)}"],
            TileKind.Bookshelf => atlas["t:bookshelf"],
            TileKind.Bed => atlas[_map.KindAt(x, y - 1) == TileKind.Bed ? "t:bedbottom" : "t:bedtop"],
            TileKind.Table or TileKind.Pedestal => atlas[$"t:table{(IsTable(x - 1, y) ? 1 : 0) | (IsTable(x + 1, y) ? 2 : 0)}"],
            TileKind.Plant => atlas["t:plant"],
            TileKind.Counter => atlas[$"t:counter{AutotileMask(x, y)}"],
            TileKind.Tv => atlas["t:tv"],
            TileKind.Kitchen => atlas["t:kitchen"],
            TileKind.Altar => atlas["t:altar"],
            TileKind.Shelf => atlas["t:shelf"],
            TileKind.Machine => atlas["t:machine"],
            TileKind.Statue => atlas["t:statue"],
            _ => null,
        };
        if (sprite is not null) r.Draw(sprite, pos);
        if (_map.SignAt(x, y) is not null) r.Draw(_game.Sprite("t:sign"), pos);
        if (kind == TileKind.Pedestal && _map.Def.Id == "lab") DrawStarterOrb(r, x, y);
    }

    private bool IsTable(int x, int y) => _map.KindAt(x, y) is TileKind.Table or TileKind.Pedestal;

    private void DrawStarterOrb(IRenderer r, int x, int y)
    {
        int index = x - 4;
        if (index < 0 || index >= SpeciesDex.Starters.Length) return;
        string id = SpeciesDex.Starters[index];
        if (State.Has("starter") && (id == State.StarterId || id == GameState.RivalStarterFor(State.StarterId))) return;
        float bob = _previewSpecies == id ? MathF.Round(MathX.Wave(Age, 2, 1.5f)) - 1 : 0;
        r.Draw(_game.Sprite("orbsmall"), new Vector2(x * Tile + 8, y * Tile + 6 + bob));
    }

    /// <summary>Draws an actor at the depth of its feet, when their row is one of those on screen.</summary>
    private void DrawStanding(SortedRenderer standing, Actor a, int firstRow, int lastRow)
    {
        float feet = (a.PixelPosition.Y + Tile - 1) / Tile;
        int row = (int)MathF.Floor(feet);
        if (row < firstRow || row > lastRow) return;
        standing.Depth = feet;
        DrawActor(standing, a);
    }

    private void DrawActor(IRenderer r, Actor a)
    {
        var p = a.DrawPosition;
        r.Draw(_game.Sprite("t:shadow"), p + new Vector2(0, 1));
        int frame = a.Frame;
        if (a == _player && !a.Moving && _bumpTimer > 0 && !Busy && AnyDirectionHeld()) frame = a.BumpFrame(Age);
        var sprite = CharacterArt.Sprite(_game.Atlas, a.Look.Key, a.Facing, frame);
        var s = a.DrawSpritePosition;
        r.Draw(sprite, new Vector2(MathF.Round(s.X), MathF.Round(s.Y)));
        // Tall grass hides the feet of anyone standing in it.
        if (!a.Hopping && _map.KindAt(a.X, a.Y) == TileKind.TallGrass && !a.Moving)
            r.Draw(_game.Sprite("t:tallover"), new Vector2(a.X * Tile, a.Y * Tile));
    }

    private bool AnyDirectionHeld() => Input.Down("up") || Input.Down("down") || Input.Down("left") || Input.Down("right");

    /// <summary>The shrine's altar columns, where the heal glow rises.</summary>
    private static readonly int[] AltarColumns = [3, 7];
    // Effect colours parsed once instead of every frame.
    private static readonly Color HealGlowColor = Color.Hex("f8a0c0").WithAlpha(0.35f), CanopyShade = Color.Hex("cfebd6"),
        LightShaft = Color.Hex("fff4c0").WithAlpha(0.012f);

    /// <summary>Light rises from the altars while the jingle plays; <paramref name="t"/> is the seconds it has been up.</summary>
    private void DrawHealGlow(IRenderer r, float t)
    {
        r.SetBlendMode(BlendMode.Additive);
        foreach (int ax in AltarColumns)
        {
            var c = new Vector2(ax * Tile + 8, 2 * Tile - 2);
            float pulse = 0.5f + 0.5f * MathF.Sin(t * 9);
            r.FillCircle(c, 6 + pulse * 4, HealGlowColor);
            for (int i = 0; i < 4; i++)
            {
                float rise = (t * 30 + i * 9) % 30;
                r.FillRect(new RectF(c.X - 4 + i * 2.5f, c.Y + 6 - rise, 1, 2), Pal.White.WithAlpha(0.8f * (1 - rise / 30)));
            }
        }
        r.SetBlendMode(BlendMode.Alpha);
    }

    private void DrawHud(IRenderer r)
    {
        if (_map.Def.Backdrop == Backdrop.Forest)
        {
            // Canopy shade and slow-drifting shafts of light give the wood its own mood.
            r.SetBlendMode(BlendMode.Multiply);
            r.FillRect(TrailDuelGame.Canvas, CanopyShade);
            r.SetBlendMode(BlendMode.Additive);
            for (int i = 0; i < 3; i++)
            {
                float x = (i * 130 + Age * 4) % 420 - 80;
                for (int s = 0; s < 12; s++)
                    r.FillTriangle(new Vector2(x + s * 2, 0), new Vector2(x + s * 2 + 30, 0), new Vector2(x + s * 2 + 70, TrailDuelGame.CanvasHeight), LightShaft);
            }
            r.SetBlendMode(BlendMode.Alpha);
        }
        if (_bannerTime is >= 0 and < 2.6f)
        {
            float slide = _bannerTime < 0.3f ? 1 - _bannerTime / 0.3f : _bannerTime > 2.2f ? (_bannerTime - 2.2f) / 0.4f : 0;
            int w = Font.MeasureWidth(_bannerText) + 20;
            var rect = new RectF(6, 6 - slide * 30, w, 18);
            UiKit.Box(r, rect);
            UiKit.Text(r, Font, _bannerText, rect.X + 10, rect.Y + 5);
        }
        if (_previewSpecies is { } species) DrawStarterPreview(r, species);
        // The fade darkens the world, not the dialogue: narration over a dark screen must stay readable.
        if (_fade > 0) r.FillRect(TrailDuelGame.Canvas, Pal.Ink.WithAlpha(_fade));
        _text.Draw(r);
        _choice.Draw(r, new Vector2(316, 130));
        if (_flash) r.FillRect(TrailDuelGame.Canvas, Pal.White.WithAlpha(0.85f));
    }

    private void DrawStarterPreview(IRenderer r, string species)
    {
        var data = SpeciesDex.Get(species);
        var rect = new RectF(98, 18, 124, 108);
        UiKit.Box(r, rect);
        r.FillGradient(new RectF(rect.X + 4, rect.Y + 4, rect.Width - 8, 70), Pal.Sky.WithAlpha(0.6f), Pal.Cream, 6);
        r.Draw(_game.Sprite("platform:enemy"), new Vector2(160, 72));
        float bob = MathF.Round(MathX.Wave(Age, 1.2f, 1.5f));
        r.Draw(_game.Atlas[$"front:{species}"], new Vector2(160, 74 + bob));
        UiKit.Text(r, Font, data.Name, rect.X + 10, rect.Y + 82);
        int bw = UiKit.TypeBadgeWidth(Font, data.Type);
        UiKit.TypeBadge(r, Font, data.Type, rect.Right - bw - 10, rect.Y + 81);
        UiKit.Text(r, Font, "Lv. 5", rect.X + 10, rect.Y + 93, UiKit.Muted);
    }
}
