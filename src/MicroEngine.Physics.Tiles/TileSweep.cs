using System.Numerics;
using MicroEngine.World;

namespace MicroEngine.Physics.Tiles;

/// <summary>A tile grid as obstacles: cell (x, y) covers <c>Origin + (x, y) × TileSize</c>.</summary>
internal readonly record struct GridObstacle(ICollisionGrid Grid, Vector2 Origin, int Source, bool OneWayAllowed = true);

/// <summary>A rectangle as an obstacle; one-way ones only stop boxes coming down onto their top.</summary>
internal readonly record struct BoxObstacle(RectF Rect, bool OneWay, int Source);

/// <summary>
/// The swept test of the tile mover, one axis at a time: a box moves along X or Y by a distance and stops flush against
/// the first solid cell or rectangle in its way, including thin ones lying wholly between where it starts and where it
/// would end (the tunnelling of the old sub-stepped test, ARCH-1 D6). One-way cells and rectangles stop only a box
/// moving down whose bottom started at or above their top.
/// </summary>
internal static class TileSweep
{
    /// <summary>The slack of the one-way rule: a box whose bottom is this far below a platform's top still lands on it.</summary>
    public const float OneWaySlack = 0.01f;

    /// <summary>
    /// The exact rule's rounding allowance: a box flush against a surface may end a few ulps inside it (the flush position
    /// is computed as the surface's edge minus the box's size), so overlaps up to this depth count as touching, not
    /// overlapping.
    /// </summary>
    public const float Tolerance = 1e-3f;

    /// <summary>
    /// Moves <paramref name="box"/> by <paramref name="d"/> along one axis.
    /// </summary>
    /// <param name="box">Where the box starts.</param>
    /// <param name="d">The distance, signed.</param>
    /// <param name="horizontal">X (true) or Y.</param>
    /// <param name="grids">The tile grids in the way.</param>
    /// <param name="boxes">The rectangles in the way.</param>
    /// <param name="ignoreOneWay">Pass through one-way cells and rectangles.</param>
    /// <param name="compatible">
    /// The rule of <see cref="TileMotion"/> for an unobstructed sweep: cells the box overlaps at its destination block
    /// it even when it already overlapped them (it is pushed out to their edge), the cell or rectangle whose centre is
    /// nearest wins, and rectangles it overlapped at the start are ignored; the exact rule otherwise applies only when
    /// something lies wholly between the start and the destination. False: the exact rule always (the world's mover):
    /// the obstacle with the nearest leading edge among those the box did not overlap at the start.
    /// </param>
    /// <param name="blocked">Whether something stopped the box.</param>
    /// <param name="source">The source id of what stopped it.</param>
    /// <param name="exact">
    /// For the world's mover (<paramref name="compatible"/> false): the box's left and top edges are numbers the
    /// caller keeps (a body whose origin is its box's top-left corner), so tiles are counted with the arithmetic of
    /// <see cref="TileMotion"/>: no allowance on those edges, <see cref="Tolerance"/> on the right and bottom ones,
    /// which are sums. False: every edge is a sum and carries the allowance.
    /// </param>
    /// <returns>The box after the sweep: flush against what stopped it, or moved by <paramref name="d"/>.</returns>
    public static RectF Sweep(RectF box, float d, bool horizontal, ReadOnlySpan<GridObstacle> grids, ReadOnlySpan<BoxObstacle> boxes,
        bool ignoreOneWay, bool compatible, out bool blocked, out int source, bool exact = false)
    {
        var moved = horizontal ? box.Offset(d, 0) : box.Offset(0, d);
        RectF block;
        bool found;
        if (!compatible)
        {
            // A move of no length meets nothing.
            block = default;
            source = -1;
            if (d != 0)
                found = exact
                    ? Meets(box, moved, d, horizontal, grids, boxes, ignoreOneWay, out block, out source)
                    : Swept(box, moved, d, horizontal, grids, boxes, ignoreOneWay, requireGap: false, Tolerance, out block, out source);
            else found = false;
        }
        else if (d != 0 && Swept(box, moved, d, horizontal, grids, boxes, ignoreOneWay, requireGap: true, 0, out block, out source))
            found = true;
        else
            found = Overlapping(moved, box, horizontal, grids, boxes, ignoreOneWay, ignoreStartOverlaps: false, out block, out source, 0);
        blocked = found;
        if (!found) return moved;
        if (horizontal)
        {
            if (d > 0) return box with { X = block.Left - box.Width };
            if (d < 0) return box with { X = block.Right };
        }
        else
        {
            if (d > 0) return box with { Y = block.Top - box.Height };
            if (d < 0) return box with { Y = block.Bottom };
        }
        return box;
    }

    /// <summary>
    /// Whether <paramref name="box"/> overlaps an obstacle (the old <c>TileMotion</c> test): cells it overlaps that block
    /// (one-way ones only when it came down onto them from <paramref name="previous"/>), and rectangles it overlaps that
    /// <paramref name="previous"/> did not; the one whose centre is nearest <paramref name="previous"/>'s wins.
    /// </summary>
    public static bool Overlapping(RectF box, RectF previous, bool horizontal, ReadOnlySpan<GridObstacle> grids, ReadOnlySpan<BoxObstacle> boxes,
        bool ignoreOneWay, bool ignoreStartOverlaps, out RectF block, out int source, float eps = 0)
    {
        bool found = false;
        block = default;
        source = -1;
        foreach (var g in grids)
        {
            int ts = g.Grid.TileSize;
            float left = box.Left - g.Origin.X, right = box.Right - g.Origin.X, top = box.Top - g.Origin.Y, bottom = box.Bottom - g.Origin.Y;
            int x0 = (int)MathF.Floor(left / ts), x1 = (int)MathF.Floor((right - 0.001f) / ts);
            int y0 = (int)MathF.Floor(top / ts), y1 = (int)MathF.Floor((bottom - 0.001f) / ts);
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var flags = g.Grid.FlagsAt(x, y);
                var tile = new RectF(x * ts + g.Origin.X, y * ts + g.Origin.Y, ts, ts);
                bool solid = (flags & TileFlags.Solid) != 0;
                bool oneWay = !solid && g.OneWayAllowed && !ignoreOneWay && !horizontal && (flags & TileFlags.OneWay) != 0
                    && previous.Bottom <= tile.Top + OneWaySlack && box.Bottom > tile.Top;
                if (!solid && !oneWay) continue;
                if (ignoreStartOverlaps && Hits(previous, tile, eps)) continue;
                if (!found || Closer(tile, block, previous, horizontal)) { block = tile; source = g.Source; }
                found = true;
            }
        }
        foreach (var b in boxes)
        {
            var s = b.Rect;
            if (!Hits(box, s, eps) || Hits(previous, s, eps)) continue;
            if (b.OneWay && (ignoreOneWay || horizontal || !(previous.Bottom <= s.Top + OneWaySlack && box.Bottom > s.Top))) continue;
            if (!found || Closer(s, block, previous, horizontal)) { block = s; source = b.Source; }
            found = true;
        }
        return found;
    }

    /// <summary>
    /// The obstacle with the nearest leading edge among those the swept area from <paramref name="box"/> to
    /// <paramref name="moved"/> crosses and <paramref name="box"/> does not overlap; with <paramref name="requireGap"/>,
    /// only when one of them lies wholly between the two (neither overlaps it).
    /// </summary>
    private static bool Swept(RectF box, RectF moved, float d, bool horizontal, ReadOnlySpan<GridObstacle> grids, ReadOnlySpan<BoxObstacle> boxes,
        bool ignoreOneWay, bool requireGap, float eps, out RectF block, out int source)
    {
        var swept = Union(box, moved);
        bool found = false, gap = false;
        float best = 0;
        block = default;
        source = -1;
        foreach (var g in grids)
        {
            int ts = g.Grid.TileSize;
            int x0 = (int)MathF.Floor((swept.Left - g.Origin.X) / ts), x1 = (int)MathF.Floor((swept.Right - g.Origin.X - 0.001f) / ts);
            int y0 = (int)MathF.Floor((swept.Top - g.Origin.Y) / ts), y1 = (int)MathF.Floor((swept.Bottom - g.Origin.Y - 0.001f) / ts);
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var tile = new RectF(x * ts + g.Origin.X, y * ts + g.Origin.Y, ts, ts);
                if (!Hits(swept, tile, eps) || Hits(box, tile, eps)) continue;
                var flags = g.Grid.FlagsAt(x, y);
                bool solid = (flags & TileFlags.Solid) != 0;
                bool oneWay = !solid && g.OneWayAllowed && !ignoreOneWay && !horizontal && (flags & TileFlags.OneWay) != 0
                    && box.Bottom <= tile.Top + OneWaySlack && moved.Bottom > tile.Top;
                if (!solid && !oneWay) continue;
                // The exact rule treats the grid as one shape: the face between two solid cells is not a surface, so a
                // box that starts sunk into tiles is not stopped by the next one.
                if (solid && !requireGap && (g.Grid.FlagsAt(horizontal ? x - Math.Sign(d) : x, horizontal ? y : y - Math.Sign(d)) & TileFlags.Solid) != 0) continue;
                Consider(tile, g.Source, moved, d, horizontal, eps, ref found, ref gap, ref best, ref block, ref source);
            }
        }
        foreach (var b in boxes)
        {
            var s = b.Rect;
            if (!Hits(swept, s, eps) || Hits(box, s, eps)) continue;
            if (b.OneWay && (ignoreOneWay || horizontal || !(box.Bottom <= s.Top + OneWaySlack && moved.Bottom > s.Top))) continue;
            Consider(s, b.Source, moved, d, horizontal, eps, ref found, ref gap, ref best, ref block, ref source);
        }
        return found && (gap || !requireGap);
    }

    private static void Consider(RectF obstacle, int id, RectF moved, float d, bool horizontal, float eps, ref bool found, ref bool gap, ref float best, ref RectF block, ref int source)
    {
        // The leading edge the moving box meets first: the nearest one in the direction of motion.
        float edge = horizontal ? (d > 0 ? obstacle.Left : -obstacle.Right) : (d > 0 ? obstacle.Top : -obstacle.Bottom);
        if (!Hits(moved, obstacle, eps)) gap = true;
        if (found && edge >= best) return;
        found = true;
        best = edge;
        block = obstacle;
        source = id;
    }

    /// <summary>
    /// The world's mover for a box whose left and top edges are exact numbers: the first surface the box meets going
    /// <paramref name="d"/> along one axis. A surface is met when its face is in front of the box (a face the box is
    /// already past, by more than <see cref="Tolerance"/>, belongs to something it started inside and does not stop
    /// it), the box would go past that face, and the two overlap across the axis. For tile cells "go past" and
    /// "overlap" are counted with the arithmetic of <see cref="TileMotion"/>: any amount at the box's left and top
    /// edges, more than 0.001 at its right and bottom edges, which are sums. A one-way cell catches a box whose
    /// bottom starts within <see cref="OneWaySlack"/> under its top, as the helper's does. A grid is one shape: the
    /// face between two solid cells is not a surface.
    /// </summary>
    private static bool Meets(RectF box, RectF moved, float d, bool horizontal, ReadOnlySpan<GridObstacle> grids, ReadOnlySpan<BoxObstacle> boxes,
        bool ignoreOneWay, out RectF block, out int source)
    {
        bool found = false;
        float best = 0;
        block = default;
        source = -1;
        int sign = Math.Sign(d);
        foreach (var g in grids)
        {
            int ts = g.Grid.TileSize;
            float left = MathF.Min(box.Left, moved.Left) - g.Origin.X, right = MathF.Max(box.Right, moved.Right) - g.Origin.X;
            float top = MathF.Min(box.Top, moved.Top) - g.Origin.Y, bottom = MathF.Max(box.Bottom, moved.Bottom) - g.Origin.Y;
            int x0 = (int)MathF.Floor(left / ts), x1 = (int)MathF.Floor((right - 0.001f) / ts);
            int y0 = (int)MathF.Floor(top / ts), y1 = (int)MathF.Floor((bottom - 0.001f) / ts);
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var flags = g.Grid.FlagsAt(x, y);
                bool solid = (flags & TileFlags.Solid) != 0;
                if (!solid && (flags & TileFlags.OneWay) == 0) continue;
                var tile = new RectF(x * ts + g.Origin.X, y * ts + g.Origin.Y, ts, ts);
                if (!solid)
                {
                    // The one-way rule says by itself that the face is in front of the box.
                    if (!g.OneWayAllowed || ignoreOneWay || horizontal || !(box.Bottom <= tile.Top + OneWaySlack && moved.Bottom > tile.Top)) continue;
                }
                else
                {
                    if (!Ahead(box, tile, sign, horizontal)) continue;
                    if ((g.Grid.FlagsAt(horizontal ? x - sign : x, horizontal ? y : y - sign) & TileFlags.Solid) != 0) continue;
                }
                Nearest(tile, g.Source, sign, horizontal, ref found, ref best, ref block, ref source);
            }
        }
        var swept = Union(box, moved);
        foreach (var b in boxes)
        {
            var s = b.Rect;
            if (!Hits(swept, s, Tolerance) || Hits(box, s, Tolerance)) continue;
            if (b.OneWay && (ignoreOneWay || horizontal || !(box.Bottom <= s.Top + OneWaySlack && moved.Bottom > s.Top))) continue;
            Nearest(s, b.Source, sign, horizontal, ref found, ref best, ref block, ref source);
        }
        return found;
    }

    /// <summary>Whether the face of <paramref name="obstacle"/> that a box going <paramref name="sign"/> along the axis meets is in front of the box, or behind its front by no more than <see cref="Tolerance"/>.</summary>
    private static bool Ahead(RectF box, RectF obstacle, int sign, bool horizontal) => horizontal
        ? (sign > 0 ? obstacle.Left >= box.Right - Tolerance : obstacle.Right <= box.Left + Tolerance)
        : (sign > 0 ? obstacle.Top >= box.Bottom - Tolerance : obstacle.Bottom <= box.Top + Tolerance);

    private static void Nearest(RectF obstacle, int id, int sign, bool horizontal, ref bool found, ref float best, ref RectF block, ref int source)
    {
        float edge = horizontal ? (sign > 0 ? obstacle.Left : -obstacle.Right) : (sign > 0 ? obstacle.Top : -obstacle.Bottom);
        if (found && edge >= best) return;
        found = true;
        best = edge;
        block = obstacle;
        source = id;
    }

    /// <summary>
    /// Adds to <paramref name="sources"/> (once each, in obstacle order) every obstacle <paramref name="box"/> touches
    /// on the side whose surfaces have <paramref name="normal"/> ((0, -1): what is under it; (0, 1): over it; (1, 0):
    /// at its left; (-1, 0): at its right). A box touches a surface when it is where that surface would stop it, or
    /// past the surface's face by no more than a move is let in: the two rules are one, edge by edge, so a move that
    /// was not stopped and ended at or past a face ends touching it.
    /// <list type="bullet">
    /// <item>With <paramref name="exact"/>, against a tile: at the left and top edges, which are exact numbers, the
    /// very number a stop gives; at the right and bottom edges, that number, or the edge at or past the face and not
    /// counted inside the cell by the mover's own arithmetic (0.001).</item>
    /// <item>Otherwise, and against a rectangle in either case: within <see cref="Tolerance"/> of where the surface
    /// would stop it, or at or past the face by no more than <see cref="Tolerance"/>, with the mover's comparisons.</item>
    /// </list>
    /// </summary>
    public static void Touching(RectF box, Vector2 normal, ReadOnlySpan<GridObstacle> grids, ReadOnlySpan<BoxObstacle> boxes, bool ignoreOneWay, bool exact, List<int> sources)
    {
        bool vertical = normal.X == 0;
        bool below = normal.Y < 0, leftSide = normal.X > 0;
        bool forward = vertical ? below : !leftSide;
        foreach (var g in grids)
        {
            int ts = g.Grid.TileSize;
            // The cells across the axis, as a sweep along it counts them (with every edge a sum: one more each way,
            // and the comparison below decides).
            float lo = vertical ? box.Left - g.Origin.X : box.Top - g.Origin.Y, hi = vertical ? box.Right - g.Origin.X : box.Bottom - g.Origin.Y;
            int c0 = (int)MathF.Floor(lo / ts), c1 = (int)MathF.Floor((exact ? hi - 0.001f : hi) / ts);
            // The rows (or columns) whose face can be at the box's edge.
            float edge = vertical ? (below ? box.Bottom : box.Top) - g.Origin.Y : (leftSide ? box.Left : box.Right) - g.Origin.X;
            int at = (int)MathF.Floor(edge / ts);
            int inside = (int)MathF.Floor((edge - 0.001f) / ts);
            bool hit = false;
            for (int r = at - 1; r <= at + 1 && !hit; r++)
            for (int c = c0; c <= c1 && !hit; c++)
            {
                int x = vertical ? c : r, y = vertical ? r : c;
                var flags = g.Grid.FlagsAt(x, y);
                bool solid = (flags & TileFlags.Solid) != 0;
                if (!solid && !(vertical && below && g.OneWayAllowed && !ignoreOneWay && (flags & TileFlags.OneWay) != 0)) continue;
                var tile = new RectF(x * ts + g.Origin.X, y * ts + g.Origin.Y, ts, ts);
                if (!exact) hit = Across(box, tile, vertical) && Near(box, tile, vertical, forward);
                else if (AtRest(box, tile, vertical, forward) == 0) hit = true;
                // The edge is a sum: at or past the face of row r, and not inside it by the mover's count.
                else hit = forward && inside < r && edge >= (float)r * ts;
            }
            if (hit && !sources.Contains(g.Source)) sources.Add(g.Source);
        }
        foreach (var b in boxes)
        {
            var s = b.Rect;
            if (b.OneWay && (ignoreOneWay || !(vertical && below))) continue;
            if (!Across(box, s, vertical) || !Near(box, s, vertical, forward)) continue;
            if (!sources.Contains(b.Source)) sources.Add(b.Source);
        }
    }

    /// <summary>How far <paramref name="box"/> is from where <paramref name="obstacle"/> would stop it, going toward larger coordinates (<paramref name="forward"/>) or smaller ones along the axis: 0 when it is there.</summary>
    private static float AtRest(RectF box, RectF obstacle, bool vertical, bool forward)
    {
        float here = vertical ? box.Y : box.X;
        float stop = vertical ? (forward ? obstacle.Top - box.Height : obstacle.Bottom) : (forward ? obstacle.Left - box.Width : obstacle.Right);
        return here - stop;
    }

    /// <summary>Whether the two overlap across the axis by more than <see cref="Tolerance"/>, as <see cref="Hits"/> counts it.</summary>
    private static bool Across(RectF box, RectF s, bool vertical) => vertical
        ? box.X < s.Right - Tolerance && box.Right > s.X + Tolerance
        : box.Y < s.Bottom - Tolerance && box.Bottom > s.Y + Tolerance;

    /// <summary>
    /// Every edge a sum: the box is within <see cref="Tolerance"/> of where the surface would stop it, or its edge is
    /// at or past the face and <see cref="Hits"/> does not count it inside (the depth a move may end at).
    /// </summary>
    private static bool Near(RectF box, RectF s, bool vertical, bool forward)
    {
        if (MathF.Abs(AtRest(box, s, vertical, forward)) <= Tolerance) return true;
        if (vertical) return forward ? box.Bottom >= s.Y && !(box.Bottom > s.Y + Tolerance) : box.Y <= s.Bottom && !(box.Y < s.Bottom - Tolerance);
        return forward ? box.Right >= s.X && !(box.Right > s.X + Tolerance) : box.X <= s.Right && !(box.X < s.Right - Tolerance);
    }

    /// <summary>Overlap deeper than <paramref name="eps"/> on both axes (with 0: <see cref="RectF.Intersects"/>, strict).</summary>
    public static bool Hits(RectF a, RectF b, float eps) =>
        a.X < b.Right - eps && a.Right > b.X + eps && a.Y < b.Bottom - eps && a.Bottom > b.Y + eps;

    /// <summary>The smallest rectangle holding both.</summary>
    public static RectF Union(RectF a, RectF b)
    {
        float left = MathF.Min(a.Left, b.Left), top = MathF.Min(a.Top, b.Top);
        return new RectF(left, top, MathF.Max(a.Right, b.Right) - left, MathF.Max(a.Bottom, b.Bottom) - top);
    }

    private static bool Closer(RectF candidate, RectF current, RectF from, bool horizontal)
        => horizontal
            ? MathF.Abs(candidate.Center.X - from.Center.X) < MathF.Abs(current.Center.X - from.Center.X)
            : MathF.Abs(candidate.Center.Y - from.Center.Y) < MathF.Abs(current.Center.Y - from.Center.Y);
}
