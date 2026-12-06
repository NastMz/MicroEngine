# MicroEngine.Physics.Box2D

The Box2D v3 backend of MicroEngine's 2D physics contract (`IPhysicsWorld2D`): `Box2DPhysicsWorld2D`, native Box2D
3.2.0 behind the engine's own flat C layer. Besides the common contract it declares dynamic bodies, rotation, circles,
capsules, convex polygons, continuous collision, friction and restitution, mass properties, one-way platforms,
joints, shape queries, contact detail and tile levels with slopes; an undeclared request throws
`PhysicsCapabilityException`. A world made with `NativeAccess` gives the Box2D ids of its objects, and the native
library exports Box2D's own functions next to the engine's layer, for what the contract does not cover.

```csharp
using var physics = new Box2DPhysicsWorld2D(new Box2DWorldOptions { UnitsPerMeter = 32, YDown = true });
```

Optional: games on tile levels need only the tile backend in `MicroEngine`. The package carries the native library for
win-x64, linux-x64 (glibc 2.34 or newer), osx-arm64, osx-x64, android-arm64 and android-x64 (`runtimes/<rid>/native`)
and the static libraries that browser, iOS and iOS simulator builds (ios-arm64, iossimulator-arm64) link into the app
(`buildTransitive` adds them). Box2D is MIT-licensed (`LICENSE-box2d.txt`).
