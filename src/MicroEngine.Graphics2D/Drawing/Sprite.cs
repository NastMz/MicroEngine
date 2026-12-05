using System.Numerics;

namespace MicroEngine.Graphics;

/// <summary>A region of a texture with a pivot (origin) in source pixels.</summary>
/// <remarks>Sprites usually come from a <see cref="SpriteAtlas"/>, which owns their texture.</remarks>
/// <param name="Texture">The texture that holds the pixels; owned by whoever created it (usually an atlas).</param>
/// <param name="Source">The sprite's rectangle in the texture, in texture pixels.</param>
/// <param name="Origin">The anchor in source pixels from the sprite's top-left: the point placed at the drawing position, and the pivot for rotation and scale.</param>
public sealed record Sprite(Texture Texture, RectF Source, Vector2 Origin)
{
    /// <summary>Width of the sprite in pixels.</summary>
    public int Width => (int)Source.Width;
    /// <summary>Height of the sprite in pixels.</summary>
    public int Height => (int)Source.Height;

    /// <summary>The named points of the frame, in its own pixels from its top-left corner; empty when its sheet gives none.</summary>
    public IReadOnlyList<SpritePoint> Points { get; init; } = [];
    /// <summary>The named boxes of the frame, in its own pixels from its top-left corner; empty when its sheet gives none.</summary>
    public IReadOnlyList<SpriteBox> Boxes { get; init; } = [];

    /// <summary>
    /// The point named <paramref name="name"/>, measured from the sprite's anchor: add it to the position the sprite is
    /// drawn at and it is where that point of the picture appears (a muzzle, a hand, a shoulder).
    /// </summary>
    /// <param name="name">The point's name in the sheet.</param>
    /// <param name="flipX">Whether the sprite is drawn mirrored: the point is mirrored around the anchor with it.</param>
    /// <exception cref="KeyNotFoundException">The frame has no such point; ask with <see cref="TryPoint"/>.</exception>
    public Vector2 Point(string name, bool flipX = false) => SpriteMarks.TryPoint(Points, name, Origin, flipX, out var point) ? point
        : throw new KeyNotFoundException($"The sprite has no point '{name}' (it has: {SpriteMarks.Names(Points)}).");

    /// <summary>The point named <paramref name="name"/> as <see cref="Point"/> gives it, or false when the frame has none.</summary>
    public bool TryPoint(string name, out Vector2 point, bool flipX = false) => SpriteMarks.TryPoint(Points, name, Origin, flipX, out point);

    /// <summary>
    /// The box named <paramref name="name"/>, measured from the sprite's anchor: moved by the position the sprite is
    /// drawn at, it is the rectangle of the picture the sheet marked (a hit box, a hurt box).
    /// </summary>
    /// <param name="name">The box's name in the sheet.</param>
    /// <param name="flipX">Whether the sprite is drawn mirrored: the box changes side around the anchor with it.</param>
    /// <exception cref="KeyNotFoundException">The frame has no such box; ask with <see cref="TryBox"/>.</exception>
    public RectF Box(string name, bool flipX = false) => SpriteMarks.TryBox(Boxes, name, Origin, flipX, out var box) ? box
        : throw new KeyNotFoundException($"The sprite has no box '{name}' (it has: {SpriteMarks.Names(Boxes)}).");

    /// <summary>The box named <paramref name="name"/> as <see cref="Box"/> gives it, or false when the frame has none.</summary>
    public bool TryBox(string name, out RectF box, bool flipX = false) => SpriteMarks.TryBox(Boxes, name, Origin, flipX, out box);
}

/// <summary>
/// Packs many procedurally authored <see cref="PixelImage"/>s into one texture and
/// exposes them by name. Keeps draw calls batched and art code independent of layout.
/// </summary>
/// <remarks>
/// Add images with <see cref="Add(string, PixelImage, Vector2?)"/>, <see cref="AddFrames(string, IEnumerable{PixelImage}, Vector2?)"/> or <see cref="AddGrid"/>, then call <see cref="Build"/> once
/// from <c>Game.Load</c> (it needs the graphics device). Names are case-sensitive.
/// </remarks>
/// <example>
/// <code>
/// var hero = new PixelImage(16, 16);
/// hero.FillRect(4, 2, 8, 12, Color.White);
/// var atlas = new SpriteAtlasBuilder()
///     .Add("hero", hero, origin: new Vector2(8, 16))
///     .Build(Graphics);
///
/// // In Draw:
/// renderer.Draw(atlas["hero"], new Vector2(160, 120));
/// </code>
/// </example>
public sealed class SpriteAtlasBuilder
{
    private readonly List<SheetFrame> _entries = [];
    private readonly HashSet<string> _names = new(StringComparer.Ordinal);
    private readonly List<SheetClip> _clips = [];

    /// <summary>Adds an image under <paramref name="name"/>. The image is copied into the atlas when <see cref="Build"/> runs, so keep it unchanged until then.</summary>
    /// <param name="name">Unique, non-empty sprite name.</param>
    /// <param name="image">The pixels.</param>
    /// <param name="origin">The sprite's anchor in its own pixels (see <see cref="Sprite.Origin"/>); null for the top-left corner.</param>
    /// <returns>This builder, for chaining.</returns>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty or already added.</exception>
    public SpriteAtlasBuilder Add(string name, PixelImage image, Vector2? origin = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(image);
        return Add(new SheetFrame(name, image, origin ?? Vector2.Zero));
    }

    /// <summary>Adds a frame with everything a sheet says about it: its name, pixels, anchor, points and boxes.</summary>
    /// <returns>This builder, for chaining.</returns>
    /// <exception cref="ArgumentException">The frame's name is empty or already added.</exception>
    public SpriteAtlasBuilder Add(SheetFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentException.ThrowIfNullOrWhiteSpace(frame.Name, nameof(frame));
        ArgumentNullException.ThrowIfNull(frame.Image, nameof(frame));
        if (!_names.Add(frame.Name)) throw new ArgumentException($"Duplicate sprite '{frame.Name}'.", nameof(frame));
        _entries.Add(frame);
        return this;
    }

    /// <summary>Adds each frame as "name0", "name1", ... sharing the same origin.</summary>
    public SpriteAtlasBuilder AddFrames(string name, IEnumerable<PixelImage> frames, Vector2? origin = null)
    {
        int i = 0;
        foreach (var frame in frames) Add(name + i++, frame, origin);
        return this;
    }

    /// <summary>
    /// Adds each frame as "name0", "name1", ... and the clip <paramref name="name"/> that plays them at
    /// <paramref name="framesPerSecond"/>: a strip drawn in code is an animation without its frame names being listed
    /// (<see cref="SpriteAtlas.Clip(string, bool?)"/>).
    /// </summary>
    /// <param name="name">The strip's and the clip's name.</param>
    /// <param name="frames">The frames, in playing order.</param>
    /// <param name="framesPerSecond">The clip's rate; positive.</param>
    /// <param name="origin">The anchor every frame shares; null for the top-left corner.</param>
    /// <param name="loop">Whether the clip starts over after its last frame.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="framesPerSecond"/> is not a positive number.</exception>
    public SpriteAtlasBuilder AddFrames(string name, IEnumerable<PixelImage> frames, float framesPerSecond, Vector2? origin = null, bool loop = true)
    {
        ArgumentNullException.ThrowIfNull(frames);
        if (!(framesPerSecond > 0) || float.IsInfinity(framesPerSecond)) throw new ArgumentOutOfRangeException(nameof(framesPerSecond), framesPerSecond, "A clip's rate is positive.");
        var names = new List<string>();
        foreach (var frame in frames)
        {
            names.Add(name + names.Count);
            Add(names[^1], frame, origin);
        }
        if (names.Count == 0) throw new ArgumentException("A clip needs at least one frame.", nameof(frames));
        return AddClip(new SheetClip(name, names, null, framesPerSecond, AnimationDirection.Forward, loop));
    }

    /// <summary>
    /// Slices a sprite sheet laid out on a regular grid (row-major) into frames "name0", "name1", ...
    /// <paramref name="count"/> limits the number of cells (default: every cell); fully transparent
    /// cells are skipped only when they are trailing cells of the last row.
    /// </summary>
    public SpriteAtlasBuilder AddGrid(string name, PixelImage sheet, int cellWidth, int cellHeight, int? count = null, Vector2? origin = null)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        if (cellWidth <= 0 || cellHeight <= 0) throw new ArgumentOutOfRangeException(nameof(cellWidth));
        int columns = sheet.Width / cellWidth, rows = sheet.Height / cellHeight;
        int total = Math.Min(count ?? columns * rows, columns * rows);
        if (total == 0) throw new ArgumentException("The sheet is smaller than one cell.", nameof(sheet));
        var frames = Enumerable.Range(0, total).Select(i => sheet.Crop(i % columns * cellWidth, i / columns * cellHeight, cellWidth, cellHeight)).ToList();
        if (count is null)
            while (frames.Count > 1 && frames[^1].OpaqueBounds() is null) frames.RemoveAt(frames.Count - 1);
        return AddFrames(name, frames, origin);
    }

    /// <summary>
    /// Adds every frame of <paramref name="sheet"/> under its name, and its clips: what a <c>.sheet</c> file or an artist's
    /// tool described (<see cref="SpriteSheet"/>), next to whatever else the builder holds.
    /// </summary>
    /// <returns>This builder, for chaining.</returns>
    /// <exception cref="ArgumentException">A frame or a clip has a name already added.</exception>
    public SpriteAtlasBuilder AddSheet(SpriteSheet sheet)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        foreach (var frame in sheet.Frames) Add(frame);
        foreach (var clip in sheet.Clips) AddClip(clip);
        return this;
    }

    /// <summary>
    /// Names an animation of sprites added to this builder (before or after this call): the atlas gives it with
    /// <see cref="SpriteAtlas.Clip(string, bool?)"/> and lists it in <see cref="SpriteAtlas.Animations"/>.
    /// </summary>
    /// <returns>This builder, for chaining.</returns>
    /// <exception cref="ArgumentException">A clip of that name was already added.</exception>
    public SpriteAtlasBuilder AddClip(SheetClip clip)
    {
        ArgumentNullException.ThrowIfNull(clip);
        if (_clips.Any(c => c.Name == clip.Name)) throw new ArgumentException($"Duplicate clip '{clip.Name}'.", nameof(clip));
        _clips.Add(clip);
        return this;
    }

    /// <summary>Number of sprites added so far (each frame counts as one).</summary>
    public int Count => _entries.Count;

    /// <summary>
    /// Shelf-packs every image into the smallest power-of-two width that fits, with a 1-pixel gap between images. Sampled
    /// linearly, each image also gets a 1-pixel border repeating its edge pixels, so scaled sprites and tiles never
    /// show their neighbours' colours or seams.
    /// </summary>
    /// <param name="device">Creates the texture.</param>
    /// <param name="filter">The texture's filter; null for the device's <see cref="IGraphicsDevice.DefaultFilter"/>.</param>
    public SpriteAtlas Build(IGraphicsDevice device, TextureFilter? filter = null)
    {
        ArgumentNullException.ThrowIfNull(device);
        var sampling = filter ?? device.DefaultFilter;
        var packed = Pack(extrude: sampling != TextureFilter.Nearest);
        var texture = device.CreateTexture(packed.Image, sampling);
        var sprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        foreach (var region in packed.Regions) sprites[region.Name] = SpriteAtlas.SpriteOf(texture, region);
        try { return new SpriteAtlas(texture, sprites, packed.Clips); }
        catch
        {
            texture.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Packs every image into one, without a graphics device: the picture and where each sprite lies in it, for tools
    /// that write an atlas to disk (<see cref="PackedAtlas.ToJson"/>) and for tests. <see cref="Build"/> packs the same way.
    /// </summary>
    /// <param name="extrude">Whether each image gets a 1-pixel border repeating its edge pixels, so linear sampling and scaling never show a neighbour.</param>
    /// <param name="trim">
    /// Whether the fully transparent margins of each image are left out of the picture. A sprite then covers only its
    /// opaque pixels, anchored so that it draws where the whole image would; <see cref="PackedAtlas.Untrimmed"/> keeps
    /// what was cut.
    /// </param>
    /// <exception cref="InvalidOperationException">Nothing was added, or a clip names a sprite that was not.</exception>
    public PackedAtlas Pack(bool extrude = false, bool trim = false)
    {
        if (_entries.Count == 0) throw new InvalidOperationException("Atlas has no sprites.");
        foreach (var clip in _clips)
            foreach (var frame in clip.Frames)
                if (!_names.Contains(frame)) throw new InvalidOperationException($"Clip '{clip.Name}' names the sprite '{frame}', which was not added.");
        if (trim) return Trimmed().Pack(extrude) with { Untrimmed = [.. _entries.Select(TrimOf)] };
        int border = extrude ? 1 : 0, pad = 1 + 2 * border;
        var order = _entries.Select((e, i) => (e, i)).OrderByDescending(p => p.e.Image.Height).ThenBy(p => p.i).ToList();
        long area = _entries.Sum(e => (long)(e.Image.Width + pad) * (e.Image.Height + pad));
        int width = 64;
        while ((long)width * width < area || width < _entries.Max(e => e.Image.Width) + pad) width *= 2;
        var places = new (int X, int Y)[_entries.Count];
        int x = 0, y = 0, shelf = 0;
        foreach (var (e, i) in order)
        {
            if (x + e.Image.Width + pad > width) { x = 0; y += shelf; shelf = 0; }
            places[i] = (x + border, y + border);
            x += e.Image.Width + pad;
            shelf = Math.Max(shelf, e.Image.Height + pad);
        }
        int height = 1;
        while (height < y + shelf) height *= 2;
        var sheet = new PixelImage(width, height);
        var regions = new AtlasRegion[_entries.Count];
        for (int i = 0; i < _entries.Count; i++)
        {
            var entry = _entries[i];
            var image = entry.Image;
            sheet.Blit(image, places[i].X, places[i].Y);
            if (border > 0) Extrude(sheet, image, places[i].X, places[i].Y);
            regions[i] = new AtlasRegion(entry.Name, new RectF(places[i].X, places[i].Y, image.Width, image.Height), entry.Origin, null)
            {
                Points = entry.Points.Count > 0 ? entry.Points : null,
                Boxes = entry.Boxes.Count > 0 ? entry.Boxes : null,
            };
        }
        return new PackedAtlas(sheet, regions, [.. _clips]);
    }

    /// <summary>Where the opaque pixels of an entry lie in it, and its whole size (a fully transparent image keeps its first pixel).</summary>
    private static AtlasTrim TrimOf(SheetFrame entry)
    {
        var (x, y, w, h) = entry.Image.OpaqueBounds() ?? (0, 0, 1, 1);
        return new AtlasTrim(x, y, entry.Image.Width, entry.Image.Height, w, h);
    }

    /// <summary>A builder of the same sprites and clips, each image cut down to its opaque pixels and anchored at the same point.</summary>
    private SpriteAtlasBuilder Trimmed()
    {
        var trimmed = new SpriteAtlasBuilder();
        foreach (var entry in _entries)
        {
            var t = TrimOf(entry);
            var cut = new Vector2(-t.X, -t.Y);
            trimmed.Add(new SheetFrame(entry.Name, entry.Image.Crop(t.X, t.Y, t.Width, t.Height), entry.Origin + cut)
            {
                Points = SpriteMarks.Moved(entry.Points, cut),
                Boxes = SpriteMarks.Moved(entry.Boxes, cut),
            });
        }
        foreach (var clip in _clips) trimmed.AddClip(clip);
        return trimmed;
    }

    /// <summary>Copies the outermost pixels of <paramref name="image"/>, placed at (x, y), one pixel outwards (corners included).</summary>
    private static void Extrude(PixelImage sheet, PixelImage image, int x, int y)
    {
        int w = image.Width, h = image.Height;
        for (int i = -1; i <= w; i++)
        {
            int sx = Math.Clamp(i, 0, w - 1);
            sheet[x + i, y - 1] = image[sx, 0];
            sheet[x + i, y + h] = image[sx, h - 1];
        }
        for (int j = 0; j < h; j++)
        {
            sheet[x - 1, y + j] = image[0, j];
            sheet[x + w, y + j] = image[w - 1, j];
        }
    }
}

/// <summary>
/// Named sprites packed into one texture, built by <see cref="SpriteAtlasBuilder.Build"/>. The atlas owns the texture:
/// dispose the atlas (usually in <c>Game.Unload</c>) when its sprites are no longer drawn.
/// </summary>
public sealed class SpriteAtlas : IDisposable
{
    private readonly Dictionary<string, Sprite> _sprites;
    // Filled the first time a name is asked for, which may be from several threads at once (tests that share an atlas,
    // a loading thread): finding a name that is there takes no lock and makes no garbage.
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, Sprite[]> _frames = new(StringComparer.Ordinal);
    // Written only while the atlas is made.
    private readonly Dictionary<string, Tag> _tags = new(StringComparer.Ordinal);
    private readonly List<string> _tagNames = [];
    private readonly bool _ownsTexture = true;

    /// <summary>An animation as the atlas's data gives it: frames in playing order, a duration each or one rate, and whether it repeats.</summary>
    private sealed class Tag(Sprite[] frames, float[]? durations, float framesPerSecond, bool loop)
    {
        public Sprite[] Frames => frames;
        public float[]? Durations => durations;
        public float FramesPerSecond => framesPerSecond;
        public bool Loop => loop;
        /// <summary>The clip that repeats and the one that plays once, each made the first time it is asked for.</summary>
        public AnimationClip? Looping, Once;
    }
    /// <summary>The packed texture shared by every sprite of the atlas.</summary>
    public Texture Texture { get; }
    internal SpriteAtlas(Texture texture, Dictionary<string, Sprite> sprites, IReadOnlyList<SheetClip>? clips = null)
    {
        (Texture, _sprites) = (texture, sprites);
        if (clips is null) return;
        foreach (var clip in clips)
        {
            var frames = new Sprite[clip.Frames.Count];
            for (int i = 0; i < frames.Length; i++)
                frames[i] = sprites.TryGetValue(clip.Frames[i], out var sprite) ? sprite
                    : throw new InvalidDataException($"Clip '{clip.Name}' names the sprite '{clip.Frames[i]}', which is not in the atlas.");
            var order = PlayOrder(frames.Length, clip.Direction);
            if (!_tags.TryAdd(clip.Name, new Tag([.. order.Select(i => frames[i])], clip.Durations is { } d ? [.. order.Select(i => d[i])] : null, clip.FramesPerSecond, clip.Loop)))
                throw new InvalidDataException($"The atlas names two animations '{clip.Name}'.");
            _tagNames.Add(clip.Name);
        }
    }

    /// <summary>The sprite of a region of <paramref name="texture"/>, with the region's points and boxes.</summary>
    internal static Sprite SpriteOf(Texture texture, in AtlasRegion region) =>
        region.Points is null && region.Boxes is null ? new Sprite(texture, region.Source, region.Origin)
            : new Sprite(texture, region.Source, region.Origin) { Points = region.Points ?? [], Boxes = region.Boxes ?? [] };

    /// <summary>The indices of <paramref name="count"/> frames in the order <paramref name="direction"/> plays them.</summary>
    private static List<int> PlayOrder(int count, AnimationDirection direction)
    {
        var indices = Enumerable.Range(0, count).ToList();
        if (direction is AnimationDirection.Reverse or AnimationDirection.PingPongReverse) indices.Reverse();
        // Ping-pong plays back to the start without repeating either end: 0 1 2 1, then 0 again.
        if (direction is AnimationDirection.PingPong or AnimationDirection.PingPongReverse && indices.Count > 2)
            indices.AddRange(indices.Skip(1).Take(indices.Count - 2).Reverse().ToList());
        return indices;
    }

    private SpriteAtlas(Texture texture, AtlasData data, bool ownsTexture)
    {
        (Texture, _ownsTexture) = (texture, ownsTexture);
        _sprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        var sprites = new Sprite[data.Regions.Count];
        for (int i = 0; i < sprites.Length; i++)
        {
            var region = data.Regions[i];
            var r = region.Source;
            if (region.Rotated)
                throw new InvalidDataException($"Frame '{region.Name}' is stored rotated in the atlas image, and a texture cannot be turned: load the atlas with Assets.Atlas or SpriteAtlas.Load, which turn such frames upright, or export without rotation.");
            if (r.X < 0 || r.Y < 0 || r.Right > texture.Width || r.Bottom > texture.Height)
                throw new InvalidDataException($"Frame '{region.Name}' ({r.X}, {r.Y}, {r.Width}, {r.Height}) lies outside the {texture.Width}x{texture.Height} atlas image.");
            if (!_sprites.TryAdd(region.Name, sprites[i] = SpriteOf(texture, region)))
                throw new InvalidDataException($"The atlas names two frames '{region.Name}'.");
        }
        foreach (var tag in data.Animations)
        {
            var indices = PlayOrder(tag.To - tag.From + 1, tag.Direction).Select(i => tag.From + i).ToList();
            // A later tag of the same name replaces the earlier one, as it always did.
            if (!_tags.ContainsKey(tag.Name)) _tagNames.Add(tag.Name);
            _tags[tag.Name] = new Tag([.. indices.Select(i => sprites[i])], [.. indices.Select(i => data.Regions[i].Duration ?? DefaultFrameDuration)], 0, tag.Loop);
        }
    }

    /// <summary>The duration of tagged frames whose file gives none, in seconds (a tenth of a second).</summary>
    public const float DefaultFrameDuration = 0.1f;

    /// <summary>
    /// Makes an atlas from <paramref name="texture"/> and the frames a packing tool described in <paramref name="data"/>.
    /// </summary>
    /// <param name="texture">The atlas image as a texture.</param>
    /// <param name="data">The frames and tags (<see cref="AtlasData.Parse"/>).</param>
    /// <param name="ownsTexture">Whether disposing the atlas disposes the texture (true by default).</param>
    /// <exception cref="InvalidDataException">A frame lies outside the texture, or two frames share a name.</exception>
    public static SpriteAtlas Create(Texture texture, AtlasData data, bool ownsTexture = true)
    {
        ArgumentNullException.ThrowIfNull(texture);
        ArgumentNullException.ThrowIfNull(data);
        return new SpriteAtlas(texture, data, ownsTexture);
    }

    /// <summary>
    /// Loads an atlas made by a packing tool: its JSON or XML file and the image it names (next to the file), or
    /// <paramref name="imagePath"/>. The atlas owns the texture.
    /// </summary>
    /// <param name="device">Creates the texture.</param>
    /// <param name="path">The atlas file (TexturePacker or Aseprite JSON, Starling XML).</param>
    /// <param name="options">Default pivot and naming; null for <see cref="AtlasOptions.Default"/>.</param>
    /// <param name="filter">The texture's filter; null for the device's default.</param>
    /// <param name="imagePath">The image, when the file names none or names it wrongly; null to use the file's.</param>
    /// <exception cref="FileNotFoundException">The atlas file or its image does not exist.</exception>
    /// <exception cref="InvalidDataException">The file is not an atlas, or does not fit its image; the message names the file.</exception>
    public static SpriteAtlas Load(IGraphicsDevice device, string path, AtlasOptions? options = null, TextureFilter? filter = null, string? imagePath = null)
    {
        ArgumentNullException.ThrowIfNull(device);
        var data = AtlasData.Load(path, options);
        string image = imagePath ?? ImageNextTo(path, data);
        if (data.HasRotatedFrames)
        {
            try { return new SpriteAtlasBuilder().AddSheet(data.ToSheet(PixelImage.Load(image))).Build(device, filter); }
            catch (InvalidDataException e) { throw new InvalidDataException($"{path}: {e.Message}", e); }
        }
        var texture = device.CreateTexture(PixelImage.Load(image), filter ?? device.DefaultFilter);
        try { return new SpriteAtlas(texture, data, ownsTexture: true); }
        catch (InvalidDataException e)
        {
            texture.Dispose();
            throw new InvalidDataException($"{path}: {e.Message}", e);
        }
    }

    /// <summary>The image an atlas file names, resolved next to the file; the file's name with ".png" when it names none.</summary>
    internal static string ImageNextTo(string path, AtlasData data) =>
        Path.Combine(Path.GetDirectoryName(path) ?? "", data.ImagePath ?? Path.GetFileNameWithoutExtension(path) + ".png");

    /// <summary>Names of the animations the atlas's data gives (Aseprite frame tags, the clips of a sheet description), in its order.</summary>
    public IReadOnlyCollection<string> Animations => _tagNames;

    /// <summary>
    /// The clip named <paramref name="name"/> in the atlas's data (an Aseprite frame tag, a clip of a sheet description),
    /// with its timing (a duration per frame or a rate) and its direction (forward, reverse, ping-pong) applied. Built
    /// once per name and loop setting, then shared; it may be asked for from several threads at once.
    /// </summary>
    /// <param name="name">The clip's name (<see cref="Animations"/>).</param>
    /// <param name="loop">Whether it repeats; null for what the data says (a tag loops unless it says it plays a number of times).</param>
    /// <exception cref="KeyNotFoundException">The atlas has no animation of that name.</exception>
    public AnimationClip Clip(string name, bool? loop = null)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (!_tags.TryGetValue(name, out var tag))
            throw new KeyNotFoundException($"The atlas has no animation '{name}' (it has: {(_tags.Count == 0 ? "none" : string.Join(", ", _tagNames))}).");
        bool repeats = loop ?? tag.Loop;
        ref AnimationClip? kept = ref repeats ? ref tag.Looping : ref tag.Once;
        if (Volatile.Read(ref kept) is { } clip) return clip;
        var made = tag.Durations is { } durations ? new AnimationClip(tag.Frames, durations, repeats) : new AnimationClip(tag.Frames, tag.FramesPerSecond, repeats);
        // Two threads may both make it: the first one kept is the one every caller gets.
        return Interlocked.CompareExchange(ref kept, made, null) ?? made;
    }

    /// <summary>
    /// An <see cref="Animator"/> holding every animation of the atlas under its name (<see cref="Animations"/>), playing
    /// <paramref name="play"/> or the first one: a character's animations with no clip built by hand.
    /// </summary>
    /// <param name="play">The clip to start with; null for the first of the data.</param>
    /// <exception cref="InvalidOperationException">The atlas has no animation.</exception>
    /// <exception cref="KeyNotFoundException">The atlas has no animation named <paramref name="play"/>.</exception>
    public Animator CreateAnimator(string? play = null)
    {
        if (_tagNames.Count == 0) throw new InvalidOperationException("The atlas has no animation: its data names no clip (an Aseprite frame tag, or a strip with \"fps\" or \"durations\" in a .sheet file).");
        var animator = new Animator();
        foreach (var name in _tagNames) animator.Add(name, Clip(name));
        if (play is not null) animator.Play(play);
        return animator;
    }

    /// <summary>
    /// A clip of the numbered frames "name0", "name1"... (or "name1", "name2"... when the numbering starts at 1, as many
    /// packs do) at <paramref name="framesPerSecond"/>.
    /// </summary>
    /// <exception cref="KeyNotFoundException">No frames have that name.</exception>
    public AnimationClip Clip(string name, float framesPerSecond, bool loop = true) => new(Frames(name), framesPerSecond, loop);

    /// <summary>The sprite named <paramref name="name"/>.</summary>
    /// <exception cref="KeyNotFoundException">No sprite has that name; check with <see cref="Contains"/>.</exception>
    public Sprite this[string name] => _sprites.TryGetValue(name, out var s) ? s : throw new KeyNotFoundException($"Sprite '{name}' is not in the atlas.");
    /// <summary>
    /// The sprite named by text that is not a string: found without making one, so a name built from numbers costs
    /// nothing when it is looked up every frame.
    /// </summary>
    /// <exception cref="KeyNotFoundException">No sprite has that name.</exception>
    public Sprite this[ReadOnlySpan<char> name] => TryGet(name, out var s) ? s : throw new KeyNotFoundException($"Sprite '{name}' is not in the atlas.");

    /// <summary>
    /// The sprite named by an interpolated string (<c>atlas[$"water{mask}_{frame}"]</c>), which is written into a reused
    /// buffer instead of a string.
    /// </summary>
    /// <exception cref="KeyNotFoundException">No sprite has that name.</exception>
    public Sprite this[InterpolatedText name]
    {
        get
        {
            try { return this[name.Text]; }
            finally { name.Dispose(); }
        }
    }

    /// <summary>The sprite named <paramref name="name"/>, or false when the atlas has none: no exception, no string.</summary>
    public bool TryGet(ReadOnlySpan<char> name, [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out Sprite sprite) =>
        _sprites.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(name, out sprite);

    /// <summary>Whether a sprite named <paramref name="name"/> exists.</summary>
    public bool Contains(string name) => _sprites.ContainsKey(name);
    /// <summary>Names of every sprite in the atlas.</summary>
    public IReadOnlyCollection<string> Names => _sprites.Keys;

    /// <summary>
    /// The "name0".."nameN" frames added through <see cref="SpriteAtlasBuilder.AddFrames(string, IEnumerable{PixelImage}, Vector2?)"/>, in order; a numbering that
    /// starts at 1 ("walk1", "walk2"... as in many packs) works too. Collected once per name and shared, read-only: it can
    /// be called every frame, and from several threads at once.
    /// </summary>
    /// <exception cref="KeyNotFoundException">No sprite is named <paramref name="name"/> followed by 0 or 1.</exception>
    public IReadOnlyList<Sprite> Frames(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (_frames.TryGetValue(name, out var cached)) return cached;
        var list = new List<Sprite>();
        int first = _sprites.ContainsKey(name + "0") ? 0 : 1;
        for (int i = first; _sprites.TryGetValue(name + i, out var s); i++) list.Add(s);
        if (list.Count == 0) throw new KeyNotFoundException($"No frames named '{name}N'.");
        return _frames.GetOrAdd(name, list.ToArray());
    }

    /// <summary>Disposes the texture (unless the atlas was created with <c>ownsTexture: false</c>); sprites of this atlas must not be drawn afterwards.</summary>
    public void Dispose()
    {
        if (_ownsTexture) Texture.Dispose();
    }
}
