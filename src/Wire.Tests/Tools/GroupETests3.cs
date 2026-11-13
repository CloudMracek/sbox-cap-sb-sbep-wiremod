using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Gates;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Tools;

public class GroupETests3
{
	[Fact]
	public void EgpCreatesByTypeAndFreezes()
	{
		var (env, host, tool) = GroupE.Mk<EgpTool>( "egp" );
		Assert.False( tool.SingleLink ?? true );
		Assert.True( tool.LeftClick( FakeToolEnv.Hit( GroupE.World(), new Vec3( 1, 2, 3 ), GroupE.Up ) ) );
		var screen = Assert.Single( env.Made );
		Assert.Equal( "gmod_wire_egp", screen.ClassName );
		Assert.Contains( "SetTranslucent(False)", host.Calls );
		Assert.Equal( false, ((FakePhysics)screen.Phys!).MotionEnabled ); // freeze defaults to 1
		Assert.Equal( ("wire_egp", 1), env.Undos[0] );
		Assert.Contains( "cleanup wire_egps", env.Log );

		// clicking an existing screen only updates its translucency
		env.ConVars.Set( "translucent", "1" );
		host.Calls.Clear();
		Assert.True( tool.LeftClick( FakeToolEnv.Hit( screen, Vec3.Zero, GroupE.Up ) ) );
		Assert.Single( env.Made );
		Assert.Equal( "SetTranslucent(True)", host.Calls[0] );

		// type 2: the HUD, 0.25 units off the surface with the dynamic button model
		env.ConVars.Set( "type", "2" );
		Assert.True( tool.LeftClick( FakeToolEnv.Hit( GroupE.World(), new Vec3( 0, 0, 10 ), GroupE.Up ) ) );
		var hud = env.Made[1];
		Assert.Equal( "gmod_wire_egp_hud", hud.ClassName );
		Assert.Equal( "models/bull/dynamicbutton.mdl", hud.Model );
		// type 3: the emitter
		env.ConVars.Set( "type", "3" );
		Assert.True( tool.LeftClick( FakeToolEnv.Hit( GroupE.World(), Vec3.Zero, GroupE.Up ) ) );
		Assert.Equal( "gmod_wire_egp_emitter", env.Made[2].ClassName );
		Assert.Contains( "SetUseRT(True)", host.Calls );
	}

	[Fact]
	public void Expression2UploadsAndDownloads()
	{
		var (env, host, tool) = GroupE.Mk<Expression2Tool>( "expression2" );
		Assert.Equal( "models/beer/wiremod/gate_e2.mdl", tool.ClientConVar["model"] );
		Assert.True( tool.LeftClick( FakeToolEnv.Hit( GroupE.World(), Vec3.Zero, GroupE.Up ) ) );
		var chip = Assert.Single( env.Made );
		Assert.Equal( "gmod_wire_expression2", chip.ClassName );
		Assert.Equal( "wire_expression2_tool_upload", host.Nets[^1].Msg );
		Assert.Equal( chip.EntIndex, host.Nets[^1].Args[0] );

		// own chip: download, no questions asked
		Assert.True( tool.RightClick( FakeToolEnv.Hit( chip, Vec3.Zero, GroupE.Up ) ) );
		Assert.Contains( $"Expression2Download({env.Player})", host.Calls.Select( c => c.Replace( env.Player.ToString()!, env.Player.ToString()! ) ) );
		// nothing hit: open the editor
		Assert.True( tool.RightClick( FakeToolEnv.Hit( null, Vec3.Zero, GroupE.Up ) ) );
		Assert.Equal( "WireExpression2_OpenEditor", host.Nets[^1].Msg );
		// reload only resets chips that have run
		Assert.False( tool.Reload( FakeToolEnv.Hit( chip, Vec3.Zero, GroupE.Up ) ) );
		host.Queries.Add( "context" );
		Assert.True( tool.Reload( FakeToolEnv.Hit( chip, Vec3.Zero, GroupE.Up ) ) );
		Assert.Contains( "Reset()", host.Calls );
	}

	[Fact]
	public void Expression2ViewRequestFlow()
	{
		var (env, host, tool) = GroupE.Mk<Expression2Tool>( "expression2" );
		var owner = new FakePlayer( 8, "Owner" );
		host.Owner2 = owner;
		host.Name = "myE2";
		env.Game.AllowTool = false;
		var chip = new FakeEntity( 700, "gmod_wire_expression2" ) { Owner = owner, Phys = new FakePhysics() };
		Assert.True( tool.RightClick( FakeToolEnv.Hit( chip, Vec3.Zero, GroupE.Up ) ) );
		Assert.Equal( "E2 view request sent for 'myE2' owned by Owner", env.Player.Chat[0] );
		Assert.StartsWith( "You just received a request to view your E2 'myE2' from Tooler", owner.Chat[0] );
		Assert.Equal( "WireExpression2_ViewRequest", host.Nets[^1].Msg );
		// asking again
		tool.RightClick( FakeToolEnv.Hit( chip, Vec3.Zero, GroupE.Up ) );
		Assert.Equal( "Request to view 'myE2' already sent", env.Player.Chat[^1] );
		// the owner accepts
		tool.ReceiveAnswer( owner, 1, env.Player, chip );
		Assert.Equal( "Your request to view Owner's chip, 'myE2', was accepted!", env.Player.Chat[^1] );
		Assert.Single( host.Calls, c => c.StartsWith( "Expression2Download(" ) );
		// the request is consumed
		tool.ReceiveAnswer( owner, 1, env.Player, chip );
		Assert.Single( host.Calls, c => c.StartsWith( "Expression2Download(" ) );
	}

	[Fact]
	public void NamerSetsCopiesAndClears()
	{
		var (env, _, tool) = GroupE.Mk<NamerTool>( "wire_namer" );
		Assert.Null( tool.WireClass );
		var e = GroupE.Dev( env, "gmod_wire_button" );
		var node = env.DeviceOf( e );
		env.ConVars.Set( "name", "Door" );
		Assert.True( tool.LeftClick( FakeToolEnv.Hit( e, Vec3.Zero, GroupE.Up ) ) );
		Assert.Equal( "Door", node.WireName );
		Assert.True( tool.RightClick( FakeToolEnv.Hit( e, Vec3.Zero, GroupE.Up ) ) );
		Assert.Contains( "convar wire_namer_name=Door", env.Log );
		Assert.True( tool.Reload( FakeToolEnv.Hit( e, Vec3.Zero, GroupE.Up ) ) );
		Assert.Null( node.WireName );
		Assert.False( tool.LeftClick( FakeToolEnv.Hit( GroupE.Prop( 3 ), Vec3.Zero, GroupE.Up ) ) ); // no wire node
	}

	[Fact]
	public void DebuggerTracksAndSendsLines()
	{
		var (env, host, tool) = GroupE.Mk<DebuggerTool>( "wire_debugger" );
		var e = GroupE.Dev( env, "gmod_wire_button" );
		Assert.False( tool.LeftClick( FakeToolEnv.Hit( GroupE.Prop( 3 ), Vec3.Zero, GroupE.Up ) ) );
		Assert.True( tool.LeftClick( FakeToolEnv.Hit( e, Vec3.Zero, GroupE.Up ) ) );
		Assert.False( tool.LeftClick( FakeToolEnv.Hit( e, Vec3.Zero, GroupE.Up ) ) ); // already tracked
		var hub = tool.Hub;
		Assert.True( hub.IsTracked( env.Player, e ) );
		env.Player.InfoNums["wire_debugger_orientvertical"] = 0;
		hub.Think();
		Assert.Equal( "WireDbgCount", host.Nets[0].Msg );
		Assert.Equal( 1, host.Nets[0].Args[0] );
		Assert.Equal( "WireDbg", host.Nets[1].Msg );
		Assert.Equal( 1, host.Nets[1].Args[1] );
		Assert.StartsWith( $"{env.DeviceOf( e ).WireDebugName} ({e.EntIndex}) - ", (string)host.Nets[1].Args[2]! );
		// unchanged lines are not resent
		host.Nets.Clear();
		hub.Think();
		Assert.Empty( host.Nets );
		// right click untracks, reload clears the HUD
		Assert.True( tool.RightClick( FakeToolEnv.Hit( e, Vec3.Zero, GroupE.Up ) ) );
		Assert.False( tool.RightClick( FakeToolEnv.Hit( e, Vec3.Zero, GroupE.Up ) ) );
		hub.Add( env.Player, e );
		tool.Reload( FakeToolEnv.Hit( null, Vec3.Zero, GroupE.Up ) );
		Assert.Equal( 0, host.Nets[^1].Args[0] );
		Assert.False( hub.IsTracked( env.Player, e ) );
	}

	[Fact]
	public void DebuggerFormatsPorts()
	{
		Assert.Equal( "1.500", WireDebuggerHub.FormatPort( "NORMAL", 1.5, true ) );
		Assert.Equal( "\"hi\"", WireDebuggerHub.FormatPort( "STRING", "hi", true ) );
		Assert.Equal( "(1.0,2.5,3.0)", WireDebuggerHub.FormatPort( "VECTOR", new Vec3( 1, 2.5, 3 ), true ) );
	}

	[Fact]
	public void AdvUploadWiresUnwiresAndCreatesWirelink()
	{
		var (env, host, tool) = GroupE.Mk<AdvTool>( "wire_adv" );
		Assert.False( tool.LeftClick( FakeToolEnv.Hit( GroupE.World(), Vec3.Zero, GroupE.Up ) ) ); // the clicks are client side
		var g1 = host.MakeGate( "+", true, Vec3.Zero, default, "m.mdl" )!;
		var g2 = host.MakeGate( "+", true, Vec3.Zero, default, "m.mdl" )!;
		var n1 = env.Game.NodeOf( g1 )!; var n2 = env.Game.NodeOf( g2 )!;
		env.ConVars.Set( "width", "4" );
		env.ConVars.Set( "material", "cable/redlaser" );
		tool.ReceiveUpload( env.Player, new[] { new WireAdvWiring( "A", new Vec3( 1, 0, 0 ), g2, new List<(IGameEntity, Vec3)>(), g1, new Vec3( 2, 0, 0 ), "Out" ) } );
		var inp = n2.Inputs!["A"];
		Assert.Same( n1, inp.Src );
		Assert.Equal( "Out", inp.SrcId );
		Assert.Equal( 4, inp.Width );
		Assert.Equal( "cable/redlaser", inp.Material );
		Assert.Equal( new Vec3( 1, 0, 0 ), inp.StartPos );

		tool.ReceiveUnwire( env.Player, g2, new[] { "A" } );
		Assert.Null( n2.Inputs!["A"].Src );

		// "Create Wirelink" adds the wirelink output first; it is tracked as an entity modifier and removable
		tool.ReceiveUpload( env.Player, new[] { new WireAdvWiring( "B", Vec3.Zero, g2, new List<(IGameEntity, Vec3)>(), g1, Vec3.Zero, "Create Wirelink" ) } );
		Assert.True( n1.Outputs!.ContainsKey( "wirelink" ) );
		Assert.True( tool.HasMod( n1, "CreateWirelinkOutput" ) );
		Assert.Null( n2.Inputs["B"].Src ); // a wirelink cannot feed a NORMAL input; WireLib.Link refuses and the tool notifies
		Assert.NotEmpty( env.Notes );
		tool.ReceiveRemoveUGLinks( env.Player, g1 );
		Assert.False( n1.Outputs.ContainsKey( "wirelink" ) );
		Assert.False( tool.HasMod( n1, "CreateWirelinkOutput" ) );

		// without tool permission nothing is wired
		env.Game.AllowTool = false;
		tool.ReceiveUpload( env.Player, new[] { new WireAdvWiring( "A", Vec3.Zero, g2, new List<(IGameEntity, Vec3)>(), g1, Vec3.Zero, "Out" ) } );
		Assert.Null( n2.Inputs["A"].Src );
	}
}
