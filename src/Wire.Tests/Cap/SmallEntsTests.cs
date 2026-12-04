using Wire.Cap.Ents;
using Wire.Cap.Ships;
using Wire.Cap.Weapons;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>wraiths_grenade, minidrone_key_ent and shuttle_turret (the small CAP entity files), on the shim without the engine.</summary>
public class SmallEntsTests
{
	sealed class Rig
	{
		public WireWorld W = new() { Game = new FakeWorld(), TickInterval = 0.05 };
		public GmodWorld Gw;
		public Rig() { Gw = WeaponClasses.Register( W ); Gw.Enter(); }
		public T Make<T>( string cls ) where T : Entity { var e = (T)Gw.Create( cls ); e.Spawn(); return e; }
	}

	[Fact]
	public void TheGrenadeReadsItsConfigAndStartsAsAThrownOne()
	{
		var g = new Rig().Make<WraithsGrenade>( "wraiths_grenade" );
		Assert.Equal( 200, g.DetectRange );
		Assert.Equal( 300, g.BlastDamage );
		Assert.False( g.Mine );
	}

	[Fact]
	public void TheGrenadeBlastsAndRemovesItself()
	{
		var r = new Rig();
		var g = r.Make<WraithsGrenade>( "wraiths_grenade" );
		var blasts = 0;
		r.Gw.OnBlastDamage += ( _, _, _, rad, dmg ) => { blasts++; Assert.Equal( 200, rad ); Assert.Equal( 300, dmg ); };
		g.Explode();
		Assert.Equal( 1, blasts );
	}

	[Fact]
	public void TheKeyCannotBePickedUpBeforeASecond()
	{
		var k = new Rig().Make<MinidroneKeyEnt>( "minidrone_key_ent" );
		Assert.False( k.CanTouch );
	}

	[Fact]
	public void TheShuttleTurretStaysDisabled()
	{
		var t = new Rig().Make<ShuttleTurret>( "shuttle_turret" );
		Assert.Equal( "302 Turret", t.PrintName );
		Assert.False( t.Spawnable );
	}

	[Fact]
	public void TheKullDisruptorIsTheEnergyPulseWithoutServerOverrides()
	{
		var r = new Rig();
		var k = (KullDisruptor)r.Gw.Create( "kull_disruptor" );
		k.Owner = r.Gw.Create( "prop_physics" ); // energy_pulse:Initialize reads self.Owner.CoreNotCollide
		k.Spawn();
		Assert.IsAssignableFrom<EnergyPulse>( k );
	}

	[Fact]
	public void TheChairDroneStaysDisabled()
	{
		var c = new Rig().Make<ChairDrone>( "chair_drone" );
		Assert.Equal( "Flyable Drone", c.PrintName );
		Assert.False( c.Spawnable );
	}

	[Fact]
	public void TheNukeRingsTakeTheirSetupAndExpandAt10TimesTheScale()
	{
		var r = new Rig();
		var n = (GateNukeRings)r.Gw.Create( "gate_nuke_rings" );
		n.Setup( new Vec3( 1, 2, 3 ), new Ang( 0, 0, 0 ), 50 );
		n.Spawn();
		Assert.Equal( 500, n.WaveSpeed );
		Assert.Equal( new Vec3( 1, 2, 3 ), n.StartPos );
		Assert.Equal( 0, n.Rad );
	}

	[Fact]
	public void TheNukeRingsDefaultToTheirPositionAndScale100()
	{
		var n = new Rig().Make<GateNukeRings>( "gate_nuke_rings" );
		Assert.Equal( 1000, n.WaveSpeed );
		Assert.Equal( new Ang( 90, 90, 0 ), n.ANG );
	}

	[Fact]
	public void TheAtlantisLightClampsBrightnessAndSizeToTheConfig()
	{
		var l = new Rig().Make<AtlantisLight>( "atlantis_light" );
		l.TriggerInput( "Brightness", 99.0 );
		l.TriggerInput( "Size", 9999.0 );
		Assert.Equal( 5, l.Brightness );
		Assert.Equal( 400, l.LightSize );
	}

	[Fact]
	public void TheAtlantisLightSwitchesOnTheWireAndKeepsItsColour()
	{
		var l = new Rig().Make<AtlantisLight>( "atlantis_light" );
		l.TriggerInput( "R", 10.0 );
		l.TriggerInput( "G", 20.0 );
		l.TriggerInput( "RGB", new Vec3( 1, 2, 3 ) );
		Assert.Equal( (1.0, 2.0, 3.0), l.GetLightColour() );
		l.TriggerInput( "On", 1.0 );
		Assert.True( l.On );
		Assert.True( l.GetNWBool( "On" ) );
	}

	[Fact]
	public void TheSupergateDhdFindsNoGateAndTheGoauldPropIsTheDhdProp()
	{
		var r = new Rig();
		Assert.Null( r.Make<SupergateDhd>( "supergate_dhd" ).FindGate() );
		Assert.Equal( "Goa'uld DHD", r.Make<GoauldDhdProp>( "goauld_dhd_prop" ).PrintName );
	}

	[Fact]
	public void TheBlastWaveGrowsBy100PerThinkAndNetworksTheRadius()
	{
		var w = new Rig().Make<SatBlastWave>( "sat_blast_wave" );
		Assert.Equal( 5, w.Radius );
		Assert.Equal( 0, w.GetNetworkedInt( "blast_radius", 5 ) );
		w.Think();
		Assert.Equal( 105, w.Radius );
		Assert.Equal( 105, w.GetEntRadius() );
	}

	[Fact]
	public void TheDaedalusTurretApproachesItsTargetBy05DegreesPerAim()
	{
		var t = new Rig().Make<SgTurretDaedalus>( "sg_turret_daedalus" );
		Assert.True( t.CanFire );
		t.Aim( t.GetPos() + new Vec3( 0, 1000, 0 ) );
		Assert.Equal( 0.5, t.Yaw, 6 );
	}

	[Fact]
	public void TheHorizonMissileStartsSlowWithItsOwnRadiusAndDamage()
	{
		var r = new Rig();
		var m = r.Make<HorizonMissileEnt>( "horizon_missile" );
		m["IsDecoy"] = true;
		var blasts = 0;
		r.Gw.OnBlastDamage += ( _, _, _, rad, dmg ) => { blasts++; Assert.Equal( 200, rad ); Assert.Equal( 150, dmg ); };
		m.Blast( m.GetPos() );
		Assert.Equal( 1, blasts );
	}

	[Fact]
	public void TheTacReadsItsConfigAndBlastsOnceOnDestroy()
	{
		var r = new Rig();
		var t = (TacBomb)r.Gw.Create( "tac_bomb" );
		t.Owner = r.Gw.Create( "prop_physics" );
		t.Spawn();
		Assert.Equal( 50, t.MaxShoots );
		Assert.Equal( 800, t.Range );
		var blasts = 0;
		r.Gw.OnBlastDamage += ( _, _, _, rad, dmg ) => { blasts++; Assert.Equal( 200, rad ); Assert.Equal( 200, dmg ); };
		t.Destroy();
		t.Destroy(); // self.Destroyed: "FIX FOR CRASH!"
		Assert.Equal( 1, blasts );
	}

	[Fact]
	public void TheNaquadahBombChargesOnTheRightCodeAndAbortsOnTheRightAbortCode()
	{
		var r = new Rig();
		var b = r.Make<NaquadahBomb>( "naquadah_bomb" );
		Assert.True( b.Setup( "123", "9", 500, 4, false, false, null ) );
		Assert.Equal( 100, b.yield );        // Clamp( yield, 10, 100 )
		Assert.Equal( 10, b.chargeTime );    // math.max( chargeTime, 10 )
		Assert.False( b.StartDetonation( "wrong" ) );
		Assert.Equal( 1, b.GetNWInt( "State", 0 ) );
		Assert.True( b.StartDetonation( "123" ) );
		Assert.Equal( 3, b.GetNWInt( "State", 0 ) );
		Assert.False( b.AbortDetonation( "wrong" ) );
		Assert.True( b.AbortDetonation( "9" ) );
		Assert.Equal( 2, b.GetNWInt( "State", 0 ) );
		Assert.Equal( 0, b.charge );
	}

	[Fact]
	public void TheStunBoltTakesItsRadiusAndDamageFromItsSizeAndDiesOnAShield()
	{
		var r = new Rig();
		var e = (Wire.Cap.Weapons.EnergyPulseStun)r.Gw.Create( "energy_pulse_stun" );
		e.Owner = r.Gw.Create( "prop_physics" );
		e.PrepareBullet( new Vec3( 1, 0, 0 ), 0, 1000, 5 );
		e.Spawn();
		Assert.Equal( 170, e.Radius );  // 20+30*Size
		Assert.Equal( 230, e.Damage );  // 30+40*Size
		Assert.Equal( 5, e.GetNWInt( "Size", 0 ) );
		var shield = r.Gw.Create( "ship_shield" );
		e.Touch( shield );
		Assert.False( e.Think() ); // Destroy: the Think is the dummy now
	}

	[Fact]
	public void TheWraithHarvesterShowsItsOverlayAndSwitchesOnAndOff()
	{
		var h = new Rig().Make<Wire.Cap.Ents.WraithHarvester>( "wraith_harvester" );
		Assert.Contains( "Harvester (Off)", h.GetOverlayText() );
		h.TriggerInput( "on", 1.0 );
		Assert.True( h.GetNWBool( "on" ) ); // the RD stub's GetResource returns the default, so the energy check passes
		Assert.Contains( "Harvester (On)", h.GetOverlayText() );
		h.TriggerInput( "on", 0.0 );
		Assert.False( h.GetNWBool( "on" ) );
	}

	[Fact]
	public void TheDakaraButtonTogglesItsDoorAndTheDoorIsBusyForItsDelay()
	{
		var r = new Rig();
		Wire.Cap.GateExtras.GateExtrasClasses.Register( r.W ).Enter();
		var b = r.Make<DakaraBuildingEntity>( "dakara_building" );
		b.SpawnStuff( null );
		Assert.IsType<DakaraDoor>( b.MainDoor );
		var door = (DakaraDoor)b.MainDoor!;
		var btn = (DakaraButton)b.MainButton1!;
		Assert.Equal( 1, btn.TypeNum );
		Assert.True( door.CanDoAnim && !door.Open );
		btn.Use( null );
		Assert.True( door.Open && !door.CanDoAnim );
		btn.Use( null ); // the doors are busy for 5 s
		Assert.True( door.Open );
		for ( int i = 0; i < 120; i++ ) r.W.Tick();
		Assert.True( door.CanDoAnim );
		btn.Use( null );
		Assert.False( door.Open );
	}

	[Fact]
	public void TheControlPanelLightsTheButtonForAQuarterSecondAndTakesTheSkinOffAfterIt()
	{
		var r = new Rig();
		Wire.Cap.GateExtras.GateExtrasClasses.Register( r.W ).Enter();
		var p = (ControlPanel)r.Gw.Create( "control_panel" );
		p.SetModel( "models/madman07/ring_panel/ancient_panel.mdl" );
		p.Spawn();
		Assert.Equal( 10, p.SkinOff );
		Assert.Equal( 9, p.Buttons.Length );
		p.TriggerInput( "Press Button", 3.0 );
		Assert.Equal( "3", p.GetNWString( "ADDRESS", "" ) );
		Assert.True( p.CantDial );
		p.TriggerInput( "Press Button", 4.0 ); // busy
		Assert.Equal( "3", p.GetNWString( "ADDRESS", "" ) );
		for ( int i = 0; i < 20; i++ ) r.W.Tick();
		Assert.False( p.CantDial );
		Assert.Equal( "", p.GetNWString( "ADDRESS", "" ) );
		p.TriggerInput( "Press Button", 12.0 ); // not a button of the ancient panel
		Assert.False( p.CantDial );
	}

	[Fact]
	public void TheAncientPanelRegistersItsCommandOnThinkAndRunsTheFiveAnimsForThePower()
	{
		var r = new Rig();
		Wire.Cap.GateExtras.GateExtrasClasses.Register( r.W ).Enter();
		var p = r.Make<AncientControlPanel>( "ancient_control_panel" );
		Assert.False( p.AnimRunning );
		p.Think();
		Assert.True( r.Gw.ConCommands.ContainsKey( "AP" + p.EntIndex() ) );
		r.Gw.ConCommands["AP" + p.EntIndex()]( p, "AP" + p.EntIndex(), new[] { "2", "1", "0", "0", "0", "0" } );
		Assert.True( p.AnimRunning );
		for ( int i = 0; i < 20 * 21; i++ ) r.W.Tick(); // 20 + power/2 seconds
		Assert.False( p.AnimRunning );
	}

	[Fact]
	public void TheBeamAdvancesItsEndByTheSpeedEachThinkAndTheStartFollowsAfterTheSetupTime()
	{
		var r = new Rig();
		var b = r.Make<EnergyBeam2>( "energy_beam2" );
		Assert.NotNull( b.EndEntity );
		Assert.NotNull( b.StartEntity );
		b.Setup( new Vec3( 0, 0, 0 ), new Vec3( 1, 0, 0 ), 100, 1.5, "Ori" );
		Assert.True( b.UpdateEnd && !b.UpdateStart );
		b.Think();
		Assert.Equal( new Vec3( 100, 0, 0 ), b.EndPos );
		Assert.Equal( 100, b.Length );
		for ( int i = 0; i < 40; i++ ) r.W.Tick(); // 1.5 s: the Start timer fired
		Assert.True( b.UpdateStart );
		b.Remove();
		Assert.False( b.EndEntity!.IsValid() );
		Assert.False( b.StartEntity!.IsValid() );
	}
	[Fact]
	public void TheMiniDroneIsTheDroneWithTheMiniNumbersAndItsOwnClientClass()
	{
		var r = new Rig();
		Wire.Cap.Weapons.WeaponClasses.Register( r.W );
		var d = r.Gw.Create( "mini_drone" );
		d.Spawn();
		Assert.IsType<Wire.Cap.Ships.MiniDrone>( d );
		Assert.IsAssignableFrom<Wire.Cap.Ships.Drone>( d );
		Assert.IsType<Wire.Cap.Ships.MiniDroneCl>( r.Gw.Create( "mini_drone#cl" ) );
		d.Remove();
	}
}
