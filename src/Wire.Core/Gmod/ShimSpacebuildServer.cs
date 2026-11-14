using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

// What lua/caf/addons/server/spacebuild.lua (and the Spacebuild files after it) call that the shim did not have yet: player_manager.AddValidModel,
// hook.Remove, gamemode.Call, game.CleanUpMap (a function value the file replaces), ents.FindByName, table.Add, CreateConVar with flags,
// Entity:GetKeyValues / SilentKill / IsSuperAdmin, PhysObj:EnableDrag.

/// <summary>player_manager.AddValidModel(name, model): the model list of the player model menu.</summary>
public static class player_manager
{
	public static readonly Dictionary<string, string> ValidModels = new();
	public static void AddValidModel( string name, string model ) => ValidModels[name] = model;
}

/// <summary>gamemode.Call(name, ...): the hook (GAMEMODE functions are the hooks of the base gamemode, which the shim does not have).</summary>
public static class gamemode
{
	public static object? Call( string name, params object?[] args ) => hook.Call( name, args );
}

public static partial class game
{
	/// <summary>
	/// game.CleanUpMap(dontSendToClients, ExtraFilters): a function value, as in Lua, so a file can wrap it (`local originalCleanUpMap = game.CleanUpMap`).
	/// The original is the engine layer's (GmodWorld.CleanUpMapEngine).
	/// </summary>
	public static Action<bool?, List<object?>?> CleanUpMap = ( dontSendToClients, ExtraFilters ) => GmodWorld.CurrentOrNull?.CleanUpMapEngine?.Invoke( dontSendToClients, ExtraFilters );
	/// <summary>game.GetMap().</summary>
	public static string GetMap() => GmodWorld.Current.Game.GetMap();
}

public sealed partial class GmodWorld
{
	/// <summary>The engine's game.CleanUpMap.</summary>
	public Action<bool?, List<object?>?>? CleanUpMapEngine;
	/// <summary>Player:IsSuperAdmin().</summary>
	public Func<Entity, bool>? IsSuperAdmin;
}

public static partial class ents
{
	/// <summary>ents.FindByName(name): the entities with this targetname.</summary>
	public static List<Entity> FindByName( string name ) => FindByClass( "*" ).Where( e => e.GetName() == name ).ToList();
}

public static partial class Gmod
{
	/// <summary>CreateConVar(name, value, flags): the flags (FCVAR_*) are the engine's; the shim keeps the value.</summary>
	public static ConVar CreateConVar( string name, string value, object? flags ) => CreateConVar( name, value );
	public const int FCVAR_ARCHIVE = 128, FCVAR_CHEAT = 16384, FCVAR_SERVER_CAN_EXECUTE = 268435456;
}

public partial class Entity
{
	/// <summary>Entity:GetKeyValues(): the keyvalues of the engine entity (pairs order).</summary>
	public List<KeyValuePair<string, object?>> GetKeyValues()
		=> Backing == null ? new() : Backing.GetKeyValues().Select( kv => new KeyValuePair<string, object?>( kv.Key, kv.Value ) ).ToList();

	/// <summary>`ent.Method` as a test for a function of the entity's class table (`if env.IsStar and env:IsStar()`): the classes that Lua calls by name override this together with Call.</summary>
	public virtual bool HasMethod( string name ) => Tbl.TryGetValue( name, out var f ) && f is Delegate;

	/// <summary>Entity:GetMaxHealth() (0 when unset).</summary>
	public double GetMaxHealth() => Backing != null ? Backing.GetMaxHealth() : maxHealthValue;
	double maxHealthValue;
	/// <summary>Entity:SetMaxHealth(h).</summary>
	public void SetMaxHealth( double h ) { maxHealthValue = h; Backing?.SetMaxHealth( h ); }

	/// <summary>Player:SilentKill(): GAP, the host's KillSilent (a host without it kills with the notice).</summary>
	public void SilentKill() { if ( Backing is IGamePlayer p ) p.KillSilent(); }

	/// <summary>Player:IsSuperAdmin().</summary>
	public bool IsSuperAdmin() => World.IsSuperAdmin?.Invoke( this ) ?? false;
}

public sealed partial class PhysObj
{
	/// <summary>PhysObj:GetAngleVelocity(): the angular velocity (the engine body's; a scripted entity has none).</summary>
	public Vec3 GetAngleVelocity() => backing?.GetAngleVelocity() ?? Vec3.Zero;
	/// <summary>PhysObj:AddAngleVelocity(v): adds to the angular velocity of the engine body.</summary>
	public void AddAngleVelocity( Vec3 v ) => backing?.SetAngleVelocity( backing.GetAngleVelocity() + v );
	internal bool DragEnabled = true;
	/// <summary>PhysObj:EnableDrag(b). GAP: the engine layer has no drag switch; the value is kept.</summary>
	public void EnableDrag( bool b ) { DragEnabled = b; }
}

/// <summary>resource.AddFile(path): the files the clients download (the host layer sends them).</summary>
public static class resource
{
	public static readonly HashSet<string> Files = new();
	public static void AddFile( string path ) => Files.Add( path );
}

public static partial class constraint
{
	/// <summary>
	/// constraint.RemoveAll(ent): every constraint of the entity. GAP: only the relations of the shim (and their engine constraint) are removed; the
	/// engine constraints of an engine entity are listed but the engine layer cannot remove them by entity.
	/// </summary>
	public static void RemoveAll( Entity ent )
	{
		var w = ent.World;
		foreach ( var r in w.Relations.ToArray() )
			if ( r.A == ent || r.B == ent ) { r.Engine?.Remove(); w.RemoveRelation( r ); }
	}
}

public static partial class Gmod
{
	/// <summary>SafeRemoveEntity(ent): removes it when it is valid.</summary>
	public static void SafeRemoveEntity( Entity? ent ) { if ( ent != null && ent.IsValid() ) ent.Remove(); }
}

public partial class Entity
{
	/// <summary>Player:KeyDownLast(key): the key state of the player's previous tick (false for what is not a player of the engine).</summary>
	public bool KeyDownLast( int key ) => AsPlayer?.KeyDownLast( key ) ?? false;
}

public sealed partial class TraceRes
{
	/// <summary>tr.grav_plate: GAP, the field the gravity plate entity of the Spacebuild tools puts on a trace result in the engine; none before those entities are translated.</summary>
	public double? grav_plate;
}

public static partial class Gmod
{
	/// <summary>Wire_Remove(ent): the wire layer's removal of the wire links of an entity. GAP: the entities that call it (the Spacebuild ones) have no wire ports of the shim.</summary>
	public static void Wire_Remove( Entity ent ) { }
	/// <summary>Wire_Restored(ent): the wire layer's restore after a save load. GAP: see <see cref="Wire_Remove"/>.</summary>
	public static void Wire_Restored( Entity ent ) { }
	/// <summary>CDS_ShieldImpact(pos): the effect of the Combat Damage System shield; a global of that addon (nil without it, so the Lua errors when it is reached). GAP: no CDS here.</summary>
	public static void CDS_ShieldImpact( Vec3 pos ) => throw new InvalidOperationException( "attempt to call global 'CDS_ShieldImpact' (a nil value)" );
}

public static partial class math
{
	/// <summary>math.random(): a float in [0, 1).</summary>
	public static double random() => Random.Shared.NextDouble();
	/// <summary>math.fmod(x, y): the C fmod, the remainder keeps the sign of x.</summary>
	public static double fmod( double x, double y ) => x % y;
	/// <summary>math.abs(x)</summary>
	public static double abs( double x ) => Math.Abs( x );
}

public static partial class Gmod
{
	/// <summary>The type suffix of a wire port name ("Name [STRING]": the port is "Name").</summary>
	static string WirePortName( string spec ) { var i = spec.IndexOf( " [", StringComparison.Ordinal ); return i < 0 ? spec : spec.Substring( 0, i ); }
	/// <summary>Wire_CreateInputs(ent, names): the wire inputs of the entity; the table is the one the entity keeps as self.Inputs ({ Name = ... } per input).</summary>
	public static List<Dictionary<string, object?>> Wire_CreateInputs( Entity ent, string[] names )
	{
		ent.WireInputNames.Clear(); // the ports replace the ones the entity had
		ent.CreateWireInputs( names );
		ent.World?.RaiseWirePorts( ent, false, false );
		return names.Select( n => new Dictionary<string, object?> { ["Name"] = WirePortName( n ) } ).ToList();
	}
	/// <summary>Wire_AdjustInputs(ent, names): the inputs of the entity become the names (ports that stay keep their links).</summary>
	public static List<Dictionary<string, object?>> Wire_AdjustInputs( Entity ent, IEnumerable<string> names )
	{
		var arr = names.ToArray();
		ent.WireInputNames.Clear();
		ent.CreateWireInputs( arr );
		ent.World?.RaiseWirePorts( ent, false, true );
		return arr.Select( n => new Dictionary<string, object?> { ["Name"] = WirePortName( n ) } ).ToList();
	}
	/// <summary>Wire_AdjustOutputs(ent, names).</summary>
	public static void Wire_AdjustOutputs( Entity ent, IEnumerable<string> names )
	{
		ent.WireOutputNames.Clear();
		ent.CreateWireOutputs( names.ToArray() );
		ent.World?.RaiseWirePorts( ent, true, true );
	}
	/// <summary>Wire_CreateOutputs(ent, names): the wire outputs of the entity (self.Outputs).</summary>
	public static List<Dictionary<string, object?>> Wire_CreateOutputs( Entity ent, string[] names )
	{
		ent.WireOutputNames.Clear();
		ent.CreateWireOutputs( names );
		ent.World?.RaiseWirePorts( ent, true, false );
		return names.Select( n => new Dictionary<string, object?> { ["Name"] = WirePortName( n ) } ).ToList();
	}
}

public partial class Entity
{
	/// <summary>Entity:SetSequence(seq): the sequence the model plays. GAP: the shim keeps the id; the engine layer plays it through ResetSequence.</summary>
	public void SetSequence( int seq ) { AnimSeq = seq; }
}

public static partial class Gmod
{
	/// <summary>GetConVarNumber(name): the value of the convar as a number (0 for one that does not exist).</summary>
	public static double GetConVarNumber( string name ) => GmodWorld.Current.ConVars.TryGetValue( name, out var c ) ? c.GetFloat() : 0;
}

public partial class Entity
{
	/// <summary>ENT:SetPlayer(ply) of base_gmodentity: the founder of the entity (`self:SetVar("Founder", ply)`).</summary>
	public void SetPlayer( Entity? ply )
	{
		if ( ply != null && ply.IsValid() )
		{
			SetVar( "Founder", ply );
			SetNetworkedString( "FounderName", ply.Name() ); // self:SetNetworkedString("FounderName", ply:Nick())
		}
	}
	/// <summary>ENT:GetPlayerName() of base_gmodentity: `self:GetNetworkedString("FounderName")`.</summary>
	public string GetPlayerName() => GetNetworkedString( "FounderName" );
	/// <summary>ENT:GetPlayer() of base_gmodentity: `self:GetVar("Founder", NULL)`.</summary>
	public Entity? GetPlayer() => GetVar( "Founder", null ) as Entity;

	/// <summary>Entity:SetLocalPos(pos): the position relative to the parent.</summary>
	public void SetLocalPos( Vec3 p ) { if ( Backing != null ) Backing.SetLocalPos( p ); else localPos = p; }
	/// <summary>Entity:SetLocalAngles(ang): the angles relative to the parent.</summary>
	public void SetLocalAngles( Ang a ) { if ( Backing != null ) Backing.SetLocalAngles( a ); else localAng = a; }
	/// <summary>Entity:Input(name, activator, caller, value): runs the input on the entity (ENT:AcceptInput) and hands it to the engine layer like Fire does.</summary>
	public void Input( string name, Entity? activator, Entity? caller, object? value = null )
	{
		var p = value is double d ? Lua.Num( d ) : value?.ToString() ?? "";
		AcceptInput( name, p );
		World.RaiseFire( this, name, p, 0 );
	}
}
