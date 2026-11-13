using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Entities;

/// <summary>SWEP.Primary / SWEP.Secondary: clip, starting ammo, automatic fire, ammo type and the fire delay the script sets.</summary>
public sealed record WeaponSide( int ClipSize, int DefaultClip, bool Automatic, string Ammo, double? Delay );

/// <summary>The data of one CAP weapon (lua/weapons/*.lua).</summary>
public sealed record CapWeaponSpec( string Name, string PrintName, string Base, int Slot, int SlotPos, string ViewModel, string WorldModel, string HoldType, WeaponSide Primary, WeaponSide Secondary, string[] Spawns )
{
	public bool UsesAmmo => Primary.Ammo != "none";
}

public static partial class CapWeapons
{
	static readonly Dictionary<string, CapWeaponSpec> all = new( StringComparer.Ordinal );
	static bool loaded;

	static void Define( string name, string printName, string baseClass, int slot, int slotPos, string view, string world, string hold, WeaponSide p, WeaponSide s, string[] spawns )
		=> all[name] = new CapWeaponSpec( name, printName, baseClass, slot, slotPos, view, world, hold, p, s, spawns );

	static void Ensure() { if ( loaded ) return; loaded = true; Load(); }
	public static IReadOnlyCollection<string> Names { get { Ensure(); return all.Keys.ToList(); } }
	public static CapWeaponSpec? Get( string name ) { Ensure(); return all.TryGetValue( name, out var s ) ? s : null; }
}

/// <summary>
/// A carried CAP weapon: the ammo and cool down rules of weapon_base. A clip of -1 draws straight from the owner's reserve
/// (DefaultClip is then the starting reserve), a clip above 0 is reloaded from the reserve, an ammo type of "none" never runs dry.
/// </summary>
public sealed class CapWeapon
{
	public CapWeaponSpec Spec { get; }
	public int Clip { get; private set; }
	public int Reserve { get; private set; }
	public double NextPrimary { get; private set; }
	public double NextSecondary { get; private set; }

	public CapWeapon( CapWeaponSpec spec )
	{
		Spec = spec;
		var p = spec.Primary;
		if ( p.ClipSize > 0 ) { Clip = p.ClipSize; Reserve = Math.Max( 0, p.DefaultClip - p.ClipSize ); }
		else Reserve = Math.Max( 0, p.DefaultClip );
	}

	/// <summary>The ammo the primary fire can still draw.</summary>
	public int Ammo => Spec.Primary.ClipSize > 0 ? Clip : Reserve;

	/// <summary>SWEP:CanPrimaryAttack: off cool down and with ammo (weapons without ammo always can).</summary>
	public bool CanPrimaryAttack( double now ) => now >= NextPrimary && (!Spec.UsesAmmo || Ammo > 0);
	public bool CanSecondaryAttack( double now ) => now >= NextSecondary;

	/// <summary>SWEP:TakePrimaryAmmo(n): false (and nothing taken) when there is less than n.</summary>
	public bool TakePrimaryAmmo( int n )
	{
		if ( !Spec.UsesAmmo ) return true;
		if ( Ammo < n ) return false;
		if ( Spec.Primary.ClipSize > 0 ) Clip -= n; else Reserve -= n;
		return true;
	}

	/// <summary>SWEP:SetNextPrimaryFire: the script's delay if it has one, else the given one.</summary>
	public void PrimaryAttack( double now, double fallbackDelay = 0.1 )
	{
		if ( !CanPrimaryAttack( now ) ) return;
		if ( !TakePrimaryAmmo( 1 ) ) return;
		NextPrimary = now + (Spec.Primary.Delay ?? fallbackDelay);
		Fired++;
	}

	public void SecondaryAttack( double now, double fallbackDelay = 0.1 )
	{
		if ( !CanSecondaryAttack( now ) ) return;
		NextSecondary = now + (Spec.Secondary.Delay ?? fallbackDelay);
	}

	public int Fired { get; private set; }

	/// <summary>SWEP:Reload: tops the clip up from the reserve; false when there is nothing to do.</summary>
	public bool Reload()
	{
		var size = Spec.Primary.ClipSize;
		if ( size <= 0 || Clip >= size || Reserve <= 0 ) return false;
		var take = Math.Min( size - Clip, Reserve );
		Clip += take; Reserve -= take;
		return true;
	}

	/// <summary>The entity classes this weapon creates when used (grenades, props, ...).</summary>
	public IReadOnlyList<string> Spawns => Spec.Spawns;
}
