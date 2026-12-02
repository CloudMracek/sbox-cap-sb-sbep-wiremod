using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodGlobals;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_numpad.lua, whole, in the order of the Lua file.

public class GmodWireNumpad : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireNumpad()
	{
		PrintName = "Wire Numpad";
		WireDebugName = "Numpad";
	}

	// if CLIENT then return end -- No more client

	static readonly string[] keynames = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", ".", "enter", "+", "-", "*", "/" }; // Names as we will display them and for inputs/outputs
	static readonly double[] keyenums = { 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 52, 51, 50, 49, 48, 47 }; // Same indexes as keynames, values are the corresponding KEY_* enums
	static readonly Dictionary<string, double> nametoenum = new();
	static GmodWireNumpad()
	{
		for ( var k = 0; k < keynames.Length; k++ ) nametoenum[keynames[k]] = keyenums[k]; // Indexes are string input/output names, values are the corresponding KEY_* enums
	}

	/// <summary>self.Buffer (1-based in the Lua: Buffer[k] is Buffer[k - 1] here), self.toggle, self.value_off, self.value_on (the duplicator saves them), self.impulses, self.Value.</summary>
	public List<double> Buffer = null!;
	public object? toggle { get => this["toggle"]; set => this["toggle"] = value; }
	public object? value_off { get => this["value_off"]; set => this["value_off"] = value; }
	public object? value_on { get => this["value_on"]; set => this["value_on"] = value; }
	public List<int?> impulses = null!;
	public object? Value;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		Inputs = Wire_CreateInputs( this, keynames );
		Outputs = Wire_CreateOutputs( this, keynames );

		Buffer = new List<double>();
		for ( var i = 1; i <= keynames.Length; i++ )
		{
			Buffer.Add( 0 ); // self.Buffer[i] = 0
		}
	}

	// These two high speed functions want to access a zero indexed array of what keys are pressed (0-15), our buffer is 1-16
	public double? ReadCell( double Address )
	{
		Address = math.floor( Address );
		if ( (Address >= 0) && (Address < keynames.Length) )
		{
			return Buffer[(int)Address]; // self.Buffer[Address+1]
		}
		else
		{
			return null;
		}
	}

	public bool WriteCell( double Address, object? value )
	{
		Address = math.floor( Address );
		if ( (Address >= 0) && (Address < keynames.Length) )
		{
			TriggerInput( keynames[(int)Address], value ); // keynames[Address+1]
			return true;
		}
		else
		{
			return false;
		}
	}

	public override void TriggerInput( string key, object? value )
	{
		if ( value is not 0.0 ) // value ~= 0
		{
			numpad.Activate( GetPlayer(), nametoenum[key], true );
		}
		else
		{
			numpad.Deactivate( GetPlayer(), nametoenum[key], true );
		}
	}

	public void Setup( object? toggle, object? value_off, object? value_on )
	{
		this.toggle = toggle;
		this.value_off = value_off;
		this.value_on = value_on;

		impulses = new List<int?>();
		for ( var k = 1; k <= keyenums.Length; k++ ) // for k,keyenum in ipairs(keyenums) do
		{
			var keyenum = keyenums[k - 1];
			impulses.Add( numpad.OnDown( GetPlayer(), keyenum, "WireNumpad_On", this, (double)k ) );
			impulses.Add( numpad.OnUp( GetPlayer(), keyenum, "WireNumpad_Off", this, (double)k ) );
		}

		ShowOutput();
	}

	public bool NumpadActivate( int key )
	{
		if ( Lua.Truthy( toggle ) )
		{
			return Switch( Buffer[key - 1] == 0, key );
		}

		return Switch( true, key );
	}

	public bool NumpadDeactivate( int key )
	{
		if ( Lua.Truthy( toggle ) ) return true;

		return Switch( false, key );
	}

	public bool Switch( bool on, int key )
	{
		if ( !IsValid() ) return false;

		Buffer[key - 1] = on ? 1 : 0;

		ShowOutput();
		Value = on && Lua.Truthy( value_on ) ? value_on : value_off; // on and self.value_on or self.value_off

		Wire_TriggerOutput( this, keynames[key - 1], Value );

		return true;
	}

	public void ShowOutput()
	{
		var txt = "";
		for ( var k = 1; k <= keynames.Length; k++ ) // for k,keyname in ipairs(keynames) do
		{
			if ( Buffer[k - 1] != 0 )
			{
				txt = txt + ", " + keynames[k - 1];
			}
		}

		SetOverlayText( Lua.Sub( txt, 2 ) ); // string.sub(txt,2)
	}

	public override void OnRemove()
	{
		foreach ( var impulse in impulses ) // for _,impulse in ipairs(self.impulses) do
		{
			numpad.Remove( impulse );
		}

		base.OnRemove(); // BaseClass.OnRemove(self)
	}

	static object? On( Entity? pl, object?[] a ) // local function On( pl, ent, key )
	{
		var ent = (GmodWireNumpad)a[0]!; var key = (int)(double)a[1]!;
		return ent.NumpadActivate( key );
	}

	static object? Off( Entity? pl, object?[] a ) // local function Off( pl, ent, key )
	{
		var ent = (GmodWireNumpad)a[0]!; var key = (int)(double)a[1]!;
		return ent.NumpadDeactivate( key );
	}

	// ent:Setup(...) / ent:ReadCell / ent:WriteCell by name (WireLib.MakeWireEnt, the tool's update, the memory callers)
	public override bool Has( string name ) => name is "Setup" or "ReadCell" or "WriteCell" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		object? A( int i ) => args.Length > i ? args[i] : null;
		if ( name == "Setup" ) { Setup( A( 0 ), A( 1 ), A( 2 ) ); return null; }
		if ( name == "ReadCell" ) return ReadCell( System.Convert.ToDouble( A( 0 ) ) );
		if ( name == "WriteCell" ) return WriteCell( System.Convert.ToDouble( A( 0 ) ), A( 1 ) );
		return base.Call( name, args );
	}

	/// <summary>The file level after the ENT table: numpad.Register of WireNumpad_On / WireNumpad_Off, duplicator.RegisterEntityClass("gmod_wire_numpad", WireLib.MakeWireEnt, "Data", "toggle", "value_off", "value_on")</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_numpad", () => new GmodWireNumpad() );
		numpad.Register( "WireNumpad_On", On );
		numpad.Register( "WireNumpad_Off", Off );
		duplicator.RegisterEntityClass( "gmod_wire_numpad", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "toggle", "value_off", "value_on" );
	}
}
