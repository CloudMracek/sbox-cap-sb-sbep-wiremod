using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gates;

namespace Wire.Entities;

/// <summary>gmod_wire_weight: sets the mass of its own prop.</summary>
public class WireWeight : WireDevice
{
	public override string ClassName => "gmod_wire_weight";
	public override string PrintName => "Wire Weight";
	public override string WireDebugName => "Weight";

	public WireWeight( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Weight" } );
		WireLib.CreateOutputs( this, new[] { "Weight" } );
	}

	/// <summary>ENT:Initialize's overlay with the mass the prop has (the host calls this once the entity has its physics).</summary>
	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
	{
		var phys = GameEntity?.GetPhysicsObject();
		ShowOutput( phys is { IsValid: true } ? phys.GetMass() : 0 );
	}

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		var v = (double)value;
		if ( !(v > 0) ) return;
		var phys = GameEntity?.GetPhysicsObject();
		if ( phys is not { IsValid: true } ) return;
		v = Math.Clamp( v, 0.001, 50000 );
		phys.SetMass( v );
		phys.Wake();
		ShowOutput( v );
		WireLib.TriggerOutput( this, "Weight", v );
	}

	void ShowOutput( double value ) => SetOverlayText( "Weight: " + Lua.Num( value ) );
}

/// <summary>gmod_wire_detonator: when triggered it hurts its target, explodes and removes itself.</summary>
public class WireDetonator : WireDevice
{
	public override string ClassName => "gmod_wire_detonator";
	public override string PrintName => "Wire Detonator";
	public override string WireDebugName => "Detonator";

	public double Damage;
	double trigger;
	/// <summary>self.target: set by the tool's link (and the dupe).</summary>
	public IGameEntity? Target { get; set; }

	public WireDetonator( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Trigger" } );
	}

	public void Setup( double damage )
	{
		Damage = damage;
		ShowOutput( 0 );
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s ) => Setup( Num( s, "damage", 0 ) );
	public override Dictionary<string, object> Settings => new() { ["damage"] = Damage };

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		if ( iname == "Trigger" ) ShowOutput( (double)value );
	}

	void ShowOutput( double t )
	{
		if ( t == trigger ) return;
		SetOverlayText( Lua.Num( Damage ) + " = " + Lua.Num( t ) );
		trigger = t;
		if ( t > 0 ) DoDamage();
	}

	void DoDamage()
	{
		var self = GameEntity;
		if ( Target is { IsValid: true } target ) target.TakeDamage( Damage, GetPlayer(), self );
		World.Game?.Effect( "Explosion", self?.GetPos() ?? default );
		Remove();
	}
}

/// <summary>gmod_wire_damage_detector: reports the damage dealt to the linked entities within a tick.</summary>
public class WireDamageDetector : WireDevice, IE2Linkable
{
	public override string ClassName => "gmod_wire_damage_detector";
	public override string PrintName => "Wire Damage Detector";
	public override string WireDebugName => "Damage Detector";

	static readonly Dictionary<long, string> DmgTypes = new()
	{
		[0] = "Generic", [1] = "Crush", [2] = "Bullet", [4] = "Slash", [8] = "Burn", [16] = "Vehicle", [32] = "Fall", [64] = "Explosive",
		[128] = "Club", [256] = "Shock", [512] = "Sonic", [1024] = "Laser", [16384] = "Drown", [32768] = "Paralyze", [65536] = "Neurotoxin",
		[131072] = "Poison", [262144] = "Radiation", [1048576] = "Toxic", [8388608] = "Gravgun", [16777216] = "Plasma",
		[33554432] = "AirboatGun", [268435456] = "Direct",
	};

	/// <summary>Wire_Damage_Detectors and the one PostEntityTakeDamage hook that walks it.</summary>
	sealed class Registry
	{
		public readonly List<WireDamageDetector> Detectors = new();
		public readonly object Key = new();
	}

	static Registry RegistryOf( WireWorld w )
	{
		if ( !w.Globals.TryGetValue( "wire_damage_detectors", out var r ) )
		{
			var reg = new Registry();
			w.Globals["wire_damage_detectors"] = r = reg;
			w.Hooks.OnEntityDamaged( reg.Key, ( ent, dmg ) => OnDamage( reg, w, ent, dmg ) );
		}
		return (Registry)r;
	}

	static void OnDamage( Registry reg, WireWorld w, IGameEntity ent, GameDamage dmg )
	{
		double curtime = w.CurTime;
		foreach ( var d in reg.Detectors.ToArray() )
		{
			if ( !d.on ) continue;
			if ( !d.updated )
			{
				d.updated = true;
				d.UpdateLinkedEnts();
				d.NextThink( curtime );
			}
			if ( d.keyEnts.Contains( ent.EntIndex ) ) d.UpdateDamage( dmg, ent );
		}
	}

	bool on, updated, hit;
	double includeConstrained;
	double damage, count;
	string dmgType = "";
	object?[] firstHit = new object?[5]; // attacker, victim, position, force, type
	readonly List<IGameEntity> linked = new();
	HashSet<int> keyEnts = new();
	E2Table victims = new();

	public IReadOnlyList<IGameEntity> LinkedEntities => linked;

	public WireDamageDetector( WireWorld w ) : base( w )
	{
		RegistryOf( w ).Detectors.Add( this );
		WireLib.CreateOutputs( this, new[] { "Clk", "Damage", "Attacker [ENTITY]", "Victim [ENTITY]", "Victims [TABLE]", "Position [VECTOR]", "Force [VECTOR]", "Type [STRING]" } );
		WireLib.CreateInputs( this, new[]
		{
			"On",
			"Entity (This entity will be added whenever this input changes to a valid entity) [ENTITY]",
			"Entities (These entities will be added whenever this input changes.\nCan be changed at most once per second.) [ARRAY]",
			"Reset",
		} );
		if ( GameEntity is { } self ) LinkEnt( self );
		WireLib.TriggerOutput( this, "Victims", victims );
	}

	public void Setup( double includeConstrained ) => this.includeConstrained = includeConstrained;
	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
	{
		Setup( Num( s, "includeconstrained", 0 ) );
		PrepareOverlayData();
	}
	public override Dictionary<string, object> Settings => new() { ["includeconstrained"] = includeConstrained };

	static IGameEntity? AsEntity( object? o ) => (o as WireEntityRef)?.Target as IGameEntity ?? o as IGameEntity;

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name == "On" ) on = (double)value != 0;
		else if ( name == "Entities" )
		{
			ClearEntities();
			foreach ( var o in (List<object>)value )
				if ( AsEntity( o ) is { IsValid: true } e ) LinkEnt( e );
			PrepareOverlayData();
		}
		else if ( name == "Entity" )
		{
			if ( AsEntity( value ) is { IsValid: true } e ) { LinkEnt( e ); PrepareOverlayData(); }
		}
		else if ( name == "Reset" )
		{
			// `if value then`: every number is truthy
			count = 0;
			firstHit = new object?[5];
			victims = new E2Table();
			damage = 0;
			TriggerOutputs();
		}
	}

	void TriggerOutputs()
	{
		var attacker = firstHit[0] as IGameEntity;
		WireLib.TriggerOutput( this, "Attacker", attacker is { IsValid: true } ? WireEntityRef.Of( attacker ) : WireEntityRef.Null );
		var victim = firstHit[1] as IGameEntity;
		WireLib.TriggerOutput( this, "Victim", victim is { IsValid: true } ? WireEntityRef.Of( victim ) : WireEntityRef.Null );
		WireLib.TriggerOutput( this, "Victims", victims );
		WireLib.TriggerOutput( this, "Position", firstHit[2] ?? default( Vec3 ) );
		WireLib.TriggerOutput( this, "Force", firstHit[3] ?? default( Vec3 ) );
		WireLib.TriggerOutput( this, "Type", firstHit[4] ?? "" );
		WireLib.TriggerOutput( this, "Damage", damage );
		WireLib.TriggerOutput( this, "Clk", count );
	}

	void UpdateLinkedEnts()
	{
		if ( linked.Count == 0 ) { keyEnts = new(); return; }
		var keys = new HashSet<int>();
		keyEnts = keys;
		bool constrained = includeConstrained == 1;
		foreach ( var ent in linked )
		{
			if ( constrained )
				foreach ( var c in World.GameOrEmpty.GetAllConstrainedEntities( ent ) ?? Array.Empty<IGameEntity>() ) keys.Add( c.EntIndex );
			keys.Add( ent.EntIndex );
		}
	}

	void UpdateDamage( GameDamage dmg, IGameEntity ent )
	{
		double d = dmg.Damage;
		var v = victims;
		if ( !hit )
		{
			dmgType = DmgTypes.TryGetValue( dmg.DamageType, out var t ) ? t : "Other";
			firstHit = new object?[] { dmg.Attacker, ent, dmg.Position, dmg.Force, dmgType };
			v = new E2Table();
			victims = v;
			hit = true;
		}
		if ( dmgType == "Explosive" )
		{
			if ( damage < d ) { damage = d; firstHit[1] = ent; }
		}
		else damage += d;

		var id = Lua.Num( ent.EntIndex );
		double prior = v.S.TryGetValue( id, out var p ) ? (double)p : 0;
		if ( !v.S.ContainsKey( id ) ) v.Size++;
		v.S[id] = d + prior;
		v.STypes[id] = "n";
		count++;
	}

	public override bool WantsThink => true;
	public override bool Think()
	{
		updated = false;
		hit = false;
		if ( damage > 0 )
		{
			TriggerOutputs();
			damage = 0;
		}
		return true;
	}

	public bool CheckEnt( IGameEntity? check ) => check != null && linked.Any( e => e.EntIndex == check.EntIndex );

	public bool LinkEnt( IGameEntity ent )
	{
		if ( CheckEnt( ent ) ) return false;
		linked.Add( ent );
		return true;
	}

	public bool UnlinkEnt( IGameEntity ent )
	{
		int i = linked.FindIndex( e => e.EntIndex == ent.EntIndex );
		if ( i < 0 ) return false;
		linked.RemoveAt( i );
		return true;
	}

	public void ClearEntities() => linked.Clear();

	/// <summary>ENT:PrepareOverlayData, run when the overlay is requested.</summary>
	public void PrepareOverlayData()
	{
		int num = linked.Count;
		var self = GameEntity;
		SetOverlayText( G.Fmt( "(%s)\nLinked to %s entities%s", includeConstrained == 1 ? "Constrained Props" : "Individual Props", (double)num,
			num == 1 && self != null && linked[0].EntIndex == self.EntIndex ? "\nLinked only to self" : "" ) );
	}

	protected override void OnRemove()
	{
		RegistryOf( World ).Detectors.Remove( this );
		ClearEntities();
	}

	bool? IE2Linkable.E2Link( IGameEntity ent ) => LinkEnt( ent );
	bool? IE2Linkable.E2Unlink( IGameEntity ent ) => UnlinkEnt( ent );
	bool IE2Linkable.E2Clear() { ClearEntities(); return true; }
}

/// <summary>gmod_wire_exit_point: teleports players leaving a linked vehicle to a position and view angle.</summary>
public class WireExitPoint : WireDevice
{
	public override string ClassName => "gmod_wire_exit_point";
	public override string PrintName => "Wire Vehicle Exit Point";

	/// <summary>The file locals: ExitPoints and the "ExitPoint.Unlink" CallOnRemove names (one per vehicle, the last linker wins).</summary>
	sealed class Registry
	{
		public readonly List<WireExitPoint> ExitPoints = new();
		public readonly Dictionary<int, WireExitPoint> UnlinkCallbacks = new();
		public readonly object Key = new();
	}

	static Registry RegistryOf( WireWorld w )
	{
		if ( !w.Globals.TryGetValue( "wire_exit_points", out var r ) )
		{
			var reg = new Registry();
			w.Globals["wire_exit_points"] = r = reg;
			w.Hooks.OnLeaveVehicle( reg.Key, ( ply, veh ) => MovePlayer( reg, w, ply, veh ) );
			w.Hooks.OnEntityRemoved( reg.Key, ent =>
			{
				if ( !reg.UnlinkCallbacks.TryGetValue( ent.EntIndex, out var owner ) ) return;
				reg.UnlinkCallbacks.Remove( ent.EntIndex );
				if ( owner.IsValid ) owner.UnlinkEnt( ent );
			} );
		}
		return (Registry)r;
	}

	public Vec3 Position;
	public Ang Angle;
	public bool Global, GlobalAngle;
	readonly Dictionary<int, IGameEntity> entities = new();
	List<IGameEntity?>? toLink;
	int? toLinkCounter;

	public IReadOnlyCollection<IGameEntity> Entities => entities.Values;

	public WireExitPoint( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[]
		{
			"Entity (Links the exit point controller to a single specified vehicle and unlinks all others.) [ENTITY]",
			"Entities (Links the exit point controller to the specified array of vehicles.\nEntities will be linked one by one and this value can't be changed during this time.) [ARRAY]",
			"Position (Whenever a player exits a linked vehicle, they will be teleported to this position.\nOnly either this or 'Local Position' can be used at a time. The last changed input is used.) [VECTOR]",
			"Local Position (Whenever a player exits a linked vehicle, they will be teleported to this position, relative to the vehicle they just exited.\nOnly either this or 'Position' can be used at a time. The last changed input is used.) [VECTOR]",
			"Angle (Whenever a player exits a linked vehicle, they will be rotated to face this angle.\nOnly either this or 'Local Angle' can be used at a time. The last changed input is used.) [ANGLE]",
			"Local Angle (Whenever a player exits a linked vehicle, they will rotated to face this angle, relative to the vehicle they just exited.\nOnly either this or 'Angle' can be used at a time. The last changed input is used.) [ANGLE]",
		} );
		RegistryOf( w ).ExitPoints.Add( this );
		ShowOutput();
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name == "Entity" )
		{
			entities.Clear();
			var e = AsEntity( value );
			if ( CheckPP( e ) ) LinkEnt( e );
		}
		else if ( name == "Entities" )
		{
			if ( toLink != null ) return;
			ClearEntities();
			var list = (List<object>)value;
			if ( list.Count > 0 )
			{
				toLink = list.Select( AsEntity ).ToList();
				toLinkCounter = null;
			}
		}
		else if ( name == "Position" ) { Position = (Vec3)value; Global = true; }
		else if ( name == "Local Position" ) { Position = (Vec3)value; Global = false; }
		else if ( name == "Angle" ) { Angle = (Ang)value; GlobalAngle = true; }
		else if ( name == "Local Angle" ) { Angle = (Ang)value; GlobalAngle = false; }
		ShowOutput();
	}

	static IGameEntity? AsEntity( object? o ) => (o as WireEntityRef)?.Target as IGameEntity ?? o as IGameEntity;

	void ShowOutput()
	{
		string linking = toLink != null && toLinkCounter != null ? "\nLinking " + (toLink.Count - toLinkCounter.Value) + " entities..." : "";
		SetOverlayText( G.Fmt( "Entities linked: %i\n%sPosition: (%.2f, %.2f, %.2f)%s", (double)entities.Count, Global ? "" : "Local ",
			Position.X, Position.Y, Position.Z, linking ) );
	}

	/// <summary>Prop protection: the owner needs the hoverdrive controller tool on the vehicle.</summary>
	bool CheckPP( IGameEntity? ent )
	{
		if ( ent is not { IsValid: true } ) return false;
		var ply = Ply;
		if ( ply is not { IsValid: true } ) return false;
		return World.Game!.CanTool( ply, ent, "wire_hoverdrivecontroller" );
	}

	public override bool WantsThink => true;
	public override bool Think()
	{
		if ( toLink == null ) return false;
		toLinkCounter = (toLinkCounter ?? 0) + 1;
		if ( toLinkCounter > toLink.Count )
		{
			toLink = null;
			toLinkCounter = null;
		}
		else
		{
			var ent = toLink[toLinkCounter.Value - 1];
			if ( CheckPP( ent ) ) LinkEnt( ent, true );
		}
		ShowOutput();
		NextThink( World.CurTime + 0.1 );
		return true;
	}

	static void MovePlayer( Registry reg, WireWorld w, IGamePlayer ply, IGameEntity vehicle )
	{
		foreach ( var ep in reg.ExitPoints.ToArray() )
		{
			if ( !ep.IsValid || SourceMath.IsZero( ep.Position.X, ep.Position.Y, ep.Position.Z ) || !ep.entities.ContainsKey( vehicle.EntIndex ) ) continue;
			var clamp = Math.Max( 0, Math.Truncate( w.GameOrEmpty.GetCvarNumber( "wire_pod_exit_distance", 1000 ) ) );
			var lift = SourceMath.Vec( 0, 0, 5 );
			if ( ep.Global )
			{
				var origin = vehicle.GetPos();
				var direction = SourceMath.Sub( ep.Position, origin );
				double dist = SourceMath.Length( direction );
				ply.SetPos( SourceMath.Add( SourceMath.Add( origin, SourceMath.Mul( SourceMath.Div( direction, dist ), Math.Min( dist, clamp ) ) ), lift ) );
			}
			else
			{
				double dist = SourceMath.Length( ep.Position );
				ply.SetPos( SourceMath.Add( vehicle.LocalToWorld( SourceMath.Mul( SourceMath.Div( ep.Position, dist ), Math.Min( dist, clamp ) ) ), lift ) );
			}

			if ( ep.GlobalAngle ) ply.SetEyeAngles( SourceMath.Ang( ep.Angle.P, ep.Angle.Y, 0 ) );
			else
			{
				var ang = ep.GameEntity?.LocalToWorldAngles( ep.Angle ) ?? ep.Angle;
				ply.SetEyeAngles( SourceMath.Ang( ang.P, ang.Y, 0 ) );
			}
			return;
		}
	}

	/// <summary>ENT:LinkEnt(ent, dontNotify); WireLib.GetClosestRealVehicle is the host's concern, as for the pod controllers.</summary>
	public (bool Ok, string? Error)? LinkEnt( IGameEntity? ent, bool dontNotify = false )
	{
		if ( ent is not { IsValid: true } || !ent.IsVehicle() ) return (false, "Must link to a vehicle");
		if ( entities.ContainsKey( ent.EntIndex ) ) return null;
		entities[ent.EntIndex] = ent;
		RegistryOf( World ).UnlinkCallbacks[ent.EntIndex] = this;
		if ( !dontNotify ) ShowOutput();
		return (true, null);
	}

	public bool UnlinkEnt( IGameEntity ent )
	{
		if ( !entities.Remove( ent.EntIndex ) ) return false;
		RegistryOf( World ).UnlinkCallbacks.Remove( ent.EntIndex );
		ShowOutput();
		return true;
	}

	public void ClearEntities()
	{
		entities.Clear();
		ShowOutput();
	}

	protected override void OnRemove() => RegistryOf( World ).ExitPoints.Remove( this );
}
