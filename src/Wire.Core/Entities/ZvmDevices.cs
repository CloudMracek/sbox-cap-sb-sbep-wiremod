using System;
using System.Collections.Generic;
using Wire.Gates;
using Wire.Zvm;

namespace Wire.Entities;

/// <summary>Serial numbers as CPULib.GenerateSN: base + type*100000 (CPU 1, SPU 2, GPU 3, other 7) + date*1000000.</summary>
static class ZvmSerial
{
	static int counter = 12345;
	public static double Generate( string type, double date )
	{
		counter = (counter * 7 + 31) % 100000;
		int kind = type == "CPU" ? 1 : type == "SPU" ? 2 : type == "GPU" ? 3 : 7;
		return counter + kind * 100000 + date * 1000000;
	}
	public static string Overlay( string title, string? name, double serial )
		=> (string.IsNullOrEmpty( name ) ? title : name) + "\nS/N " + ((int)Math.Floor( serial / 100000 )).ToString( "D5" ) + ((int)(serial % 100000)).ToString( "D5" );
}

/// <summary>gmod_wire_cpu: the Zyelios CPU. The program runs in an interpreter (<see cref="ZvmMachine"/>), cycle-budgeted per think.</summary>
public class WireCpu : WireDevice
{
	public override string ClassName => "gmod_wire_cpu";
	public override string PrintName => "Wire ZCPU";
	public override string WireDebugName => "ZCPU";

	sealed class Machine : ZvmMachine
	{
		public WireCpu? Owner;
		public override void SignalError( double errorCode ) => Owner?.Out( "Error", errorCode );
		public override void SignalShutdown() { if ( Owner != null ) Owner.VMStopped = true; }
		public override double? ExternalRead( double address ) => Owner != null ? Owner.BusRead( address ) : base.ExternalRead( address );
		public override bool ExternalWrite( double address, double value ) => Owner != null ? Owner.BusWrite( address, value ) : base.ExternalWrite( address, value );
	}

	public ZvmMachine VM { get; }
	readonly Machine machine;
	public bool VMStopped;
	public double Clk = 1;
	public double Frequency = 2000;
	public string CpuName = "";
	public string ZvmExtensions = "";
	public string MemoryModel = "64krom";
	double prevTime;

	public WireCpu( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "MemBus", "IOBus", "Frequency", "Clk", "Reset", "Interrupt" } );
		WireLib.CreateOutputs( this, new[] { "Error" } );
		machine = new Machine { Owner = this, MemoryReadCycles = 2, MemoryWriteCycles = 2, ExternalReadCycles = 8, ExternalWriteCycles = 8 };
		VM = machine;
		VM.CpuType = 0;
		VM.SerialNo = ZvmSerial.Generate( "CPU", 0 );
		SetMemoryModel( "64krom" );
		VM.Reset();
		SetOverlayText( ZvmSerial.Overlay( "Zyelios CPU", null, VM.SerialNo ) );
		prevTime = World.CurTime;
	}

	// ---- memory model ----
	static readonly Dictionary<string, (int Ram, int Rom)> models = new()
	{
		["8k"] = (8192, 0), ["8krom"] = (8192, 8192), ["32k"] = (32768, 0), ["32krom"] = (32768, 32768),
		["64krom"] = (65536, 65536), ["64k"] = (65536, 0), ["128krom"] = (131072, 131072), ["128rom"] = (0, 131072),
		["128"] = (131072, 0), ["flat"] = (0, 0),
	};

	/// <summary>Picks RAM/ROM sizes by model name; "custom" takes <paramref name="ramBlocks"/> and <paramref name="romBlocks"/> of 128 words (each clamped to 0..1024).</summary>
	public void SetMemoryModel( string model, double ramBlocks = 0, double romBlocks = 0 )
	{
		int ram, rom;
		if ( model == "custom" ) { ram = (int)Math.Max( 0, Math.Min( 1024, Math.Floor( ramBlocks ) ) ) * 128; rom = (int)Math.Max( 0, Math.Min( 1024, Math.Floor( romBlocks ) ) ) * 128; }
		else if ( models.TryGetValue( model, out var m ) ) { ram = m.Ram; rom = m.Rom; }
		else { model = "64krom"; ram = 65536; rom = 65536; }
		MemoryModel = model;
		VM.RAMSize = ram;
		VM.ROMSize = rom;
	}

	// ---- buses ----
	double? BusRead( double address )
	{
		bool io = address < 0;
		var src = Inputs![io ? "IOBus" : "MemBus"].Src as IWireMemory;
		if ( src == null ) { VM.Interrupt( io ? 10 : 7, address ); return null; }
		if ( !src.HasReadCell ) { VM.Interrupt( 8, address ); return null; }
		var v = src.ReadCell( io ? -address - 1 : address - VM.RAMSize );
		if ( v == null ) VM.Interrupt( io ? 10 : 7, address );
		return v;
	}

	bool BusWrite( double address, double value )
	{
		bool io = address < 0;
		var src = Inputs![io ? "IOBus" : "MemBus"].Src as IWireMemory;
		if ( src == null ) { VM.Interrupt( io ? 10 : 7, address ); return false; }
		if ( !src.HasWriteCell ) { VM.Interrupt( 8, address ); return false; }
		if ( !src.WriteCell( io ? -address - 1 : address - VM.RAMSize, value ) ) { VM.Interrupt( io ? 10 : 7, address ); return false; }
		return true;
	}

	// ---- programming ----
	/// <summary>Reset, then burn <paramref name="data"/> into the ROM and RAM (the wire flasher / ZASM editor upload).</summary>
	public void FlashData( IReadOnlyList<double> data )
	{
		VM.Reset();
		VMStopped = false;
		for ( int i = 0; i < data.Count; i++ )
		{
			if ( i < VM.ROM.Length ) VM.ROM[i] = data[i];
			if ( i < VM.Memory.Length ) VM.Memory[i] = data[i];
		}
	}

	public void ResetVM()
	{
		VM.Reset();
		VMStopped = false;
		Out( "Error", 0.0 );
	}

	// ---- inputs ----
	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		double v = value is double d ? d : 0;
		switch ( name )
		{
			case "Frequency":
				if ( v >= 1 ) Frequency = Math.Floor( Math.Min( 1400000, v ) );
				break;
			case "Clk":
				Clk = v >= 1 ? 1 : 0;
				if ( Clk >= 1 ) VMStopped = false;
				break;
			case "Reset":
				if ( VM.R[ZvmMachine.HWDEBUG] != 0 )
				{
					VM.R[ZvmMachine.DBGSTATE] = Math.Floor( v );
					if ( v > 0 && v <= 1 ) ResetVM();
				}
				else if ( v >= 1 ) ResetVM();
				break;
			case "Interrupt":
				if ( v >= 32 && v < 256 && Clk >= 1 && !VMStopped ) VM.ExternalInterrupt( Math.Floor( v ) );
				break;
		}
	}

	// ---- running ----
	public override bool WantsThink => true;
	public override bool Think()
	{
		double now = World.CurTime;
		double dt = Math.Min( 1.0 / 30, now - prevTime );
		prevTime = now;
		if ( Clk >= 1 && !VMStopped && dt > 0 ) Run( dt );
		NextThink( now );
		return true;
	}

	/// <summary>One frame of the original's run loop: a cycle budget from the frequency, spent instruction by instruction.</summary>
	public void Run( double dt )
	{
		double cycles = Math.Max( 1, Math.Floor( Frequency * dt * 0.5 ) );
		VM.R[ZvmMachine.TIMERDT] = dt / cycles;
		while ( cycles > 0 && Clk >= 1 && !VMStopped && !VM.Idle )
		{
			double before = VM.R[ZvmMachine.TMR];
			VM.Step();
			cycles -= Math.Max( 1, VM.R[ZvmMachine.TMR] - before );
		}
		VM.R[ZvmMachine.TIMER] += dt;
		VM.Idle = false;
	}

	// ---- memory interface of the CPU as a device ----
	public override bool HasReadCell => true;
	public override bool HasWriteCell => true;
	public override double? ReadCell( double address ) => address >= 0 && address < VM.Memory.Length && Math.Floor( address ) == address ? VM.Memory[(int)address] : null;
	public override bool WriteCell( double address, double value )
	{
		if ( address < 0 || address >= VM.Memory.Length || Math.Floor( address ) != address ) return false;
		VM.Memory[(int)address] = value;
		return true;
	}

	public override Dictionary<string, object> Settings => new()
	{
		["SerialNo"] = VM.SerialNo, ["InternalRAMSize"] = (double)VM.RAMSize, ["InternalROMSize"] = (double)VM.ROMSize,
		["CPUName"] = CpuName, ["ZVMExtensions"] = ZvmExtensions, ["Memory"] = (double[])RomCopy(),
	};

	double[] RomCopy() { var r = new double[VM.ROM.Length]; Array.Copy( VM.ROM, r, r.Length ); return r; }

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
	{
		VM.SerialNo = Num( s, "SerialNo", 999999 );
		VM.RAMSize = (int)Math.Max( 0, Math.Min( 131072, Num( s, "InternalRAMSize", 65536 ) ) );
		VM.ROMSize = (int)Math.Max( 0, Math.Min( 131072, Num( s, "InternalROMSize", 65536 ) ) );
		CpuName = Str( s, "CPUName", "" );
		ZvmExtensions = Str( s, "ZVMExtensions", "" );
		VM.Reset();
		if ( s.TryGetValue( "Memory", out var m ) && m is double[] rom )
			for ( int i = 0; i < rom.Length && i < VM.ROM.Length; i++ ) { VM.ROM[i] = rom[i]; if ( i < VM.Memory.Length ) VM.Memory[i] = rom[i]; }
		SetOverlayText( ZvmSerial.Overlay( "Zyelios CPU", CpuName, VM.SerialNo ) );
	}
}

/// <summary>Common base of the ZGPU and ZSPU: a memory chip whose contents a client-side VM executes.</summary>
public abstract class WireZvmChip : WireDevice
{
	protected ZvmChipMachine Chip = null!;
	public double Clk = 1;
	public double SerialNo;
	public string ZvmExtensions = "";
	public int ChipType;
	int busScan = 65536;
	protected double PrevTime;
	protected bool ResetPending;

	protected WireZvmChip( WireWorld w ) : base( w )
	{
		WireLib.CreateOutputs( this, new[] { "Memory" } );
		PrevTime = w.CurTime;
	}

	protected void SetModel( string model, int defaultKb )
	{
		int kb = defaultKb;
		for ( int i = 6; i <= 11; i++ )
		{
			double size = Math.Pow( 2, i );
			if ( model == size + "k" ) { kb = (int)size; ChipType = 0; }
			else if ( model == size + "kc" ) { kb = (int)size; ChipType = 1; }
		}
		Chip.RAMSize = kb * 1024;
		Chip.Reset();
		InitCells();
	}

	protected virtual void InitCells() { Chip.Memory[ZvmChipMachine.CellFrequency] = 200000; Chip.Memory[ZvmChipMachine.CellClk] = Clk; }

	public override bool HasReadCell => true;
	public override bool HasWriteCell => true;

	public override double? ReadCell( double address )
	{
		address = Math.Floor( address );
		if ( address < 0 || address >= Chip.RAMSize ) return null;
		return Chip.Memory[(int)address];
	}

	public override bool WriteCell( double address, double value )
	{
		address = Math.Floor( address );
		if ( address < 0 || address >= Chip.RAMSize ) return false;
		Chip.Memory[(int)address] = value;
		if ( address == ZvmChipMachine.CellClk ) Clk = value >= 1 ? 1 : 0;
		else if ( address == ZvmChipMachine.CellReset && value >= 1 ) ResetPending = true;
		return true;
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		double v = value is double d ? d : 0;
		if ( name == "Clk" ) WriteCell( ZvmChipMachine.CellClk, v >= 1 ? 1 : 0 );
		else if ( name == "Reset" && v >= 1 ) WriteCell( ZvmChipMachine.CellReset, 1 );
	}

	/// <summary>Pulls IOBus ports into 63488+port and a 1024-word window of the MemBus into memory (rotating), as the original's Think.</summary>
	protected void ScanBuses()
	{
		if ( Inputs!.ContainsKey( "IOBus" ) && Inputs["IOBus"].Src is IWireMemory { HasReadCell: true } io )
			for ( int port = 0; port < 1024; port++ )
			{
				var v = io.ReadCell( port );
				if ( v != null && ReadCell( port + 63488 ) != v ) WriteCell( port + 63488, v.Value );
			}
		if ( Inputs.ContainsKey( "MemBus" ) && Inputs["MemBus"].Src is IWireMemory { HasReadCell: true } mem )
		{
			for ( int a = busScan; a < busScan + 1024; a++ )
			{
				var v = mem.ReadCell( a - 65536 );
				if ( v != null && ReadCell( a ) != v ) WriteCell( a, v.Value );
			}
			busScan += 1024;
			if ( busScan >= 131072 ) busScan = 65536;
		}
	}

	protected double FrameCycles( double dt )
	{
		double f = Math.Max( 1, Math.Min( 1200000, Chip.Memory[ZvmChipMachine.CellFrequency] ) );
		return Math.Max( 1, Math.Floor( f * dt * 0.5 ) );
	}

	public override bool WantsThink => true;

	public override Dictionary<string, object> Settings
	{
		get
		{
			var mem = new Dictionary<int, double>();
			for ( int i = 0; i < Chip.Memory.Length; i++ ) if ( Chip.Memory[i] != 0 ) mem[i] = Chip.Memory[i];
			return new() { ["SerialNo"] = SerialNo, ["RAMSize"] = (double)Chip.RAMSize, ["ChipType"] = (double)ChipType, ["Memory"] = mem, ["ZVMExtensions"] = ZvmExtensions };
		}
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
	{
		SerialNo = Num( s, "SerialNo", 999999 );
		Chip.RAMSize = (int)Math.Max( 0, Math.Min( 2097152, Num( s, "RAMSize", 65536 ) ) );
		ChipType = (int)Num( s, "ChipType", 0 );
		ZvmExtensions = Str( s, "ZVMExtensions", "" );
		Chip.Reset();
		if ( s.TryGetValue( "Memory", out var m ) && m is IReadOnlyDictionary<int, double> mem )
			foreach ( var kv in mem ) if ( kv.Key >= 0 && kv.Key < Chip.Memory.Length ) Chip.Memory[kv.Key] = kv.Value;
		if ( Chip.Memory.Length > ZvmChipMachine.CellFrequency && Chip.Memory[ZvmChipMachine.CellFrequency] == 0 ) Chip.Memory[ZvmChipMachine.CellFrequency] = 200000;
	}
}

/// <summary>gmod_wire_gpu: the ZGPU. Frames are executed by the interpreter and recorded as draw commands (<see cref="Frame"/>); no pixels are rasterised here.</summary>
public class WireGpu : WireZvmChip
{
	public override string ClassName => "gmod_wire_gpu";
	public override string PrintName => "Wire ZGPU";
	public override string WireDebugName => "ZGPU";

	public GpuMachine Gpu => (GpuMachine)Chip;
	/// <summary>Draw commands of the most recent frame.</summary>
	public IReadOnlyList<ZvmCommand> Frame => Gpu.Frame;
	public int FramesRun;

	public WireGpu( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Clk", "Reset", "IOBus", "MemBus", "VideoOut" } );
		Chip = new GpuMachine( 65536 );
		SerialNo = ZvmSerial.Generate( "GPU", 0 );
		Chip.SerialNo = SerialNo;
		SetModel( "64k", 64 );
	}

	public void SetMemoryModel( string model ) => SetModel( model, 64 );

	/// <summary>Writes a program (and data) into the GPU memory and resets it.</summary>
	public void Flash( IReadOnlyList<double> data )
	{
		for ( int i = 0; i < data.Count && i < Chip.Memory.Length; i++ ) Chip.Memory[i] = data[i];
		ResetPending = true;
	}

	public override bool Think()
	{
		ScanBuses();
		double now = World.CurTime;
		double dt = Math.Min( 1.0 / 30, now - PrevTime );
		PrevTime = now;
		if ( ResetPending ) { Chip.Reset(); Gpu.EntryPoint = 0; Chip.Memory[ZvmChipMachine.CellReset] = 0; ResetPending = false; }
		if ( Clk >= 1 && dt > 0 )
		{
			Gpu.FrameDt = dt;
			Gpu.RunFrame( (int)FrameCycles( Math.Max( dt, 0.001 ) * 20 ) );
			FramesRun++;
		}
		NextThink( now + 0.05 );
		return true;
	}
}

/// <summary>gmod_wire_spu: the ZSPU. The program drives 32 channels; sounds are made through the game's sound abstraction.</summary>
public class WireSpu : WireZvmChip
{
	public override string ClassName => "gmod_wire_spu";
	public override string PrintName => "Wire ZSPU";
	public override string WireDebugName => "ZSPU";

	public SpuMachine Spu => (SpuMachine)Chip;

	public WireSpu( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Clk", "Reset", "IOBus", "SoundOut" } );
		var m = new SpuMachine( 131072 );
		Chip = m;
		m.SoundFactory = path => GameEntity != null ? World.Game?.CreateSound( GameEntity, path ) : null;
		SerialNo = ZvmSerial.Generate( "SPU", 0 );
		Chip.SerialNo = SerialNo;
		SetModel( "128k", 128 );
	}

	public void Flash( IReadOnlyList<double> data )
	{
		for ( int i = 0; i < data.Count && i < Chip.Memory.Length; i++ ) Chip.Memory[i] = data[i];
		ResetPending = true;
	}

	public override bool Think()
	{
		ScanBuses();
		double now = World.CurTime;
		double dt = Math.Min( 1.0 / 30, now - PrevTime );
		PrevTime = now;
		if ( ResetPending ) { Chip.Reset(); Chip.Memory[ZvmChipMachine.CellReset] = 0; ResetPending = false; }
		if ( Clk >= 1 && dt > 0 )
		{
			Chip.R[ZvmMachine.TIMERDT] = dt;
			Spu.Run( (int)FrameCycles( dt ) );
		}
		NextThink( now );
		return true;
	}
}
