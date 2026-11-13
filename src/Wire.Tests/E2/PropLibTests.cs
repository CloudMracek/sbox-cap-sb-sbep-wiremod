using System.Linq;
using Wire.E2.Lib;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// custom/prop.lua on the shared <see cref="GameScene"/>. P is Bob's prop with three physics objects (Setup), F is
/// Eve's. A row's expected text is S, or "~" plus <see cref="Dump"/> (what the fakes recorded) when it starts with "~".
/// </summary>
public class PropLibTests
{
	const string NotOwn = "error: You do not own this entity!";

	public static readonly TheoryData<string, string, string> Cases = new()
	{
		{ "entity propSpawn(string model, number frozen)", "S = propSpawn(\"a.mdl\", 0):model()", "a.mdl" },
		{ "entity propSpawn(entity template, number frozen)", "S = propSpawn(P, 0):model()", "p.mdl" },
		{ "entity propSpawn(string model, vector pos, number frozen)", "S = \"\" + propSpawn(\"a.mdl\", vec(1,2,3), 0):pos()", "vec(1,2,3)" },
		{ "entity propSpawn(entity template, vector pos, number frozen)", "S = \"\" + propSpawn(P, vec(4,5,6), 0):pos()", "vec(4,5,6)" },
		{ "entity propSpawn(string model, angle rot, number frozen)", "S = \"\" + propSpawn(\"a.mdl\", ang(0,90,0), 0):angles():yaw()", "90" },
		{ "entity propSpawn(entity template, angle rot, number frozen)", "S = \"\" + propSpawn(P, ang(0,45,0), 0):angles():yaw()", "45" },
		{ "entity propSpawn(string model, vector pos, angle rot, number frozen)", "S = \"\" + propSpawn(\"a.mdl\", vec(1,2,3), ang(0,30,0), 0):angles():yaw()", "30" },
		{ "entity propSpawn(entity template, vector pos, angle rot, number frozen)", "S = \"\" + propSpawn(P, vec(1,2,3), ang(0,60,0), 0):angles():yaw()", "60" },
		{ "entity propSpawn(string model, number frozen)", "S = \"\" + propSpawn(\"bad.mdl\", 0):isValid()", "0" },
		{ "entity propSpawn(entity template, number frozen)", "S = \"\" + propSpawn(noentity(), 0):isValid()", "0" },
		{ "entity propSpawn(string model, vector pos, number frozen)", "propSpawn(\"a.mdl\", vec(0,0,0), 1) S = \"\"", "~S500:spawn effect True mo=False" },
		{ "void propSpawnEffect(number on)", "propSpawnEffect(0) propSpawn(\"a.mdl\", 0) S = \"\"", "~S500:spawn effect False" },
		{ "void propSpawnUndo(number on)", "propSpawnUndo(0) local E = propSpawn(\"a.mdl\", 0) propDeleteAll() S = \"\" + E:isValid()", "0" },
		{ "number propCanCreate()", "S = \"\" + propCanCreate()", "1" },
		{ "number propCanCreate()", "propSpawn(\"a.mdl\", 0) propSpawn(\"a.mdl\", 0) propSpawn(\"a.mdl\", 0) propSpawn(\"a.mdl\", 0) S = \"\" + propCanCreate()", "0" },
		{ "entity propSpawn(string model, number frozen)", "!for (I = 1, 5) { propSpawn(\"a.mdl\", 0) }", "error: Prop limit reached! (cooldown or max)" },
		{ "void propDeleteAll()", "local E = propSpawn(\"a.mdl\", 0) propDeleteAll() S = \"\" + E:isValid()", "0" },
		{ "void entity:propDelete()", "P:propDelete() S = \"\"", "~E: removed" },
		{ "void entity:propDelete()", "!F:propDelete()", NotOwn },
		{ "void entity:propDelete()", "!noentity():propDelete()", "error: Invalid entity!" },
		{ "void entity:propDelete()", "!B:propDelete()", "error: You cannot modify players" },
		{ "void entity:propDelete()", "!P:propFreeze(0) P:propFreeze(1)", "error: You can only perform one type of action per tick!" },
		{ "void entity:propBreak()", "P:propBreak() S = \"\"", "~E: fire break 1 0" },
		{ "number entity:canMakeUnbreakable()", "S = \"\" + P:canMakeUnbreakable() + noentity():canMakeUnbreakable()", "10" },
		{ "number entity:canMakeUnbreakable()", "!noentity():canMakeUnbreakable()", "error: Invalid entity!" },
		{ "void entity:propMakeBreakable(number breakable)", "P:propMakeBreakable(0) S = \"\"", "~unbreakable" },
		{ "void entity:propMakeBreakable(number breakable)", "!B:propMakeBreakable(0)", "error: You cannot modify players" },
		{ "number entity:propIsBreakable()", "S = \"\" + P:propIsBreakable()", "1" },
		{ "number entity:propIsBreakable()", "!noentity():propIsBreakable()", "error: Invalid entity!" },
		{ "void entity:propDissolve()", "P:propDissolve() S = \"\"", "~E:dissolve 0 0" },
		{ "void entity:propDissolve(number dissolvetype)", "P:propDissolve(_ENTITY_DISSOLVE_CORE) S = \"\"", "~E:dissolve 3 0" },
		{ "void entity:propDissolve(number dissolvetype, number magnitude)", "P:propDissolve(_ENTITY_DISSOLVE_ELECTRICAL, 5) S = \"\"", "~E:dissolve 1 5" },
		{ "void entity:use()", "P:use() S = \"\"", "~E:use 1 100" },
		{ "number table:propDelete()", "local T = table(1 = P, \"k\" = F) S = \"\" + T:propDelete()", "1" },
		{ "number array:propDelete()", "S = \"\" + array(P, F, B):propDelete()", "1" },
		{ "void entity:propManipulate(vector pos, angle rot, number freeze, number gravity, number notsolid)", "P:propManipulate(vec(1,2,3), ang(4,5,6), 1, 0, 1) S = \"\"", "~E:solid 0 B0:angles 4,5,6 mo=False g=False wakes=1 pos=1,2,3" },
		{ "void entity:propFreeze(number freeze)", "P:propFreeze(1) S = \"\"", "~B0: mo=False wakes=1" },
		{ "void entity:propNotSolid(number notsolid)", "P:propNotSolid(1) S = \"\"", "~E:solid 0 B0: wakes=1" },
		{ "void entity:propDraw(number drawEnable)", "P:propDraw(0) S = \"\"", "~E: nodraw" },
		{ "void entity:propShadow(number shadowEnable)", "P:propShadow(0) S = \"\"", "~E:shadow False" },
		{ "void entity:propSleep(number sleep)", "P:propSleep(1) S = \"\"", "~B0:sleep" },
		{ "void entity:propGravity(number gravity)", "P:propGravity(0) S = \"\"", "~B0: g=False B1: g=False B2: g=False" },
		{ "void entity:propDrag( number drag )", "P:propDrag(0) S = \"\"", "~B0:drag False" },
		{ "void entity:propInertia( vector inertia )", "P:propInertia(vec(1,2,3)) S = \"\"", "~B0:inertia" },
		{ "void entity:propSetBuoyancy(number buoyancy)", "P:propSetBuoyancy(5) S = \"\"", "~B0: buoy=1" },
		{ "void entity:propSetFriction(number friction)", "P:propSetFriction(5000) S = \"\" + P:propGetFriction()", "1000" },
		{ "number entity:propGetFriction()", "S = \"\" + P:propGetFriction()", "1" },
		{ "void entity:propSetElasticity(number elasticity)", "P:propSetElasticity(-5000) S = \"\"", "~E: elasticity=-1000" },
		{ "number entity:propGetElasticity()", "S = \"\" + P:propGetElasticity()", "0" },
		{ "void entity:propMakePersistent(number persistent)", "P:propMakePersistent(1) S = \"\"", "~E:persistent True" },
		{ "void entity:propPhysicalMaterial(string physprop)", "P:propPhysicalMaterial(\"ice\") S = P:propPhysicalMaterial()", "ice" },
		{ "string entity:propPhysicalMaterial()", "S = P:propPhysicalMaterial()", "" },
		{ "void entity:propSetVelocity(vector velocity)", "P:propSetVelocity(vec(1,2,3)) S = \"\"", "~B0: vel=1" },
		{ "void entity:propSetVelocityInstant(vector velocity)", "P:propSetVelocityInstant(vec(1,2,3)) S = \"\"", "~B0:velinst" },
		{ "void entity:propSetAngVelocity(vector velocity)", "P:propSetAngVelocity(vec(1,2,3)) S = \"\"", "~B0: av=1" },
		{ "void entity:propSetAngVelocityInstant(vector velocity)", "P:propSetAngVelocityInstant(vec(1,2,3)) S = \"\"", "~B0:angvelinst" },
		{ "void entity:propStatic(number static)", "P:propStatic(1) S = \"\"", "~E: unfreezable B0: mo=False" },
				{ "void bone:boneManipulate(vector pos, angle rot, isFrozen, gravity, collision)", "P:bone(1):boneManipulate(vec(1,2,3), ang(4,5,6), 1, 0, 0) S = \"\"", "" },
		{ "void bone:boneFreeze(isFrozen)", "P:bone(1):boneFreeze(1) S = \"\"", "~B1: mo=False wakes=1" },
		{ "void bone:setCollisions(enable)", "P:bone(1):setCollisions(0) S = \"\"", "~B1: col=False wakes=1" },
		{ "void bone:setDrag( number drag )", "P:bone(1):setDrag(0) S = \"\"", "~B1:drag False" },
		{ "void bone:setInertia( vector inertia )", "P:bone(1):setInertia(vec(1,1,1)) S = \"\"", "~B1:inertia" },
		{ "void bone:setBuoyancy(number buoyancy)", "P:bone(1):setBuoyancy(-1) S = \"\"", "~B1: buoy=0" },
		{ "void bone:setPhysicalMaterial(string material)", "P:bone(1):setPhysicalMaterial(\"ice\") S = \"ok\"", "ok" },
		{ "void bone:setVelocity(vector velocity)", "P:bone(1):setVelocity(vec(1,2,3)) S = \"\"", "~B1: vel=1" },
		{ "void bone:setVelocityInstant(vector velocity)", "P:bone(1):setVelocityInstant(vec(1,2,3)) S = \"\"", "~B1:velinst" },
		{ "void bone:setAngVelocity(vector velocity)", "P:bone(1):setAngVelocity(vec(1,2,3)) S = \"\"", "~B1: av=1" },
		{ "void bone:setAngVelocityInstant(vector velocity)", "P:bone(1):setAngVelocityInstant(vec(1,2,3)) S = \"ok\"", "ok" },
		{ "void entity:makeStatue(enable)", "P:makeStatue(1) S = \"\"", "~E: welds=2" },
		{ "void entity:makeStatue(enable)", "!local E = propSpawn(\"a.mdl\", 0) E:makeStatue(1)", "error: You can only makeStatue on ragdolls!" },
		{ "void entity:setPos(vector pos)", "P:setPos(vec(1,2,99999)) S = \"\"", "~E:pos 1,2,16384" },
		{ "void entity:setLocalPos(vector pos)", "P:setLocalPos(vec(1,2,3)) S = \"\"", "~E:localpos 1,2,3" },
		{ "void entity:reposition(vector pos) = e2function void entity:setPos(vector pos)", "P:reposition(vec(1,2,3)) S = \"\"", "~E:pos 1,2,3" },
		{ "void entity:setAng(angle rot)", "P:setAng(ang(0,90,0)) S = \"\"", "~E:angles 0 90 0" },
		{ "void entity:setLocalAng(angle rot)", "P:setLocalAng(ang(0,90,0)) S = \"\"", "~E:localang 0,90,0" },
		{ "void entity:rerotate(angle rot) = e2function void entity:setAng(angle rot)", "P:rerotate(ang(0,45,0)) S = \"\"", "~E:angles 0 45 0" },
		{ "void bone:setPos(vector pos)", "P:bone(1):setPos(vec(1,2,3)) S = \"\" + P:bone(1):pos()", "vec(1,2,3)" },
		{ "void bone:setAng(angle rot)", "P:bone(1):setAng(ang(1,2,3)) S = \"\"", "~B1:angles 1,2,3" },
		{ "void bone:setAng(angle rot)", "!nobone():setAng(ang(1,2,3))", "error: Invalid bone!" },
		{ "void bone:setVelocity(vector velocity)", "!F:bone(0):setVelocity(vec(1,2,3))", NotOwn },
	};

	static FakePhysics[] Setup( GameScene sc )
	{
		var ps = new[] { new FakePhysics(), new FakePhysics(), new FakePhysics() };
		for ( int i = 0; i < 3; i++ ) { ps[i].Entity = sc.Prop; ps[i].Index = i; }
		sc.Prop.PhysObjects.AddRange( ps );
		sc.Prop.Phys = ps[0];
		sc.Prop.Model = "p.mdl"; sc.Prop.HealthValue = 100;
		sc.Prop.Bones.AddRange( new[] { "root", "arm", "leg" } );
		sc.Prop.PhysToBone.AddRange( new[] { 0, 2, 1 } );
		var f = new FakePhysics { Entity = sc.EveProp };
		sc.EveProp.PhysObjects.Add( f ); sc.EveProp.Phys = f;
		sc.World.BadModels.Add( "bad.mdl" );
		sc.World.Cvars["sbox_persist"] = 1;
		return ps;
	}

	/// <summary>What the fakes recorded: the prop's flags and log, then each body that was touched.</summary>
	static string Dump( GameScene sc, FakePhysics[] ps )
	{
		var parts = new System.Collections.Generic.List<string>();
		var e = sc.Prop;
		string ent = string.Join( ",", e.Log ) + (e.Removed > 0 ? " removed" : "") + string.Concat( e.Fired.Select( f => $" fire {f.Input} {f.Param} {f.Delay}" ) )
			+ (e.Unfreezable ? " unfreezable" : "") + (e.FrictionValue != 1 ? " friction=" + e.FrictionValue : "") + (e.ElasticityValue != 0 ? " elasticity=" + e.ElasticityValue : "")
			+ (e.NoDraw ? " nodraw" : "") + (sc.World.Made.Count > 0 ? " welds=" + sc.World.Made.Count : "");
		if ( ent != "" ) parts.Add( "E:" + ent );
		for ( int i = 0; i < ps.Length; i++ )
		{
			var p = ps[i];
			string b = string.Join( ",", p.Log ) + (p.MotionEnabled is { } m ? " mo=" + m : "") + (p.GravitySet.Count > 0 ? " g=" + p.GravityEnabled : "")
				+ (p.Collisions is { } c ? " col=" + c : "") + (p.Buoyancy >= 0 ? " buoy=" + p.Buoyancy : "") + (p.SetAngleVelocityCalls > 0 ? " av=" + p.AngleVelocity.X : "")
				+ (p.SetVelocityCalls > 0 ? " vel=" + p.Velocity.X : "") + (p.Wakes > 0 ? " wakes=" + p.Wakes : "") + (p.MaterialName != "" ? " mat=" + p.MaterialName : "")
				+ (p.Pos != default ? " pos=" + p.Pos.X + "," + p.Pos.Y + "," + p.Pos.Z : "");
			if ( b != "" ) parts.Add( "B" + i + ":" + b );
		}
		foreach ( var sp in sc.World.Spawned )
			parts.Add( "S" + sp.EntIndex + ":" + string.Join( ",", sp.Log ) + (sp.Phys!.MotionEnabled is { } sm ? " mo=" + sm : "") + (sp.Removed > 0 ? " removed" : "") );
		if ( PropLib.IsUnbreakable( sc.Wire, sc.Prop ) ) parts.Add( "unbreakable" );
		return string.Join( " ", parts );
	}

	[Theory, MemberData( nameof( Cases ) )]
	public void Signature( string signature, string code, string expected )
	{
		_ = signature;
		var sc = new GameScene();
		var ps = Setup( sc );
		string got = sc.Run( code );
		if ( expected.StartsWith( "~" ) ) got = "~" + Dump( sc, ps );
		Assert.Equal( expected, got );
	}
}
