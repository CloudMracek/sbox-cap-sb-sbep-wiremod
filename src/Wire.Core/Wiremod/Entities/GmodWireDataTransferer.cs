using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_data_transferer.lua, whole, in the order of the Lua file.

public class GmodWireDataTransferer : BaseWireEntity, ITracerBeam
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireDataTransferer()
	{
		PrintName = "Wire Data Transferer";
		WantsTranslucency = true;
		WireDebugName = "Data Transferer";
	}

	public override void SetupDataTables()
	{
		NetworkVar( "Float", 0, "BeamLength" );
	}

	/// <summary>The accessors self:NetworkVar( "Float", 0, "BeamLength" ) makes.</summary>
	public double GetBeamLength() => (double)(GetNetworkVar( "BeamLength" ) ?? 0.0);
	public void SetBeamLength( double v ) => SetNetworkVar( "BeamLength", v );
	/// <summary>What Wire_DrawTracerBeam asks the entity table for (GetBeamLength(beam_num)).</summary>
	double ITracerBeam.GetBeamLength( double beam_num ) => GetBeamLength();

	// if CLIENT then return end -- No more client

	public bool Sending, Activated, DefaultZero, IgnoreZero;
	public double ActivateTime;
	/// <summary>self.Values</summary>
	public Dictionary<string, object?> Values = null!;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		Inputs = Wire_CreateInputs( this, new[] { "Send", "Range", "A", "B", "C", "D", "E", "F", "G", "H" } );
		Outputs = Wire_CreateOutputs( this, new[] { "A", "B", "C", "D", "E", "F", "G", "H" } );
		Sending = false;
		Activated = false;
		ActivateTime = 0;
		DefaultZero = true;
		IgnoreZero = false;
		Values = new Dictionary<string, object?>();
		Values["A"] = 0.0;
		Values["B"] = 0.0;
		Values["C"] = 0.0;
		Values["D"] = 0.0;
		Values["E"] = 0.0;
		Values["F"] = 0.0;
		Values["G"] = 0.0;
		Values["H"] = 0.0;

		SetBeamLength( 25000 );
	}

	public void Setup( object? Range, object? DefaultZero, object? IgnoreZero )
	{
		this.IgnoreZero = Lua.Truthy( IgnoreZero );
		this.DefaultZero = Lua.Truthy( DefaultZero );
		if ( Lua.Truthy( Range ) ) SetBeamLength( System.Convert.ToDouble( Range ) );
	}

	public override void TriggerInput( string iname, object? value )
	{
		var v = Lua.ToNumber( value ) ?? 0;
		if ( iname == "Send" )
		{
			Sending = v > 0;
		}
		else if ( iname == "Range" )
		{
			SetBeamLength( math.Clamp( v, 0, 32000 ) );
		}
		else
		{
			Values[iname] = value;
		}
	}

	/// <summary>self.Inputs[name].Value</summary>
	object? InputValue( string name ) => ((Dictionary<string, object?>)Inputs![name]!)["Value"];

	public override bool Think()
	{
		NextThink( CurTime() + 0.125 );
		if ( Activated == false && DefaultZero )
		{
			Wire_TriggerOutput( this, "A", 0.0 );
			Wire_TriggerOutput( this, "B", 0.0 );
			Wire_TriggerOutput( this, "C", 0.0 );
			Wire_TriggerOutput( this, "D", 0.0 );
			Wire_TriggerOutput( this, "E", 0.0 );
			Wire_TriggerOutput( this, "F", 0.0 );
			Wire_TriggerOutput( this, "G", 0.0 );
			Wire_TriggerOutput( this, "H", 0.0 );
		}
		else
		{
			if ( CurTime() > ActivateTime + 0.5 )
			{
				Activated = false;
			}
		}

		var vStart = GetPos();
		var vForward = GetUp();

		var trace = new Trace();
		trace.start = vStart;
		trace.endpos = vStart + (vForward * GetBeamLength());
		trace.filter = new List<Entity> { this };
		var tr = util.TraceLine( trace );

		var ent = tr.Entity;

		if ( !IsValid( ent ) )
		{
			SetColor( new WireColor( 255, 255, 255, 255 ) );
			return true;
		}

		SetColor( new WireColor( 0, 255, 0, 255 ) );

		if ( ent!.GetClass() == "gmod_wire_data_transferer" )
		{
			ent.Call( "ReceiveValue", "A", Values["A"] );
			ent.Call( "ReceiveValue", "B", Values["B"] );
			ent.Call( "ReceiveValue", "C", Values["C"] );
			ent.Call( "ReceiveValue", "D", Values["D"] );
			ent.Call( "ReceiveValue", "E", Values["E"] );
			ent.Call( "ReceiveValue", "F", Values["F"] );
			ent.Call( "ReceiveValue", "G", Values["G"] );
			ent.Call( "ReceiveValue", "H", Values["H"] );
		}
		else if ( ent.GetClass() == "gmod_wire_data_satellitedish" )
		{
			var Transmitter = ent["Transmitter"] as Entity;
			if ( IsValid( Transmitter ) )
			{
				Transmitter!.Call( "ReceiveValue", "A", Values["A"] );
				Transmitter.Call( "ReceiveValue", "B", Values["B"] );
				Transmitter.Call( "ReceiveValue", "C", Values["C"] );
				Transmitter.Call( "ReceiveValue", "D", Values["D"] );
				Transmitter.Call( "ReceiveValue", "E", Values["E"] );
				Transmitter.Call( "ReceiveValue", "F", Values["F"] );
				Transmitter.Call( "ReceiveValue", "G", Values["G"] );
				Transmitter.Call( "ReceiveValue", "H", Values["H"] );
			}
			else
			{
				SetColor( new WireColor( 255, 0, 0, 255 ) );
			}
		}
		else if ( ent.GetClass() == "gmod_wire_data_store" )
		{
			var storeValues = (Dictionary<string, object?>)ent["Values"]!;
			Wire_TriggerOutput( this, "A", storeValues["A"] );
			Wire_TriggerOutput( this, "B", storeValues["B"] );
			Wire_TriggerOutput( this, "C", storeValues["C"] );
			Wire_TriggerOutput( this, "D", storeValues["D"] );
			Wire_TriggerOutput( this, "E", storeValues["E"] );
			Wire_TriggerOutput( this, "F", storeValues["F"] );
			Wire_TriggerOutput( this, "G", storeValues["G"] );
			Wire_TriggerOutput( this, "H", storeValues["H"] );
			if ( Sending )
			{
				storeValues["A"] = InputValue( "A" );
				storeValues["B"] = InputValue( "B" );
				storeValues["C"] = InputValue( "C" );
				storeValues["D"] = InputValue( "D" );
				storeValues["E"] = InputValue( "E" );
				storeValues["F"] = InputValue( "F" );
				storeValues["G"] = InputValue( "G" );
				storeValues["H"] = InputValue( "H" );
			}
		}
		else
		{
			SetColor( new WireColor( 255, 255, 255, 255 ) );
		}
		return true;
	}

	public void ReceiveValue( string output, object? value )
	{
		Activated = true;
		ActivateTime = CurTime();
		if ( (Lua.ToNumber( value ) ?? 0) != 0 || !IgnoreZero )
		{
			Wire_TriggerOutput( this, output, value );
		}
	}

	// ent:Setup(...) / ent:ReceiveValue by name (WireLib.MakeWireEnt, the tool's update, the other transferers)
	public override bool Has( string name ) => name is "Setup" or "ReceiveValue" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		object? A( int i ) => i < args.Length ? args[i] : null;
		if ( name == "Setup" ) { Setup( A( 0 ), A( 1 ), A( 2 ) ); return null; }
		if ( name == "ReceiveValue" ) { ReceiveValue( (string)args[0]!, A( 1 ) ); return null; }
		return base.Call( name, args );
	}

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_data_transferer", WireLib.MakeWireEnt, "Data", "Range", "DefaultZero", "IgnoreZero")</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_data_transferer", () => new GmodWireDataTransferer() );
		duplicator.RegisterEntityClass( "gmod_wire_data_transferer", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "Range", "DefaultZero", "IgnoreZero" );
	}
}
