using System.Linq;
using Wire.Cap.Stargate;
using Wire.Entities;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>The client realm of the gates: the replicated state of the scripted entities becomes clientside entities that Think and Draw.</summary>
public class GateClientTests
{
	static bool Is( string? model, string file ) => model != null && model.EndsWith( file, System.StringComparison.OrdinalIgnoreCase );

	sealed class Rig
	{
		public FakeWorld Game = new();
		public WireWorld W = new();
		public CapEntityDevice A, Dhd;
		public FakeEntity EA, ED;
		public FakePlayer Ply = new( 1, "ply" ) { Pos = new Vec3( 400, 0, 0 ), Eye = new Vec3( 400, 0, 60 ), ShootPos = new Vec3( 400, 0, 60 ), Aim = new Vec3( -1, 0, 0 ), HealthValue = 100 };
		public GateHost Host;
		public GateClient Client;
		public double Now;
		public Rig( string gate = "stargate_sg1", string dhd = "dhd_sg1" )
		{
			W.Game = Game; W.TickInterval = 0.05;
			Host = GateHost.For( W );
			A = (CapEntityDevice)EntityRegistry.Create( W, gate )!;
			Dhd = (CapEntityDevice)EntityRegistry.Create( W, dhd )!;
			EA = (FakeEntity)Game.EntityOf( A )!; ED = (FakeEntity)Game.EntityOf( Dhd )!;
			EA.Pos = new Vec3( 0, 0, 0 ); ED.Pos = new Vec3( 150, 0, 0 );
			Game.All.Add( EA ); Game.All.Add( ED ); Game.Players.Add( Ply ); Game.All.Add( Ply );
			Run( 1 );
			Client = new GateClient( Game, () => Ply );
		}
		public void Run( double seconds ) { for ( int i = 0; i < seconds / W.TickInterval; i++ ) W.Tick(); }
		public void Sync( CapEntityDevice d, FakeEntity e )
		{
			var (parts, rolls) = Host.Snapshot( d );
			Client.Apply( parts, rolls );
			Client.SetRootPose( -( Host.EntityOf( d )!.EntIndex() + 1 ), e.Pos, new Ang( 0, e.Yaw, 0 ) );
		}
		public void Frame() { Now += 1.0 / 60; Client.Frame( Now, 1.0 / 60 ); }
	}

	[Fact]
	public void ABraziersLampLightsOnTheClient()
	{
		// brazier.lua ENT:Light: ents.Create("gmod_light"), Color(255,128,0), SetBrightness(2), SetLightSize(200), Toggle; gmod_light.lua's CLIENT ENT:Think makes the DynamicLight
		var r = new Rig();
		var b = (CapEntityDevice)EntityRegistry.Create( r.W, "brazier" )!;
		var eb = (FakeEntity)r.Game.EntityOf( b )!;
		eb.Pos = new Vec3( 0, 300, 0 );
		r.Game.All.Add( eb );
		r.Run( 1 );
		var states = PartState.DecodeAll( r.Host.Snapshot( b ).Parts );
		Assert.Contains( states, s => s.Class == "gmod_light" );
		Assert.Contains( states, s => s.Class == "env_fire" );
		r.Sync( b, eb );
		r.Frame();
		var l = Assert.Single( r.Client.DynamicLights );
		Assert.Equal( (255, 128, 0), ((int)l.r, (int)l.g, (int)l.b) );
		Assert.Equal( 2, l.Brightness );
		Assert.Equal( 200, l.Size );
	}

	[Fact]
	public void AnUnrelatedServerChangeDoesNotUndoWhatTheClientLuaSetOnAPart()
	{
		// eventhorizon_collapse does Parent:SetNoDraw(true) on the client; GMod's network tables send a variable when it changed on the server, so
		// the server's own timer (event_horizon's activate_lights NWBool two seconds after Shutdown) must not bring the horizon back
		var r = new Rig();
		r.Sync( r.A, r.EA );
		var (parts, rolls) = r.Host.Snapshot( r.A );
		var states = PartState.DecodeAll( parts );
		var prop = states.First( s => s.Id > 0 );
		var e = r.Client.Get( prop.Id )!;
		e.NoDraw = true;
		prop.Nw["kq_probe"] = "i1";
		r.Client.Apply( string.Join( "\n", states.Select( s => s.Encode() ) ), rolls );
		Assert.True( e.NoDraw );
		Assert.Equal( 1, e.GetNWInt( "kq_probe" ) );
		// a change of the field itself on the server still arrives
		prop.NoDraw = true; r.Client.Apply( string.Join( "\n", states.Select( s => s.Encode() ) ), rolls );
		prop.NoDraw = false; r.Client.Apply( string.Join( "\n", states.Select( s => s.Encode() ) ), rolls );
		Assert.False( e.NoDraw );
	}

	/// <summary>properties.OpenEntityMenu of the client world on the clientside gate: the option of each property whose Filter passes, in Order.</summary>
	static DMenu OpenPropertiesMenu( Rig r, Entity ent )
	{
		DMenu? opened = null;
		var previous = r.Client.World.EnterFrom();
		properties.OpenOverride = m => opened = m;
		try { properties.OpenEntityMenu( ent, null ); }
		finally { properties.OpenOverride = null; GmodWorld.Restore( previous ); }
		return opened!;
	}

	static void Click( Rig r, DMenuOption o )
	{
		// DLabel:OnMouseReleased: self:DoClickInternal() self:DoClick()
		var previous = r.Client.World.EnterFrom();
		try { o.DoClickInternal(); o.CallDoClick(); }
		finally { GmodWorld.Restore( previous ); }
	}

	[Fact]
	public void TheGatesContextMenuListsCapsPropertiesAndAChoiceReachesTheServerGate()
	{
		// stargate_base/shared.lua properties.Add: the SG1 gate (StargateHasSGCType, StargateTwoPoO, StargateHas9ChevSpecial, StargateRingRotate) shows
		// PoO -170, SGCType -150, Chev9Spec -130, ChevronLight -111, RingRotate -110, AutoClose -109, DisableMenu -108, EHType -107, EHColor -106
		var r = new Rig();
		r.Sync( r.A, r.EA );
		r.Client.NetToServer += ( n, p ) => r.Host.ClientNet( r.Ply, n, p );
		var server = (StargateBase)r.Host.EntityOf( r.A )!;
		var gate = r.Client.Get( -( server.EntIndex() + 1 ) )!;
		Assert.False( gate is StargateBase ); // the clientside class, which the filters read through the Entity fields
		var menu = OpenPropertiesMenu( r, gate );
		var options = menu.GetCanvas().GetChildren().OfType<DMenuOption>().ToList();
		string[] keys = { "stargate_c_tool_14", "stargate_c_tool_13", "stargate_c_tool_24", "stargate_c_tool_09", "stargate_c_tool_11", "stargate_c_tool_03d", "stargate_c_tool_07d", "stargate_c_tool_21", "stargate_c_tool_23" };
		Assert.Equal( keys.Select( k => SGLanguage.GetMessage( k ) ), options.Select( o => o.GetText() ) );
		Assert.All( options, o => Assert.NotNull( o.m_Image ) );

		// the AutoClose.On option: Action sends the entity, the server's Receive runs the Filter and sets DisAutoClose
		Click( r, options[5] );
		Assert.True( server.DisAutoClose );
		Assert.True( server.GetNWBool( "DisAutoClose", false ) );

		// the PoO submenu (MenuOpen): three options, the first checked (Point_of_Origin 0); the third sends net.WriteInt(2,8)
		var poo = options[0].SubMenu!.GetCanvas().GetChildren().OfType<DMenuOption>().ToList();
		Assert.Equal( 3, poo.Count );
		Assert.True( poo[0].GetChecked() );
		Click( r, poo[2] );
		Assert.Equal( 2, server.GetNWInt( "Point_of_Origin", 0 ) );

		// after the server change the menu shows AutoClose.Off (stargate_c_tool_03) instead
		r.Sync( r.A, r.EA );
		var again = OpenPropertiesMenu( r, gate ).GetCanvas().GetChildren().OfType<DMenuOption>().Select( o => o.GetText() ).ToList();
		Assert.Contains( SGLanguage.GetMessage( "stargate_c_tool_03" ), again );
		Assert.DoesNotContain( SGLanguage.GetMessage( "stargate_c_tool_03d" ), again );
	}

	[Fact]
	public void TheEnginesPropertiesMenuLeavesNoDermaMenuBehind()
	{
		// the engine shows the rows of OpenEntityMenu; the DermaMenu is closed at once (CloseDermaMenus), so right clicks add no vgui root
		var r = new Rig();
		r.Sync( r.A, r.EA );
		r.Client.NetToServer += ( n, p ) => r.Host.ClientNet( r.Ply, n, p );
		var server = (StargateBase)r.Host.EntityOf( r.A )!;
		var gate = r.Client.Get( -( server.EntIndex() + 1 ) )!;
		// the baseline after one menu: DermaMenu() first closes a menu an earlier test on this thread left open (OpenOverride, never closed)
		var rows = properties.OpenEntityMenuRows( r.Client.World, gate );
		var before = vgui.LiveRoots().Length;
		for ( var i = 0; i < 5; i++ ) rows = properties.OpenEntityMenuRows( r.Client.World, gate );
		Assert.Equal( before, vgui.LiveRoots().Length );
		Assert.DoesNotContain( vgui.LiveRoots(), p => p is DMenu );
		Assert.Equal( 9, rows!.Count );
		Assert.Equal( 3, rows[0].Sub!.Count );
		Assert.True( rows[0].Sub![0].Checked );
		Assert.Equal( "icon16/plugin_delete.png", rows[5].Icon );

		// a click after the menu is gone still runs the option (AutoClose.On reaches the server) and leaves no root either
		rows[5].Click!();
		Assert.True( server.DisAutoClose );
		rows[0].Sub![2].Click!();
		Assert.Equal( 2, server.GetNWInt( "Point_of_Origin", 0 ) );
		Assert.Equal( before, vgui.LiveRoots().Length );
	}

	[Fact]
	public void TheSnapshotListsTheGateAndItsProps()
	{
		var r = new Rig();
		var (parts, _) = r.Host.Snapshot( r.A );
		var states = PartState.DecodeAll( parts );
		Assert.True( states[0].Id < 0 );
		Assert.Equal( "stargate_sg1", states[0].Class );
		Assert.Contains( states, s => s.Class == "func_rotating" );
		Assert.Equal( 9, states.Count( s => Is( s.Model, "chevron.mdl" ) ) );
	}

	[Fact]
	public void AGateSpawnedWhileTheHostsClientHearsTheServerKeepsItsRingAndChevrons()
	{
		// on the host CapNet delivers the server's net / usermessages to the local GateClient in place, inside the gate's ENT:Initialize
		var r = new Rig();
		var heard = 0;
		System.Action<WireWorld, string, IGamePlayer?, bool, string> deliver = ( w, n, p, u, t ) =>
		{
			if ( w != r.W ) return;
			heard++;
			if ( u ) r.Client.ReceiveUmsg( n, t ); else r.Client.ReceiveNet( n, t );
		};
		GateHost.ToClients += deliver;
		CapEntityDevice b;
		try
		{
			b = (CapEntityDevice)EntityRegistry.Create( r.W, "stargate_sg1" )!;
			var eb = (FakeEntity)r.Game.EntityOf( b )!;
			r.Game.All.Add( eb );
			r.Run( 1 );
		}
		finally { GateHost.ToClients -= deliver; }
		Assert.True( heard > 0 );
		var g = (Wire.Cap.Sg1.StargateSg1)r.Host.GateOf( b )!;
		Assert.Same( g.World, g.Ring!.World );
		var states = PartState.DecodeAll( r.Host.Snapshot( b ).Parts );
		Assert.Contains( states, s => s.Class == "func_rotating" );
		Assert.Equal( 9, states.Count( s => Is( s.Model, "chevron.mdl" ) ) );
	}

	[Fact]
	public void StateRoundTripsThroughText()
	{
		var r = new Rig();
		var (parts, _) = r.Host.Snapshot( r.A );
		foreach ( var s in PartState.DecodeAll( parts ) ) Assert.Equal( s.Encode(), PartState.Decode( s.Encode() ).Encode() );
	}

	[Fact]
	public void TheClientMakesTheClassesOfTheCl_initAndPlainProps()
	{
		var r = new Rig();
		r.Sync( r.A, r.EA );
		var root = r.Client.Entities.First( e => r.Client.IsRoot( e ) );
		Assert.IsType<Wire.Cap.Sg1.StargateSg1Cl>( root );
		Assert.Equal( 9, r.Client.Entities.Count( e => Is( e.GetModel(), "chevron.mdl" ) ) );
	}

	[Fact]
	public void TheChevronPropsFollowTheGateAndTheLitSkinArrives()
	{
		var r = new Rig();
		r.EA.Pos = new Vec3( 1000, 200, 30 ); r.EA.Yaw = 90;
		var g = r.Host.GateOf( r.A )!;
		g.ActivateChevron( 3, true );
		r.Sync( r.A, r.EA );
		var chev = r.Client.Entities.Where( e => Is( e.GetModel(), "chevron.mdl" ) ).ToList();
		Assert.Equal( 1, chev.Count( c => c.GetSkin() == 1 ) );
		// the props sit on the gate: the server and the client agree about where
		foreach ( var s in g.Chevron.Where( c => c != null ) )
			Assert.Contains( chev, c => (c.GetPos() - s!.GetPos()).Length < 0.01 );
	}

	[Fact]
	public void TheChevronsStandOnTheRingTurnedAboutTheGatesAxis()
	{
		// stargate_sg1 AddChevron: every prop at the gate's origin, angles = gate angles - Angle(Up*i*40): a roll of -40 * i about the gate's own x axis
		var r = new Rig();
		r.EA.Pos = new Vec3( 1000, 200, 30 ); r.EA.Yaw = 90;
		r.Sync( r.A, r.EA );
		var g = r.Host.GateOf( r.A )!;
		var root = r.Client.Entities.First( e => r.Client.IsRoot( e ) );
		var chev = r.Client.IdsOf( -( r.Host.EntityOf( r.A )!.EntIndex() + 1 ) ).Select( id => r.Client.Get( id )! ).Where( e => Is( e.GetModel(), "chevron.mdl" ) ).ToList();
		Assert.Equal( 9, chev.Count );
		for ( int i = 1; i <= 9; i++ )
		{
			var c = chev[i - 1];
			Assert.True( ( c.GetPos() - root.GetPos() ).Length < 0.01, $"chevron {i} position {c.GetPos()} gate {root.GetPos()}" );
			var l = SourceMath.WorldToLocal( Vec3.Zero, c.GetAngles(), Vec3.Zero, root.GetAngles() ).Ang;
			var want = -40.0 * i;
			var dr = ( ( l.R - want ) % 360 + 540 ) % 360 - 180;
			Assert.True( System.Math.Abs( dr ) < 0.01 && System.Math.Abs( l.P ) < 0.01 && System.Math.Abs( l.Y ) < 0.01, $"chevron {i} local angles {l.P},{l.Y},{l.R}" );
		}
	}

	[Fact]
	public void TheLitChevronsDrawSpritesAndLightsAndTheModelsAreDrawn()
	{
		var r = new Rig();
		r.Host.GateOf( r.A )!.ActivateChevron( 3, true );
		r.Ply.Infos["cl_stargate_visualsmisc"] = "1"; r.Ply.Infos["cl_stargate_dynlights"] = "1"; // the client option (0 by default, as in the original menu)
		// a trace that starts inside the ring hits the gate: the sprite's LOS check has to start at the global EyePos() of the local player, not at Entity:EyePos of the gate
		r.Game.TraceFn = ( kind, d ) => d.Start.Length < 150 ? new TraceResult { Hit = true, HitPos = d.Start, Entity = r.EA, HitNonWorld = true } : null;
		r.Sync( r.A, r.EA );
		r.Frame(); r.Frame();
		var calls = r.Client.RenderCalls;
		Assert.Contains( calls, c => c.Name == "DrawSprite" && c.Material?.Name == "effects/multi_purpose_noz" );
		Assert.Contains( calls, c => c.Name == "DrawModel" && Is( c.Entity?.GetModel(), "chevron.mdl" ) );
		Assert.NotEmpty( r.Client.DynamicLights );
	}

	[Fact]
	public void TheRingTurnsWithTheMotorAndIsNotDrawnAsTheFuncRotating()
	{
		var r = new Rig();
		var g = (Wire.Cap.Sg1.StargateSg1)r.Host.GateOf( r.A )!;
		g.TriggerInput( "Rotate Ring", 1.0 );
		r.Run( 2 );
		r.Sync( r.A, r.EA );
		var ring = r.Client.Entities.First( e => Is( e.GetModel(), "ring_sg1.mdl" ) && e.GetClass() != "func_rotating" );
		Assert.True( g.GetRingAng() != 0 );
		r.Frame();
		Assert.Equal( 0, r.Client.RenderCalls.Count( c => c.Entity?.GetClass() == "func_rotating" ) );
		Assert.Contains( r.Client.RenderCalls, c => c.Entity == ring );
		Assert.True( ( ring.GetAngles().R - g.Ring!.GetAngles().R ) is var d && System.Math.Abs( d ) < 0.01 );
	}

	[Fact]
	public void TheDialMenuOfTheDhdTravelsToTheClientAndItsCommandsBack()
	{
		var r = new Rig();
		var gate = (StargateBase)r.Host.EntityOf( r.A )!;
		gate.SetGateAddress( "ABCDEF" ); gate.SetGateGroup( "M@" );
		r.Run( 1 );
		r.Sync( r.A, r.EA );
		r.Sync( r.Dhd, r.ED );
		var sent = new System.Collections.Generic.List<(string Name, IGamePlayer? Ply, bool Umsg, string Payload)>();
		System.Action<WireWorld, string, IGamePlayer?, bool, string> grab = ( w, n, p, u, t ) => { if ( w == r.W ) sent.Add( (n, p, u, t) ); };
		GateHost.ToClients += grab;
		// the aim meets the DHD next to the centre of its DIAL button (ENT:GetCurrentButton: within 5 degrees)
		var dial = ( (Wire.Cap.Dhd.DhdBase)r.Host.EntityOf( r.Dhd )! ).ChevronPositionsGroup["DIAL"] + new Vec3( 0, 0.5, 0 );
		try { Assert.True( r.Host.Use( r.Dhd, r.Ply, dial ) ); }
		finally { GateHost.ToClients -= grab; }
		var menu = Assert.Single( sent, m => m.Name == "StarGate.VGUI.Menu" );
		Assert.Same( r.Ply, menu.Ply );
		Assert.False( menu.Umsg );

		r.Client.ReceiveNet( menu.Name, menu.Payload );
		var panel = Assert.IsType<SControlePanelDHD>( StargateMenus.VGUI );
		Assert.True( panel.IsVisible() );
		Assert.Equal( r.Host.EntityOf( r.A )!.EntIndex(), panel.Entity.EntIndex() );

		// the client's ConCommand goes to the server split as the console splits it
		var cmds = new System.Collections.Generic.List<(string, string[])>();
		r.Client.ConCommandToServer += ( c, a ) => cmds.Add( (c, a) );
		r.Client.World.Enter(); // the panel runs on the client
		panel.Entity.SetGateName( "Abydos" );
		var (cmd, args) = Assert.Single( cmds );
		Assert.Equal( "_StarGate.SetValue", cmd );
		Assert.Equal( new[] { r.Host.EntityOf( r.A )!.EntIndex().ToString(), "Name", "Abydos" }, args );
		r.Host.ClientConCommand( r.Ply, cmd, args );
		Assert.Equal( "Abydos", ( (StargateBase)r.Host.EntityOf( r.A )! ).GetGateName() );
	}

	[Fact]
	public void NetWireCarriesTheValuesInOrder()
	{
		var vals = new object?[] { 5, "a;b:c", true, false, null, 1.25, new Vec3( 1, -2, 3.5 ), new Ang( 10, 20, 30 ),
			new System.Collections.Generic.Dictionary<string, object?[]> { ["G@"] = new object?[] { "Group", true } } };
		var back = NetWire.Decode( NetWire.Encode( vals ), _ => null );
		Assert.Equal( vals[..8], back[..8] );
		var t = Assert.IsType<System.Collections.Generic.Dictionary<object, object?>>( back[8] );
		var g = Assert.IsType<System.Collections.Generic.Dictionary<object, object?>>( t["G@"] );
		Assert.Equal( "Group", g[1.0] ); Assert.Equal( true, g[2.0] );
		Assert.Equal( new[] { "a", "b c", "", "d" }, GmodWorld.SplitCommand( " a  \"b c\" \"\" d" ) );
	}

	[Fact]
	public void ADhdIsMirroredWithItsButtons()
	{
		var r = new Rig();
		r.Sync( r.Dhd, r.ED );
		Assert.Contains( r.Client.Entities, e => r.Client.IsRoot( e ) && e is Wire.Cap.Dhd.DhdSg1Cl );
		Assert.True( r.Client.Entities.Count() > 30 );
	}

	[Fact]
	public void TheOpenGateShowsItsEventHorizon()
	{
		var r = new Rig();
		var b = (CapEntityDevice)EntityRegistry.Create( r.W, "stargate_sg1" )!;
		var eb = (FakeEntity)r.Game.EntityOf( b )!; eb.Pos = new Vec3( 5000, 0, 0 ); eb.Yaw = 180; r.Game.All.Add( eb );
		r.A.GateAddr = "ABCDEF"; b.GateAddr = "GHIJKL"; r.A.GateGrp = b.GateGrp = "g";
		r.Run( 1 );
		Assert.True( r.Host.DialFromPanel( r.Dhd, r.Ply, "GHIJKL#", true ) );
		r.Run( 40 );
		Assert.True( r.A.OpenFlag );
		r.Sync( r.A, r.EA );
		var eh = r.Client.Entities.OfType<Wire.Cap.Horizon.EventHorizonCl>().First();
		Assert.True( eh.GetModel().Length > 0 );
		r.Frame();
		Assert.Contains( r.Client.RenderCalls, c => c.Name == "DrawModel" && c.Entity == eh );
		// the horizon sits in the gate: the client and the server entity agree
		var server = r.Host.PartsOf( r.A ).First( e => e.GetClass() == "event_horizon" );
		Assert.True( ( eh.GetPos() - server.GetPos() ).Length < 0.01 );
	}

	[Fact]
	public void TheOpeningHorizonDrawsTheClosingFramesAndTheKawooshSmoke()
	{
		var r = new Rig();
		var b = (CapEntityDevice)EntityRegistry.Create( r.W, "stargate_sg1" )!;
		var eb = (FakeEntity)r.Game.EntityOf( b )!; eb.Pos = new Vec3( 5000, 0, 0 ); eb.Yaw = 180; r.Game.All.Add( eb );
		r.A.GateAddr = "ABCDEF"; b.GateAddr = "GHIJKL"; r.A.GateGrp = b.GateGrp = "g";
		r.Run( 1 );
		var fx = new System.Collections.Generic.List<string>();
		void Deliver( WireWorld w, string name, string payload ) { if ( w == r.W ) { fx.Add( name ); r.Client.ReceiveEffect( name, payload ); } }
		GateHost.EffectToClients += Deliver;
		try
		{
			Assert.True( r.Host.DialFromPanel( r.Dhd, r.Ply, "GHIJKL#", true ) );
			int maxParticles = 0; var frames = new System.Collections.Generic.HashSet<double>();
			for ( int i = 0; i < 40 * 20; i++ )
			{
				r.W.Tick();
				r.Sync( r.A, r.EA );
				for ( int f = 0; f < 3; f++ )
				{
					r.Frame();
					maxParticles = System.Math.Max( maxParticles, r.Client.Particles.Count );
					foreach ( var c in r.Client.RenderCalls.Where( c => c.Name == "DrawQuadEasy" ) ) frames.Add( c.TexEnd );
				}
			}
			Assert.Contains( "eventhorizon_open", fx );
			Assert.Contains( "stargate_kawoosh", fx );
			// eventhorizon_open plays eh_closing backwards: $frame 17 down to 0
			// (the effect came before the parts of the new event_horizon reached the client: it waited for them)
			Assert.Contains( 17.0, frames );
			Assert.Contains( 0.0, frames );
			// stargate_kawoosh adds Density + 1 smoke particles
			Assert.True( maxParticles > 100, $"particles {maxParticles}" );
		}
		finally { GateHost.EffectToClients -= Deliver; }
	}

	[Fact]
	public void PartStateCarriesTheAnimationOfTheProp()
	{
		var s = new PartState { Id = 5, Class = "prop_dynamic_override", Anim = "LockUnlock", AnimSeq = 3 };
		var back = PartState.Decode( s.Encode() );
		Assert.Equal( "LockUnlock", back.Anim );
		Assert.Equal( 3, back.AnimSeq );
		Assert.Equal( s.Encode(), back.Encode() );
	}

	[Fact]
	public void TheDhdDrawsItsDialledGlyphsIn3D2D()
	{
		// dhd_base/cl_init.lua ENT:Draw: every symbol of ADDRESS is drawn with cam.Start3D2D + draw.SimpleText(v.button, "DHD_font", 0, 0, color, 1, 1)
		var r = new Rig();
		r.Ply.Infos["cl_dhd_letters"] = "1";
		var dhd = r.Host.EntityOf( r.Dhd )!;
		dhd.SetNetworkedString( "ADDRESS", "A,B,C" );
		dhd.SetNetworkedInt( "DHD_LETTERS", 1 );
		r.Sync( r.Dhd, r.ED );
		r.Frame();
		var calls = r.Client.RenderCalls;
		var texts = calls.Where( c => c.Name == "SimpleText" ).Select( c => c.Text ).ToList();
		Assert.Equal( new[] { "A", "B", "C" }, texts );
		Assert.All( calls.Where( c => c.Name == "SimpleText" ), c => Assert.Equal( "DHD_font", c.Font ) );
		var i = calls.ToList().FindIndex( c => c.Name == "SimpleText" );
		Assert.Equal( "Start3D2D", calls[i - 1].Name );
		Assert.Equal( 0.05, calls[i - 1].W );
		Assert.Equal( "End3D2D", calls[i + 1].Name );
		Assert.Equal( 60, calls[i].Color.A ); // a dialled button: Color(255,255,255,60)
	}
}
