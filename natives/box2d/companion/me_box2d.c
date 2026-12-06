// me_box2d: implementation of me_box2d.h over Box2D v3.2 (natives/box2d/native.json pins the release). See the header for the rules of the layer.
#include "me_box2d.h"

#include "box2d/box2d.h"

#include <float.h>
#include <math.h>
#include <stdlib.h>
#include <string.h>

// Distances of the box mover, in metres. Box2D's shape cast stops at B2_LINEAR_SLOP from a surface and reports any
// shape closer than that at the start as an initial overlap (fraction 0, no normal), so a box resting at the slop
// could never slide along a floor (ARCH-1 P6). The mover therefore backs off one more slop after each hit: a box rests
// about two slops from what stopped it, and never closer than it started.
#define ME_SLOP B2_LINEAR_SLOP
#define ME_BACKOFF ( 1.0f * ME_SLOP )
#define ME_SKIN ( 3.0f * ME_SLOP )
// The contact probe at the end of a move: a surface within ME_SKIN of the shape counts as touching it.
#define ME_PROBE ( ME_SKIN - ME_SLOP )
// Bounds comparisons: shapes closer than this along an axis count as touching.
#define ME_EPS ( 1e-4f )
// Overlap queries shrink their box by this much so that shapes sharing an edge with it do not count: Box2D's overlap
// test accepts a distance up to a tenth of the slop.
#define ME_TOUCH ( 0.1f * ME_SLOP + 1e-4f )
// A point is inside a shape when it is deeper than this (a point on an edge or a corner is not), and a ray enters a
// shape when it is inside it this far past where it met it (a ray that runs along an edge or clips a corner does not).
#define ME_INSIDE ( 1e-5f )
#define ME_ENTER ( 1e-3f )
// Cast shapes are made this much smaller (a box) so that Box2D's cast, which stops a slop away, stops them where they
// touch, and so that a surface they slide along is not in their way.
#define ME_CAST_SHRINK ( ME_SLOP + ME_TOUCH )
#define ME_MAX_PLANES 16
#define ME_MOVER_ITERATIONS 5
// The kind of a handle made by me_tiles_create (after MeShapeKind's values).
#define ME_TILES 4

typedef struct
{
	b2BodyId id;
	int alive;
	int type;
} MeBody;

typedef struct
{
	b2ShapeId id; // the Box2D shape; for tile geometry, the first one-way box or null
	int alive;
	int body;
	int kind;
	int flags;
	// Tile geometry (ME_TILES): a handle stands for many Box2D shapes, the segments of its chains or its boxes.
	b2ChainId* chains;
	b2ShapeId* parts;
	int chainCount, partCount;
	int group; // the handle queries report for this one: its own, or the solid handle of the tiles it is the one-way part of
} MeShape;

typedef struct
{
	b2JointId id;
	int alive;
	int kind;
	int bodyA, bodyB; // bodyA is -1 for a target joint
} MeJoint;

// One hit of a ray that gathers every shape.
typedef struct
{
	int shape;
	float fraction;
	b2Vec2 point, normal;
} MeHit;

struct MeWorld
{
	b2WorldId id;
	int subSteps;
	MeBody* bodies;
	int bodyCount, bodyCapacity;
	MeShape* shapes;
	int shapeCount, shapeCapacity;
	int* scratch;
	int scratchCapacity;
	int hasOneWay;
	MeJoint* joints;
	int jointCount, jointCapacity;
	b2BodyId ground; // the static body target joints pull from, created with the first one
	int hasGround;
	MeHit* hits;
	int hitCapacity;
	b2ContactData* contacts;
	int contactCapacity;
	int* ignored; // the shapes the query or move that runs next leaves out (me_world_set_ignored)
	int ignoredCount, ignoredCapacity;
};

static void* grow( void* p, int* capacity, int needed, size_t size )
{
	if ( needed <= *capacity )
		return p;
	int c = *capacity < 16 ? 16 : *capacity;
	while ( c < needed )
		c *= 2;
	void* q = realloc( p, (size_t)c * size );
	if ( q == NULL )
		abort();
	*capacity = c;
	return q;
}

static int shape_handle( b2ShapeId id )
{
	if ( B2_IS_NULL( id ) || b2Shape_IsValid( id ) == false )
		return -1;
	return (int)(intptr_t)b2Shape_GetUserData( id ) - 1;
}

static b2QueryFilter make_query( uint64_t category, uint64_t mask )
{
	b2QueryFilter f = { category, mask };
	return f;
}

static int is_live_shape( MeWorld* w, int shape )
{
	return shape >= 0 && shape < w->shapeCount && w->shapes[shape].alive;
}

static int is_live_body( MeWorld* w, int body )
{
	return body >= 0 && body < w->bodyCount && w->bodies[body].alive;
}

static int is_ignored( MeWorld* w, int shape )
{
	for ( int i = 0; i < w->ignoredCount; ++i )
		if ( w->ignored[i] == shape )
			return 1;
	return 0;
}

// ---------------------------------------------------------------------------------------------------- one-way rule

// A contact with a one-way platform stays enabled only when the other shape is on its top: the normal from the
// platform to the other shape points up. Runs inside the step (pre-solve), never in managed code. The sign is +1 when
// the platform is shape A (the manifold normal points from A to B), -1 when it is B, 0 when neither is one-way.
static int one_way_sign( MeWorld* w, b2ShapeId a, b2ShapeId b )
{
	int ha = shape_handle( a ), hb = shape_handle( b );
	if ( ha >= 0 && ( w->shapes[ha].flags & ME_ONE_WAY ) )
		return 1;
	if ( hb >= 0 && ( w->shapes[hb].flags & ME_ONE_WAY ) )
		return -1;
	return 0;
}

static void pre_solve( b2ShapeId a, b2ShapeId b, b2Manifold* manifold, void* context )
{
	MeWorld* w = (MeWorld*)context;
	int sign = one_way_sign( w, a, b );
	if ( sign != 0 && (float)sign * manifold->normal.y <= 0.7f )
		manifold->pointCount = 0;
}

static bool pre_continuous( b2ShapeId a, b2ShapeId b, b2Pos point, b2Vec2 normal, void* context )
{
	(void)point;
	MeWorld* w = (MeWorld*)context;
	int sign = one_way_sign( w, a, b );
	return sign == 0 || (float)sign * normal.y > 0.7f;
}

// ---------------------------------------------------------------------------------------------------- world

ME_API int me_api_version( void )
{
	return ME_API_VERSION;
}

ME_API int me_box2d_version( void )
{
	b2Version v = b2GetVersion();
	return v.major * 10000 + v.minor * 100 + v.revision;
}

ME_API float me_move_skin( void )
{
	return ME_SKIN;
}

ME_API MeWorld* me_world_create( float gravityX, float gravityY, int subSteps, int enableSleep )
{
	MeWorld* w = (MeWorld*)calloc( 1, sizeof( MeWorld ) );
	if ( w == NULL )
		return NULL;
	b2WorldDef def = b2DefaultWorldDef();
	def.gravity = ( b2Vec2 ){ gravityX, gravityY };
	def.enableSleep = enableSleep != 0;
	w->id = b2CreateWorld( &def );
	if ( B2_IS_NULL( w->id ) )
	{
		// Box2D keeps at most B2_MAX_WORLDS (128) worlds at a time.
		free( w );
		return NULL;
	}
	w->subSteps = subSteps < 1 ? 1 : subSteps;
	b2World_SetPreSolveCallback( w->id, pre_solve, pre_continuous, w );
	return w;
}

ME_API void me_world_destroy( MeWorld* w )
{
	if ( w == NULL )
		return;
	b2DestroyWorld( w->id );
	for ( int i = 0; i < w->shapeCount; ++i )
	{
		free( w->shapes[i].chains );
		free( w->shapes[i].parts );
	}
	free( w->bodies );
	free( w->shapes );
	free( w->scratch );
	free( w->joints );
	free( w->hits );
	free( w->contacts );
	free( w->ignored );
	free( w );
}

// me_native_id copies Box2D's ids into the caller's 8 bytes: a Box2D release whose ids grow fails here, at compile time,
// instead of writing past the caller's buffer. The layout gate (natives verify box2d --gates layout) checks each id's
// exact size and fields against the generated bindings.
_Static_assert( sizeof( b2WorldId ) <= 8, "b2WorldId no longer fits me_native_id's 8 bytes" );
_Static_assert( sizeof( b2BodyId ) <= 8, "b2BodyId no longer fits me_native_id's 8 bytes" );
_Static_assert( sizeof( b2ShapeId ) <= 8, "b2ShapeId no longer fits me_native_id's 8 bytes" );
_Static_assert( sizeof( b2JointId ) <= 8, "b2JointId no longer fits me_native_id's 8 bytes" );

ME_API int me_native_id( MeWorld* w, int kind, int handle, void* out8 )
{
	memset( out8, 0, 8 );
	switch ( kind )
	{
		case 0:
			memcpy( out8, &w->id, sizeof( b2WorldId ) );
			return 1;
		case 1:
			if ( is_live_body( w, handle ) == 0 )
				return 0;
			memcpy( out8, &w->bodies[handle].id, sizeof( b2BodyId ) );
			return 1;
		case 2:
			if ( is_live_shape( w, handle ) == 0 || B2_IS_NULL( w->shapes[handle].id ) )
				return 0;
			memcpy( out8, &w->shapes[handle].id, sizeof( b2ShapeId ) );
			return 1;
		case 3:
			if ( handle < 0 || handle >= w->jointCount || w->joints[handle].alive == 0 )
				return 0;
			memcpy( out8, &w->joints[handle].id, sizeof( b2JointId ) );
			return 1;
		default:
			return 0;
	}
}

ME_API int me_native_valid( MeWorld* w, int kind, int handle )
{
	switch ( kind )
	{
		case 1:
			return is_live_body( w, handle ) && b2Body_IsValid( w->bodies[handle].id );
		case 2:
			return is_live_shape( w, handle ) && ( w->shapes[handle].kind == ME_TILES || b2Shape_IsValid( w->shapes[handle].id ) );
		case 3:
			return handle >= 0 && handle < w->jointCount && w->joints[handle].alive && b2Joint_IsValid( w->joints[handle].id );
		default:
			return 0;
	}
}

ME_API void me_world_set_ignored( MeWorld* w, const int* shapes, int count )
{
	if ( count < 0 || shapes == NULL )
		count = 0;
	w->ignored = (int*)grow( w->ignored, &w->ignoredCapacity, count, sizeof( int ) );
	if ( count > 0 )
		memcpy( w->ignored, shapes, (size_t)count * sizeof( int ) );
	w->ignoredCount = count;
}

ME_API void me_world_step( MeWorld* w, float timeStep )
{
	b2World_Step( w->id, timeStep, w->subSteps );
}

ME_API void me_world_counters( MeWorld* w, int* out4 )
{
	b2Counters c = b2World_GetCounters( w->id );
	out4[0] = c.bodyCount;
	out4[1] = c.shapeCount;
	out4[2] = c.contactCount;
	out4[3] = b2World_GetAwakeBodyCount( w->id );
}

// ---------------------------------------------------------------------------------------------------- bodies

static void release_tiles( MeShape* s, int destroy );

ME_API int me_body_create( MeWorld* w, int type, float x, float y, float angle, int bullet )
{
	b2BodyDef def = b2DefaultBodyDef();
	def.type = type == ME_STATIC ? b2_staticBody : type == ME_KINEMATIC ? b2_kinematicBody : b2_dynamicBody;
	def.position = ( b2Pos ){ x, y };
	def.rotation = b2MakeRot( angle );
	def.isBullet = bullet != 0 && type == ME_DYNAMIC;
	w->bodies = (MeBody*)grow( w->bodies, &w->bodyCapacity, w->bodyCount + 1, sizeof( MeBody ) );
	MeBody* b = w->bodies + w->bodyCount;
	b->id = b2CreateBody( w->id, &def );
	b->alive = 1;
	b->type = type;
	b2Body_SetUserData( b->id, (void*)(intptr_t)( w->bodyCount + 1 ) );
	return w->bodyCount++;
}

ME_API void me_body_destroy( MeWorld* w, int body )
{
	if ( is_live_body( w, body ) == 0 )
		return;
	for ( int i = 0; i < w->shapeCount; ++i )
		if ( w->shapes[i].alive && w->shapes[i].body == body )
		{
			w->shapes[i].alive = 0;
			release_tiles( w->shapes + i, 0 ); // Box2D destroys the chains and shapes with the body
		}
	for ( int i = 0; i < w->jointCount; ++i )
		if ( w->joints[i].alive && ( w->joints[i].bodyA == body || w->joints[i].bodyB == body ) )
			w->joints[i].alive = 0; // Box2D destroys a body's joints with it
	b2DestroyBody( w->bodies[body].id );
	w->bodies[body].alive = 0;
}

ME_API void me_body_state( MeWorld* w, int body, float* out6 )
{
	b2BodyId id = w->bodies[body].id;
	b2Pos p = b2Body_GetPosition( id );
	b2Vec2 v = b2Body_GetLinearVelocity( id );
	out6[0] = (float)p.x;
	out6[1] = (float)p.y;
	out6[2] = b2Rot_GetAngle( b2Body_GetRotation( id ) );
	out6[3] = v.x;
	out6[4] = v.y;
	out6[5] = b2Body_GetAngularVelocity( id );
}

ME_API void me_body_set_position( MeWorld* w, int body, float x, float y )
{
	b2BodyId id = w->bodies[body].id;
	b2Body_SetTransform( id, ( b2Pos ){ x, y }, b2Body_GetRotation( id ) );
}

ME_API void me_body_set_velocity( MeWorld* w, int body, float vx, float vy )
{
	b2Body_SetLinearVelocity( w->bodies[body].id, ( b2Vec2 ){ vx, vy } );
}

ME_API float me_body_mass( MeWorld* w, int body )
{
	return b2Body_GetMass( w->bodies[body].id );
}

ME_API void me_body_set_rotation( MeWorld* w, int body, float angle )
{
	b2BodyId id = w->bodies[body].id;
	b2Body_SetTransform( id, b2Body_GetPosition( id ), b2MakeRot( angle ) );
}

ME_API void me_body_set_angular_velocity( MeWorld* w, int body, float angularVelocity )
{
	b2Body_SetAngularVelocity( w->bodies[body].id, angularVelocity );
}

ME_API void me_body_apply( MeWorld* w, int body, int kind, float x, float y, float px, float py, int atPoint, int wake )
{
	b2BodyId id = w->bodies[body].id;
	b2Vec2 v = { x, y };
	b2Pos point = { px, py };
	if ( kind == 0 )
	{
		if ( atPoint )
			b2Body_ApplyForce( id, v, point, wake != 0 );
		else
			b2Body_ApplyForceToCenter( id, v, wake != 0 );
	}
	else
	{
		if ( atPoint )
			b2Body_ApplyLinearImpulse( id, v, point, wake != 0 );
		else
			b2Body_ApplyLinearImpulseToCenter( id, v, wake != 0 );
	}
}

ME_API void me_body_apply_angular( MeWorld* w, int body, int kind, float value, int wake )
{
	b2BodyId id = w->bodies[body].id;
	if ( kind == 0 )
		b2Body_ApplyTorque( id, value, wake != 0 );
	else
		b2Body_ApplyAngularImpulse( id, value, wake != 0 );
}

ME_API void me_body_get_dynamics( MeWorld* w, int body, float* out5 )
{
	b2BodyId id = w->bodies[body].id;
	out5[0] = b2Body_GetLinearDamping( id );
	out5[1] = b2Body_GetAngularDamping( id );
	out5[2] = b2Body_GetGravityScale( id );
	out5[3] = b2Body_GetMotionLocks( id ).angularZ ? 1.0f : 0.0f;
	out5[4] = b2Body_IsSleepingEnabled( id ) ? 1.0f : 0.0f;
}

ME_API void me_body_set_dynamics( MeWorld* w, int body, const float* in5 )
{
	b2BodyId id = w->bodies[body].id;
	b2Body_SetLinearDamping( id, in5[0] );
	b2Body_SetAngularDamping( id, in5[1] );
	b2Body_SetGravityScale( id, in5[2] );
	b2MotionLocks locks = b2Body_GetMotionLocks( id );
	if ( locks.angularZ != ( in5[3] != 0.0f ) )
	{
		locks.angularZ = in5[3] != 0.0f;
		b2Body_SetMotionLocks( id, locks );
	}
	if ( b2Body_IsSleepingEnabled( id ) != ( in5[4] != 0.0f ) )
		b2Body_EnableSleeping( id, in5[4] != 0.0f );
}

ME_API int me_body_is_awake( MeWorld* w, int body )
{
	return b2Body_IsAwake( w->bodies[body].id ) ? 1 : 0;
}

ME_API void me_body_set_awake( MeWorld* w, int body, int awake )
{
	b2Body_SetAwake( w->bodies[body].id, awake != 0 );
}

ME_API void me_body_mass_data( MeWorld* w, int body, float* out4 )
{
	b2BodyId id = w->bodies[body].id;
	b2Pos c = b2Body_GetWorldCenter( id );
	out4[0] = b2Body_GetMass( id );
	out4[1] = (float)c.x;
	out4[2] = (float)c.y;
	out4[3] = b2Body_GetRotationalInertia( id );
}

// ---------------------------------------------------------------------------------------------------- shapes

static void note_one_way( MeWorld* w );

ME_API int me_shape_create( MeWorld* w, int body, int kind, const float* g, int pointCount, float radius,
	uint64_t category, uint64_t mask, int flags, float density, float friction, float restitution )
{
	if ( is_live_body( w, body ) == 0 )
		return -1;
	MeBody* b = w->bodies + body;
	int dynamic = b->type == ME_DYNAMIC;
	b2ShapeDef def = b2DefaultShapeDef();
	def.filter.categoryBits = category;
	def.filter.maskBits = mask;
	def.isSensor = ( flags & ME_SENSOR ) != 0;
	// Sensors always report; a visitor reports when the game left SensorEvents on (both sides need the flag).
	def.enableSensorEvents = def.isSensor || ( flags & ME_SENSOR_EVENTS ) != 0;
	// Contact events come only from pairs with a dynamic body, and Box2D needs the flag on one shape of the pair.
	def.enableContactEvents = dynamic && def.isSensor == false;
	def.enableHitEvents = def.enableContactEvents; // impacts come from the same pairs
	def.enablePreSolveEvents = dynamic && w->hasOneWay;
	if ( density >= 0.0f )
		def.density = density;
	if ( friction >= 0.0f )
		def.material.friction = friction;
	if ( restitution >= 0.0f )
		def.material.restitution = restitution;

	b2ShapeId id;
	switch ( kind )
	{
		case ME_BOX:
		{
			if ( !( g[0] > 0.0f && g[1] > 0.0f ) )
				return -1;
			b2Polygon box = b2MakeOffsetBox( g[0], g[1], ( b2Vec2 ){ g[2], g[3] }, b2Rot_identity );
			id = b2CreatePolygonShape( b->id, &def, &box );
			break;
		}
		case ME_CIRCLE:
		{
			if ( !( radius > 0.0f ) )
				return -1;
			b2Circle circle = { { g[0], g[1] }, radius };
			id = b2CreateCircleShape( b->id, &def, &circle );
			break;
		}
		case ME_CAPSULE:
		{
			if ( !( radius > 0.0f ) )
				return -1;
			b2Capsule capsule = { { g[0], g[1] }, { g[2], g[3] }, radius };
			if ( b2Distance( capsule.center1, capsule.center2 ) < ME_SLOP )
			{
				// Box2D makes a circle of a capsule this short: record it as one, so it is read back as one.
				b2Circle circle = { b2Lerp( capsule.center1, capsule.center2, 0.5f ), radius };
				id = b2CreateCircleShape( b->id, &def, &circle );
				kind = ME_CIRCLE;
				break;
			}
			id = b2CreateCapsuleShape( b->id, &def, &capsule );
			break;
		}
		case ME_POLYGON:
		{
			if ( pointCount < 3 || pointCount > B2_MAX_POLYGON_VERTICES )
				return -1;
			b2Vec2 points[B2_MAX_POLYGON_VERTICES];
			for ( int i = 0; i < pointCount; ++i )
				points[i] = ( b2Vec2 ){ g[2 * i], g[2 * i + 1] };
			b2Hull hull = b2ComputeHull( points, pointCount );
			if ( hull.count == 0 )
				return -1;
			b2Polygon polygon = b2MakePolygon( &hull, 0.0f );
			id = b2CreatePolygonShape( b->id, &def, &polygon );
			break;
		}
		default:
			return -1;
	}

	w->shapes = (MeShape*)grow( w->shapes, &w->shapeCapacity, w->shapeCount + 1, sizeof( MeShape ) );
	MeShape* s = w->shapes + w->shapeCount;
	memset( s, 0, sizeof( MeShape ) );
	s->id = id;
	s->alive = 1;
	s->body = body;
	s->kind = kind;
	s->flags = flags;
	s->group = w->shapeCount;
	b2Shape_SetUserData( id, (void*)(intptr_t)( w->shapeCount + 1 ) );

	int handle = w->shapeCount++;
	if ( flags & ME_ONE_WAY )
		note_one_way( w );
	return handle;
}

ME_API void me_shape_destroy( MeWorld* w, int shape )
{
	if ( is_live_shape( w, shape ) == 0 )
		return;
	if ( w->shapes[shape].kind == ME_TILES )
		release_tiles( w->shapes + shape, 1 );
	else
		b2DestroyShape( w->shapes[shape].id, true );
	w->shapes[shape].alive = 0;
}

// The exact world bounds of any Box2D shape (b2Shape_GetBounds is inflated by Box2D's speculative distance).
static b2AABB id_bounds( b2ShapeId id )
{
	b2BodyId body = b2Shape_GetBody( id );
	b2WorldTransform xf = { b2Body_GetPosition( body ), b2Body_GetRotation( body ) };
	switch ( b2Shape_GetType( id ) )
	{
		case b2_circleShape:
		{
			b2Circle c = b2Shape_GetCircle( id );
			return b2ComputeCircleBounds( &c, xf );
		}
		case b2_capsuleShape:
		{
			b2Capsule c = b2Shape_GetCapsule( id );
			return b2ComputeCapsuleBounds( &c, xf );
		}
		case b2_segmentShape:
		{
			b2Segment s = b2Shape_GetSegment( id );
			return b2ComputeSegmentBounds( &s, xf );
		}
		case b2_chainSegmentShape:
		{
			b2ChainSegment s = b2Shape_GetChainSegment( id );
			return b2ComputeSegmentBounds( &s.segment, xf );
		}
		default:
		{
			b2Polygon polygon = b2Shape_GetPolygon( id );
			return b2ComputePolygonBounds( &polygon, xf );
		}
	}
}

// The shape's exact world bounds.
static b2AABB exact_bounds( MeWorld* w, int shape )
{
	return id_bounds( w->shapes[shape].id );
}

ME_API void me_shape_bounds( MeWorld* w, int shape, float* out4 )
{
	b2AABB box = exact_bounds( w, shape );
	out4[0] = box.lowerBound.x;
	out4[1] = box.lowerBound.y;
	out4[2] = box.upperBound.x;
	out4[3] = box.upperBound.y;
}

// ---------------------------------------------------------------------------------------------------- tile geometry

// The first one-way platform of a world: dynamic shapes created before it need the pre-solve rule too.
static void note_one_way( MeWorld* w )
{
	if ( w->hasOneWay )
		return;
	w->hasOneWay = 1;
	for ( int i = 0; i < w->shapeCount; ++i )
	{
		MeShape* o = w->shapes + i;
		if ( o->alive && o->kind != ME_TILES && w->bodies[o->body].type == ME_DYNAMIC && ( o->flags & ME_SENSOR ) == 0 )
			b2Shape_EnablePreSolveEvents( o->id, true );
	}
}

static int new_tiles( MeWorld* w, int body, int flags )
{
	w->shapes = (MeShape*)grow( w->shapes, &w->shapeCapacity, w->shapeCount + 1, sizeof( MeShape ) );
	MeShape* s = w->shapes + w->shapeCount;
	memset( s, 0, sizeof( MeShape ) );
	s->id = b2_nullShapeId;
	s->alive = 1;
	s->body = body;
	s->kind = ME_TILES;
	s->flags = flags;
	s->group = w->shapeCount;
	return w->shapeCount++;
}

ME_API int me_tiles_create( MeWorld* w, int body, const float* points, const int* loopCounts, int loopCount,
	const float* oneWayBoxes, int oneWayCount, uint64_t category, uint64_t mask, int* outOneWay )
{
	*outOneWay = -1;
	if ( is_live_body( w, body ) == 0 )
		return -1;
	b2BodyId bodyId = w->bodies[body].id;
	int solid = new_tiles( w, body, 0 );
	if ( loopCount > 0 )
	{
		b2ChainId* chains = (b2ChainId*)malloc( (size_t)loopCount * sizeof( b2ChainId ) );
		if ( chains == NULL )
			abort();
		const float* p = points;
		int made = 0;
		for ( int i = 0; i < loopCount; ++i )
		{
			int n = loopCounts[i];
			if ( n >= 3 )
			{
				b2ChainDef def = b2DefaultChainDef();
				def.points = (const b2Vec2*)p; // b2Vec2 is two floats
				def.pointCount = n;
				def.isLoop = true;
				def.filter.categoryBits = category;
				def.filter.maskBits = mask;
				def.userData = (void*)(intptr_t)( solid + 1 );
				chains[made++] = b2CreateChain( bodyId, &def );
			}
			p += 2 * n;
		}
		w->shapes[solid].chains = chains;
		w->shapes[solid].chainCount = made;
	}
	if ( oneWayCount > 0 )
	{
		int oneWay = new_tiles( w, body, ME_ONE_WAY );
		b2ShapeId* parts = (b2ShapeId*)malloc( (size_t)oneWayCount * sizeof( b2ShapeId ) );
		if ( parts == NULL )
			abort();
		b2ShapeDef def = b2DefaultShapeDef();
		def.filter.categoryBits = category;
		def.filter.maskBits = mask;
		def.enableSensorEvents = false;
		def.userData = (void*)(intptr_t)( oneWay + 1 );
		for ( int i = 0; i < oneWayCount; ++i )
		{
			const float* b = oneWayBoxes + 4 * i;
			b2Polygon box = b2MakeOffsetBox( ( b[2] - b[0] ) * 0.5f, ( b[3] - b[1] ) * 0.5f,
				( b2Vec2 ){ ( b[0] + b[2] ) * 0.5f, ( b[1] + b[3] ) * 0.5f }, b2Rot_identity );
			parts[i] = b2CreatePolygonShape( bodyId, &def, &box );
		}
		w->shapes[oneWay].parts = parts;
		w->shapes[oneWay].partCount = oneWayCount;
		w->shapes[oneWay].id = parts[0];
		w->shapes[oneWay].group = solid;
		note_one_way( w );
		*outOneWay = oneWay;
	}
	return solid;
}

// Frees what a tile handle owns; with `destroy`, also the Box2D chains and shapes (not when their body goes with them).
static void release_tiles( MeShape* s, int destroy )
{
	if ( destroy )
	{
		// Newest first: Box2D finds a chain by walking its body's list, which starts at the newest.
		for ( int i = s->chainCount - 1; i >= 0; --i )
			b2DestroyChain( s->chains[i] );
		for ( int i = 0; i < s->partCount; ++i )
			b2DestroyShape( s->parts[i], false );
	}
	free( s->chains );
	free( s->parts );
	s->chains = NULL;
	s->parts = NULL;
	s->chainCount = 0;
	s->partCount = 0;
}

// ---------------------------------------------------------------------------------------------------- joints

static int is_live_joint( MeWorld* w, int joint )
{
	return joint >= 0 && joint < w->jointCount && w->joints[joint].alive;
}

// The frames of a joint: the anchors in each body, both turned to the same world rotation (body A's, or the axis's),
// so that the joint's angle and translation are 0 where it is created.
static void joint_frames( b2JointDef* base, b2BodyId a, b2BodyId b, const float* p, int flags, int axis )
{
	b2Rot qa = b2Body_GetRotation( a ), qb = b2Body_GetRotation( b );
	b2Rot frame = qa;
	if ( axis )
	{
		float length = sqrtf( p[4] * p[4] + p[5] * p[5] );
		b2Vec2 d = length > 0.0f ? ( b2Vec2 ){ p[4] / length, p[5] / length } : ( b2Vec2 ){ 1.0f, 0.0f };
		frame = b2MakeRotFromUnitVector( d );
	}
	base->bodyIdA = a;
	base->bodyIdB = b;
	base->localFrameA.p = b2Body_GetLocalPoint( a, ( b2Pos ){ p[0], p[1] } );
	base->localFrameA.q = b2InvMulRot( qa, frame );
	base->localFrameB.p = b2Body_GetLocalPoint( b, ( b2Pos ){ p[2], p[3] } );
	base->localFrameB.q = b2InvMulRot( qb, frame );
	base->collideConnected = ( flags & 1 ) != 0;
}

ME_API int me_joint_create( MeWorld* w, int kind, int bodyA, int bodyB, const float* p, int flags )
{
	if ( is_live_body( w, bodyB ) == 0 || ( kind != ME_TARGET && is_live_body( w, bodyA ) == 0 ) )
		return -1;
	b2BodyId b = w->bodies[bodyB].id, a;
	if ( kind == ME_TARGET )
	{
		if ( w->hasGround == 0 )
		{
			b2BodyDef def = b2DefaultBodyDef();
			w->ground = b2CreateBody( w->id, &def );
			w->hasGround = 1;
		}
		a = w->ground;
		bodyA = -1;
	}
	else
		a = w->bodies[bodyA].id;

	b2JointId id;
	switch ( kind )
	{
		case ME_REVOLUTE:
		{
			b2RevoluteJointDef d = b2DefaultRevoluteJointDef();
			joint_frames( &d.base, a, b, p, flags, 0 );
			d.enableLimit = p[6] != 0.0f;
			d.lowerAngle = p[7];
			d.upperAngle = p[8];
			d.enableMotor = p[9] != 0.0f;
			d.motorSpeed = p[10];
			d.maxMotorTorque = p[11];
			d.enableSpring = p[12] != 0.0f;
			d.hertz = p[13];
			d.dampingRatio = p[14];
			id = b2CreateRevoluteJoint( w->id, &d );
			break;
		}
		case ME_DISTANCE:
		{
			b2DistanceJointDef d = b2DefaultDistanceJointDef();
			joint_frames( &d.base, a, b, p, flags, 0 );
			float dx = p[2] - p[0], dy = p[3] - p[1];
			d.length = p[15] >= 0.0f ? p[15] : sqrtf( dx * dx + dy * dy );
			if ( d.length < ME_SLOP )
				d.length = ME_SLOP;
			d.enableLimit = p[6] != 0.0f;
			d.minLength = p[7];
			d.maxLength = p[8];
			d.enableMotor = p[9] != 0.0f;
			d.motorSpeed = p[10];
			d.maxMotorForce = p[11];
			d.enableSpring = p[12] != 0.0f;
			d.hertz = p[13];
			d.dampingRatio = p[14];
			id = b2CreateDistanceJoint( w->id, &d );
			break;
		}
		case ME_PRISMATIC:
		{
			b2PrismaticJointDef d = b2DefaultPrismaticJointDef();
			joint_frames( &d.base, a, b, p, flags, 1 );
			d.enableLimit = p[6] != 0.0f;
			d.lowerTranslation = p[7];
			d.upperTranslation = p[8];
			d.enableMotor = p[9] != 0.0f;
			d.motorSpeed = p[10];
			d.maxMotorForce = p[11];
			d.enableSpring = p[12] != 0.0f;
			d.hertz = p[13];
			d.dampingRatio = p[14];
			id = b2CreatePrismaticJoint( w->id, &d );
			break;
		}
		case ME_WELD:
		{
			b2WeldJointDef d = b2DefaultWeldJointDef();
			joint_frames( &d.base, a, b, p, flags, 0 );
			float hertz = p[12] != 0.0f ? p[13] : 0.0f;
			d.linearHertz = hertz;
			d.angularHertz = hertz;
			d.linearDampingRatio = p[14];
			d.angularDampingRatio = p[14];
			id = b2CreateWeldJoint( w->id, &d );
			break;
		}
		case ME_WHEEL:
		{
			b2WheelJointDef d = b2DefaultWheelJointDef();
			joint_frames( &d.base, a, b, p, flags, 1 );
			d.enableLimit = p[6] != 0.0f;
			d.lowerTranslation = p[7];
			d.upperTranslation = p[8];
			d.enableMotor = p[9] != 0.0f;
			d.motorSpeed = p[10];
			d.maxMotorTorque = p[11];
			d.enableSpring = p[12] != 0.0f;
			d.hertz = p[13];
			d.dampingRatio = p[14];
			id = b2CreateWheelJoint( w->id, &d );
			break;
		}
		case ME_TARGET:
		{
			// The ground body is at the origin, not turned: its local frame is the world.
			b2MotorJointDef d = b2DefaultMotorJointDef();
			d.base.bodyIdA = a;
			d.base.bodyIdB = b;
			d.base.localFrameA.p = ( b2Vec2 ){ p[0], p[1] };
			d.base.localFrameB.p = b2Body_GetLocalPoint( b, ( b2Pos ){ p[2], p[3] } );
			d.linearHertz = p[12] != 0.0f ? p[13] : 0.0f;
			d.linearDampingRatio = p[14];
			d.maxSpringForce = p[16];
			d.angularHertz = 0.0f;
			d.maxSpringTorque = 0.0f;
			d.maxVelocityForce = 0.0f;
			d.maxVelocityTorque = 0.0f;
			id = b2CreateMotorJoint( w->id, &d );
			break;
		}
		default:
			return -1;
	}

	w->joints = (MeJoint*)grow( w->joints, &w->jointCapacity, w->jointCount + 1, sizeof( MeJoint ) );
	MeJoint* j = w->joints + w->jointCount;
	j->id = id;
	j->alive = 1;
	j->kind = kind;
	j->bodyA = bodyA;
	j->bodyB = bodyB;
	return w->jointCount++;
}

ME_API void me_joint_destroy( MeWorld* w, int joint )
{
	if ( is_live_joint( w, joint ) == 0 )
		return;
	b2DestroyJoint( w->joints[joint].id );
	w->joints[joint].alive = 0;
}

ME_API void me_joint_state( MeWorld* w, int joint, float* out8 )
{
	memset( out8, 0, 8 * sizeof( float ) );
	if ( is_live_joint( w, joint ) == 0 )
		return;
	MeJoint* j = w->joints + joint;
	b2Pos pa = b2Body_GetWorldPoint( b2Joint_GetBodyA( j->id ), b2Joint_GetLocalFrameA( j->id ).p );
	b2Pos pb = b2Body_GetWorldPoint( b2Joint_GetBodyB( j->id ), b2Joint_GetLocalFrameB( j->id ).p );
	b2Vec2 force = b2Joint_GetConstraintForce( j->id );
	out8[0] = (float)pa.x;
	out8[1] = (float)pa.y;
	out8[2] = (float)pb.x;
	out8[3] = (float)pb.y;
	out8[4] = force.x;
	out8[5] = force.y;
	out8[6] = b2Joint_GetConstraintTorque( j->id );
	if ( j->kind == ME_REVOLUTE )
		out8[7] = b2RevoluteJoint_GetCurrentAngle( j->id );
	else if ( j->kind == ME_DISTANCE )
		out8[7] = b2DistanceJoint_GetCurrentLength( j->id );
	else if ( j->kind == ME_PRISMATIC )
		out8[7] = b2PrismaticJoint_GetCurrentTranslation( j->id );
}

ME_API void me_joint_set_limit( MeWorld* w, int joint, int enable, float lower, float upper )
{
	if ( is_live_joint( w, joint ) == 0 )
		return;
	b2JointId id = w->joints[joint].id;
	switch ( w->joints[joint].kind )
	{
		case ME_REVOLUTE:
			b2RevoluteJoint_SetLimits( id, lower, upper );
			b2RevoluteJoint_EnableLimit( id, enable != 0 );
			break;
		case ME_DISTANCE:
			b2DistanceJoint_SetLimits( id, lower, upper );
			b2DistanceJoint_EnableLimit( id, enable != 0 );
			break;
		case ME_PRISMATIC:
			b2PrismaticJoint_SetLimits( id, lower, upper );
			b2PrismaticJoint_EnableLimit( id, enable != 0 );
			break;
		case ME_WHEEL:
			b2WheelJoint_SetLimits( id, lower, upper );
			b2WheelJoint_EnableLimit( id, enable != 0 );
			break;
		default:
			return;
	}
	b2Joint_WakeBodies( id );
}

ME_API void me_joint_set_motor( MeWorld* w, int joint, int enable, float speed, float maxForce )
{
	if ( is_live_joint( w, joint ) == 0 )
		return;
	b2JointId id = w->joints[joint].id;
	switch ( w->joints[joint].kind )
	{
		case ME_REVOLUTE:
			b2RevoluteJoint_SetTargetMotorSpeed( id, speed );
			b2RevoluteJoint_SetMaxMotorTorque( id, maxForce );
			b2RevoluteJoint_EnableMotor( id, enable != 0 );
			break;
		case ME_DISTANCE:
			b2DistanceJoint_SetTargetMotorSpeed( id, speed );
			b2DistanceJoint_SetMaxMotorForce( id, maxForce );
			b2DistanceJoint_EnableMotor( id, enable != 0 );
			break;
		case ME_PRISMATIC:
			b2PrismaticJoint_SetTargetMotorSpeed( id, speed );
			b2PrismaticJoint_SetMaxMotorForce( id, maxForce );
			b2PrismaticJoint_EnableMotor( id, enable != 0 );
			break;
		case ME_WHEEL:
			b2WheelJoint_SetTargetMotorSpeed( id, speed );
			b2WheelJoint_SetMaxMotorTorque( id, maxForce );
			b2WheelJoint_EnableMotor( id, enable != 0 );
			break;
		default:
			return;
	}
	b2Joint_WakeBodies( id );
}

ME_API void me_joint_set_spring( MeWorld* w, int joint, int enable, float hertz, float dampingRatio )
{
	if ( is_live_joint( w, joint ) == 0 )
		return;
	b2JointId id = w->joints[joint].id;
	switch ( w->joints[joint].kind )
	{
		case ME_REVOLUTE:
			b2RevoluteJoint_SetSpringHertz( id, hertz );
			b2RevoluteJoint_SetSpringDampingRatio( id, dampingRatio );
			b2RevoluteJoint_EnableSpring( id, enable != 0 );
			break;
		case ME_DISTANCE:
			b2DistanceJoint_SetSpringHertz( id, hertz );
			b2DistanceJoint_SetSpringDampingRatio( id, dampingRatio );
			b2DistanceJoint_EnableSpring( id, enable != 0 );
			break;
		case ME_PRISMATIC:
			b2PrismaticJoint_SetSpringHertz( id, hertz );
			b2PrismaticJoint_SetSpringDampingRatio( id, dampingRatio );
			b2PrismaticJoint_EnableSpring( id, enable != 0 );
			break;
		case ME_WELD:
			b2WeldJoint_SetLinearHertz( id, enable ? hertz : 0.0f );
			b2WeldJoint_SetAngularHertz( id, enable ? hertz : 0.0f );
			b2WeldJoint_SetLinearDampingRatio( id, dampingRatio );
			b2WeldJoint_SetAngularDampingRatio( id, dampingRatio );
			break;
		case ME_WHEEL:
			b2WheelJoint_SetSpringHertz( id, hertz );
			b2WheelJoint_SetSpringDampingRatio( id, dampingRatio );
			b2WheelJoint_EnableSpring( id, enable != 0 );
			break;
		case ME_TARGET:
			b2MotorJoint_SetLinearHertz( id, enable ? hertz : 0.0f );
			b2MotorJoint_SetLinearDampingRatio( id, dampingRatio );
			break;
		default:
			return;
	}
	b2Joint_WakeBodies( id );
}

ME_API void me_joint_set_target( MeWorld* w, int joint, float x, float y )
{
	if ( is_live_joint( w, joint ) == 0 || w->joints[joint].kind != ME_TARGET )
		return;
	b2JointId id = w->joints[joint].id;
	b2Transform frame = b2Joint_GetLocalFrameA( id );
	frame.p = ( b2Vec2 ){ x, y };
	b2Joint_SetLocalFrameA( id, frame );
	b2Joint_WakeBodies( id );
}

ME_API void me_joint_set_length( MeWorld* w, int joint, float length )
{
	if ( is_live_joint( w, joint ) == 0 || w->joints[joint].kind != ME_DISTANCE )
		return;
	b2DistanceJoint_SetRestLength( w->joints[joint].id, length );
	b2Joint_WakeBodies( w->joints[joint].id );
}

// ---------------------------------------------------------------------------------------------------- queries

// Whether a world point is inside the shape and not on its edge. Segments have no inside.
static int strictly_inside( b2ShapeId id, b2Vec2 point )
{
	b2BodyId body = b2Shape_GetBody( id );
	b2Vec2 p = b2Body_GetLocalPoint( body, ( b2Pos ){ point.x, point.y } );
	switch ( b2Shape_GetType( id ) )
	{
		case b2_circleShape:
		{
			b2Circle c = b2Shape_GetCircle( id );
			return b2Distance( p, c.center ) < c.radius - ME_INSIDE;
		}
		case b2_capsuleShape:
		{
			b2Capsule c = b2Shape_GetCapsule( id );
			b2Vec2 d = b2Sub( c.center2, c.center1 );
			float dd = b2Dot( d, d );
			float t = dd > 0.0f ? b2ClampFloat( b2Dot( b2Sub( p, c.center1 ), d ) / dd, 0.0f, 1.0f ) : 0.0f;
			return b2Distance( p, b2MulAdd( c.center1, t, d ) ) < c.radius - ME_INSIDE;
		}
		case b2_polygonShape:
		{
			b2Polygon polygon = b2Shape_GetPolygon( id );
			for ( int i = 0; i < polygon.count; ++i )
				if ( b2Dot( polygon.normals[i], b2Sub( p, polygon.vertices[i] ) ) > polygon.radius - ME_INSIDE )
					return 0;
			return 1;
		}
		default:
			return 0;
	}
}

// The rule of rays, for the closest hit and for every hit: a ray hits a shape where it enters it. One that starts
// inside a shape does not hit it; one that starts on its edge hits it at once going in, and not going out or along
// the edge; one that only runs along an edge or clips a corner does not enter. A one-way platform is entered only
// through its top.
static int ray_enters( MeWorld* w, int h, b2ShapeId id, b2Vec2 start, b2Vec2 direction, b2Pos point, b2Vec2 normal, int queryFlags )
{
	int flags = w->shapes[h].flags;
	if ( is_ignored( w, h ) || ( ( flags & ME_SENSOR ) && ( queryFlags & ME_QUERY_SENSORS ) == 0 ) )
		return 0;
	if ( flags & ME_ONE_WAY )
	{
		if ( ( queryFlags & ME_QUERY_PASS_ONE_WAY ) || normal.y < 0.7f )
			return 0;
	}
	if ( b2Dot( direction, normal ) >= 0.0f || strictly_inside( id, start ) )
		return 0;
	b2ShapeType type = b2Shape_GetType( id );
	if ( type == b2_segmentShape || type == b2_chainSegmentShape )
		return 1;
	float length = b2Length( direction );
	if ( length <= 0.0f )
		return 0;
	b2Vec2 past = { (float)point.x + direction.x * ( ME_ENTER / length ), (float)point.y + direction.y * ( ME_ENTER / length ) };
	return strictly_inside( id, past );
}

typedef struct
{
	MeWorld* w;
	int queryFlags;
	b2Vec2 start, direction;
	float lead;
	int shape;
	float fraction;
	b2Vec2 point, normal;
} RayContext;

// Box2D does not report a shape for a ray that starts exactly on its edge. Rays are therefore cast from a little
// before their start (ME_ENTER), to the same end: `lead` is the share of the longer ray that lies before the start,
// and a fraction of the longer ray becomes one of the ray asked for (0 for a surface met at the start).
static float ray_lead( float* x, float* y, float* dx, float* dy )
{
	float length = sqrtf( *dx * *dx + *dy * *dy );
	if ( !( length > 0.0f ) )
		return 0.0f;
	float back = ME_ENTER / length;
	*x -= *dx * back;
	*y -= *dy * back;
	*dx += *dx * back;
	*dy += *dy * back;
	return back / ( 1.0f + back );
}

static float ray_fraction( float fraction, float lead )
{
	float f = ( fraction - lead ) / ( 1.0f - lead );
	return f > 0.0f ? f : 0.0f;
}

static float ray_result( b2ShapeId id, b2Pos point, b2Vec2 normal, float fraction, void* context )
{
	RayContext* c = (RayContext*)context;
	int h = shape_handle( id );
	if ( h < 0 || ray_enters( c->w, h, id, c->start, c->direction, point, normal, c->queryFlags ) == 0 )
		return -1.0f;
	c->shape = c->w->shapes[h].group;
	c->fraction = ray_fraction( fraction, c->lead );
	c->point = ( b2Vec2 ){ (float)point.x, (float)point.y };
	c->normal = normal;
	return fraction;
}

ME_API int me_ray_cast( MeWorld* w, float x, float y, float dx, float dy, uint64_t category, uint64_t mask,
	int queryFlags, float* out5 )
{
	RayContext c = { w, queryFlags, { x, y }, { dx, dy }, 0.0f, -1, 1.0f, { 0.0f, 0.0f }, { 0.0f, 0.0f } };
	c.lead = ray_lead( &x, &y, &dx, &dy );
	b2World_CastRay( w->id, ( b2Pos ){ x, y }, ( b2Vec2 ){ dx, dy }, make_query( category, mask ), ray_result, &c );
	if ( c.shape < 0 )
		return -1;
	out5[0] = c.point.x;
	out5[1] = c.point.y;
	out5[2] = c.normal.x;
	out5[3] = c.normal.y;
	out5[4] = c.fraction;
	return c.shape;
}

typedef struct
{
	MeWorld* w;
	int queryFlags;
	int count;
} OverlapContext;

static bool overlap_result( b2ShapeId id, void* context )
{
	OverlapContext* c = (OverlapContext*)context;
	int h = shape_handle( id );
	if ( h < 0 || is_ignored( c->w, h ) )
		return true;
	int flags = c->w->shapes[h].flags;
	if ( ( flags & ME_SENSOR ) && ( c->queryFlags & ME_QUERY_SENSORS ) == 0 )
		return true;
	if ( ( flags & ME_ONE_WAY ) && ( c->queryFlags & ME_QUERY_PASS_ONE_WAY ) )
		return true;
	c->w->scratch = (int*)grow( c->w->scratch, &c->w->scratchCapacity, c->count + 1, sizeof( int ) );
	c->w->scratch[c->count++] = c->w->shapes[h].group;
	return true;
}

static int compare_int( const void* a, const void* b )
{
	int x = *(const int*)a, y = *(const int*)b;
	return ( x > y ) - ( x < y );
}

static int write_overlaps( MeWorld* w, int count, int* outShapes, int maxShapes );

ME_API int me_overlap_box( MeWorld* w, float minX, float minY, float maxX, float maxY, uint64_t category,
	uint64_t mask, int queryFlags, int* outShapes, int maxShapes )
{
	minX += ME_TOUCH;
	minY += ME_TOUCH;
	maxX -= ME_TOUCH;
	maxY -= ME_TOUCH;
	if ( !( minX < maxX && minY < maxY ) )
		return 0;
	b2Vec2 points[4] = { { minX, minY }, { maxX, minY }, { maxX, maxY }, { minX, maxY } };
	b2ShapeProxy proxy = b2MakeProxy( points, 4, 0.0f );
	OverlapContext c = { w, queryFlags, 0 };
	b2World_OverlapShape( w->id, b2Pos_zero, &proxy, make_query( category, mask ), overlap_result, &c );
	return write_overlaps( w, c.count, outShapes, maxShapes );
}

// ---------------------------------------------------------------------------------------------------- shape queries

// Whether a query with these flags leaves the shape out: sensors unless asked for, and (for overlaps) one-way
// platforms the query passes.
static int query_skips( MeWorld* w, int h, int queryFlags, int skipPassedOneWay )
{
	int flags = w->shapes[h].flags;
	if ( is_ignored( w, h ) || ( ( flags & ME_SENSOR ) && ( queryFlags & ME_QUERY_SENSORS ) == 0 ) )
		return 1;
	return skipPassedOneWay && ( flags & ME_ONE_WAY ) && ( queryFlags & ME_QUERY_PASS_ONE_WAY );
}

static int compare_hit( const void* a, const void* b )
{
	const MeHit* x = (const MeHit*)a;
	const MeHit* y = (const MeHit*)b;
	if ( x->fraction != y->fraction )
		return x->fraction < y->fraction ? -1 : 1;
	return ( x->shape > y->shape ) - ( x->shape < y->shape );
}

typedef struct
{
	MeWorld* w;
	int queryFlags;
	b2Vec2 start, direction;
	float lead;
	int count;
} RayAllContext;

static float ray_all_result( b2ShapeId id, b2Pos point, b2Vec2 normal, float fraction, void* context )
{
	RayAllContext* c = (RayAllContext*)context;
	int h = shape_handle( id );
	if ( h < 0 || ray_enters( c->w, h, id, c->start, c->direction, point, normal, c->queryFlags ) == 0 )
		return -1.0f;
	MeWorld* w = c->w;
	h = w->shapes[h].group;
	fraction = ray_fraction( fraction, c->lead );
	// One hit per handle: the nearest of the Box2D shapes that make it.
	for ( int i = 0; i < c->count; ++i )
	{
		if ( w->hits[i].shape != h )
			continue;
		if ( fraction < w->hits[i].fraction )
			w->hits[i] = ( MeHit ){ h, fraction, { (float)point.x, (float)point.y }, normal };
		return 1.0f;
	}
	w->hits = (MeHit*)grow( w->hits, &w->hitCapacity, c->count + 1, sizeof( MeHit ) );
	w->hits[c->count++] = ( MeHit ){ h, fraction, { (float)point.x, (float)point.y }, normal };
	return 1.0f; // keep going: every shape
}

ME_API int me_ray_cast_all( MeWorld* w, float x, float y, float dx, float dy, uint64_t category, uint64_t mask,
	int queryFlags, int* outShapes, float* outHits5, int maxHits )
{
	RayAllContext c = { w, queryFlags, { x, y }, { dx, dy }, 0.0f, 0 };
	c.lead = ray_lead( &x, &y, &dx, &dy );
	b2World_CastRay( w->id, ( b2Pos ){ x, y }, ( b2Vec2 ){ dx, dy }, make_query( category, mask ), ray_all_result, &c );
	if ( c.count > 1 )
		qsort( w->hits, (size_t)c.count, sizeof( MeHit ), compare_hit );
	for ( int i = 0; i < c.count && i < maxHits; ++i )
	{
		outShapes[i] = w->hits[i].shape;
		outHits5[5 * i] = w->hits[i].point.x;
		outHits5[5 * i + 1] = w->hits[i].point.y;
		outHits5[5 * i + 2] = w->hits[i].normal.x;
		outHits5[5 * i + 3] = w->hits[i].normal.y;
		outHits5[5 * i + 4] = w->hits[i].fraction;
	}
	return c.count;
}

// A query shape (a rounded box: core half extents and a radius) centred at (x, y), shrunk by `shrink` all round.
static b2ShapeProxy query_proxy( float hx, float hy, float radius, float x, float y, float shrink )
{
	b2Vec2 points[4];
	int count;
	if ( radius > 0.0f )
		radius = radius > shrink ? radius - shrink : 0.0f;
	else
	{
		hx = hx > shrink ? hx - shrink : 0.0f;
		hy = hy > shrink ? hy - shrink : 0.0f;
	}
	if ( hx > 0.0f && hy > 0.0f )
	{
		points[0] = ( b2Vec2 ){ x - hx, y - hy };
		points[1] = ( b2Vec2 ){ x + hx, y - hy };
		points[2] = ( b2Vec2 ){ x + hx, y + hy };
		points[3] = ( b2Vec2 ){ x - hx, y + hy };
		count = 4;
	}
	else if ( hx > 0.0f || hy > 0.0f )
	{
		points[0] = ( b2Vec2 ){ x - hx, y - hy };
		points[1] = ( b2Vec2 ){ x + hx, y + hy };
		count = 2;
	}
	else
	{
		points[0] = ( b2Vec2 ){ x, y };
		count = 1;
	}
	return b2MakeProxy( points, count, radius );
}

// Any Box2D shape as a proxy in world space.
static b2ShapeProxy id_proxy( b2ShapeId id )
{
	b2BodyId body = b2Shape_GetBody( id );
	b2Pos origin = b2Body_GetPosition( body );
	b2Transform xf = { { (float)origin.x, (float)origin.y }, b2Body_GetRotation( body ) };
	b2Vec2 points[B2_MAX_POLYGON_VERTICES];
	switch ( b2Shape_GetType( id ) )
	{
		case b2_circleShape:
		{
			b2Circle c = b2Shape_GetCircle( id );
			points[0] = b2TransformPoint( xf, c.center );
			return b2MakeProxy( points, 1, c.radius );
		}
		case b2_capsuleShape:
		{
			b2Capsule c = b2Shape_GetCapsule( id );
			points[0] = b2TransformPoint( xf, c.center1 );
			points[1] = b2TransformPoint( xf, c.center2 );
			return b2MakeProxy( points, 2, c.radius );
		}
		case b2_segmentShape:
		{
			b2Segment s = b2Shape_GetSegment( id );
			points[0] = b2TransformPoint( xf, s.point1 );
			points[1] = b2TransformPoint( xf, s.point2 );
			return b2MakeProxy( points, 2, 0.0f );
		}
		case b2_chainSegmentShape:
		{
			b2ChainSegment s = b2Shape_GetChainSegment( id );
			points[0] = b2TransformPoint( xf, s.segment.point1 );
			points[1] = b2TransformPoint( xf, s.segment.point2 );
			return b2MakeProxy( points, 2, 0.0f );
		}
		default:
		{
			b2Polygon p = b2Shape_GetPolygon( id );
			for ( int i = 0; i < p.count; ++i )
				points[i] = b2TransformPoint( xf, p.vertices[i] );
			return b2MakeProxy( points, p.count, p.radius );
		}
	}
}

typedef struct
{
	MeWorld* w;
	int queryFlags;
	const b2ShapeProxy* proxy; // the proxy that is cast: a box made smaller, a round shape made larger
	float reach;			   // how far the query shape's surface is from that proxy's core
	b2Vec2 translation;
	float bottom; // the query shape's lowest point where the cast starts
	int shape;
	float fraction;
	b2Vec2 point, normal;
} CastContext;

static float cast_result( b2ShapeId id, b2Pos point, b2Vec2 normal, float fraction, void* context )
{
	CastContext* c = (CastContext*)context;
	int h = shape_handle( id );
	if ( h < 0 || query_skips( c->w, h, c->queryFlags, 0 ) )
		return -1.0f;
	b2Vec2 p = { (float)point.x, (float)point.y };
	if ( fraction <= 0.0f )
	{
		// Box2D reports a shape the proxy starts next to as an initial overlap, with no normal. The distance between
		// the two cores tells a shape the query shape touches (hit at once when it moves into it, never when it slides
		// along it or leaves it) from one it overlaps, which is not hit. Shapes that overlap by less than a slop touch.
		b2DistanceInput input;
		input.proxyA = *c->proxy;
		input.proxyB = id_proxy( id );
		input.transform = b2Transform_identity;
		input.useRadii = false;
		b2SimplexCache cache = { 0 };
		b2DistanceOutput output = b2ComputeShapeDistance( &input, &cache, NULL, 0 );
		float gap = output.distance - c->reach - input.proxyB.radius;
		if ( output.distance <= ME_INSIDE || gap < -ME_SLOP )
			return -1.0f;
		if ( b2Dot( c->translation, output.normal ) <= 1e-4f * b2Length( c->translation ) )
			return -1.0f;
		p = b2MulSub( output.pointB, input.proxyB.radius, output.normal );
		normal = b2Neg( output.normal );
		fraction = 0.0f;
	}
	if ( c->w->shapes[h].flags & ME_ONE_WAY )
	{
		if ( ( c->queryFlags & ME_QUERY_PASS_ONE_WAY ) || c->translation.y >= 0.0f || normal.y < 0.7f )
			return -1.0f;
		if ( c->bottom < id_bounds( id ).upperBound.y - ME_EPS )
			return -1.0f; // it started below the platform's top
	}
	h = c->w->shapes[h].group;
	if ( c->shape < 0 || fraction < c->fraction || ( fraction == c->fraction && h < c->shape ) )
	{
		c->shape = h;
		c->fraction = fraction;
		c->point = p;
		c->normal = normal;
	}
	return c->fraction;
}

ME_API int me_shape_cast( MeWorld* w, float hx, float hy, float radius, float x, float y, float dx, float dy,
	uint64_t category, uint64_t mask, int queryFlags, float* out5 )
{
	// Box2D's cast stops when the cores are a slop apart (a box) or a slop less than the radius apart (a round
	// shape). The proxy is the query shape made a slop smaller, or its radius a slop larger, so that it stops where
	// the query shape itself touches.
	b2ShapeProxy proxy;
	float reach;
	if ( radius > 0.0f )
	{
		proxy = query_proxy( hx, hy, radius + ME_SLOP, x, y, 0.0f );
		reach = radius;
	}
	else
	{
		proxy = query_proxy( hx, hy, 0.0f, x, y, ME_CAST_SHRINK );
		reach = ME_CAST_SHRINK;
	}
	CastContext c = { w, queryFlags, &proxy, reach, { dx, dy }, y - hy - radius, -1, 1.0f, { 0.0f, 0.0f }, { 0.0f, 0.0f } };
	b2World_CastShape( w->id, b2Pos_zero, &proxy, c.translation, make_query( category, mask ), cast_result, &c );
	if ( c.shape < 0 )
		return -1;
	out5[0] = c.point.x;
	out5[1] = c.point.y;
	out5[2] = c.normal.x;
	out5[3] = c.normal.y;
	out5[4] = c.fraction;
	return c.shape;
}

// The handles an overlap callback gathered in the scratch buffer, in handle order and once each.
static int write_overlaps( MeWorld* w, int count, int* outShapes, int maxShapes )
{
	if ( count > 1 )
		qsort( w->scratch, (size_t)count, sizeof( int ), compare_int );
	int unique = 0;
	for ( int i = 0; i < count; ++i )
	{
		if ( i > 0 && w->scratch[i] == w->scratch[i - 1] )
			continue;
		if ( unique < maxShapes )
			outShapes[unique] = w->scratch[i];
		unique += 1;
	}
	return unique;
}

ME_API int me_overlap_shape( MeWorld* w, float hx, float hy, float radius, float x, float y, uint64_t category,
	uint64_t mask, int queryFlags, int* outShapes, int maxShapes )
{
	if ( radius <= ME_TOUCH && ( hx <= ME_TOUCH || hy <= ME_TOUCH ) )
		return 0;
	b2ShapeProxy proxy = query_proxy( hx, hy, radius, x, y, ME_TOUCH );
	OverlapContext c = { w, queryFlags, 0 };
	b2World_OverlapShape( w->id, b2Pos_zero, &proxy, make_query( category, mask ), overlap_result, &c );
	return write_overlaps( w, c.count, outShapes, maxShapes );
}

typedef struct
{
	MeWorld* w;
	int queryFlags;
	b2Pos point;
	int count;
} PointContext;

static bool point_result( b2ShapeId id, void* context )
{
	PointContext* c = (PointContext*)context;
	int h = shape_handle( id );
	if ( h < 0 || query_skips( c->w, h, c->queryFlags, 1 ) || strictly_inside( id, ( b2Vec2 ){ (float)c->point.x, (float)c->point.y } ) == 0 )
		return true;
	c->w->scratch = (int*)grow( c->w->scratch, &c->w->scratchCapacity, c->count + 1, sizeof( int ) );
	c->w->scratch[c->count++] = c->w->shapes[h].group;
	return true;
}

ME_API int me_overlap_point( MeWorld* w, float x, float y, uint64_t category, uint64_t mask, int queryFlags,
	int* outShapes, int maxShapes )
{
	PointContext c = { w, queryFlags, { x, y }, 0 };
	b2AABB box = { { x - ME_EPS, y - ME_EPS }, { x + ME_EPS, y + ME_EPS } };
	b2World_OverlapAABB( w->id, b2Pos_zero, box, make_query( category, mask ), point_result, &c );
	return write_overlaps( w, c.count, outShapes, maxShapes );
}

typedef struct
{
	MeWorld* w;
	int queryFlags;
	b2Pos point;
	int shape;
	float distance;
	b2Vec2 nearest;
	int raw; // the handle found, before it stands for its group
} ClosestContext;

static bool closest_result( b2ShapeId id, void* context )
{
	ClosestContext* c = (ClosestContext*)context;
	int h = shape_handle( id );
	if ( h < 0 || query_skips( c->w, h, c->queryFlags, 1 ) )
		return true;
	b2Vec2 target = { (float)c->point.x, (float)c->point.y };
	b2Vec2 nearest = target;
	float distance = 0.0f;
	if ( strictly_inside( id, target ) == 0 )
	{
		b2Pos q = b2Shape_GetClosestPoint( id, c->point );
		nearest = ( b2Vec2 ){ (float)q.x, (float)q.y };
		distance = b2Distance( nearest, target );
	}
	// At the same distance the lowest handle wins (of a tile shape's two, the solid one).
	if ( distance > c->distance || ( distance == c->distance && c->shape >= 0 && h >= c->raw ) )
		return true;
	c->raw = h;
	c->shape = c->w->shapes[h].group;
	c->distance = distance;
	c->nearest = nearest;
	return true;
}

ME_API int me_closest_point( MeWorld* w, float x, float y, float maxDistance, uint64_t category, uint64_t mask,
	int queryFlags, float* out3 )
{
	ClosestContext c = { w, queryFlags, { x, y }, -1, maxDistance, { 0.0f, 0.0f }, -1 };
	b2AABB box = { { x - maxDistance, y - maxDistance }, { x + maxDistance, y + maxDistance } };
	b2World_OverlapAABB( w->id, b2Pos_zero, box, make_query( category, mask ), closest_result, &c );
	if ( c.shape < 0 )
		return -1;
	out3[0] = c.nearest.x;
	out3[1] = c.nearest.y;
	out3[2] = c.distance;
	return c.shape;
}

// ---------------------------------------------------------------------------------------------------- moves

typedef struct
{
	int shape;
	b2Vec2 normal;
} Contact;

typedef struct
{
	Contact items[ME_MAX_PLANES * 2];
	int count, total;
} Contacts;

static void add_contact( Contacts* list, int shape, b2Vec2 normal )
{
	for ( int i = 0; i < list->count; ++i )
		if ( list->items[i].shape == shape && list->items[i].normal.x == normal.x && list->items[i].normal.y == normal.y )
			return;
	list->total += 1;
	if ( list->count < (int)( sizeof( list->items ) / sizeof( list->items[0] ) ) )
		list->items[list->count++] = ( Contact ){ shape, normal };
}

// One axis of the box mover: a cast of the moved shape along x or y.
typedef struct
{
	MeWorld* w;
	int body, queryFlags;
	int axis;	  // 0: x, 1: y
	float dir;	  // +1 or -1 along the axis
	b2AABB box;	  // the moved shape's bounds where the cast starts
	int closest;  // nearest blocking shape, or -1
	float fraction;
	Contacts* touching; // probe: every blocking shape, not only the nearest
} AxisCast;

// Whether a shape the cast reached blocks it. A shape Box2D reports at fraction 0 is within the slop at the start: it
// blocks only when it lies ahead along the axis and level with the box across it (neither alongside nor already
// overlapping it, which never block).
static int axis_blocks( AxisCast* c, b2ShapeId id, int h, float fraction )
{
	MeShape* s = c->w->shapes + h;
	if ( s->body == c->body || ( s->flags & ME_SENSOR ) || is_ignored( c->w, h ) )
		return 0;
	b2AABB a = id_bounds( id );
	const b2AABB* m = &c->box;
	if ( s->flags & ME_ONE_WAY )
	{
		if ( ( c->queryFlags & ME_QUERY_PASS_ONE_WAY ) || c->axis != 1 || c->dir > 0.0f )
			return 0;
		if ( m->lowerBound.y < a.upperBound.y - ME_EPS )
			return 0; // it started below the platform's top
	}
	if ( fraction > 0.0f )
		return 1;
	float across = c->axis == 0 ? fmaxf( a.lowerBound.y - m->upperBound.y, m->lowerBound.y - a.upperBound.y )
								: fmaxf( a.lowerBound.x - m->upperBound.x, m->lowerBound.x - a.upperBound.x );
	if ( across >= -ME_EPS )
		return 0;
	float ahead;
	if ( c->axis == 0 )
		ahead = c->dir > 0.0f ? a.lowerBound.x - m->upperBound.x : m->lowerBound.x - a.upperBound.x;
	else
		ahead = c->dir > 0.0f ? a.lowerBound.y - m->upperBound.y : m->lowerBound.y - a.upperBound.y;
	return ahead >= -ME_EPS;
}

static float axis_result( b2ShapeId id, b2Pos point, b2Vec2 normal, float fraction, void* context )
{
	(void)point;
	(void)normal;
	AxisCast* c = (AxisCast*)context;
	int h = shape_handle( id );
	if ( h < 0 || axis_blocks( c, id, h, fraction ) == 0 )
		return -1.0f;
	b2Vec2 n = c->axis == 0 ? ( b2Vec2 ){ -c->dir, 0.0f } : ( b2Vec2 ){ 0.0f, -c->dir };
	if ( c->touching != NULL )
	{
		add_contact( c->touching, h, n );
		return 1.0f; // keep going: every touching shape
	}
	if ( fraction < c->fraction || c->closest < 0 )
	{
		c->closest = h;
		c->fraction = fraction;
	}
	return fraction;
}

static b2ShapeProxy shape_proxy( MeWorld* w, int shape, b2Vec2 position, b2Rot rotation )
{
	b2ShapeId id = w->shapes[shape].id;
	b2Transform xf = { position, rotation };
	b2Vec2 points[B2_MAX_POLYGON_VERTICES];
	if ( w->shapes[shape].kind == ME_CAPSULE )
	{
		b2Capsule c = b2Shape_GetCapsule( id );
		points[0] = b2TransformPoint( xf, c.center1 );
		points[1] = b2TransformPoint( xf, c.center2 );
		return b2MakeProxy( points, 2, c.radius );
	}
	if ( w->shapes[shape].kind == ME_CIRCLE )
	{
		b2Circle c = b2Shape_GetCircle( id );
		points[0] = b2TransformPoint( xf, c.center );
		return b2MakeProxy( points, 1, c.radius );
	}
	b2Polygon p = b2Shape_GetPolygon( id );
	for ( int i = 0; i < p.count; ++i )
		points[i] = b2TransformPoint( xf, p.vertices[i] );
	return b2MakeProxy( points, p.count, p.radius );
}

static b2AABB proxy_bounds( const b2ShapeProxy* p )
{
	b2AABB box = { { FLT_MAX, FLT_MAX }, { -FLT_MAX, -FLT_MAX } };
	for ( int i = 0; i < p->count; ++i )
	{
		box.lowerBound = b2Min( box.lowerBound, p->points[i] );
		box.upperBound = b2Max( box.upperBound, p->points[i] );
	}
	b2Vec2 r = { p->radius, p->radius };
	box.lowerBound = b2Sub( box.lowerBound, r );
	box.upperBound = b2Add( box.upperBound, r );
	return box;
}

// Casts the shape (at position) along one axis by distance d (signed); returns the distance it can travel.
static float axis_move( MeWorld* w, int body, int shape, b2Vec2 position, b2Rot rotation, int axis, float d,
	uint64_t category, uint64_t mask, int queryFlags, Contacts* contacts )
{
	float dir = d > 0.0f ? 1.0f : -1.0f;
	float length = fabsf( d ) + ME_BACKOFF;
	b2ShapeProxy proxy = shape_proxy( w, shape, position, rotation );
	AxisCast c = { w, body, queryFlags, axis, dir, proxy_bounds( &proxy ), -1, 1.0f, NULL };
	b2Vec2 translation = axis == 0 ? ( b2Vec2 ){ dir * length, 0.0f } : ( b2Vec2 ){ 0.0f, dir * length };
	b2World_CastShape( w->id, b2Pos_zero, &proxy, translation, make_query( category, mask ), axis_result, &c );
	if ( c.closest < 0 )
		return d;
	float travel = c.fraction * length - ME_BACKOFF;
	if ( travel < 0.0f )
		travel = 0.0f;
	if ( travel > fabsf( d ) )
		travel = fabsf( d );
	add_contact( contacts, c.closest, axis == 0 ? ( b2Vec2 ){ -dir, 0.0f } : ( b2Vec2 ){ 0.0f, -dir } );
	return dir * travel;
}

// The surfaces within the skin of the shape at position, in the four axis directions.
static void probe_contacts( MeWorld* w, int body, int shape, b2Vec2 position, b2Rot rotation, uint64_t category,
	uint64_t mask, int queryFlags, Contacts* contacts )
{
	b2ShapeProxy proxy = shape_proxy( w, shape, position, rotation );
	b2AABB box = proxy_bounds( &proxy );
	static const float dirs[4][2] = { { 0.0f, -1.0f }, { 0.0f, 1.0f }, { -1.0f, 0.0f }, { 1.0f, 0.0f } };
	for ( int i = 0; i < 4; ++i )
	{
		int axis = dirs[i][0] != 0.0f ? 0 : 1;
		float dir = axis == 0 ? dirs[i][0] : dirs[i][1];
		AxisCast c = { w, body, queryFlags, axis, dir, box, -1, 1.0f, contacts };
		b2Vec2 translation = { dirs[i][0] * ME_PROBE, dirs[i][1] * ME_PROBE };
		b2World_CastShape( w->id, b2Pos_zero, &proxy, translation, make_query( category, mask ), axis_result, &c );
	}
}

static b2Vec2 move_box( MeWorld* w, int body, int shape, b2Vec2 p, b2Rot q, float dx, float dy, uint64_t category,
	uint64_t mask, int queryFlags, Contacts* contacts )
{
	if ( dx != 0.0f )
		p.x += axis_move( w, body, shape, p, q, 0, dx, category, mask, queryFlags, contacts );
	if ( dy != 0.0f )
		p.y += axis_move( w, body, shape, p, q, 1, dy, category, mask, queryFlags, contacts );
	probe_contacts( w, body, shape, p, q, category, mask, queryFlags, contacts );
	return p;
}

// The capsule mover: Box2D's own algorithm (its "Mover" sample) with the layer's rules for sensors, the body's own
// shapes and one-way platforms applied to the planes and to the cast.
typedef struct
{
	MeWorld* w;
	int body, queryFlags;
	float dy;
	float bottom; // the capsule's lowest point where the move started
	b2CollisionPlane planes[ME_MAX_PLANES];
	int shapes[ME_MAX_PLANES];
	int count;
} PlaneSet;

static int mover_ignores( MeWorld* w, b2ShapeId id, int h, int body, int queryFlags, float dy, float bottom, b2Vec2 normal )
{
	MeShape* s = w->shapes + h;
	if ( s->body == body || ( s->flags & ME_SENSOR ) || is_ignored( w, h ) )
		return 1;
	if ( s->flags & ME_ONE_WAY )
	{
		if ( ( queryFlags & ME_QUERY_PASS_ONE_WAY ) || dy > 0.0f || normal.y < 0.7f )
			return 1;
		b2AABB a = id_bounds( id );
		if ( bottom < a.upperBound.y - ME_SLOP )
			return 1; // it started below the platform's top
	}
	return 0;
}

// The outward normal of the chain segment from a to b (chains keep the solid on their left).
static b2Vec2 segment_normal( b2Vec2 a, b2Vec2 b )
{
	b2Vec2 d = b2Sub( b, a );
	return b2Normalize( ( b2Vec2 ){ d.y, -d.x } );
}

// Whether a plane the mover found on a chain segment is a surface of the chain. A capsule that has sunk a little into
// one segment can touch the end of the next one from the side; Box2D then gives a plane that faces along the surface,
// which is not there for a body outside the chain (its own collision uses the neighbours, the ghost points, to drop
// it). A plane is kept when it faces the way the segment does, or lies between the segment's normal and that of the
// neighbour it shares the touched end with, where the two make an outer corner.
static int chain_plane_is_surface( b2ShapeId id, b2Vec2 normal )
{
	b2ChainSegment s = b2Shape_GetChainSegment( id );
	b2Rot q = b2Body_GetRotation( b2Shape_GetBody( id ) );
	b2Vec2 own = b2RotateVector( q, segment_normal( s.segment.point1, s.segment.point2 ) );
	if ( b2Dot( normal, own ) > 0.999f )
		return 1;
	b2Vec2 before = b2RotateVector( q, segment_normal( s.ghost1, s.segment.point1 ) );
	b2Vec2 after = b2RotateVector( q, segment_normal( s.segment.point2, s.ghost2 ) );
	// At the first end the surface turns from `before` to `own`, at the second from `own` to `after`; both turn
	// counter-clockwise at an outer corner (the chain goes counter-clockwise round the solid).
	const float slack = 0.02f;
	if ( b2Cross( before, own ) > 0.0f && b2Cross( before, normal ) >= -slack && b2Cross( normal, own ) >= -slack && b2Dot( normal, b2Add( before, own ) ) > 0.0f )
		return 1;
	if ( b2Cross( own, after ) > 0.0f && b2Cross( own, normal ) >= -slack && b2Cross( normal, after ) >= -slack && b2Dot( normal, b2Add( own, after ) ) > 0.0f )
		return 1;
	return 0;
}

static bool plane_result( b2ShapeId id, const b2PlaneResult* result, void* context )
{
	PlaneSet* set = (PlaneSet*)context;
	int h = shape_handle( id );
	if ( h < 0 || mover_ignores( set->w, id, h, set->body, set->queryFlags, set->dy, set->bottom, result->plane.normal ) )
		return true;
	if ( b2Shape_GetType( id ) == b2_chainSegmentShape && chain_plane_is_surface( id, result->plane.normal ) == 0 )
		return true;
	if ( set->count < ME_MAX_PLANES )
	{
		set->planes[set->count] = ( b2CollisionPlane ){ result->plane, FLT_MAX, 0.0f, true };
		set->shapes[set->count] = h;
		set->count += 1;
	}
	return true;
}

typedef struct
{
	MeWorld* w;
	int body, queryFlags;
	float dy, bottom;
	float fraction;
} MoverCast;

static float mover_cast_result( b2ShapeId id, b2Pos point, b2Vec2 normal, float fraction, void* context )
{
	(void)point;
	MoverCast* c = (MoverCast*)context;
	int h = shape_handle( id );
	// Like b2World_CastMover: shapes the capsule already touches are the planes' business, not the cast's.
	if ( h < 0 || fraction <= 0.0f )
		return -1.0f;
	if ( mover_ignores( c->w, id, h, c->body, c->queryFlags, c->dy, c->bottom, normal ) )
		return -1.0f;
	if ( fraction < c->fraction )
		c->fraction = fraction;
	return fraction;
}

static b2Vec2 move_capsule( MeWorld* w, int body, int shape, b2Vec2 p, float dx, float dy, uint64_t category,
	uint64_t mask, int queryFlags, Contacts* contacts )
{
	b2Capsule local = b2Shape_GetCapsule( w->shapes[shape].id );
	b2Vec2 target = { p.x + dx, p.y + dy };
	b2QueryFilter filter = make_query( category, mask );
	float bottom = fminf( local.center1.y, local.center2.y ) - local.radius + p.y;
	PlaneSet set;
	set.w = w;
	set.body = body;
	set.queryFlags = queryFlags;
	set.dy = dy;
	set.bottom = bottom;
	for ( int iteration = 0; iteration < ME_MOVER_ITERATIONS; ++iteration )
	{
		set.count = 0;
		b2Capsule mover = { b2Add( p, local.center1 ), b2Add( p, local.center2 ), local.radius };
		b2World_CollideMover( w->id, b2Pos_zero, &mover, filter, plane_result, &set );
		b2PlaneSolverResult solved = b2SolvePlanes( b2Sub( target, p ), set.planes, set.count );
		b2Vec2 points[2] = { mover.center1, mover.center2 };
		b2ShapeProxy proxy = b2MakeProxy( points, 2, mover.radius );
		MoverCast cast = { w, body, queryFlags, dy, bottom, 1.0f };
		b2World_CastShape( w->id, b2Pos_zero, &proxy, solved.delta, filter, mover_cast_result, &cast );
		b2Vec2 delta = b2MulSV( cast.fraction, solved.delta );
		p = b2Add( p, delta );
		for ( int i = 0; i < set.count; ++i )
			add_contact( contacts, set.shapes[i], set.planes[i].plane.normal );
		if ( b2LengthSquared( delta ) < ME_SLOP * ME_SLOP )
			break;
	}
	return p;
}

ME_API int me_move( MeWorld* w, int body, int shape, float dx, float dy, uint64_t category, uint64_t mask,
	int queryFlags, float* outXY2, int* outShapes, float* outNormals, int maxContacts )
{
	b2BodyId id = w->bodies[body].id;
	b2Pos start = b2Body_GetPosition( id );
	b2Rot q = b2Body_GetRotation( id );
	b2Vec2 p = { (float)start.x, (float)start.y };
	Contacts contacts = { 0 };
	if ( w->shapes[shape].kind == ME_CAPSULE )
		p = move_capsule( w, body, shape, p, dx, dy, category, mask, queryFlags, &contacts );
	else
		p = move_box( w, body, shape, p, q, dx, dy, category, mask, queryFlags, &contacts );
	b2Body_SetTransform( id, ( b2Pos ){ p.x, p.y }, q );
	outXY2[0] = p.x;
	outXY2[1] = p.y;
	for ( int i = 0; i < contacts.count && i < maxContacts; ++i )
	{
		outShapes[i] = contacts.items[i].shape;
		outNormals[2 * i] = contacts.items[i].normal.x;
		outNormals[2 * i + 1] = contacts.items[i].normal.y;
	}
	return contacts.count;
}

// ---------------------------------------------------------------------------------------------------- events

// A visitor the contract lets sensors see: a live non-sensor shape of a kinematic or dynamic body.
static int visitor_seen( MeWorld* w, int h )
{
	return h >= 0 && ( w->shapes[h].flags & ME_SENSOR ) == 0 && w->bodies[w->shapes[h].body].type != ME_STATIC;
}

ME_API int me_sensor_events( MeWorld* w, int* outBegin, int maxBegin, int* outEnd, int maxEnd, int* outEndCount )
{
	b2SensorEvents e = b2World_GetSensorEvents( w->id );
	int begins = 0, ends = 0;
	for ( int i = 0; i < e.beginCount; ++i )
	{
		int sensor = shape_handle( e.beginEvents[i].sensorShapeId ), visitor = shape_handle( e.beginEvents[i].visitorShapeId );
		if ( sensor < 0 || visitor_seen( w, visitor ) == 0 )
			continue;
		if ( begins < maxBegin )
		{
			outBegin[2 * begins] = sensor;
			outBegin[2 * begins + 1] = visitor;
		}
		begins += 1;
	}
	for ( int i = 0; i < e.endCount; ++i )
	{
		int sensor = shape_handle( e.endEvents[i].sensorShapeId ), visitor = shape_handle( e.endEvents[i].visitorShapeId );
		if ( sensor >= 0 && visitor >= 0 && visitor_seen( w, visitor ) == 0 )
			continue;
		if ( ends < maxEnd )
		{
			outEnd[2 * ends] = sensor;
			outEnd[2 * ends + 1] = visitor;
		}
		ends += 1;
	}
	*outEndCount = ends;
	return begins;
}

// The middle of a manifold's points, a world point (anchors are relative to body A's centre of mass).
static b2Vec2 manifold_point( b2ShapeId shapeA, const b2Manifold* m, int index )
{
	b2Pos centre = b2Body_GetWorldCenter( b2Shape_GetBody( shapeA ) );
	b2Vec2 c = { (float)centre.x, (float)centre.y };
	if ( index >= 0 )
		return b2Add( c, m->points[index].anchorA );
	if ( m->pointCount == 0 )
		return c;
	b2Vec2 sum = b2Vec2_zero;
	for ( int i = 0; i < m->pointCount; ++i )
		sum = b2Add( sum, m->points[i].anchorA );
	return b2Add( c, b2MulSV( 1.0f / (float)m->pointCount, sum ) );
}

ME_API int me_contact_events( MeWorld* w, int* outBegin, float* outBegin4, int maxBegin, int* outEnd, int maxEnd,
	int* outEndCount )
{
	b2ContactEvents e = b2World_GetContactEvents( w->id );
	int begins = 0;
	for ( int i = 0; i < e.beginCount; ++i )
	{
		const b2ContactBeginTouchEvent* ev = e.beginEvents + i;
		int a = shape_handle( ev->shapeIdA ), b = shape_handle( ev->shapeIdB );
		if ( a < 0 || b < 0 )
			continue;
		if ( begins < maxBegin )
		{
			b2Vec2 n = { 0.0f, 0.0f }, p = { 0.0f, 0.0f };
			if ( b2Contact_IsValid( ev->contactId ) )
			{
				b2ContactData data = b2Contact_GetData( ev->contactId );
				n = data.manifold.normal;
				p = manifold_point( data.shapeIdA, &data.manifold, -1 );
				if ( shape_handle( data.shapeIdA ) != a )
					n = b2Neg( n );
			}
			outBegin[2 * begins] = a;
			outBegin[2 * begins + 1] = b;
			outBegin4[4 * begins] = n.x;
			outBegin4[4 * begins + 1] = n.y;
			outBegin4[4 * begins + 2] = p.x;
			outBegin4[4 * begins + 3] = p.y;
		}
		begins += 1;
	}
	int ends = e.endCount;
	for ( int i = 0; i < e.endCount && i < maxEnd; ++i )
	{
		outEnd[2 * i] = shape_handle( e.endEvents[i].shapeIdA );
		outEnd[2 * i + 1] = shape_handle( e.endEvents[i].shapeIdB );
	}
	*outEndCount = ends;
	return begins;
}

ME_API void me_world_set_impact_speed( MeWorld* w, float speed )
{
	b2World_SetHitEventThreshold( w->id, speed );
}

ME_API int me_impact_events( MeWorld* w, int* outShapes, float* out6, int maxImpacts )
{
	b2ContactEvents e = b2World_GetContactEvents( w->id );
	int count = 0;
	for ( int i = 0; i < e.hitCount; ++i )
	{
		const b2ContactHitEvent* ev = e.hitEvents + i;
		int a = shape_handle( ev->shapeIdA ), b = shape_handle( ev->shapeIdB );
		if ( a < 0 || b < 0 )
			continue;
		if ( count < maxImpacts )
		{
			float impulse = 0.0f;
			if ( b2Contact_IsValid( ev->contactId ) )
			{
				b2ContactData data = b2Contact_GetData( ev->contactId );
				for ( int k = 0; k < data.manifold.pointCount; ++k )
					impulse += data.manifold.points[k].totalNormalImpulse;
			}
			outShapes[2 * count] = a;
			outShapes[2 * count + 1] = b;
			out6[6 * count] = (float)ev->point.x;
			out6[6 * count + 1] = (float)ev->point.y;
			out6[6 * count + 2] = ev->normal.x;
			out6[6 * count + 3] = ev->normal.y;
			out6[6 * count + 4] = ev->approachSpeed;
			out6[6 * count + 5] = impulse;
		}
		count += 1;
	}
	return count;
}

ME_API int me_body_contacts( MeWorld* w, int body, int* outShapes, float* out6, int maxPoints )
{
	if ( is_live_body( w, body ) == 0 )
		return 0;
	b2BodyId id = w->bodies[body].id;
	int capacity = b2Body_GetContactCapacity( id );
	if ( capacity <= 0 )
		return 0;
	w->contacts = (b2ContactData*)grow( w->contacts, &w->contactCapacity, capacity, sizeof( b2ContactData ) );
	int contacts = b2Body_GetContactData( id, w->contacts, capacity );
	int count = 0;
	for ( int i = 0; i < contacts; ++i )
	{
		const b2ContactData* data = w->contacts + i;
		int a = shape_handle( data->shapeIdA ), b = shape_handle( data->shapeIdB );
		if ( a < 0 || b < 0 )
			continue;
		// The normal goes from shape A to shape B: seen from this body it points from the other shape to its own.
		int own = w->shapes[a].body == body ? a : b;
		float sign = own == a ? -1.0f : 1.0f;
		for ( int k = 0; k < data->manifold.pointCount; ++k )
		{
			if ( count < maxPoints )
			{
				b2Vec2 p = manifold_point( data->shapeIdA, &data->manifold, k );
				outShapes[2 * count] = own;
				outShapes[2 * count + 1] = own == a ? b : a;
				out6[6 * count] = p.x;
				out6[6 * count + 1] = p.y;
				out6[6 * count + 2] = sign * data->manifold.normal.x;
				out6[6 * count + 3] = sign * data->manifold.normal.y;
				out6[6 * count + 4] = data->manifold.points[k].separation;
				out6[6 * count + 5] = data->manifold.points[k].totalNormalImpulse;
			}
			count += 1;
		}
	}
	return count;
}
