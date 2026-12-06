using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodGlobals;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_dual_input.lua, whole, in the order of the Lua file.

public class GmodWireDualInput : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireDualInput()
	{
		PrintName = "Wire Dual Input";
		WireDebugName = "Dual Input";
	}

	// if CLIENT then return end -- No more client

	/// <summary>The fields the duplicator saves (keygroup, keygroup2, toggle, value_off, value_on, value_on2), self.On, self.Select, self.Value.</summary>
	public object? keygroup { get => this["keygroup"]; set => this["keygroup"] = value; }
	public object? keygroup2 { get => this["keygroup2"]; set => this["keygroup2"] = value; }
	public object? toggle { get => this["toggle"]; set => this["toggle"] = value; }
	public object? value_off { get => this["value_off"]; set => this["value_off"] = value; }
	public object? value_on { get => this["value_on"]; set => this["value_on"] = value; }
	public object? value_on2 { get => this["value_on2"]; set => this["value_on2"] = value; }
	public bool On;
	public double Select;
	public object? Value;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		Outputs = Wire_CreateOutputs( this, new[] { "Out" } );
	}

	public void Setup( object? keygroup, object? keygroup2, object? toggle, object? value_off, object? value_on, object? value_on2 )
	{
		this.keygroup = keygroup;
		this.keygroup2 = keygroup2;

		var pl = GetPlayer();
		numpad.OnDown( pl, Lua.ToNumber( keygroup ) ?? double.NaN, "WireDualInput_On", this, 1.0 );
		numpad.OnUp( pl, Lua.ToNumber( keygroup ) ?? double.NaN, "WireDualInput_Off", this, 1.0 );
		numpad.OnDown( pl, Lua.ToNumber( keygroup2 ) ?? double.NaN, "WireDualInput_On", this, -1.0 );
		numpad.OnUp( pl, Lua.ToNumber( keygroup2 ) ?? double.NaN, "WireDualInput_Off", this, -1.0 );

		this.toggle = toggle is 1.0 or true; // (toggle == 1 or toggle == true)
		this.value_off = value_off;
		this.value_on = value_on;
		this.value_on2 = value_on2;
		Value = value_off;
		Select = 0;

		ShowOutput( this.value_off );
		Wire_TriggerOutput( this, "Out", this.value_off );
	}

	public bool InputActivate( double mul )
	{
		if ( Lua.Truthy( toggle ) && Select == mul )
		{
			return Switch( !On, mul );
		}

		return Switch( true, mul );
	}

	public bool InputDeactivate( double mul )
	{
		if ( Lua.Truthy( toggle ) ) return true;

		return Switch( false, mul );
	}

	public bool Switch( bool on, double mul )
	{
		if ( !IsValid() ) return false;

		On = on;
		Select = mul;

		if ( on && mul == 1 )
		{
			ShowOutput( value_on );
			Value = value_on;
		}
		else if ( on && mul == -1 )
		{
			ShowOutput( value_on2 );
			Value = value_on2;
		}
		else
		{
			ShowOutput( value_off );
			Value = value_off;
		}

		Wire_TriggerOutput( this, "Out", Value );

		return true;
	}

	public void ShowOutput( object? value )
	{
		SetOverlayText( "(" + Lua.ToStr( value_on2 ) + " - " + Lua.ToStr( value_off ) + " - " + Lua.ToStr( value_on ) + ") = " + Lua.ToStr( value ) );
	}

	static object? On_( Entity? pl, object?[] a ) // local function On( pl, ent, mul )
	{
		var ent = (GmodWireDualInput)a[0]!; var mul = (double)a[1]!;
		if ( !ent.IsValid() ) return false;
		if ( !Lua.Truthy( gamemode.Call( "PlayerUse", pl, ent ) ) ) return null;
		return ent.InputActivate( mul );
	}

	static object? Off_( Entity? pl, object?[] a ) // local function Off( pl, ent, mul )
	{
		var ent = (GmodWireDualInput)a[0]!; var mul = (double)a[1]!;
		if ( !ent.IsValid() ) return false;
		if ( !Lua.Truthy( gamemode.Call( "PlayerUse", pl, ent ) ) ) return null;
		return ent.InputDeactivate( mul );
	}

	// ent:Setup(...) by name (WireLib.MakeWireEnt, the tool's update)
	public override bool Has( string name ) => name == "Setup" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		object? A( int i ) => args.Length > i ? args[i] : null;
		if ( name == "Setup" ) { Setup( A( 0 ), A( 1 ), A( 2 ), A( 3 ), A( 4 ), A( 5 ) ); return null; }
		return base.Call( name, args );
	}

	/// <summary>The file level after the ENT table: numpad.Register of WireDualInput_On / WireDualInput_Off, duplicator.RegisterEntityClass("gmod_wire_dual_input", WireLib.MakeWireEnt, "Data", "keygroup", "keygroup2", "toggle", "value_off", "value_on", "value_on2", "frozen")</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_dual_input", () => new GmodWireDualInput() );
		numpad.Register( "WireDualInput_On", On_ );
		numpad.Register( "WireDualInput_Off", Off_ );
		duplicator.RegisterEntityClass( "gmod_wire_dual_input", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "keygroup", "keygroup2", "toggle", "value_off", "value_on", "value_on2", "frozen" );
	}
}
