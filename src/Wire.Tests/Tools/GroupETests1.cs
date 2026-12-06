using System.Collections.Generic;
using Wire.Entities;
using Wire.Gates;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Tools;

public class GroupETests1
{
	[Fact]
	public void ClutchLinksTwoEntities()
	{
		var (env, _, tool) = GroupE.Mk<ClutchTool>( "clutch" );
		Assert.Equal( "wire_clutch", tool.Mode );
		// right click before selecting a controller prints the message and fails
		Assert.False( tool.RightClick( FakeToolEnv.Hit( GroupE.Prop( 5 ), Vec3.Zero, GroupE.Up ) ) );
		Assert.Equal( (3, "Select a clutch controller with left click first"), env.Player.Messages[0] );

		Assert.True( tool.LeftClick( FakeToolEnv.Hit( GroupE.World(), Vec3.Zero, GroupE.Up ) ) ); // PostMake selects the new controller
		var c = env.Made[0];
		env.Game.AttachWireNode( env.DeviceOf( c ), c );
		Assert.Same( c, tool.Controller );
		var a = GroupE.Prop( 5 ); var b = GroupE.Prop( 6 );
		Assert.True( tool.RightClick( FakeToolEnv.Hit( a, Vec3.Zero, GroupE.Up ) ) );
		Assert.Equal( 1, tool.Stage );
		Assert.False( tool.RightClick( FakeToolEnv.Hit( a, Vec3.Zero, GroupE.Up ) ) ); // the same entity twice
		Assert.Equal( (3, "Select a different entity"), env.Player.Messages[^1] );
		Assert.True( tool.RightClick( FakeToolEnv.Hit( b, Vec3.Zero, GroupE.Up ) ) );
		var clutch = Assert.IsType<GmodWireClutch>( ((WireEntDevice)env.DeviceOf( c )).Scripted );
		Assert.Single( clutch.clutch_ballsockets );
		Assert.Equal( 0, tool.Stage );
		Assert.Equal( "Entities registered with clutch controller", env.Player.Notifies[0].Text );
		// reload on one of them removes its links
		Assert.True( tool.Reload( FakeToolEnv.Hit( a, Vec3.Zero, GroupE.Up ) ) );
		Assert.Empty( clutch.clutch_ballsockets );
	}

	[Fact]
	public void HudIndicatorConVarsAngleAndRegistration()
	{
		var (env, _, tool) = GroupE.Mk<HudIndicatorTool>( "hudindicator" );
		env.ConVars.Set( "ar", "300" );
		var cv = tool.GetConVars();
		Assert.Equal( 255.0, cv["ar"] ); // min(255, ar)
		Assert.Equal( 1.0, cv["b"] );
		Assert.Equal( true, cv["allowhook"] );
		// default model: normal angle + (90,0,0); up normal has pitch 270
		Assert.Equal( 360, tool.GetAngle( FakeToolEnv.Hit( GroupE.World(), Vec3.Zero, GroupE.Up ) ).P );

		var ind = GroupE.Dev( env, "gmod_wire_hudindicator" );
		ind.Owner = new FakePlayer( 9, "Other" );
		var dev = (WireHudIndicator)env.DeviceOf( ind );
		Assert.True( tool.RightClick( FakeToolEnv.Hit( ind, Vec3.Zero, GroupE.Up ) ) );
		Assert.True( dev.CheckRegister( env.Player ) );
		Assert.True( tool.RightClick( FakeToolEnv.Hit( ind, Vec3.Zero, GroupE.Up ) ) ); // second time unregisters
		Assert.False( dev.CheckRegister( env.Player ) );
		ind.Owner = env.Player;
		Assert.False( tool.RightClick( FakeToolEnv.Hit( ind, Vec3.Zero, GroupE.Up ) ) );
		Assert.Contains( "You cannot hook your own HUD Indicators!", env.Notes );
	}

	[Fact]
	public void GatesPlaceCopyAndAngleOffset()
	{
		var (env, _, tool) = GroupE.Mk<GatesTool>( "gates" );
		env.ConVars.Set( "action", "*" );
		Assert.Equal( "*", tool.GetConVars()["action"] );
		Assert.True( tool.LeftClick( FakeToolEnv.Hit( GroupE.World(), new Vec3( 1, 2, 3 ), GroupE.Up ) ) );
		var e = Assert.Single( env.Made );
		Assert.Equal( "gmod_wire_gate", e.ClassName );
		Assert.Contains( env.Log, l => l.StartsWith( "gate * noclip=True" ) );

		Assert.True( tool.RightClick( FakeToolEnv.Hit( e, Vec3.Zero, GroupE.Up ) ) );
		Assert.Contains( "convar wire_gates_action=*", env.Log );
		Assert.StartsWith( "Gate copied ('", env.Player.Chat[0] );

		// reload increases the angle offset by 45 in single player only
		Assert.False( tool.Reload( FakeToolEnv.Hit( e, Vec3.Zero, GroupE.Up ) ) );
		Assert.DoesNotContain( env.Log, l => l.StartsWith( "convar wire_gates_angleoffset" ) );
		env.Game.SingleP = true;
		env.ConVars.Set( "angleoffset", "315" );
		tool.Reload( FakeToolEnv.Hit( e, Vec3.Zero, GroupE.Up ) );
		Assert.Contains( "convar wire_gates_angleoffset=0", env.Log );
	}

	[Fact]
	public void VThrusterTwoClickFlow()
	{
		var (env, host, tool) = GroupE.Mk<VThrusterTool>( "vthruster" );
		Assert.Equal( 1500.0, tool.GetConVars()["force"] );
		var anchor = GroupE.Prop( 7 );
		Assert.True( tool.LeftClick( FakeToolEnv.Hit( anchor, new Vec3( 0, 0, 5 ), GroupE.Up ) ) );
		var th = Assert.Single( env.Made );
		Assert.Equal( 1, tool.Stage );
		Assert.Equal( false, ((FakePhysics)th.Phys!).MotionEnabled ); // frozen while placing
		host.Mouse = 100; // 100 * 0.05 = 5 degrees
		tool.Think();
		Assert.True( ((FakePhysics)th.Phys!).Wakes > 0 );
		Assert.True( tool.LeftClick( FakeToolEnv.Hit( anchor, new Vec3( 0, 0, 5 ), GroupE.Up ) ) );
		Assert.Equal( 0, tool.Stage );
		Assert.Equal( true, ((FakePhysics)th.Phys!).MotionEnabled );
		Assert.Contains( "weld bone=0 world=False", env.Log );
	}

	[Fact]
	public void HydraulicStagesAndReload()
	{
		var (env, host, tool) = GroupE.Mk<HydraulicTool>( "hydraulic" );
		Assert.Equal( "cable/rope", tool.GetConVars()["material"] );
		var a = GroupE.Prop( 5 ); var b = GroupE.Prop( 6 );
		Assert.True( tool.LeftClick( FakeToolEnv.Hit( a, Vec3.Zero, GroupE.Up ) ) );
		Assert.Equal( 1, tool.Stage );
		// the host cannot make the constraint: invalid notification, the stage machine resets
		Assert.False( tool.LeftClick( FakeToolEnv.Hit( b, Vec3.Zero, GroupE.Up ) ) );
		Assert.Contains( "Wire Hydraulic Invalid!", env.Notes );
		Assert.Equal( 0, tool.Stage );
		Assert.False( tool.Reload( FakeToolEnv.Hit( a, Vec3.Zero, GroupE.Up ) ) );
		host.RemovedAny = true;
		Assert.True( tool.Reload( FakeToolEnv.Hit( a, Vec3.Zero, GroupE.Up ) ) );
		Assert.Contains( "WireHydraulic", host.Removed );
		Assert.False( tool.Reload( FakeToolEnv.Hit( env.Player, Vec3.Zero, GroupE.Up ) ) );
	}
}
