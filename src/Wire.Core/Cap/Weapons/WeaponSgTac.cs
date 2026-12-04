#pragma warning disable CS0162 // the CLIENT / SERVER consts of the shim keep the "if CLIENT" blocks of the Lua; the engine layer runs the client ones
using System;
using Wire.Cap.Ents;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/weapons/weapon_sg_tac.lua (Ronon Dex, Rafael De Jongh, AlexALX): throws the tac_bomb. Left click throws (or, with a tac out, destroys it or starts its smoke),
/// right click changes the mode (kill, stun, smoke).
/// The SWEP fields the tac_bomb reads and writes through the table (Ammo, CanThrow, ThrownTac) live in the entity table, as in the Lua.
/// GAPS: util.TraceHull traces a line (see util.TraceHull); in the Lua pPhysicsObject:SetVelocity() without an argument raises an error in the branch of a dead owner, which is not raised here.
/// </summary>
public class WeaponSgTac : Swep
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("weapons")) then return end

	public WeaponSgTac()
	{
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		PrintName = SGLanguage.GetMessage( "weapon_tac" );
		Category = SGLanguage.GetMessage( "weapon_cat" );
		// end
		Author = "Ronon Dex, Rafael De Jongh, AlexALX";
		Contact = "";
		Purpose = "";
		Instructions = "Throw with Left Click, Change Mode with Right Click";
		Base = "weapon_base";
		Slot = 4;
		SlotPos = 3;
		DrawAmmo = false;
		DrawCrosshair = true;
		ViewModel = "models/boba_fett/tac/tac.mdl";
		WorldModel = "models/boba_fett/tac/w_tac.mdl";
		ViewModelFOV = 60;

		Primary.ClipSize = 1;
		Primary.DefaultClip = 3;
		Primary.Automatic = false;
		Primary.Ammo = "none";

		// secondary
		Secondary.ClipSize = -1;
		Secondary.DefaultClip = -1;
		Secondary.Automatic = false;
		Secondary.Ammo = "none";

		HoldType = "grenade";

		if ( SERVER )
		{
			CanThrow = true;
			WepMode = 1;
			//self:SetNWInt("Mode",self.WepMode);
			NextUse = CurTime();
			Kill_ = true;
			Stun = false;
			Smoke = false;

			Ammo = 3;
		}
		NextUse = CurTime();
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
		w.Register( "weapon_sg_tac", () => new WeaponSgTac() );
		Load( w, () => new WeaponSgTac() );
	}

	public override void Initialize()
	{
		SetWeaponHoldType( HoldType );
	}

	public override bool Deploy()
	{
		Weapon.SendWeaponAnim( ACT_VM_DRAW );
		return true;
	}

	public static class SoundsT
	{
		public static readonly string SwingSound = Sound( "weapons/slam/throw.wav" );
		public static readonly string SwitchMode = Sound( "buttons/button5.wav" );
	}

	// SWEP.CanThrow, SWEP.ThrownTac and SWEP.Ammo are read by the tac_bomb through the table
	public bool CanThrow { get => tobool( this["CanThrow"] ); set => this["CanThrow"] = value; }
	public bool ThrownTac { get => tobool( this["ThrownTac"] ); set => this["ThrownTac"] = value; }
	public double Ammo { get => Convert.ToDouble( this["Ammo"] ?? 0.0 ); set => this["Ammo"] = value; }
	public double WepMode;
	public double NextUse;
	/// <summary>SWEP.Kill (Entity:Kill() is the method of the same name).</summary>
	public bool Kill_, Stun, Smoke;
	public double? Throw; // self.Throw: a time, or false
	public TacBomb? Tac;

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
		var pGrenade = (TacBomb)ents.Create( "tac_bomb" );
		//pGrenade:SetOwner( pPlayer );
		//pGrenade:SetModel("models/boba_fett/tac/w_tac.mdl");
		pGrenade.SetPos( vecSrc );
		pGrenade.SetAngles( Angle( 0, 0, 0 ) );
		pGrenade.Spawn();
		pGrenade.Activate();
		pGrenade.GetPhysicsObject().SetVelocity( vecThrow );
		pGrenade.GetPhysicsObject().AddAngleVelocity( Vector( 600, math.random( -1200, 1200 ), 0 ) );

		if ( pGrenade != null )
		{
			pGrenade["IsThrownTac"] = true;
			CanThrow = false;
			SetNWBool( "CanThrow", false );
			ThrownTac = true;
			Tac = pGrenade;
			pGrenade.Owner = Owner;

			if ( Kill_ )
			{
				pGrenade["Kill"] = true;
			}
			else if ( Stun )
			{
				pGrenade["Stun"] = true;
			}
			else if ( Smoke )
			{
				pGrenade["Smoke"] = true;
			}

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
			//if (self.Ammo<=0) then
			//self.Owner:StripWeapon(self:GetClass());
			//self:Remove();
			//end
		}
		return false;
	}
	// end

	public override bool? PrimaryAttack()
	{
		if ( !IsValid( this ) ) return null;
		if ( GetNWBool( "CanThrow", true ) )
		{
			Weapon.SendWeaponAnim( ACT_VM_PULLPIN );
			timer.Simple( 1.0, () =>
			{
				if ( IsValid( Weapon ) )
				{
					Weapon.SendWeaponAnim( ACT_VM_THROW );
					timer.Simple( 1, () =>
					{
						if ( IsValid( Weapon ) )
						{
							Weapon.SendWeaponAnim( ACT_VM_IDLE );
						}
					} );
				}
			} );
		}

		if ( SERVER )
		{
			timer.Simple( 0.5, () =>
			{
				if ( IsValid( this ) && IsValid( Owner ) )
				{
					Owner!.SetAnimation( PLAYER_ATTACK1 );
				}
			} );
			if ( CanThrow )
			{
				Throw = CurTime() + 1;
			}
			else
			{
				if ( ThrownTac )
				{
					if ( !IsValid( Tac ) )
					{
						ThrownTac = false;
						CanThrow = true;
						SetNWBool( "CanThrow", true );
						if ( Ammo <= 0 )
						{
							Remove();
						}
					}
					else
					{
						if ( !tobool( Tac!["Smoke"] ) )
						{
							Tac.Destroy();
						}
						else
						{
							Tac.StartSmoke();
						}
					}
				}
			}
		}

		SetNextPrimaryFire( CurTime() + 2 );
		return null;
	}

	/*
	function SWEP:SecondaryAttack()
		... (commented out in the Lua: destroys the thrown tac)
	end
	*/

	public override bool? SecondaryAttack()
	{
		if ( !SERVER ) return null; // the function exists on the server only
		var p = Owner;
		if ( !IsValid( p ) ) return null;
		if ( NextUse < CurTime() )
		{
			if ( WepMode == 1 )
			{
				Kill_ = false;
				Stun = true;
				Smoke = false;
				WepMode = 2;
			}
			else if ( WepMode == 2 )
			{
				Kill_ = false;
				Stun = false;
				Smoke = true;
				WepMode = 3;
			}
			else if ( WepMode == 3 )
			{
				Kill_ = true;
				Stun = false;
				Smoke = false;
				WepMode = 1;
			}
			SetNWInt( "Mode", (int)WepMode );
			EmitSound( SoundsT.SwitchMode );
			NextUse = CurTime() + 0.1;
		}
		return null;
	}

	// if CLIENT then
	public override void DrawHUD()
	{
		var mode = "Kill";
		var Int = GetNetworkedInt( "Mode" );
		if ( Int == 1 )
		{
			mode = "Kill";
		}
		else if ( Int == 2 )
		{
			mode = "Stun";
		}
		else if ( Int == 3 )
		{
			mode = "Smoke";
		}
		draw.WordBox( 8, ScrW() - 188, ScrH() - 120, "Mode: " + mode, "Default", Color( 0, 0, 0, 80 ), Color( 255, 220, 0, 220 ) );
	}
	// end
}
