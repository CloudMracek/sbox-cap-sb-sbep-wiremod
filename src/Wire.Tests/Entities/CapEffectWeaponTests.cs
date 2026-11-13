using System.Linq;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

/// <summary>The CAP effects and weapons: the data of every file and the rules built on it.</summary>
public class CapEffectWeaponTests
{
	[Theory]
	[InlineData( "ag3_beams", 2.7, 3, 0, 0 )]
	[InlineData( "arthur_cloak", null, 1, 0, 0 )]
	[InlineData( "arthur_cloak_light", null, 0, 0, 0 )]
	[InlineData( "avon_energy_muzzle", null, 0, 0, 0 )]
	[InlineData( "bullet_tracer", 4.0, 2, 0, 1 )]
	[InlineData( "cloaking", null, 0, 0, 0 )]
	[InlineData( "com_device_light", null, 0, 0, 0 )]
	[InlineData( "const_shield", null, 0, 0, 0 )]
	[InlineData( "dakara_charging", null, 1, 0, 0 )]
	[InlineData( "dakara_wave", null, 1, 0, 0 )]
	[InlineData( "destiny_launch", null, 0, 0, 0 )]
	[InlineData( "directional_nuke", 25.0, 1, 0, 0 )]
	[InlineData( "dirtyxplo", null, 0, 0, 0 )]
	[InlineData( "effect_hit_fnp90", null, 0, 0, 0 )]
	[InlineData( "energy_beam", null, 4, 0, 0 )]
	[InlineData( "energy_explosion", null, 0, 1, 0 )]
	[InlineData( "energy_glow", null, 2, 0, 0 )]
	[InlineData( "energy_hit", null, 0, 1, 0 )]
	[InlineData( "energy_impact", null, 0, 0, 0 )]
	[InlineData( "energy_laser_2p", null, 4, 0, 0 )]
	[InlineData( "energy_muzzle", null, 0, 0, 0 )]
	[InlineData( "energy_muzzle_asuran", null, 0, 0, 0 )]
	[InlineData( "eventhorizon_collapse", null, 2, 0, 0 )]
	[InlineData( "eventhorizon_open", null, 2, 0, 0 )]
	[InlineData( "eventhorizon_refract", null, 1, 0, 0 )]
	[InlineData( "eventhorizon_stabilize", null, 1, 0, 0 )]
	[InlineData( "gate_enter", null, 1, 0, 0 )]
	[InlineData( "gate_enter_kawoosh", null, 1, 0, 0 )]
	[InlineData( "gate_enter_super", null, 1, 0, 0 )]
	[InlineData( "gate_nuke_explosion", 25.0, 3, 0, 1 )]
	[InlineData( "gate_nuke_explosion_bits", null, 1, 0, 0 )]
	[InlineData( "gateweapon_beams", null, 4, 0, 0 )]
	[InlineData( "gateweapon_out", null, 4, 0, 0 )]
	[InlineData( "hd_kill", null, 0, 0, 0 )]
	[InlineData( "hd_push", null, 1, 0, 0 )]
	[InlineData( "hyperspace", 10.0, 0, 0, 0 )]
	[InlineData( "icarus_zap", null, 1, 0, 0 )]
	[InlineData( "inbeam", 2.0, 5, 0, 0 )]
	[InlineData( "iris_buble", null, 2, 0, 0 )]
	[InlineData( "mcd_spawn", 350.0, 1, 0, 0 )]
	[InlineData( "old_propspawn", null, 2, 0, 0 )]
	[InlineData( "oneillbeam", null, 4, 0, 0 )]
	[InlineData( "pshield", 1.0, 1, 0, 0 )]
	[InlineData( "pshield_hit", 0.5, 1, 0, 0 )]
	[InlineData( "red_tracer", null, 1, 0, 0 )]
	[InlineData( "shield_core_flash", null, 2, 0, 0 )]
	[InlineData( "shield_core_flash_atl", null, 2, 0, 0 )]
	[InlineData( "shield_core_hit", 0.0, 0, 0, 0 )]
	[InlineData( "shield_core_hit_atl", 0.0, 0, 0, 0 )]
	[InlineData( "shield_core_preview", null, 2, 0, 0 )]
	[InlineData( "shield_engage", null, 2, 0, 0 )]
	[InlineData( "shield_hit", 0.0, 0, 0, 0 )]
	[InlineData( "ship_shield_engage", null, 2, 0, 0 )]
	[InlineData( "sodan_cloak", null, 1, 0, 0 )]
	[InlineData( "stargate_kawoosh", null, 0, 0, 0 )]
	[InlineData( "stargate_kawoosh_movie", null, 0, 0, 0 )]
	[InlineData( "tac_smoke", null, 0, 0, 0 )]
	[InlineData( "tampered_zpm_nuke", 25.0, 1, 0, 0 )]
	[InlineData( "teleport_effect", null, 2, 0, 0 )]
	[InlineData( "tokra_shield", null, 2, 0, 0 )]
	[InlineData( "transportcore", 350.0, 1, 0, 0 )]
	[InlineData( "unstable", 30.0, 4, 0, 1 )]
	[InlineData( "unstable_zap", 0.5, 2, 0, 1 )]
	[InlineData( "unstable_zap_explosion", null, 0, 0, 0 )]
	[InlineData( "wraith_effect", null, 1, 0, 0 )]
	[InlineData( "wraithbeam", null, 0, 0, 0 )]
	[InlineData( "zat_disintegrate", null, 0, 0, 0 )]
	[InlineData( "zat_impact", null, 1, 0, 0 )]
	[InlineData( "zat_tracer", null, 2, 0, 0 )]
	public void EveryEffectHasItsData( string name, double? life, int materials, int sounds, int children )
	{
		var e = CapEffects.Get( name );
		Assert.NotNull( e );
		Assert.Equal( name, e!.Name );
		Assert.Equal( life, e.Life );
		Assert.Equal( materials, e.Materials.Length );
		Assert.Equal( sounds, e.Sounds.Length );
		Assert.Equal( children, e.Spawns.Length );
		Assert.All( e.Spawns, k => Assert.True( CapEffects.Has( k ) ) );
	}

	[Fact]
	public void SixtyNineEffects() => Assert.Equal( 69, CapEffects.Names.Count );

	[Fact]
	public void EffectLookupIsCaseInsensitive()
	{
		Assert.Same( CapEffects.Get( "unstable_zap" ), CapEffects.Get( "Unstable_Zap" ) );
		Assert.Null( CapEffects.Get( "nope" ) );
		Assert.False( CapEffects.Alive( "nope", 0 ) );
	}

	[Fact]
	public void TimedEffectsDieAfterTheirLifetime()
	{
		var timed = CapEffects.Names.Select( CapEffects.Get ).First( e => e!.Life is > 0 )!;
		Assert.True( CapEffects.Alive( timed.Name, 0 ) );
		Assert.True( CapEffects.Alive( timed.Name, timed.Life!.Value ) );
		Assert.False( CapEffects.Alive( timed.Name, timed.Life.Value + 0.01 ) );
		var open = CapEffects.Names.Select( CapEffects.Get ).First( e => e!.Life == null )!;
		Assert.True( CapEffects.Alive( open.Name, 1e6 ) );
	}

	[Fact]
	public void ZapChainRaisesItsExplosion()
	{
		var chain = CapEffects.Chain( "unstable_zap" );
		Assert.Equal( "unstable_zap", chain[0] );
		Assert.Contains( "unstable_zap_explosion", chain );
		Assert.Empty( CapEffects.Chain( "nope" ) );
	}

	[Fact]
	public void ChainsAreFiniteAndRepeatNothing()
	{
		foreach ( var n in CapEffects.Names )
		{
			var chain = CapEffects.Chain( n );
			Assert.Equal( chain.Count, chain.Distinct().Count() );
			Assert.Equal( n, chain[0] );
		}
	}

	[Fact]
	public void ResourcesGatherTheWholeChain()
	{
		var (mats, sounds) = CapEffects.Resources( "unstable_zap" );
		Assert.Contains( "particle/redblacklargebeam", mats );
		Assert.Equal( mats.Count, mats.Distinct().Count() );
		Assert.Equal( sounds.Count, sounds.Distinct().Count() );
	}

	// ---- weapons ----

	[Theory]
	[InlineData( "atanik_armband", 1, 5, -1, -1, "none", 0 )]
	[InlineData( "dagger", 3, 3, -1, -1, "none", 0 )]
	[InlineData( "fnp90", 2, 1, 50, 300, "pistol", 0 )]
	[InlineData( "goauld_dhd", 3, 3, -1, -1, "none", 1 )]
	[InlineData( "kinoremote", 3, 3, -1, -1, "none", 0 )]
	[InlineData( "lsd", 3, 3, -1, -1, "none", 0 )]
	[InlineData( "lucian_door_opener_wep", 3, 3, -1, -1, "none", 1 )]
	[InlineData( "minidrone_key", 3, 3, -1, -1, "none", 1 )]
	[InlineData( "nox_hands", 1, 5, -1, -1, "none", 0 )]
	[InlineData( "ori_staff_weapon", 3, 3, -1, 100, "HelicopterGun", 1 )]
	[InlineData( "personal_shield", 3, 5, -1, -1, "none", 0 )]
	[InlineData( "sg_adrenaline", 1, 1, -1, -1, "", 0 )]
	[InlineData( "sg_medkit", 1, 1, -1, -1, "", 1 )]
	[InlineData( "sodan_cloak", 3, 4, -1, -1, "none", 0 )]
	[InlineData( "v_virus", 3, 3, -1, -1, "none", 1 )]
	[InlineData( "weapon_asura", 3, 3, -1, 100, "HelicopterGun", 1 )]
	[InlineData( "weapon_dexgun", 1, 3, -1, 100, "HelicopterGun", 2 )]
	[InlineData( "weapon_gdo", 4, 0, -1, -1, "none", 0 )]
	[InlineData( "weapon_hand_device", 3, 3, -1, 100, "Battery", 0 )]
	[InlineData( "weapon_jumper_remote", 3, 3, -1, -1, "none", 0 )]
	[InlineData( "weapon_malp_remote", 3, 3, -1, -1, "none", 0 )]
	[InlineData( "weapon_ringcaller", 1, 5, -1, -1, "none", 0 )]
	[InlineData( "weapon_sg_tac", 4, 3, 1, 3, "none", 1 )]
	[InlineData( "weapon_staff", 2, 3, -1, 100, "CombineCannon", 1 )]
	[InlineData( "weapon_wraith", 1, 3, -1, -1, "none", 0 )]
	[InlineData( "weapon_zat", 1, 4, -1, 50, "GaussEnergy", 1 )]
	[InlineData( "wraith_blaster", 2, 3, -1, 100, "HelicopterGun", 2 )]
	[InlineData( "wraith_grenade", 4, 3, 1, 3, "none", 1 )]
	public void EveryWeaponHasItsData( string name, int slot, int slotPos, int clip, int defaultClip, string ammo, int spawns )
	{
		var w = CapWeapons.Get( name );
		Assert.NotNull( w );
		Assert.Equal( slot, w!.Slot );
		Assert.Equal( slotPos, w.SlotPos );
		Assert.Equal( clip, w.Primary.ClipSize );
		Assert.Equal( defaultClip, w.Primary.DefaultClip );
		Assert.Equal( ammo, w.Primary.Ammo );
		Assert.Equal( spawns, w.Spawns.Length );
		Assert.False( string.IsNullOrEmpty( w.PrintName ) );
		Assert.Equal( clip > 0 ? clip : defaultClip < 0 ? 0 : defaultClip, new CapWeapon( w ).Ammo + (clip > 0 ? 0 : 0) );
	}

	[Fact]
	public void TwentyEightWeapons() => Assert.Equal( 28, CapWeapons.Names.Count );

	[Fact]
	public void ZatDrawsFromTheReserveAndCoolsDown()
	{
		var zat = new CapWeapon( CapWeapons.Get( "weapon_zat" )! );
		Assert.Equal( 50, zat.Ammo );
		Assert.True( zat.CanPrimaryAttack( 0 ) );
		zat.PrimaryAttack( 10, 0.5 );
		Assert.Equal( 49, zat.Ammo );
		Assert.False( zat.CanPrimaryAttack( 10.2 ) );
		Assert.True( zat.CanPrimaryAttack( 10.5 ) );
		Assert.Equal( 1, zat.Fired );
	}

	[Fact]
	public void ClipWeaponReloadsFromTheReserve()
	{
		var p90 = new CapWeapon( CapWeapons.Get( "fnp90" )! );
		Assert.Equal( 50, p90.Clip );
		Assert.Equal( 250, p90.Reserve );
		Assert.True( p90.TakePrimaryAmmo( 30 ) );
		Assert.Equal( 20, p90.Clip );
		Assert.False( p90.TakePrimaryAmmo( 21 ) );
		Assert.Equal( 20, p90.Clip );
		Assert.True( p90.Reload() );
		Assert.Equal( (50, 220), (p90.Clip, p90.Reserve) );
		Assert.False( p90.Reload() );
	}

	[Fact]
	public void EmptyWeaponCannotFireButAmmolessAlwaysCan()
	{
		var p90 = new CapWeapon( CapWeapons.Get( "fnp90" )! );
		p90.TakePrimaryAmmo( 50 );
		Assert.False( p90.CanPrimaryAttack( 0 ) );
		var dagger = new CapWeapon( CapWeapons.Get( "dagger" )! );
		Assert.True( dagger.TakePrimaryAmmo( 99 ) );
		Assert.True( dagger.CanPrimaryAttack( 0 ) );
		dagger.PrimaryAttack( 1, 0.4 );
		Assert.False( dagger.CanPrimaryAttack( 1.2 ) );
		dagger.SecondaryAttack( 1, 2 );
		Assert.False( dagger.CanSecondaryAttack( 2.9 ) );
		Assert.True( dagger.CanSecondaryAttack( 3 ) );
	}

	[Fact]
	public void GoauldDhdSpawnsItsProp()
	{
		var w = new CapWeapon( CapWeapons.Get( "goauld_dhd" )! );
		Assert.Equal( new[] { "goauld_dhd_prop" }, w.Spawns );
		Assert.Null( CapWeapons.Get( "nope" ) );
	}
}
