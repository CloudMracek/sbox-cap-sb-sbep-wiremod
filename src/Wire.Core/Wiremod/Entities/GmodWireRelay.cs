using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodGlobals;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_relay.lua, whole, in the order of the Lua file.

public class GmodWireRelay : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireRelay()
	{
		PrintName = "Wire Relay";
		WireDebugName = "Relay";
		// ENT.Author = "tad2020" (the shim keeps no Author)
	}

	// if CLIENT then return end -- No more client

	/// <summary>self.Value, self.Last, self.outputs (1-based in the Lua: Value[p] is Value[p - 1] here), the fields the duplicator saves, self.selinput.</summary>
	public List<double> Value = null!;
	public Dictionary<string, double> Last = null!;
	public List<string> outputs = null!;
	public object? keygroup1 { get => this["keygroup1"]; set => this["keygroup1"] = value; }
	public object? keygroup2 { get => this["keygroup2"]; set => this["keygroup2"] = value; }
	public object? keygroup3 { get => this["keygroup3"]; set => this["keygroup3"] = value; }
	public object? keygroup4 { get => this["keygroup4"]; set => this["keygroup4"] = value; }
	public object? keygroup5 { get => this["keygroup5"]; set => this["keygroup5"] = value; }
	public object? keygroupoff { get => this["keygroupoff"]; set => this["keygroupoff"] = value; }
	public object? toggle { get => this["toggle"]; set => this["toggle"] = value; }
	public object? normclose { get => this["normclose"]; set => this["normclose"] = value; }
	public object? poles { get => this["poles"]; set => this["poles"] = value; }
	public object? throws { get => this["throws"]; set => this["throws"] = value; }
	public object? nokey { get => this["nokey"]; set => this["nokey"] = value; }
	public double selinput;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		Value = new List<double>(); // stores current output value
		Last = new Dictionary<string, double>(); // stores last input value for each input

		Inputs = Wire_CreateInputs( this, new[] { "1A", "2A", "Switch" } );
		Outputs = Wire_CreateOutputs( this, new[] { "A" } );
	}

	public void Setup( object? keygroup1, object? keygroup2, object? keygroup3, object? keygroup4, object? keygroup5, object? keygroupoff, object? toggle, object? normclose, object? poles, object? throws, object? nokey )
	{
		var outpoles = new[] { "A", "B", "C", "D", "E", "F", "G", "H" }; // output names

		// Clamp
		var throwsN = Lua.ToNumber( throws ) ?? 0;
		var polesN = Lua.ToNumber( poles ) ?? 0;
		throwsN = throwsN > 10 ? 10 : throwsN;
		polesN = polesN > outpoles.Length ? outpoles.Length : polesN;

		var inputs = new List<string>(); //wont need this outside setup

		outputs = new List<string>(); //need to rebuild output names

		this.keygroup1 = keygroup1;
		this.keygroup2 = keygroup2;
		this.keygroup3 = keygroup3;
		this.keygroup4 = keygroup4;
		this.keygroup5 = keygroup5;
		this.keygroupoff = keygroupoff;
		this.toggle = toggle;
		this.normclose = Lua.Truthy( normclose ) ? normclose : 0.0; // normclose or 0
		selinput = Lua.ToNumber( this.normclose ) ?? 0; // normclose or 0
		this.poles = polesN;
		this.throws = throwsN;
		this.nokey = nokey;

		//build inputs and putputs, init all nil values
		for ( var p = 1; p <= polesN; p++ )
		{
			outputs.Add( outpoles[p - 1] ); // self.outputs[p] = outpoles[p]
			if ( Value.Count < p ) Value.Add( 0 ); // self.Value[p] = self.Value[p] or 0
			for ( var t = 1; t <= throwsN; t++ )
			{
				//inputs[ p * self.poles + t ] = t .. outpoles[p]
				inputs.Add( Lua.Num( t ) + outpoles[p - 1] );
				var key = Lua.Num( t ) + outpoles[p - 1];
				if ( !Last.ContainsKey( key ) ) Last[key] = 0; // self.Last[...] = self.Last[...] or 0
			}
		}
		//add switch input to end of input list
		inputs.Add( "Switch" );

		Wire_AdjustInputs( this, inputs );
		Wire_AdjustOutputs( this, outputs );

		//set the switch to its new normal state
		Switch( Lua.ToNumber( normclose ) ?? 0 );

		if ( !Lua.Truthy( nokey ) )
		{
			var pl = GetPlayer();
			if ( Lua.Truthy( keygroupoff ) )
			{
				numpad.OnDown( pl, Lua.ToNumber( keygroupoff ) ?? double.NaN, "WireRelay_On", this, 0.0 );
				numpad.OnUp( pl, Lua.ToNumber( keygroupoff ) ?? double.NaN, "WireRelay_Off", this, 0.0 );
			}
			if ( Lua.Truthy( keygroup1 ) )
			{
				numpad.OnDown( pl, Lua.ToNumber( keygroup1 ) ?? double.NaN, "WireRelay_On", this, 1.0 );
				numpad.OnUp( pl, Lua.ToNumber( keygroup1 ) ?? double.NaN, "WireRelay_Off", this, 1.0 );
			}
			if ( Lua.Truthy( keygroup2 ) )
			{
				numpad.OnDown( pl, Lua.ToNumber( keygroup2 ) ?? double.NaN, "WireRelay_On", this, 2.0 );
				numpad.OnUp( pl, Lua.ToNumber( keygroup2 ) ?? double.NaN, "WireRelay_Off", this, 2.0 );
			}
			if ( Lua.Truthy( keygroup3 ) )
			{
				numpad.OnDown( pl, Lua.ToNumber( keygroup3 ) ?? double.NaN, "WireRelay_On", this, 3.0 );
				numpad.OnUp( pl, Lua.ToNumber( keygroup3 ) ?? double.NaN, "WireRelay_Off", this, 3.0 );
			}
			if ( Lua.Truthy( keygroup4 ) )
			{
				numpad.OnDown( pl, Lua.ToNumber( keygroup4 ) ?? double.NaN, "WireRelay_On", this, 4.0 );
				numpad.OnUp( pl, Lua.ToNumber( keygroup4 ) ?? double.NaN, "WireRelay_Off", this, 4.0 );
			}
			if ( Lua.Truthy( keygroup5 ) )
			{
				numpad.OnDown( pl, Lua.ToNumber( keygroup5 ) ?? double.NaN, "WireRelay_On", this, 5.0 );
				numpad.OnUp( pl, Lua.ToNumber( keygroup5 ) ?? double.NaN, "WireRelay_Off", this, 5.0 );
			}
		}
	}

	public override void TriggerInput( string iname, object? value )
	{
		var v = Lua.ToNumber( value ) ?? 0;
		if ( iname == "Switch" )
		{
			if ( System.Math.Abs( v ) >= 0 && System.Math.Abs( v ) <= (Lua.ToNumber( throws ) ?? 0) )
			{
				Switch( System.Math.Abs( v ) );
			}
		}
		else
		{
			Last[iname] = v; // value or 0
			Switch( selinput );
		}
	}

	public bool Switch( double mul )
	{
		if ( !IsValid() ) return false;
		selinput = mul;
		for ( var p = 1; p <= outputs.Count; p++ ) // for p,v in ipairs(self.outputs) do
		{
			var v = outputs[p - 1];
			Value[p - 1] = Last.GetValueOrDefault( Lua.Num( mul ) + v ); // self.Last[ mul .. v ] or 0
			Wire_TriggerOutput( this, v, Value[p - 1] );
		}
		ShowOutput();
		return true;
	}

	public void ShowOutput()
	{
		var txt = Lua.Num( Lua.ToNumber( poles ) ?? 0 ) + "P" + Lua.Num( Lua.ToNumber( throws ) ?? 0 ) + "T ";
		if ( selinput == 0 )
		{
			txt = txt + "Sel: off";
		}
		else
		{
			txt = txt + "Sel: " + Lua.Num( selinput );
		}

		for ( var p = 1; p <= outputs.Count; p++ ) // for p,v in ipairs(self.outputs) do
		{
			txt = txt + "\n" + outputs[p - 1] + ": " + Lua.Num( Value[p - 1] );
		}

		SetOverlayText( txt );
	}

	public bool InputActivate( double mul )
	{
		if ( Lua.Truthy( toggle ) && selinput == mul ) //only toggle for the same key
		{
			return Switch( Lua.ToNumber( normclose ) ?? 0 );
		}
		else
		{
			return Switch( mul );
		}
	}

	public bool InputDeactivate( double mul )
	{
		if ( Lua.Truthy( toggle ) ) return true;
		return Switch( Lua.ToNumber( normclose ) ?? 0 );
	}

	static object? On( Entity? pl, object?[] a ) // local function On( pl, ent, mul )
	{
		var ent = (GmodWireRelay)a[0]!; var mul = (double)a[1]!;
		if ( !ent.IsValid() ) return false;
		return ent.InputActivate( mul );
	}

	static object? Off( Entity? pl, object?[] a ) // local function Off( pl, ent, mul )
	{
		var ent = (GmodWireRelay)a[0]!; var mul = (double)a[1]!;
		if ( !ent.IsValid() ) return false;
		return ent.InputDeactivate( mul );
	}

	// ent:Setup(...) by name (WireLib.MakeWireEnt, the tool's update)
	public override bool Has( string name ) => name == "Setup" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		object? A( int i ) => args.Length > i ? args[i] : null;
		if ( name == "Setup" ) { Setup( A( 0 ), A( 1 ), A( 2 ), A( 3 ), A( 4 ), A( 5 ), A( 6 ), A( 7 ), A( 8 ), A( 9 ), A( 10 ) ); return null; }
		return base.Call( name, args );
	}

	/// <summary>The file level after the ENT table: numpad.Register of WireRelay_On / WireRelay_Off, duplicator.RegisterEntityClass("gmod_wire_relay", WireLib.MakeWireEnt, "Data", "keygroup1" ... "nokey")</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_relay", () => new GmodWireRelay() );
		numpad.Register( "WireRelay_On", On );
		numpad.Register( "WireRelay_Off", Off );
		duplicator.RegisterEntityClass( "gmod_wire_relay", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "keygroup1", "keygroup2", "keygroup3", "keygroup4", "keygroup5", "keygroupoff", "toggle", "normclose", "poles", "throws", "nokey" );
	}
}
