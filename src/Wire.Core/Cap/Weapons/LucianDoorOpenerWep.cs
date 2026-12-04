#pragma warning disable CS0162 // the CLIENT / SERVER consts of the shim keep the "if CLIENT" blocks of the Lua; the engine layer runs the client ones
using System;
using Wire.Cap.Ents;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/weapons/lucian_door_opener_wep.lua (Gmod4phun, AlexALX): sticks the lucian_door_opener onto a destiny door (cap_doors) or its frame (cap_doors_frame).
/// GAPS: SWEP:Holster(wep) returns nil in the Lua when the weapon is switched to itself, the shim answers false (GMod treats a nil return as "do not holster");
/// the doors are engine entities here, their Attached / Door fields are read through the entity table.
/// </summary>
public class LucianDoorOpenerWep : Swep
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("base")) then return end

	public LucianDoorOpenerWep()
	{
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		PrintName = SGLanguage.GetMessage( "weapon_misc_lucian_door_opener" );
		Category = SGLanguage.GetMessage( "weapon_misc_cat" );
		Instructions = SGLanguage.GetMessage( "weapon_misc_lucian_door_opener_desc" );
		// end
		Author = "Gmod4phun / AlexALX";
		Base = "weapon_base";
		Slot = 3;
		SlotPos = 3;
		DrawAmmo = false;
		DrawCrosshair = true;
		UseHands = true;
		ViewModelFOV = 54;
		ViewModel = "models/gmod4phun/c_lucian_door_opener.mdl";
		WorldModel = "models/gmod4phun/lucian_door_opener.mdl";
		HoldType = "slam";

		// primary.
		Primary.ClipSize = -1;
		Primary.DefaultClip = -1;
		Primary.Automatic = false;
		Primary.Ammo = "none";

		// secondary
		Secondary.ClipSize = -1;
		Secondary.DefaultClip = -1;
		Secondary.Automatic = false;
		Secondary.Ammo = "none";
	}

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
		w.Register( "lucian_door_opener_wep", () => new LucianDoorOpenerWep() );
		Load( w, () => new LucianDoorOpenerWep() );
	}

	public bool CanHolster;
	public string? Status, ChosenWeapon;

	public override void Initialize()
	{
		SetWeaponHoldType( HoldType );
	}

	public void DelayedAnim( double time, int anim )
	{
		timer.Simple( time, () =>
		{
			if ( !IsValid() ) return;
			SendWeaponAnim( anim );
		} );
	}

	//################### Deploy @aVoN
	public override bool Deploy()
	{
		SendWeaponAnim( ACT_VM_DRAW );
		SetNextPrimaryFire( CurTime() + 0.8 );
		SetNextSecondaryFire( CurTime() + 0.8 );
		SetHolsterDelay( 0.55 );
		DelayedAnim( 0.5, ACT_VM_IDLE );

		return true;
	}

	public void SpawnLucian()
	{
		var p = Owner!;

		//p:SelectWeapon("weapon_physgun");
		SendWeaponAnim( ACT_VM_PRIMARYATTACK );

		timer.Simple( 0.8, () =>
		{
			if ( !IsValid( this ) ) return;

			var tr = util.TraceLine( util.GetPlayerTrace( p ) );
			var pos = tr.HitPos;
			var ang = p.GetAimVector().Angle();
			ang = new Ang( 0, Lua.Mod( ang.Y + 90, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+90) % 360;

			if ( IsValid( tr.Entity ) )
			{
				//		 ang = ang + tr.Entity:GetAngles();
				//		 ang.p = 0; ang.r = (ang.r+90) % 360; ang.y = (ang.y+180) % 360;
				ang = tr.HitNormal.Angle();
				ang = new Ang( ang.P + 90, ang.Y, ang.R ); // ang.p = ang.p+90
			}

			// not tr.Entity:GetClass() == "cap_doors" is (not class) == "cap_doors", which is never true
			if ( ( IsValid( tr.Entity ) && false ) || tr.StartPos.Distance( pos ) > 75 || !IsValid( tr.Entity ) )
			{
				SendWeaponAnim( ACT_VM_IDLE );
				return;
			}

			if ( !SERVER ) return; // damn have you tested this in multiplayer? @ AlexALX

			var hit = tr.Entity!;
			if ( IsValid( hit ) && tobool( hit["Attached"] ) ) { SendWeaponAnim( ACT_VM_IDLE ); return; } // dont attach it again
			if ( IsValid( hit ) && hit["Door"] is Entity door0 && IsValid( door0 ) && tobool( door0["Attached"] ) ) { SendWeaponAnim( ACT_VM_IDLE ); return; } // dont attach it again

			if ( hit.GetClass() == "cap_doors" && hit.GetModel() == "models/madman07/doors/dest_door.mdl" )
			{
				var ent = (LucianDoorOpenerEntity)ents.Create( "lucian_door_opener" );
				ent.SetPos( hit.LocalToWorld( Vector( 0, 0, 0 ) ) );
				ent.SetAngles( hit.LocalToWorldAngles( Angle( 90, 0, 0 ) ) );
				ent.Spawn();
				ent.Activate();
				ent.Owner = p;
				ent.Touch( hit );

				var phys = ent.GetPhysicsObject();
				if ( IsValid( phys ) )
				{
					phys.EnableMotion( true );
				}

				//self:Remove()

				Owner!.ConCommand( "lastinv" );
				Owner!.StripWeapon( GetClass() );
			}
			else if ( hit.GetClass() == "cap_doors_frame" && hit.GetModel() == "models/madman07/doors/dest_frame.mdl" )
			{
				if ( !( hit["Door"] is Entity door ) || !IsValid( door ) ) return;
				var ent = (LucianDoorOpenerEntity)ents.Create( "lucian_door_opener" );
				ent.SetPos( door.LocalToWorld( Vector( 0, 0, 0 ) ) );
				ent.SetAngles( door.LocalToWorldAngles( Angle( 90, 0, 0 ) ) );
				ent.Spawn();
				ent.Activate();
				ent.Owner = p;
				ent.Touch( door );

				var phys = ent.GetPhysicsObject();
				if ( IsValid( phys ) )
				{
					phys.EnableMotion( true );
				}

				//self:Remove()
				Owner!.ConCommand( "lastinv" );
				Owner!.StripWeapon( GetClass() );
			}
		} );
	}

	//########## Take control of the MALP @RononDex
	public override bool? PrimaryAttack()
	{
		SetNextPrimaryFire( CurTime() + 1 );
		SpawnLucian();
		return null;
	}

	//########### Loose control of the MALP @RononDex
	public override bool? SecondaryAttack()
	{
		return null;
	}

	//################### Holster @aVoN
	public void SetHolsterDelay( double time )
	{
		CanHolster = false;
		timer.Simple( time, () =>
		{
			if ( !IsValid() ) return;
			CanHolster = true;
		} );
	}

	public override bool Holster( Entity? wep )
	{
		if ( this == wep )
		{
			return false; // the Lua function returns nil (GAP, see above)
		}

		if ( !CanHolster )
		{
			return false;
		}

		if ( Status == "holster_end" )
		{
			Status = "idle";
			return true;
		}

		if ( IsValid( wep ) && Status != "holster_start" )
		{
			var CT = CurTime();

			SetNextPrimaryFire( CT + 0.75 );
			SetNextSecondaryFire( CT + 0.75 );

			ChosenWeapon = wep!.GetClass();

			if ( Status != "holster_end" )
			{
				timer.Simple( 0.7, () =>
				{
					if ( IsValid( this ) && IsValid( Owner ) && Owner!.Alive() )
					{
						Status = "holster_end";
						Owner!.ConCommand( "use " + ChosenWeapon );
					}
				} );
			}

			Status = "holster_start";
			SendWeaponAnim( ACT_VM_HOLSTER ); // Animation
			SetNextPrimaryFire( CT + 1 );
			SetNextSecondaryFire( CT + 1 );
			//if SERVER then self.Owner:EmitSound(self.Sounds.Holster,90) end
		}

		return false;
	}
}
