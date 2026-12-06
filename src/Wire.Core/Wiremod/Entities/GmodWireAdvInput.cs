using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodGlobals;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_adv_input.lua, whole, in the order of the Lua file.

public class GmodWireAdvInput : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireAdvInput()
	{
		PrintName = "Wire Advanced Input";
		WireDebugName = "Adv. Input";
	}

	// if CLIENT then return end -- No more client

	/// <summary>The fields the duplicator saves (keymore, keyless, toggle, value_min, value_max, value_start, speed), self.On, self.dir, self.Value, self.LastThink.</summary>
	public object? keymore { get => this["keymore"]; set => this["keymore"] = value; }
	public object? keyless { get => this["keyless"]; set => this["keyless"] = value; }
	public object? toggle { get => this["toggle"]; set => this["toggle"] = value; }
	public object? value_min { get => this["value_min"]; set => this["value_min"] = value; }
	public object? value_max { get => this["value_max"]; set => this["value_max"] = value; }
	public object? value_start { get => this["value_start"]; set => this["value_start"] = value; }
	public object? speed { get => this["speed"]; set => this["speed"] = value; }
	public bool On;
	public double dir;
	public double Value;
	public double? LastThink;

	static double N( object? v ) => Lua.ToNumber( v ) ?? 0;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		Inputs = Wire_CreateInputs( this, new[] { "Reset" } );
		Outputs = Wire_CreateOutputs( this, new[] { "Out" } );
	}

	public void Setup( object? key_more, object? key_less, object? toggle, object? value_min, object? value_max, object? value_start, object? speed )
	{
		keymore = key_more;
		keyless = key_less;

		var pl = GetPlayer();
		numpad.OnDown( pl, N( key_more ), "WireAdvInput_On", this, 1.0 );
		numpad.OnUp( pl, N( key_more ), "WireAdvInput_Off", this, 1.0 );
		numpad.OnDown( pl, N( key_less ), "WireAdvInput_On", this, -1.0 );
		numpad.OnUp( pl, N( key_less ), "WireAdvInput_Off", this, -1.0 );

		this.toggle = toggle is 1.0 or true; // (toggle == 1 or toggle == true)
		this.value_min = value_min;
		this.value_max = value_max;
		Value = N( value_start );
		this.value_start = value_start;
		this.speed = speed;
		ShowOutput();
		Wire_TriggerOutput( this, "Out", Value );
	}

	public override void TriggerInput( string iname, object? value )
	{
		if ( iname == "Reset" )
		{
			if ( value is not 0.0 )
			{
				Value = N( value_start );
				ShowOutput();
				Wire_TriggerOutput( this, "Out", Value );
			}
		}
	}

	public bool InputActivate( double mul )
	{
		if ( Lua.Truthy( toggle ) )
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
		if ( on )
		{
			dir = mul;
		}
		else
		{
			dir = 0;
		}
		return true;
	}

	public override bool Think()
	{
		base.Think(); // BaseClass.Think(self)
		var timediff = CurTime() - (LastThink ?? 0);
		LastThink = (LastThink ?? 0) + timediff;
		if ( On == true )
		{
			Value = Value + N( speed ) * timediff * dir;
			if ( Value < N( value_min ) )
			{
				Value = N( value_min );
			}
			else if ( Value > N( value_max ) )
			{
				Value = N( value_max );
			}
			ShowOutput();
			Wire_TriggerOutput( this, "Out", Value );
			NextThink( CurTime() + 0.02 );
			return true;
		}
		return false;
	}

	public void ShowOutput()
	{
		SetOverlayText( "(" + Lua.ToStr( value_min ) + " - " + Lua.ToStr( value_max ) + ") = " + Lua.Num( Value ) );
	}

	static object? On_( Entity? pl, object?[] a ) // local function On( pl, ent, mul )
	{
		var ent = (GmodWireAdvInput)a[0]!; var mul = (double)a[1]!;
		if ( !ent.IsValid() ) return false;
		if ( !Lua.Truthy( gamemode.Call( "PlayerUse", pl, ent ) ) ) return null;
		return ent.InputActivate( mul );
	}

	static object? Off_( Entity? pl, object?[] a ) // local function Off( pl, ent, mul )
	{
		var ent = (GmodWireAdvInput)a[0]!; var mul = (double)a[1]!;
		if ( !ent.IsValid() ) return false;
		if ( !Lua.Truthy( gamemode.Call( "PlayerUse", pl, ent ) ) ) return null;
		return ent.InputDeactivate( mul );
	}

	// ent:Setup(...) by name (WireLib.MakeWireEnt, the tool's update)
	public override bool Has( string name ) => name == "Setup" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		object? A( int i ) => args.Length > i ? args[i] : null;
		if ( name == "Setup" ) { Setup( A( 0 ), A( 1 ), A( 2 ), A( 3 ), A( 4 ), A( 5 ), A( 6 ) ); return null; }
		return base.Call( name, args );
	}

	/// <summary>The file level after the ENT table: numpad.Register of WireAdvInput_On / WireAdvInput_Off, duplicator.RegisterEntityClass("gmod_wire_adv_input", WireLib.MakeWireEnt, "Data", "keymore", "keyless", "toggle", "value_min", "value_max", "value_start", "speed", "frozen")</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_adv_input", () => new GmodWireAdvInput() );
		numpad.Register( "WireAdvInput_On", On_ );
		numpad.Register( "WireAdvInput_Off", Off_ );
		duplicator.RegisterEntityClass( "gmod_wire_adv_input", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "keymore", "keyless", "toggle", "value_min", "value_max", "value_start", "speed", "frozen" );
	}
}
