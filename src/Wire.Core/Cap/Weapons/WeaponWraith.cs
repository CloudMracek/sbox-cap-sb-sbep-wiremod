#pragma warning disable CS0162 // the CLIENT / SERVER consts of the shim keep the "if CLIENT" blocks of the Lua; the engine layer runs the client ones
using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/weapons/weapon_wraith.lua (Ronon Dex): the wraith's feeding hands. Left click hits, right click (held) drains a target within 100 units.
/// GAPS: SWEP.WepSelectIcon / surface.GetTextureID is the engine layer's; util.TraceHull traces a line (see util.TraceHull);
/// SWEP:TestAnim needs the viewmodel of the engine layer (Player:GetViewModel), it is never called by the Lua.
/// </summary>
public class WeaponWraith : Swep
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("weapon")) then return end

	public WeaponWraith()
	{
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		Category = SGLanguage.GetMessage( "weapon_cat" );
		PrintName = SGLanguage.GetMessage( "weapon_wraith" );
		// end
		Author = "Ronon Dex";
		Contact = "";
		Purpose = "Feed";
		Instructions = "";
		Base = "weapon_base";
		Slot = 1;
		SlotPos = 3;
		DrawAmmo = true;
		DrawCrosshair = true;
		ViewModel = "models/pg_props/pg_weapons/pg_wraith_hands.mdl";
		WorldModel = "models/Weapons/w_bugbait.mdl";

		// if CLIENT then SWEP.WepSelectIcon = surface.GetTextureID("VGUI/weapons/wraith_hands.vmt") (GAP, see above)

		Primary.ClipSize = -1;
		Primary.DefaultClip = -1;
		Primary.Automatic = true;
		Primary.Ammo = "none";

		Secondary.ClipSize = -1;
		Secondary.DefaultClip = -1;
		Secondary.Automatic = false;
		Secondary.Ammo = "none";
	}

	public static class SoundsT
	{
		public static readonly string feeling = Sound( "weapons/wraith_feeding.wav" );
		public static readonly string SwingSound = Sound( "weapons/slam/throw.wav" );
		public static readonly string HitSound = Sound( "Flesh.ImpactHard" );
	}

	public double HitDistance = 67;

	/// <summary>The file level part: list.Set("CAP.Weapon", SWEP.PrintName or "", SWEP), run once per world.</summary>
	public static void Load( GmodWorld w, Func<Swep> make )
	{
		w.Enter();
		var swep = make();
		list.Set( "CAP.Weapon", swep.PrintName ?? "", swep );
	}

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "weapon_wraith", () => new WeaponWraith() );
		Load( w, () => new WeaponWraith() );
	}

	public override bool Deploy()
	{
		Weapon.SendWeaponAnim( ACT_VM_DRAW );
		return false; // the Lua function returns nothing
	}

	public override bool Holster()
	{
		//Set the movement values back to default, when you holster.
		Owner!.SetJumpPower( 200 );
		Owner!.SetRunSpeed( 500 );

		return true;
	}

	public double NextHit;
	public string Hit = "";

	public override void Initialize()
	{
		NextHit = 0;
		Hit = Sound( "player/pl_fallpain1.wav" );
		SetWeaponHoldType( "fist" );
	}

	public override bool? PrimaryAttack()
	{
		if ( CurTime() < NextHit ) return null;
		NextHit = CurTime() + 0.65;

		Owner!.SetAnimation( PLAYER_ATTACK1 );
		Weapon.SendWeaponAnim( ACT_VM_PRIMARYATTACK_1 );

		timer.Simple( 0.57, () => { if ( IsValid( this ) ) Weapon.SendWeaponAnim( ACT_VM_IDLE ); } );

		if ( SERVER )
		{
			Owner!.EmitSound( SoundsT.SwingSound );
			DealDamage();
		}
		return null;
	}

	public override bool? SecondaryAttack()
	{
		if ( CurTime() < NextHit ) return null;
		NextHit = CurTime() + 0.55;
		timer.Simple( 0.47, () => { if ( IsValid( this ) ) Weapon.SendWeaponAnim( ACT_VM_IDLE ); } );
		timer.Simple( 0.1, () =>
		{
			if ( IsValid( this ) )
			{
				Owner!.SetAnimation( PLAYER_ATTACK1 );
				Weapon.SendWeaponAnim( ACT_VM_PRIMARYATTACK_2 );
				Weapon.SetNextSecondaryFire( CurTime() + 0.5 );
			}
		} );
		return null;
	}

	public void DealDamage()
	{
		var t = new Wire.Gmod.Trace();
		t.start = Owner!.GetShootPos();
		t.endpos = Owner.GetShootPos() + Owner.GetAimVector() * HitDistance;
		t.filter = new List<Entity> { Owner };
		var tr = util.TraceLine( t );

		if ( !IsValid( tr.Entity ) )
		{
			var h = new Wire.Gmod.Trace();
			h.start = Owner.GetShootPos();
			h.endpos = Owner.GetShootPos() + Owner.GetAimVector() * HitDistance;
			h.filter = new List<Entity> { Owner };
			h.mins = Owner.OBBMins() / 3;
			h.maxs = Owner.OBBMaxs() / 3;
			tr = util.TraceHull( h );
		}

		if ( tr.Hit ) Owner.EmitSound( SoundsT.HitSound );

		if ( IsValid( tr.Entity ) )
		{
			var dmginfo = new Wire.Gmod.DamageInfo();
			dmginfo.SetDamage( 20 );
			dmginfo.SetDamageForce( Owner.GetRight() * 49125 + Owner.GetForward() * 99984 );
			dmginfo.SetInflictor( this );
			Entity attacker = Owner;
			if ( !IsValid( attacker ) ) attacker = this;
			dmginfo.SetAttacker( attacker );

			tr.Entity!.TakeDamageInfo( dmginfo );
		}
	}

	// if SERVER then

	static double col = 255;
	/// <summary>SWEP.Sound / SWEP.SoundTime (Sound is the global function here).</summary>
	public bool Sound_;
	public double? SoundTime;

	public override bool Think()
	{
		if ( !SERVER ) return false;
		if ( Owner!.KeyDown( IN_ATTACK2 ) )
		{
			var eye_trace = Owner.GetEyeTrace();
			var e = eye_trace.Entity;
			var pos = Owner.GetPos();

			if ( IsValid( e ) )
			{
				var target_pos = e!.GetPos();
				var dist = ( pos - target_pos ).Length;
				if ( dist < 100 )
				{
					if ( Owner.Health() < 500 )
					{
						if ( e.IsNPC() )
						{
							var @class = e.GetClass();
							if ( @class == "npc_manhack" ) return false;
							if ( @class == "npc_rollermine" ) return false;
							//e:SetHealth(e:Health()-1);
							e.TakeDamage( 1, Owner );
							Owner.SetHealth( Owner.Health() + 1 );
							if ( col > 90 )
							{
								col = col - 0.2;
							}
							//e:SetColor(Color(col,col,col,255));
							if ( !Sound_ )
							{
								Owner.EmitSound( SoundsT.feeling, 100, 100 );
								Sound_ = true;
								SoundTime = CurTime() + 2;
							}
						}
						else if ( e.IsPlayer() )
						{
							//e:SetHealth(e:Health()-1);
							if ( !e.HasGodMode() )
							{
								e.TakeDamage( 1, Owner );
								if ( !( e["pShielded"] is true ) )
								{
									Owner.SetHealth( Owner.Health() + 1 );
								}
							}
							if ( !Sound_ )
							{
								Owner.EmitSound( SoundsT.feeling, 100, 100 );
								Sound_ = true;
								SoundTime = CurTime() + 2;
							}
						}
					}
				}
			}
		}
		else
		{
			if ( SoundTime != null && SoundTime < CurTime() )
			{
				Sound_ = false;
			}
		}

		if ( Owner.Health() > 200 )
		{
			Owner.SetRunSpeed( 750 );
		}
		else if ( Owner.Health() > 300 )
		{
			Owner.SetRunSpeed( 850 );
		}
		else if ( Owner.Health() > 400 )
		{
			Owner.SetJumpPower( 400 );
		}
		else if ( Owner.Health() >= 500 )
		{
			Owner.SetRunSpeed( 1000 );
			Owner.SetJumpPower( 800 );
		}
		return false;
	}

	public void TestAnim()
	{
		var vm = Owner!.GetViewModel();
		var seq = vm!.LookupSequence( "attackRight" );
		vm.SetSequence( seq );
	}
	// end
}
