using System.Linq;
using Wire.E2;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// core/ranger.lua on the shared <see cref="GameScene"/>. The chip entity stands at the origin with its up pointing to
/// +z and no rotation. FakeWorld answers every trace with <see cref="Hit"/> unless a test installs TraceFn.
/// </summary>
public class RangerLibTests
{
	static TraceResult Hit( GameScene sc ) => new()
	{
		Hit = true, Entity = sc.Prop, Fraction = 0.25, HitPos = new Vec3( 0, 0, 25 ), HitNormal = new Vec3( 0, 0, -1 ),
		StartPos = new Vec3( 0, 0, 0 ), HitNonWorld = true, HitSky = true, MatType = 67, HitGroup = 2, HitTexture = "tex",
		FractionLeftSolid = 0.5, PhysicsBone = 3, Normal = new Vec3( 0, 0, 1 ),
	};

	public static readonly TheoryData<string, string, string> Cases = new()
	{
		{ "number operator_is(ranger this)", "local A = ranger(10) local B = noranger() S = (A ? \"y\" : \"n\") + (B ? \"y\" : \"n\")", "yn" },
		{ "void rangerPersist(persist)", "rangerPersist(1) rangerHitWater(1) S = rangerFlags()", "we" },
		{ "void rangerReset()", "rangerIgnoreWorld(1) rangerReset() S = rangerFlags()", "e" },
		{ "string rangerFlags()", "S = rangerFlags()", "e" },
		{ "void rangerFlags(string flags)", "rangerFlags(\"IWz\") S = rangerFlags()", "iwz" },
		{ "void rangerHitWater(hitwater)", "rangerHitWater(5) S = rangerFlags()", "we" },
		{ "void rangerHitEntities(hitentities)", "rangerHitEntities(0) S = \"[\" + rangerFlags() + \"]\"", "[]" },
		{ "void rangerIgnoreWorld(ignoreworld)", "rangerIgnoreWorld(1) S = rangerFlags()", "ie" },
		{ "void rangerDefaultZero(defaultzero)", "rangerDefaultZero(1) S = rangerFlags()", "ez" },
		{ "void rangerWhitelist(whitelistmode)", "rangerWhitelist(1) S = rangerFlags()", "ev" },
		{ "void rangerFilter(entity ent)", "rangerFilter(P) rangerFilter(P) rangerFilter(N) S = \"\" + ranger(1):hit()", "1" },
		{ "void rangerFilter(array filter)", "rangerFilter(array(P, F)) S = \"\" + ranger(1):hit()", "1" },
		{ "ranger noranger()", "!S = \"\" + noranger():hit()", "error: Invalid ranger!" },
		{ "ranger entity:eyeTrace()", "S = toString(B:eyeTrace():entity()) + toString(P:eyeTrace():entity())", "Entity [21][prop_physics](null)" },
		{ "ranger entity:eyeTraceCursor()", "S = toString(B:eyeTraceCursor():entity())", "Entity [21][prop_physics]" },
		{ "ranger ranger(distance)", "S = \"\" + ranger(100):distance()", "25" },
		{ "ranger ranger(distance, xskew, yskew)", "S = \"\" + ranger(100, 1, 2):distance()", "25" },
		{ "ranger ranger(entity ent, distance)", "S = \"\" + ranger(P, 100):distance() + \"/\" + ranger(N, 100):hit()", "25/0" },
		{ "ranger rangerAngle(distance, xangle, yangle)", "S = \"\" + rangerAngle(100, 10, 20):distance()", "25" },
		{ "ranger rangerOffset(vector from, vector to)", "S = \"\" + rangerOffset(vec(1,2,3), vec(4,5,6)):distance()", "25" },
		{ "ranger rangerOffset(distance, vector from, vector direction)", "S = \"\" + rangerOffset(10, vec(1,2,3), vec(0,0,5)):distance()", "25" },
		{ "number ranger:distance()", "S = \"\" + ranger(1):distance()", "25" },
		{ "vector ranger:position()", "S = \"\" + ranger(1):position()", "vec(0,0,25)" },
		{ "vector ranger:pos()", "S = \"\" + ranger(1):pos()", "vec(0,0,25)" },
		{ "entity ranger:entity()", "S = toString(ranger(1):entity())", "Entity [21][prop_physics]" },
		{ "number ranger:hit()", "S = \"\" + ranger(1):hit()", "1" },
		{ "vector ranger:hitNormal()", "S = \"\" + ranger(1):hitNormal()", "vec(0,0,-1)" },
		{ "number ranger:fraction()", "S = \"\" + ranger(1):fraction()", "0.25" },
		{ "number ranger:hitWorld()", "S = \"\" + ranger(1):hitWorld()", "0" },
		{ "number ranger:hitSky()", "S = \"\" + ranger(1):hitSky()", "1" },
		{ "vector ranger:positionLeftSolid()", "S = \"\" + ranger(1):positionLeftSolid()", "vec(0,0,0)" },
		{ "number ranger:distanceLeftSolid()", "S = \"\" + ranger(1):distanceLeftSolid()", "0" },
		{ "number ranger:fractionLeftSolid()", "S = \"\" + ranger(1):fractionLeftSolid()", "0.5" },
		{ "number ranger:startSolid()", "S = \"\" + ranger(1):startSolid()", "0" },
		{ "string ranger:matType()", "S = ranger(1):matType()", "concrete" },
		{ "string ranger:hitGroup()", "S = ranger(1):hitGroup()", "chest" },
		{ "string ranger:hitTexture()", "S = ranger(1):hitTexture()", "tex" },
		{ "table ranger:toTable()", "local T = ranger(1):toTable() S = T[\"Fraction\", number] + \"/\" + T[\"HitTexture\", string] + \"/\" + T[\"Hit\", number] + \"/\" + T:count()", "0.25/tex/1/19" },
		{ "ranger rangerHull( number distance, vector size )", "S = \"\" + rangerHull(10, vec(2,4,6)):hit()", "1" },
		{ "ranger rangerHull(distance, vector mins, vector maxs)", "S = \"\" + rangerHull(10, vec(-1,-1,-1), vec(1,1,1)):hit()", "1" },
		{ "ranger rangerHull(distance, xskew, yskew, vector size)", "S = \"\" + rangerHull(10, 1, 1, vec(2,4,6)):hit()", "1" },
		{ "ranger rangerHull(distance, xskew, yskew, vector mins, vector maxs)", "S = \"\" + rangerHull(10, 1, 1, vec(-1,-1,-1), vec(1,1,1)):hit()", "1" },
		{ "ranger rangerAngleHull(distance, xangle, yangle, vector size)", "S = \"\" + rangerAngleHull(10, 1, 1, vec(2,4,6)):hit()", "1" },
		{ "ranger rangerAngleHull(distance, xangle, yangle, vector mins, vector maxs)", "S = \"\" + rangerAngleHull(10, 1, 1, vec(-1,-1,-1), vec(1,1,1)):hit()", "1" },
		{ "ranger rangerOffsetHull( vector startpos, vector endpos, vector size )", "S = \"\" + rangerOffsetHull(vec(0,0,0), vec(0,0,9), vec(2,4,6)):hit()", "1" },
		{ "ranger rangerOffsetHull( vector startpos, vector endpos, vector mins, vector maxs )", "S = \"\" + rangerOffsetHull(vec(0,0,0), vec(0,0,9), vec(-1,-1,-1), vec(1,1,1)):hit()", "1" },
		{ "ranger rangerOffsetHull( number distance, vector startpos, vector direction, vector size )", "S = \"\" + rangerOffsetHull(10, vec(0,0,0), vec(0,0,1), vec(2,4,6)):hit()", "1" },
		{ "ranger rangerOffsetHull( number distance, vector startpos, vector direction, vector mins, vector maxs )", "S = \"\" + rangerOffsetHull(10, vec(0,0,0), vec(0,0,1), vec(-1,-1,-1), vec(1,1,1)):hit()", "1" },
		{ "ranger rangerOffsetHull(entity ent, vector from, vector to)", "S = \"\" + rangerOffsetHull(V, vec(0,0,0), vec(0,0,9)):hit() + \"/\" + rangerOffsetHull(N, vec(0,0,0), vec(0,0,9)):hit()", "1/0" },
	};

	TraceData Only( GameScene sc ) => sc.World.Traces.Single().Data;

	[Fact]
	public void LineStartsAtTheChipAndGoesUp()
	{
		var sc = new GameScene();
		sc.Run( "ranger(100)" );
		var (kind, d) = sc.World.Traces.Single();
		Assert.Equal( "line", kind );
		Assert.Equal( new Vec3( 0, 0, 0 ), d.Start );
		Assert.Equal( new Vec3( 0, 0, 100 ), d.EndPos );
		Assert.True( d.Filter!.Count == 1 && d.Filter[0].ClassName == "gmod_wire_gate" );
		Assert.False( d.Whitelist ); Assert.False( d.IgnoreWorld ); Assert.Null( d.Mask );
	}

	[Fact]
	public void SkewAndAngleEndpoints()
	{
		var sc = new GameScene();
		sc.Run( "ranger(10, 3, 4) rangerAngle(10, 90, 0)" );
		// skew: normalize(4, -3, 1) * 10 = (4, -3, 1) * 10 / sqrt(26)
		double k = 10 / System.Math.Sqrt( 26 );
		var a = sc.World.Traces[0].Data.EndPos;
		Assert.Equal( 4 * k, a.X, 9 ); Assert.Equal( -3 * k, a.Y, 9 ); Assert.Equal( k, a.Z, 9 );
		// angle 90 deg: p1 = pi/2, p2 = 270 deg: zoff = -cos(pi/2) * 10 ~ 0, yoff = 10, so (0, 10, 0)
		var b = sc.World.Traces[1].Data.EndPos;
		Assert.Equal( 0, b.X, 9 ); Assert.Equal( 10, b.Y, 9 ); Assert.Equal( 0, b.Z, 9 );
	}

	[Fact]
	public void OffsetAndDirectionAndEntityVariants()
	{
		var sc = new GameScene();
		sc.Run( "rangerOffset(vec(1,2,3), vec(4,5,6)) rangerOffset(5, vec(1,1,1), vec(0,3,0)) ranger(P, 7)" );
		var t = sc.World.Traces;
		Assert.Equal( (new Vec3( 1, 2, 3 ), new Vec3( 4, 5, 6 )), (t[0].Data.Start, t[0].Data.EndPos) );
		Assert.Equal( (new Vec3( 1, 1, 1 ), new Vec3( 1, 6, 1 )), (t[1].Data.Start, t[1].Data.EndPos) );
		// ranger(ent, d): from the entity upwards, ignoring it (the default filter entry is that entity)
		Assert.Equal( (new Vec3( 10, 0, 0 ), new Vec3( 10, 0, 7 )), (t[2].Data.Start, t[2].Data.EndPos) );
		Assert.Same( sc.Prop, t[2].Data.Filter!.Single() );
	}

	[Fact]
	public void FlagsPickTheMask()
	{
		var sc = new GameScene();
		sc.Run( "rangerFlags(\"ie\") ranger(1) rangerFlags(\"ew\") ranger(1) rangerFlags(\"iew\") ranger(1) rangerFlags(\"\") ranger(1) "
			+ "rangerFlags(\"w\") ranger(1) rangerFlags(\"i\") ranger(1) rangerFlags(\"iw\") ranger(1)" );
		var t = sc.World.Traces.Select( x => x.Data ).ToList();
		Assert.True( t[0].IgnoreWorld && t[0].Mask == null );
		// water only (entities on, world not ignored): mask -1
		Assert.Equal( -1, t[1].Mask );
		// entities, ignore world and water: two traces, entities only and then water
		Assert.True( t[2].IgnoreWorld && t[2].Mask == null && !t[3].IgnoreWorld && t[3].Mask == 16432 );
		// no entities: MASK_NPCWORLDSTATIC, water | solid, 0, water
		Assert.Equal( 131083, t[4].Mask );
		Assert.Equal( 16433, t[5].Mask );
		Assert.Equal( 0, t[6].Mask );
		Assert.Equal( 16432, t[7].Mask );
	}

	[Fact]
	public void ClosestOfTheEntityAndWaterTraces()
	{
		var sc = new GameScene();
		var ents = new TraceResult { Hit = true, Fraction = 0.5, HitPos = new Vec3( 0, 0, 50 ) };
		var water = new TraceResult { Hit = true, Fraction = 0.2, HitPos = new Vec3( 0, 0, 20 ) };
		sc.World.TraceFn = ( _, d ) => d.Mask == 16432 ? water : ents;
		Assert.Equal( "20", sc.Run( "rangerFlags(\"iwe\") S = \"\" + ranger(100):distance()" ) );
		sc.World.TraceFn = ( _, d ) => d.Mask == 16432 ? new TraceResult { Fraction = 1 } : ents;
		Assert.Equal( "50", sc.Run( "rangerFlags(\"iwe\") S = \"\" + ranger(100):distance()" ) );
	}

	[Fact]
	public void DefaultZeroSnapsAMissToTheStart()
	{
		var sc = new GameScene();
		sc.Run( "rangerDefaultZero(1) S = \"\" + ranger(100):fraction()" );
		Assert.Equal( "0", sc.Run( "rangerDefaultZero(1) S = \"\" + ranger(100):fraction()" ) );
		Assert.Equal( "1", sc.Run( "S = \"\" + ranger(100):fraction()" ) );
		Assert.Equal( "vec(0,0,0)", sc.Run( "rangerDefaultZero(1) S = \"\" + ranger(100):pos()" ) );
	}

	[Fact]
	public void FilterWhitelistAndPersistence()
	{
		var sc = new GameScene();
		sc.Run( "rangerFilter(P) rangerFilter(array(F, N, P)) rangerWhitelist(1) ranger(1)" );
		var d = Only( sc );
		// the first call: whitelist is set, so no chip entry is added; the filter is P, F
		Assert.Equal( new IGameEntity[] { sc.Prop, sc.EveProp }, d.Filter!.ToArray() );
		Assert.True( d.Whitelist );

		sc = new GameScene();
		sc.Run( "rangerPersist(1) rangerFilter(P) ranger(1) ranger(2)" );
		Assert.Equal( 2, sc.World.Traces.Count );
		Assert.Equal( 1, sc.World.Traces[1].Data.Filter!.Count );
		Assert.Same( sc.Prop, sc.World.Traces[1].Data.Filter![0] );

		sc = new GameScene();
		sc.Run( "rangerFilter(P) ranger(1) ranger(2)" );
		Assert.Single( sc.World.Traces[0].Data.Filter! );
		Assert.Equal( "gmod_wire_gate", sc.World.Traces[1].Data.Filter!.Single().ClassName );
	}

	[Fact]
	public void HullsAreSizedCenteredAndOrdered()
	{
		var sc = new GameScene();
		sc.Run( "rangerHull(10, vec(2,4,6)) rangerHull(10, vec(1,1,1), vec(-1,-2,-3))" );
		var t = sc.World.Traces;
		Assert.Equal( "hull", t[0].Kind );
		Assert.Equal( (new Vec3( -1, -2, -3 ), new Vec3( 1, 2, 3 )), (t[0].Data.Mins, t[0].Data.Maxs) );
		// max below min: swapped component-wise
		Assert.Equal( (new Vec3( -1, -2, -3 ), new Vec3( 1, 1, 1 )), (t[1].Data.Mins, t[1].Data.Maxs) );
	}

	[Fact]
	public void HullsWithoutEntitiesAreClampedAndCharged()
	{
		var sc = new GameScene();
		sc.Run( "rangerHitEntities(0) rangerHull(10, vec(-99999,0,0), vec(99999,0,0))" );
		Assert.Equal( (new Vec3( -16384, 0, 0 ), new Vec3( 16384, 0, 0 )), (Only( sc ).Mins, Only( sc ).Maxs) );
	}

	[Fact]
	public void EntityTraceUsesTheEntity()
	{
		var sc = new GameScene();
		sc.Run( "rangerOffsetHull(V, vec(0,0,0), vec(0,0,9))" );
		Assert.Equal( "entity 25", sc.World.Traces.Single().Kind );
		Assert.Same( sc.Npc, sc.World.Traces.Single().Data.Filter!.Single() );
	}

	[Fact]
	public void NanPositionsGiveNil()
	{
		var sc = new GameScene();
		Assert.Equal( "n", sc.Run( "S = (rangerOffset(vec(0,0,0), vec(0/0,0,0)) ? \"y\" : \"n\")" ) );
		Assert.Empty( sc.World.Traces );
	}

	[Fact]
	public void EyeTraceKeepsTheShootPos()
	{
		var sc = new GameScene();
		sc.Bob.ShootPos = new Vec3( 1, 2, 3 );
		sc.Bob.EyeTrace = new TraceResult { Hit = true, StartPos = new Vec3( 1, 2, 3 ), HitPos = new Vec3( 1, 2, 8 ) };
		Assert.Equal( "5", sc.Run( "S = \"\" + B:eyeTrace():distance()" ) );
		Assert.Equal( new Vec3( 1, 2, 3 ), sc.Bob.EyeTrace.RealStartPos );
	}

	[Theory, MemberData( nameof( Cases ) )]
	public void Signature( string signature, string code, string expected )
	{
		_ = signature;
		var sc = new GameScene();
		sc.World.NextTrace = Hit( sc );
		sc.Bob.EyeTrace = Hit( sc );
		Assert.Equal( expected, sc.Run( code ) );
	}
}
