using System.Linq;
using Wire;
using Wire.Entities;
using Wire.Zvm;
using Xunit;

namespace Wire.Tests.Entities;

public class ZvmTests
{
	static (WireWorld W, FakeWorld F) Mk()
	{
		var f = new FakeWorld();
		return (new WireWorld { Game = f }, f);
	}

	static double[] Asm( string src )
	{
		var r = ZvmAssembler.Assemble( src );
		Assert.True( r.Ok, string.Join( "; ", r.Errors ) );
		return r.Code;
	}

	static WireCpu Cpu( WireWorld w, string src )
	{
		var cpu = new WireCpu( w ) { Frequency = 1400000 };
		cpu.FlashData( Asm( src ) );
		return cpu;
	}

	static void RunFrames( WireCpu cpu, int n = 3 ) { for ( int i = 0; i < n; i++ ) cpu.Run( 1.0 / 30 ); }

	[Fact]
	public void AssemblerReportsErrorsWithLineNumbers()
	{
		var r = ZvmAssembler.Assemble( "mov eax, 1\nfoo eax\nadd eax\nmov eax, nowhere\n" );
		Assert.False( r.Ok );
		Assert.Contains( r.Errors, e => e.StartsWith( "line 2" ) && e.Contains( "foo" ) );
		Assert.Contains( r.Errors, e => e.StartsWith( "line 3" ) );
	}

	[Fact]
	public void AssemblerEncodesLabelsAndDirectives()
	{
		var r = ZvmAssembler.Assemble( "jmp skip\ndata: db 7, 8, \"A\"\nskip: mov eax, #data // comment\n/* block */ end" );
		Assert.True( r.Ok, string.Join( ";", r.Errors ) );
		Assert.Equal( 3, (int)r.Labels["data"] ); // jmp = opcode, rm byte, immediate
		Assert.Equal( new double[] { 7, 8, 65 }, r.Code.Skip( 3 ).Take( 3 ).ToArray() );
	}

	[Fact]
	public void SumLoopProgramRunsOnTheCpuEntity()
	{
		var (w, _) = Mk();
		var cpu = Cpu( w, @"
			mov eax, 0
			mov ecx, 10
		again:
			add eax, ecx
			loop again
			mov #100, eax
			end" );
		Assert.Equal( "gmod_wire_cpu", cpu.ClassName );
		RunFrames( cpu );
		Assert.Equal( 55.0, cpu.VM.Memory[100] );
		Assert.True( cpu.VMStopped ); // END is a shutdown in the basic interrupt mode
	}

	[Fact]
	public void CallReturnAndStackWork()
	{
		var (w, _) = Mk();
		var cpu = Cpu( w, @"
			mov eax, 3
			call square
			mov #200, eax
			push 11
			push 22
			pop ebx
			pop ecx
			mov #201, ebx
			mov #202, ecx
			end
		square:
			mul eax, eax
			ret" );
		RunFrames( cpu );
		Assert.Equal( 9.0, cpu.VM.Memory[200] );
		Assert.Equal( 22.0, cpu.VM.Memory[201] );
		Assert.Equal( 11.0, cpu.VM.Memory[202] );
	}

	[Fact]
	public void SegmentPrefixesAndRegisterOffsets()
	{
		var (w, _) = Mk();
		var cpu = Cpu( w, @"
			mov es, 100
			mov #105, 42
			mov eax, es:#5
			mov ebx, 3
			mov ecx, #ebx+102
			mov edx, ebx+10
			end" );
		RunFrames( cpu );
		Assert.Equal( 42.0, cpu.VM.R[ZvmMachine.EAX] );
		Assert.Equal( 42.0, cpu.VM.R[ZvmMachine.ECX] );
		Assert.Equal( 13.0, cpu.VM.R[ZvmMachine.EDX] );
	}

	[Fact]
	public void FloatingPointAndComparisonJumps()
	{
		var (w, _) = Mk();
		var cpu = Cpu( w, @"
			mov eax, 7
			cmp eax, 5
			jg bigger
			mov #10, 0
			end
		bigger:
			mov #10, 1
			mov ebx, 1.5
			mul ebx, 4
			fsin ecx, 0
			mod eax, 4
			end" );
		RunFrames( cpu );
		Assert.Equal( 1.0, cpu.VM.Memory[10] );
		Assert.Equal( 6.0, cpu.VM.R[ZvmMachine.EBX] );
		Assert.Equal( 3.0, cpu.VM.R[ZvmMachine.EAX] );
		Assert.Equal( 0.0, cpu.VM.R[ZvmMachine.ECX] );
	}

	[Fact]
	public void DivisionByZeroRaisesInterrupt3AndSkipsTheWrite()
	{
		var (w, _) = Mk();
		var cpu = Cpu( w, "mov eax, 8\nmov ebx, 0\ndiv eax, ebx\nend" );
		cpu.VM.LogInterrupts = true;
		RunFrames( cpu );
		Assert.Contains( cpu.VM.InterruptLog, i => i.No == 3 );
		Assert.Equal( 8.0, cpu.VM.R[ZvmMachine.EAX] );
	}

	[Fact]
	public void UnknownOpcodeRaisesInterrupt4()
	{
		var (w, _) = Mk();
		var cpu = new WireCpu( w ) { Frequency = 1400000 };
		cpu.VM.LogInterrupts = true;
		cpu.FlashData( new double[] { -5, 0 } );
		RunFrames( cpu, 1 );
		Assert.Contains( cpu.VM.InterruptLog, i => i.No == 4 );
	}

	[Fact]
	public void InterruptHandlerThroughTheIdtAndIret()
	{
		var (w, _) = Mk();
		var cpu = Cpu( w, @"
			mov #1020, handler    // IDT entry of interrupt 5: IP, CS, PTBL, FLAGS
			mov #1021, 0
			mov #1022, 0
			mov #1023, 0
			lidtr 1000
			stef
			int 5
			mov #300, eax
			end
		handler:
			mov eax, 77
			iret" );
		cpu.VM.LogInterrupts = true;
		RunFrames( cpu );
		Assert.Contains( cpu.VM.InterruptLog, i => i.No == 5 );
		Assert.Equal( 77.0, cpu.VM.Memory[300] ); // the handler ran and IRET returned to the instruction after INT
	}

	[Fact]
	public void PortsReachTheIoBusAndMemBus()
	{
		var (w, _) = Mk();
		var bus = new WireCpu( w ); // another device with readable/writable cells
		var cpu = Cpu( w, @"
			mov eax, 123
			out 7, eax
			in ebx, 7
			mov #300, ebx
			mov ecx, #70000
			mov #70001, 55
			end" );
		cpu.VM.RAMSize = 65536;
		Assert.Null( WireLib.Link( cpu, "IOBus", bus, "Error" ) );
		Assert.Null( WireLib.Link( cpu, "MemBus", bus, "Error" ) );
		bus.VM.Memory[7] = 0;
		RunFrames( cpu );
		Assert.Equal( 123.0, bus.VM.Memory[7] ); // OUT 7 wrote the IO cell 7
		Assert.Equal( 123.0, cpu.VM.Memory[300] ); // IN read it back
		Assert.Equal( 55.0, bus.VM.Memory[1 + 70000 - 65536 - 0] ); // beyond RAM goes to MemBus at addr-RAMSize
	}

	[Fact]
	public void ResetInputRestartsTheProgramAndClearsRam()
	{
		var (w, _) = Mk();
		var cpu = Cpu( w, "mov #50, 9\nend" );
		RunFrames( cpu );
		Assert.Equal( 9.0, cpu.VM.Memory[50] );
		Assert.True( cpu.VMStopped );
		Dev.Set( Dev.Drive( cpu, "Reset" ), 1.0 );
		Assert.False( cpu.VMStopped );
		Assert.Equal( 0.0, cpu.VM.Memory[50] );
		RunFrames( cpu );
		Assert.Equal( 9.0, cpu.VM.Memory[50] ); // the ROM copy still holds the program
	}

	[Fact]
	public void RunsPerTickWithinTheCycleBudget()
	{
		var (w, _) = Mk();
		var cpu = new WireCpu( w ) { Frequency = 2000 }; // 2000 * dt * 0.5 cycles per frame
		cpu.FlashData( Asm( "top: inc eax\njmp top" ) );
		Dev.Tick( w, 3 );
		double after3 = cpu.VM.R[ZvmMachine.EAX];
		Assert.InRange( after3, 1, 40 );
		Dev.Tick( w, 30 );
		Assert.True( cpu.VM.R[ZvmMachine.EAX] > after3 );
		Dev.Set( Dev.Drive( cpu, "Clk" ), 0.0 );
		double stopped = cpu.VM.R[ZvmMachine.EAX];
		Dev.Tick( w, 10 );
		Assert.Equal( stopped, cpu.VM.R[ZvmMachine.EAX] );
	}

	[Fact]
	public void VectorAndMatrixOpcodes()
	{
		var (w, _) = Mk();
		var cpu = Cpu( w, @"
			vadd 100, 102       // (1,2)+(10,20)
			vmul 100, 2
			vdot 104, 106       // (3,4).(3,4) = 25 into cell 104
			vlen eax, 106
			end
			org 100
			db 1, 2, 10, 20, 3, 4, 3, 4" );
		RunFrames( cpu );
		Assert.Equal( 22.0, cpu.VM.Memory[100] );
		Assert.Equal( 44.0, cpu.VM.Memory[101] );
		Assert.Equal( 25.0, cpu.VM.Memory[104] );
		Assert.Equal( 5.0, cpu.VM.R[ZvmMachine.EAX] );
	}

	[Fact]
	public void MemoryModelsAndDupeSettings()
	{
		var (w, _) = Mk();
		var cpu = new WireCpu( w );
		Assert.Equal( 65536, cpu.VM.RAMSize );
		cpu.SetMemoryModel( "custom", 2000, 3 );
		Assert.Equal( 1024 * 128, cpu.VM.RAMSize );
		Assert.Equal( 384, cpu.VM.ROMSize );
		cpu.SetMemoryModel( "flat" );
		Assert.Equal( 0, cpu.VM.RAMSize );
		cpu.SetMemoryModel( "8k" );
		cpu.FlashData( new double[] { 1, 2, 3 } );
		Assert.Contains( "Zyelios CPU\nS/N ", cpu.GetOverlayText() );
		var s = cpu.Settings;
		var copy = new WireCpu( w );
		copy.ApplySettings( s );
		Assert.Equal( cpu.VM.RAMSize, copy.VM.RAMSize );
		Assert.Equal( cpu.VM.SerialNo, copy.VM.SerialNo );
	}

	[Fact]
	public void GpuRunsAFrameAndRecordsDrawCommands()
	{
		var (w, _) = Mk();
		var gpu = new WireGpu( w );
		Assert.Equal( "gmod_wire_gpu", gpu.ClassName );
		var r = ZvmAssembler.Assemble( @"
			dcolor 200
			drect 204, 206
			dwrite 208, 210
			dexit
			org 200
			db 255, 0, 0, 255      // color
			db 10, 20, 30, 40      // two points: 204..205 and 206..207 -> wait, 4 words
			db 5, 6
			string ""hi""" );
		Assert.True( r.Ok, string.Join( ";", r.Errors ) );
		gpu.Flash( r.Code );
		Dev.Tick( w, 6 );
		Assert.True( gpu.FramesRun > 0 );
		var cmds = gpu.Frame;
		Assert.Equal( new[] { "DCOLOR", "DRECT", "DWRITE" }, cmds.Select( c => c.Op ).ToArray() );
		Assert.Equal( new double[] { 255, 0, 0, 255 }, cmds[0].Args );
		Assert.Equal( new double[] { 10, 20, 30, 40 }, cmds[1].Args );
		Assert.Equal( "hi", cmds[2].Text );
		Assert.Equal( 10.0, gpu.ReadCell( 204 ) );
		Assert.Null( gpu.ReadCell( 70000 ) );
	}

	[Fact]
	public void SpuProgramDrivesSoundChannels()
	{
		var (w, f) = Mk();
		var spu = new WireSpu( w );
		Assert.Equal( "gmod_wire_spu", spu.ClassName );
		var r = ZvmAssembler.Assemble( @"
			wset 0, name
			chwave 3, 0
			chvolume 3, 0.5
			chpitch 3, 2
			chstart 3
		spin: jmp spin
		name: string ""test/beep.wav""" );
		Assert.True( r.Ok, string.Join( ";", r.Errors ) );
		spu.Flash( r.Code );
		Dev.Tick( w, 6 );
		Assert.Equal( "test/beep.wav", spu.Spu.Waves[0] );
		var snd = f.Sounds.OfType<FakeSound>().Single();
		Assert.Equal( "test/beep.wav", snd.Path );
		Assert.True( snd.Playing );
		Assert.Equal( 0.5, snd.Volume );
		Assert.Equal( 200.0, snd.Pitch );
		Assert.Equal( new[] { "WSET", "CHWAVE", "CHVOLUME", "CHPITCH", "CHSTART" }, spu.Spu.Log.Select( c => c.Op ).Take( 5 ).ToArray() );
	}

	[Fact]
	public void SpuAndGpuEntitiesAreRegistered()
	{
		foreach ( var n in new[] { "gmod_wire_cpu", "gmod_wire_gpu", "gmod_wire_spu" } )
			Assert.Contains( n, EntityRegistry.Names );
	}
}
