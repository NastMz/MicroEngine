# Class TilePhysicsWorld2D

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Physics.Tiles](MicroEngine.Physics.Tiles.md)  
Assembly: MicroEngine.Physics.Tiles.dll  
Guide: [Physics](../manual/physics.md)  

The tile backend of [IPhysicsWorld2D](MicroEngine.Physics.IPhysicsWorld2D.md): static and kinematic bodies with axis-aligned box shapes, tile grids
as static geometry ([AddTiles](MicroEngine.Physics.Tiles.TilePhysicsWorld2D.md#MicroEngine_Physics_Tiles_TilePhysicsWorld2D_AddTiles_MicroEngine_Physics_BodyId_MicroEngine_World_ICollisionGrid_System_UInt64_System_UInt64_)), and an exact swept mover. It declares
[TileGeometry](MicroEngine.Physics.PhysicsCapabilities.md), [OneWayPlatforms](MicroEngine.Physics.PhysicsCapabilities.md) and
[MovingSolids](MicroEngine.Physics.PhysicsCapabilities.md); it has no dynamic bodies, so [ContactEvents](MicroEngine.Physics.Tiles.TilePhysicsWorld2D.md#MicroEngine_Physics_Tiles_TilePhysicsWorld2D_ContactEvents) is always
empty, and every other capability throws [PhysicsCapabilityException](MicroEngine.Physics.PhysicsCapabilityException.md).

```csharp
public sealed class TilePhysicsWorld2D : IPhysicsWorld2D, IStateHashed
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[TilePhysicsWorld2D](MicroEngine.Physics.Tiles.TilePhysicsWorld2D.md)

#### Implements

[IPhysicsWorld2D](MicroEngine.Physics.IPhysicsWorld2D.md), 
[IStateHashed](MicroEngine.Kernel.IStateHashed.md)

## Remarks

<p>Space is the engine's 2D space: Y grows downward and [Up](MicroEngine.Physics.Tiles.TilePhysicsWorld2D.md#MicroEngine_Physics_Tiles_TilePhysicsWorld2D_Up) is (0, -1); units are whatever the game
uses (pixels in a pixel-art game). [Move](MicroEngine.Physics.Tiles.TilePhysicsWorld2D.md#MicroEngine_Physics_Tiles_TilePhysicsWorld2D_Move_MicroEngine_Physics_BodyId_System_Numerics_Vector2_MicroEngine_Physics_QueryFilter__) resolves X, then Y, each as one exact swept test: the box stops
flush against the first surface in its way however thin it is or however fast the box moves, and rests on it exactly
([Skin](MicroEngine.Physics.Tiles.TilePhysicsWorld2D.md#MicroEngine_Physics_Tiles_TilePhysicsWorld2D_Skin) is 0; a flush box may end within <code>0.001</code> units inside a surface from rounding, which never
counts as overlapping).</p>
<p>A tile grid is one shape made of cells: its [Solid](MicroEngine.World.TileFlags.md) cells block from every side, its
[OneWay](MicroEngine.World.TileFlags.md) cells are one-way platforms, and other cells are not geometry (read hazards and water
with [TouchedFlags](MicroEngine.World.TileMotion.md#MicroEngine_World_TileMotion_TouchedFlags_MicroEngine_RectF_MicroEngine_World_ICollisionGrid_)). Changing a tile changes collisions at once. Cells a box overlaps when a
move starts do not block it.</p>
<p>Deterministic: the same calls give the same results on every target (managed code with no threads). The world
takes part in the per-step state hash ([IStateHashed](MicroEngine.Kernel.IStateHashed.md)).</p>
<p>A broad phase keeps moves, queries and sensors from looking at every shape: box shapes are filed in a grid of
[DefaultCellSize](MicroEngine.Physics.Tiles.TilePhysicsWorld2D.md#MicroEngine_Physics_Tiles_TilePhysicsWorld2D_DefaultCellSize)-unit cells, and each operation looks only at the shapes in the cells it reaches (tile
grids are always looked at). It changes the work, never a result: candidates are taken in creation-slot order, the
order of a full scan.</p>

## Constructors

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D__ctor"></a> TilePhysicsWorld2D\(\)

Creates an empty world.

```csharp
public TilePhysicsWorld2D()
```

## Fields

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_ContactDistance"></a> ContactDistance

The distance within which a kinematic body over a solid that pushes counts as riding it, and is carried when the solid moves.

```csharp
public const float ContactDistance = 0.01
```

#### Field Value

 [float](https://learn.microsoft.com/dotnet/api/system.single)

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_Declared"></a> Declared

The capabilities this backend declares.

```csharp
public const PhysicsCapabilities Declared = TileGeometry | OneWayPlatforms | MovingSolids | ShapeInspection | ShapeQueries | FilterPredicates | MoveSolids
```

#### Field Value

 [PhysicsCapabilities](MicroEngine.Physics.PhysicsCapabilities.md)

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_DefaultCellSize"></a> DefaultCellSize

The side of the broad phase's cells, in world units (four 16-pixel tiles).

```csharp
public const float DefaultCellSize = 64
```

#### Field Value

 [float](https://learn.microsoft.com/dotnet/api/system.single)

## Properties

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_Backend"></a> Backend

The backend's name, for messages ("tiles", "box2d").

```csharp
public string Backend { get; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_Bodies"></a> Bodies

The live bodies, in creation order (a destroyed body leaves its place).

```csharp
public ReadOnlySpan<BodyId> Bodies { get; }
```

#### Property Value

 [ReadOnlySpan](https://learn.microsoft.com/dotnet/api/system.readonlyspan\-1)<[BodyId](MicroEngine.Physics.BodyId.md)\>

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_Capabilities"></a> Capabilities

What the backend offers beyond the common contract.

```csharp
public PhysicsCapabilities Capabilities { get; }
```

#### Property Value

 [PhysicsCapabilities](MicroEngine.Physics.PhysicsCapabilities.md)

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_ContactEvents"></a> ContactEvents

Always empty: this backend has no dynamic bodies.

```csharp
public ReadOnlySpan<ContactEvent> ContactEvents { get; }
```

#### Property Value

 [ReadOnlySpan](https://learn.microsoft.com/dotnet/api/system.readonlyspan\-1)<[ContactEvent](MicroEngine.Physics.ContactEvent.md)\>

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_SensorEvents"></a> SensorEvents

The sensor entries and exits of the latest step: exits first, then entries, each in sensor then visitor order.

```csharp
public ReadOnlySpan<SensorEvent> SensorEvents { get; }
```

#### Property Value

 [ReadOnlySpan](https://learn.microsoft.com/dotnet/api/system.readonlyspan\-1)<[SensorEvent](MicroEngine.Physics.SensorEvent.md)\>

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_Skin"></a> Skin

0: [Move](MicroEngine.Physics.Tiles.TilePhysicsWorld2D.md#MicroEngine_Physics_Tiles_TilePhysicsWorld2D_Move_MicroEngine_Physics_BodyId_System_Numerics_Vector2_MicroEngine_Physics_QueryFilter__) rests exactly on surfaces.

```csharp
public float Skin { get; }
```

#### Property Value

 [float](https://learn.microsoft.com/dotnet/api/system.single)

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_StepCount"></a> StepCount

How many times [Step](MicroEngine.Physics.IPhysicsWorld2D.md#MicroEngine_Physics_IPhysicsWorld2D_Step_System_Single_) ran.

```csharp
public long StepCount { get; }
```

#### Property Value

 [long](https://learn.microsoft.com/dotnet/api/system.int64)

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_Up"></a> Up

(0, -1): Y grows downward.

```csharp
public Vector2 Up { get; }
```

#### Property Value

 [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

## Methods

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_AddShape_MicroEngine_Physics_BodyId_MicroEngine_Physics_ShapeDescription__"></a> AddShape\(BodyId, in ShapeDescription\)

```csharp
public ShapeId AddShape(BodyId body, in ShapeDescription shape)
```

#### Parameters

`body` [BodyId](MicroEngine.Physics.BodyId.md)

`shape` [ShapeDescription](MicroEngine.Physics.ShapeDescription.md)

#### Returns

 [ShapeId](MicroEngine.Physics.ShapeId.md)

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_AddTiles_MicroEngine_Physics_BodyId_MicroEngine_World_ICollisionGrid_System_UInt64_System_UInt64_"></a> AddTiles\(BodyId, ICollisionGrid, ulong, ulong\)

Attaches <code class="paramref">grid</code> to a static body as one shape ([TileGeometry](MicroEngine.Physics.PhysicsCapabilities.md)):
cell (x, y) covers the body's origin plus (x, y) × [TileSize](MicroEngine.World.ICollisionGrid.md#MicroEngine_World_ICollisionGrid_TileSize). Solid cells block, one-way
cells are one-way platforms; the grid is read at every query, so changing a tile changes collisions at once.

```csharp
public ShapeId AddTiles(BodyId body, ICollisionGrid grid, ulong category = 1, ulong mask = 18446744073709551615)
```

#### Parameters

`body` [BodyId](MicroEngine.Physics.BodyId.md)

A static body.

`grid` [ICollisionGrid](MicroEngine.World.ICollisionGrid.md)

The tiles.

`category` [ulong](https://learn.microsoft.com/dotnet/api/system.uint64)

The layers the grid is in.

`mask` [ulong](https://learn.microsoft.com/dotnet/api/system.uint64)

The layers it collides with.

#### Returns

 [ShapeId](MicroEngine.Physics.ShapeId.md)

#### Exceptions

 [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)

The body is stale or not static.

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_AddTiles_MicroEngine_Physics_BodyId_MicroEngine_World_ICollisionGrid_System_Int32_System_Int32_System_UInt64_System_UInt64_"></a> AddTiles\(BodyId, ICollisionGrid, int, int, ulong, ulong\)

Attaches the tiles of <code class="paramref">grid</code> to a static body as one shape
([TileGeometry](MicroEngine.Physics.PhysicsCapabilities.md)): cell (x, y) is a square of [TileSize](MicroEngine.World.ICollisionGrid.md#MicroEngine_World_ICollisionGrid_TileSize)
units, x tiles sideways and y tiles downward (against [Up](MicroEngine.Physics.IPhysicsWorld2D.md#MicroEngine_Physics_IPhysicsWorld2D_Up)) from the body's origin, so row 0 is the
top row whichever way the world's y grows. [Solid](MicroEngine.World.TileFlags.md) cells block from every side and
[OneWay](MicroEngine.World.TileFlags.md) cells are one-way platforms (where the backend declares them); other cells are
not geometry.

```csharp
public ShapeId AddTiles(BodyId body, ICollisionGrid grid, int columns, int rows, ulong category = 1, ulong mask = 18446744073709551615)
```

#### Parameters

`body` [BodyId](MicroEngine.Physics.BodyId.md)

A static body.

`grid` [ICollisionGrid](MicroEngine.World.ICollisionGrid.md)

The tiles.

`columns` [int](https://learn.microsoft.com/dotnet/api/system.int32)

How many columns of the grid hold the level.

`rows` [int](https://learn.microsoft.com/dotnet/api/system.int32)

How many rows of the grid hold the level.

`category` [ulong](https://learn.microsoft.com/dotnet/api/system.uint64)

The layers the tiles are in.

`mask` [ulong](https://learn.microsoft.com/dotnet/api/system.uint64)

The layers they collide with.

#### Returns

 [ShapeId](MicroEngine.Physics.ShapeId.md)

#### Remarks

The tile backend reads the grid at every query, inside and outside that area, so changing a tile changes
collisions at once. A backend that builds shapes from the tiles reads the area and one tile around it (the border
a grid closes its level with) when this is called: remove the shape and add the tiles again after changing them.

#### Exceptions

 [PhysicsCapabilityException](MicroEngine.Physics.PhysicsCapabilityException.md)

The backend does not declare [TileGeometry](MicroEngine.Physics.PhysicsCapabilities.md).

 [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)

The body is stale or not static.

 [ArgumentOutOfRangeException](https://learn.microsoft.com/dotnet/api/system.argumentoutofrangeexception)

<code class="paramref">columns</code> or <code class="paramref">rows</code> is not positive.

 [PhysicsCapabilityException](MicroEngine.Physics.PhysicsCapabilityException.md)

A tile of the area is a slope.

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_BodyOf_MicroEngine_Physics_ShapeId_"></a> BodyOf\(ShapeId\)

The body <code class="paramref">shape</code> is attached to.

```csharp
public BodyId BodyOf(ShapeId shape)
```

#### Parameters

`shape` [ShapeId](MicroEngine.Physics.ShapeId.md)

#### Returns

 [BodyId](MicroEngine.Physics.BodyId.md)

#### Exceptions

 [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)

The id is stale.

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_BoundsOf_MicroEngine_Physics_ShapeId_"></a> BoundsOf\(ShapeId\)

The world bounds of <code class="paramref">shape</code>: a box's rectangle; for tiles, the area they were added with (empty at the body's origin when they were added without one).

```csharp
public RectF BoundsOf(ShapeId shape)
```

#### Parameters

`shape` [ShapeId](MicroEngine.Physics.ShapeId.md)

#### Returns

 [RectF](MicroEngine.RectF.md)

#### Exceptions

 [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)

The id is stale.

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_ClosestPoint_System_Numerics_Vector2_System_Single_MicroEngine_Physics_QueryFilter__MicroEngine_Physics_ClosestPointHit__"></a> ClosestPoint\(Vector2, float, in QueryFilter, out ClosestPointHit\)

```csharp
public bool ClosestPoint(Vector2 point, float maxDistance, in QueryFilter filter, out ClosestPointHit hit)
```

#### Parameters

`point` [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

`maxDistance` [float](https://learn.microsoft.com/dotnet/api/system.single)

`filter` [QueryFilter](MicroEngine.Physics.QueryFilter.md)

`hit` [ClosestPointHit](MicroEngine.Physics.ClosestPointHit.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_CreateBody_MicroEngine_Scenes_EntityId_MicroEngine_Physics_BodyDescription__"></a> CreateBody\(EntityId, in BodyDescription\)

```csharp
public BodyId CreateBody(EntityId owner, in BodyDescription body)
```

#### Parameters

`owner` [EntityId](MicroEngine.Scenes.EntityId.md)

`body` [BodyDescription](MicroEngine.Physics.BodyDescription.md)

#### Returns

 [BodyId](MicroEngine.Physics.BodyId.md)

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_DescriptionOf_MicroEngine_Physics_ShapeId_"></a> DescriptionOf\(ShapeId\)

The description <code class="paramref">shape</code> was added with (its geometry is relative to its body's origin).

```csharp
public ShapeDescription DescriptionOf(ShapeId shape)
```

#### Parameters

`shape` [ShapeId](MicroEngine.Physics.ShapeId.md)

#### Returns

 [ShapeDescription](MicroEngine.Physics.ShapeDescription.md)

#### Exceptions

 [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)

The id is stale.

 [PhysicsCapabilityException](MicroEngine.Physics.PhysicsCapabilityException.md)

The backend does not declare [ShapeInspection](MicroEngine.Physics.PhysicsCapabilities.md).

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_DestroyBody_MicroEngine_Physics_BodyId_"></a> DestroyBody\(BodyId\)

Destroys the body and its shapes; nothing for a stale or none id. Their sensor pairs end at the next step.

```csharp
public void DestroyBody(BodyId body)
```

#### Parameters

`body` [BodyId](MicroEngine.Physics.BodyId.md)

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_HashState_MicroEngine_Kernel_StateHasher_"></a> HashState\(StateHasher\)

Adds the world's simulation state: the step count, every live body (id, kind, position, shapes) and the sensor pairs.

```csharp
public void HashState(StateHasher hash)
```

#### Parameters

`hash` [StateHasher](MicroEngine.Kernel.StateHasher.md)

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_IsAlive_MicroEngine_Physics_BodyId_"></a> IsAlive\(BodyId\)

Whether <code class="paramref">body</code> exists.

```csharp
public bool IsAlive(BodyId body)
```

#### Parameters

`body` [BodyId](MicroEngine.Physics.BodyId.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_IsAlive_MicroEngine_Physics_ShapeId_"></a> IsAlive\(ShapeId\)

Whether <code class="paramref">shape</code> exists.

```csharp
public bool IsAlive(ShapeId shape)
```

#### Parameters

`shape` [ShapeId](MicroEngine.Physics.ShapeId.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_KindOf_MicroEngine_Physics_BodyId_"></a> KindOf\(BodyId\)

How <code class="paramref">body</code> moves.

```csharp
public BodyKind KindOf(BodyId body)
```

#### Parameters

`body` [BodyId](MicroEngine.Physics.BodyId.md)

#### Returns

 [BodyKind](MicroEngine.Physics.BodyKind.md)

#### Exceptions

 [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)

The id is stale.

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_Move_MicroEngine_Physics_BodyId_System_Numerics_Vector2_MicroEngine_Physics_QueryFilter__"></a> Move\(BodyId, Vector2, in QueryFilter\)

```csharp
public MoveResult Move(BodyId body, Vector2 delta, in QueryFilter filter = default)
```

#### Parameters

`body` [BodyId](MicroEngine.Physics.BodyId.md)

`delta` [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

`filter` [QueryFilter](MicroEngine.Physics.QueryFilter.md)

#### Returns

 [MoveResult](MicroEngine.Physics.MoveResult.md)

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_Overlap_MicroEngine_RectF__MicroEngine_Physics_QueryFilter__System_Span_MicroEngine_Physics_ShapeId__"></a> Overlap\(in RectF, in QueryFilter, Span<ShapeId\>\)

```csharp
public int Overlap(in RectF area, in QueryFilter filter, Span<ShapeId> results)
```

#### Parameters

`area` [RectF](MicroEngine.RectF.md)

`filter` [QueryFilter](MicroEngine.Physics.QueryFilter.md)

`results` [Span](https://learn.microsoft.com/dotnet/api/system.span\-1)<[ShapeId](MicroEngine.Physics.ShapeId.md)\>

#### Returns

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_Overlap_MicroEngine_Physics_QueryShape__System_Numerics_Vector2_MicroEngine_Physics_QueryFilter__System_Span_MicroEngine_Physics_ShapeId__"></a> Overlap\(in QueryShape, Vector2, in QueryFilter, Span<ShapeId\>\)

```csharp
public int Overlap(in QueryShape shape, Vector2 center, in QueryFilter filter, Span<ShapeId> results)
```

#### Parameters

`shape` [QueryShape](MicroEngine.Physics.QueryShape.md)

`center` [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

`filter` [QueryFilter](MicroEngine.Physics.QueryFilter.md)

`results` [Span](https://learn.microsoft.com/dotnet/api/system.span\-1)<[ShapeId](MicroEngine.Physics.ShapeId.md)\>

#### Returns

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_OverlapPoint_System_Numerics_Vector2_MicroEngine_Physics_QueryFilter__System_Span_MicroEngine_Physics_ShapeId__"></a> OverlapPoint\(Vector2, in QueryFilter, Span<ShapeId\>\)

```csharp
public int OverlapPoint(Vector2 point, in QueryFilter filter, Span<ShapeId> results)
```

#### Parameters

`point` [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

`filter` [QueryFilter](MicroEngine.Physics.QueryFilter.md)

`results` [Span](https://learn.microsoft.com/dotnet/api/system.span\-1)<[ShapeId](MicroEngine.Physics.ShapeId.md)\>

#### Returns

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

#### Remarks

A tile grid holds the point when the cell it is in blocks.

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_OwnerOf_MicroEngine_Physics_BodyId_"></a> OwnerOf\(BodyId\)

The entity that owns <code class="paramref">body</code>.

```csharp
public EntityId OwnerOf(BodyId body)
```

#### Parameters

`body` [BodyId](MicroEngine.Physics.BodyId.md)

#### Returns

 [EntityId](MicroEngine.Scenes.EntityId.md)

#### Exceptions

 [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)

The id is stale.

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_PositionOf_MicroEngine_Physics_BodyId_"></a> PositionOf\(BodyId\)

The body's origin.

```csharp
public Vector2 PositionOf(BodyId body)
```

#### Parameters

`body` [BodyId](MicroEngine.Physics.BodyId.md)

#### Returns

 [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

#### Exceptions

 [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)

The id is stale.

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_RayCast_System_Numerics_Vector2_System_Numerics_Vector2_MicroEngine_Physics_QueryFilter__MicroEngine_Physics_RayHit__"></a> RayCast\(Vector2, Vector2, in QueryFilter, out RayHit\)

```csharp
public bool RayCast(Vector2 from, Vector2 to, in QueryFilter filter, out RayHit hit)
```

#### Parameters

`from` [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

`to` [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

`filter` [QueryFilter](MicroEngine.Physics.QueryFilter.md)

`hit` [RayHit](MicroEngine.Physics.RayHit.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_RayCastAll_System_Numerics_Vector2_System_Numerics_Vector2_MicroEngine_Physics_QueryFilter__System_Span_MicroEngine_Physics_RayHit__"></a> RayCastAll\(Vector2, Vector2, in QueryFilter, Span<RayHit\>\)

```csharp
public int RayCastAll(Vector2 from, Vector2 to, in QueryFilter filter, Span<RayHit> hits)
```

#### Parameters

`from` [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

`to` [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

`filter` [QueryFilter](MicroEngine.Physics.QueryFilter.md)

`hits` [Span](https://learn.microsoft.com/dotnet/api/system.span\-1)<[RayHit](MicroEngine.Physics.RayHit.md)\>

#### Returns

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

#### Remarks

A tile grid is one shape: it is hit once, at the first of its cells the ray enters.

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_RemoveShape_MicroEngine_Physics_ShapeId_"></a> RemoveShape\(ShapeId\)

Removes a shape; nothing for a stale or none id. Its sensor pairs end at the next step.

```csharp
public void RemoveShape(ShapeId shape)
```

#### Parameters

`shape` [ShapeId](MicroEngine.Physics.ShapeId.md)

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_RotationOf_MicroEngine_Physics_BodyId_"></a> RotationOf\(BodyId\)

Always 0: this backend has no rotation.

```csharp
public float RotationOf(BodyId body)
```

#### Parameters

`body` [BodyId](MicroEngine.Physics.BodyId.md)

#### Returns

 [float](https://learn.microsoft.com/dotnet/api/system.single)

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_SetPosition_MicroEngine_Physics_BodyId_System_Numerics_Vector2_"></a> SetPosition\(BodyId, Vector2\)

Teleports the body: no collision, no pushing; sensor events follow at the next step.

```csharp
public void SetPosition(BodyId body, Vector2 position)
```

#### Parameters

`body` [BodyId](MicroEngine.Physics.BodyId.md)

`position` [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

#### Exceptions

 [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)

The id is stale.

 [ArgumentOutOfRangeException](https://learn.microsoft.com/dotnet/api/system.argumentoutofrangeexception)

The position is not finite.

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_SetVelocity_MicroEngine_Physics_BodyId_System_Numerics_Vector2_"></a> SetVelocity\(BodyId, Vector2\)

Always throws: this backend has no dynamic bodies.

```csharp
public void SetVelocity(BodyId body, Vector2 velocity)
```

#### Parameters

`body` [BodyId](MicroEngine.Physics.BodyId.md)

`velocity` [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

#### Exceptions

 [PhysicsCapabilityException](MicroEngine.Physics.PhysicsCapabilityException.md)

Always.

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_ShapeCast_MicroEngine_Physics_QueryShape__System_Numerics_Vector2_System_Numerics_Vector2_MicroEngine_Physics_QueryFilter__MicroEngine_Physics_RayHit__"></a> ShapeCast\(in QueryShape, Vector2, Vector2, in QueryFilter, out RayHit\)

```csharp
public bool ShapeCast(in QueryShape shape, Vector2 from, Vector2 to, in QueryFilter filter, out RayHit hit)
```

#### Parameters

`shape` [QueryShape](MicroEngine.Physics.QueryShape.md)

`from` [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

`to` [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

`filter` [QueryFilter](MicroEngine.Physics.QueryFilter.md)

`hit` [RayHit](MicroEngine.Physics.RayHit.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

#### Remarks

Exact: the shape stops flush against what it hits. A tile grid is hit at the first of its cells the shape touches.

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_ShapesOf_MicroEngine_Physics_BodyId_System_Span_MicroEngine_Physics_ShapeId__"></a> ShapesOf\(BodyId, Span<ShapeId\>\)

Writes the live shapes of <code class="paramref">body</code>, in the order they were added, into <code class="paramref">results</code>
and returns how many it has (which may exceed the span's length: only the first ones are written).

```csharp
public int ShapesOf(BodyId body, Span<ShapeId> results)
```

#### Parameters

`body` [BodyId](MicroEngine.Physics.BodyId.md)

`results` [Span](https://learn.microsoft.com/dotnet/api/system.span\-1)<[ShapeId](MicroEngine.Physics.ShapeId.md)\>

#### Returns

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

#### Exceptions

 [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)

The body is stale.

 [PhysicsCapabilityException](MicroEngine.Physics.PhysicsCapabilityException.md)

The backend does not declare [ShapeInspection](MicroEngine.Physics.PhysicsCapabilities.md).

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_Step_System_Single_"></a> Step\(float\)

Advances the world by <code class="paramref">dt</code> seconds: dynamic bodies move, and the events of this step replace the
previous ones. No game code runs during it.

```csharp
public void Step(float dt)
```

#### Parameters

`dt` [float](https://learn.microsoft.com/dotnet/api/system.single)

#### Exceptions

 [ArgumentOutOfRangeException](https://learn.microsoft.com/dotnet/api/system.argumentoutofrangeexception)

<code class="paramref">dt</code> is negative or not finite.

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_TilesOf_MicroEngine_Physics_ShapeId_"></a> TilesOf\(ShapeId\)

The tiles <code class="paramref">shape</code> stands for when it was added with [AddTiles](MicroEngine.Physics.IPhysicsWorld2D.md#MicroEngine_Physics_IPhysicsWorld2D_AddTiles_MicroEngine_Physics_BodyId_MicroEngine_World_ICollisionGrid_System_Int32_System_Int32_System_UInt64_System_UInt64_); null for any other shape.

```csharp
public ICollisionGrid? TilesOf(ShapeId shape)
```

#### Parameters

`shape` [ShapeId](MicroEngine.Physics.ShapeId.md)

#### Returns

 [ICollisionGrid](MicroEngine.World.ICollisionGrid.md)?

#### Exceptions

 [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)

The id is stale.

### <a id="MicroEngine_Physics_Tiles_TilePhysicsWorld2D_VelocityOf_MicroEngine_Physics_BodyId_"></a> VelocityOf\(BodyId\)

Always throws: this backend has no dynamic bodies.

```csharp
public Vector2 VelocityOf(BodyId body)
```

#### Parameters

`body` [BodyId](MicroEngine.Physics.BodyId.md)

#### Returns

 [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

#### Exceptions

 [PhysicsCapabilityException](MicroEngine.Physics.PhysicsCapabilityException.md)

Always.

</div>
