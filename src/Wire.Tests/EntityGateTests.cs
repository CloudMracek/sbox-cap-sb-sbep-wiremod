using System.Collections.Generic;
using Wire.Gates;
using Xunit;

namespace Wire.Tests;

public class EntityGateTests
{
	static string Lbl( string key, object? o, params object?[] a ) => GateActions.Get( key )!.Label!( o!, a! );
	static Dictionary<string, object> Outs( params (string, object)[] kv )
	{
		var d = new Dictionary<string, object>();
		foreach ( var (k, v) in kv ) d[k] = v;
		return d;
	}
	static WireEntityRef R( IWireEntity e ) => WireEntityRef.Of( e );

	static void Near( Vec3 expected, object actual )
	{
		var v = (Vec3)actual;
		Assert.Equal( expected.X, v.X, 9 );
		Assert.Equal( expected.Y, v.Y, 9 );
		Assert.Equal( expected.Z, v.Z, 9 );
	}

	/// <summary>A world with a gate owner, a player and a prop at (100,0,0) turned 90 degrees (forward = +y).</summary>
	sealed class Scene
	{
		public readonly FakeWorld W = new();
		public readonly FakePlayer Ply = new( 1, "Bob" );
		public readonly FakePlayer Me = new( 2, "Gate Owner" );
		public readonly FakePhysics Phys = new() { Mass = 35, MassCenter = new Vec3( 1, 0, 0 ), Inertia = new Vec3( 1, 2, 3 ), AngleVelocity = new Vec3( 1, 2, 3 ) };
		public readonly FakeEntity Prop;

		public Scene()
		{
			Prop = new FakeEntity( 5, "prop_physics" ) { Pos = new Vec3( 100, 0, 0 ), Yaw = 90, Phys = Phys, Model = "models/props_c17/oildrum001.mdl" };
			W.GateOwner = Me;
			W.Entities[1] = Ply;
			W.Entities[5] = Prop;
		}

		/// <summary>Runs the gate once with the given inputs (as a timed gate's think would).</summary>
		public GateHarness Run( string key, params (string, object)[] inputs )
		{
			var h = new GateHarness( key, W );
			foreach ( var (k, v) in inputs ) h.Set( k, v );
			h.Gate.CalcOutput();
			return h;
		}

		public object Out( string key, object ent, string output = "Out" ) => Run( key, ("Ent", ent) ).Out( output );
	}

	[Fact]
	public void Category() => Assert.Equal( "Entity", GateActions.Get( "entity_pos" )!.Group );

	// ---- forces ----

	[Fact]
	public void ApplyForce()
	{
		var s = new Scene();
		s.Run( "entity_applyf", ("Ent", R( s.Prop )), ("Vec", new Vec3( 1, 2, 3 )) );
		Assert.Equal( new[] { new Vec3( 1, 2, 3 ) }, s.Phys.CenterForces );
		// clampForce: +-100000 * MaxVelocity (4000).
		s.Run( "entity_applyf", ("Ent", R( s.Prop )), ("Vec", new Vec3( 1e12, -1e12, double.NaN )) );
		Assert.Equal( new Vec3( 4e8, -4e8, -4e8 ), s.Phys.CenterForces[1] );
		// Zero force: nothing applied.
		s.Run( "entity_applyf", ("Ent", R( s.Prop )), ("Vec", Vec3.Zero) );
		Assert.Equal( 2, s.Phys.CenterForces.Count );
		// Physgun not allowed, or no gate owner: nothing.
		s.W.AllowPhysgun = false;
		s.Run( "entity_applyf", ("Ent", R( s.Prop )), ("Vec", new Vec3( 1, 0, 0 )) );
		s.W.AllowPhysgun = true;
		s.W.GateOwner = null;
		s.Run( "entity_applyf", ("Ent", R( s.Prop )), ("Vec", new Vec3( 1, 0, 0 )) );
		Assert.Equal( 2, s.Phys.CenterForces.Count );
		Assert.Equal( "(E):applyForce(V)", Lbl( "entity_applyf", null, "E", "V" ) );
	}

	[Fact]
	public void ApplyOffsetForce()
	{
		var s = new Scene();
		s.Run( "entity_applyof", ("Ent", R( s.Prop )), ("Vec", new Vec3( 1, 0, 0 )), ("Offset", new Vec3( 0, 0, 5 )) );
		Assert.Equal( new[] { (new Vec3( 1, 0, 0 ), new Vec3( 0, 0, 5 )) }, s.Phys.OffsetForces );
		Assert.Equal( "(E):applyForceOffset(V,O)", Lbl( "entity_applyof", null, "E", "V", "O" ) );
	}

	[Fact]
	public void ApplyAngularForce()
	{
		var s = new Scene();
		// Pitch 2 on the yaw-90 prop: forward (0,1,0), up (0,0,1); lever = up * 1, axis passed as the force.
		s.Run( "entity_applyaf", ("Ent", R( s.Prop )), ("Ang", new Ang( 2, 0, 0 )) );
		Assert.Equal( 2, s.Phys.OffsetForces.Count );
		Near( new Vec3( 0, 1, 0 ), s.Phys.OffsetForces[0].Force );
		Near( new Vec3( 0, 0, 1 ), s.Phys.OffsetForces[0].Position );
		Near( new Vec3( 0, -1, 0 ), s.Phys.OffsetForces[1].Force );
		Near( new Vec3( 0, 0, -1 ), s.Phys.OffsetForces[1].Position );
		// Yaw 4: left = -right = (-1,0,0), lever = forward * 2.
		s.Phys.OffsetForces.Clear();
		s.Run( "entity_applyaf", ("Ent", R( s.Prop )), ("Ang", new Ang( 0, 4, 0 )) );
		Near( new Vec3( -1, 0, 0 ), s.Phys.OffsetForces[0].Force );
		Near( new Vec3( 0, 2, 0 ), s.Phys.OffsetForces[0].Position );
		// Roll 6: up as the force, lever = left * 3.
		s.Phys.OffsetForces.Clear();
		s.Run( "entity_applyaf", ("Ent", R( s.Prop )), ("Ang", new Ang( 0, 0, 6 )) );
		Near( new Vec3( 0, 0, 1 ), s.Phys.OffsetForces[0].Force );
		Near( new Vec3( -3, 0, 0 ), s.Phys.OffsetForces[0].Position );
		Assert.Equal( "(E):applyAngForce(A)", Lbl( "entity_applyaf", null, "E", "A" ) );
	}

	[Fact]
	public void ApplyTorque()
	{
		var s = new Scene();
		// tq (0,0,10): |z| > 1 -> off (-10,0,0) -> scaled to length 5; dir = tq x off normalized = (0,-1,0).
		s.Run( "entity_applytorq", ("Ent", R( s.Prop )), ("Vec", new Vec3( 0, 0, 10 )) );
		Assert.Equal( 2, s.Phys.OffsetForces.Count );
		Near( new Vec3( 0, -1, 0 ), s.Phys.OffsetForces[0].Force );
		Near( new Vec3( -5, 0, 0 ), s.Phys.OffsetForces[0].Position );
		Near( new Vec3( 0, 1, 0 ), s.Phys.OffsetForces[1].Force );
		Near( new Vec3( 5, 0, 0 ), s.Phys.OffsetForces[1].Position );
		// tq (0,8,0): x and z small -> off (-8,0,0) -> (-4,0,0); dir = (0,8,0) x (-4,0,0) = (0,0,32) -> (0,0,1).
		s.Phys.OffsetForces.Clear();
		s.Run( "entity_applytorq", ("Ent", R( s.Prop )), ("Vec", new Vec3( 0, 8, 0 )) );
		Near( new Vec3( 0, 0, 1 ), s.Phys.OffsetForces[0].Force );
		Near( new Vec3( -4, 0, 0 ), s.Phys.OffsetForces[0].Position );
		Assert.Equal( "(E):applyTorque(V)", Lbl( "entity_applytorq", null, "E", "V" ) );
	}

	[Fact]
	public void SetVelocities()
	{
		var s = new Scene();
		s.Run( "entity_setvelocity", ("Ent", R( s.Prop )), ("Vec", new Vec3( 0, 0, 50 )) );
		Assert.Equal( new Vec3( 0, 0, 50 ), s.Phys.Velocity );
		// Zero is applied too.
		s.Run( "entity_setvelocity", ("Ent", R( s.Prop )), ("Vec", Vec3.Zero) );
		Assert.Equal( Vec3.Zero, s.Phys.Velocity );
		Assert.Equal( 2, s.Phys.SetVelocityCalls );
		s.Run( "entity_setanglevelocity", ("Ent", R( s.Prop )), ("Vec", new Vec3( 1e12, 0, 0 )) );
		Assert.Equal( new Vec3( 4e8, 0, 0 ), s.Phys.AngleVelocity );
		Assert.Equal( "(E):setVelocity(V)", Lbl( "entity_setvelocity", null, "E", "V" ) );
		Assert.Equal( "(E):setAngleVelocity(V)", Lbl( "entity_setanglevelocity", null, "E", "V" ) );
	}

	[Fact]
	public void SetMass()
	{
		var s = new Scene();
		s.Run( "entity_setmass", ("Ent", R( s.Prop )), ("Val", 1e6) );
		Assert.Equal( 50000, s.Phys.Mass );
		s.Run( "entity_setmass", ("Ent", R( s.Prop )), ("Val", -3.0) );
		Assert.Equal( 0.001, s.Phys.Mass );
		Assert.All( s.W.ToolChecks, t => Assert.Equal( "weight", t ) ); // asked on every input change
		s.W.AllowTool = false;
		s.Run( "entity_setmass", ("Ent", R( s.Prop )), ("Val", 7.0) );
		Assert.Equal( 0.001, s.Phys.Mass );
		Assert.Equal( "setMass(E , 7)", Lbl( "entity_setmass", null, "E", 7.0 ) );
	}

	[Fact]
	public void SetColor()
	{
		var s = new Scene();
		s.Run( "entity_setcol", ("Ent", R( s.Prop )), ("Col", new Vec3( 300, 20, -5 )) );
		// Color() caps at 255 but does not floor at 0.
		Assert.Equal( new WireColor( 255, 20, -5, 255 ), s.Prop.Color );
		Assert.Equal( "color", s.W.ToolChecks[0] );
		Assert.Equal( new Vec3( 255, 20, -5 ), s.Out( "entity_clr", R( s.Prop ) ) );
		Assert.Equal( "setColor(E ,(300,20,-5) )", Lbl( "entity_setcol", null, "E", new Vec3( 300, 20, -5 ) ) );
		Assert.Equal( "setColor(E ,(0,0,0) )", Lbl( "entity_setcol", null, "E", "Col" ) );
		Assert.Equal( "color(E) = (10,20,30)", Lbl( "entity_clr", new Vec3( 10, 20, 30 ), "E" ) );
	}

	// ---- identity ----

	[Fact]
	public void Identity()
	{
		var s = new Scene();
		Assert.Equal( "prop_physics", s.Out( "entity_class", R( s.Prop ) ) );
		Assert.Equal( "", s.Out( "entity_class", WireEntityRef.Null ) );
		Assert.Equal( "models/props_c17/oildrum001.mdl", s.Out( "entity_model", R( s.Prop ) ) );
		Assert.Equal( "STEAM_0:1:2345", s.Out( "entity_steamid", R( s.Ply ) ) );
		Assert.Equal( "", s.Out( "entity_steamid", R( s.Prop ) ) );
		Assert.Equal( "Bob", s.Out( "entity_name", R( s.Ply ) ) );
		Assert.Equal( "", s.Out( "entity_name", R( s.Prop ) ) );
		Assert.Equal( 5.0, s.Run( "entity_entid", ("A", R( s.Prop )) ).Out() );
		Assert.Equal( 0.0, s.Run( "entity_entid", ("A", WireEntityRef.Null) ).Out() );
		Assert.Same( R( s.Prop ), s.Run( "entity_id2ent", ("A", 5.0) ).Out() );
		Assert.Same( R( s.Prop ), s.Run( "entity_id2ent", ("A", 5.7) ).Out() ); // Entity() truncates
		Assert.Same( WireEntityRef.Null, s.Run( "entity_id2ent", ("A", 9.0) ).Out() );
		// Entity(0) is the world, which is not IsValid.
		s.W.Entities[0] = new FakeEntity( 0, "worldspawn" ) { World = true, IsValid = false };
		Assert.Same( WireEntityRef.Null, s.Run( "entity_id2ent", ("A", 0.0) ).Out() );
		Assert.Equal( 1.0, s.Run( "entity_isvalid", ("A", R( s.Prop )) ).Out() );
		Assert.Equal( 0.0, s.Run( "entity_isvalid", ("A", WireEntityRef.Null) ).Out() );

		Assert.Equal( "Class = \"prop_physics\"", Lbl( "entity_class", "prop_physics" ) );
		Assert.Equal( "Model = \"m.mdl\"", Lbl( "entity_model", "m.mdl" ) );
		Assert.Equal( "SteamID = \"STEAM_0:1:2\"", Lbl( "entity_steamid", "STEAM_0:1:2" ) );
		Assert.Equal( "name(E) = Bob", Lbl( "entity_name", "Bob", "E" ) );
		Assert.Equal( "entID(A) = 5", Lbl( "entity_entid", 5.0, "A" ) );
		Assert.Equal( "Entity(5) = Entity [5][prop_physics]", Lbl( "entity_id2ent", R( s.Prop ), 5.0 ) );
		Assert.Equal( "Entity(5) = Player [1][Bob]", Lbl( "entity_id2ent", R( s.Ply ), 5.0 ) );
		Assert.Equal( "isValid(A) = 1", Lbl( "entity_isvalid", 1.0, "A" ) );
	}

	[Fact]
	public void EqualAndSelect()
	{
		var s = new Scene();
		Assert.Equal( 1.0, s.Run( "entity_equal", ("A", R( s.Prop )), ("B", R( s.Prop )) ).Out() );
		Assert.Equal( 0.0, s.Run( "entity_equal", ("A", R( s.Prop )), ("B", R( s.Ply )) ).Out() );
		Assert.Equal( 1.0, s.Run( "entity_equal", ("A", WireEntityRef.Null), ("B", WireEntityRef.Null) ).Out() );
		Assert.Equal( 0.0, s.Run( "entity_inequal", ("A", R( s.Prop )), ("B", R( s.Prop )) ).Out() );
		Assert.Equal( 1.0, s.Run( "entity_inequal", ("A", R( s.Prop )), ("B", R( s.Ply )) ).Out() );
		Assert.Equal( "(A  = =  B) = 1", Lbl( "entity_equal", 1.0, "A", "B" ) );
		Assert.Equal( "(A  ! =  B) = 0", Lbl( "entity_inequal", 0.0, "A", "B" ) );

		var sel = new[] { ("A", (object)R( s.Ply )), ("B", R( s.Prop )) };
		Assert.Same( R( s.Prop ), s.Run( "entity_select", ("Choice", 2.0), sel[0], sel[1] ).Out() );
		// The clamped choice is discarded: out-of-range and fractional choices index nil.
		Assert.Same( WireEntityRef.Null, s.Run( "entity_select", ("Choice", 1.5), sel[0], sel[1] ).Out() );
		Assert.Same( WireEntityRef.Null, s.Run( "entity_select", ("Choice", 12.0), sel[0], sel[1] ).Out() );
		Assert.Equal( "select(C) = O", Lbl( "entity_select", "O", "C" ) );
	}

	// ---- position and orientation ----

	[Fact]
	public void Transform()
	{
		var s = new Scene();
		var p = R( s.Prop );
		Assert.Equal( new Vec3( 100, 0, 0 ), s.Out( "entity_pos", p ) );
		Assert.Equal( Vec3.Zero, s.Out( "entity_pos", WireEntityRef.Null ) );
		Assert.Equal( new Ang( 0, 90, 0 ), s.Out( "entity_angles", p ) );

		var flat = new FakeEntity( 8, "prop_physics" );
		var h = s.Run( "entity_fruvecs", ("Ent", R( flat )) );
		Assert.Equal( new Vec3( 1, 0, 0 ), h.Out( "Forward" ) );
		Assert.Equal( new Vec3( 0, -1, 0 ), h.Out( "Right" ) );
		Assert.Equal( new Vec3( 0, 0, 1 ), h.Out( "Up" ) );

		// Yaw 90 at (100,0,0): local x is world +y, local y is world -x.
		Near( new Vec3( 100, 10, 0 ), s.Run( "entity_loc2wor", ("Ent", p), ("Vec", new Vec3( 10, 0, 0 )) ).Out() );
		Near( new Vec3( 10, 0, 0 ), s.Run( "entity_wor2loc", ("Ent", p), ("Vec", new Vec3( 100, 10, 0 )) ).Out() );
		Near( new Vec3( 0, -5, 0 ), s.Run( "entity_wor2loc", ("Ent", p), ("Vec", new Vec3( 105, 0, 0 )) ).Out() );
		Assert.Equal( new Ang( 0, 100, 0 ), s.Run( "entity_loc2worang", ("Ent", p), ("Ang", new Ang( 0, 10, 0 )) ).Out() );
		Assert.Equal( new Ang( 0, 10, 0 ), s.Run( "entity_wor2locang", ("Ent", p), ("Ang", new Ang( 0, 100, 0 )) ).Out() );

		Assert.Equal( "Position = (100,0,0)", Lbl( "entity_pos", new Vec3( 100.7, 0, 0 ) ) );
		Assert.Equal( "Angles = (0,90,0)", Lbl( "entity_angles", new Ang( 0, 90, 0 ) ) );
		Assert.Equal( "Forward = (1.000000 , 0.000000 , 0.000000)\nUp = (0.000000 , 0.000000 , 1.000000)\nRight = (0.000000 , -1.000000 , 0.000000)",
			Lbl( "entity_fruvecs", Outs( ("Forward", new Vec3( 1, 0, 0 )), ("Right", new Vec3( 0, -1, 0 )), ("Up", new Vec3( 0, 0, 1 )) ) ) );
		Assert.Equal( "Local To World Vector = (1.000000 , 2.000000 , 3.000000)", Lbl( "entity_loc2wor", new Vec3( 1, 2, 3 ) ) );
		Assert.Equal( "World To Local Vector = (1.000000 , 2.000000 , 3.000000)", Lbl( "entity_wor2loc", new Vec3( 1, 2, 3 ) ) );
		Assert.Equal( "World To Local (Vector)", GateActions.Get( "entity_wor2loc" )!.Name ); // the second definition wins
		Assert.Equal( "Local To World Angles = (1,2,3)", Lbl( "entity_loc2worang", new Ang( 1, 2, 3 ) ) );
		Assert.Equal( "World To Local Angles = (1,2,3)", Lbl( "entity_wor2locang", new Ang( 1, 2, 3 ) ) );
	}

	[Fact]
	public void Velocities()
	{
		var s = new Scene();
		s.Prop.Velocity = new Vec3( 0, 10, 0 );
		var p = R( s.Prop );
		Assert.Equal( new Vec3( 0, 10, 0 ), s.Out( "entity_vel", p ) );
		// Moving along its own forward axis: local velocity (10,0,0).
		Near( new Vec3( 10, 0, 0 ), s.Out( "entity_vell", p ) );
		// GetAngleVelocity (x=roll, y=pitch, z=yaw rates) -> Angle(y, z, x).
		Assert.Equal( new Ang( 2, 3, 1 ), s.Out( "entity_angvel", p ) );
		Assert.Equal( new Vec3( 1, 2, 3 ), s.Out( "entity_angvelvec", p ) );
		s.Prop.Phys = null;
		Assert.Equal( Ang.Zero, s.Out( "entity_angvel", p ) );
		Assert.Equal( Vec3.Zero, s.Out( "entity_angvelvec", p ) );

		Assert.Equal( "Velocity = (0.000000 , 10.000000 , 0.000000)", Lbl( "entity_vel", new Vec3( 0, 10, 0 ) ) );
		Assert.Equal( "Velocity (local) = (10.000000 , 0.000000 , 0.000000)", Lbl( "entity_vell", new Vec3( 10, 0, 0 ) ) );
		Assert.Equal( "Angular Velocity = (2.000000 , 3.000000 , 1.000000)", Lbl( "entity_angvel", new Ang( 2, 3, 1 ) ) );
		Assert.Equal( "Angular Velocity = (1.000000 , 2.000000 , 3.000000)", Lbl( "entity_angvelvec", new Vec3( 1, 2, 3 ) ) );
	}

	[Fact]
	public void BearingElevationHeading()
	{
		var s = new Scene();
		var flat = R( new FakeEntity( 8, "prop_physics" ) );
		Assert.Equal( 90, (double)s.Run( "entity_bearing", ("Entity", flat), ("Position", new Vec3( 0, 10, 0 )) ).Out(), 9 );
		Assert.Equal( -45, (double)s.Run( "entity_bearing", ("Entity", flat), ("Position", new Vec3( 5, -5, 0 )) ).Out(), 9 );
		Assert.Equal( 45, (double)s.Run( "entity_elevation", ("Entity", flat), ("Position", new Vec3( 10, 0, 10 )) ).Out(), 9 );
		Assert.Equal( 0.0, s.Run( "entity_bearing", ("Entity", WireEntityRef.Null), ("Position", new Vec3( 0, 10, 0 )) ).Out() );
		var h = s.Run( "entity_heading", ("Entity", flat), ("Position", new Vec3( 0, 10, 10 )) );
		Assert.Equal( 90, h.N( "Bearing" ), 9 );
		Assert.Equal( 45, h.N( "Elevation" ), 9 );
		var hd = (Ang)h.Out( "Heading" );
		Assert.Equal( 90, hd.P, 9 );
		Assert.Equal( 45, hd.Y, 9 );
		Assert.Equal( 0, hd.R );

		Assert.Equal( "E:Bearing(P) = 90", Lbl( "entity_bearing", 90.0, "E", "P" ) );
		Assert.Equal( "E:Elevation(P) = 45.5", Lbl( "entity_elevation", 45.5, "E", "P" ) );
		Assert.Equal( "E:Heading(P) = 90.000 45.000 0.000", Lbl( "entity_heading", Outs( ("Heading", new Ang( 90, 45, 0 )) ), "E", "P" ) );
		// Concatenating an entity is a Lua error: the label is dropped.
		Assert.Throws<System.InvalidCastException>( () => Lbl( "entity_bearing", 90.0, flat, new Vec3( 0, 0, 0 ) ) );
	}

	// ---- physics ----

	[Fact]
	public void Physics()
	{
		var s = new Scene();
		var p = R( s.Prop );
		Assert.Equal( 35.0, s.Out( "entity_mass", p ) );
		// Mass center (1,0,0) local -> world (100,1,0) on the yaw-90 prop.
		Near( new Vec3( 100, 1, 0 ), s.Out( "entity_masscenter", p ) );
		Assert.Equal( new Vec3( 1, 0, 0 ), s.Out( "entity_masscenterlocal", p ) );
		Assert.Equal( new Vec3( 1, 2, 3 ), s.Out( "entity_inertia", p ) );
		Assert.Equal( 0.0, s.Out( "entity_isfrozen", p ) );
		s.Phys.Moveable = false;
		Assert.Equal( 1.0, s.Out( "entity_isfrozen", p ) );
		s.Phys.IsValid = false;
		Assert.Equal( 0.0, s.Out( "entity_isfrozen", p ) );
		Assert.Equal( 0.0, s.Out( "entity_mass", p ) );
		Assert.Equal( Vec3.Zero, s.Out( "entity_masscenter", p ) );

		Assert.Equal( "Mass = 35", Lbl( "entity_mass", 35.0 ) );
		Assert.Equal( "Mass Center = (100,1,0)", Lbl( "entity_masscenter", new Vec3( 100, 1, 0 ) ) );
		Assert.Equal( "Mass Center (local) = (1,0,0)", Lbl( "entity_masscenterlocal", new Vec3( 1, 0, 0 ) ) );
		// The label reads the undefined global Ent.
		Assert.Equal( "inertia(nil) = (1,2,3)", Lbl( "entity_inertia", new Vec3( 1, 2, 3 ), "A" ) );
		Assert.Equal( "Is Frozen = 1", Lbl( "entity_isfrozen", 1.0 ) );
	}

	// ---- state ----

	[Fact]
	public void Flags()
	{
		var s = new Scene();
		var e = new FakeEntity( 9, "npc_zombie" ) { Npc = true, Vehicle = true, Weapon = true, World = true, OnGround = true, OnFire = true, Held = true, Water = 2 };
		foreach ( var key in new[] { "entity_isnpc", "entity_isvehicle", "entity_isweapon", "entity_isworld", "entity_isongrnd", "entity_isonfire", "entity_isheld", "entity_isunderwater" } )
		{
			Assert.Equal( 1.0, s.Out( key, R( e ) ) );
			Assert.Equal( 0.0, s.Out( key, R( s.Prop ) ) );
			Assert.Equal( 0.0, s.Out( key, WireEntityRef.Null ) );
		}
		Assert.Equal( 1.0, s.Out( "entity_isplayer", R( s.Ply ) ) );
		Assert.Equal( 0.0, s.Out( "entity_isplayer", R( s.Prop ) ) );
		// The world entity is never IsValid in GMod.
		var world = new FakeEntity( 0, "worldspawn" ) { World = true, IsValid = false };
		Assert.Equal( 0.0, s.Out( "entity_isworld", R( world ) ) );

		Assert.Equal( "Is Player = 1", Lbl( "entity_isplayer", 1.0 ) );
		Assert.Equal( "Is NPC = 0", Lbl( "entity_isnpc", 0.0 ) );
		Assert.Equal( "Is Vehicle = 1", Lbl( "entity_isvehicle", 1.0 ) );
		Assert.Equal( "Is World = 1", Lbl( "entity_isworld", 1.0 ) );
		Assert.Equal( "Is On Ground = 1", Lbl( "entity_isongrnd", 1.0 ) );
		Assert.Equal( "Is Under Water = 1", Lbl( "entity_isunderwater", 1.0 ) );
		Assert.Equal( "Is Player Holding = 1", Lbl( "entity_isheld", 1.0 ) );
		Assert.Equal( "Is On Fire = 1", Lbl( "entity_isonfire", 1.0 ) );
		Assert.Equal( "Is Weapon = 1", Lbl( "entity_isweapon", 1.0 ) );
	}

	[Fact]
	public void EntityState()
	{
		var s = new Scene();
		var e = new FakeEntity( 9, "prop_physics" ) { HealthValue = 75, Radius = 30.5, Material = "models/debug", Skin = 2, MoveType = 8 };
		Assert.Equal( 75.0, s.Out( "entity_health", R( e ) ) );
		Assert.Equal( 30.5, s.Out( "entity_radius", R( e ) ) );
		Assert.Equal( "models/debug", s.Out( "entity_material", R( e ) ) );
		Assert.Equal( 2.0, s.Out( "entity_skin", R( e ) ) );
		Assert.Equal( "NOCLIP", s.Out( "entity_getmovetype", R( e ) ) );
		Assert.Equal( "NONE", s.Out( "entity_getmovetype", WireEntityRef.Null ) );
		e.MoveType = 42; // not in the table: nil -> ""
		Assert.Equal( "", s.Out( "entity_getmovetype", R( e ) ) );

		Assert.Equal( "Health = 75", Lbl( "entity_health", 75.0 ) );
		Assert.Equal( "Radius = 30", Lbl( "entity_radius", 30.5 ) );
		Assert.Equal( "Material = \"models/debug\"", Lbl( "entity_material", "models/debug" ) );
		Assert.Equal( "Skin = 2", Lbl( "entity_skin", 2.0 ) );
		Assert.Equal( "getMoveType(Entity [9][prop_physics]) = NOCLIP", Lbl( "entity_getmovetype", "NOCLIP", R( e ) ) );
	}

	[Fact]
	public void Owner()
	{
		var s = new Scene();
		s.Prop.Owner = s.Ply;
		Assert.Same( R( s.Ply ), s.Out( "entity_owner", R( s.Prop ) ) );
		// No owner, or no entity: the gate's own owner.
		s.Prop.Owner = null;
		Assert.Same( R( s.Me ), s.Out( "entity_owner", R( s.Prop ) ) );
		Assert.Same( R( s.Me ), s.Out( "entity_owner", WireEntityRef.Null ) );
		Assert.Equal( "owner(E) = Player [2][Gate Owner]", Lbl( "entity_owner", R( s.Me ), "E" ) );
	}

	[Fact]
	public void IsAlive()
	{
		var s = new Scene();
		Assert.Equal( 1.0, s.Out( "entity_isalive", R( s.Ply ) ) );
		s.Ply.IsAlive = false;
		Assert.Equal( 0.0, s.Out( "entity_isalive", R( s.Ply ) ) );
		Assert.Equal( 0.0, s.Out( "entity_isalive", WireEntityRef.Null ) );
		// Ent:Alive() on a prop is a Lua error.
		var h = new GateHarness( "entity_isalive", s.W ).Set( "Ent", R( s.Prop ) );
		Assert.Throws<WireException>( () => h.Gate.CalcOutput() );
		Assert.Equal( "Alive = 1", Lbl( "entity_isalive", 1.0 ) );
	}

	// ---- players ----

	[Fact]
	public void PlayerState()
	{
		var s = new Scene();
		s.Ply.IsCrouching = true;
		s.Ply.ArmorValue = 50;
		s.Ply.Kills = 7;
		s.Ply.DeathCount = 3;
		s.Ply.InVeh = true;
		s.Ply.Connected = 123.5;
		var p = R( s.Ply );
		Assert.Equal( 1.0, s.Out( "entity_iscrouching", p ) );
		Assert.Equal( 0.0, s.Out( "entity_iscrouching", R( s.Prop ) ) );
		Assert.Equal( 50.0, s.Out( "player_armor", p ) );
		Assert.Equal( 0.0, s.Out( "player_armor", R( s.Prop ) ) );
		var kd = s.Run( "player_kd", ("Ent", p) );
		Assert.Equal( 7.0, kd.N( "Kills" ) );
		Assert.Equal( 3.0, kd.N( "Deaths" ) );
		Assert.Equal( 0.0, s.Run( "player_kd", ("Ent", R( s.Prop )) ).N( "Kills" ) );
		var team = s.Run( "player_team", ("Ent", p) );
		Assert.Equal( 1001.0, team.N( "Team" ) );
		Assert.Equal( "Unassigned", team.Out( "TeamName" ) );
		team = s.Run( "player_team", ("Ent", R( s.Prop )) );
		Assert.Equal( -1.0, team.N( "Team" ) );
		Assert.Equal( "(none)", team.Out( "TeamName" ) );
		Assert.Equal( 1.0, s.Out( "player_invehicle", p ) );
		Assert.Equal( 0.0, s.Out( "player_invehicle", R( s.Prop ) ) );
		Assert.Equal( 123.5, s.Out( "player_connected", p ) );
		Assert.Equal( 0.0, s.Out( "player_connected", R( s.Prop ) ) );

		Assert.Equal( "Crouching = 1", Lbl( "entity_iscrouching", 1.0 ) );
		Assert.Equal( "Armor = 50", Lbl( "player_armor", 50.0 ) );
		Assert.Equal( "Kills: 7  Deaths: 3", Lbl( "player_kd", Outs( ("Kills", 7.0), ("Deaths", 3.0) ) ) );
		Assert.Equal( "Team: Unassigned (1001)", Lbl( "player_team", Outs( ("Team", 1001.0), ("TeamName", "Unassigned") ) ) );
		Assert.Equal( "Is In Vehicle = 1", Lbl( "player_invehicle", 1.0 ) );
		Assert.Equal( "Time Connected = 123", Lbl( "player_connected", 123.5 ) );
	}

	[Fact]
	public void Aim()
	{
		var s = new Scene();
		s.Ply.Aim = new Vec3( 0, 0, -1 );
		s.Ply.EyeTrace = new TraceResult { Entity = s.Prop, HitPos = new Vec3( 100, 0, 0 ), Normal = new Vec3( 1, 0, 0 ) };
		s.Ply.Eye = new Vec3( 0, 0, 64 );
		var p = R( s.Ply );
		Assert.Same( R( s.Prop ), s.Out( "entity_aimentity", p ) );
		Assert.Same( WireEntityRef.Null, s.Out( "entity_aimentity", R( s.Prop ) ) );
		Assert.Equal( new Vec3( 0, 0, -1 ), s.Out( "entity_aimenormal", p ) );
		// Non-players: their forward vector.
		Near( new Vec3( 0, 1, 0 ), s.Out( "entity_aimenormal", R( s.Prop ) ) );
		Assert.Equal( new Vec3( 1, 0, 0 ), s.Out( "entity_aimedirection", p ) );
		Assert.Equal( Vec3.Zero, s.Out( "entity_aimedirection", R( s.Prop ) ) );
		Assert.Equal( new Vec3( 100, 0, 0 ), s.Out( "entity_aimpos", p ) );
		Assert.Equal( new Vec3( 0, 0, 64 ), s.Out( "entity_eyepos", p ) );
		Assert.Equal( Vec3.Zero, s.Out( "entity_eyepos", R( s.Prop ) ) );

		Assert.Equal( "Aim Entity = Entity [5][prop_physics]", Lbl( "entity_aimentity", R( s.Prop ) ) );
		Assert.Equal( "Aim Normal (E) = (0,0,-1)", Lbl( "entity_aimenormal", new Vec3( 0, 0, -1 ), "E" ) );
		Assert.Equal( "Aim Direction (E) = (1,0,0)", Lbl( "entity_aimedirection", new Vec3( 1, 0, 0 ), "E" ) );
		Assert.Equal( "Aim Position = (100.000000 , 0.000000 , 0.000000)", Lbl( "entity_aimpos", new Vec3( 100, 0, 0 ) ) );
		Assert.Equal( "eyePos(Player [1][Bob]) = (0,0,64)", Lbl( "entity_eyepos", new Vec3( 0, 0, 64 ), p ) );
	}

	[Fact]
	public void Vehicles()
	{
		var s = new Scene();
		var car = new FakeEntity( 20, "prop_vehicle_jeep" ) { Vehicle = true, Driver = s.Ply };
		s.Ply.Vehicle_ = car;
		Assert.Same( R( s.Ply ), s.Out( "entity_driver", R( car ) ) );
		Assert.Same( WireEntityRef.Null, s.Out( "entity_driver", R( s.Prop ) ) );
		Assert.Same( R( car ), s.Out( "entity_vehicle", R( s.Ply ) ) );
		Assert.Same( WireEntityRef.Null, s.Out( "entity_vehicle", R( s.Prop ) ) );
		Assert.Equal( "Driver: Bob", Lbl( "entity_driver", R( s.Ply ) ) );
		Assert.Equal( "Driver: NULL", Lbl( "entity_driver", WireEntityRef.Null ) );
		Assert.Equal( "vehicle(Player [1][Bob]) = Vehicle [20][prop_vehicle_jeep]", Lbl( "entity_vehicle", R( car ), R( s.Ply ) ) );
	}

	[Fact]
	public void Weapons()
	{
		var s = new Scene();
		var gun = new FakeEntity( 30, "weapon_pistol" ) { Weapon = true };
		var crowbar = new FakeEntity( 31, "weapon_crowbar" ) { Weapon = true };
		s.Ply.ActiveWeapon = gun;
		s.Ply.Weapons.AddRange( new[] { crowbar, gun } );
		Assert.Same( R( gun ), s.Out( "entity_activeweapon", R( s.Ply ) ) );
		Assert.Same( WireEntityRef.Null, s.Out( "entity_activeweapon", R( s.Prop ) ) );
		Assert.Equal( new object[] { R( crowbar ), R( gun ) }, (List<object>)s.Out( "entity_weapons", R( s.Ply ) ) );
		Assert.Empty( (List<object>)s.Out( "entity_weapons", R( s.Prop ) ) );
		Assert.Equal( "activeWeapon(E) = weapon_pistol", Lbl( "entity_activeweapon", R( gun ), "E" ) );
		Assert.Equal( "activeWeapon(E) = none", Lbl( "entity_activeweapon", WireEntityRef.Null, "E" ) );
		Assert.Equal( "Weapons(E) = 2 items", Lbl( "entity_weapons", new List<object> { 1.0, 2.0 }, "E" ) );
	}

	// ---- model data ----

	[Fact]
	public void Attachments()
	{
		var s = new Scene();
		s.Prop.Attachments = new() { new GameAttachment( 1, "muzzle" ), new GameAttachment( 2, "eyes" ) };
		s.Prop.Poses[1] = new AttachmentPose( new Vec3( 1, 2, 3 ), new Ang( 4, 5, 6 ) );
		s.Prop.Poses[2] = new AttachmentPose( new Vec3( 7, 8, 9 ), new Ang( 10, 11, 12 ) );
		var p = R( s.Prop );
		var all = s.Run( "entity_getattachments", ("Ent", p) );
		Assert.Equal( new object[] { 1.0, 2.0 }, (List<object>)all.Out( "IDs" ) );
		Assert.Equal( new object[] { "muzzle", "eyes" }, (List<object>)all.Out( "Names" ) );
		Assert.Empty( (List<object>)s.Run( "entity_getattachments", ("Ent", R( s.Ply )) ).Out( "IDs" ) );

		var one = s.Run( "entity_getattachment", ("Ent", p), ("ID", 1.0), ("Return Position", 1.0), ("Return Angles", 1.0) );
		Assert.Equal( new Vec3( 1, 2, 3 ), one.Out( "Position" ) );
		Assert.Equal( new Ang( 4, 5, 6 ), one.Out( "Angles" ) );
		// The name wins over the ID; only the requested parts are output.
		one = s.Run( "entity_getattachment", ("Ent", p), ("ID", 1.0), ("Name", "eyes"), ("Return Position", 1.0) );
		Assert.Equal( new Vec3( 7, 8, 9 ), one.Out( "Position" ) );
		Assert.Equal( Ang.Zero, one.Out( "Angles" ) );
		// An unknown name falls back to the ID; ID 0 is nothing.
		one = s.Run( "entity_getattachment", ("Ent", p), ("ID", 0.0), ("Name", "nope"), ("Return Position", 1.0) );
		Assert.Equal( Vec3.Zero, one.Out( "Position" ) );

		Assert.Equal( "Attachments: 2 found", Lbl( "entity_getattachments", Outs( ("IDs", new List<object> { 1.0, 2.0 }), ("Names", new List<object>()) ) ) );
		Assert.Equal( "attachment(E, id=1, name=\"eyes\") Pos=(7,8,9) Ang=(10,11,12)",
			Lbl( "entity_getattachment", Outs( ("Position", new Vec3( 7, 8, 9 )), ("Angles", new Ang( 10, 11, 12 )) ), "E", 1.0, "eyes" ) );
	}

	[Fact]
	public void Children()
	{
		var s = new Scene();
		var a = new FakeEntity( 40, "prop_physics" );
		var gone = new FakeEntity( 41, "prop_physics" ) { IsValid = false };
		s.Prop.Children.AddRange( new[] { a, gone } );
		var h = s.Run( "entity_getchildren", ("Ent", R( s.Prop )) );
		Assert.Equal( new object[] { R( a ) }, (List<object>)h.Out( "Children" ) );
		Assert.Equal( 1.0, h.N( "Count" ) );
		Assert.Equal( 0.0, s.Run( "entity_getchildren", ("Ent", WireEntityRef.Null) ).N( "Count" ) );
		Assert.Equal( "Children: 1 found", Lbl( "entity_getchildren", Outs( ("Children", new List<object>()), ("Count", 1.0) ) ) );
	}
}
