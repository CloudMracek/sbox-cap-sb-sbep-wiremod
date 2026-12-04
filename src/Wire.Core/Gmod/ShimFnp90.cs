using System;
using System.Collections.Generic;

namespace Wire.Gmod;

public static partial class GmodConst
{
	// wiki.facepunch.com/gmod/Enums/ACT (read twice: ACT_VM_IDLE_EMPTY 523, ACT_VM_IDLE_2 531, ACT_VM_UNDEPLOY 542, ACT_VM_DEPLOY_1 560, ACT_TURNLEFT45 459)
	public const int CONTENTS_AUX = 0x4, CONTENTS_GRATE = 0x8, ACT_VM_IDLE_EMPTY = 523, ACT_VM_IDLE_2 = 531, ACT_VM_UNDEPLOY = 542, ACT_VM_DEPLOY_1 = 560, ACT_TURNLEFT45 = 459;
}

public sealed partial class GmodWorld
{
	/// <summary>Player:ViewPunch(angle): the engine layer kicks the view of the player.</summary>
	public event Action<Entity, Ang>? OnViewPunch;
	internal void RaiseViewPunch( Entity e, Ang a ) => OnViewPunch?.Invoke( e, a );
	/// <summary>Player:MuzzleFlash(): the engine layer plays the muzzle flash of the active weapon.</summary>
	public event Action<Entity>? OnMuzzleFlash;
	internal void RaiseMuzzleFlash( Entity e ) => OnMuzzleFlash?.Invoke( e );
	/// <summary>Player:ShouldDrawLocalPlayer() (client): the engine layer knows whether the camera is in third person.</summary>
	public Func<Entity, bool>? ShouldDrawLocalPlayerProvider;
}

public partial class Entity
{
	/// <summary>Player:ViewPunch(angle) (<see cref="GmodWorld.OnViewPunch"/>). The Lua guards it with <c>if (self.Owner.ViewPunch)</c>, which is true for every player.</summary>
	public void ViewPunch( Ang a ) => World.RaiseViewPunch( this, a );
	/// <summary>Player:MuzzleFlash() / NPC:MuzzleFlash() (<see cref="GmodWorld.OnMuzzleFlash"/>).</summary>
	public void MuzzleFlash() => World.RaiseMuzzleFlash( this );
	/// <summary>Player:ShouldDrawLocalPlayer().</summary>
	public bool ShouldDrawLocalPlayer() => World.ShouldDrawLocalPlayerProvider?.Invoke( this ) ?? false;
}

public partial class Swep
{
	/// <summary>
	/// Weapon:DefaultReload(act): plays the animation and refills the clip from the reserve of the owner. GAP: the engine refills at the end of
	/// the animation, the shim at once. False when the clip is full or there is no ammo.
	/// </summary>
	public bool DefaultReload( int act )
	{
		var max = Primary.ClipSize;
		var cur = Math.Max( Clip1(), 0 );
		var have = Ammo1();
		if ( Owner == null || max <= 0 || cur >= max || have <= 0 ) return false;
		SendWeaponAnim( act );
		var n = Math.Min( max - cur, have );
		Owner.RemoveAmmo( n, Primary.Ammo );
		SetClip1( cur + n );
		return true;
	}
}

public static partial class surface
{
	/// <summary>surface.ScreenWidth().</summary>
	public static double ScreenWidth() => Gmod.ScreenW;
	/// <summary>surface.ScreenHeight().</summary>
	public static double ScreenHeight() => Gmod.ScreenH;
}

/// <summary>The CUserCmd of the CreateMove hook: the view angles of the player this tick.</summary>
public sealed class CUserCmd
{
	Ang viewAngles;
	public CUserCmd( Ang viewAngles ) => this.viewAngles = viewAngles;
	public Ang GetViewAngles() => viewAngles;
	public void SetViewAngles( Ang a ) => viewAngles = a;
}
