using System.Collections.Generic;
using static Wire.E2.Lib.EntityLib;

namespace Wire.E2.Lib;

/// <summary>
/// Carter Addon Pack: lua/entities/gmod_wire_expression2/core/custom/stargate.lua (extension "stargate"). Almost every
/// function comes twice: on an entity (the chip's owner or an admin only) and on a wirelink (no owner check). The
/// entities are reached through <see cref="IGameWorld.CapDeviceOf"/>; a setter also needs ent:CAP_CanModify(chip owner).
/// stargateTarget is commented out upstream, so it is not defined here.
/// </summary>
public static class StargateLib
{
	static double B( bool b ) => b ? 1.0 : 0.0;

	static bool Admin( E2Context s ) => Player( s )?.IsAdmin() == true;

	/// <summary>
	/// The device behind an entity or wirelink value when it is valid and of that kind (g stargate, d DHD, r rings, a atlantis
	/// transporter, t asgard transporter, w anything with wire accessors); entity calls also need the owner or an admin, setters
	/// CAP_CanModify.
	/// </summary>
	static ICapDevice? Dev( E2Context s, object? v, bool wirelink, char kind, bool modify = false )
	{
		var e = Resolve( v );
		if ( !Valid( e ) ) return null;
		var d = Game( s ).CapDeviceOf( e! );
		if ( d == null ) return null;
		var ok = kind switch
		{
			'g' => d.IsStargate,
			'd' => d.IsDHD,
			'r' => d.IsRings,
			'a' => d.IsAtlTP,
			't' => d.Class == "transporter",
			_ => d.HasWire,
		};
		if ( !ok ) return null;
		if ( modify && !d.CanModify( Player( s ) ) ) return null;
		if ( !wirelink && !(IsOwner( s, e ) || Admin( s )) ) return null;
		return d;
	}

	/// <summary>An entity handed back by GetWire: valid ones as ENTITY values, anything else NULL.</summary>
	static WireEntityRef WireEntity( E2Context s, object? v ) => v is IGameEntity { IsValid: true } e ? Ref( s, e ) : WireEntityRef.Null;

	/// <summary>LuaTablesToArrayOfTables: the rows become array values under 0-based keys.</summary>
	static E2Table AddressTable( IReadOnlyList<string[]> rows )
	{
		var t = new E2Table();
		foreach ( var row in rows )
		{
			var l = new List<object?>();
			foreach ( var x in row ) l.Add( x );
			t.N[t.Size] = l;
			t.NTypes[t.Size] = "r";
			t.Size++;
		}
		return t;
	}

	static bool HasDigit( string s )
	{
		foreach ( var c in s ) if ( c >= '0' && c <= '9' ) return true;
		return false;
	}

	/// <summary>stargateIsInJamming: 1 when an enabled jamming device within 1024 units covers the point (not for its immune owner).</summary>
	static double Jamming( E2Context s, Vec3 from, IGameEntity? player )
	{
		var game = Game( s );
		double on = 0;
		foreach ( var e in game.FindInSphere( from, 1024 ) )
		{
			if ( !Valid( e ) ) continue;
			var d = game.CapDeviceOf( e );
			if ( d == null || !d.IsJammer || !d.JamEnabled ) continue;
			var dist = (from - e.GetPos()).Length;
			if ( dist < d.JamSize && !(player != null && d.JamImmunity && ReferenceEquals( d.JamOwner, player )) ) on = 1;
		}
		return on;
	}

	public static void Register( E2Registry r )
	{
		r.SetCost( 1 );
		r.Def( "string entity:stargateAddress()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], false, 'g' );
			if ( d == null ) return "";
			return d.GateAddress ?? "";
		} );

		r.Def( "string wirelink:stargateAddress()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], true, 'g' );
			if ( d == null ) return "";
			return d.GateAddress ?? "";
		} );

		r.SetCost( 5 );
		r.Def( "void entity:stargateSetAddress(string address)", ( s, a, t ) =>
		{
			var p_address = (string)a[1]!;
			var d = Dev( s, a[0], false, 'g', true );
			if ( d == null ) return null;
			d.GateAddress = p_address;
			return null;
		} );

		r.Def( "void wirelink:stargateSetAddress(string address)", ( s, a, t ) =>
		{
			var p_address = (string)a[1]!;
			var d = Dev( s, a[0], true, 'g', true );
			if ( d == null ) return null;
			d.GateAddress = p_address;
			return null;
		} );

		r.SetCost( 1 );
		r.Def( "string entity:stargateGroup()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], false, 'g' );
			if ( d == null ) return "";
			return d.GateGroup ?? "";
		} );

		r.Def( "string wirelink:stargateGroup()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], true, 'g' );
			if ( d == null ) return "";
			return d.GateGroup ?? "";
		} );

		r.SetCost( 5 );
		r.Def( "void entity:stargateSetGroup(string group)", ( s, a, t ) =>
		{
			var p_group = (string)a[1]!;
			var d = Dev( s, a[0], false, 'g', true );
			if ( d == null ) return null;
			d.GateGroup = p_group;
			return null;
		} );

		r.Def( "void wirelink:stargateSetGroup(string group)", ( s, a, t ) =>
		{
			var p_group = (string)a[1]!;
			var d = Dev( s, a[0], true, 'g', true );
			if ( d == null ) return null;
			d.GateGroup = p_group;
			return null;
		} );

		r.SetCost( 1 );
		r.Def( "string entity:stargateName()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], false, 'g' );
			if ( d == null ) return "";
			return d.GateName ?? "";
		} );

		r.Def( "string wirelink:stargateName()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], true, 'g' );
			if ( d == null ) return "";
			return d.GateName ?? "";
		} );

		r.Def( "void entity:stargateSetName(string name)", ( s, a, t ) =>
		{
			var p_name = (string)a[1]!;
			var d = Dev( s, a[0], false, 'g', true );
			if ( d == null ) return null;
			d.GateName = p_name;
			return null;
		} );

		r.Def( "void wirelink:stargateSetName(string name)", ( s, a, t ) =>
		{
			var p_name = (string)a[1]!;
			var d = Dev( s, a[0], true, 'g', true );
			if ( d == null ) return null;
			d.GateName = p_name;
			return null;
		} );

		r.Def( "number entity:stargatePrivate()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], false, 'g' );
			if ( d == null ) return -1.0;
			return B( d.Private );
		} );

		r.Def( "number wirelink:stargatePrivate()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], true, 'g' );
			if ( d == null ) return -1.0;
			return B( d.Private );
		} );

		r.Def( "void entity:stargateSetPrivate(number bool)", ( s, a, t ) =>
		{
			var p_bool = (double)a[1]!;
			var d = Dev( s, a[0], false, 'g', true );
			if ( d == null ) return null;
			d.Private = p_bool != 0;
			return null;
		} );

		r.Def( "void wirelink:stargateSetPrivate(number bool)", ( s, a, t ) =>
		{
			var p_bool = (double)a[1]!;
			var d = Dev( s, a[0], true, 'g', true );
			if ( d == null ) return null;
			d.Private = p_bool != 0;
			return null;
		} );

		r.Def( "number entity:stargateLocal()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], false, 'g' );
			if ( d == null ) return -1.0;
			return B( d.Locale );
		} );

		r.Def( "number wirelink:stargateLocal()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], true, 'g' );
			if ( d == null ) return -1.0;
			return B( d.Locale );
		} );

		r.Def( "void entity:stargateSetLocal(number bool)", ( s, a, t ) =>
		{
			var p_bool = (double)a[1]!;
			var d = Dev( s, a[0], false, 'g', true );
			if ( d == null ) return null;
			d.Locale = p_bool != 0;
			return null;
		} );

		r.Def( "void wirelink:stargateSetLocal(number bool)", ( s, a, t ) =>
		{
			var p_bool = (double)a[1]!;
			var d = Dev( s, a[0], true, 'g', true );
			if ( d == null ) return null;
			d.Locale = p_bool != 0;
			return null;
		} );

		r.Def( "number entity:stargateBlocked()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], false, 'g' );
			if ( d == null ) return -1.0;
			return B( d.Blocked );
		} );

		r.Def( "number wirelink:stargateBlocked()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], true, 'g' );
			if ( d == null ) return -1.0;
			return B( d.Blocked );
		} );

		r.Def( "void entity:stargateSetBlocked(number bool)", ( s, a, t ) =>
		{
			var p_bool = (double)a[1]!;
			var d = Dev( s, a[0], false, 'g', true );
			if ( d == null ) return null;
			d.Blocked = p_bool != 0;
			return null;
		} );

		r.Def( "void wirelink:stargateSetBlocked(number bool)", ( s, a, t ) =>
		{
			var p_bool = (double)a[1]!;
			var d = Dev( s, a[0], true, 'g', true );
			if ( d == null ) return null;
			d.Blocked = p_bool != 0;
			return null;
		} );

		r.Def( "number entity:stargateGalaxy()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], false, 'g' );
			if ( d == null ) return -1.0;
			return B( d.Galaxy );
		} );

		r.Def( "number wirelink:stargateGalaxy()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], true, 'g' );
			if ( d == null ) return -1.0;
			return B( d.Galaxy );
		} );

		r.Def( "void entity:stargateSetGalaxy(number bool)", ( s, a, t ) =>
		{
			var p_bool = (double)a[1]!;
			var d = Dev( s, a[0], false, 'g', true );
			if ( d == null ) return null;
			d.Galaxy = p_bool != 0;
			return null;
		} );

		r.Def( "void wirelink:stargateSetGalaxy(number bool)", ( s, a, t ) =>
		{
			var p_bool = (double)a[1]!;
			var d = Dev( s, a[0], true, 'g', true );
			if ( d == null ) return null;
			d.Galaxy = p_bool != 0;
			return null;
		} );

		r.Def( "number entity:stargateOpen()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], false, 'g' );
			if ( d == null ) return -1.0;
			return B( d.IsOpen );
		} );

		r.Def( "number wirelink:stargateOpen()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], true, 'g' );
			if ( d == null ) return -1.0;
			return B( d.IsOpen );
		} );

		r.Def( "number entity:stargateInbound()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], false, 'g' );
			if ( d == null ) return -1.0;
			return B( !d.Outbound && d.Active );
		} );

		r.Def( "number wirelink:stargateInbound()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], true, 'g' );
			if ( d == null ) return -1.0;
			return B( !d.Outbound && d.Active );
		} );

		r.Def( "number entity:stargateActive()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], false, 'g' );
			if ( d == null ) return -1.0;
			return B( d.NewActive );
		} );

		r.Def( "number wirelink:stargateActive()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], true, 'g' );
			if ( d == null ) return -1.0;
			return B( d.NewActive );
		} );

		r.SetCost( 5 );
		r.Def( "number entity:stargateUnstable()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], false, 'g' );
			if ( d == null ) return -1.0;
			return B( d.Unstable );
		} );

		r.Def( "number wirelink:stargateUnstable()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], true, 'g' );
			if ( d == null ) return -1.0;
			return B( d.Unstable );
		} );

		r.SetCost( 30 );
		r.Def( "number entity:stargateGetRingAngle()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], false, 'g' );
			if ( d == null ) return -1.0;
			return CapLogic.RingAngle( d );
		} );

		r.Def( "number wirelink:stargateGetRingAngle()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], true, 'g' );
			if ( d == null ) return -1.0;
			return CapLogic.RingAngle( d );
		} );

		r.SetCost( 5 );
		r.Def( "number wirelink:stargateGetWire(string name)", ( s, a, t ) =>
		{
			var p_name = (string)a[1]!;
			var d = Dev( s, a[0], true, 'w' );
			if ( d == null ) return -1.0;
			return d.GetWire( p_name, -1.0, true ) is double v ? v : -1.0;
		} );

		r.Def( "string wirelink:stargateGetWireString(string name)", ( s, a, t ) =>
		{
			var p_name = (string)a[1]!;
			var d = Dev( s, a[0], true, 'w' );
			if ( d == null ) return "";
			return d.GetWire( p_name, "", true ) as string ?? "";
		} );

		r.Def( "vector wirelink:stargateGetWireVector(string name)", ( s, a, t ) =>
		{
			var p_name = (string)a[1]!;
			var d = Dev( s, a[0], true, 'w' );
			if ( d == null ) return Vec3.Zero;
			return d.GetWire( p_name, "", true ) is Vec3 v ? v : Vec3.Zero;
		} );

		r.Def( "entity wirelink:stargateGetWireEntity(string name)", ( s, a, t ) =>
		{
			var p_name = (string)a[1]!;
			var d = Dev( s, a[0], true, 'w' );
			if ( d == null ) return WireEntityRef.Null;
			return WireEntity( s, d.GetWire( p_name, null, true ) );
		} );

		r.Def( "number wirelink:stargateGetWireInput(string name)", ( s, a, t ) =>
		{
			var p_name = (string)a[1]!;
			var d = Dev( s, a[0], true, 'w' );
			if ( d == null ) return -1.0;
			return d.GetWire( p_name, -1.0, false ) is double v ? v : -1.0;
		} );

		r.Def( "string wirelink:stargateGetWireStringInput(string name)", ( s, a, t ) =>
		{
			var p_name = (string)a[1]!;
			var d = Dev( s, a[0], true, 'w' );
			if ( d == null ) return "";
			return d.GetWire( p_name, "", false ) as string ?? "";
		} );

		r.Def( "vector wirelink:stargateGetWireVectorInput(string name)", ( s, a, t ) =>
		{
			var p_name = (string)a[1]!;
			var d = Dev( s, a[0], true, 'w' );
			if ( d == null ) return Vec3.Zero;
			return d.GetWire( p_name, "", false ) is Vec3 v ? v : Vec3.Zero;
		} );

		r.Def( "entity wirelink:stargateGetWireEntityInput(string name)", ( s, a, t ) =>
		{
			var p_name = (string)a[1]!;
			var d = Dev( s, a[0], true, 'w' );
			if ( d == null ) return WireEntityRef.Null;
			return WireEntity( s, d.GetWire( p_name, null, false ) );
		} );

		r.Def( "void wirelink:stargateSetWire(string name, number value)", ( s, a, t ) =>
		{
			var p_name = (string)a[1]!;
			var p_value = (double)a[2]!;
			var d = Dev( s, a[0], true, 'w' );
			if ( d == null ) return null;
			d.SetWire( p_name, p_value, true );
			return null;
		} );

		r.Def( "void wirelink:stargateSetWire(string name, string value)", ( s, a, t ) =>
		{
			var p_name = (string)a[1]!;
			var p_value = (string)a[2]!;
			var d = Dev( s, a[0], true, 'w' );
			if ( d == null ) return null;
			d.SetWire( p_name, p_value, true );
			return null;
		} );

		r.Def( "void wirelink:stargateSetWire(string name, vector value)", ( s, a, t ) =>
		{
			var p_name = (string)a[1]!;
			var p_value = (Vec3)a[2]!;
			var d = Dev( s, a[0], true, 'w' );
			if ( d == null ) return null;
			d.SetWire( p_name, new Vec3( p_value.X, p_value.Y, p_value.Z ), true );
			return null;
		} );

		r.Def( "void wirelink:stargateSetWire(string name, entity value)", ( s, a, t ) =>
		{
			var p_name = (string)a[1]!;
			var p_value = a[2];
			var d = Dev( s, a[0], true, 'w' );
			if ( d == null ) return null;
			d.SetWire( p_name, Resolve( p_value ), true );
			return null;
		} );

		r.Def( "number entity:stargateOverload()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], false, 'g' );
			if ( d == null ) return -1.0;
			return CapLogic.Overload( d );
		} );

		r.Def( "number wirelink:stargateOverload()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], true, 'g' );
			if ( d == null ) return -1.0;
			return CapLogic.Overload( d );
		} );

		r.SetCost( 10 );
		r.Def( "number entity:stargateOverloadPerc()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], false, 'g' );
			if ( d == null ) return -1.0;
			return CapLogic.OverloadPerc( d );
		} );

		r.Def( "number wirelink:stargateOverloadPerc()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], true, 'g' );
			if ( d == null ) return -1.0;
			return CapLogic.OverloadPerc( d );
		} );

		r.SetCost( 20 );
		r.Def( "number entity:stargateOverloadTime()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], false, 'g' );
			if ( d == null ) return -1.0;
			return CapLogic.OverloadTime( d );
		} );

		r.Def( "number wirelink:stargateOverloadTime()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], true, 'g' );
			if ( d == null ) return -1.0;
			return CapLogic.OverloadTime( d );
		} );

		r.SetCost( 10 );
		r.Def( "number entity:stargateAsuranBeam()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], false, 'g' );
			if ( d == null ) return -1.0;
			return B( d.AsuranBeamFiring );
		} );

		r.Def( "number wirelink:stargateAsuranBeam()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], true, 'g' );
			if ( d == null ) return -1.0;
			return B( d.AsuranBeamFiring );
		} );

		r.SetCost( 5 );
		r.Def( "void entity:stargateDial(string address)", ( s, a, t ) =>
		{
			var p_address = (string)a[1]!;
			var d = Dev( s, a[0], false, 'g' );
			if ( d == null ) return null;
			d.DialGate( Lua.Upper( p_address ), null );
			return null;
		} );

		r.Def( "void wirelink:stargateDial(string address)", ( s, a, t ) =>
		{
			var p_address = (string)a[1]!;
			var d = Dev( s, a[0], true, 'g' );
			if ( d == null ) return null;
			d.DialGate( Lua.Upper( p_address ), null );
			return null;
		} );

		r.Def( "void entity:stargateDial(string address, number mode)", ( s, a, t ) =>
		{
			var p_address = (string)a[1]!;
			var p_mode = (double)a[2]!;
			var d = Dev( s, a[0], false, 'g' );
			if ( d == null ) return null;
			if ( p_mode >= 2 ) d.NoxDialGate( Lua.Upper( p_address ) ); else d.DialGate( Lua.Upper( p_address ), p_mode != 0 );
			return null;
		} );

		r.Def( "void wirelink:stargateDial(string address, number mode)", ( s, a, t ) =>
		{
			var p_address = (string)a[1]!;
			var p_mode = (double)a[2]!;
			var d = Dev( s, a[0], true, 'g' );
			if ( d == null ) return null;
			if ( p_mode >= 2 ) d.NoxDialGate( Lua.Upper( p_address ) ); else d.DialGate( Lua.Upper( p_address ), p_mode != 0 );
			return null;
		} );

		r.Def( "void entity:stargateClose()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], false, 'g' );
			if ( d == null ) return null;
			d.AbortDialling();
			return null;
		} );

		r.Def( "void wirelink:stargateClose()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], true, 'g' );
			if ( d == null ) return null;
			d.AbortDialling();
			return null;
		} );

		r.Def( "number entity:stargateIrisActive()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], false, 'g' );
			if ( d == null ) return -1.0;
			return B( d.IrisActive );
		} );

		r.Def( "number wirelink:stargateIrisActive()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], true, 'g' );
			if ( d == null ) return -1.0;
			return B( d.IrisActive );
		} );

		r.Def( "void entity:stargateIrisToggle()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], false, 'g' );
			if ( d == null ) return null;
			d.IrisToggle();
			return null;
		} );

		r.Def( "void wirelink:stargateIrisToggle()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], true, 'g' );
			if ( d == null ) return null;
			d.IrisToggle();
			return null;
		} );

		r.Def( "void entity:stargateDHDPressButton(string char)", ( s, a, t ) =>
		{
			var p_char = (string)a[1]!;
			var d = Dev( s, a[0], false, 'd' );
			if ( d == null ) return null;
			d.TriggerInput( "Press Button", p_char.Length > 0 ? (double)p_char[0] : 0.0 );
			return null;
		} );

		r.Def( "void wirelink:stargateDHDPressButton(string char)", ( s, a, t ) =>
		{
			var p_char = (string)a[1]!;
			var d = Dev( s, a[0], true, 'd' );
			if ( d == null ) return null;
			d.TriggerInput( "Press Button", p_char.Length > 0 ? (double)p_char[0] : 0.0 );
			return null;
		} );

		r.SetCost( 50 );
		r.Def( "number entity:stargateGetEnergyFromAddress(string address)", ( s, a, t ) =>
		{
			var p_address = (string)a[1]!;
			var d = Dev( s, a[0], false, 'g' );
			if ( d == null ) return -2.0;
			return d.WireGetEnergy( Lua.Sub( Lua.Upper( p_address ), 1, 9 ) );
		} );

		r.Def( "number wirelink:stargateGetEnergyFromAddress(string address)", ( s, a, t ) =>
		{
			var p_address = (string)a[1]!;
			var d = Dev( s, a[0], true, 'g' );
			if ( d == null ) return -2.0;
			return d.WireGetEnergy( Lua.Sub( Lua.Upper( p_address ), 1, 9 ) );
		} );

		r.Def( "number entity:stargateGetDistanceFromAddress(string address)", ( s, a, t ) =>
		{
			var p_address = (string)a[1]!;
			var d = Dev( s, a[0], false, 'g' );
			if ( d == null ) return -2.0;
			return d.WireGetEnergy( Lua.Sub( Lua.Upper( p_address ), 1, 9 ), true );
		} );

		r.Def( "number wirelink:stargateGetDistanceFromAddress(string address)", ( s, a, t ) =>
		{
			var p_address = (string)a[1]!;
			var d = Dev( s, a[0], true, 'g' );
			if ( d == null ) return -2.0;
			return d.WireGetEnergy( Lua.Sub( Lua.Upper( p_address ), 1, 9 ), true );
		} );

		r.Def( "table entity:stargateAddressList()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], false, 'g' );
			if ( d == null ) return new E2Table();
			return AddressTable( d.WireGetAddresses() );
		} );

		r.Def( "table wirelink:stargateAddressList()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], true, 'g' );
			if ( d == null ) return new E2Table();
			return AddressTable( d.WireGetAddresses() );
		} );

		r.Def( "void entity:stargateRandomAddress(number mode)", ( s, a, t ) =>
		{
			var p_mode = (double)a[1]!;
			var d = Dev( s, a[0], false, 'g', true );
			if ( d == null ) return null;
			d.RandomizeGateName( p_mode );
			return null;
		} );

		r.Def( "void wirelink:stargateRandomAddress(number mode)", ( s, a, t ) =>
		{
			var p_mode = (double)a[1]!;
			var d = Dev( s, a[0], true, 'g', true );
			if ( d == null ) return null;
			d.RandomizeGateName( p_mode );
			return null;
		} );

		r.Def( "number entity:stargateTransferEnergy(number value)", ( s, a, t ) =>
		{
			var p_value = (double)a[1]!;
			var d = Dev( s, a[0], false, 'g' );
			if ( d == null ) return -1.0;
			return d.TransferResource( "energy", p_value );
		} );

		r.Def( "number wirelink:stargateTransferEnergy(number value)", ( s, a, t ) =>
		{
			var p_value = (double)a[1]!;
			var d = Dev( s, a[0], true, 'g' );
			if ( d == null ) return -1.0;
			return d.TransferResource( "energy", p_value );
		} );

		r.Def( "number entity:stargateTransferResource(string resname, number value)", ( s, a, t ) =>
		{
			var p_resname = (string)a[1]!;
			var p_value = (double)a[2]!;
			var d = Dev( s, a[0], false, 'g' );
			if ( d == null ) return -1.0;
			return d.TransferResource( p_resname, p_value );
		} );

		r.Def( "number wirelink:stargateTransferResource(string resname, number value)", ( s, a, t ) =>
		{
			var p_resname = (string)a[1]!;
			var p_value = (double)a[2]!;
			var d = Dev( s, a[0], true, 'g' );
			if ( d == null ) return -1.0;
			return d.TransferResource( p_resname, p_value );
		} );

		r.SetCost( 1 );
		r.Def( "number stargateSystemType()", ( s, a, t ) =>
		{
			return B( Game( s ).CapGroupSystem() );
		} );

		r.SetCost( 50 );
		r.Def( "number stargateIsInJamming(vector from)", ( s, a, t ) =>
		{
			return Jamming( s, (Vec3)a[0]!, null );
		} );

		r.Def( "number stargateIsInJamming(vector from, entity player)", ( s, a, t ) =>
		{
			var ply = Resolve( a[1] );
			if ( !Valid( ply ) || !ply!.IsPlayer() ) return -1.0;
			return Jamming( s, (Vec3)a[0]!, ply );
		} );

		r.SetCost( 1 );
		r.Def( "string wirelink:stargateTransmit(string value)", ( s, a, t ) =>
		{
			var p_value = (string)a[1]!;
			var d = Dev( s, a[0], true, 'g' );
			if ( d == null ) return "";
			return d.TriggerInput( "Transmit", p_value ) as string ?? "";
		} );

		r.Def( "number entity:stargateTransmit(number value)", ( s, a, t ) =>
		{
			var p_value = (double)a[1]!;
			var d = Dev( s, a[0], false, 'g' );
			if ( d == null ) return 0.0;
			return d.TriggerInput( "Transmit", p_value ) is double v ? v : 0.0;
		} );

		r.Def( "string entity:stargateRingAddress()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], false, 'r' );
			if ( d == null ) return "";
			return d.RingAddress ?? "";
		} );

		r.Def( "string wirelink:stargateRingAddress()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], true, 'r' );
			if ( d == null ) return "";
			return d.RingAddress ?? "";
		} );

		r.Def( "void entity:stargateRingSetAddress(string address)", ( s, a, t ) =>
		{
			var p_address = (string)a[1]!;
			var d = Dev( s, a[0], false, 'r', true );
			if ( d == null ) return null;
			d.RingAddress = p_address;
			return null;
		} );

		r.Def( "void wirelink:stargateRingSetAddress(string address)", ( s, a, t ) =>
		{
			var p_address = (string)a[1]!;
			var d = Dev( s, a[0], true, 'r', true );
			if ( d == null ) return null;
			d.RingAddress = p_address;
			return null;
		} );

		r.SetCost( 5 );
		r.Def( "void entity:stargateRingDial(string address)", ( s, a, t ) =>
		{
			var p_address = (string)a[1]!;
			var d = Dev( s, a[0], false, 'r' );
			if ( d == null ) return null;
			if ( !d.RingBusy ) d.RingDial( HasDigit( p_address ) ? p_address : " " );
			return null;
		} );

		r.Def( "void wirelink:stargateRingDial(string address)", ( s, a, t ) =>
		{
			var p_address = (string)a[1]!;
			var d = Dev( s, a[0], true, 'r' );
			if ( d == null ) return null;
			if ( !d.RingBusy ) d.RingDial( HasDigit( p_address ) ? p_address : " " );
			return null;
		} );

		r.Def( "void entity:stargateRingDialClosest()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], false, 'r' );
			if ( d == null ) return null;
			if ( !d.RingBusy ) d.RingDial( "" );
			return null;
		} );

		r.Def( "void wirelink:stargateRingDialClosest()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], true, 'r' );
			if ( d == null ) return null;
			if ( !d.RingBusy ) d.RingDial( "" );
			return null;
		} );

		r.Def( "void entity:stargateAsgardTeleport(vector origin, vector dest, number all)", ( s, a, t ) =>
		{
			var p_origin = (Vec3)a[1]!;
			var p_dest = (Vec3)a[2]!;
			var p_all = (double)a[3]!;
			var d = Dev( s, a[0], false, 't' );
			if ( d == null ) return null;
			d.TeleportEverything = p_all != 0;
			d.Teleport( new Vec3( p_origin.X, p_origin.Y, p_origin.Z ), new Vec3( p_dest.X, p_dest.Y, p_dest.Z ) );
			return null;
		} );

		r.Def( "void wirelink:stargateAsgardTeleport(vector origin, vector dest, number all)", ( s, a, t ) =>
		{
			var p_origin = (Vec3)a[1]!;
			var p_dest = (Vec3)a[2]!;
			var p_all = (double)a[3]!;
			var d = Dev( s, a[0], true, 't' );
			if ( d == null ) return null;
			d.TeleportEverything = p_all != 0;
			d.Teleport( new Vec3( p_origin.X, p_origin.Y, p_origin.Z ), new Vec3( p_dest.X, p_dest.Y, p_dest.Z ) );
			return null;
		} );

		r.SetCost( 1 );
		r.Def( "string entity:stargateAtlantisTPGetName()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], false, 'a' );
			if ( d == null ) return "";
			return d.AtlName ?? "";
		} );

		r.Def( "string wirelink:stargateAtlantisTPGetName()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], true, 'a' );
			if ( d == null ) return "";
			return d.AtlName ?? "";
		} );

		r.Def( "void entity:stargateAtlantisTPSetName(string name)", ( s, a, t ) =>
		{
			var p_name = (string)a[1]!;
			var d = Dev( s, a[0], false, 'a', true );
			if ( d == null ) return null;
			d.AtlName = p_name;
			return null;
		} );

		r.Def( "void wirelink:stargateAtlantisTPSetName(string name)", ( s, a, t ) =>
		{
			var p_name = (string)a[1]!;
			var d = Dev( s, a[0], true, 'a', true );
			if ( d == null ) return null;
			d.AtlName = p_name;
			return null;
		} );

		r.Def( "string entity:stargateAtlantisTPGetGroup()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], false, 'a' );
			if ( d == null ) return "";
			return d.AtlGroup ?? "";
		} );

		r.Def( "string wirelink:stargateAtlantisTPGetGroup()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], true, 'a' );
			if ( d == null ) return "";
			return d.AtlGroup ?? "";
		} );

		r.Def( "void entity:stargateAtlantisTPSetGroup(string group)", ( s, a, t ) =>
		{
			var p_group = (string)a[1]!;
			var d = Dev( s, a[0], false, 'a', true );
			if ( d == null ) return null;
			d.AtlGroup = p_group;
			return null;
		} );

		r.Def( "void wirelink:stargateAtlantisTPSetGroup(string group)", ( s, a, t ) =>
		{
			var p_group = (string)a[1]!;
			var d = Dev( s, a[0], true, 'a', true );
			if ( d == null ) return null;
			d.AtlGroup = p_group;
			return null;
		} );

		r.Def( "number entity:stargateAtlantisTPGetPrivate()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], false, 'a' );
			if ( d == null ) return -1.0;
			return B( d.AtlPrivate );
		} );

		r.Def( "number wirelink:stargateAtlantisTPGetPrivate()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], true, 'a' );
			if ( d == null ) return -1.0;
			return B( d.AtlPrivate );
		} );

		r.Def( "void entity:stargateAtlantisTPSetPrivate(number bool)", ( s, a, t ) =>
		{
			var p_bool = (double)a[1]!;
			var d = Dev( s, a[0], false, 'a', true );
			if ( d == null ) return null;
			d.AtlPrivate = p_bool != 0;
			return null;
		} );

		r.Def( "void wirelink:stargateAtlantisTPSetPrivate(number bool)", ( s, a, t ) =>
		{
			var p_bool = (double)a[1]!;
			var d = Dev( s, a[0], true, 'a', true );
			if ( d == null ) return null;
			d.AtlPrivate = p_bool != 0;
			return null;
		} );

		r.Def( "number entity:stargateAtlantisTPGetLocal()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], false, 'a' );
			if ( d == null ) return -1.0;
			return B( d.AtlLocal );
		} );

		r.Def( "number wirelink:stargateAtlantisTPGetLocal()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], true, 'a' );
			if ( d == null ) return -1.0;
			return B( d.AtlLocal );
		} );

		r.Def( "void entity:stargateAtlantisTPSetLocal(number bool)", ( s, a, t ) =>
		{
			var p_bool = (double)a[1]!;
			var d = Dev( s, a[0], false, 'a', true );
			if ( d == null ) return null;
			d.AtlLocal = p_bool != 0;
			return null;
		} );

		r.Def( "void wirelink:stargateAtlantisTPSetLocal(number bool)", ( s, a, t ) =>
		{
			var p_bool = (double)a[1]!;
			var d = Dev( s, a[0], true, 'a', true );
			if ( d == null ) return null;
			d.AtlLocal = p_bool != 0;
			return null;
		} );

		r.SetCost( 5 );
		r.Def( "void entity:stargateAtlantisTPTeleport(string name)", ( s, a, t ) =>
		{
			var p_name = (string)a[1]!;
			var d = Dev( s, a[0], false, 'a' );
			if ( d == null ) return null;
			d.AtlDestination = p_name;
			d.AtlTeleport();
			return null;
		} );

		r.Def( "void wirelink:stargateAtlantisTPTeleport(string name)", ( s, a, t ) =>
		{
			var p_name = (string)a[1]!;
			var d = Dev( s, a[0], true, 'a' );
			if ( d == null ) return null;
			d.AtlDestination = p_name;
			d.AtlTeleport();
			return null;
		} );

		r.SetCost( 10 );
		r.Def( "table entity:stargateAtlantisTPAddressList()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], false, 'a' );
			if ( d == null ) return new E2Table();
			return AddressTable( d.WireGetAddresses() );
		} );

		r.Def( "table wirelink:stargateAtlantisTPAddressList()", ( s, a, t ) =>
		{
			var d = Dev( s, a[0], true, 'a' );
			if ( d == null ) return new E2Table();
			return AddressTable( d.WireGetAddresses() );
		} );
	}
}
