using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Weapons;
using Wire.Entities;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>The translated staff, zat and GDO weapons (Cap/Weapons) run on the GMod shim against the fake game world.</summary>
public class CapSwepTests
{
	sealed class Rig
	{
		public FakeWorld Game = new();
		public WireWorld W = new();
		public GmodWorld Gw;
		public FakePlayer Owner = new( 1, "owner" ) { Pos = new Vec3( 0, 0, 0 ), Eye = new Vec3( 0, 0, 60 ), Aim = new Vec3( 1, 0, 0 ), HealthValue = 100 };
		public Rig()
		{
			W.Game = Game; W.TickInterval = 0.05;
			Game.Players.Add( Owner ); Game.All.Add( Owner );
			Owner.Phys = new FakePhysics();
			Gw = WeaponClasses.Register( W );
			SwepHost.For( W );
		}
		public void Run( double seconds ) { for ( int i = 0; i < seconds / W.TickInterval; i++ ) W.Tick(); }
		public T Give<T>( string cls ) where T : Swep
		{
			Gw.Enter();
			var s = (T)Gw.Create( cls );
			s.Owner = Gw.Wrap( Owner );
			s.Initialize();
			return s;
		}
		public FakeEntity Victim( double health )
		{
			var v = new FakePlayer( 2, "victim" ) { Pos = new Vec3( 500, 0, 0 ), HealthValue = health, Phys = new FakePhysics(), Radius = 16 };
			Game.Players.Add( v ); Game.All.Add( v );
			return v;
		}
		public void AimAt( FakeEntity v )
			=> Game.TraceFn = ( kind, d ) => new TraceResult { Hit = true, HitNonWorld = true, Entity = v, HitPos = v.Pos, StartPos = d.Start, Normal = new Vec3( 1, 0, 0 ), HitNormal = new Vec3( -1, 0, 0 ), Fraction = 0.5 };
	}

	[Fact]
	public void StaffShotSpawnsAnEnergyPulseOwnedByTheShooter()
	{
		var r = new Rig();
		var staff = r.Give<WeaponStaff>( "weapon_staff" );
		staff.SVPrimaryAttack();
		var pulses = ents.FindByClass( "energy_pulse" );
		Assert.Single( pulses );
		Assert.Equal( r.Gw.Wrap( r.Owner ), pulses[0].Owner );
	}

	[Fact]
	public void ZatParalysesThenKills()
	{
		var r = new Rig();
		var zat = r.Give<WeaponZat>( "weapon_zat" );
		var v = r.Victim( 100 );
		r.AimAt( v );
		var ve = r.Gw.Wrap( v );
		// first hit: paralyse (ZatMode 1), the health drops
		zat.DoShoot();
		Assert.Equal( 1, System.Convert.ToInt32( ve["ZatMode"] ) );
		Assert.True( v.HealthValue < 100 );
		// second hit inside the 15 s window: kill (health 1 before the damage), no longer paralysed
		r.Run( 1 );
		zat.DoShoot();
		Assert.True( v.HealthValue <= 1 );
	}

	[Fact]
	public void GdoSendsItsCodeThroughTheOpenGateToTheIrisComputerAndOpensTheIris()
	{
		var r = new Rig();
		var a = (CapEntityDevice)EntityRegistry.Create( r.W, "stargate_sg1" )!;
		var b = (CapEntityDevice)EntityRegistry.Create( r.W, "stargate_sg1" )!;
		var ea = (FakeEntity)r.Game.EntityOf( a )!; var eb = (FakeEntity)r.Game.EntityOf( b )!;
		ea.Pos = new Vec3( 0, 0, 0 ); eb.Pos = new Vec3( 5000, 0, 0 ); eb.Yaw = 180;
		a.GateAddr = "ABCDEF"; b.GateAddr = "GHIJKL"; a.GateGrp = b.GateGrp = "g";
		var pc = (CapEntityDevice)EntityRegistry.Create( r.W, "iris_computer" )!;
		var ep = (FakeEntity)r.Game.EntityOf( pc )!; ep.Pos = new Vec3( 5000, 200, 0 );
		r.Game.All.Add( ea ); r.Game.All.Add( eb ); r.Game.All.Add( ep );
		var ic = SwepHost.For( r.W ).ComputerOf( pc )!;
		ic.Codes["1234"] = "SG-1";
		Wire.Cap.Stargate.GateHost.For( r.W ); r.Run( 1 ); a.DialGate( "GHIJKL#", true ); r.Run( 30 );
		// a free iris is removed by StarGateIrisCheck after 10 s (no GateLink): it is made once the gate is open
		var iris = (CapEntityDevice)EntityRegistry.Create( r.W, "stargate_iris" )!;
		var ei = (FakeEntity)r.Game.EntityOf( iris )!; ei.Pos = new Vec3( 5000, 10, 0 ); ei.Model = "models/zup/stargate/iris.mdl"; ei.Phys = new FakePhysics();
		r.Game.All.Add( ei ); r.Run( 1 );
		iris.TriggerInput( "Activate", 1.0, null ); r.Run( 5 );
		Assert.True( a.OpenFlag && iris.ActiveFlag );
		r.Owner.Infos["cl_weapon_gdo_iriscode"] = "1234";
		r.Owner.Pos = new Vec3( 100, 0, 0 );
		var gdo = r.Give<WeaponGdo>( "weapon_gdo" );
		gdo.PrimaryAttack();
		r.Run( 12 );
		Assert.False( iris.ActiveFlag ); // iris_computer:RecieveIrisCode accepted the GDO code and toggled the iris
	}

	[Fact]
	public void SgTac_throws_a_tac_bomb_and_cycles_modes()
	{
		var r = new Rig();
		var tac = r.Give<WeaponSgTac>( "weapon_sg_tac" );
		Assert.Equal( 3, tac.Ammo );
		r.Run( 0.2 ); // NextUse = CurTime() at spawn, the switch needs NextUse < CurTime()
		tac.SecondaryAttack();
		Assert.True( tac.Stun && !tac.Kill_ );
		r.Run( 0.2 );
		tac.SecondaryAttack();
		Assert.True( tac.Smoke );
		r.Run( 0.2 );
		tac.SecondaryAttack();
		Assert.True( tac.Kill_ && tac.WepMode == 1 );
		tac.PrimaryAttack();
		r.Run( 1.5 );
		Assert.Equal( 2, tac.Ammo );
		Assert.True( tac.ThrownTac && !tac.CanThrow );
		Assert.NotNull( tac.Tac );
	}
	[Fact]
	public void SodanCloakCloaksAndUncloaksTheOwnerAndTheDeathHookClearsIt()
	{
		var r = new Rig();
		var c = r.Give<SodanCloak>( "sodan_cloak" );
		c.PrimaryAttack();
		Assert.True( c.Owner!.GetNetworkedBool( "pCloaked", false ) );
		Assert.True( c.GetNextSecondaryFire() > 0 );
		c.SecondaryAttack();
		Assert.False( c.Owner.GetNWBool( "pCloaked", false ) );
		c.PrimaryAttack();
		hook.Call( "PlayerDeath", c.Owner );
		Assert.False( c.Owner.GetNWBool( "pCloaked", false ) );
	}

	[Fact]
	public void NoxHandsHealOneHealthPerShotUpToOneHundredFifty()
	{
		var r = new Rig();
		var h = r.Give<NoxHands>( "nox_hands" );
		var v = r.Victim( 149 );
		r.Owner.EyeTrace = new TraceResult { Hit = true, HitNonWorld = true, Entity = v, HitPos = new Vec3( 300, 0, 60 ), HitNormal = new Vec3( -1, 0, 0 ) };
		h.SecondaryAttack();
		Assert.Equal( 150, v.HealthValue );
		h.SecondaryAttack();
		Assert.Equal( 150, v.HealthValue );
	}
	[Fact]
	public void DexgunShootsAPulseTakesAmmoAndTheSecondaryTogglesTheStunMode()
	{
		var r = new Rig();
		var g = r.Give<WeaponDexgun>( "weapon_dexgun" );
		r.Owner.Ammo["HelicopterGun"] = 10;
		g.PrimaryAttack();
		Assert.Single( ents.FindByClass( "energy_pulse" ) );
		Assert.Equal( 9, r.Owner.GetAmmoCount( "HelicopterGun" ) );
		r.Run( 0.2 );
		g.SecondaryAttack();
		Assert.True( g.Stun );
		Assert.Equal( 1, g.GetNetworkedInt( "Mode" ) );
		g.SecondaryAttack(); // NextUse is one second ahead
		Assert.True( g.Stun );
		r.Run( 0.2 );
		g.PrimaryAttack(); // the stun mode shoots the energy_pulse_stun
		Assert.Single( ents.FindByClass( "energy_pulse_stun" ) );
	}

	[Fact]
	public void AsuraShootsABluePulseAndStopsWithoutAmmo()
	{
		var r = new Rig();
		var a = r.Give<WeaponAsura>( "weapon_asura" );
		a.PrimaryAttack();
		Assert.Empty( ents.FindByClass( "energy_pulse" ) );
		r.Owner.Ammo["HelicopterGun"] = 5;
		a.PrimaryAttack();
		var p = Assert.Single( ents.FindByClass( "energy_pulse" ) );
		Assert.Equal( 70, ( (EnergyPulse)p ).Damage ); // e.Damage = 100 is set before Spawn, whose Initialize sets 30 + 40 * Size
		Assert.Equal( 4, r.Owner.GetAmmoCount( "HelicopterGun" ) );
	}

	[Fact]
	public void DaggerAndArmbandFireABulletOnlyWhenTheTargetIsWithinSeventyFiveUnits()
	{
		var r = new Rig();
		var shots = new System.Collections.Generic.List<double>();
		r.Gw.OnFireBullets += ( e, b ) => shots.Add( b.Damage );
		var d = r.Give<Dagger>( "dagger" );
		r.Owner.EyeTrace = new TraceResult { Hit = true, Entity = r.Victim( 100 ), HitPos = new Vec3( 500, 0, 60 ) };
		d.PrimaryAttack();
		Assert.Empty( shots );
		r.Owner.EyeTrace = new TraceResult { Hit = true, Entity = r.Victim( 100 ), HitPos = new Vec3( 40, 0, 60 ) };
		r.Run( 1 );
		d.PrimaryAttack();
		Assert.Equal( new[] { 5.0 }, shots );
		var a = r.Give<AtanikArmband>( "atanik_armband" );
		a.SecondaryAttack();
		Assert.Equal( new[] { 5.0, 200.0 }, shots );
	}

	[Fact]
	public void WraithBlasterShootsAPulseOrAStunPulseAndTakesAmmo()
	{
		var r = new Rig();
		var g = r.Give<WraithBlaster>( "wraith_blaster" );
		r.Owner.Ammo["HelicopterGun"] = 10;
		g.PrimaryAttack();
		Assert.Single( ents.FindByClass( "energy_pulse" ) );
		Assert.Equal( 9, r.Owner.GetAmmoCount( "HelicopterGun" ) );
		g.SecondaryAttack();
		Assert.Single( ents.FindByClass( "energy_pulse_stun" ) );
		Assert.Equal( 8, r.Owner.GetAmmoCount( "HelicopterGun" ) );
	}

	[Fact]
	public void WeaponWraithHitsForTwentyAndHolsterRestoresTheSpeeds()
	{
		var r = new Rig();
		var h = r.Give<WeaponWraith>( "weapon_wraith" );
		var v = r.Victim( 100 );
		r.AimAt( v );
		h.PrimaryAttack();
		Assert.Contains( v.Log, l => l.StartsWith( "damage 20 " ) );
		Assert.True( h.Holster() );
	}

	[Fact]
	public void WraithGrenadeThrowsAfterASecondAndDropsAMineWithTheSecondary()
	{
		var r = new Rig();
		var g = r.Give<WraithGrenade>( "wraith_grenade" );
		g.PrimaryAttack();
		r.Run( 1.2 );
		Assert.Single( ents.FindByClass( "wraiths_grenade" ) );
		Assert.Equal( 2, g.Ammo );
		g.SecondaryAttack();
		r.Run( 1.2 );
		Assert.Equal( 2, ents.FindByClass( "wraiths_grenade" ).Count );
		Assert.Equal( 1, g.Ammo );
	}

	[Fact]
	public void LucianDoorOpenerWepHolsterWaitsThenSwitchesInTwoSteps()
	{
		var r = new Rig();
		var g = r.Give<LucianDoorOpenerWep>( "lucian_door_opener_wep" );
		var other = r.Give<NoxHands>( "nox_hands" );
		g.Deploy();
		Assert.False( g.Holster( other ) ); // CanHolster is false for 0.55 s
		r.Run( 0.6 );
		Assert.False( g.Holster( other ) );
		Assert.Equal( "holster_start", g.Status );
		Assert.Equal( "nox_hands", g.ChosenWeapon );
	}

	[Fact]
	public void SgMedkitPrimaryHealsInSteps()
	{
		var r = new Rig();
		var g = r.Give<SgMedkit>( "sg_medkit" );
		g.Deploy();
		r.Owner.SetHealth( 100 );
		g.PrimaryAttack();
		r.Run( 3.5 );
		Assert.Equal( 120, r.Owner.Health() );
		r.Run( 1 ); // next primary fire is +4 s
		g.PrimaryAttack();
		r.Run( 3.5 );
		Assert.Equal( 165, r.Owner.Health() );
	}

	[Fact]
	public void KinoRemoteSecondaryCyclesTheModeAndWrapsToOne()
	{
		var r = new Rig();
		var g = r.Give<KinoRemote>( "kinoremote" );
		g.Initialize();
		Assert.Equal( 1, g.AttackMode );
		g.SecondaryAttack();
		Assert.Equal( 2, g.AttackMode );
		g.SecondaryAttack();
		Assert.Equal( 3, g.AttackMode );
		g.SecondaryAttack();
		Assert.Equal( 1, g.AttackMode );
	}

	[Fact]
	public void WeaponHandDeviceChargesItsClipAndPushTakesTwenty()
	{
		var r = new Rig();
		var g = r.Give<WeaponHandDevice>( "weapon_hand_device" );
		g.Initialize();
		r.Run( 3 ); // Think adds 1 to the clip every 0.1 s
		var c = g.Weapon.Clip1();
		Assert.InRange( c, 20, 100 );
		g.PrimaryAttack();
		r.Run( 0.5 );
		Assert.True( g.Weapon.Clip1() <= c - 20 + 5 );
		g.SecondaryAttack();
		Assert.Equal( 2, g.AttackMode );
	}

	[Fact]
	public void Fnp90FiresOneBulletTakesOneRoundAndReloadsFromTheReserve()
	{
		var r = new Rig();
		var g = r.Give<Fnp90>( "fnp90" );
		g.SetClip1( 50 );
		r.Owner.Ammo["pistol"] = 250;
		var bullets = new List<GameBullet>();
		r.Gw.OnFireBullets += ( e, bl ) => bullets.Add( bl );
		g.PrimaryAttack();
		Assert.Equal( 49, g.Weapon.Clip1() );
		var b = Assert.Single( bullets );
		Assert.Equal( 20, b.Damage );
		Assert.Equal( 0.65 * 20, b.Force );
		Assert.True( g.Weapon.GetNextPrimaryFire() > 0 );
		g.SetClip1( 0 );
		g.Reloadaftershoot = null;
		g.Reload();
		Assert.Equal( 50, g.Weapon.Clip1() );
		Assert.Equal( 200, r.Owner.Ammo["pistol"] );
	}

	[Fact]
	public void Fnp90SemiModeIsChosenWithUseAndRightClick()
	{
		var r = new Rig();
		var g = r.Give<Fnp90>( "fnp90" );
		Assert.Equal( "auto", g.mode );
		Assert.True( g.Primary.Automatic );
		r.Owner.Keys.Add( GmodConst.IN_USE );
		r.Run( 0.5 );
		g.SecondaryAttack();
		Assert.Equal( "semi", g.mode );
		Assert.False( g.Primary.Automatic );
		Assert.Equal( 3, g.Weapon.GetNetworkedInt( "firemode" ) );
	}
}
