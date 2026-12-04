#pragma warning disable CS0162 // the CLIENT / SERVER consts of the shim keep the "if CLIENT" blocks of the Lua; the engine layer runs the client ones
using System;
using Wire.Cap.Ents;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/weapons/wraith_grenade.lua (Ronon Dex, AlexALX): left click throws the wraiths_grenade, right click drops it as a mine.
/// GAPS: util.TraceHull traces a line (see util.TraceHull); in the Lua pPhysicsObject:SetVelocity() without an argument raises an error in the branch of a dead owner, which is not raised here.
/// </summary>
public class WraithGrenade : Swep
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("weapon")) then return end

	public WraithGrenade()
	{
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		Category = SGLanguage.GetMessage( "weapon_cat" );
		PrintName = SGLanguage.GetMessage( "weapon_wraith_grenade" );
		// end
		Author = "Ronon Dex, AlexALX";
		Contact = "";
		Purpose = "Blow Stuff Up.";
		Instructions = "";
		Base = "weapon_base";
		Slot = 4;
		SlotPos = 3;
		DrawAmmo = false;
		DrawCrosshair = true;
		ViewModel = "models/pg_props/pg_weapons/pg_wraith_hands_granate.mdl";
		WorldModel = "models/pg_props/pg_weapons/pg_wraith_hands_granate_w.mdl";
		ViewModelFOV = 65;

		/*
		if CLIENT then
			if(file.Exists("materials/VGUI/weapons/wraith_grenade.vmt","GAME")) then
				SWEP.WepSelectIcon = surface.GetTextureID("VGUI/weapons/wraith_grenade.vmt")
			end
		end*/

		HoldType = "grenade";

		Primary.ClipSize = 1;
		Primary.DefaultClip = 3;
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

	//SWEP.HitDistance = 67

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
		w.Register( "wraith_grenade", () => new WraithGrenade() );
		Load( w, () => new WraithGrenade() );
	}

	public double Ammo = 3; // SWEP.Ammo = 3
	public double? Throw; // self.Throw: a time, or false

	public override void Initialize()
	{
		SetWeaponHoldType( HoldType );
	}

	public override bool Deploy()
	{
		Weapon.SendWeaponAnim( ACT_VM_DRAW );
		return false; // the Lua function returns nothing
	}

	// if SERVER then
	const double GRENADE_RADIUS = 4.0;

	// Thanks to swep-bases code
	public Vec3 CheckThrowPosition( Entity pPlayer, Vec3 vecEye, Vec3 vecSrc )
	{
		var tr = new Wire.Gmod.Trace();
		tr.start = vecEye;
		tr.endpos = vecSrc;
		tr.mins = -Vector( GRENADE_RADIUS + 2, GRENADE_RADIUS + 2, GRENADE_RADIUS + 2 );
		tr.maxs = Vector( GRENADE_RADIUS + 2, GRENADE_RADIUS + 2, GRENADE_RADIUS + 2 );
		tr.mask = MASK_PLAYERSOLID;
		tr.filter = new System.Collections.Generic.List<Entity> { pPlayer };
		tr.collision = pPlayer.GetCollisionGroup();
		var trace = util.TraceHull( tr );

		if ( trace.Hit )
		{
			vecSrc = tr.endpos;
		}

		return vecSrc;
	}

	public void ThrowGrenade()
	{
		if ( !IsValid( this ) || !IsValid( Owner ) ) return;
		var pPlayer = Owner!;

		var vecEye = pPlayer.EyePos();
		Vec3 vForward, vRight;

		vForward = pPlayer.GetForward();
		vRight = pPlayer.GetRight();
		var vecSrc = vecEye + vForward * 18.0 + vRight * 8.0;
		vecSrc = CheckThrowPosition( pPlayer, vecEye, vecSrc );
		//	vForward.x = vForward.x + 0.1;
		//	vForward.y = vForward.y + 0.1;

		Vec3 vecThrow;
		vecThrow = pPlayer.GetVelocity();
		vecThrow = vecThrow + vForward * 1200;
		var pGrenade = ents.Create( "wraiths_grenade" );
		pGrenade.SetOwner( pPlayer );
		//pGrenade:Fire( "SetTimer", GRENADE_TIMER );
		pGrenade.SetPos( vecSrc );
		pGrenade.SetAngles( Angle( 0, 0, 0 ) );
		pGrenade.Spawn();
		pGrenade.GetPhysicsObject().SetVelocity( vecThrow );
		pGrenade.GetPhysicsObject().AddAngleVelocity( Vector( 600, math.random( -1200, 1200 ), 0 ) );

		if ( pGrenade != null )
		{
			if ( pPlayer != null && !pPlayer.Alive() )
			{
				vecThrow = pPlayer.GetVelocity();

				var pPhysicsObject = pGrenade.GetPhysicsObject();
				if ( pPhysicsObject != null )
				{
					// vecThrow = pPhysicsObject:SetVelocity();   (GAP: the call without an argument raises a Lua error)
				}
			}

			pGrenade["m_flDamage"] = null; // self.Primary.Damage is nil
			pGrenade["m_DmgRadius"] = null; // GRENADE_DAMAGE_RADIUS is a nil global
		}
	}

	public override bool Think()
	{
		if ( Throw != null && Throw < CurTime() )
		{
			ThrowGrenade();
			Throw = null; // self.Throw = false
			//self.Owner:RemoveAmmo( 1, self.Primary.Ammo );
			Ammo = Ammo - 1;
			Owner!.EmitSound( SoundsT.SwingSound, 75, math.random( 80, 120 ) );
			if ( Ammo <= 0 )
			{
				//self.Owner:StripWeapon(self:GetClass());
				Remove();
			}
			else
			{
				timer.Simple( 0.6, () =>
				{
					if ( IsValid( Weapon ) )
					{
						Weapon.SendWeaponAnim( ACT_VM_IDLE );
					}
				} );
			}
		}
		return false;
	}
	// end

	public override bool? PrimaryAttack()
	{
		//self.Owner:SetAnimation( PLAYER_ATTACK1 );
		if ( SERVER )
		{
			timer.Simple( 0.5, () =>
			{
				if ( IsValid( Owner ) )
				{
					Owner!.SetAnimation( PLAYER_ATTACK1 );
				}
			} );
		}
		Weapon.SendWeaponAnim( ACT_VM_PRIMARYATTACK );

		if ( SERVER )
		{
			Throw = CurTime() + 1.0;
		}

		SetNextPrimaryFire( CurTime() + 1.75 );
		return null;
	}

	public override bool? SecondaryAttack()
	{
		Weapon.SendWeaponAnim( ACT_VM_SECONDARYATTACK );
		if ( SERVER )
		{
			timer.Simple( 1, () =>
			{
				if ( !IsValid( this ) || !IsValid( Owner ) ) return;

				var e = (WraithsGrenade)ents.Create( "wraiths_grenade" );

				e.SetPos( Owner!.GetPos() + Vector( 20, 0, 10 ) );
				e.Spawn();
				e.Activate();
				e.Owner = Owner;
				e.Mine = true;
				e.CanExplode = CurTime() + 1;
				var p = e.GetPhysicsObject();
				if ( IsValid( p ) )
				{
					p.Wake();
					//p:AddAngleVelocity(Vector(100,50,200))
					//p:SetVelocity(self.Owner:GetAimVector()*Vector(250,250,0));
				}
				//if(IsValid(self.Owner) and self.Owner:IsPlayer()) then self:TakePrimaryAmmo(1) end; -- Take one Ammo
				Ammo = Ammo - 1;
				//self.Owner:EmitSound( Sound("WeaponFrag.Roll"), 75, math.random(80, 120) );
				if ( Ammo <= 0 )
				{
					Remove();
				}
				else
				{
					timer.Simple( 1.3, () =>
					{
						if ( IsValid( Weapon ) )
						{
							Weapon.SendWeaponAnim( ACT_VM_IDLE );
						}
					} );
				}
			} );
		}
		SetNextSecondaryFire( CurTime() + 2.5 );
		return null;
	}
}
