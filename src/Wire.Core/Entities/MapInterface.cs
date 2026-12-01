using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Wire.Entities;

/// <summary>
/// info_wiremapinterface (point entity, map IO): gives other entities wire ports. Wire inputs fire Hammer outputs
/// (OnWireInputN / OnResetWireInputN), Hammer inputs (TriggerWireOutputN) drive wire outputs. The entities it wires get a
/// <see cref="WireMapSubEntity"/> that holds their ports.
/// Not carried over: running Lua through lua_run (WIRE_* globals), the E2 wirelink path (wirelink ports are reserved names),
/// duplicator / engine save support (see <see cref="WireMapInterfaceSaveState"/>).
/// </summary>
public class WireMapInterface : WireNode
{
	public override string ClassName => "info_wiremapinterface";
	public override string WireDebugName => "Wire Map Interface";

	public const int MaxPorts = 255;
	public const double MinThinkTime = 0.25;

	// ---- map-entity state ----
	public bool CreatedByMap;
	public int SpawnFlags;
	public bool Active;
	bool oldIsActive;

	public string WireEntName = "";
	bool wireEntNameUpdated;
	public double MinTriggerTime;

	/// <summary>One Hammer output connection: "target,input,param,delay,times".</summary>
	public sealed class HammerOutput { public string Entities = "", Input = "", Param = ""; public double Delay; public int Times = -1; }
	public readonly Dictionary<string, List<HammerOutput>> Outputs_ = new();

	// ---- ports ----
	public sealed class Debounce { public object? OldWireValue, OldHammerValue; public double NextTime; }
	public sealed class Port
	{
		public int PortId;
		public string? Name, Desc, Uid;
		public int? Type;
		public string TypeName = WireTypes.Normal;
		public object? ZeroWireValue;
		// inputs
		public string HammerOutputName = "", HammerResetOutputName = "";
		public Dictionary<WireMapSubEntity, bool> WiredState = new();
		public bool? WiredStateTotal;
		public bool WiredStateTotalChanged;
		public Debounce? Debounce;
		// outputs
		public object? BufferedWireValue;
		public bool ToggleState;
	}

	public sealed class PortRegister
	{
		public readonly Dictionary<int, Port> ByPortId = new();
		public readonly Dictionary<string, Port> ByName = new();
		public readonly Dictionary<string, Port> ByUid = new();
		public readonly List<Port> Sequence = new();
		public readonly List<string> Names = new(), Types = new();
		public readonly List<string?> Descs = new();

		public void Add( Port? port )
		{
			if ( port == null || port.PortId == 0 && port.Name == null ) return;
			var name = port.Name ?? "";
			if ( name == "" || port.Uid == null ) return;
			if ( ByUid.TryGetValue( port.Uid, out var old ) && old.Uid == port.Uid ) return;
			ByPortId[port.PortId] = port;
			ByName[name] = port;
			ByUid[port.Uid] = port;
			Sequence.Add( port );
			Names.Add( name );
			Types.Add( port.TypeName );
			Descs.Add( port.Desc ?? "" );
		}

		public bool HasPorts => Sequence.Count > 0;
	}

	readonly SortedDictionary<int, Port> inputTmp = new(), outputTmp = new();
	public PortRegister InputRegister = new(), OutputRegister = new();
	bool portsUpdated = true;

	// ---- wired entities ----
	sealed class Item { public IGameEntity Ent = null!; public WireMapSubEntity Sub = null!; public int Cid; }
	readonly Dictionary<int, Item> wireEnts = new();
	List<IGameEntity>? wireEntsSorted;
	int? wireEntsCount;
	int wireEntsHardLimit;
	bool wireEntsUpdated, wireEntsAdded, wireEntsRemoved;

	readonly Dictionary<string, (Port Input, object? Value, WireMapSubEntity Ent)> triggerBuffer = new();

	// last activator / caller and wire-side senders (for !activator, !caller, !input, !device, !owner)
	IGameEntity? lastActivator, lastCaller, lastWireInputEnt, lastWireDeviceEnt, lastWireDeviceEntOwner;

	// networking
	bool shouldNetwork;
	double nextNetworkTime;
	List<IGamePlayer>? networkRecipients;

	public override bool WantsThink => true;

	public WireMapInterface( WireWorld w, bool createdByMap = true, int spawnFlags = 0 ) : base( w )
	{
		CreatedByMap = createdByMap;
		SpawnFlags = spawnFlags;
		// Initialize
		Active = FlagStartActive;
		oldIsActive = IsActive;
		nextNetworkTime = World.CurTime + (1 + Random.Shared.NextDouble() * 2) * (MinThinkTime * 4);
		AttachToSaveStateEntity();
		NextThink( World.CurTime );
	}

	// ---- spawn flags ----
	public bool FlagProtectFromTools => CreatedByMap && (SpawnFlags & 1) == 1;
	public bool FlagProtectFromPhysgun => CreatedByMap && (SpawnFlags & 2) == 2;
	public bool FlagRemoveEntities => CreatedByMap && (SpawnFlags & 4) == 4;
	// 8 was used for running lua code and must stay unused
	public bool FlagStartActive => (SpawnFlags & 16) == 16;
	public bool FlagRenderWires => (SpawnFlags & 32) == 32;

	public bool IsActive => Active && (World.Game == null || World.Game.GetCvarNumber( "sv_wire_mapinterface", 1 ) != 0) && AllowCvar;
	/// <summary>sv_wire_mapinterface defaults to 1; hosts without the cvar leave it on.</summary>
	bool AllowCvar => true;

	public double GetMinTriggerTime()
	{
		var cv = World.Game?.GetCvarNumber( "sv_wire_mapinterface_min_trigger_time", 0.01 ) ?? 0.01;
		return Math.Min(Math.Max( Math.Max( MinTriggerTime, cv ), 0 ), 1);
	}

	public int GetMaxSubEntities()
		=> (int)Math.Clamp( Math.Truncate( World.Game?.GetCvarNumber( "sv_wire_mapinterface_max_sub_entities", 32 ) ?? 32 ), 1, 32 );

	public static bool IsLuaRunEntity( IGameEntity? e ) => e is { IsValid: true } && e.ClassName == "lua_run";

	// ---- warnings ----
	public readonly List<string> Warnings = new();

	string FormatEntityString( IGameEntity? e )
	{
		if ( e is { IsValid: true } ) return $"{e}[{e.GetName()}]";
		return "[NULL Entity]";
	}

	public void PrintWarning( string message )
	{
		if ( message == "" ) return;
		var self = GameEntity;
		Warnings.Add( $"Wire Map Interface: {FormatEntityString( self )}{message}" );
	}

	// ---- entity checks ----
	static readonly HashSet<string> ClassBlacklist = new() { "lua_run", "func_water", "func_water_analog", "info_wiremapinterface", "info_wiremapinterface_savestate", "func_illusionary" };
	static readonly Regex[] ClassBlacklistPatterns = { new( @"^item_[\w]+" ), new( @"^info_[\w]+" ), new( @"^trigger_[\w]+" ) };

	/// <summary>Registry of the entities some interface wired, by entity index (ent._WireMapInterfaceEnt).</summary>
	public static Dictionary<int, WireMapSubEntity> SubEntities( WireWorld w )
	{
		if ( !w.Globals.TryGetValue( "wire_mapinterface_subs", out var r ) ) w.Globals["wire_mapinterface_subs"] = r = new Dictionary<int, WireMapSubEntity>();
		return (Dictionary<int, WireMapSubEntity>)r;
	}

	WireMapSubEntity? SubOf( IGameEntity e )
		=> SubEntities( World ).TryGetValue( e.EntIndex, out var s ) && s.IsValid && ReferenceEquals( s.Target, e ) ? s : null;

	public bool IsWireableEntity( IGameEntity? ent )
	{
		if ( ent is not { IsValid: true } ) return false;
		var sub = SubOf( ent );
		if ( sub != null && !ReferenceEquals( sub.Interface, this ) ) return false; // one interface per entity
		if ( sub == null && ent.HasWirePorts() ) return false; // don't destroy wiremod entities
		if ( ent.GetPhysicsObject() == null ) return false;
		if ( ent.GetPhysicsObjectCount() != 1 ) return false;
		if ( ent.IsWorld() || ent.IsVehicle() || ent.IsNPC() || ent.IsPlayer() || ent.IsWeapon() || ent.IsConstraint() || ent.IsRagdoll() ) return false;
		var cls = ent.ClassName;
		if ( ClassBlacklist.Contains( cls ) ) return false;
		if ( ClassBlacklistPatterns.Any( p => p.IsMatch( cls ) ) ) return false;
		return true;
	}

	bool CheckEntLimit( int count, IGameEntity ent )
	{
		var max = GetMaxSubEntities();
		if ( count >= max )
		{
			PrintWarning( $": Warning, limit of {max} linked wire entities reached! Can not add: {FormatEntityString( ent )} " );
			return false;
		}
		return true;
	}

	public bool CheckPortIdLimit( double portId, bool warn )
	{
		if ( portId == 0 ) return false;
		if ( portId > MaxPorts || portId < 0 )
		{
			if ( warn ) PrintWarning( $": Warning, invaid portId given. Expected 0 < portId < {MaxPorts}, got {Lua.Num( portId )}!" );
			return false;
		}
		return true;
	}

	// ---- target lookup (Hammer targetnames) ----
	public List<IGameEntity>? GetEntitiesByTargetnameOrClass( string? nameOrClass )
	{
		nameOrClass ??= "";
		if ( nameOrClass == "" || nameOrClass == "!null" ) return null;
		if ( nameOrClass == "!player" )
		{
			var players = World.Game!.GetAllPlayers();
			return players.Count > 0 ? players.Cast<IGameEntity>().ToList() : null;
		}
		// the Lua's `nameOrClass[1] == "!"` index is nil on a string, so special names go on to the name search
		var byName = World.Game!.FindByName( nameOrClass );
		if ( byName.Count > 0 ) return byName.ToList();
		var byClass = World.Game.FindByClass( nameOrClass );
		if ( byClass.Count > 0 ) return byClass.ToList();
		return null;
	}

	public IGameEntity? GetFirstEntityByTargetnameOrClass( string? nameOrClass )
	{
		nameOrClass ??= "";
		if ( nameOrClass == "" || nameOrClass == "!null" ) return null;
		if ( nameOrClass == "!self" ) return GameEntity;
		// `local first = next(players)` is the table KEY (1), never an entity, so the player / name / class lookups end as nil
		if ( nameOrClass == "!player" ) return null;
		if ( nameOrClass == "!caller" ) return lastCaller is { IsValid: true } ? lastCaller : null;
		if ( nameOrClass == "!activator" ) return lastActivator is { IsValid: true } ? lastActivator : null;
		if ( nameOrClass == "!input" ) return lastWireInputEnt is { IsValid: true } ? lastWireInputEnt : null;
		if ( nameOrClass == "!device" ) return lastWireDeviceEnt is { IsValid: true } ? lastWireDeviceEnt : null;
		if ( nameOrClass == "!owner" ) return lastWireDeviceEntOwner is { IsValid: true } ? lastWireDeviceEntOwner : null;
		return null;
	}

	// ---- type conversion (convert.lua) ----

	public static string WireTypeName( int? typeId ) => typeId switch
	{
		1 => WireTypes.Normal, 2 => WireTypes.String, 3 => WireTypes.Vector2, 4 => WireTypes.Vector, 5 => WireTypes.Vector4,
		6 => WireTypes.Angle, 7 => WireTypes.Entity, 8 => WireTypes.Array, _ => WireTypes.Normal,
	};

	static bool IsToggle( int? typeId ) => typeId == 1;

	/// <summary>string.format("%.20g", n).</summary>
	public static string FormatG20( double v )
	{
		if ( double.IsNaN( v ) ) return v < 0 ? "-nan" : "nan"; // the sign of nan is not observable here
		if ( double.IsPositiveInfinity( v ) ) return "inf";
		if ( double.IsNegativeInfinity( v ) ) return "-inf";
		if ( v == 0 ) return 1 / v < 0 ? "-0" : "0";
		const int P = 20;
		var e = v.ToString( "E" + (P - 1), CultureInfo.InvariantCulture ); // d.ddd...E+XXX
		var idx = e.IndexOf( 'E' );
		var exp = int.Parse( e[(idx + 1)..], CultureInfo.InvariantCulture );
		string r;
		if ( exp < -4 || exp >= P )
		{
			var mant = e[..idx];
			if ( mant.Contains( '.' ) ) mant = mant.TrimEnd( '0' ).TrimEnd( '.' );
			r = mant + "e" + (exp < 0 ? "-" : "+") + Math.Abs( exp ).ToString( "00", CultureInfo.InvariantCulture );
		}
		else
		{
			r = v.ToString( "F" + Math.Max( P - 1 - exp, 0 ), CultureInfo.InvariantCulture );
			if ( r.Contains( '.' ) ) r = r.TrimEnd( '0' ).TrimEnd( '.' );
		}
		return r;
	}

	static double Tn( string[] parts, int i ) => i < parts.Length ? (Lua.ToNumber( parts[i] ) ?? 0) : 0;
	static string[] Explode( string? s ) => (s ?? "").Split( ' ' );

	/// <summary>Per type "toHammer": the string for the Hammer output, or a bool for the toggle type.</summary>
	object ToHammer( int? typeId, object? wireValue )
	{
		switch ( typeId ?? 0 )
		{
			case 1: return wireValue is double d1 ? d1 != 0 : wireValue != null && !(wireValue is bool b && !b);
			case 2: return wireValue as string ?? "";
			case 3: { var a = wireValue as double[] ?? new double[] { 0, 0 }; return FormatG20( a.Length > 0 ? a[0] : 0 ) + " " + FormatG20( a.Length > 1 ? a[1] : 0 ); }
			case 4: { var v = wireValue is Vec3 vv ? vv : Vec3.Zero; return FormatG20( v.X ) + " " + FormatG20( v.Y ) + " " + FormatG20( v.Z ); }
			case 5: { var a = wireValue as double[] ?? new double[4]; return string.Join( " ", Enumerable.Range( 0, 4 ).Select( i => FormatG20( i < a.Length ? a[i] : 0 ) ) ); }
			case 6: { var a = wireValue is Ang aa ? aa : Ang.Zero; return FormatG20( a.P ) + " " + FormatG20( a.Y ) + " " + FormatG20( a.R ); }
			case 7: return wireValue is WireEntityRef { Target: IGameEntity { IsValid: true } e } ? Lua.Num( e.EntIndex ) : "0";
			case 8: return string.Join( " ", ((wireValue as List<object>) ?? new()).Select( o => o is double d ? Lua.Num( d ) : o?.ToString() ?? "" ) );
			default: return FormatG20( wireValue is double d0 ? d0 : 0 );
		}
	}

	/// <summary>Per type "toWire": the wire value for a Hammer value.</summary>
	object ToWire( int? typeId, object? hammerValue )
	{
		var hv = hammerValue switch { null => "", string s => s, bool b => b ? "true" : "false", double d => Lua.Num( d ), _ => hammerValue.ToString() ?? "" };
		switch ( typeId ?? 0 )
		{
			case 1: return !(hammerValue == null || hammerValue is bool bb && !bb || hammerValue is string ss && ss == "false" ) ? 1.0 : 0.0;
			case 2: return hv;
			case 3: { var p = Explode( hv ); return new double[] { Tn( p, 0 ), Tn( p, 1 ) }; }
			case 4: { var p = Explode( hv ); return new Vec3( Tn( p, 0 ), Tn( p, 1 ), Tn( p, 2 ) ); }
			case 5: { var p = Explode( hv ); return new double[] { Tn( p, 0 ), Tn( p, 1 ), Tn( p, 2 ), Tn( p, 3 ) }; }
			case 6: { var p = Explode( hv ); return new Ang( Tn( p, 0 ), Tn( p, 1 ), Tn( p, 2 ) ); }
			case 7:
			{
				var id = hammerValue is double dd ? dd : Lua.ToNumber( hv );
				if ( id != null )
				{
					if ( id == 0 ) return WireEntityRef.Of( GameWorldEntity.Instance );
					var ge = World.Game!.GetEntity( (int)id.Value );
					return ge != null ? WireEntityRef.Of( ge ) : WireEntityRef.Null;
				}
				var found = GetFirstEntityByTargetnameOrClass( hv );
				return found != null ? WireEntityRef.Of( found ) : WireEntityRef.Null;
			}
			case 8: return Explode( hv ).Select( x => (object)x ).ToList();
			default: return Lua.ToNumber( hv ) ?? 0;
		}
	}

	bool IsEqualWireValue( int? typeId, object? a, object? b )
	{
		switch ( typeId ?? 0 )
		{
			case 0:
			{
				var na = a is double da ? da : a is string sa ? Lua.ToNumber( sa ) : null;
				var nb = b is double db ? db : b is string sb ? Lua.ToNumber( sb ) : null;
				return na != null && nb != null && na == nb;
			}
			case 3: case 5:
			{
				if ( ReferenceEquals( a, b ) ) return true;
				if ( a is not double[] x || b is not double[] y || x.Length != y.Length ) return false;
				return x.SequenceEqual( y );
			}
			case 8:
			{
				if ( ReferenceEquals( a, b ) ) return true;
				if ( a is not List<object> x || b is not List<object> y || x.Count != y.Count ) return false;
				for ( var i = 0; i < x.Count; i++ ) if ( !Equals( x[i], y[i] ) ) return false;
				return true;
			}
			case 7:
				return a is WireEntityRef { IsValid: true } ea && b is WireEntityRef { IsValid: true } eb && ea.Equals( eb );
			default: return Equals( a, b );
		}
	}

	// ---- KeyValue / AcceptInput ----

	static readonly Regex OnWireInputRe = new( @"onwireinput(\d+)" ), OnResetRe = new( @"onresetwireinput(\d+)" );
	static readonly Regex InputRe = new( @"input(\d+)_(\w+)" ), OutputRe = new( @"output(\d+)_(\w+)" );
	static readonly Regex TriggerOutRe = new( @"triggerwireoutput(\d+)" );

	public void KeyValue( string? key, string? value )
	{
		key = (key ?? "").ToLowerInvariant();
		value ??= "";
		if ( key == "" ) return;
		if ( StoreHammerOutputs( key, value ) ) return;
		if ( key == "wire_entity_name" )
		{
			var old = WireEntName;
			WireEntName = value;
			wireEntNameUpdated = old != value;
			return;
		}
		if ( key == "min_trigger_time" )
		{
			MinTriggerTime = Math.Max( Lua.ToNumber( value ) ?? 0, 0 );
			return;
		}
		RegisterWireIO( key, value );
	}

	public bool AcceptInput( string? name, IGameEntity? activator, IGameEntity? caller, string? data )
	{
		lastActivator = activator;
		lastCaller = caller;
		name = (name ?? "").ToLowerInvariant();
		if ( name == "" ) return false;
		if ( name == "activate" ) { Active = true; return true; }
		if ( name == "deactivate" ) { Active = false; return true; }
		if ( name == "toggle" ) { Active = !Active; return true; }
		return TriggerHammerInput( name, data );
	}

	// ---- Hammer outputs (modified base-entity output code) ----

	bool StoreHammerOutputs( string key, string value )
	{
		var m = OnWireInputRe.Match( key );
		if ( m.Success && CheckPortIdLimit( double.Parse( m.Groups[1].Value ), true ) ) { StoreOutput( key, value ); return true; }
		m = OnResetRe.Match( key );
		if ( m.Success && CheckPortIdLimit( double.Parse( m.Groups[1].Value ), true ) ) { StoreOutput( key, value ); return true; }
		if ( key is "onwireentscreated" or "onwireentsremoved" or "onwireentsready" or "onwireentsstartchanging" ) { StoreOutput( key, value ); return true; }
		return false;
	}

	/// <summary>Entity:StoreOutput(name, "target,input,param,delay,times").</summary>
	public void StoreOutput( string name, string value )
	{
		var p = value.Split( ',' );
		var o = new HammerOutput
		{
			Entities = p.Length > 0 ? p[0] : "",
			Input = p.Length > 1 ? p[1] : "",
			Param = p.Length > 2 ? p[2] : "",
			Delay = p.Length > 3 ? Lua.ToNumber( p[3] ) ?? 0 : 0,
			Times = p.Length > 4 ? (int)(Lua.ToNumber( p[4] ) ?? -1) : -1,
		};
		var lower = name.ToLowerInvariant();
		if ( !Outputs_.TryGetValue( lower, out var list ) ) Outputs_[lower] = list = new();
		list.Add( o );
	}

	bool ProtectAgainstDangerousIO( IGameEntity target, string outputName, HammerOutput output )
	{
		if ( !outputName.ToLowerInvariant().StartsWith( "onwireinput" ) ) return true;
		var input = output.Input.ToLowerInvariant();
		if ( output.Param != "" ) return true; // set by the mapper in Hammer, no direct user input
		if ( input == "addoutput" )
		{
			PrintWarning( $", Hammer output '{outputName}' -> Hammer input '{FormatEntityString( target )}@{output.Input}': Dangerous operation!\n  Do not trigger AddOutput with user input.\n  Change this trigger or use the override parameter instead.\n  This trigger has been blocked and removed." );
			return false;
		}
		if ( IsLuaRunEntity( target ) && input == "runpassedcode" )
		{
			PrintWarning( $", Hammer output '{outputName}' -> Hammer input '{FormatEntityString( target )}@{output.Input}': Dangerous operation!\n  Do not run Lua code with user input!\n  This would allow players to take over the Server.\n  Use the override parameter or trigger RunCode instead.\n  This trigger has been blocked and removed." );
			return false;
		}
		return true;
	}

	bool FireSingleOutput( string outputName, HammerOutput output, IGameEntity? activator, string? data )
	{
		if ( output.Times == 0 ) return false;
		List<IGameEntity>? targets = output.Entities == "!activator" ? (activator != null ? new List<IGameEntity> { activator } : null) : GetEntitiesByTargetnameOrClass( output.Entities );
		var param = output.Param;
		if ( param == "" ) param = data ?? "";
		var remove = false;
		if ( targets != null )
			foreach ( var ent in targets )
			{
				if ( ProtectAgainstDangerousIO( ent, outputName, output ) ) ent.FireInput( output.Input, param, output.Delay, activator, GameEntity );
				else remove = true;
			}
		if ( output.Times > 0 ) output.Times--;
		if ( remove ) return false;
		return output.Times != 0;
	}

	/// <summary>ENT:TriggerOutput(name, activator, data).</summary>
	public void TriggerOutput( string outputName, IGameEntity? activator, string? data = null )
	{
		if ( !Outputs_.TryGetValue( outputName.ToLowerInvariant(), out var list ) ) return;
		for ( var i = list.Count - 1; i >= 0; i-- )
			if ( i < list.Count && !FireSingleOutput( outputName, list[i], activator, data ) ) list.RemoveAt( i );
	}

	bool TriggerHammerOutputSafe( string name, IGameEntity? activator, object? hammerValue = null )
	{
		if ( activator is not { IsValid: true } ) return false;
		string? data = hammerValue switch { null => null, bool b => b ? "true" : "false", string s => s, _ => hammerValue.ToString() };
		TriggerOutput( name, activator, data );
		return true;
	}

	// ---- port registration (io.lua) ----

	public string GetPortUid( Port port )
	{
		if ( (port.Name ?? "") == "" || port.PortId == 0 || port.Type == null ) return null!;
		var txt = $"WMI_{GameEntity?.GetCreationID() ?? EntIndex}_{port.Name}_{port.PortId}_{port.Type}";
		return Convert.ToHexString( SHA1.HashData( Encoding.UTF8.GetBytes( txt ) ) ).ToLowerInvariant();
	}

	static readonly HashSet<string> BlacklistedPortNames = new() { "wirelink", "link", "entity" };

	void SetDefaultType( Port p ) { p.Type = 0; p.TypeName = WireTypeName( 0 ); p.ZeroWireValue = WireTypes.GetDefault( p.TypeName ); }

	bool RegisterWireInputs( string key, string value )
	{
		var m = InputRe.Match( key );
		if ( !m.Success ) return false;
		var portId = double.Parse( m.Groups[1].Value, CultureInfo.InvariantCulture );
		var name = m.Groups[2].Value;
		if ( !CheckPortIdLimit( portId, true ) ) return false;
		if ( name == "" ) return false;
		var id = (int)portId;
		if ( !inputTmp.TryGetValue( id, out var data ) ) inputTmp[id] = data = new Port();
		var warnLua = false;
		if ( name == "lua" ) { if ( value != "" ) warnLua = true; }
		else if ( name == "type" )
		{
			data.Type = (int)(Lua.ToNumber( value ) ?? 0);
			data.TypeName = WireTypeName( data.Type );
			data.ZeroWireValue = WireTypes.GetDefault( data.TypeName );
		}
		else if ( name == "desc" ) data.Desc = value;
		else if ( name == "name" )
		{
			if ( value != "" )
			{
				if ( !BlacklistedPortNames.Contains( value ) )
				{
					data.Name = value;
					data.PortId = id;
					data.HammerOutputName = "OnWireInput" + id;
					data.HammerResetOutputName = "OnResetWireInput" + id;
					if ( data.Type == null ) SetDefaultType( data );
				}
				else
				{
					inputTmp[id] = data = new Port();
					PrintWarning( $": Can not add input '{value}', as the name is reserved." );
				}
			}
			else inputTmp[id] = data = new Port();
		}
		if ( data.Name != null )
		{
			if ( warnLua ) PrintWarning( $", input '{data.Name} [{data.TypeName}]': Running Lua code is no longer supported! Trigger an lua_run entity instead." );
			data.Uid = GetPortUid( data );
			portsUpdated = true;
		}
		return true;
	}

	bool RegisterWireOutputs( string key, string value )
	{
		var m = OutputRe.Match( key );
		if ( !m.Success ) return false;
		var portId = double.Parse( m.Groups[1].Value, CultureInfo.InvariantCulture );
		var name = m.Groups[2].Value;
		if ( !CheckPortIdLimit( portId, true ) ) return false;
		if ( name == "" ) return false;
		var id = (int)portId;
		if ( !outputTmp.TryGetValue( id, out var data ) ) outputTmp[id] = data = new Port();
		if ( name == "type" )
		{
			data.Type = Lua.ToNumber( value ) is { } t ? (int)t : null;
			data.TypeName = WireTypeName( data.Type );
			data.ZeroWireValue = WireTypes.GetDefault( data.TypeName );
		}
		else if ( name == "desc" ) data.Desc = value;
		else if ( name == "name" )
		{
			if ( value != "" )
			{
				if ( !BlacklistedPortNames.Contains( value ) )
				{
					data.Name = value;
					data.PortId = id;
					if ( data.Type == null ) SetDefaultType( data );
				}
				else
				{
					outputTmp[id] = data = new Port();
					PrintWarning( $": Can not add output '{value}', as the name is reserved." );
				}
			}
			else outputTmp[id] = data = new Port();
		}
		if ( data.Name != null )
		{
			data.Uid = GetPortUid( data );
			portsUpdated = true;
		}
		return true;
	}

	public bool RegisterWireIO( string key, string value ) => RegisterWireInputs( key, value ) || RegisterWireOutputs( key, value );

	void HandlePortsUpdated()
	{
		if ( !portsUpdated ) return;
		wireEntNameUpdated = true;
		UpdatePorts();
		portsUpdated = false;
	}

	static PortRegister Sanitized( IEnumerable<Port> tmp )
	{
		var reg = new PortRegister();
		foreach ( var p in tmp ) reg.Add( p );
		return reg;
	}

	void UpdatePorts()
	{
		InputRegister = Sanitized( inputTmp.Values );
		OutputRegister = Sanitized( outputTmp.Values );
		foreach ( var e in GetWiredEntities().ToArray() )
			if ( SubOf( e ) is { } sub ) sub.AddPorts( InputRegister, OutputRegister );
	}

	// ---- wire input / output (io.lua) ----

	/// <summary>ENT:TriggerWireInput(name, value, wired, wireEnt), called by the port holder when a wire input changes.</summary>
	public void TriggerWireInput( string wireInputName, object? wireValue, bool wired, WireMapSubEntity wireEnt )
	{
		if ( !wireEnt.IsValid ) return;
		if ( !InputRegister.ByName.TryGetValue( wireInputName, out var inputData ) ) return;
		if ( !CheckPortIdLimit( inputData.PortId, false ) ) return;
		var uid = inputData.Uid!;

		var oldWired = inputData.WiredState.GetValueOrDefault( wireEnt );
		inputData.WiredStateTotalChanged = false;
		if ( oldWired != wired )
		{
			inputData.WiredStateTotal = null;
			inputData.WiredStateTotalChanged = true;
			if ( wired ) inputData.WiredState[wireEnt] = true; else inputData.WiredState.Remove( wireEnt );
		}
		if ( inputData.WiredStateTotal == null )
		{
			var total = false;
			foreach ( var (ent, st) in inputData.WiredState.ToArray() )
			{
				var s = st;
				if ( !ent.IsValid ) { s = false; inputData.WiredState.Remove( ent ); }
				if ( s ) total = true;
			}
			inputData.WiredStateTotal = total;
		}
		var changed = inputData.WiredStateTotalChanged;

		if ( !IsActive )
		{
			// keep the last given trigger while off, to apply it once turned on
			triggerBuffer[uid] = (inputData, wireValue, wireEnt);
			return;
		}

		var debounce = inputData.Debounce ??= new Debounce();
		if ( !changed )
		{
			if ( debounce.OldWireValue != null && IsEqualWireValue( inputData.Type, debounce.OldWireValue, wireValue ) ) return;
			if ( debounce.NextTime > World.CurTime )
			{
				triggerBuffer[uid] = (inputData, wireValue, wireEnt);
				return;
			}
		}
		triggerBuffer.Remove( uid );
		TriggerHammerOutputFromWire( inputData, wireValue, wireEnt );
	}

	/// <summary>ENT:TriggerWireOutput(portId, hammerValue): a Hammer TriggerWireOutputN input.</summary>
	public void TriggerWireOutput( double portId, object? hammerValue )
	{
		if ( !CheckPortIdLimit( portId, false ) ) return;
		if ( !OutputRegister.ByPortId.TryGetValue( (int)portId, out var outputData ) ) return;
		var type = outputData.Type;
		var toggle = IsToggle( type );
		if ( toggle )
		{
			outputData.ToggleState = !outputData.ToggleState;
			hammerValue = outputData.ToggleState;
		}
		var debounce = outputData.Debounce ??= new Debounce();
		if ( debounce.OldHammerValue != null && Equals( hammerValue, debounce.OldHammerValue ) ) return;
		var wireValue = ToWire( type, hammerValue );
		outputData.BufferedWireValue = wireValue;
		if ( !IsActive ) return;
		if ( debounce.OldWireValue != null && IsEqualWireValue( type, debounce.OldWireValue, wireValue ) ) return;
		TriggerWireOutputAll( outputData, wireValue );
		debounce.OldHammerValue = hammerValue;
		debounce.OldWireValue = wireValue;
	}

	void TriggerWireOutputSingle( WireMapSubEntity wireEnt, Port? outputData, object? wireValue )
	{
		if ( outputData == null || wireValue == null ) return;
		TriggerWireOutputSafe( wireEnt, outputData.Name!, wireValue );
	}

	void TriggerWireOutputAll( Port? outputData, object? wireValue )
	{
		if ( outputData == null || wireValue == null ) return;
		foreach ( var e in GetWiredEntities().ToArray() )
			if ( SubOf( e ) is { } sub ) TriggerWireOutputSafe( sub, outputData.Name!, wireValue );
	}

	void TriggerWireOutputSafe( WireMapSubEntity ent, string name, object value )
	{
		if ( !ent.IsValid ) return;
		try { WireLib.TriggerOutput( ent, name, value ); }
		catch ( Exception ex ) { PrintWarning( $": Lua error at Wire output '{name}':\n{ex.Message}" ); }
	}

	void ApplyWireOutputBufferSingle( WireMapSubEntity ent )
	{
		foreach ( var o in OutputRegister.Sequence ) TriggerWireOutputSingle( ent, o, o.BufferedWireValue );
	}

	void ApplyWireOutputBufferAll()
	{
		foreach ( var o in OutputRegister.Sequence ) TriggerWireOutputAll( o, o.BufferedWireValue );
	}

	bool TriggerHammerInput( string name, string? data )
	{
		var m = TriggerOutRe.Match( name );
		if ( m.Success )
		{
			var portId = double.Parse( m.Groups[1].Value, CultureInfo.InvariantCulture );
			if ( CheckPortIdLimit( portId, false ) ) { TriggerWireOutput( portId, data ); return true; }
		}
		var caller = lastCaller;
		switch ( name )
		{
			case "addentity": AddSingleEntity( caller ); return true;
			case "removeentity": RemoveSingleEntity( caller ); return true;
			case "addentities": AddEntitiesByName( data ); return true;
			case "removeentities": RemoveEntitiesByName( data ); return true;
			case "removeallentities": RemoveAllEntities(); return true;
		}
		return false;
	}

	void TriggerHammerOutputFromWire( Port inputData, object? wireValue, WireMapSubEntity wireEnt )
	{
		var changeConn = inputData.WiredStateTotalChanged;
		var wired = inputData.WiredStateTotal ?? false;
		var outName = inputData.HammerOutputName;
		var resetName = inputData.HammerResetOutputName;
		var activator = wireEnt.Target;

		var deviceNode = wireEnt.GetInputDevice( null );
		var device = deviceNode != null ? World.Game!.EntityOf( deviceNode ) : null;
		var owner = device != null ? (deviceNode!.GetPlayer() ?? deviceNode.Owner as IGamePlayer) : null;
		lastWireInputEnt = activator;
		lastWireDeviceEnt = device;
		lastWireDeviceEntOwner = owner;

		var type = inputData.Type;
		var toggle = IsToggle( type );
		if ( toggle ) wireValue = wireValue is double d && d != 0 || wireValue is bool b && b ? 1.0 : 0.0; // tobool(v) and 1 or 0 (0 is true in Lua, see below)
		if ( toggle && wireValue is double dd ) wireValue = dd; // keeps the 0/1 form
		var hammerValue = ToHammer( type, wireValue );

		var debounce = inputData.Debounce ??= new Debounce();
		if ( !changeConn )
		{
			if ( debounce.OldHammerValue != null && Equals( hammerValue, debounce.OldHammerValue ) ) return;
		}

		if ( !wired )
		{
			if ( changeConn )
			{
				if ( !toggle ) TriggerHammerOutputSafe( outName, activator, hammerValue );
				TriggerHammerOutputSafe( resetName, activator );
			}
		}
		else
		{
			if ( toggle )
			{
				if ( hammerValue is true ) TriggerHammerOutputSafe( outName, activator );
			}
			else TriggerHammerOutputSafe( outName, activator, hammerValue );
		}

		triggerBuffer.Remove( inputData.Uid! );
		debounce.OldWireValue = wireValue;
		debounce.OldHammerValue = hammerValue;
		debounce.NextTime = World.CurTime + GetMinTriggerTime();
		inputData.WiredStateTotalChanged = false;
	}

	// ---- entity control (entitycontrol.lua) ----

	void HandleWireEntsUpdated()
	{
		if ( !wireEntsUpdated ) return;
		var ready = false;
		if ( wireEntsRemoved )
		{
			TriggerHammerOutputSafe( "OnWireEntsRemoved", GameEntity );
			wireEntsRemoved = false;
			ready = true;
		}
		if ( wireEntsAdded )
		{
			if ( GetWiredEntityCount() > 0 )
			{
				TriggerHammerOutputSafe( "OnWireEntsCreated", GameEntity );
				ready = true;
			}
			wireEntsAdded = false;
		}
		if ( ready ) TriggerHammerOutputSafe( "OnWireEntsReady", GameEntity );
		nextNetworkTime = Math.Max( nextNetworkTime, World.CurTime + MinThinkTime * 2 );
		wireEntsUpdated = false;
	}

	void HandleWireEntNameUpdated()
	{
		if ( !wireEntNameUpdated ) return;
		AddEntitiesByName( WireEntName );
		wireEntNameUpdated = false;
	}

	public void AddEntitiesByName( string? name ) => AddEntitiesByTable( GetEntitiesByTargetnameOrClass( name ) );

	public void AddEntitiesByTable( IEnumerable<IGameEntity>? ents )
	{
		if ( ents == null ) return;
		var seen = new HashSet<IGameEntity>();
		foreach ( var e in ents.ToArray() ) if ( e is { IsValid: true } && seen.Add( e ) ) AddSingleEntity( e );
	}

	public WireMapSubEntity? AddSingleEntity( IGameEntity? ent )
	{
		if ( !IsWireableEntity( ent ) ) return null;
		if ( wireEntsHardLimit >= GetMaxSubEntities() * 3 ) return null;
		var id = ent!.EntIndex;
		wireEnts.TryGetValue( id, out var item );
		var old = item?.Ent;
		var isInList = old is { IsValid: true } && ReferenceEquals( old, ent );
		var sub = SubOf( ent );
		if ( isInList && sub is { HasPorts: true } ) return null;

		if ( !isInList && !wireEntsUpdated ) TriggerHammerOutputSafe( "OnWireEntsStartChanging", GameEntity );
		if ( !isInList || sub == null ) sub = OverrideEnt( ent );
		if ( sub == null ) return null;
		sub.AddPorts( InputRegister, OutputRegister );

		wireEnts[id] = new Item { Ent = ent, Sub = sub, Cid = ent.GetCreationID() };
		if ( !isInList )
		{
			wireEntsHardLimit++;
			wireEntsUpdated = true;
			wireEntsAdded = true;
			RequestNetworkEntities();
			wireEntsSorted = null;
			wireEntsCount = null;
		}
		ApplyWireOutputBufferSingle( sub );
		NextThink( World.CurTime + MinThinkTime );
		return sub;
	}

	WireMapSubEntity? OverrideEnt( IGameEntity ent )
	{
		if ( ent is not { IsValid: true } ) return null;
		var sub = SubOf( ent );
		if ( sub == null )
		{
			sub = new WireMapSubEntity( World, ent, this );
			SubEntities( World )[ent.EntIndex] = sub;
		}
		if ( !ReferenceEquals( sub.Interface, this ) ) sub.SetInterface( this );
		return sub;
	}

	public void RemoveAllEntities()
	{
		foreach ( var (id, item) in wireEnts.ToArray() )
		{
			RemoveSingleEntity( item.Ent );
			wireEnts.Remove( id );
		}
		wireEntsSorted = null;
		wireEntsCount = null;
		wireEntsHardLimit = 0;
	}

	public void RemoveEntitiesByName( string? name ) => RemoveEntitiesByTable( GetEntitiesByTargetnameOrClass( name ) );

	public void RemoveEntitiesByTable( IEnumerable<IGameEntity>? ents )
	{
		if ( ents == null ) return;
		var seen = new HashSet<IGameEntity>();
		foreach ( var e in ents.ToArray() ) if ( e is { IsValid: true } && seen.Add( e ) ) RemoveSingleEntity( e );
	}

	public void RemoveSingleEntity( IGameEntity? ent )
	{
		if ( ent is not { IsValid: true } ) return;
		var sub = SubOf( ent );
		if ( sub == null || !ReferenceEquals( sub.Interface, this ) ) return;
		if ( !wireEnts.ContainsKey( ent.EntIndex ) ) return;
		sub.RemoveOverrides( this );
		wireEnts.Remove( ent.EntIndex );
		wireEntsSorted = null;
		wireEntsCount = null;
	}

	internal void UnregisterWireEntityInternal( WireMapSubEntity sub )
	{
		var ent = sub.Target;
		if ( !wireEnts.ContainsKey( ent.EntIndex ) ) return;
		if ( !wireEntsUpdated ) TriggerHammerOutputSafe( "OnWireEntsStartChanging", GameEntity );
		wireEnts.Remove( ent.EntIndex );
		wireEntsHardLimit = Math.Max( wireEntsHardLimit - 1, 0 );
		wireEntsUpdated = true;
		wireEntsRemoved = true;
		RequestNetworkEntities();
		wireEntsSorted = null;
		wireEntsCount = null;
		NextThink( World.CurTime + MinThinkTime );
	}

	void SanitizeAndSortWiredEntities()
	{
		if ( wireEnts.Count == 0 )
		{
			wireEntsSorted = new();
			wireEntsCount = 0;
			wireEntsHardLimit = 0;
			return;
		}
		foreach ( var (id, item) in wireEnts.ToArray() )
		{
			var ent = item.Ent;
			if ( !IsWireableEntity( ent ) || !item.Sub.IsValid )
			{
				if ( ent.IsValid && item.Sub.IsValid ) item.Sub.RemoveOverrides( this );
				wireEnts.Remove( id );
			}
		}
		var count = 0;
		var sorted = new List<IGameEntity>();
		foreach ( var (_, item) in Wire.Gmod.table.SortedPairsByMemberValue( wireEnts.ToArray(), i => i.Cid, false ) ) // for id, item in SortedPairsByMemberValue(wireEnts, "cid", false) do
		{
			if ( CheckEntLimit( count, item.Ent ) ) { count++; sorted.Add( item.Ent ); }
			else
			{
				// remove the newest wire entities first when the limit is exhausted
				item.Sub.RemoveOverrides( this );
				wireEnts.Remove( item.Ent.EntIndex );
			}
		}
		wireEntsSorted = sorted;
		wireEntsCount = count;
		wireEntsHardLimit = 0;
	}

	public List<IGameEntity> GetWiredEntities()
	{
		if ( wireEntsSorted == null ) SanitizeAndSortWiredEntities();
		return wireEntsSorted!;
	}

	public int GetWiredEntityCount()
	{
		if ( wireEntsCount == null ) SanitizeAndSortWiredEntities();
		return wireEntsCount!.Value;
	}

	public void SetWiredEntities( IEnumerable<IGameEntity>? ents )
	{
		if ( ents == null ) return;
		RemoveAllEntities();
		AddEntitiesByTable( ents );
	}

	// ---- networking (networking.lua) ----

	public void RequestNetworkEntities( IGamePlayer? ply = null, double? networkAtTime = null )
	{
		shouldNetwork = true;
		if ( networkAtTime != null ) nextNetworkTime = networkAtTime.Value;
		if ( ply is not { IsValid: true } )
		{
			networkRecipients = World.Game!.GetAllPlayers().Where( p => !p.IsBot() ).ToList();
			return;
		}
		(networkRecipients ??= new()).Add( ply );
	}

	void HandleShouldNetworkEntities()
	{
		if ( !shouldNetwork ) return;
		var now = World.CurTime;
		if ( nextNetworkTime > now ) return; // debounced
		NetworkWireEntities();
		AttachToSaveStateEntity();
		shouldNetwork = false;
		nextNetworkTime = now + MinThinkTime * 4;
	}

	void NetworkWireEntities()
	{
		var recipients = networkRecipients;
		if ( recipients == null || recipients.Count <= 0 ) return;
		var args = new List<object?> { (double)EntIndex, FlagProtectFromTools, FlagProtectFromPhysgun, FlagRenderWires, (double)GetWiredEntityCount() };
		foreach ( var e in GetWiredEntities() ) args.Add( (double)e.EntIndex );
		foreach ( var p in recipients ) p.WireNet( "WireMapInterfaceEntities", args.ToArray() );
		networkRecipients = null;
	}

	// ---- save state helper ----

	void AttachToSaveStateEntity()
	{
		if ( WireMapInterfaceSaveState.Of( World ) is { } ss ) ss.AddInterface( this );
	}

	// ---- think / remove ----

	public override bool Think()
	{
		var active = IsActive;
		if ( active != oldIsActive )
		{
			if ( active ) ApplyWireOutputBufferAll();
			oldIsActive = active;
		}
		if ( active )
		{
			var now = World.CurTime;
			foreach ( var (uid, st) in triggerBuffer.ToArray() )
			{
				if ( InputRegister.ByUid.ContainsKey( uid ) )
				{
					var debounce = st.Input.Debounce ??= new Debounce();
					if ( debounce.NextTime <= now )
					{
						TriggerHammerOutputFromWire( st.Input, st.Value, st.Ent );
						triggerBuffer.Remove( uid );
					}
				}
				else triggerBuffer.Remove( uid );
			}
		}
		HandleWireEntsUpdated();
		HandleShouldNetworkEntities();
		HandlePortsUpdated();
		HandleWireEntNameUpdated();
		NextThink( World.CurTime + MinThinkTime );
		return true;
	}

	protected override void OnRemove()
	{
		var ents = GetWiredEntities().ToArray();
		if ( FlagRemoveEntities )
		{
			foreach ( var e in ents )
				if ( e.IsValid && e.CreatedByMap() ) e.Remove();
		}
		else RemoveAllEntities();
		wireEntsSorted = new();
		base.OnRemove();
	}
}

/// <summary>
/// The wire port holder of an entity an interface wired (what the Lua turns the entity itself into by overriding its methods).
/// Its wire inputs report to the interface; the interface drives its outputs.
/// </summary>
public class WireMapSubEntity : WireNode
{
	public override string ClassName => Target.ClassName;
	public override string WireDebugName => $"Wire Map Interface [{Target.ClassName}]";

	public IGameEntity Target { get; }
	public WireMapInterface? Interface { get; private set; }
	public bool HasPorts;
	/// <summary>Protected from non-wire tools / the physgun (only for map-made entities of an interface with the flags set); the host enforces them.</summary>
	public bool ProtectedFromTools, ProtectedFromPhysgun;
	/// <summary>The last value each input was given directly (_WMI_GetDirectLinkedInputValue).</summary>
	public readonly Dictionary<string, object> RealValueBuffer = new();

	internal WireMapSubEntity( WireWorld w, IGameEntity target, WireMapInterface iface ) : base( w )
	{
		Target = target;
		w.Game?.AttachWireNode( this, target );
		SetInterface( iface );
	}

	public void SetInterface( WireMapInterface iface )
	{
		var map = Target.CreatedByMap();
		ProtectedFromTools = iface.FlagProtectFromTools && map;
		ProtectedFromPhysgun = iface.FlagProtectFromPhysgun && map;
		Interface = iface;
	}

	/// <summary>_WMI_AddPorts: creates or adjusts the ports from the interface's registers.</summary>
	public void AddPorts( WireMapInterface.PortRegister inputs, WireMapInterface.PortRegister outputs )
	{
		if ( Interface is not { IsValid: true } ) return;
		if ( inputs.HasPorts )
		{
			if ( Inputs == null ) WireLib.CreateInputs( this, inputs.Names, inputs.Types, inputs.Descs );
			else WireLib.AdjustInputs( this, inputs.Names, inputs.Types, inputs.Descs );
			HasPorts = true;
		}
		if ( outputs.HasPorts )
		{
			if ( Outputs == null ) WireLib.CreateOutputs( this, outputs.Names, outputs.Types, outputs.Descs );
			else WireLib.AdjustOutputs( this, outputs.Names, outputs.Types, outputs.Descs );
			HasPorts = true;
		}
	}

	/// <summary>_WMI_GetInputDevice(name): the wire entity connected to the input (null name: any connected wirelink source, else the last direct input).</summary>
	public WireNode? GetInputDevice( string? name )
	{
		if ( name == null ) return lastDirectInputDevice is { IsValid: true } ? lastDirectInputDevice : null;
		if ( name == "wirelink" ) return null;
		return Inputs != null && Inputs.TryGetValue( name, out var inp ) && inp.Src is { IsValid: true } s ? s : null;
	}

	WireNode? lastDirectInputDevice;

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name == "" || Interface is not { IsValid: true } iface ) return;
		var wired = Inputs != null && Inputs.TryGetValue( name, out var inp ) && inp.Src is { IsValid: true };
		RealValueBuffer[name] = value;
		lastDirectInputDevice = GetInputDevice( name );
		iface.TriggerWireInput( name, value, wired, this );
	}

	/// <summary>_WMI_GetDirectLinkedInputValue.</summary>
	public object? GetDirectLinkedInputValue( string name ) => RealValueBuffer.GetValueOrDefault( name );

	/// <summary>_WMI_RemoveOverrides: unwires the entity and tells the interface.</summary>
	public void RemoveOverrides( WireMapInterface? iface )
	{
		iface ??= Interface;
		var subs = WireMapInterface.SubEntities( World );
		if ( subs.TryGetValue( Target.EntIndex, out var cur ) && ReferenceEquals( cur, this ) ) subs.Remove( Target.EntIndex );
		var i = Interface ?? iface;
		Interface = null;
		if ( IsValid ) Remove();
		i?.UnregisterWireEntityInternal( this );
	}
}

/// <summary>
/// info_wiremapinterface_savestate: the helper that keeps map interfaces in a save. One per world; the engine save /
/// duplicator persistence (entity modifiers, spawn id hashes) is not ported, so it only tracks the live interfaces.
/// </summary>
public class WireMapInterfaceSaveState : WireNode
{
	public override string ClassName => "info_wiremapinterface_savestate";

	public readonly Dictionary<int, WireMapInterface> Interfaces = new();
	public bool CreatedByMap;

	public WireMapInterfaceSaveState( WireWorld w, bool createdByMap = false ) : base( w )
	{
		CreatedByMap = createdByMap;
		if ( createdByMap ) { Remove(); return; } // Initialize: map-placed instances remove themselves
		if ( w.Globals.TryGetValue( "wire_mapinterface_savestate", out var o ) && o is WireMapInterfaceSaveState old && old.IsValid && !ReferenceEquals( old, this ) )
			old.Remove(); // never more than one instance
		w.Globals["wire_mapinterface_savestate"] = this;
	}

	public static WireMapInterfaceSaveState? Of( WireWorld w )
		=> w.Globals.TryGetValue( "wire_mapinterface_savestate", out var o ) && o is WireMapInterfaceSaveState { IsValid: true } s ? s : null;

	public static bool IsValidInterface( WireMapInterface? i ) => i is { IsValid: true } && i.CreatedByMap;

	public void AddInterface( WireMapInterface iface )
	{
		if ( !IsValidInterface( iface ) ) return;
		if ( Interfaces.TryGetValue( iface.EntIndex, out var old ) && old.IsValid ) return;
		Interfaces[iface.EntIndex] = iface;
	}

	protected override void OnRemove()
	{
		if ( World.Globals.TryGetValue( "wire_mapinterface_savestate", out var o ) && ReferenceEquals( o, this ) ) World.Globals.Remove( "wire_mapinterface_savestate" );
		base.OnRemove();
	}
}
