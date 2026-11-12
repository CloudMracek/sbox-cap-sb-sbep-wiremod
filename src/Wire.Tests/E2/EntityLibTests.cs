using System.Collections.Generic;
using System.Linq;
using Wire.E2;
using Wire.E2.Lib;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// core/entity.lua; expectations derived by hand. The chip belongs to Bob (multiplayer, so ownership counts).
/// Inputs: E is Bob's jeep (driven by Eve), P Bob's prop at (10,20,30) with yaw 0, O Eve's prop with yaw 90,
/// B Bob, Y Eve, X an NPC, W Eve's pistol, N NULL. The result is S, then " | " and the side effects the fakes
/// recorded. A code starting with "!" runs @strict (so throws are errors); " ;; " separates scripts run by fresh
/// chips one tick apart.
/// </summary>
public class EntityLibTests
{
	sealed class Scene
	{
		public readonly FakeWorld World = new();
		public readonly FakePlayer Bob = new( 1, "Bob" ), Eve = new( 2, "Eve" );
		public readonly FakeEntity Car = new( 20, "prop_vehicle_jeep" ), Prop = new( 21, "prop_physics" ), Other = new( 22, "prop_physics" ),
			Npc = new( 23, "npc_citizen" ), Gun = new( 24, "weapon_pistol" ), Sun = new( 25, "env_sun" );
		public readonly WireWorld Wire;
		public E2Chip Chip = null!;
		readonly List<FakeEntity> chipEnts = new();

		public Scene()
		{
			Wire = new WireWorld { Game = World };
			World.GateOwner = Bob;
			Eve.Steam = "STEAM_0:0:99";
			Bob.OnGround = true;
			Bob.Phys = new FakePhysics();
			Bob.GroundEntity = Prop;

			Car.Vehicle = true;
			Car.Owner = Bob;
			Car.Driver = Eve;
			Car.VehicleName = "car";
			Eve.Vehicle_ = Car;
			Eve.InVeh = true;
			Eve.Weapons.Add( Gun );
			Gun.Weapon = true;
			Gun.Owner = Eve;

			Prop.Owner = Bob;
			Prop.Pos = new Vec3( 10, 20, 30 );
			Prop.Velocity = new Vec3( 1, 2, 3 );
			Prop.Model = "models/a.mdl";
			Prop.Material = "m/base";
			Prop.Skin = 2;
			Prop.HealthValue = 50;
			Prop.MaxHealthValue = 100;
			Prop.Radius = 12;
			Prop.Name = "door1";
			Prop.MapId = 1234;
			Prop.CreationId = 77;
			Prop.CreationTime = 3.5;
			Prop.GroundSpeed = new Vec3( 4, 5, 0 );
			Prop.Water = 1;
			Prop.Held = true;
			Prop.ModelScale = 1.5;
			Prop.Gravity = 0.5;
			Prop.FlexScale = 2;
			Prop.Effects = 48;
			Prop.SkinCountValue = 3;
			Prop.SubMaterials[0] = "sub0";
			Prop.Materials.AddRange( new[] { "m/a", "m/b" } );
			Prop.BodygroupInfo.AddRange( new[] { ("body", 2), ("wheels", 4) } );
			Prop.Flexes.AddRange( new[] { "base", "smile", "blink" } );
			Prop.FlexWeights[1] = 0.5;
			Prop.FlexManipulator = true;
			Prop.Bones.AddRange( new[] { "root", "spine", "head" } );
			Prop.Attachments = new() { new GameAttachment( 1, "muzzle" ), new GameAttachment( 2, "eyes" ) };
			Prop.Poses[1] = new AttachmentPose( new Vec3( 1, 2, 3 ), new Ang( 4, 5, 6 ) );
			Prop.KeyValues.AddRange( new KeyValuePair<string, object>[]
			{
				new( "model", "models/a.mdl" ), new( "health", 50.0 ), new( "enabled", true ),
				new( "origin", new Vec3( 10, 20, 30 ) ), new( "target", Other ), new( "parent", Car ),
			} );
			Prop.Editable = true;
			Prop.EditingData.Add( new( "Speed", "Float" ) );
			Prop.NetworkKeyValues["Speed"] = "5";
			Prop.Phys = new FakePhysics
			{
				Velocity = new Vec3( 1, 2, 3 ), AngleVelocity = new Vec3( 1, 2, 3 ), MassCenter = new Vec3( 0, 0, 1 ),
				Inertia = new Vec3( 5, 6, 7 ), Stress = 0.5, InvInertia = new Vec3( 2, 1, 3 ),
			};
			Prop.Phys.Friction.Add( new FrictionContact( 1, 0.5, 2, new Vec3( 0, 0, 1 ), new Vec3( 1, 2, 3 ) ) );

			Other.Owner = Eve;
			Other.Yaw = 90;
			Other.NoDraw = true;
			Other.Phys = new FakePhysics { Moveable = false, Asleep = true, GravityEnabled = false, Penetrating = true };

			Npc.Npc = true;
			Npc.NextBot = true;
			Npc.Ragdoll = true;
			Sun.KeyValues.Add( new( "sun_dir", new Vec3( 0, 0, -1 ) ) );

			foreach ( var e in new FakeEntity[] { Bob, Eve, Car, Prop, Other, Npc, Gun, Sun } )
			{
				World.Entities[e.EntIndex] = e;
				World.All.Add( e );
			}
			World.Players.AddRange( new[] { Bob, Eve } );
		}

		public string Run( string code )
		{
			bool strict = code.StartsWith( "!" );
			if ( strict ) code = code.Substring( 1 );
			string? result = null;
			foreach ( var part in code.Split( " ;; " ) )
			{
				if ( result != null ) Wire.Tick();
				result = RunOne( part, strict );
				if ( result.StartsWith( "error: " ) ) break;
			}
			var fx = Effects().ToList();
			return fx.Count == 0 ? result! : result + " | " + string.Join( " ", fx );
		}

		string RunOne( string code, bool strict )
		{
			Chip = new E2Chip( Wire ) { Owner = Bob };
			Chip.Setup( (strict ? "@strict\n" : "")
				+ "@inputs E:entity P:entity O:entity B:entity Y:entity X:entity W:entity N:entity Q\n@outputs S:string\n"
				+ "if (inputClkName() == \"Q\") {\n" + code + "\n}" );
			Assert.False( Chip.HasError, Chip.LastError );
			var ce = (FakeEntity)World.EntityOf( Chip )!;
			ce.Phys ??= new FakePhysics();
			if ( !chipEnts.Contains( ce ) ) chipEnts.Add( ce );
			foreach ( var (name, e) in new (string, IGameEntity)[] { ("E", Car), ("P", Prop), ("O", Other), ("B", Bob), ("Y", Eve), ("X", Npc), ("W", Gun) } )
				WireLib.TriggerInput( Chip, name, new WireEntityRef( e ) );
			WireLib.TriggerInput( Chip, "Q", 1.0 );
			if ( Chip.HasError ) return "error: " + Message( Chip.LastError! );
			return (string)Chip.GetVar( "S" )!;
		}

		/// <summary>The thrown message out of "Expression 2 (name): Runtime error 'msg' at line ..." (or Internal error).</summary>
		static string Message( string error )
		{
			var m = System.Text.RegularExpressions.Regex.Match( error, "(?:Runtime|Internal) error '(.*)'(?: at line -?\\d+, char -?\\d+)?$" );
			return m.Success ? m.Groups[1].Value : error;
		}

		static string V( Vec3 v ) => VectorLib.Format( v );

		IEnumerable<string> Effects()
		{
			foreach ( var e in new FakeEntity[] { Bob, Eve, Car, Prop, Other }.Concat( chipEnts ) )
			{
				var n = "e" + e.EntIndex + ":";
				foreach ( var (input, _, _) in e.Fired ) yield return n + "fire(" + input + ")";
				if ( e.Ignited is var (len, rad) ) yield return n + "ignite(" + Lua.Num( len ) + "," + Lua.Num( rad ) + ")";
				for ( int i = 0; i < e.Extinguished; i++ ) yield return n + "extinguish";
				foreach ( var (p, d) in e.Trails )
					yield return n + "trail(" + (p?.Nick() ?? "nil") + ";" + (d == null ? "nil"
						: string.Join( ",", Lua.Num( d.StartSize ), Lua.Num( d.EndSize ), Lua.Num( d.Length ), d.Material,
							$"{Lua.Num( d.Color.R )} {Lua.Num( d.Color.G )} {Lua.Num( d.Color.B )} {Lua.Num( d.Color.A )}" )
						+ (d.AttachmentID is { } at ? ",att" + Lua.Num( at ) : "") + (d.Additive is { } add ? ",add" + (add ? 1 : 0) : "")) + ")";
				if ( e.Phys is { } ph )
				{
					foreach ( var f in ph.CenterForces ) yield return n + "force(" + V( f ) + ")";
					foreach ( var (f, p) in ph.OffsetForces ) yield return n + "offset(" + V( f ) + ";" + V( p ) + ")";
					foreach ( var v in ph.AddedAngleVelocity ) yield return n + "angvel(" + V( v ) + ")";
					if ( ph.Mass != 10 ) yield return n + "mass(" + Lua.Num( ph.Mass ) + ")";
				}
				if ( e is FakePlayer pl )
				{
					if ( !pl.IsAlive ) yield return n + "kill";
					for ( int i = 0; i < pl.Exits; i++ ) yield return n + "exit";
					for ( int i = 0; i < pl.Strips; i++ ) yield return n + "strip";
				}
				if ( e == Car && Car.VehicleName != "car" ) yield return n + "name(" + Car.VehicleName + ")";
			}
			foreach ( var p in World.PropertyChecks ) yield return "prop(" + p + ")";
			foreach ( var x in Eve.Chat ) yield return "Eve:chat(" + x + ")";
		}
	}

	[Theory, MemberData( nameof( Cases ) )]
	public void Signature( string signature, string code, string expected )
	{
		_ = signature;
		Assert.Equal( expected, new Scene().Run( code ) );
	}

	const string IntErr = "error: entities/gmod_wire_expression2/core/entity.lua:";

	public static readonly TheoryData<string, string, string> Cases = new()
	{
		{ "number operator_is(entity this)", "S = (P ? \"y\" : \"n\") + (N ? \"y\" : \"n\") + (world() ? \"y\" : \"n\")", "ynn" },
		{ "entity entity(id)", "S = toString(entity(21.9)) + \"/\" + toString(entity(0)) + \"/\" + toString(entity(99))", "Entity [21][prop_physics]/(world)/(null)" },
		{ "entity entity(id)", "S = toString(entity(1) == B)", "1" },
		{ "number entity:id()", "S = \"\" + P:id() + \"/\" + N:id()", "21/0" },
		{ "number entity:id()", "!S = \"\" + N:id()", "error: Invalid entity!" },
		{ "number entity:mapCreationID()", "S = \"\" + P:mapCreationID() + \"/\" + B:mapCreationID()", "1234/-1" },
		{ "number entity:creationID()", "S = \"\" + P:creationID()", "77" },
		{ "number entity:creationTime()", "S = \"\" + P:creationTime()", "3.5" },
		{ "entity noentity()", "S = toString(noentity()) + (noentity() == _NO_ENTITY ? \"=\" : \"!\")", "(null)=" },
		{ "entity world()", "S = toString(world()) + world():isWorld() + world():isValid() + (world() == N ? \"=\" : \"!\")", "(world)10!" },
		{ "string entity:name()", "S = P:name() + \"/\" + N:name()", "door1/" },
		{ "string entity:getClass()", "S = P:getClass() + \"/\" + E:getClass() + \"/\" + B:getClass()", "prop_physics/prop_vehicle_jeep/player" },
		{ "string entity:type() = e2function string entity:getClass()", "S = P:type()", "prop_physics" },
		{ "string entity:model()", "S = P:model()", "models/a.mdl" },
		// the owner's player; the player themselves; NULL's owner is NULL
		{ "entity entity:owner()", "S = toString(P:owner()) + \"/\" + toString(O:owner()) + \"/\" + toString(B:owner()) + \"/\" + toString(N:owner())", "Player [1][Bob]/Player [2][Eve]/Player [1][Bob]/(null)" },
		{ "array entities()", "S = \"\" + entities():count() + entities()[4, entity]:getClass()", "8prop_physics" },
		// stypes from type(v)[1]: "Vehicle" gives "v", so the jeep cannot be read back as an entity
		{ "table entity:keyvalues()", "local T = P:keyvalues() S = T[\"model\", string] + T[\"health\", number] + toString(T[\"origin\", vector]) + toString(T[\"target\", entity]) + T:count() + toString(T[\"parent\", entity])", "models/a.mdl50vec(10,20,30)Entity [22][prop_physics]6(null)" },
		{ "table entity:keyvalues()", "!local T = N:keyvalues()", "error: Invalid entity!" },
		{ "number entity:setEditProperty(string key, string value)", "S = \"\" + P:setEditProperty(\"Speed\", \"7\") + P:getEditProperty(\"Speed\")", "17" },
		{ "number entity:setEditProperty(string key, string value)", "!P:setEditProperty(\"Nope\", \"1\")", "error: Property 'Nope' does not exist on entity!" },
		{ "number entity:setEditProperty(string key, string value)", "!O:setEditProperty(\"Speed\", \"1\")", "error: You do not own this entity!" },
		{ "number entity:setEditProperty(string key, string value)", "!E:setEditProperty(\"Speed\", \"1\")", "error: Tried to edit non-editable entity!" },
		{ "string entity:getEditProperty(string key)", "S = P:getEditProperty(\"Speed\") + \"/\" + P:getEditProperty(\"Nope\") + \"/\" + E:getEditProperty(\"Speed\")", "5//" },
		{ "string entity:getEditProperty(string key)", "!S = E:getEditProperty(\"Speed\")", "error: Tried to access non-editable entity!" },
		{ "table entity:getEditData()", "local T = P:getEditData() S = T[\"Speed\", string] + T:count()", "Float1" },
		{ "table entity:getEditData()", "!local T = O:getEditData()", "error: Tried to access non-editable entity!" },
		{ "number entity:isEditable()", "S = \"\" + P:isEditable() + E:isEditable() + N:isEditable()", "100" },
		{ "number entity:isEditable()", "!S = \"\" + N:isEditable()", "error: Invalid entity!" },

		{ "vector entity:pos()", "S = toString(P:pos()) + toString(N:pos())", "vec(10,20,30)vec(0,0,0)" },
		{ "vector entity:forward()", "S = toString(P:forward())", "vec(1,0,0)" },
		{ "vector entity:right()", "S = toString(P:right())", "vec(0,-1,0)" },
		{ "vector entity:up()", "S = toString(P:up())", "vec(0,0,1)" },
		{ "vector entity:vel()", "S = toString(P:vel())", "vec(1,2,3)" },
		{ "vector entity:velL()", "S = toString(P:velL())", "vec(1,2,3)" },
		{ "vector entity:velGroundSpeed()", "S = toString(P:velGroundSpeed())", "vec(4,5,0)" },
		// the physics object's velocity plus the point (the fake's rule)
		{ "vector entity:velAtPoint(vector worldPosition)", "S = toString(P:velAtPoint(vec(1, 1, 1))) + toString(E:velAtPoint(vec(1, 1, 1)))", "vec(2,3,4)vec(0,0,0)" },
		{ "vector entity:velAtPoint(vector worldPosition)", "S = toString(N:velAtPoint(vec()))", IntErr + "244: Tried to use a NULL entity!" },
		// Angle(y, z, x) of the angular velocity vector
		{ "angle entity:angVel()", "S = toString(P:angVel()) + toString(E:angVel())", "ang(2,3,1)ang(0,0,0)" },
		{ "vector entity:angVelVector()", "S = toString(P:angVelVector())", "vec(1,2,3)" },
		{ "vector sunDirection()", "S = toString(sunDirection())", "vec(0,0,-1)" },

		{ "vector entity:toWorld(vector localPosition)", "S = toString(P:toWorld(vec(1, 2, 3)))", "vec(11,22,33)" },
		{ "vector entity:toLocal(vector worldPosition)", "S = toString(P:toLocal(vec(11, 22, 33)))", "vec(1,2,3)" },
		{ "vector entity:toWorldAxis(vector localAxis)", "S = toString(P:toWorldAxis(vec(1, 0, 0)))", "vec(1,0,0)" },
		{ "vector entity:toLocalAxis(vector worldAxis)", "S = toString(P:toLocalAxis(vec(0, 0, 2)))", "vec(0,0,2)" },
		{ "angle entity:toWorld(angle localAngle)", "S = toString(O:toWorld(ang(1, 2, 3)))", "ang(1,92,3)" },
		{ "angle entity:toLocal(angle worldAngle)", "S = toString(O:toLocal(ang(1, 92, 3)))", "ang(1,2,3)" },

		{ "number entity:health()", "S = \"\" + P:health()", "50" },
		{ "number entity:maxHealth()", "S = \"\" + P:maxHealth()", "100" },
		{ "number entity:radius()", "S = \"\" + P:radius()", "12" },
		// local (0, 10, 0): -atan2(10, 0)
		{ "number entity:bearing(vector pos)", "S = \"\" + P:bearing(vec(10, 30, 30))", "-90" },
		{ "number entity:elevation(vector pos)", "S = \"\" + P:elevation(vec(10, 20, 40))", "90" },
		// local (10, -10, 0)
		{ "angle entity:heading(vector pos)", "S = toString(P:heading(vec(20, 10, 30)))", "ang(0,45,0)" },

		{ "number entity:mass()", "S = \"\" + P:mass() + E:mass()", "100" },
		{ "number entity:mass()", "!S = \"\" + E:mass()", "error: Invalid physics object!" },
		{ "vector entity:massCenter()", "S = toString(P:massCenter())", "vec(10,20,31)" },
		{ "vector entity:massCenterL()", "S = toString(P:massCenterL())", "vec(0,0,1)" },
		// the chip's own entity (e100 here); NaN becomes 50000
		{ "void setMass(mass)", "setMass(0) S = \"ok\"", "ok | e100:mass(0.001)" },
		{ "void setMass(mass)", "setMass(0/0) S = \"ok\"", "ok | e100:mass(50000)" },
		{ "void entity:setMass(mass)", "P:setMass(1e9) S = \"\" + P:mass()", "50000 | e21:mass(50000)" },
		{ "void entity:setMass(mass)", "!O:setMass(5)", "error: You do not own this prop!" },
		{ "void entity:setMass(mass)", "!B:setMass(5)", "error: You cannot set the mass of a player" },
		{ "void entity:setMass(mass)", "!E:setMass(5)", "error: Invalid physics object!" },
		{ "number entity:volume()", "S = \"\" + P:volume() + \"/\" + E:volume()", "1000/0" },
		{ "number entity:surfaceArea()", "S = \"\" + P:surfaceArea()", "600" },
		{ "number entity:stress()", "S = \"\" + P:stress()", "0.5" },
		{ "table entity:frictionSnapshot()", "local T = P:frictionSnapshot() S = \"\" + T:count() + T[1, table][\"NormalForce\", number] + toString(T[1, table][\"Normal\", vector]) + T[1, table][\"EnergyAbsorbed\", number]", "12vec(0,0,1)1" },
		{ "table entity:frictionSnapshot()", "S = \"\" + O:frictionSnapshot():count()", "0" },

		{ "number entity:isPlayer()", "S = \"\" + B:isPlayer() + P:isPlayer() + N:isPlayer()", "100" },
		{ "number entity:isNPC()", "S = \"\" + X:isNPC() + P:isNPC()", "10" },
		{ "number entity:isNextBot()", "S = \"\" + X:isNextBot() + P:isNextBot()", "10" },
		{ "number entity:isRagdoll()", "S = \"\" + X:isRagdoll() + P:isRagdoll()", "10" },
		{ "number entity:isVehicle()", "S = \"\" + E:isVehicle() + P:isVehicle()", "10" },
		{ "number entity:isWorld()", "S = \"\" + world():isWorld() + P:isWorld() + N:isWorld()", "100" },
		{ "number entity:isOnGround()", "S = \"\" + B:isOnGround() + P:isOnGround()", "10" },
		{ "number entity:isUnderWater()", "S = \"\" + P:isUnderWater() + B:isUnderWater()", "10" },
		{ "number entity:isAlive()", "S = \"\" + B:isAlive() + N:isAlive()", "10" },
		{ "number entity:isAlive()", "S = \"\" + P:isAlive()", IntErr + "508: attempt to call method 'Alive' (a nil value)" },
		{ "number entity:isValid()", "S = \"\" + P:isValid() + N:isValid() + world():isValid()", "100" },
		{ "number entity:isValidPhysics()", "S = \"\" + P:isValidPhysics() + E:isValidPhysics() + N:isValidPhysics()", "100" },
		{ "angle entity:angles()", "S = toString(O:angles())", "ang(0,90,0)" },

		{ "string entity:getMaterial()", "S = P:getMaterial()", "m/base" },
		{ "number entity:getMaterialType()", "S = \"\" + P:getMaterialType() + N:getMaterialType()", "67-1" },
		{ "string entity:getSubMaterial(index)", "S = P:getSubMaterial(1) + \"/\" + P:getSubMaterial(2)", "sub0/" },
		{ "number entity:getModelRadius()", "S = \"\" + P:getModelRadius()", "12" },
		{ "number entity:getModelScale()", "S = \"\" + P:getModelScale()", "1.5" },
		{ "number entity:getMoveType()", "S = \"\" + P:getMoveType() + N:getMoveType()", "6-1" },
		{ "array entity:getMaterials()", "S = toString(P:getMaterials())", "array(\"m/a\", \"m/b\")" },
		{ "void entity:setMaterial(string material)", "P:setMaterial(\"Models/Debug/../X.vmt\") S = P:getMaterial()", "Models/Debug/../X.vmt" },
		// blacklisted once lower-cased, normalised and stripped of its extension
		{ "void entity:setMaterial(string material)", "P:setMaterial(\"PP//./Copy.vmt\") S = P:getMaterial()", "" },
		{ "void entity:setMaterial(string material)", "!O:setMaterial(\"x\")", "error: You do not own this entity!" },
		{ "void entity:setSubMaterial(index, string material)", "P:setSubMaterial(3, \"x\") P:setSubMaterial(1000, \"y\") S = P:getSubMaterial(3) + P:getSubMaterial(256)", "xy" },
		{ "void entity:setSubMaterial(index, string material)", "P:setSubMaterial(1, \"effects/ar2_altfire1\") S = \"[\" + P:getSubMaterial(1) + \"]\"", "[]" },
		{ "number entity:getSkin()", "S = \"\" + P:getSkin()", "2" },
		{ "void entity:setSkin(skinIndex)", "P:setSkin(1.9) O:setSkin(1) S = \"\" + P:getSkin() + O:getSkin()", "10" },
		{ "number entity:getSkinCount()", "S = \"\" + P:getSkinCount()", "3" },
		{ "void entity:setBodygroup(bgrp_id, bgrp_subid)", "P:setBodygroup(1, 3) S = \"\" + P:getBodygroup(1)", "3" },
		{ "number entity:getBodygroup(bgrp_id)", "S = \"\" + P:getBodygroup(0)", "0" },
		{ "string entity:getBodygroupName(bgrp_id)", "S = P:getBodygroupName(1)", "wheels" },
		{ "number entity:getBodygroups(bgrp_id)", "S = \"\" + P:getBodygroups(1)", "4" },
		{ "void entity:setBloodColor(number bloodcolor)", "P:setBloodColor(9) S = \"\" + P:getBloodColor()", "6" },
		{ "number entity:getBloodColor()", "S = \"\" + (P:getBloodColor() == _BLOOD_COLOR_RED) + N:getBloodColor()", "1-1" },
		{ "number entity:isPlayerHolding()", "S = \"\" + P:isPlayerHolding() + O:isPlayerHolding()", "10" },
		{ "number entity:isOnFire()", "S = \"\" + P:isOnFire() P:ignite() S = S + P:isOnFire()", "01 | e21:ignite(360,0) prop(ignite)" },
		{ "number entity:isWeapon()", "S = \"\" + W:isWeapon() + P:isWeapon()", "10" },
		{ "number entity:isFrozen()", "S = \"\" + P:isFrozen() + O:isFrozen()", "01" },
		{ "number entity:isAsleep()", "S = \"\" + P:isAsleep() + O:isAsleep()", "01" },
		{ "number entity:isGravityEnabled()", "S = \"\" + P:isGravityEnabled() + O:isGravityEnabled()", "10" },
		{ "number entity:isPenetrating()", "S = \"\" + P:isPenetrating() + O:isPenetrating()", "01" },
		{ "number entity:getEffects()", "S = \"\" + P:getEffects() + N:getEffects()", "48-1" },
		{ "number entity:getNoDraw()", "S = \"\" + P:getNoDraw() + O:getNoDraw()", "01" },
		{ "number entity:isEffectActive(effect)", "S = \"\" + P:isEffectActive(_EF_NODRAW) + P:isEffectActive(_EF_DIMLIGHT)", "10" },

		// components clamped to 100000 * maxvelocity (4000)
		{ "void entity:applyForce(vector force)", "P:applyForce(vec(1, 2, 1e12)) S = \"ok\"", "ok | e21:force(vec(1,2,4e+08))" },
		{ "void entity:applyForce(vector force)", "!O:applyForce(vec(1, 2, 3))", "error: You do not own this entity!" },
		{ "void entity:applyOffsetForce(vector force, vector position)", "P:applyOffsetForce(vec(1, 0, 0), vec(0, 0, -1e12)) S = \"ok\"", "ok | e21:offset(vec(1,0,0);vec(0,0,-4e+08))" },
		// pitch: +-forward at +-up * p/2
		{ "void entity:applyAngForce(angle angForce)", "P:applyAngForce(ang(2, 0, 0)) P:applyAngForce(ang()) S = \"ok\"", "ok | e21:offset(vec(1,0,0);vec(0,0,1)) e21:offset(vec(-1,-0,-0);vec(-0,-0,-1))" },
		// roll: +-up at +-left * r/2, left = -right = (0, 1, 0)
		{ "void entity:applyAngForce(angle angForce)", "P:applyAngForce(ang(0, 0, 4)) S = \"ok\"", "ok | e21:offset(vec(0,0,1);vec(-0,2,-0)) e21:offset(vec(-0,-0,-1);vec(0,-2,0))" },
		// torque * 180 / pi / 39.3701^2, times the inverse inertia (2, 1, 3)
		{ "void entity:applyTorque(vector torque)", "P:applyTorque(vec(1, 0, 1)) P:applyTorque(vec()) S = \"ok\"", "ok | e21:angvel(vec(0.0739298,0,0.110895))" },
		{ "vector entity:inertia()", "S = toString(P:inertia())", "vec(5,6,7)" },

		{ "void entity:lockPod(lock)", "E:lockPod(1) E:lockPod(0) S = \"ok\"", "ok | e20:fire(Lock) e20:fire(Unlock)" },
		{ "void entity:lockPod(lock)", "!P:lockPod(1)", "error: Invalid vehicle!" },
		{ "void entity:killPod()", "E:killPod() S = \"ok\"", "ok | e2:kill" },
		{ "void entity:ejectPod()", "E:ejectPod() S = \"ok\"", "ok | e2:exit" },
		{ "void entity:podStripWeapons()", "E:podStripWeapons() S = \"ok\"", "ok | e2:strip Eve:chat(Your weapons have been stripped!)" },
		{ "void entity:podSetName(string name)", "E:podSetName(\"jeep\") S = \"ok\"", "ok | e20:name(jeep)" },
		{ "void entity:podSetName(string name)", "!P:podSetName(\"jeep\")", "error: Invalid vehicle!" },

		{ "vector entity:boxSize()", "S = toString(P:boxSize())", "vec(4,6,8)" },
		{ "vector entity:boxCenter()", "S = toString(P:boxCenter())", "vec(1,1,1)" },
		{ "vector entity:boxCenterW()", "S = toString(P:boxCenterW())", "vec(11,21,31)" },
		{ "vector entity:boxMax()", "S = toString(P:boxMax())", "vec(3,4,5)" },
		{ "vector entity:boxMin()", "S = toString(P:boxMin())", "vec(-1,-2,-3)" },
		{ "vector entity:aabbMin()", "S = toString(P:aabbMin()) + toString(E:aabbMin())", "vec(-1,-2,-3)vec(0,0,0)" },
		{ "vector entity:aabbMin()", "!S = toString(E:aabbMin())", "error: Invalid physics object!" },
		{ "vector entity:aabbMax()", "S = toString(P:aabbMax())", "vec(1,2,3)" },
		{ "vector entity:aabbSize()", "S = toString(P:aabbSize())", "vec(2,4,6)" },
		{ "vector entity:aabbWorldMin()", "S = toString(P:aabbWorldMin())", "vec(9,18,27)" },
		{ "vector entity:aabbWorldMax()", "S = toString(P:aabbWorldMax())", "vec(13,24,35)" },
		{ "vector entity:aabbWorldSize()", "S = toString(P:aabbWorldSize())", "vec(4,6,8)" },

		{ "entity entity:driver()", "S = toString(E:driver()) + toString(P:driver())", "Player [2][Eve](null)" },
		{ "entity entity:driver()", "!S = toString(P:driver())", "error: Invalid vehicle!" },
		{ "entity entity:passenger()", "S = toString(E:passenger())", "(null)" },
		{ "string toString(entity ent)", "S = toString(P) + \"/\" + toString(N) + \"/\" + toString(E)", "Entity [21][prop_physics]/(null)/Vehicle [20][prop_vehicle_jeep]" },
		{ "string entity:toString() = e2function string toString(entity ent)", "S = B:toString() + \"/\" + N:toString()", "Player [1][Bob]/(null)" },

		{ "void entity:setTrails(startSize, endSize, length, string material, vector color, alpha)", "P:setTrails(200, 5, 3, \"trails/laser\", vec(300, 0, 10), 100) S = \"\" + trailsCount() + \"/\" + trailsLeft()", "1/29 | e21:trail(Bob;128,5,3,trails/laser,255 0 10 100)" },
		{ "void entity:setTrails(startSize, endSize, length, string material, vector color, alpha)", "!P:setTrails(1, 2, 3, \"m\", vec(), 255) P:setTrails(1, 2, 3, \"m\", vec(), 255)", "error: Can't modify trail more than once per frame! | e21:trail(Bob;1,2,3,m,0 0 0 255)" },
		{ "void entity:setTrails(startSize, endSize, length, string material, vector color, alpha)", "!O:setTrails(1, 2, 3, \"m\", vec(), 255)", "error: You do not own this entity!" },
		{ "void entity:setTrails(startSize, endSize, length, string material, vector4 color)", "P:setTrails(-1, 2, 3, \"m\", vec4(1, 2, 3, 400))", " | e21:trail(Bob;0,2,3,m,1 2 3 255)" },
		{ "void entity:setTrails(startSize, endSize, length, string material)", "P:setTrails(1, 2, 3, \"m\") S = \"\" + trailsCount()", "1 | e21:trail(Bob;1,2,3,m,255 255 255 255)" },
		// a quote in the material: nothing happens
		{ "void entity:setTrails(startSize, endSize, length, string material)", "P:setTrails(1, 2, 3, \"a\\\"b\") S = \"\" + trailsCount()", "0" },
		{ "void entity:setTrails(startSize, endSize, length, string material, vector color, alpha, attachmentID, additive)", "P:setTrails(1, 2, 3, \"m\", vec(1, 2, 3), 4, 5, 2)", " | e21:trail(Bob;1,2,3,m,1 2 3 4,att5,add1)" },
		{ "void entity:removeTrails()", "P:setTrails(1, 2, 3, \"m\") ;; P:removeTrails() S = \"\" + trailsCount()", "0 | e21:trail(Bob;1,2,3,m,255 255 255 255) e21:trail(Bob;nil)" },
		// not trailed: nothing to remove
		{ "void entity:removeTrails()", "P:removeTrails() S = \"\" + trailsCount()", "0" },
		{ "number trailsLeft()", "S = \"\" + trailsLeft()", "30" },
		{ "number trailsCount()", "P:setTrails(1, 2, 3, \"m\") E:setTrails(1, 2, 3, \"m\") S = \"\" + trailsCount()", "2 | e20:trail(Bob;1,2,3,m,255 255 255 255) e21:trail(Bob;1,2,3,m,255 255 255 255)" },
		{ "number trailsMax()", "S = \"\" + trailsMax()", "30" },

		{ "number entity:lookupAttachment(string attachmentName)", "S = \"\" + P:lookupAttachment(\"muzzle\") + P:lookupAttachment(\"x\")", "1-1" },
		{ "vector entity:attachmentPos(attachmentID)", "S = toString(P:attachmentPos(1)) + toString(P:attachmentPos(2))", "vec(1,2,3)vec(0,0,0)" },
		{ "angle entity:attachmentAng(attachmentID)", "S = toString(P:attachmentAng(1)) + toString(P:attachmentAng(2))", "ang(4,5,6)ang(0,0,0)" },
		{ "vector entity:attachmentPos(string attachmentName)", "S = toString(P:attachmentPos(\"muzzle\")) + toString(P:attachmentPos(\"x\"))", "vec(1,2,3)vec(0,0,0)" },
		{ "angle entity:attachmentAng(string attachmentName)", "S = toString(P:attachmentAng(\"muzzle\"))", "ang(4,5,6)" },
		{ "array entity:attachments()", "S = toString(P:attachments())", "array(\"muzzle\", \"eyes\")" },
		{ "array entity:attachments()", "S = toString(E:attachments())", IntErr + "1206: attempt to get length of local 'atc' (a nil value)" },
		// the fake's box at (9..13, 18..24, 27..35)
		{ "vector entity:nearestPoint( vector point )", "S = toString(P:nearestPoint(vec(0, 0, 100)))", "vec(9,18,35)" },

		{ "void entity:ignite()", "O:ignite() S = \"ok\"", "ok | e22:ignite(360,0) prop(ignite)" },
		{ "void entity:ignite(number length)", "P:ignite(1e9) S = \"ok\"", "ok | e21:ignite(360000,0) prop(ignite)" },
		{ "void entity:ignite(number length, number radius)", "P:ignite(5, 1000) S = \"ok\"", "ok | e21:ignite(5,500) prop(ignite)" },
		{ "void entity:ignite(number length, number radius)", "P:ignite(-5, -1) S = \"ok\"", "ok | e21:ignite(-5,0) prop(ignite)" },
		{ "void entity:extinguish()", "P:extinguish() S = \"ok\"", "ok | e21:extinguish prop(extinguish)" },
		{ "number entity:getCollisionGroup()", "S = \"\" + P:getCollisionGroup() + N:getCollisionGroup()", "0-1" },
		{ "void entity:setCollisionGroup(number group)", "P:setCollisionGroup(_COLLISION_GROUP_WORLD) S = \"\" + P:getCollisionGroup()", "20" },
		{ "void entity:setCollisionGroup(number group)", "!P:setCollisionGroup(21)", "error: Invalid collision group" },
		{ "void entity:setCollisionGroup(number group)", "!B:setCollisionGroup(1)", "error: You cannot set the collision group of a player!" },
		{ "void entity:noCollideAll(number state)", "P:noCollideAll(1) S = \"\" + P:getCollisionGroup() P:noCollideAll(0) S = S + P:getCollisionGroup()", "200" },
		{ "void entity:noCollideAll(number state)", "!O:noCollideAll(1)", "error: You do not own this prop!" },

		{ "number entity:getSolid()", "S = \"\" + (P:getSolid() == _SOLID_VPHYSICS) + N:getSolid()", "1-1" },
		{ "number entity:isSolid()", "S = \"\" + P:isSolid() + N:isSolid()", "10" },
		{ "number entity:getGravity()", "S = \"\" + P:getGravity() + N:getGravity()", "0.5-1" },
		{ "entity entity:getGroundEntity()", "S = toString(B:getGroundEntity()) + toString(P:getGroundEntity())", "Entity [21][prop_physics](null)" },
		// the fake's bounds of flex i are (-i, 10i)
		{ "array entity:getFlexBounds(number flex)", "S = toString(P:getFlexBounds(2))", "array(-2, 20)" },
		{ "number entity:getFlexCount()", "S = \"\" + P:getFlexCount()", "3" },
		{ "number entity:getFlexID(string flex)", "S = \"\" + P:getFlexID(\"blink\") + P:getFlexID(\"x\")", "2-1" },
		{ "number entity:getFlexScale()", "S = \"\" + P:getFlexScale()", "2" },
		{ "string entity:getFlexName(number id)", "S = P:getFlexName(1) + \"/\" + P:getFlexName(9)", "smile/" },
		{ "number entity:getFlexWeight(number flex)", "S = \"\" + P:getFlexWeight(1) + P:getFlexWeight(2)", "0.50" },
		{ "number entity:hasFlexes()", "S = \"\" + P:hasFlexes() + O:hasFlexes()", "10" },
		{ "array entity:getFlexBounds(string flex)", "S = toString(P:getFlexBounds(\"smile\")) + toString(P:getFlexBounds(\"x\"))", "array(-1, 10)array()" },
		{ "number entity:getFlexWeight(string flex)", "S = \"\" + P:getFlexWeight(\"smile\") + P:getFlexWeight(\"x\")", "0.50" },
		// index 0 has no place in an array: flexes 1 .. n-1
		{ "array entity:getFlexes()", "S = toString(P:getFlexes()) + toString(O:getFlexes())", "array(\"smile\", \"blink\")array()" },
		{ "number entity:getModelBoneCount()", "S = \"\" + P:getModelBoneCount()", "3" },
		{ "number entity:getModelBoneIndex(string bone_name)", "S = \"\" + P:getModelBoneIndex(\"head\") + P:getModelBoneIndex(\"x\")", "2-1" },
		{ "string entity:getModelBoneName(bone_index)", "S = P:getModelBoneName(1) + \"/\" + P:getModelBoneName(7)", "spine/__INVALIDBONE__" },
		{ "array entity:getModelBones()", "S = toString(P:getModelBones())", "array(\"spine\", \"head\")" },
	};

	[Fact]
	public void TrailsLimit()
	{
		var sc = new Scene();
		int max = EntityLib.TrailsMax;
		try
		{
			EntityLib.TrailsMax = 1;
			Assert.Equal( "error: Trails limit reached! | e21:trail(Bob;1,2,3,m,255 255 255 255)",
				sc.Run( "!P:setTrails(1, 2, 3, \"m\") E:setTrails(1, 2, 3, \"m\")" ) );
		}
		finally { EntityLib.TrailsMax = max; }
	}

	[Fact]
	public void TrailsForgottenWhenTheEntityIsRemoved()
	{
		var sc = new Scene();
		sc.Run( "P:setTrails(1, 2, 3, \"m\")" );
		EntityLib.EntityRemoved( sc.Wire, sc.Prop );
		Assert.StartsWith( "0", sc.Run( "S = \"\" + trailsCount()" ) );
	}

	[Fact]
	public void IgniteCanBeDisabled()
	{
		var sc = new Scene();
		var on = EntityLib.IgniteEnabled;
		try
		{
			EntityLib.IgniteEnabled = false;
			Assert.Equal( "error: Igniting entities is disabled via wire_expression2_entity_ignite_enabled", sc.Run( "!P:ignite()" ) );
		}
		finally { EntityLib.IgniteEnabled = on; }
	}

	[Fact]
	public void PropProtectionCanRefuse()
	{
		var sc = new Scene();
		sc.World.AllowProperty = false;
		Assert.Equal( "error: You cannot extinguish this entity! | prop(extinguish)", sc.Run( "!P:extinguish()" ) );
		sc = new Scene();
		sc.World.AllowName = false;
		Assert.Equal( "error: A hook prevented this function from running", sc.Run( "!E:podSetName(\"x\")" ) );
		sc = new Scene();
		sc.World.AllowEditVariable = false;
		Assert.Equal( "error: Server disallowed editing this property!", sc.Run( "!P:setEditProperty(\"Speed\", \"1\")" ) );
	}

	[Fact]
	public void SinglePlayerOwnsEverything()
	{
		var sc = new Scene();
		sc.World.MaxPlayersValue = 1;
		Assert.Equal( "ok | e22:force(vec(1,2,3))", sc.Run( "O:applyForce(vec(1, 2, 3)) S = \"ok\"" ) );
	}

	[Fact]
	public void PodNameIsCutAt200()
	{
		var sc = new Scene();
		sc.Run( "E:podSetName(\"" + new string( 'x', 300 ) + "\")" );
		Assert.Equal( new string( 'x', 200 ), sc.Car.VehicleName );
	}

	[Fact]
	public void EntityTablesArePerOwnerAndClearedOnRemove()
	{
		var sc = new Scene();
		Assert.Equal( "5/0/", sc.Run( "P[\"k\", number] = 5 N[\"k\", number] = 6 S = P[\"k\", number] + \"/\" + N[\"k\", number] + \"/\" + P[\"z\", string]" ) );
		Assert.Equal( "5", sc.Run( "S = \"\" + P[\"k\", number]" ) );
		// another owner sees nothing
		var chip = new E2Chip( sc.Wire ) { Owner = sc.Eve };
		chip.Setup( "@inputs P:entity\n@outputs S:string\nS = \"\" + P[\"k\", number]" );
		WireLib.TriggerInput( chip, "P", new WireEntityRef( sc.Prop ) );
		Assert.Equal( "0", chip.GetVar( "S" ) );
		EntityLib.EntityRemoved( sc.Wire, sc.Prop );
		Assert.Equal( "0", sc.Run( "S = \"\" + P[\"k\", number]" ) );
	}

	[Fact]
	public void EntitiesComeBackAsTheirWireNode()
	{
		var sc = new Scene();
		sc.Run( "S = \"\"" );
		var chipEnt = sc.World.EntityOf( sc.Chip )!;
		sc.World.All.Add( chipEnt );
		Assert.Same( sc.Chip, EntityLib.Ref( sc.World, chipEnt ).Target );
		Assert.Same( sc.Prop, EntityLib.Ref( sc.World, sc.Prop ).Target );
		Assert.Same( sc.Prop, EntityLib.Resolve( WireEntityRef.Of( sc.Prop ) ) );
		Assert.Same( chipEnt, EntityLib.Resolve( WireEntityRef.Of( sc.Chip ) ) );
		Assert.Null( EntityLib.Resolve( WireEntityRef.Null ) );
	}

	[Fact]
	public void MaterialValidation()
	{
		Assert.Equal( "", EntityLib.IsValidMaterial( "engine/writez" ) );
		Assert.Equal( "", EntityLib.IsValidMaterial( "a/../debug\\debugluxels.vmt" ) );
		Assert.Equal( "debug/debugluxels.v-t", EntityLib.IsValidMaterial( "debug/debugluxels.v-t" ) );
		Assert.Equal( "x/pp/copy", EntityLib.IsValidMaterial( "x/pp/copy" ) );
		Assert.Equal( 260, EntityLib.IsValidMaterial( new string( 'a', 300 ) ).Length );
	}

	static string RunEvent( Scene sc, string header, System.Action fire, string body = "S = S + \"[\" + toString(A) + \",\" + toString(B) + \"]\"" )
	{
		var chip = new E2Chip( sc.Wire ) { Owner = sc.Bob };
		chip.Setup( "@outputs S:string\nevent " + header + " { " + body + " }" );
		Assert.False( chip.HasError, chip.LastError );
		fire();
		return (string)chip.GetVar( "S" )!;
	}

	[Fact]
	public void EventsReachListeningChips()
	{
		var sc = new Scene();
		Assert.Equal( "[Player [2][Eve],Vehicle [20][prop_vehicle_jeep]]",
			RunEvent( sc, "playerEnteredVehicle(A:entity, B:entity)", () => EntityLib.PlayerEnteredVehicle( sc.Wire, sc.Eve, sc.Car ) ) );
		Assert.Equal( "[Player [2][Eve],Vehicle [20][prop_vehicle_jeep]]",
			RunEvent( sc, "playerLeftVehicle(A:entity, B:entity)", () => EntityLib.PlayerLeaveVehicle( sc.Wire, sc.Eve, sc.Car ) ) );
		Assert.Equal( "[Player [1][Bob],Entity [21][prop_physics]]",
			RunEvent( sc, "playerPhysgunPickup(A:entity, B:entity)", () => EntityLib.PhysgunPickup( sc.Wire, sc.Bob, sc.Prop ) ) );
		Assert.Equal( "[Player [1][Bob],Entity [21][prop_physics]]",
			RunEvent( sc, "playerPhysgunDrop(A:entity, B:entity)", () => EntityLib.PhysgunDrop( sc.Wire, sc.Bob, sc.Prop ) ) );
		Assert.Equal( "[Player [1][Bob],Entity [21][prop_physics]]",
			RunEvent( sc, "playerGravGunPickup(A:entity, B:entity)", () => EntityLib.GravGunOnPickedUp( sc.Wire, sc.Bob, sc.Prop ) ) );
		Assert.Equal( "[Player [1][Bob],Entity [21][prop_physics]]",
			RunEvent( sc, "playerGravGunDrop(A:entity, B:entity)", () => EntityLib.GravGunOnDropped( sc.Wire, sc.Bob, sc.Prop ) ) );
		Assert.Equal( "[Player [1][Bob],Entity [21][prop_physics]]",
			RunEvent( sc, "playerPhysicsPickup(A:entity, B:entity)", () => EntityLib.OnPlayerPhysicsPickup( sc.Wire, sc.Bob, sc.Prop ) ) );
		Assert.Equal( "Player [1][Bob],Entity [21][prop_physics],1",
			RunEvent( sc, "playerPhysicsDrop(A:entity, B:entity, T:number)", () => EntityLib.OnPlayerPhysicsDrop( sc.Wire, sc.Bob, sc.Prop, true ),
				"S = toString(A) + \",\" + toString(B) + \",\" + T" ) );
		Assert.Equal( "Entity [21][prop_physics]",
			RunEvent( sc, "entityRemoved(A:entity)", () => EntityLib.EntityRemoved( sc.Wire, sc.Prop ), "S = toString(A)" ) );
	}

	[Fact]
	public void EntityCreatedFiresATickLater()
	{
		var sc = new Scene();
		var chip = new E2Chip( sc.Wire ) { Owner = sc.Bob };
		chip.Setup( "@outputs S:string\nevent entityCreated(E:entity) { S = toString(E) }" );
		EntityLib.EntityCreated( sc.Wire, sc.Other );
		Assert.Equal( "", chip.GetVar( "S" ) );
		sc.Wire.Tick();
		Assert.Equal( "Entity [22][prop_physics]", chip.GetVar( "S" ) );
	}
}
