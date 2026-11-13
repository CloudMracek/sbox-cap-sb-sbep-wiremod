using System.Collections.Generic;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Tools;

public class GroupETests2
{
	[Fact]
	public void MotorStagesAndReload()
	{
		var (env, host, tool) = GroupE.Mk<MotorTool>( "motor" );
		Assert.Equal( 500.0, tool.GetConVars()["torque"] );
		Assert.False( tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, GroupE.Up ) ) ); // first object must be valid
		var a = GroupE.Prop( 5 ); var b = GroupE.Prop( 6 );
		Assert.True( tool.LeftClick( FakeToolEnv.Hit( a, new Vec3( 0, 0, 1 ), GroupE.Up ) ) );
		Assert.Equal( 1, tool.Stage );
		Assert.False( tool.LeftClick( FakeToolEnv.Hit( a, Vec3.Zero, GroupE.Up ) ) ); // same entity
		Assert.True( tool.LeftClick( FakeToolEnv.Hit( b, Vec3.Zero, GroupE.Up ) ) );
		Assert.Equal( 2, tool.Stage );
		Assert.Empty( env.Made );
		// third click: the host built no constraint, so the tool reports it invalid
		Assert.False( tool.LeftClick( FakeToolEnv.Hit( b, Vec3.Zero, GroupE.Up ) ) );
		Assert.Contains( "Wire Motor Invalid!", env.Notes );
		Assert.Equal( 0, tool.Stage );
		host.RemovedAny = true;
		Assert.True( tool.Reload( FakeToolEnv.Hit( a, Vec3.Zero, GroupE.Up ) ) );
		Assert.Equal( "WireMotor", host.Removed[0] );
		Assert.False( tool.RightClick( FakeToolEnv.Hit( a, Vec3.Zero, GroupE.Up ) ) );
	}

	[Fact]
	public void GpuCreatesChipAndSetsMemoryModel()
	{
		var (env, host, tool) = GroupE.Mk<GpuTool>( "gpu" );
		env.ConVars.Set( "memorymodel", "128k" );
		Assert.True( tool.LeftClick( FakeToolEnv.Hit( GroupE.World(), Vec3.Zero, GroupE.Up ) ) );
		var chip = Assert.Single( env.Made );
		Assert.Equal( "gmod_wire_gpu", chip.ClassName );
		Assert.Contains( "SetMemoryModel(128k)", host.Calls );
		Assert.Contains( "uploadtarget 0", host.Calls ); // MakeEnt passes the trace (the world), as the Lua does
		Assert.Contains( host.Nets, n => n.Msg == "ZGPU_RequestCode" );
		Assert.True( tool.RightClick( FakeToolEnv.Hit( null, Vec3.Zero, GroupE.Up ) ) );
		Assert.Contains( host.Nets, n => n.Msg == "ZGPU_OpenEditor" );
		host.Calls.Clear();
		Assert.True( tool.Reload( FakeToolEnv.Hit( chip, Vec3.Zero, GroupE.Up ) ) );
		Assert.Equal( "SetMemoryModel(128k)", host.Calls[0] );
		Assert.False( tool.Reload( FakeToolEnv.Hit( env.Player, Vec3.Zero, GroupE.Up ) ) );
	}

	[Fact]
	public void SpuUploadsToExistingChipsAndReadsNoMemoryModel()
	{
		var (env, host, tool) = GroupE.Mk<SpuTool>( "spu" );
		Assert.False( tool.ClientConVar.ContainsKey( "memorymodel" ) );
		Assert.True( tool.LeftClick( FakeToolEnv.Hit( GroupE.World(), Vec3.Zero, GroupE.Up ) ) );
		var chip = env.Made[0];
		Assert.Equal( "gmod_wire_spu", chip.ClassName );
		Assert.Contains( "SetMemoryModel()", host.Calls ); // the Lua reads the missing convar as ""
		host.Calls.Clear(); host.Nets.Clear();
		Assert.True( tool.LeftClick( FakeToolEnv.Hit( chip, Vec3.Zero, GroupE.Up ) ) ); // own class: update, no second chip
		Assert.Single( env.Made );
		Assert.Contains( host.Nets, n => n.Msg == "ZSPU_RequestCode" );
		Assert.True( tool.RightClick( FakeToolEnv.Hit( chip, Vec3.Zero, GroupE.Up ) ) );
		Assert.Contains( host.Nets, n => n.Msg == "ZSPU_OpenEditor" );
	}

	[Fact]
	public void CpuReloadFlowsAndInvalidatesDebugger()
	{
		var (env, host, tool) = GroupE.Mk<CpuTool>( "cpu" );
		Assert.True( tool.LeftClick( FakeToolEnv.Hit( GroupE.World(), Vec3.Zero, GroupE.Up ) ) );
		var chip = env.Made[0];
		Assert.Contains( "SetMemoryModel(64krom,0,0)", host.Calls );
		Assert.Contains( host.Nets, n => n.Msg == "ZCPU_RequestCode" );
		host.Nets.Clear(); host.Calls.Clear();
		// plain reload on a CPU attaches the debugger
		Assert.True( tool.Reload( FakeToolEnv.Hit( chip, Vec3.Zero, GroupE.Up ) ) );
		Assert.Contains( "debugger " + chip.EntIndex, host.Calls );
		Assert.Equal( 2, host.Nets[0].Args[0] );
		// reload on something else detaches it
		host.Nets.Clear();
		Assert.True( tool.Reload( FakeToolEnv.Hit( GroupE.Prop( 9 ), Vec3.Zero, GroupE.Up ) ) );
		Assert.Contains( "debugger nil", host.Calls );
		Assert.Equal( 1, host.Nets[0].Args[0] );
		// shift reload wipes the chip
		host.Calls.Clear();
		env.Player.Keys.Add( 131072 );
		Assert.True( tool.Reload( FakeToolEnv.Hit( chip, Vec3.Zero, GroupE.Up ) ) );
		Assert.Contains( "FlashData(System.Double[])", host.Calls );
		Assert.False( tool.Reload( FakeToolEnv.Hit( env.Player, Vec3.Zero, GroupE.Up ) ) );
	}

	[Fact]
	public void FpgaUploadDownloadAndReset()
	{
		var (env, host, tool) = GroupE.Mk<FpgaTool>( "fpga" );
		Assert.True( tool.LeftClick( FakeToolEnv.Hit( GroupE.World(), Vec3.Zero, GroupE.Up ) ) );
		var chip = env.Made[0];
		Assert.Equal( "gmod_wire_fpga", chip.ClassName );
		Assert.Equal( ("FPGA_Upload", chip.EntIndex), (host.Nets[0].Msg, (int)host.Nets[0].Args[0]!) );

		// right click on a chip downloads it when the tool user may touch it
		env.Game.AllowTool = false;
		Assert.True( tool.RightClick( FakeToolEnv.Hit( chip, Vec3.Zero, GroupE.Up ) ) );
		Assert.Contains( env.Notes, n => n.StartsWith( "You're not allowed to download from this FPGA" ) );
		env.Game.AllowTool = true;
		host.Nets.Clear();
		Assert.True( tool.RightClick( FakeToolEnv.Hit( chip, Vec3.Zero, GroupE.Up ) ) );
		Assert.Equal( "FPGA_Download", host.Nets[0].Msg );
		// elsewhere it opens the editor and reports failure
		Assert.False( tool.RightClick( FakeToolEnv.Hit( null, Vec3.Zero, GroupE.Up ) ) );
		Assert.Equal( "FPGA_OpenEditor", host.Nets[^1].Msg );

		Assert.True( tool.Reload( FakeToolEnv.Hit( chip, Vec3.Zero, GroupE.Up ) ) );
		Assert.Contains( "Reset()", host.Calls );

		// net.Receive("FPGA_Upload")
		host.Calls.Clear();
		tool.ReceiveUpload( env.Player, chip, "data" );
		Assert.Contains( "Upload(data)", host.Calls );
		tool.ReceiveUpload( env.Player, GroupE.Prop( 3 ), "data" );
		Assert.Equal( "FPGA: Invalid FPGA chip specified. Upload aborted.", env.Player.Notifies[^1].Text );
	}
}
