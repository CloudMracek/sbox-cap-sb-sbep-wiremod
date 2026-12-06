using System;
using System.Collections.Generic;
using Wire.Gates;

namespace Wire.Entities;

/// <summary>Helpers for devices that forward hi-speed memory access to the entity wired into one of their inputs.</summary>
static class WireMem
{
	/// <summary>self.Inputs[name].Src when it has the given hi-speed method, else null.</summary>
	public static IWireMemory? Src( WireNode d, string input ) => d.Inputs != null && d.Inputs.TryGetValue( input, out var i ) ? i.Src as IWireMemory : null;
}

/// <summary>gmod_wire_dataport: eight memory cells that appear as inputs (read side) and outputs (written side).</summary>
public class WireDataPort : WireDevice
{
	public override string ClassName => "gmod_wire_dataport";
	public override string PrintName => "Wire Data Port";
	public override string WireDebugName => "DataPort";

	static readonly string[] Names = { "Port0", "Port1", "Port2", "Port3", "Port4", "Port5", "Port6", "Port7" };
	readonly double[] ports = new double[8];
	readonly double?[] outPorts = new double?[8];

	public WireDataPort( WireWorld w ) : base( w )
	{
		WireLib.CreateOutputs( this, Names );
		WireLib.CreateInputs( this, Names );
		NextThink( w.CurTime );
	}

	public override bool WantsThink => true;
	public override bool Think()
	{
		for ( int i = 0; i < 8; i++ )
			if ( outPorts[i] is { } v ) { Out( Names[i], v ); outPorts[i] = null; }
		NextThink( World.CurTime );
		return true;
	}

	public override bool HasReadCell => true;
	public override bool HasWriteCell => true;
	public override double? ReadCell( double address )
	{
		address = Math.Floor( address );
		return address >= 0 && address <= 7 ? ports[(int)address] : null;
	}
	public override bool WriteCell( double address, double value )
	{
		address = Math.Floor( address );
		if ( address >= 0 && address <= 7 ) { outPorts[(int)address] = value; return true; }
		return false;
	}
	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		for ( int i = 0; i < 8; i++ ) if ( iname == Names[i] ) ports[i] = (double)value;
	}
}

/// <summary>gmod_wire_datarate: forwards hi-speed access to the wired memory and meters wire and hi-speed traffic.</summary>
public class WireDataRate : WireDevice
{
	public override string ClassName => "gmod_wire_datarate";
	public override string PrintName => "Wire Data Transferrer";
	public override string WireDebugName => "DataTransfer";

	IWireMemory? memory;
	double smooth = 0.1, interval = 0.25;
	double wRate, wBytes, hRate, hBytes;

	public WireDataRate( WireWorld w ) : base( w )
	{
		WireLib.CreateOutputs( this, new[] { "Output", "HiSpeed_DataRate", "Wire_DataRate" } );
		WireLib.CreateInputs( this, new[] { "Input", "Smooth", "Interval" } );
		SetOverlayText( "Hi-Speed data rate: 0 bps\nWire data rate: 0 bps" );
	}

	public override bool WantsThink => true;
	public override bool Think()
	{
		wRate = (wRate * (2 - smooth) + wBytes * (1 / interval) * smooth) / 2;
		wBytes = 0;
		hRate = (hRate * (2 - smooth) + hBytes * (1 / interval) * smooth) / 2;
		hBytes = 0;
		Out( "HiSpeed_DataRate", hRate );
		Out( "Wire_DataRate", wRate );
		SetOverlayText( "Hi-Speed data rate: " + T( Math.Floor( hRate ) ) + " bps\nWire data rate: " + T( Math.Floor( wRate ) ) + " bps" );
		NextThink( World.CurTime + interval );
		return true;
	}

	/// <summary>memory.LatchStore when the source is a gate holding a table there.</summary>
	static Dictionary<double, object>? Latch( IWireMemory m ) => m is Gates.WireGate g ? g["LatchStore"] as Dictionary<double, object> : null;

	public override bool HasReadCell => true;
	public override bool HasWriteCell => true;

	public override double? ReadCell( double address )
	{
		address = Math.Floor( address );
		if ( memory is { } m )
		{
			if ( Latch( m ) is { } ls && Gates.G.TGet( ls, address ) is double lv ) { hBytes++; return lv; }
			if ( m.HasReadCell ) { hBytes++; return m.ReadCell( address ) ?? 0; }
		}
		return null;
	}

	public override bool WriteCell( double address, double value )
	{
		address = Math.Floor( address );
		if ( memory is { } m )
		{
			if ( Latch( m ) is { } ls && Gates.G.TGet( ls, address ) != null ) { Gates.G.TSet( ls, address, value ); hBytes++; return true; }
			if ( m.HasWriteCell ) { var res = m.WriteCell( address, value ); hBytes++; return res; }
		}
		return false;
	}

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		var d = (double)value;
		if ( iname == "Input" )
		{
			memory = Inputs!["Input"].Src as IWireMemory;
			wBytes++;
			Out( "Output", d );
		}
		else if ( iname == "Smooth" ) smooth = 2 * (1 - Math.Clamp( d, 0, 1 ));
		else if ( iname == "Interval" ) interval = Math.Clamp( d, 0.1, 2 );
	}
}
