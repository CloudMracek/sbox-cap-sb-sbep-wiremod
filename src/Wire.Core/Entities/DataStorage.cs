using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Wire.Entities;

/// <summary>gmod_wire_data_store: eight values read and written by data transferers pointing at it.</summary>
public class WireDataStore : WireDevice
{
	public override string ClassName => "gmod_wire_data_store";
	public override string PrintName => "Wire Data Storer";
	public override string WireDebugName => "Data Store";

	public readonly Dictionary<string, double> Values = new() { ["A"] = 0, ["B"] = 0, ["C"] = 0, ["D"] = 0, ["E"] = 0, ["F"] = 0, ["G"] = 0, ["H"] = 0 };

	public WireDataStore( WireWorld w ) : base( w ) { }
}

/// <summary>gmod_wire_data_transferer: a beam that sends its eight values to the transferer (or, via a dish, its transmitter) or data store it points at.</summary>
public class WireDataTransferer : WireDevice
{
	public override string ClassName => "gmod_wire_data_transferer";
	public override string PrintName => "Wire Data Transferer";
	public override string WireDebugName => "Data Transferer";

	static readonly string[] Letters = { "A", "B", "C", "D", "E", "F", "G", "H" };
	public readonly Dictionary<string, double> Values = new();
	public bool Sending, Activated, DefaultZero = true, IgnoreZero;
	public double ActivateTime;
	/// <summary>The "BeamLength" network var.</summary>
	public double BeamLength = 25000;

	public WireDataTransferer( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Send", "Range", "A", "B", "C", "D", "E", "F", "G", "H" } );
		WireLib.CreateOutputs( this, Letters );
		foreach ( var l in Letters ) Values[l] = 0;
	}

	public void Setup( double? range, bool defaultZero, bool ignoreZero )
	{
		IgnoreZero = ignoreZero;
		DefaultZero = defaultZero;
		if ( range is { } r ) BeamLength = r;
	}

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		var v = (double)value;
		if ( iname == "Send" ) Sending = v > 0;
		else if ( iname == "Range" ) BeamLength = Math.Clamp( v, 0, 32000 );
		else Values[iname] = v;
	}

	public override bool WantsThink => true;
	public override bool Think()
	{
		NextThink( World.CurTime + 0.125 );
		if ( !Activated && DefaultZero ) foreach ( var l in Letters ) Out( l, 0.0 );
		else if ( World.CurTime > ActivateTime + 0.5 ) Activated = false;

		var me = GameEntity;
		if ( me == null ) return true;
		var start = me.GetPos();
		var tr = World.GameOrEmpty.TraceLine( new TraceData { Start = start, EndPos = start + me.GetUp() * BeamLength, Filter = new[] { me } } );
		var ent = tr.Entity;
		if ( ent is not { IsValid: true } )
		{
			me.SetColor( new WireColor( 255, 255, 255, 255 ) );
			return true;
		}
		me.SetColor( new WireColor( 0, 255, 0, 255 ) );
		var node = World.Game?.NodeOf( ent );
		if ( node is WireDataTransferer t ) foreach ( var l in Letters ) t.ReceiveValue( l, Values[l] );
		else if ( node is WireDataSatelliteDish dish )
		{
			if ( dish.Transmitter is { IsValid: true } tx ) foreach ( var l in Letters ) tx.ReceiveValue( l, Values[l] );
			else me.SetColor( new WireColor( 255, 0, 0, 255 ) );
		}
		else if ( node is WireDataStore store )
		{
			foreach ( var l in Letters ) Out( l, store.Values[l] );
			if ( Sending ) foreach ( var l in Letters ) store.Values[l] = InN( l );
		}
		else me.SetColor( new WireColor( 255, 255, 255, 255 ) );
		return true;
	}

	public void ReceiveValue( string output, double value )
	{
		Activated = true;
		ActivateTime = World.CurTime;
		if ( value != 0 || !IgnoreZero ) Out( output, value );
	}

	public override Dictionary<string, object> Settings => new() { ["Range"] = BeamLength, ["DefaultZero"] = DefaultZero, ["IgnoreZero"] = IgnoreZero };
	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( s.ContainsKey( "Range" ) ? Num( s, "Range", 0 ) : null, Flag( s, "DefaultZero", false ), Flag( s, "IgnoreZero", false ) );
}

/// <summary>gmod_wire_data_satellitedish: a dish linked to a data transferer; transferers aimed at the dish talk to that transmitter.</summary>
public class WireDataSatelliteDish : WireDevice
{
	public override string ClassName => "gmod_wire_data_satellitedish";
	public override string PrintName => "Wire Data Satellite Dish";
	public override string WireDebugName => "Satellite Dish";

	public WireDataTransferer? Transmitter;

	public WireDataSatelliteDish( WireWorld w ) : base( w ) => ShowOutput();

	public (bool Ok, string? Error) LinkEnt( WireNode? transmitter )
	{
		if ( transmitter is not { IsValid: true } || transmitter is not WireDataTransferer t )
			return (false, "Satellite Dishes can only be linked to Wire Data Transferers!");
		Transmitter = t;
		ShowOutput();
		return (true, null);
	}

	public bool UnlinkEnt()
	{
		Transmitter = null;
		ShowOutput();
		return true;
	}

	void ShowOutput() => SetOverlayText( Transmitter is { IsValid: true } ? "Linked" : "Unlinked" );
}

/// <summary>gmod_wire_extbus: eight memory inputs behind a control area (address map, device scan, data rate).</summary>
public class WireExtBus : WireDevice
{
	public override string ClassName => "gmod_wire_extbus";
	public override string PrintName => "Wire Extended Bus";
	public override string WireDebugName => "Extended Bus";

	public double DataRate, DataBytes, PerformRecursiveScan = 1, ControlDataSize = 32;
	public List<double> ControlData = new();
	public readonly WireNode?[] Memory = new WireNode?[8];
	public readonly double[] MemStart = new double[8], MemEnd = new double[8];
	int recursiveCounter;

	public WireExtBus( WireWorld w ) : base( w )
	{
		WireLib.CreateOutputs( this, new[] { "Memory" } );
		WireLib.CreateInputs( this, new[] { "Memory1", "Memory2", "Memory3", "Memory4", "Memory5", "Memory6", "Memory7", "Memory8" } );
		SetOverlayText( "Data rate: 0 bps" );
	}

	public override bool WantsThink => true;
	public override bool Think()
	{
		DataRate = DataBytes;
		DataBytes = 0;
		Out( "Memory", DataRate );
		SetOverlayText( "Data rate: " + T( Math.Floor( DataRate * 2 ) ) + " bps" );
		NextThink( World.CurTime + 0.5 );
		return true;
	}

	public override bool HasReadCell => true;
	public override bool HasWriteCell => true;

	public override double? ReadCell( double address )
	{
		address = Math.Floor( address );
		if ( address >= 0 && address < ControlDataSize )
		{
			if ( address < 16 ) return address % 2 == 0 ? MemStart[(int)(address / 2)] : MemEnd[(int)((address - 1) / 2)];
			if ( address == 16 ) return ControlDataSize;
			if ( address == 18 ) return DataRate;
			if ( address == 20 ) return PerformRecursiveScan;
			if ( address >= 32 ) { int k = (int)(address - 32); return k < ControlData.Count ? ControlData[k] : 0; }
			return 0;
		}
		for ( int i = 0; i < 8; i++ )
		{
			if ( address - ControlDataSize >= MemStart[i] && address - ControlDataSize <= MemEnd[i] )
			{
				if ( Memory[i] != null )
				{
					if ( Memory[i] is Gates.IWireMemory m && m.HasReadCell )
					{
						DataBytes++;
						return m.ReadCell( address - ControlDataSize - MemStart[i] ) ?? 0;
					}
				}
				else return 0;
			}
		}
		return null;
	}

	static readonly Dictionary<string, double> DeviceType = new()
	{
		["gmod_wire_extbus"] = 2, ["gmod_wire_addressbus"] = 3, ["gmod_wire_cpu"] = 4, ["gmod_wire_gpu"] = 5, ["gmod_wire_spu"] = 6,
		["gmod_wire_hdd"] = 7, ["gmod_wire_dhdd"] = 8, ["gmod_wire_datarate"] = 9, ["gmod_wire_cd_ray"] = 10, ["gmod_wire_consolescreen"] = 11,
		["gmod_wire_digitalscreen"] = 12, ["gmod_wire_dataplug"] = 13, ["gmod_wire_datasocket"] = 14, ["gmod_wire_keyboard"] = 15,
		["gmod_wire_oscilloscope"] = 16, ["gmod_wire_soundemitter"] = 17, ["gmod_wire_value"] = 18, ["gmod_wire_dataport"] = 19, ["gmod_wire_gate"] = 20,
	};

	/// <summary>The typed device behind a Lua-shaped Src entity (a translated device's entity or the proxy of a typed one).</summary>
	static WireNode? NodeOf( WireWorld w, Wire.Gmod.Entity? e ) => e switch { TypedDeviceEntity t => t.Node, BaseWireEntity b => WireEntHost.For( w ).OwnerOf( b ), _ => null };

	static WireNode? MemorySrc( WireNode? n ) => n?.Inputs != null && n.Inputs.TryGetValue( "Memory", out var i ) ? i.Src : null;

	void GetDeviceInfo( WireNode dev )
	{
		double type = DeviceType.TryGetValue( dev.ClassName, out var t ) ? t : 1;
		if ( dev is WirePlug { Socket: { } sock } )
		{
			if ( MemorySrc( sock ) is { } src ) GetDeviceInfo( src ); else ControlData.Add( 14 );
			return;
		}
		if ( dev is WireSocket { Plug: { } plug } )
		{
			if ( MemorySrc( plug ) is { } src ) GetDeviceInfo( src ); else ControlData.Add( 13 );
			return;
		}
		ControlData.Add( type );
		if ( PerformRecursiveScan >= 1 )
		{
			recursiveCounter++;
			if ( recursiveCounter < 256 && (dev.ClassName == "gmod_wire_addressbus" || dev.ClassName == "gmod_wire_extbus") )
			{
				if ( dev is WireExtBus eb )
					for ( int i = 0; i < 8; i++ ) { if ( eb.Memory[i] is { } m ) GetDeviceInfo( m ); else ControlData.Add( 0 ); }
				else if ( dev is WireEntDevice { Scripted: GmodWireAddressbus ab } )
					for ( int i = 0; i < 8; i++ ) { if ( i < 4 && NodeOf( dev.World, ab.Memory[i] ) is { } m ) GetDeviceInfo( m ); else ControlData.Add( 0 ); }
			}
		}
	}

	public override bool WriteCell( double address, double value )
	{
		address = Math.Floor( address );
		if ( address >= 0 && address < ControlDataSize )
		{
			if ( address < 16 )
			{
				if ( address % 2 == 0 ) MemStart[(int)(address / 2)] = Math.Floor( value );
				else MemEnd[(int)((address - 1) / 2)] = Math.Floor( value );
			}
			else if ( address == 16 ) ControlDataSize = Math.Max( 32, Math.Floor( value ) );
			else if ( address == 17 )
			{
				recursiveCounter = 0;
				ControlData = new();
				for ( int i = 0; i < 8; i++ ) { if ( Memory[i] is { } m ) GetDeviceInfo( m ); else ControlData.Add( 0 ); }
			}
			else if ( address == 20 ) PerformRecursiveScan = value;
			return true;
		}
		bool res = false;
		for ( int i = 0; i < 8; i++ )
		{
			if ( address - ControlDataSize >= MemStart[i] && address - ControlDataSize <= MemEnd[i] )
			{
				if ( Memory[i] is Gates.IWireMemory { HasWriteCell: true } m ) m.WriteCell( address - ControlDataSize - MemStart[i], value );
				DataBytes++;
				res = true;
			}
		}
		return res;
	}

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		for ( int i = 0; i < 8; i++ ) if ( iname == "Memory" + (i + 1) ) Memory[i] = Inputs![iname].Src;
	}
}
