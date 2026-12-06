using System;
using static Wire.Gmod.Gmod;

namespace Wire.Gmod;

/// <summary>
/// lua/autorun/swep_fix.lua (SWEP Multiplayer Fix by aVoN): the CLIENT side of a SWEP calls SWEP:PrimaryAttack / SecondaryAttack again and again
/// until the server says "NextPrimaryFire is in X seconds"; the file overrides Weapon:SetNextPrimaryFire / SetNextSecondaryFire to compensate for ping.
/// The file's first statement is "if SERVER then AddCSLuaFile(...) return end", so the whole body is client only.
/// GAPS: S&box has no client-predicted weapon firing path in this port (weapons run on the host), so nothing calls this; the Lua swaps the SWEP's
/// PrimaryAttack/SecondaryAttack fields for the wrapper at run time, which a C# virtual cannot, so the wrapper is <see cref="PrimaryAttack"/> /
/// <see cref="SecondaryAttack"/> taking the original as a delegate. Player:Ping() is the engine's (a delegate on <see cref="Ping"/>, 0 until the engine layer sets it).
/// </summary>
public static class SwepFix
{
	// local COMPENSATION = 7; -- Ammount of compensation for Ping. I'm not suggesting to put this at any other value than 7
	const double COMPENSATION = 7;

	/// <summary>Player:Ping() (engine): the owner's ping in ms.</summary>
	public static Func<Entity, double> Ping = _ => 0;

	// self.__NextPrimaryAttack / self.__NextSecondaryAttack: fields of the SWEP (see the partial Swep below)
	static double? __NextPrimaryAttack( Swep self ) => self.__NextPrimaryAttack;
	static double? __NextSecondaryAttack( Swep self ) => self.__NextSecondaryAttack;

	//################### The actual fix @aVoN
	public static object? PrimaryAttack( Swep self, Func<object?> __PrimaryAttack )
	{
		if ( __PrimaryAttack != null && (__NextPrimaryAttack( self ) ?? 0) < CurTime() )
		{
			return __PrimaryAttack();
		}
		return null;
	}
	public static object? SecondaryAttack( Swep self, Func<object?> __SecondaryAttack )
	{
		if ( __SecondaryAttack != null && (__NextSecondaryAttack( self ) ?? 0) < CurTime() ) return __SecondaryAttack();
		return null;
	}

	//################### Overwrite SWEP:SetNextPrimaryFire to compensate lag @aVoN
	public static void SetNextPrimaryFire( Swep self, double? delay )
	{
		self.SetNextPrimaryFire( delay ?? 0 ); // Even if this does not seem have an effect, I do not want to destroy scripts which are relying on this
		if ( IsValid( self.Owner ) && self.Owner!.IsPlayer() )
		{
			var time = CurTime();
			// The Clientside fixed "NextPrimaryAttack" - First we wait until the server should have told the client when he can shoot again. Then we use GMod's internals
			var d = (delay ?? time) - time; // SWEP's delay
			// If the ping is greater than the delay, we add some extra compensation
			if ( (Ping( self.Owner ) + COMPENSATION) / 1000 > d ) d = d + COMPENSATION / 1000;
			self.__NextPrimaryAttack = d + time;
		}
	}

	//################### Overwrite SWEP:SetNextSecondaryFire to compensate lag @aVoN
	public static void SetNextSecondaryFire( Swep self, double? delay )
	{
		self.SetNextSecondaryFire( delay ?? 0 ); // Even if this does not seem have an effect, I do not want to destroy scripts which are relying on this
		if ( IsValid( self.Owner ) && self.Owner!.IsPlayer() )
		{
			var time = CurTime();
			var d = (delay ?? time) - time; // SWEP's delay
			if ( (Ping( self.Owner ) + COMPENSATION) / 1000 > d ) d = d + COMPENSATION / 1000;
			self.__NextSecondaryAttack = d + time;
		}
	}
}

public abstract partial class Swep
{
	/// <summary>self.__NextPrimaryAttack / self.__NextSecondaryAttack (swep_fix.lua): nil until SetNextPrimaryFire / SetNextSecondaryFire ran on a player-held weapon.</summary>
	public double? __NextPrimaryAttack, __NextSecondaryAttack;
}
