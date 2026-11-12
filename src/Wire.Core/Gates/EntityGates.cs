using System;
using System.Collections.Generic;
using static Wire.Gates.G;
using static Wire.Gates.Ents;

namespace Wire.Gates;

/// <summary>
/// lua/wire/gates/entity.lua. Entity values are <see cref="WireEntityRef"/>s resolved to
/// <see cref="IGameEntity"/> through the game world; "gate:GetPlayer()" is the gate's own owner.
/// Upstream defines entity_wor2loc twice; the second definition (name "World To Local (Vector)") wins
/// and is the only one here. The undefined globals vec0 / ang0 (nil) become the outputs' zero values,
/// as `result or default` does in the gate entity.
/// </summary>
static class EntityGates
{
	static readonly string[] Ent = { "Ent" };
	static readonly string[] EntType = { "ENTITY" };
	static readonly string[] EntVec = { "Ent", "Vec" };
	static readonly string[] EntVecTypes = { "ENTITY", "VECTOR" };
	static readonly string[] EntAng = { "Ent", "Ang" };
	static readonly string[] EntAngTypes = { "ENTITY", "ANGLE" };
	static readonly string[] EntPos = { "Entity", "Position" };
	static readonly string[] Normal = { "NORMAL" };
	static readonly string[] Str1 = { "STRING" };
	static readonly string[] Vector = { "VECTOR" };
	static readonly string[] Angle = { "ANGLE" };
	static readonly string[] Entity = { "ENTITY" };
	static readonly string[] Array = { "ARRAY" };

	/// <summary>The local moveTypes table (MOVETYPE_* names).</summary>
	static readonly Dictionary<int, string> MoveTypes = new()
	{
		[0] = "NONE", [1] = "ISOMETRIC", [2] = "WALK", [3] = "STEP", [4] = "FLY", [5] = "FLYGRAVITY",
		[6] = "VPHYSICS", [7] = "PUSH", [8] = "NOCLIP", [9] = "LADDER", [10] = "OBSERVER", [11] = "CUSTOM",
	};

	static bool CanPhysgun( WireGate gate, IGameEntity? ent )
	{
		if ( !Valid( ent ) ) return false;
		var owner = gate.GetPlayer();
		if ( !Valid( owner ) ) return false;
		return Game( gate ).CanPhysgun( owner!, ent! );
	}

	static bool CanTool( WireGate gate, IGameEntity? ent, string toolname )
	{
		if ( !Valid( ent ) ) return false;
		var owner = gate.GetPlayer();
		if ( !Valid( owner ) ) return false;
		return Game( gate ).CanTool( owner!, ent!, toolname );
	}

	/// <summary>A Player method on an entity: anything but a player has no such method (a Lua error).</summary>
	static IGamePlayer P( IGameEntity e, string method )
		=> e as IGamePlayer ?? throw new WireException( $"attempt to call method '{method}' (a nil value)" );

	static string Xyz( string fmt, object o ) { var v = V( o ); return Fmt( fmt, v.X, v.Y, v.Z ); }
	static string Pyr( string fmt, object o ) { var v = A( o ); return Fmt( fmt, v.P, v.Y, v.R ); }

	/// <summary>`if not Ent:IsValid() then return 0 end; if Ent:X() then return 1 else return 0 end`</summary>
	static GateAction Is( string key, string name, string label, Func<IGameEntity, bool> test, string? description = null ) => new()
	{
		Key = key, Name = name, Description = description,
		Inputs = Ent, InputTypes = EntType, OutputTypes = Normal, Timed = true,
		Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e && test( e ) ? 1.0 : 0.0,
		Label = ( o, a ) => Fmt( label + " = %d", o ),
	};

	/// <summary>Bearing / elevation from the entity to a world position, as E2 computes them.</summary>
	static double Bearing( Vec3 local ) => 180 / Math.PI * Math.Atan2( local.Y, local.X );
	static double Elevation( Vec3 local ) => 180 / Math.PI * Math.Asin( local.Z / local.Length );

	public static void Register( GateGroup g )
	{
		g.Category( "Entity" );

		g.Add( new GateAction
		{
			Key = "entity_applyf", Name = "Apply Force",
			Inputs = EntVec, InputTypes = EntVecTypes, Timed = true,
			Output = ( gate, a ) =>
			{
				var ent = E( gate, a[0] );
				if ( !CanPhysgun( gate, ent ) ) return null;
				var phys = ent!.GetPhysicsObject();
				if ( phys is not { IsValid: true } ) return null;
				var vec = ClampForce( gate, V( a[1] ) );
				if ( vec.X == 0 && vec.Y == 0 && vec.Z == 0 ) return null;
				phys.ApplyForceCenter( vec );
				return null;
			},
			Label = ( o, a ) => Fmt( "(%s):applyForce(%s)", a[0], a[1] ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_applyof", Name = "Apply Offset Force",
			Inputs = new[] { "Ent", "Vec", "Offset" }, InputTypes = new[] { "ENTITY", "VECTOR", "VECTOR" }, Timed = true,
			Output = ( gate, a ) =>
			{
				var ent = E( gate, a[0] );
				if ( !CanPhysgun( gate, ent ) ) return null;
				var phys = ent!.GetPhysicsObject();
				if ( phys is not { IsValid: true } ) return null;
				var vec = ClampForce( gate, V( a[1] ) );
				var offset = ClampForce( gate, V( a[2] ) );
				if ( vec.X == 0 && vec.Y == 0 && vec.Z == 0 ) return null;
				phys.ApplyForceOffset( vec, offset );
				return null;
			},
			Label = ( o, a ) => Fmt( "(%s):applyForceOffset(%s,%s)", a[0], a[1], a[2] ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_applyaf", Name = "Apply Angular Force",
			Inputs = EntAng, InputTypes = EntAngTypes, Timed = true,
			Output = ( gate, a ) =>
			{
				var ent = E( gate, a[0] );
				if ( !CanPhysgun( gate, ent ) ) return null;
				var phys = ent!.GetPhysicsObject();
				if ( phys is not { IsValid: true } ) return null;
				var ang = A( a[1] );
				// clamp(angForce): Angle:Unpack() gives p, y, r as the vector's x, y, z.
				var f = ClampForce( gate, new Vec3( ang.P, ang.Y, ang.R ) );
				if ( f.X == 0 && f.Y == 0 && f.Z == 0 ) return null;

				var up = ent.GetUp();
				var left = ent.GetRight() * -1;
				var forward = ent.GetForward();
				// As in E2: the axis is passed as the force and the lever as the position.
				if ( f.X != 0 )
				{
					var pitch = up * (f.X * 0.5);
					phys.ApplyForceOffset( forward, pitch );
					phys.ApplyForceOffset( forward * -1, pitch * -1 );
				}
				if ( f.Y != 0 )
				{
					var yaw = forward * (f.Y * 0.5);
					phys.ApplyForceOffset( left, yaw );
					phys.ApplyForceOffset( left * -1, yaw * -1 );
				}
				if ( f.Z != 0 )
				{
					var roll = left * (f.Z * 0.5);
					phys.ApplyForceOffset( up, roll );
					phys.ApplyForceOffset( up * -1, roll * -1 );
				}
				return null;
			},
			Label = ( o, a ) => Fmt( "(%s):applyAngForce(%s)", a[0], a[1] ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_applytorq", Name = "Apply Torque",
			Inputs = EntVec, InputTypes = EntVecTypes, Timed = true,
			Output = ( gate, a ) =>
			{
				var ent = E( gate, a[0] );
				if ( !CanPhysgun( gate, ent ) ) return null;
				var phys = ent!.GetPhysicsObject();
				if ( phys is not { IsValid: true } ) return null;
				var tq = ClampForce( gate, V( a[1] ) );
				if ( tq.X == 0 && tq.Y == 0 && tq.Z == 0 ) return null;

				double torqueamount = tq.Length;
				// Convert torque from local to world axis
				tq = phys.LocalToWorld( tq ) - phys.GetPos();
				// Find two vectors perpendicular to the torque axis
				Vec3 off;
				if ( Math.Abs( tq.X ) > torqueamount * 0.1 || Math.Abs( tq.Z ) > torqueamount * 0.1 )
					off = new Vec3( -tq.Z, 0, tq.X );
				else
					off = new Vec3( -tq.Y, tq.X, 0 );
				off = Normalized( off ) * torqueamount * 0.5;
				var dir = Normalized( tq.Cross( off ) );

				dir = ClampForce( gate, dir );
				off = ClampForce( gate, off );
				phys.ApplyForceOffset( dir, off );
				phys.ApplyForceOffset( dir * -1, off * -1 );
				return null;
			},
			Label = ( o, a ) => Fmt( "(%s):applyTorque(%s)", a[0], a[1] ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_class", Name = "Class",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Str1,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e ? e.ClassName : "",
			Label = ( o, a ) => Fmt( "Class = %q", o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_entid", Name = "Entity ID",
			Inputs = new[] { "A" }, InputTypes = EntType,
			Output = ( gate, a ) =>
			{
				if ( E( gate, a[0] ) is { IsValid: true } e ) return (double)e.EntIndex;
				return a[0] is WireEntityRef { IsValid: true } r ? (double)r.Target!.EntIndex : 0.0;
			},
			Label = ( o, a ) => Fmt( "entID(%s) = %d", a[0], o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_id2ent", Name = "ID to Entity",
			Inputs = new[] { "A" }, OutputTypes = Entity,
			Output = ( gate, a ) =>
			{
				var ent = Game( gate ).GetEntity( Lua.ToInt( N( a[0] ) ) );
				return Valid( ent ) ? Ref( ent ) : WireEntityRef.Null;
			},
			Label = ( o, a ) => Fmt( "Entity(%s) = %s", a[0], Tostr( o ) ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_model", Name = "Model",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Str1,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e ? e.GetModel() : "",
			Label = ( o, a ) => Fmt( "Model = %q", o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_steamid", Name = "SteamID",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Str1,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e && e.IsPlayer() ? P( e, "SteamID" ).SteamID() : "",
			Label = ( o, a ) => Fmt( "SteamID = %q", o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_pos", Name = "Position",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Vector, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e ? e.GetPos() : Vec3.Zero,
			Label = ( o, a ) => Xyz( "Position = (%d,%d,%d)", o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_fruvecs", Name = "Direction - (forward, right, up)",
			Inputs = Ent, InputTypes = EntType,
			Outputs = new[] { "Forward", "Right", "Up" }, OutputTypes = new[] { "VECTOR", "VECTOR", "VECTOR" }, Timed = true,
			OutputMulti = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e
				? new object?[] { e.GetForward(), e.GetRight(), e.GetUp() }
				: new object?[] { Vec3.Zero, Vec3.Zero, Vec3.Zero },
			Label = ( o, a ) =>
			{
				Vec3 f = V( O( o, "Forward" ) ), u = V( O( o, "Up" ) ), r = V( O( o, "Right" ) );
				return Fmt( "Forward = (%f , %f , %f)\nUp = (%f , %f , %f)\nRight = (%f , %f , %f)", f.X, f.Y, f.Z, u.X, u.Y, u.Z, r.X, r.Y, r.Z );
			},
		} );

		g.Add( new GateAction
		{
			Key = "entity_isvalid", Name = "Is Valid",
			Inputs = new[] { "A" }, InputTypes = EntType, Timed = true,
			Output = ( gate, a ) => a[0] is WireEntityRef { IsValid: true } ? 1.0 : 0.0,
			Label = ( o, a ) => Fmt( "isValid(%s) = %s", a[0], o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_vell", Name = "Velocity (local)",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Vector, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e ? e.WorldToLocal( e.GetVelocity() + e.GetPos() ) : Vec3.Zero,
			Label = ( o, a ) => Xyz( "Velocity (local) = (%f , %f , %f)", o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_vel", Name = "Velocity",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Vector, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e ? e.GetVelocity() : Vec3.Zero,
			Label = ( o, a ) => Xyz( "Velocity = (%f , %f , %f)", o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_angvel", Name = "Angular Velocity",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Angle, Timed = true,
			Output = ( gate, a ) =>
			{
				var vec = E( gate, a[0] ) is { IsValid: true } e && e.GetPhysicsObject() is { IsValid: true } phys ? phys.GetAngleVelocity() : Vec3.Zero;
				return new Ang( vec.Y, vec.Z, vec.X );
			},
			Label = ( o, a ) => Pyr( "Angular Velocity = (%f , %f , %f)", o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_angvelvec", Name = "Angular Velocity (vector)",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Vector, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e && e.GetPhysicsObject() is { IsValid: true } phys ? phys.GetAngleVelocity() : Vec3.Zero,
			Label = ( o, a ) => Xyz( "Angular Velocity = (%f , %f , %f)", o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_loc2wor", Name = "Local To World (Vector)",
			Inputs = EntVec, InputTypes = EntVecTypes, OutputTypes = Vector, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e ? e.LocalToWorld( V( a[1] ) ) : Vec3.Zero,
			Label = ( o, a ) => Xyz( "Local To World Vector = (%f , %f , %f)", o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_wor2loc", Name = "World To Local (Vector)",
			Inputs = EntVec, InputTypes = EntVecTypes, OutputTypes = Vector, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e ? e.WorldToLocal( V( a[1] ) ) : Vec3.Zero,
			Label = ( o, a ) => Xyz( "World To Local Vector = (%f , %f , %f)", o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_loc2worang", Name = "Local To World (Angle)",
			Inputs = EntAng, InputTypes = EntAngTypes, OutputTypes = Angle, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e ? e.LocalToWorldAngles( A( a[1] ) ) : Ang.Zero,
			Label = ( o, a ) => Pyr( "Local To World Angles = (%d,%d,%d)", o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_wor2locang", Name = "World To Local (Angle)",
			Inputs = EntAng, InputTypes = EntAngTypes, OutputTypes = Angle, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e ? e.WorldToLocalAngles( A( a[1] ) ) : Ang.Zero,
			Label = ( o, a ) => Pyr( "World To Local Angles = (%d,%d,%d)", o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_health", Name = "Health",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Normal, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e ? e.Health() : 0.0,
			Label = ( o, a ) => Fmt( "Health = %d", o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_isalive", Name = "Is Alive",
			Inputs = Ent, InputTypes = EntType, Timed = true,
			// Ent:Alive() is a Player method: on any other valid entity the Lua errors every think.
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e ? B( P( e, "Alive" ).Alive() ) : 0.0,
			Label = ( o, a ) => Fmt( "Alive = %d", o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_radius", Name = "Radius", Description = "Gets the widest radius of the entity's bounding box.",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Normal, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e ? e.BoundingRadius() : 0.0,
			Label = ( o, a ) => Fmt( "Radius = %d", o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_mass", Name = "Mass",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Normal, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e && e.GetPhysicsObject() is { IsValid: true } phys ? phys.GetMass() : 0.0,
			Label = ( o, a ) => Fmt( "Mass = %d", o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_masscenter", Name = "Mass Center", Description = "Gets the entity's center of mass.",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Vector, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e && e.GetPhysicsObject() is { IsValid: true } phys ? e.LocalToWorld( phys.GetMassCenter() ) : Vec3.Zero,
			Label = ( o, a ) => Xyz( "Mass Center = (%d,%d,%d)", o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_masscenterlocal", Name = "Mass Center (local)", Description = "Gets the entity's center of mass relative to itself.",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Vector, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e && e.GetPhysicsObject() is { IsValid: true } phys ? phys.GetMassCenter() : Vec3.Zero,
			Label = ( o, a ) => Xyz( "Mass Center (local) = (%d,%d,%d)", o ),
		} );

		g.Add( Is( "entity_isplayer", "Is Player", "Is Player", e => e.IsPlayer() ) );
		g.Add( Is( "entity_isnpc", "Is NPC", "Is NPC", e => e.IsNPC() ) );
		g.Add( Is( "entity_isvehicle", "Is Vehicle", "Is Vehicle", e => e.IsVehicle() ) );
		// The world entity is never IsValid() in GMod, so this reads 0 for it too.
		g.Add( Is( "entity_isworld", "Is World", "Is World", e => e.IsWorld() ) );
		g.Add( Is( "entity_isongrnd", "Is On Ground", "Is On Ground", e => e.IsOnGround() ) );
		g.Add( Is( "entity_isunderwater", "Is Under Water", "Is Under Water", e => e.WaterLevel() > 0 ) );

		g.Add( new GateAction
		{
			Key = "entity_angles", Name = "Angles",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Angle, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e ? e.GetAngles() : Ang.Zero,
			Label = ( o, a ) => Pyr( "Angles = (%d,%d,%d)", o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_material", Name = "Material",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Str1, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e ? e.GetMaterial() : "",
			Label = ( o, a ) => Fmt( "Material = %q", o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_skin", Name = "Skin",
			Inputs = Ent, InputTypes = EntType, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e ? e.GetSkin() : 0.0,
			Label = ( o, a ) => Fmt( "Skin = %d", o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_owner", Name = "Owner",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Entity, Timed = true,
			// Ent:IsValid() and WireLib.GetOwner(Ent) or gate:GetPlayer(): GetOwner is nil without a valid owner.
			Output = ( gate, a ) =>
			{
				if ( E( gate, a[0] ) is { IsValid: true } e && e.GetPlayer() is { IsValid: true } owner ) return Ref( owner );
				return Ref( gate.GetPlayer() );
			},
			Label = ( o, a ) => Fmt( "owner(%s) = %s", a[0], Tostr( o ) ),
		} );

		g.Add( Is( "entity_isheld", "Is Player Holding", "Is Player Holding", e => e.IsPlayerHolding(),
			"Outputs 1 if a player is holding the object with the physgun, gravgun, or use key." ) );
		g.Add( Is( "entity_isonfire", "Is On Fire", "Is On Fire", e => e.IsOnFire() ) );
		g.Add( Is( "entity_isweapon", "Is Weapon", "Is Weapon", e => e.IsWeapon() ) );

		g.Add( new GateAction
		{
			Key = "entity_iscrouching", Name = "Is Crouching",
			Inputs = Ent, InputTypes = EntType, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e && e.IsPlayer() ? B( P( e, "Crouching" ).Crouching() ) : 0.0,
			Label = ( o, a ) => Fmt( "Crouching = %d", o ),
		} );

		g.Add( new GateAction
		{
			Key = "player_armor", Name = "Armor",
			Inputs = Ent, InputTypes = EntType, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e && e.IsPlayer() ? P( e, "Armor" ).Armor() : 0.0,
			Label = ( o, a ) => Fmt( "Armor = %d", o ),
		} );

		g.Add( new GateAction
		{
			Key = "player_kd", Name = "Kills/Deaths",
			Inputs = Ent, InputTypes = EntType, Outputs = new[] { "Kills", "Deaths" }, Timed = true,
			OutputMulti = ( gate, a ) =>
			{
				if ( E( gate, a[0] ) is not { IsValid: true } e || !e.IsPlayer() ) return new object?[] { 0.0, 0.0 };
				var p = P( e, "Frags" );
				return new object?[] { p.Frags(), p.Deaths() };
			},
			Label = ( o, a ) => Fmt( "Kills: %d  Deaths: %d", O( o, "Kills" ), O( o, "Deaths" ) ),
		} );

		g.Add( new GateAction
		{
			Key = "player_team", Name = "Team",
			Inputs = Ent, InputTypes = EntType, Outputs = new[] { "Team", "TeamName" }, OutputTypes = new[] { "NORMAL", "STRING" }, Timed = true,
			OutputMulti = ( gate, a ) =>
			{
				if ( E( gate, a[0] ) is not { IsValid: true } e || !e.IsPlayer() ) return new object?[] { -1.0, "(none)" };
				int team = P( e, "Team" ).Team();
				return new object?[] { (double)team, Game( gate ).TeamGetName( team ) };
			},
			Label = ( o, a ) => Fmt( "Team: %s (%d)", O( o, "TeamName" ), O( o, "Team" ) ),
		} );

		g.Add( new GateAction
		{
			Key = "player_invehicle", Name = "Is In Vehicle",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Normal, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e && e.IsPlayer() && P( e, "InVehicle" ).InVehicle() ? 1.0 : 0.0,
			Label = ( o, a ) => Fmt( "Is In Vehicle = %d", o ),
		} );

		g.Add( new GateAction
		{
			Key = "player_connected", Name = "Time Connected", Description = "Outputs the duration the player has been in the server in seconds.",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Normal, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e && e.IsPlayer() ? P( e, "TimeConnected" ).TimeConnected() : 0.0,
			Label = ( o, a ) => Fmt( "Time Connected = %d", o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_aimentity", Name = "AimEntity", Description = "Gets the entity that the player is looking at.",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Entity, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e && e.IsPlayer()
				? Ref( P( e, "GetEyeTraceNoCursor" ).GetEyeTraceNoCursor().Entity )
				: WireEntityRef.Null,
			Label = ( o, a ) => Fmt( "Aim Entity = %s", Tostr( o ) ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_aimenormal", Name = "AimNormal", Description = "Gets the aim direction of an entity.",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Vector, Timed = true,
			Output = ( gate, a ) =>
			{
				if ( E( gate, a[0] ) is not { IsValid: true } e ) return Vec3.Zero;
				return e.IsPlayer() ? P( e, "GetAimVector" ).GetAimVector() : e.GetForward();
			},
			Label = ( o, a ) => { var v = V( o ); return Fmt( "Aim Normal (%s) = (%d,%d,%d)", a[0], v.X, v.Y, v.Z ); },
		} );

		g.Add( new GateAction
		{
			Key = "entity_aimedirection", Name = "AimDirection", Description = "Gets the aim direction of a player.",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Vector, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e && e.IsPlayer()
				? P( e, "GetEyeTraceNoCursor" ).GetEyeTraceNoCursor().Normal
				: Vec3.Zero,
			Label = ( o, a ) => { var v = V( o ); return Fmt( "Aim Direction (%s) = (%d,%d,%d)", a[0], v.X, v.Y, v.Z ); },
		} );

		g.Add( new GateAction
		{
			Key = "entity_inertia", Name = "Inertia",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Vector, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e && e.GetPhysicsObject() is { IsValid: true } phys ? phys.GetInertia() : Vec3.Zero,
			// The label formats the global `Ent`, which is nil (its parameter is called A).
			Label = ( o, a ) => { var v = V( o ); return Fmt( "inertia(%s) = (%d,%d,%d)", null, v.X, v.Y, v.Z ); },
		} );

		g.Add( new GateAction
		{
			Key = "entity_setmass", Name = "Set Mass",
			Inputs = new[] { "Ent", "Val" }, InputTypes = new[] { "ENTITY", "NORMAL" },
			Output = ( gate, a ) =>
			{
				var ent = E( gate, a[0] );
				if ( !CanTool( gate, ent, "weight" ) ) return null;
				if ( ent!.GetPhysicsObject() is not { IsValid: true } phys ) return null;
				phys.SetMass( Clamp( N( a[1] ), 0.001, 50000 ) );
				return null;
			},
			Label = ( o, a ) => Fmt( "setMass(%s , %s)", a[0], a[1] ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_equal", Name = "Equal",
			Inputs = new[] { "A", "B" }, InputTypes = new[] { "ENTITY", "ENTITY" },
			Output = ( gate, a ) => Equals( a[0], a[1] ) ? 1.0 : 0.0,
			Label = ( o, a ) => Fmt( "(%s  = =  %s) = %d", a[0], a[1], o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_inequal", Name = "Inequal",
			Inputs = new[] { "A", "B" }, InputTypes = new[] { "ENTITY", "ENTITY" },
			Output = ( gate, a ) => Equals( a[0], a[1] ) ? 0.0 : 1.0,
			Label = ( o, a ) => Fmt( "(%s  ! =  %s) = %d", a[0], a[1], o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_setcol", Name = "Set Color",
			Inputs = new[] { "Ent", "Col" }, InputTypes = EntVecTypes,
			Output = ( gate, a ) =>
			{
				var ent = E( gate, a[0] );
				if ( !CanTool( gate, ent, "color" ) ) return null;
				var c = V( a[1] );
				// GMod's Color() caps each component with math.min(tonumber(x), 255).
				ent!.SetColor( new WireColor( Lua.Min( c.X, 255 ), Lua.Min( c.Y, 255 ), Lua.Min( c.Z, 255 ), 255 ) );
				return null;
			},
			Label = ( o, a ) =>
			{
				var c = a[1] is Vec3 v ? v : Vec3.Zero;
				return Fmt( "setColor(%s ,(%d,%d,%d) )", a[0], c.X, c.Y, c.Z );
			},
		} );

		g.Add( new GateAction
		{
			Key = "entity_driver", Name = "Driver",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Entity, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e && e.IsVehicle() ? Ref( e.GetDriver() ) : WireEntityRef.Null,
			Label = ( o, a ) =>
			{
				var name = "NULL";
				if ( o is WireEntityRef { IsValid: true } r )
					name = (r.Target as IGamePlayer ?? throw new WireException( "attempt to call method 'Nick' (a nil value)" )).Nick();
				return Fmt( "Driver: %s", name );
			},
		} );

		g.Add( new GateAction
		{
			Key = "entity_clr", Name = "Color",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Vector, Timed = true,
			Output = ( gate, a ) =>
			{
				if ( E( gate, a[0] ) is not { IsValid: true } e ) return Vec3.Zero;
				var c = e.GetColor();
				return new Vec3( c.R, c.G, c.B );
			},
			Label = ( o, a ) => { var v = V( o ); return Fmt( "color(%s) = (%d,%d,%d)", a[0], v.X, v.Y, v.Z ); },
		} );

		g.Add( new GateAction
		{
			Key = "entity_name", Name = "Name", Description = "Gets the name of a player.",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Str1, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e && e.IsPlayer() ? P( e, "Nick" ).Nick() : "",
			Label = ( o, a ) => Fmt( "name(%s) = %s", a[0], o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_aimpos", Name = "AimPosition", Description = "Gets the position that the player is looking at.",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Vector, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e && e.IsPlayer()
				? P( e, "GetEyeTraceNoCursor" ).GetEyeTraceNoCursor().HitPos
				: Vec3.Zero,
			Label = ( o, a ) => Xyz( "Aim Position = (%f , %f , %f)", o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_select", Name = "Select",
			Inputs = new[] { "Choice", "A", "B", "C", "D", "E", "F", "G", "H" },
			InputTypes = new[] { "NORMAL", "ENTITY", "ENTITY", "ENTITY", "ENTITY", "ENTITY", "ENTITY", "ENTITY", "ENTITY" },
			OutputTypes = Entity,
			// math.Clamp(Choice, 1, 8) is computed and discarded: ({...})[Choice] indexes with Choice as is.
			Output = ( gate, a ) => Pick( a, N( a[0] ) ),
			Label = ( o, a ) => Fmt( "select(%s) = %s", a[0], o ),
		} );

		// Bearing and Elevation, copied from E2

		g.Add( new GateAction
		{
			Key = "entity_bearing", Name = "Bearing", Description = "Gets the angle along the X, Y plane from the entity to the position.",
			Inputs = EntPos, InputTypes = EntVecTypes, OutputTypes = Normal, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e ? Bearing( e.WorldToLocal( V( a[1] ) ) ) : 0.0,
			Label = ( o, a ) => Cat( a[0] ) + ":Bearing(" + Cat( a[1] ) + ") = " + Cat( o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_elevation", Name = "Elevation", Description = "Gets the difference in elevation from the entity to the position.",
			Inputs = EntPos, InputTypes = EntVecTypes, OutputTypes = Normal, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e ? Elevation( e.WorldToLocal( V( a[1] ) ) ) : 0.0,
			Label = ( o, a ) => Cat( a[0] ) + ":Elevation(" + Cat( a[1] ) + ") = " + Cat( o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_heading", Name = "Heading", Description = "Gets the elevation and bearing from the entity to the position.",
			Inputs = EntPos, InputTypes = EntVecTypes,
			Outputs = new[] { "Bearing", "Elevation", "Heading" }, OutputTypes = new[] { "NORMAL", "NORMAL", "ANGLE" }, Timed = true,
			OutputMulti = ( gate, a ) =>
			{
				if ( E( gate, a[0] ) is not { IsValid: true } e ) return new object?[] { 0.0, 0.0, Ang.Zero };
				var local = e.WorldToLocal( V( a[1] ) );
				double bearing = Bearing( local ), elevation = Elevation( local );
				return new object?[] { bearing, elevation, new Ang( bearing, elevation, 0 ) };
			},
			Label = ( o, a ) => Cat( a[0] ) + ":Heading(" + Cat( a[1] ) + ") = " + Tostr( O( o, "Heading" ) ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_getattachments", Name = "Attachments", Description = "Returns an array of all attachment IDs for the entity's model.",
			Inputs = Ent, InputTypes = EntType, Outputs = new[] { "IDs", "Names" }, OutputTypes = new[] { "ARRAY", "ARRAY" },
			OutputMulti = ( gate, a ) =>
			{
				var ids = new List<object>();
				var names = new List<object>();
				if ( E( gate, a[0] ) is { IsValid: true } e && e.GetAttachments() is { } attachments )
				{
					foreach ( var att in attachments )
					{
						ids.Add( (double)att.Id );
						names.Add( att.Name );
					}
				}
				return new object?[] { ids, names };
			},
			Label = ( o, a ) => Fmt( "Attachments: %d found", (double)((List<object>)O( o, "IDs" )!).Count ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_getattachment", Name = "Attachment",
			Description = "Gets the position and angle of a specific attachment by ID or Name. Return Position/Angles must be > 0 to output their respective values.",
			Inputs = new[] { "Ent", "ID", "Name", "Return Position", "Return Angles" },
			InputTypes = new[] { "ENTITY", "NORMAL", "STRING", "NORMAL", "NORMAL" },
			Outputs = new[] { "Position", "Angles" }, OutputTypes = new[] { "VECTOR", "ANGLE" }, Timed = true,
			OutputMulti = ( gate, a ) =>
			{
				var none = new object?[] { null, null };
				if ( E( gate, a[0] ) is not { IsValid: true } e ) return none;
				double attachID = N( a[1] );
				string name = Str( a[2] );
				if ( name != "" )
				{
					int found = e.LookupAttachment( name );
					if ( found > 0 ) attachID = found;
				}
				if ( attachID <= 0 ) return none;
				var att = e.GetAttachment( Lua.ToInt( attachID ) );
				if ( att == null ) return none;
				return new object?[] { N( a[3] ) > 0 ? att.Pos : null, N( a[4] ) > 0 ? att.Ang : null };
			},
			Label = ( o, a ) =>
			{
				Vec3 p = V( O( o, "Position" ) );
				Ang r = A( O( o, "Angles" ) );
				return Fmt( "attachment(%s, id=%s, name=%q) Pos=(%d,%d,%d) Ang=(%d,%d,%d)",
					Tostr( a[0] ), Tostr( a[1] ), Tostr( a[2] ?? "" ), p.X, p.Y, p.Z, r.P, r.Y, r.R );
			},
		} );

		g.Add( new GateAction
		{
			Key = "entity_isfrozen", Name = "Is Frozen",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Normal, Timed = true,
			Output = ( gate, a ) =>
			{
				if ( E( gate, a[0] ) is not { IsValid: true } e ) return 0.0;
				if ( e.GetPhysicsObject() is not { IsValid: true } phys ) return 0.0;
				return phys.IsMoveable() ? 0.0 : 1.0;
			},
			Label = ( o, a ) => Fmt( "Is Frozen = %d", o ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_getchildren", Name = "Children", Description = "Returns an array of all children entities parented to the given entity.",
			Inputs = Ent, InputTypes = EntType, Outputs = new[] { "Children", "Count" }, OutputTypes = new[] { "ARRAY", "NORMAL" },
			OutputMulti = ( gate, a ) =>
			{
				var result = new List<object>();
				if ( E( gate, a[0] ) is not { IsValid: true } e ) return new object?[] { result, 0.0 };
				foreach ( var child in e.GetChildren() )
					if ( Valid( child ) ) result.Add( Ref( child ) );
				return new object?[] { result, (double)result.Count };
			},
			Label = ( o, a ) => Fmt( "Children: %d found", O( o, "Count" ) ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_vehicle", Name = "Vehicle",
			Description = "Returns the vehicle that the player is currently sitting in. Returns NULL if the player is not in a vehicle.",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Entity, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e && e.IsPlayer() ? Ref( P( e, "GetVehicle" ).GetVehicle() ) : WireEntityRef.Null,
			Label = ( o, a ) => Fmt( "vehicle(%s) = %s", Tostr( a[0] ), Tostr( o ) ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_getmovetype", Name = "Move Type", Description = "Returns the move type of an entity.",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Str1, Timed = true,
			Output = ( gate, a ) =>
			{
				if ( E( gate, a[0] ) is not { IsValid: true } e ) return MoveTypes[0];
				return MoveTypes.TryGetValue( e.GetMoveType(), out var name ) ? name : null;
			},
			Label = ( o, a ) => Fmt( "getMoveType(%s) = %s", Tostr( a[0] ), o ?? "" ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_activeweapon", Name = "Weapon", Description = "Returns the weapon the player is currently holding.",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Entity, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e && e.IsPlayer() ? Ref( P( e, "GetActiveWeapon" ).GetActiveWeapon() ) : WireEntityRef.Null,
			Label = ( o, a ) =>
			{
				var name = o is WireEntityRef { IsValid: true } r ? r.Target!.ClassName : "none";
				return Fmt( "activeWeapon(%s) = %s", Tostr( a[0] ), name );
			},
		} );

		g.Add( new GateAction
		{
			Key = "entity_weapons", Name = "Weapons", Description = "Returns an array of all weapons in the player's inventory.",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Array, Timed = true,
			Output = ( gate, a ) =>
			{
				var list = new List<object>();
				if ( E( gate, a[0] ) is { IsValid: true } e && e.IsPlayer() )
					foreach ( var w in P( e, "GetWeapons" ).GetWeapons() ) list.Add( Ref( w ) );
				return list;
			},
			Label = ( o, a ) => Fmt( "Weapons(%s) = %d items", Tostr( a[0] ), (double)((List<object>)o).Count ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_eyepos", Name = "Eye Position", Description = "Returns the position of the player's eyes.",
			Inputs = Ent, InputTypes = EntType, OutputTypes = Vector, Timed = true,
			Output = ( gate, a ) => E( gate, a[0] ) is { IsValid: true } e && e.IsPlayer() ? e.EyePos() : null,
			Label = ( o, a ) => { var v = V( o ); return Fmt( "eyePos(%s) = (%d,%d,%d)", Tostr( a[0] ), v.X, v.Y, v.Z ); },
		} );

		g.Add( new GateAction
		{
			Key = "entity_setanglevelocity", Name = "Set Angle Velocity",
			Inputs = EntVec, InputTypes = EntVecTypes, Timed = true,
			Output = ( gate, a ) =>
			{
				var ent = E( gate, a[0] );
				if ( !CanPhysgun( gate, ent ) ) return null;
				if ( ent!.GetPhysicsObject() is not { IsValid: true } phys ) return null;
				phys.SetAngleVelocity( ClampForce( gate, V( a[1] ) ) );
				return null;
			},
			Label = ( o, a ) => Fmt( "(%s):setAngleVelocity(%s)", a[0], a[1] ),
		} );

		g.Add( new GateAction
		{
			Key = "entity_setvelocity", Name = "Set Velocity",
			Inputs = EntVec, InputTypes = EntVecTypes, Timed = true,
			Output = ( gate, a ) =>
			{
				var ent = E( gate, a[0] );
				if ( !CanPhysgun( gate, ent ) ) return null;
				if ( ent!.GetPhysicsObject() is not { IsValid: true } phys ) return null;
				phys.SetVelocity( ClampForce( gate, V( a[1] ) ) );
				return null;
			},
			Label = ( o, a ) => Fmt( "(%s):setVelocity(%s)", a[0], a[1] ),
		} );

		g.Category();
	}
}
