#pragma warning disable CS0162 // the CLIENT / SERVER consts of the shim keep the "if CLIENT" blocks of the Lua; the engine layer runs the client ones
using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/weapons/sg_medkit.lua (Gmod4phun, Progsys, AlexALX): the atlantis medkit. Left click injects the adrenaline (health 120, 165, 200, then death),
/// right click throws the sg_adrenaline_thrown.
/// GAPS: SWEP.WepSelectIcon / surface.GetTextureID is the engine layer's.
/// </summary>
public class SgMedkit : Swep
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("weapon")) then return end

	public SgMedkit()
	{
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		PrintName = SGLanguage.GetMessage( "weapon_misc_atl_medkit" );
		Category = SGLanguage.GetMessage( "weapon_misc_cat" );
		// end

		// if CLIENT then SWEP.WepSelectIcon = surface.GetTextureID("VGUI/weapons/sg_medkit.vmt") (GAP, see above)

		Author = "Gmod4phun, Progsys, AlexALX";
		Purpose = "Give medical supplies to your friends.";
		Instructions = "Left click to heal yourself. Right click to throw Adrenaline.";

		AdminSpawnable = false;
		Spawnable = false;

		ViewModelFOV = 64;
		ViewModel = "models/pg_props/pg_weapons/pg_healthkit_v.mdl";
		WorldModel = "models/pg_props/pg_weapons/pg_healthkit_w.mdl";

		AutoSwitchTo = false;
		AutoSwitchFrom = true;

		Slot = 1;
		SlotPos = 1;

		HoldType = "slam";

		FiresUnderwater = true;

		Weight = 5;

		DrawCrosshair = false;

		DrawAmmo = true;

		ReloadSound = "";

		Base = "weapon_base"; // SWEP.base

		Primary.Damage = 0;
		Primary.ClipSize = -1;
		Primary.Ammo = "";
		Primary.DefaultClip = -1;
		Primary.NumberofShots = 1;
		Primary.Automatic = false;
		Primary.Delay = 2;
		Primary.Cone = 0;

		Secondary.NumberofShots = 0;
		Secondary.Force = 0;
		Secondary.Spread = 0;
		Secondary.Sound = "";
		Secondary.DefaultClip = -1;
		Secondary.Automatic = false;
		Secondary.Ammo = "";
		Secondary.Recoil = 0;
		Secondary.Delay = 2;
		Secondary.TakeAmmo = 0;
		Secondary.ClipSize = -1;
		Secondary.Damage = 0;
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
		w.Register( "sg_medkit", () => new SgMedkit() );
		Load( w, () => new SgMedkit() );
	}

	public override void Initialize()
	{
		SetWeaponHoldType( HoldType );
	}

	public override bool Deploy()
	{
		SendWeaponAnim( ACT_VM_DRAW );
		SetNextPrimaryFire( CurTime() + 0.8 );
		SetNextSecondaryFire( CurTime() + 0.8 );

		timer.Simple( 0.4, () =>
		{
			if ( IsValid( this ) )
			{
				SendWeaponAnim( ACT_VM_IDLE );
			}
		} );
		return true;
	}

	public override bool? PrimaryAttack()
	{
		SendWeaponAnim( ACT_VM_SECONDARYATTACK );
		SetNextPrimaryFire( CurTime() + 4 );
		SetNextSecondaryFire( CurTime() + 4 );

		if ( SERVER )
		{
			timer.Simple( 3, () =>
			{
				if ( IsValid( this ) && IsValid( Owner ) )
				{
					if ( Owner!.Health() < 120 )
					{
						Owner.SetHealth( 120 );
					}
					else
					{
						if ( Owner.Health() < 165 )
						{
							Owner.SetHealth( 165 );
						}
						else
						{
							if ( Owner.Health() < 200 )
							{
								Owner.SetHealth( 200 );
								var ply = Owner;
								timer.Create( "SGAdrenaline.Kill" + ply.EntIndex(), 15.0, 1, () =>
								{
									if ( IsValid( ply ) && ply.Health() >= 180 )
									{
										ply.Kill();
									}
								} );
							}
							else
							{
								Owner.Kill();
							}
						}
						if ( Owner.Alive() )
						{
							Owner.SetNWBool( "SGAdrenaline_Heal", true );
						}
					}
				}
			} );
		}

		timer.Simple( 3.7, () =>
		{
			if ( IsValid( this ) )
			{
				SendWeaponAnim( ACT_VM_IDLE );
			}
		} );

		timer.Simple( 2.6, () =>
		{
			if ( IsValid( this ) )
			{
				EmitSound( "weapons/slam/mine_mode.wav", 100, 100 );
			}
		} );

		timer.Simple( 0.8, () =>
		{
			if ( IsValid( this ) )
			{
				EmitSound( "doors/door1_move.wav", 100, 200 );
			}
		} );

		timer.Simple( 2.2, () =>
		{
			if ( IsValid( this ) )
			{
				EmitSound( "doors/wood_stop1.wav", 100, 200 );
			}
		} );

		timer.Simple( 2.2, () =>
		{
			if ( IsValid( this ) )
			{
				EmitSound( "weapons/p90/p90_clipout.wav", 40, 170 );
			}
		} );

		timer.Simple( 1.6, () =>
		{
			if ( IsValid( this ) )
			{
				EmitSound( "npc/combine_soldier/gear6.wav", 80, 120 );
			}
		} );
		return null;
	}

	public override bool? SecondaryAttack()
	{
		SendWeaponAnim( ACT_VM_PRIMARYATTACK_2 );
		SetNextPrimaryFire( CurTime() + 4 );
		SetNextSecondaryFire( CurTime() + 4 );

		if ( SERVER )
		{
			timer.Simple( 2.8, () =>
			{
				if ( IsValid( this ) && IsValid( Owner ) )
				{
					var ply = Owner!;
					var tr = ply.GetEyeTraceNoCursor();
					var ent = ents.Create( "sg_adrenaline_thrown" );
					ent.SetPos( tr.StartPos + ply.GetAimVector() - Vector( 0, 0, 15 ) );
					ent.SetAngles( Angle( 0, ply.EyeAngles().Y, 0 ) );
					ent.Spawn();
					ent.Activate();
					ent.PhysicsInit( SOLID_VPHYSICS );
					ent.SetMoveType( MOVETYPE_VPHYSICS );
					ent.SetSolid( SOLID_VPHYSICS );
					ent.SetOwner( ply );
					var phys = ent.GetPhysicsObject();
					if ( IsValid( phys ) )
					{
						timer.Simple( 0.2, () => { if ( IsValid( ent ) ) { ent.SetOwner( NULL ); } } );
						phys.Wake();
						phys.AddAngleVelocity( Vector( 100, 50, 100 ) );
						var aim = ply.GetAimVector();
						phys.SetVelocity( Vector( aim.X * 250, aim.Y * 250, 0 ) ); // ply:GetAimVector()*Vector(250,250,0)
					}
					else
					{
						ent.Remove();
					}
				}
			} );
		}

		timer.Simple( 3.48, () =>
		{
			if ( IsValid( this ) )
			{
				SendWeaponAnim( ACT_VM_IDLE );
			}
		} );

		timer.Simple( 0.8, () =>
		{
			if ( IsValid( this ) )
			{
				EmitSound( "doors/door1_move.wav", 100, 200 );
			}
		} );

		timer.Simple( 2.2, () =>
		{
			if ( IsValid( this ) )
			{
				EmitSound( "doors/wood_stop1.wav", 100, 200 );
			}
		} );

		timer.Simple( 1.6, () =>
		{
			if ( IsValid( this ) )
			{
				EmitSound( "npc/combine_soldier/gear6.wav", 80, 120 );
			}
		} );

		timer.Simple( 2.7, () =>
		{
			if ( IsValid( this ) )
			{
				EmitSound( "physics/cardboard/cardboard_box_break3.wav", 80, 180 );
			}
		} );
		return null;
	}

	public override void Reload()
	{
	}
}
