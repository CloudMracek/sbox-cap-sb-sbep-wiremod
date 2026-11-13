using System;
using System.Collections.Generic;
using System.Linq;
using Wire.E2.Lib;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// The rest of custom/prop.lua (sents, seats, custom props, dupe flag, ragdolls, parenting, flexes, collisions) on <see cref="GameScene"/>.
/// A "%cvar=value%" prefix sets a cvar. Expected text: S; "~" + what the fakes recorded; "#" + the data a registered sent got;
/// "@" + S after the tracked entity P collided.
/// </summary>
public class PropExtraLibTests
{
	public static readonly TheoryData<string, string, string> Cases = new()
	{
		{ "entity sentSpawn(string class)", "S = \"\" + sentSpawn(\"tabsent\"):isValid()", "1" },
		{ "entity sentSpawn(string class, vector pos)", "S = \"\" + sentSpawn(\"tabsent\", vec(1,2,3)):pos()", "vec(1,2,3)" },
		{ "entity sentSpawn(string class, table data)", "S = \"\" + sentSpawn(\"ts\", table(\"Num\" = 5)):isValid()", "1" },
		{ "entity sentSpawn(string class, table data)", "sentSpawn(\"ts\", table(\"Num\" = 5)) S = \"\"", "#Flag=True,Model=m.mdl,Num=5" },
		{ "entity sentSpawn(string class, table data)", "sentSpawn(\"ts\", table(\"Num\" = \"7\", \"Flag\" = 0, \"Model\" = \"x.mdl\")) S = \"\"", "#Flag=False,Model=x.mdl,Num=7" },
		{ "entity sentSpawn(string class, vector pos, table data)", "S = \"\" + sentSpawn(\"ts\", vec(4,5,6), table(\"Num\" = 5)):pos()", "vec(4,5,6)" },
		{ "entity sentSpawn(string class, vector pos, angle rot)", "S = \"\" + sentSpawn(\"tabsent\", vec(1,2,3), ang(0,90,0)):angles():yaw()", "90" },
		{ "entity sentSpawn(string class, vector pos, angle rot, table data)", "S = \"\" + sentSpawn(\"ts\", vec(1,2,3), ang(0,45,0), table(\"Num\" = 1)):angles():yaw()", "45" },
		{ "entity sentSpawn(string class, vector pos, angle rot, number frozen)", "sentSpawn(\"tabsent\", vec(1,2,3), ang(0,0,0), 1) S = \"\"", "~S800: mo=False" },
		{ "entity sentSpawn(string class, vector pos, angle rot, number frozen, table data)", "S = \"\" + sentSpawn(\"ts\", vec(1,2,3), ang(0,30,0), 0, table(\"Num\" = 1)):angles():yaw()", "30" },
		{ "entity sentSpawn(string class)", "!sentSpawn(\"nothere\")", "error: Sent class 'nothere' is not registered nor in entity tab!" },
		{ "entity sentSpawn(string class)", "%wire_expression2_propcore_sents_enabled=0%!sentSpawn(\"tabsent\")", "error: Sent spawning is disabled by server! (wire_expression2_propcore_sents_enabled)" },
		{ "entity sentSpawn(string class)", "%wire_expression2_propcore_sents_whitelist=1%!sentSpawn(\"tabsent\")", "error: Spawning entity 'tabsent' is not allowed! wire_expression2_propcore_sents_whitelist is enabled." },
		{ "entity sentSpawn(string class, table data)", "!sentSpawn(\"ts\", table(\"Nope\" = 1))", "error: Invalid parameter name 'Nope'. You can use sentGetData(\"ts\") to get list of valid parameters." },
		{ "entity sentSpawn(string class, table data)", "!sentSpawn(\"ts\", table(\"Num\" = \"x\"))", "error: Incorrect parameter 'Num' type during spawning 'ts'. Expected 'number'. Received 'string'" },
		{ "entity sentSpawn(string class, table data)", "!sentSpawn(\"ts\", table(\"Num\" = 1, \"Model\" = \"bad.mdl\"))", "error: 'bad.mdl' is not a valid model!" },
		{ "entity sentSpawn(string class, table data)", "!sentSpawn(\"ts\", table())", "error: Missing parameter 'Num' and no default value is registered." },
		{ "entity sentSpawn(string class, table data)", "!sentSpawn(\"factoryfail\", table())", "error: Failed to spawn 'factoryfail'. boom (Is your data valid?)" },
		{ "array sentGetWhitelisted()", "S = sentGetWhitelisted()[1, string]", "ts" },
		{ "table sentGetData(string class)", "local T = sentGetData(\"ts\") S = T[\"Num\", table][\"type\", string] + \",\" + T[\"Flag\", table][\"default_value\", string]", "number,true (1)" },
		{ "table sentGetData(string class, string key)", "!sentGetData(\"ts\", \"Num\")", "error: entities/gmod_wire_expression2/core/custom/prop.lua:603: attempt to index global 'tbl' (a nil value)" },
		{ "table sentGetDataTypes(string class)", "S = sentGetDataTypes(\"ts\")[\"Num\", string]", "number" },
		{ "string sentGetDataType(string class, string key)", "S = sentGetDataType(\"ts\", \"Flag\")", "boolean" },
		{ "string sentGetDataType(string class, string key)", "!sentGetDataType(\"ts\", \"Zzz\")", "error: Class 'ts' does not have any value at key 'Zzz'" },
		{ "table sentGetDataDefaultValues(string class)", "S = sentGetDataDefaultValues(\"ts\")[\"Model\", string] + sentGetDataDefaultValues(\"ts\")[\"Num\", string]", "m.mdl<no default value>" },
		{ "string sentGetDataDefaultValue(string class, string key)", "S = sentGetDataDefaultValue(\"ts\", \"Flag\")", "true (1)" },
		{ "table sentGetDataDescriptions(string class)", "S = sentGetDataDescriptions(\"ts\")[\"Num\", string]", "the num" },
		{ "string sentGetDataDescription(string class, string key)", "S = sentGetDataDescription(\"ts\", \"Flag\")", "<no description>" },
		{ "number sentCanCreate()", "S = \"\" + sentCanCreate()", "1" },
		{ "number sentCanCreate(string class)", "S = \"\" + sentCanCreate(\"tabsent\") + sentCanCreate(\"ts\") + sentCanCreate(\"zzz\")", "110" },
		{ "number sentCanCreate(string class)", "%wire_expression2_propcore_sents_whitelist=1%S = \"\" + sentCanCreate(\"tabsent\") + sentCanCreate(\"ts\")", "01" },
		{ "number sentIsWhitelist()", "S = \"\" + sentIsWhitelist()", "0" },
		{ "number sentIsEnabled()", "S = \"\" + sentIsEnabled()", "1" },
		{ "entity seatSpawn(string model, number frozen)", "S = seatSpawn(\"\", 0):model()", "models/nova/airboat_seat.mdl" },
		{ "entity seatSpawn(string model, vector pos, angle rot, number frozen)", "S = \"\" + seatSpawn(\"s.mdl\", vec(1,2,3), ang(0,20,0), 0):pos()", "vec(1,2,3)" },
		{ "entity seatSpawn(string model, vector pos, angle rot, number frozen, string vehicleType)", "seatSpawn(\"s.mdl\", vec(1,2,3), ang(0,20,0), 0, \"Seat_Airboat\") S = \"\"", "~S900:vehicle Seat_Airboat" },
		{ "entity seatSpawn(string model, vector pos, angle rot, number frozen, string vehicleType)", "!seatSpawn(\"s.mdl\", vec(1,2,3), ang(0,20,0), 0, \"Foo\")", "error: Seat type 'Foo' is invalid" },
		{ "entity customPropSpawn(table convexes)", "S = \"\" + customPropSpawn(table(1 = array(vec(0,0,0), vec(10,0,0), vec(0,10,0), vec(0,0,10), vec(10,10,0), vec(10,0,10), vec(0,10,10), vec(10,10,10)))):isValid()", "1" },
		{ "entity customPropSpawn(table convexes, vector pos)", "S = \"\" + customPropSpawn(table(1 = array(vec(0,0,0), vec(10,0,0), vec(0,10,0), vec(0,0,10), vec(10,10,0), vec(10,0,10), vec(0,10,10), vec(10,10,10))), vec(1,2,3)):isValid()", "1" },
		{ "entity customPropSpawn(table convexes, angle ang)", "S = \"\" + customPropSpawn(table(1 = array(vec(0,0,0), vec(10,0,0), vec(0,10,0), vec(0,0,10), vec(10,10,0), vec(10,0,10), vec(0,10,10), vec(10,10,10))), ang(0,1,0)):isValid()", "1" },
		{ "entity customPropSpawn(table convexes, vector pos, angle ang)", "S = \"\" + customPropSpawn(table(1 = array(vec(0,0,0), vec(10,0,0), vec(0,10,0), vec(0,0,10), vec(10,10,0), vec(10,0,10), vec(0,10,10), vec(10,10,10))), vec(1,2,3), ang(0,1,0)):isValid()", "1" },
		{ "entity customPropSpawn(table convexes, vector pos, angle ang, number frozen)", "S = \"\" + customPropSpawn(table(1 = array(vec(0,0,0), vec(10,0,0), vec(0,10,0), vec(0,0,10), vec(10,10,0), vec(10,0,10), vec(0,10,10), vec(10,10,10))), vec(1,2,3), ang(0,1,0), 1):isValid()", "1" },
		{ "entity customPropSpawn(table convexes)", "!customPropSpawn(table(\"a\" = 1))", "error: Expected array of convexes (array of arrays of vectors)" },
		{ "number customPropCanCreate()", "!customPropCanCreate()", "error: entities/gmod_wire_expression2/core/custom/prop.lua:789: attempt to compare nil with number" },
		{ "number customPropIsEnabled()", "!customPropIsEnabled()", "error: entities/gmod_wire_expression2/core/custom/prop.lua:794: attempt to index global 'wire_expression2_propcore_customprops_enabled' (a nil value)" },
		{ "number customPropsLeft()", "S = \"\" + customPropsLeft()", "16" },
		{ "number customPropsMax()", "S = \"\" + customPropsMax()", "16" },
		{ "number customPropConvexesMax()", "S = \"\" + customPropConvexesMax()", "12" },
		{ "number customPropVerticesMax()", "S = \"\" + customPropVerticesMax()", "64" },
		{ "number customPropMinVertexDistance()", "S = \"\" + customPropMinVertexDistance()", "0.2" },
		{ "number customPropHullSizeMax()", "S = \"\" + customPropHullSizeMax()", "2048" },
		{ "number customPropsSpawned()", "S = \"\" + customPropsSpawned()", "0" },
		{ "number entity:propIsDupeable()", "S = \"\" + P:propIsDupeable()", "1" },
		{ "number entity:propCanSetDupeable()", "S = \"\" + P:propCanSetDupeable()", "1" },
		{ "void entity:propNoDupe(number noDupe)", "P:propNoDupe(1) S = \"\" + P:propIsDupeable()", "0" },
		{ "void entity:propNoDupe(number noDupe)", "!F:propNoDupe(1)", "error: You do not own this entity!" },
		{ "void entity:ragdollFreeze(isFrozen)", "P:ragdollFreeze(1) S = \"\"", "~B0: mo=False wakes=1 B1: mo=False wakes=1 B2: mo=False wakes=1" },
		{ "angle entity:ragdollGetAng()", "S = \"\" + P:ragdollGetAng()", "ang(0,0,0)" },
		{ "void entity:ragdollSetPos(vector pos)", "P:ragdollSetPos(vec(1,2,3)) S = \"\"", "~B0: pos=-9,2,3 B1: pos=-9,2,3 B2: pos=-9,2,3" },
		{ "void entity:ragdollSetAng(angle rot)", "P:ragdollSetAng(ang(0,90,0)) S = \"\"", "~B0:angles -0,90,0 B1:angles -0,90,0 B2:angles -0,90,0" },
		{ "table entity:ragdollGetPose()", "local T = P:ragdollGetPose() S = \"\" + T:count()", "4" },
		{ "void entity:ragdollSetPose(table pose, rotate)", "P:ragdollSetPose(P:ragdollGetPose(), 1) S = \"\"", "~B0:angles -0,0,0 B1:angles -0,0,0 B2:angles -0,0,0" },
		{ "void entity:ragdollSetPose(table pose)", "P:ragdollSetPose(P:ragdollGetPose()) S = \"\"", "~B0:angles -0,0,0 B1:angles -0,0,0 B2:angles -0,0,0" },
		{ "void entity:parentTo(entity target)", "!P:parentTo(F)", "error: You do not own the target prop!" },
		{ "void entity:parentTo(entity target)", "!P:parentTo(P)", "error: You cannot parent a prop to itself" },
		{ "void entity:parentTo(entity target)", "local E = propSpawn(\"a.mdl\", 0) E:parentTo(P) S = \"\" + E:parent():id()", "21" },
		{ "void entity:parentToAttachment(entity target, string attachmentName)", "local E = propSpawn(\"a.mdl\", 0) E:parentToAttachment(P, \"muzzle\") S = \"\"", "~S500:spawn effect True,parent 21" },
		{ "void entity:deparent()", "local E = propSpawn(\"a.mdl\", 0) E:parentTo(P) E:deparent() S = \"\" + E:parent():isValid()", "0" },
		{ "void entity:parentTo() = e2function void entity:deparent()", "S = \"\"", "" },
		{ "void entity:setEyeTarget(vector pos)", "P:setEyeTarget(vec(1,2,3)) S = \"\"", "~E:eye 1,2,3" },
		{ "void entity:setEyeTargetLocal(vector pos)", "P:setEyeTargetLocal(vec(1,2,3)) S = \"\"", "~E:eye 1,2,3" },
		{ "void entity:setEyeTargetWorld(vector pos)", "P:setEyeTargetWorld(vec(1,2,3)) S = \"\"", "~E:eye 1,2,3" },
		{ "void entity:setFlexWeight(number flex, number weight)", "P:setFlexWeight(2, 0.5) S = \"\"", "~E:flex 2=0.5" },
		{ "void entity:setFlexWeight(string flex, number weight)", "P:setFlexWeight(\"smile\", 0.5) S = \"\"", "~E:flex 1=0.5" },
		{ "void entity:setFlexScale(number scale)", "P:setFlexScale(2) S = \"\"", "~E:flexscale 2" },
		{ "vector collision:hitPos()", "trackCollision(P) S = \"\"|||event entityCollision(E:entity, H:entity, CD:collision) { S = toString(CD:hitPos():x()) }", "@1" },
		{ "vector collision:pos()", "trackCollision(P) S = \"\"|||event entityCollision(E:entity, H:entity, CD:collision) { S = toString(CD:pos():y()) }", "@2" },
		{ "vector collision:position()", "trackCollision(P) S = \"\"|||event entityCollision(E:entity, H:entity, CD:collision) { S = toString(CD:position():z()) }", "@3" },
		{ "vector collision:hitNormal()", "trackCollision(P) S = \"\"|||event entityCollision(E:entity, H:entity, CD:collision) { S = toString(CD:hitNormal():z()) }", "@1" },
		{ "vector collision:hitSpeed()", "trackCollision(P) S = \"\"|||event entityCollision(E:entity, H:entity, CD:collision) { S = toString(CD:hitSpeed():x()) }", "@4" },
		{ "vector collision:ourOldVelocity()", "trackCollision(P) S = \"\"|||event entityCollision(E:entity, H:entity, CD:collision) { S = toString(CD:ourOldVelocity():x()) }", "@7" },
		{ "vector collision:entityOldVelocity()", "trackCollision(P) S = \"\"|||event entityCollision(E:entity, H:entity, CD:collision) { S = toString(CD:entityOldVelocity():x()) }", "@7" },
		{ "vector collision:theirOldVelocity()", "trackCollision(P) S = \"\"|||event entityCollision(E:entity, H:entity, CD:collision) { S = toString(CD:theirOldVelocity():x()) }", "@8" },
		{ "vector collision:hitEntityOldVelocity()", "trackCollision(P) S = \"\"|||event entityCollision(E:entity, H:entity, CD:collision) { S = toString(CD:hitEntityOldVelocity():x()) }", "@8" },
		{ "vector collision:ourNewVelocity()", "trackCollision(P) S = \"\"|||event entityCollision(E:entity, H:entity, CD:collision) { S = toString(CD:ourNewVelocity():x()) }", "@9" },
		{ "vector collision:entityNewVelocity()", "trackCollision(P) S = \"\"|||event entityCollision(E:entity, H:entity, CD:collision) { S = toString(CD:entityNewVelocity():x()) }", "@9" },
		{ "vector collision:theirNewVelocity()", "trackCollision(P) S = \"\"|||event entityCollision(E:entity, H:entity, CD:collision) { S = toString(CD:theirNewVelocity():x()) }", "@10" },
		{ "vector collision:hitEntityNewVelocity()", "trackCollision(P) S = \"\"|||event entityCollision(E:entity, H:entity, CD:collision) { S = toString(CD:hitEntityNewVelocity():x()) }", "@10" },
		{ "vector collision:ourOldAngularVelocity()", "trackCollision(P) S = \"\"|||event entityCollision(E:entity, H:entity, CD:collision) { S = toString(CD:ourOldAngularVelocity():x()) }", "@11" },
		{ "vector collision:entityOldAngularVelocity()", "trackCollision(P) S = \"\"|||event entityCollision(E:entity, H:entity, CD:collision) { S = toString(CD:entityOldAngularVelocity():x()) }", "@11" },
		{ "vector collision:theirOldAngularVelocity()", "trackCollision(P) S = \"\"|||event entityCollision(E:entity, H:entity, CD:collision) { S = toString(CD:theirOldAngularVelocity():x()) }", "@12" },
		{ "vector collision:hitEntityOldAngularVelocity()", "trackCollision(P) S = \"\"|||event entityCollision(E:entity, H:entity, CD:collision) { S = toString(CD:hitEntityOldAngularVelocity():x()) }", "@12" },
		{ "number collision:speed()", "trackCollision(P) S = \"\"|||event entityCollision(E:entity, H:entity, CD:collision) { S = toString(CD:speed()) }", "@13" },
		{ "number collision:deltaTime()", "trackCollision(P) S = \"\"|||event entityCollision(E:entity, H:entity, CD:collision) { S = toString(CD:deltaTime()) }", "@14" },
		{ "number collision:ourSurfaceProps()", "trackCollision(P) S = \"\"|||event entityCollision(E:entity, H:entity, CD:collision) { S = toString(CD:ourSurfaceProps()) }", "@15" },
		{ "number collision:entitySurfaceProps()", "trackCollision(P) S = \"\"|||event entityCollision(E:entity, H:entity, CD:collision) { S = toString(CD:entitySurfaceProps()) }", "@15" },
		{ "number collision:theirSurfaceProps()", "trackCollision(P) S = \"\"|||event entityCollision(E:entity, H:entity, CD:collision) { S = toString(CD:theirSurfaceProps()) }", "@16" },
		{ "number collision:hitEntitySurfaceProps()", "trackCollision(P) S = \"\"|||event entityCollision(E:entity, H:entity, CD:collision) { S = toString(CD:hitEntitySurfaceProps()) }", "@16" },
		{ "entity collision:hitEntity()", "trackCollision(P) S = \"\"|||event entityCollision(E:entity, H:entity, CD:collision) { S = toString(CD:hitEntity():id()) }", "@22" },
		{ "table collision:toTable()", "trackCollision(P) S = \"\"|||event entityCollision(E:entity, H:entity, CD:collision) { S = toString(CD:toTable()[\"Speed\", number]) }", "@13" },
		{ "table collision:toTable()", "trackCollision(P) S = \"\"|||event entityCollision(E:entity, H:entity, CD:collision) { S = toString(CD:toTable()[\"HitEntity\", entity]:id()) }", "@22" },
		{ "number trackCollision( entity ent )", "S = \"\" + trackCollision(P) + trackCollision(P) + isTrackingCollision(P)|||event entityCollision(E:entity, H:entity, CD:collision) { S = S + \"hit\" + E:id() }", "@101hit21" },
		{ "number trackCollision( entity ent )", "!trackCollision(P)", "error: event entityCollision(eexcd) is needed to use trackCollision(e)!" },
		{ "number trackCollision( entity ent, function cb )", "trackCollision(P, function(E:entity, H:entity, CD:collision) { S = S + \"cb\" }) S = \"\"", "@cb" },
		{ "number isTrackingCollision( entity ent )", "S = \"\" + isTrackingCollision(P)|||event entityCollision(E:entity, H:entity, CD:collision) { S = S + \"hit\" + E:id() }", "0" },
		{ "void stopTrackingCollision( entity ent )", "trackCollision(P) stopTrackingCollision(P) S = \"\" + isTrackingCollision(P)|||event entityCollision(E:entity, H:entity, CD:collision) { S = S + \"hit\" + E:id() }", "0" },
	};

	static FakePhysics[] Setup( GameScene sc )
	{
		var ps = new[] { new FakePhysics(), new FakePhysics(), new FakePhysics() };
		for ( int i = 0; i < 3; i++ ) { ps[i].Entity = sc.Prop; ps[i].Index = i; }
		sc.Prop.PhysObjects.AddRange( ps );
		sc.Prop.Phys = ps[0];
		sc.Prop.Model = "p.mdl";
		sc.Prop.Flexes.AddRange( new[] { "frown", "smile" } );
		var f = new FakePhysics { Entity = sc.EveProp };
		sc.EveProp.PhysObjects.Add( f ); sc.EveProp.Phys = f;
		sc.World.BadModels.Add( "bad.mdl" );
		sc.World.EntityTab.Add( "tabsent" );
		sc.World.Sents.Add( new GameSentClass
		{
			Name = "ts",
			Params = { new( "Model", "string", "m.mdl" ), new( "Num", "number", null, "the num" ), new( "Flag", "boolean", true ) },
		} );
		sc.World.Sents.Add( new GameSentClass { Name = "factoryfail" } );
		sc.World.CustomProp = new FakeEntity( 700, "gmod_wire_customprop" ) { Phys = new FakePhysics() };
		sc.World.Entities[700] = sc.World.CustomProp;
		return ps;
	}

	static string Dump( GameScene sc, FakePhysics[] ps )
	{
		var parts = new List<string>();
		var e = sc.Prop;
		if ( e.Log.Count > 0 ) parts.Add( "E:" + string.Join( ",", e.Log ) );
		for ( int i = 0; i < ps.Length; i++ )
		{
			var p = ps[i];
			string b = string.Join( ",", p.Log ) + (p.MotionEnabled is { } m ? " mo=" + m : "") + (p.Wakes > 0 ? " wakes=" + p.Wakes : "")
				+ (p.Pos != default ? " pos=" + p.Pos.X + "," + p.Pos.Y + "," + p.Pos.Z : "");
			if ( b != "" ) parts.Add( "B" + i + ":" + b );
		}
		foreach ( var sp in sc.World.Spawned )
			parts.Add( "S" + sp.EntIndex + ":" + string.Join( ",", sp.Log ) + (sp.Phys!.MotionEnabled is { } sm ? " mo=" + sm : "") );
		return string.Join( " ", parts );
	}

	[Theory, MemberData( nameof( Cases ) )]
	public void Signature( string signature, string code, string expected )
	{
		_ = signature;
		var sc = new GameScene();
		var ps = Setup( sc );
		while ( code.StartsWith( "%" ) )
		{
			int end = code.IndexOf( '%', 1 );
			var kv = code.Substring( 1, end - 1 ).Split( '=' );
			sc.World.Cvars[kv[0]] = double.Parse( kv[1], System.Globalization.CultureInfo.InvariantCulture );
			code = code.Substring( end + 1 );
		}
		bool collide = expected.StartsWith( "@" );
		string got = sc.Run( code, collide ? () => Collide( sc ) : null );
		if ( expected.StartsWith( "~" ) ) got = "~" + Dump( sc, ps );
		else if ( expected.StartsWith( "#" ) )
			got = "#" + string.Join( ",", sc.World.LastSentData!.OrderBy( k => k.Key, StringComparer.Ordinal ).Select( k => k.Key + "=" + k.Value ) );
		else if ( collide ) got = "@" + got;
		Assert.Equal( expected, got );
	}

	static void Collide( GameScene sc )
	{
		foreach ( var cb in sc.Prop.CollisionCallbacks.Values.ToArray() )
			cb( new GameCollision
			{
				HitPos = new Vec3( 1, 2, 3 ), HitNormal = new Vec3( 0, 0, 1 ), HitSpeed = new Vec3( 4, 5, 6 ),
				OurOldVelocity = new Vec3( 7, 0, 0 ), TheirOldVelocity = new Vec3( 8, 0, 0 ), OurNewVelocity = new Vec3( 9, 0, 0 ), TheirNewVelocity = new Vec3( 10, 0, 0 ),
				OurOldAngularVelocity = new Vec3( 11, 0, 0 ), TheirOldAngularVelocity = new Vec3( 12, 0, 0 ),
				Speed = 13, DeltaTime = 14, OurSurfaceProps = 15, TheirSurfaceProps = 16, HitEntity = sc.EveProp,
			} );
		sc.Wire.Timers.Run();
	}
}
