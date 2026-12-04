#pragma warning disable CS0162 // the CLIENT / SERVER consts of the shim keep the "if CLIENT" blocks of the Lua; the engine layer runs the client ones
using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/weapons/fnp90.lua (The Art of War, Rafael De Jongh, Gmod4phun): the P90 with the red dot sight (right click), the firing modes (+use and right click)
/// and the kull disruptor skin (+use and left click).
/// GAPS: SWEP.WepSelectIcon / surface.GetTextureID, GetViewModelPosition and the CSMuzzleFlashes are the engine layer's; the bullet callback of the shim gets the
/// trace only (HitImpact(attacker, tr, dmginfo) is called with the owner and no dmginfo); Weapon:DefaultReload refills the clip at once (see <see cref="Swep.DefaultReload"/>);
/// the clip starts through SetClip1 from the engine layer; the CreateMove hook "RSS" gets a <see cref="CUserCmd"/> from the engine layer.
/// </summary>
public class Fnp90 : Swep
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("weapon")) then return end

	static bool HitImpact( Entity? attacker, TraceResult tr, Wire.Gmod.DamageInfo? dmginfo )
	{
		var hit = new EffectData();
		hit.SetOrigin( tr.HitPos );
		hit.SetNormal( tr.HitNormal );
		hit.SetScale( 20 );
		util.Effect( "effect_hit_fnp90", hit );

		return true;
	}

	// ---- SWEP.data: the firing modes ----
	public sealed class FireModeData
	{
		public string FireMode = "";
		public Action<Fnp90> Init = _ => { };
	}

	public Dictionary<string, FireModeData> data = new();
	public double data_ironsights = 1;
	public string mode = "auto"; // Default firing mode

	// -- Red Dot Sight --
	public Vec3 IronSightsPos = Vector( 4.5658, -10.4639, 2.0097 );
	public Vec3 IronSightsAng = Vector( 0, 0, 0 );
	public double IronSightZoom = 1.2;
	public bool UseScope = true; // Use a sight instead of ironsights.
	public double ScopeScale = 0.4; // The scale of the scope's reticle in relation to the player's screen size.
	public List<double>? ScopeZooms = new() { 2 }; // The possible magnification levels of the sight.
	public bool DrawParabolicSights = false; // N0p

	public string IconLetter = "m";
	public bool DrawWeaponInfoBox = true; // Draw Weapon Info HUD
	public bool CSMuzzleFlashes = true;
	public double CrossHairScale = 1;

	public double NextSecondaryAttack;
	public bool bLastIron, bLastScope, OwnerIsNPC;
	public double CurScopeZoom, fLastScopeZoom;
	public double? Reloadaftershoot, fScopeTime, fIronTime;
	public bool? weapon_reload;
	public Dictionary<string, double> ScopeTable = new(), ParaScopeTable = new(), QuadTable = new(), LensTable = new(), CrossHairTable = new();

	/// <summary>self.MouseSensitivity: kept in the entity table, because the CreateMove hook reads it off whatever weapon the player holds.</summary>
	public double? MouseSensitivity { get => this["MouseSensitivity"] as double?; set => this["MouseSensitivity"] = value; }

	public static double IRONSIGHT_TIME = 0.15;
	static readonly string sndZoomIn = "Weapon_AR2.Special1";
	static readonly string sndZoomOut = "Weapon_AR2.Special2";

	public Fnp90()
	{
		if ( SERVER )
		{
			Weight = 5;
			AutoSwitchTo = false; // Dont automatically switch to this weapon
			AutoSwitchFrom = false; // Dont automatically swith from this weapon to another weapon..
		}

		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		PrintName = SGLanguage.GetMessage( "weapon_p90" );
		// end

		if ( CLIENT )
		{
			Slot = 2;
			SlotPos = 1;
			IconLetter = "m";

			DrawAmmo = true;
			DrawCrosshair = false;
			ViewModelFOV = 73; // Y position of the weapon
			ViewModelFlip = true; // Flippetty dippety the model
			CSMuzzleFlashes = true; // Default CS:S Muzzle Flash, gotta love it alright..
		}

		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		Category = SGLanguage.GetMessage( "weapon_cat" );
		// end

		DrawWeaponInfoBox = true; // Draw Weapon Info HUD

		Author = "The Art of War, Rafael De Jongh, Gmod4phun";
		Contact = "info@sg-carterpack.com";
		Purpose = "Shoot them aliens up.";

		Instructions = " Left click to fire.\n Right click to aim through the Red Dot Sight.\n Use + Right Click to change firing mode.\n Use + Left Click to attach/detach Kull Disruptor";

		ViewModel = "models/Boba_Fett/P90/v_smg_p90.mdl"; // V model
		WorldModel = "models/Boba_Fett/P90/w_smg_p90.mdl"; // W model

		// self.LaserEx = false

		FiresUnderwater = true;

		Primary.Sound = "weapons/p90/p90-1.wav"; // P90 Firing sound
		Primary.Recoil = 0.275; // Weapon recoil
		Primary.Damage = 20; // Weapon Damage
		Primary.NumShots = 1; // Number of bullets fired
		Primary.Cone = 0.0135; // Bullet spread
		Primary.ClipSize = 50; // Weapon maxclip size
		Primary.Delay = 0.066; // Rate of fire
		Primary.DefaultClip = 300; // Default ammo
		Primary.Automatic = true; // Weapon is automatic
		Primary.Ammo = "pistol"; // Weapon uses smg1 ammo
		Primary.FirstDeploy = 1;

		Secondary.ClipSize = -1; // No secondary attack
		Secondary.DefaultClip = -1; // - snip -
		Secondary.Automatic = false; // - snip -
		Secondary.Ammo = "none"; // - snip -

		mode = "auto"; // Default firing mode
		data_ironsights = 1;

		var semi = new FireModeData(); // Semi-automatic firing mode
		semi.FireMode = "p";

		var auto = new FireModeData(); // Automatic firing mode
		auto.FireMode = "ppppp";

		data["semi"] = semi;
		data["auto"] = auto;

		semi.Init = self =>
		{
			self.Primary.Automatic = false;
			self.Weapon.EmitSound( "weapons/smg1/switch_single.wav" );
			self.Weapon.SetNetworkedInt( "firemode", 3 );
		};

		auto.Init = self =>
		{
			self.Primary.Automatic = true;
			self.Weapon.EmitSound( "weapons/smg1/switch_burst.wav" );
			self.Weapon.SetNetworkedInt( "firemode", 1 );
		};
	}

	// ---- the CreateMove hook "RSS" ----
	static Ang? LastViewAng = null;

	static void SimilarizeAngles( ref Ang ang1, ref Ang ang2 )
	{
		ang1 = ang1 with { Y = Lua.Mod( ang1.Y, 360 ) };
		ang2 = ang2 with { Y = Lua.Mod( ang2.Y, 360 ) };

		if ( Math.Abs( ang1.Y - ang2.Y ) > 180 )
		{
			if ( ang1.Y - ang2.Y < 0 )
			{
				ang1 = ang1 with { Y = ang1.Y + 360 };
			}
			else
			{
				ang1 = ang1 with { Y = ang1.Y - 360 };
			}
		}
	}

	static void ReduceScopeSensitivity( CUserCmd uCmd )
	{
		var wep = LocalPlayer().GetActiveWeapon();
		if ( wep != null && IsValid( wep ) )
		{
			var newAng = uCmd.GetViewAngles();
			if ( LastViewAng != null )
			{
				var last = LastViewAng.Value;
				SimilarizeAngles( ref last, ref newAng );
				LastViewAng = last;

				var diff = newAng - last;

				var sens = wep["MouseSensitivity"];
				diff = diff * ( Lua.Truthy( sens ) ? Convert.ToDouble( sens ) : 1 );
				uCmd.SetViewAngles( last + diff );
			}
		}
		LastViewAng = uCmd.GetViewAngles();
	}

	/// <summary>The file level part: the Firemode font, list.Set("CAP.Weapon", ...), list.Add("NPCUsableWeapons", ...) and the hook "RSS", run once per world.</summary>
	public static void Load( GmodWorld w, Func<Swep> make )
	{
		w.Enter();
		if ( CLIENT )
		{
			var font = new Dictionary<string, object?>
			{
				["font"] = "HalfLife2",
				["size"] = ScrW() / 60,
				["weight"] = 500,
				["antialias"] = true,
				["additive"] = true,
			};
			surface.CreateFont( "Firemode", font ); // Lovely firing mode font
		}

		var swep = make();
		list.Set( "CAP.Weapon", swep.PrintName ?? "", swep );
		list.Add( "NPCUsableWeapons", new NpcWeapon( "fnp90", swep.PrintName ) );

		hook.Add( "CreateMove", "RSS", a => { ReduceScopeSensitivity( (CUserCmd)a[0]! ); return null; } );
	}

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "fnp90", () => new Fnp90() );
		Load( w, () => new Fnp90() );
	}

	public void UnDrawModel()
	{
		Owner!.DrawViewModel( false );
	}

	public void ReDrawModel()
	{
		Owner!.DrawViewModel( true );
	}

	public void ResetVars()
	{
		NextSecondaryAttack = 0;

		bLastIron = false;
		Weapon.SetNetworkedBool( "Ironsights", false );

		if ( UseScope )
		{
			CurScopeZoom = 1;
			fLastScopeZoom = 1;
			bLastScope = false;
			Weapon.SetNetworkedBool( "Scope", false );
			Weapon.SetNetworkedBool( "ScopeZoom", Lua.Truthy( ScopeZooms![0] ) );
		}

		if ( Owner != null )
		{
			OwnerIsNPC = Owner.IsNPC(); // This ought to be better than getting it every time we fire
		}
	}

	// We need to call ResetVars() on these functions so we don't whip out a weapon with scope mode or insane recoil right of the bat or whatnot
	public override bool Holster( Entity? wep ) { ResetVars(); return true; }
	public override bool Holster() { ResetVars(); return true; }
	public override void Equip( Entity NewOwner ) { ResetVars(); }
	public override void OnRemove() { ResetVars(); }
	public override void OnDrop() { ResetVars(); }
	public override void OwnerChanged() { ResetVars(); }
	public void OnRestore() { ResetVars(); }

	public void IronSight()
	{
		if ( !Owner!.IsPlayer() ) return;

		if ( !Owner.KeyDown( IN_USE ) )
		{
			// If the key E (Use Key) is not pressed, then

			if ( Owner.KeyPressed( IN_ATTACK2 ) )
			{
				// When the right click is pressed, then

				SetIronsights( true, Owner );

				if ( CLIENT ) return;
			}
		}

		if ( !Owner.KeyDown( IN_ATTACK2 ) )
		{
			// If the right click is released, then

			SetIronsights( false, Owner );

			if ( CLIENT ) return;
		}
	}

	public override bool Think()
	{
		if ( CLIENT )
		{
			if ( Weapon.GetNetworkedBool( "Scope" ) )
			{
				MouseSensitivity = Owner!.GetFOV() / 60; // scale sensitivity
				Owner["Crosshair"] = false;
			}
			else
			{
				Owner!["Crosshair"] = true;
				MouseSensitivity = 1;
			}
		}

		IronSight();
		return false;
	}

	public override void Initialize()
	{
		SetWeaponHoldType( "smg" ); // Hold type of the 3rd person animation

		if ( CLIENT )
		{
			/* local ply = LocalPlayer()
			self.VM = ply:GetViewModel()
			local attachmentIndex = self.VM:LookupAttachment("LaserEx")
			if attachmentIndex == 0 then attachmentIndex = self.VM:LookupAttachment("1") end
			self.Attach = attachmentIndex */

			// We need to get these so we can scale everything to the player's current resolution.
			var iScreenWidth = surface.ScreenWidth();
			var iScreenHeight = surface.ScreenHeight();

			// These tables are used to draw things like scopes and crosshairs to the HUD.
			ScopeTable = new();
			ScopeTable["l"] = iScreenHeight * ScopeScale;
			ScopeTable["x1"] = 0.5 * ( iScreenWidth + ScopeTable["l"] );
			ScopeTable["y1"] = 0.5 * ( iScreenHeight - ScopeTable["l"] );
			ScopeTable["x2"] = ScopeTable["x1"];
			ScopeTable["y2"] = 0.5 * ( iScreenHeight + ScopeTable["l"] );
			ScopeTable["x3"] = 0.5 * ( iScreenWidth - ScopeTable["l"] );
			ScopeTable["y3"] = ScopeTable["y2"];
			ScopeTable["x4"] = ScopeTable["x3"];
			ScopeTable["y4"] = ScopeTable["y1"];

			ParaScopeTable = new();
			ParaScopeTable["x"] = 0.5 * iScreenWidth - ScopeTable["l"];
			ParaScopeTable["y"] = 0.5 * iScreenHeight - ScopeTable["l"];
			ParaScopeTable["w"] = 2 * ScopeTable["l"];
			ParaScopeTable["h"] = 2 * ScopeTable["l"];

			ScopeTable["l"] = ( iScreenHeight + 1 ) * ScopeScale; // I don't know why this works, but it does.

			QuadTable = new();
			QuadTable["x1"] = 0;
			QuadTable["y1"] = 0;
			QuadTable["w1"] = iScreenWidth;
			QuadTable["h1"] = 0.5 * iScreenHeight - ScopeTable["l"];
			QuadTable["x2"] = 0;
			QuadTable["y2"] = 0.5 * iScreenHeight + ScopeTable["l"];
			QuadTable["w2"] = QuadTable["w1"];
			QuadTable["h2"] = QuadTable["h1"];
			QuadTable["x3"] = 0;
			QuadTable["y3"] = 0;
			QuadTable["w3"] = 0.5 * iScreenWidth - ScopeTable["l"];
			QuadTable["h3"] = iScreenHeight;
			QuadTable["x4"] = 0.5 * iScreenWidth + ScopeTable["l"];
			QuadTable["y4"] = 0;
			QuadTable["w4"] = QuadTable["w3"];
			QuadTable["h4"] = QuadTable["h3"];

			LensTable = new();
			LensTable["x"] = QuadTable["w3"];
			LensTable["y"] = QuadTable["h1"];
			LensTable["w"] = 2 * ScopeTable["l"];
			LensTable["h"] = 2 * ScopeTable["l"];

			CrossHairTable = new();
			CrossHairTable["x11"] = 0;
			CrossHairTable["y11"] = 0.5 * iScreenHeight;
			CrossHairTable["x12"] = iScreenWidth;
			CrossHairTable["y12"] = CrossHairTable["y11"];
			CrossHairTable["x21"] = 0.5 * iScreenWidth;
			CrossHairTable["y21"] = 0;
			CrossHairTable["x22"] = 0.5 * iScreenWidth;
			CrossHairTable["y22"] = iScreenHeight;
		}

		ScopeZooms = ScopeZooms ?? new List<double> { 5 };
		if ( UseScope )
		{
			CurScopeZoom = 1; // Another index, this time for ScopeZooms
		}

		NextSecondaryAttack = CurTime() + 0.3;
		ResetVars();
		Weapon.SetNetworkedBool( "Ironsights", false );

		data[mode].Init( this );
	}

	// if CLIENT then
	//	if(file.Exists("materials/VGUI/weapons/P90_inventory.vmt","GAME")) then
	//		SWEP.WepSelectIcon = surface.GetTextureID("VGUI/weapons/P90_inventory.vmt")
	//	end
	// end (GAP, see above)

	public override void Reload()
	{
		if ( Reloadaftershoot != null && Reloadaftershoot > CurTime() ) return;

		if ( Weapon.Clip1() < 1 && Owner!.IsNPC() )
		{
			Weapon.DefaultReload( ACT_VM_RELOAD );
			return;
		}

		if ( Weapon.Clip1() < 1 && Owner!.GetAmmoCount( Primary.Ammo ) > 0 )
		{
			Weapon.DefaultReload( ACT_VM_RELOAD );

			if ( SERVER )
			{
				timer.Simple( 0.05, () =>
				{
					if ( IsValid( this ) )
					{
						EmitSound( "npc/zombie/foot_slide2.wav", 100, 160 );
					}
				} );

				timer.Simple( 0.4, () =>
				{
					if ( IsValid( this ) )
					{
						EmitSound( "weapons/p90/p90_cliprelease.wav", 100, 100 );
					}
				} );

				timer.Simple( 0.5, () =>
				{
					if ( IsValid( this ) )
					{
						EmitSound( "weapons/p90/p90_clipout.wav", 100, 100 );
					}
				} );

				timer.Simple( 2.1, () =>
				{
					if ( IsValid( this ) )
					{
						EmitSound( "weapons/p90/p90_clipin.wav", 100, 100 );
					}
				} );

				timer.Simple( 3.25, () =>
				{
					if ( IsValid( this ) )
					{
						EmitSound( "weapons/p90/p90_boltpull.wav", 100, 100 );
					}
				} );
			}
		}
		else if ( Weapon.Clip1() > 0 && Weapon.Clip1() < Primary.ClipSize )
		{
			Weapon.DefaultReload( ACT_VM_UNDEPLOY );

			if ( SERVER )
			{
				timer.Simple( 0.05, () =>
				{
					if ( IsValid( this ) )
					{
						EmitSound( "npc/zombie/foot_slide2.wav", 100, 160 );
					}
				} );

				timer.Simple( 0.4, () =>
				{
					if ( IsValid( this ) )
					{
						EmitSound( "weapons/p90/p90_cliprelease.wav", 100, 100 );
					}
				} );

				timer.Simple( 0.5, () =>
				{
					if ( IsValid( this ) )
					{
						EmitSound( "weapons/p90/p90_clipout.wav", 100, 100 );
					}
				} );

				timer.Simple( 2.1, () =>
				{
					if ( IsValid( this ) )
					{
						EmitSound( "weapons/p90/p90_clipin.wav", 100, 100 );
					}
				} );
			}
		}

		if ( Weapon.Clip1() < Primary.ClipSize && IsValid( Owner ) && Owner!.GetAmmoCount( Primary.Ammo ) > 0 )
		{
			SetIronsights( false, Owner );

			SetScope( false, Owner );

			MouseSensitivity = 1;

			if ( !CLIENT )
			{
				Owner.DrawViewModel( true );
			}
		}
	}

	public override bool Deploy()
	{
		// Dont mind the animation names, I had to re-name them in the .mdl of the gun so they match the Source Engine ACT_ enums :D

		if ( Primary.FirstDeploy == 1 ) // If first time deployed, we will play first time draw animation
		{
			Weapon.SendWeaponAnim( ACT_VM_IDLE_EMPTY ); // Anims
			Weapon.SetNextPrimaryFire( CurTime() + 3 );
			Weapon.Primary.FirstDeploy = 0;

			if ( SERVER )
			{
				timer.Simple( 0.1, () =>
				{
					if ( IsValid( this ) )
					{
						EmitSound( "npc/zombie/foot_slide2.wav", 100, 160 );
					}
				} );

				timer.Simple( 0.9, () =>
				{
					if ( IsValid( this ) )
					{
						EmitSound( "weapons/p90/p90_clipin.wav", 100, 100 );
					}
				} );

				timer.Simple( 2.1, () =>
				{
					if ( IsValid( this ) )
					{
						EmitSound( "weapons/p90/p90_boltpull.wav", 100, 100 );
					}
				} );
			}
		}
		else if ( Primary.FirstDeploy == 0 && Weapon.Clip1() > 0 ) // If deployed later, we will play normal draw animation
		{
			Weapon.SendWeaponAnim( ACT_VM_DRAW ); // Anims
			Weapon.SetNextPrimaryFire( CurTime() + 1 );

			if ( SERVER )
			{
				timer.Simple( 0.1, () =>
				{
					if ( IsValid( this ) )
					{
						EmitSound( "npc/zombie/foot_slide2.wav", 100, 160 );
					}
				} );

				timer.Simple( 0.4, () =>
				{
					if ( IsValid( this ) )
					{
						EmitSound( "weapons/p90/p90_boltpull.wav", 100, 100 );
					}
				} );
			}
		}

		if ( Weapon.Clip1() == 0 ) // If there are 0 rounds in mag, we will play special animation without boltbull
		{
			Weapon.SendWeaponAnim( ACT_VM_IDLE_2 ); // Anims
			Weapon.SetNextPrimaryFire( CurTime() + 1 );

			timer.Simple( 0.2, () =>
			{
				if ( IsValid( this ) )
				{
					EmitSound( "npc/zombie/foot_slide2.wav", 100, 160 );
				}
			} );
		}
		SetIronsights( false, Owner ); // Remove sight

		Reloadaftershoot = CurTime() + 1; // Reload delay after deploy...
		return true;
	}

	public override bool? PrimaryAttack()
	{
		if ( Weapon.GetNextPrimaryFire() > CurTime() ) return null;

		// This makes you E + Left Click to attach Kull Disruptor - now its just skin, later maybe real function

		if ( Owner!.IsPlayer() )
		{
			if ( Owner.KeyDown( IN_USE ) && !Weapon.GetNWBool( "HasKull", false ) )
			{
				Weapon.Owner!.GetViewModel()!.SetSkin( 1 );
				Weapon.SetNetworkedBool( "HasKull", true );
				Weapon.SetNextPrimaryFire( CurTime() + 1 );
				Weapon.EmitSound( "npc/combine_soldier/gear2.wav" );
			}
			else if ( Owner.KeyDown( IN_USE ) && Weapon.GetNWBool( "HasKull", false ) )
			{
				Weapon.Owner!.GetViewModel()!.SetSkin( 0 );
				Weapon.SetNetworkedBool( "HasKull", false );
				Weapon.SetNextPrimaryFire( CurTime() + 1 );
				Weapon.EmitSound( "npc/combine_soldier/gear2.wav" );
			}
		}

		/* if ( self.Owner:KeyDown(IN_USE) ) then
			self.Weapon:SetNetworkedBool("Active", self.Weapon.LaserEx)
			if ( !self.Weapon:GetNetworkedBool("Active") ) then
				Wire_TriggerOutput(self.Weapon,"Active",1)
			else
				Wire_TriggerOutput(self.Weapon,"Active",0)
			end
		self.Weapon:EmitSound("weapons/smg1/switch_single.wav")
		return end */

		if ( Owner.IsNPC() || !Owner.KeyDown( IN_USE ) )
		{
			if ( Weapon.Clip1() == 0 )
			{
				if ( weapon_reload == true )
				{
					weapon_reload = null;
					Reload();
				}
				else
				{
					weapon_reload = true;
				}
			}

			if ( !CanPrimaryAttack() ) return null;

			Reloadaftershoot = CurTime() + Primary.Delay;

			Weapon.SetNextSecondaryFire( CurTime() + Primary.Delay );
			// Set next secondary fire after firing delay

			Weapon.SetNextPrimaryFire( CurTime() + Primary.Delay );
			// Set next primary fire after firing delay

			Weapon.EmitSound( Primary.Sound );

			RecoilPower();

			TakePrimaryAmmo( 1 );

			if ( ( game.SinglePlayer() && SERVER ) || SERVER )
			{
				Weapon.SetNetworkedFloat( "LastShootTime", CurTime() );
			}
		}
		return null;
	}

	public override bool? SecondaryAttack()
	{
		if ( NextSecondaryAttack > CurTime() || OwnerIsNPC ) return null;
		NextSecondaryAttack = CurTime() + 0.3;

		if ( Owner!.KeyDown( IN_USE ) )
		{
			if ( mode == "auto" )
			{
				mode = "semi";
				Weapon.SetNextSecondaryFire( CurTime() + 0.5 );
			}
			else if ( mode == "semi" )
			{
				mode = "auto";
			}
			data[mode].Init( this );

			if ( mode == "auto" )
			{
				Weapon.SetNetworkedInt( "csef", 1 );
			}
			else if ( mode == "semi" )
			{
				Weapon.SetNetworkedInt( "csef", 3 );
			}
		}
		else // elseif self.IronSightsPos then (a Vector is always truthy)
		{
			var NumberOfScopeZooms = ScopeZooms!.Count;

			if ( UseScope && Weapon.GetNetworkedBool( "Scope", false ) )
			{
				CurScopeZoom = CurScopeZoom + 1;
				if ( CurScopeZoom <= NumberOfScopeZooms )
				{
					SetIronsights( false, Owner );
				}
			}
			else
			{
				var bIronsights = !Weapon.GetNetworkedBool( "Ironsights", false );
				SetIronsights( bIronsights, Owner );
			}
		}
		return null;
	}

	public bool CanPrimaryAttack()
	{
		if ( Weapon.Clip1() <= 0 && Primary.ClipSize > -1 )
		{
			Weapon.SetNextPrimaryFire( CurTime() + 0.5 );
			Weapon.EmitSound( "weapons/p90/clipempty_pistol.wav" );
			return false;
		}
		return true;
	}

	/*
	function SWEP:PreDrawViewModel(vm)
		print_r(vm:GetSkin())
		if (self:GetNWBool("HasKull",false)) then
			vm:SetSkin(1)
		else
			vm:SetSkin(0)
		end
	end*/

	public override void DrawHUD()
	{
		var mode_ = Weapon.GetNetworkedInt( "firemode" );

		if ( mode_ == 1 )
		{
			mode = "auto";
		}
		else if ( mode_ == 3 )
		{
			mode = "semi";
		}
		else
		{
			mode = "auto";
		}

		surface.SetFont( "Firemode" );
		surface.SetTextPos( surface.ScreenWidth() * .9225, surface.ScreenHeight() * .9125 );
		surface.SetTextColor( 255, 220, 0, 100 );

		surface.DrawText( data[mode].FireMode );

		if ( CLIENT )
		{
			var iScreenWidth = surface.ScreenWidth();
			var iScreenHeight = surface.ScreenHeight();

			var SCOPEFADE_TIME = 0.4;

			if ( UseScope )
			{
				var bScope = Weapon.GetNetworkedBool( "Scope" );
				if ( bScope != bLastScope )
				{
					bLastScope = bScope;
					fScopeTime = CurTime();
				}
				else if ( bScope )
				{
					var fScopeZoom = Weapon.GetNetworkedFloat( "ScopeZoom" );
					if ( fScopeZoom != fLastScopeZoom )
					{
						fLastScopeZoom = fScopeZoom;
						fScopeTime = CurTime();
					}
				}

				var fScopeTime_ = fScopeTime ?? 0;

				if ( fScopeTime_ > CurTime() - SCOPEFADE_TIME )
				{
					var Mul = 1.0;
					Mul = 1 - math.Clamp( ( CurTime() - fScopeTime_ ) / SCOPEFADE_TIME, 0, 1 );

					surface.SetDrawColor( 0, 0, 0, 255 * Mul );
					surface.DrawRect( 0, 0, iScreenWidth, iScreenHeight );
				}

				if ( bScope )
				{
					surface.SetDrawColor( 0, 0, 0, 255 );
					surface.SetTexture( surface.GetTextureID( "Boba_Fett/P90/scope.vmt" ) );
					surface.DrawTexturedRect( LensTable["x"], LensTable["y"], LensTable["w"], LensTable["h"] );

					surface.SetDrawColor( 0, 0, 0, 255 );
					surface.DrawRect( QuadTable["x1"] - 2.5, QuadTable["y1"] - 2.5, QuadTable["w1"] + 5, QuadTable["h1"] + 5 );
					surface.DrawRect( QuadTable["x2"] - 2.5, QuadTable["y2"] - 2.5, QuadTable["w2"] + 5, QuadTable["h2"] + 5 );
					surface.DrawRect( QuadTable["x3"] - 2.5, QuadTable["y3"] - 2.5, QuadTable["w3"] + 5, QuadTable["h3"] + 5 );
					surface.DrawRect( QuadTable["x4"] - 2.5, QuadTable["y4"] - 2.5, QuadTable["w4"] + 5, QuadTable["h4"] + 5 );
				}
			}
			var mode__ = Weapon.GetNetworkedInt( "firemode" );

			if ( mode__ == 1 )
			{
				mode = "auto";
			}
			else if ( mode__ == 3 )
			{
				mode = "semi";
			}
			else
			{
				mode = "semi";
			}
			surface.SetFont( "Firemode" );
			surface.SetTextPos( surface.ScreenWidth() * .9225, surface.ScreenHeight() * .9125 );
			surface.SetTextColor( 255, 220, 0, 100 );

			surface.DrawText( data[mode].FireMode );
		}
		// No crosshair when ironsights is on
		if ( !Lua.Truthy( Owner!["Crosshair"] ) ) return;

		double x, y;

		// If we're drawing the local player, draw the crosshair where theyre aiming,
		// instead of in the center of the screen.
		if ( Owner == LocalPlayer() && Owner.ShouldDrawLocalPlayer() )
		{
			var tr = util.GetPlayerTrace( Owner );
			tr.mask = (int)bit.bor( bit.bor( bit.bor( bit.bor( bit.bor( bit.bor( CONTENTS_SOLID, CONTENTS_MOVEABLE ), CONTENTS_MONSTER ), CONTENTS_WINDOW ), CONTENTS_DEBRIS ), CONTENTS_GRATE ), CONTENTS_AUX );
			var trace = util.TraceLine( tr );

			var coords = trace.HitPos.ToScreen();
			x = coords.x; y = coords.y;
		}
		else
		{
			x = ScrW() / 2.0; y = ScrH() / 2.0;
		}

		var scale = 10 * Primary.Cone;

		// Scale the size of the crosshair according to how long ago we fired our weapon
		var LastShootTime = Weapon.GetNetworkedFloat( "LastShootTime", 0 );
		scale = scale * ( 2 - math.Clamp( ( CurTime() - LastShootTime ) * 5, 0.0, 1.0 ) );

		surface.SetDrawColor( 0, 255, 0, 255 );

		// Draw an awesome crosshair
		var gap = 40 * scale;
		var length = gap + 20 * scale;
		surface.DrawLine( x - length, y, x - gap, y );
		surface.DrawLine( x + length, y, x + gap, y );
		surface.DrawLine( x, y - length, x, y - gap );
		surface.DrawLine( x, y + length, x, y + gap );
	}

	public double? TranslateFOV( double current_fov )
	{
		if ( CLIENT )
		{
			var fScopeZoom = Weapon.GetNetworkedFloat( "ScopeZoom" );
			if ( Weapon.GetNetworkedBool( "Scope" ) ) return current_fov / fScopeZoom;

			var bIron = Weapon.GetNetworkedBool( "Ironsights" );
			if ( bIron != bLastIron )
			{
				bLastIron = bIron;
				fIronTime = CurTime();
			}

			var fIronTime_ = fIronTime ?? 0;

			if ( !bIron && ( fIronTime_ < CurTime() - IRONSIGHT_TIME ) )
			{
				return current_fov;
			}

			var Mul = 1.0;

			if ( fIronTime_ > CurTime() - IRONSIGHT_TIME )
			{
				Mul = math.Clamp( ( CurTime() - fIronTime_ ) / IRONSIGHT_TIME, 0, 1 );
				if ( !bIron ) Mul = 1 - Mul;
			}

			current_fov = current_fov * ( 1 + Mul / IronSightZoom - Mul );

			return current_fov;
		}
		return null;
	}

	public (Vec3, Ang) GetViewModelPosition( Vec3 pos, Ang ang )
	{
		var bIron = Weapon.GetNetworkedBool( "Ironsights" );

		if ( bIron != bLastIron )
		{
			bLastIron = bIron;
			fIronTime = CurTime();

			// if ( !bIron ) then
			//	self.SwayScale 	= 0.7
			//	self.BobScale 	= 0.7
			// end
		}

		var fIronTime_ = fIronTime ?? 0;

		if ( !bIron && fIronTime_ < CurTime() - IRONSIGHT_TIME )
		{
			return (pos, ang);
		}

		var Mul = 1.0;

		if ( fIronTime_ > CurTime() - IRONSIGHT_TIME )
		{
			Mul = math.Clamp( ( CurTime() - fIronTime_ ) / IRONSIGHT_TIME, 0, 1 );

			if ( !bIron ) Mul = 1 - Mul;
		}

		var Offset = IronSightsPos;

		ang = ang * 1;
		ang = ang.RotateAroundAxis( ang.Right(), IronSightsAng.X * Mul );
		ang = ang.RotateAroundAxis( ang.Up(), IronSightsAng.Y * Mul );
		ang = ang.RotateAroundAxis( ang.Forward(), IronSightsAng.Z * Mul );

		var Right = ang.Right();
		var Up = ang.Up();
		var Forward = ang.Forward();

		pos = pos + Offset.X * Right * Mul;
		pos = pos + Offset.Y * Forward * Mul;
		pos = pos + Offset.Z * Up * Mul;

		return (pos, ang);
	}

	public bool GetIronsights()
	{
		return Weapon.GetNWBool( "Ironsights" );
	}

	public void SetIronsights( bool b, Entity? player )
	{
		if ( CLIENT ) return;

		// Send the ironsight state to the client, so it can adjust the player's FOV/Viewmodel pos accordingly
		Weapon.SetNetworkedBool( "Ironsights", b );

		if ( UseScope ) // If we have a scope, use it instead of ironsights
		{
			if ( b )
			{
				timer.Simple( IRONSIGHT_TIME, () => SetScope( true, player ) );
			}
			else
			{
				SetScope( false, player );
			}
		}
	}

	public void SetScope( bool b, Entity? player )
	{
		if ( CLIENT ) return;

		var PlaySound = b != Weapon.GetNetworkedBool( "Scope", !b );
		CurScopeZoom = 1;
		Weapon.SetNetworkedFloat( "ScopeZoom", ScopeZooms![(int)CurScopeZoom - 1] );

		if ( b )
		{
			if ( PlaySound )
			{
				Weapon.EmitSound( sndZoomIn );
				Weapon.SendWeaponAnim( ACT_TURNLEFT45 );

				UnDrawModel();
			}
		}
		else
		{
			if ( PlaySound )
			{
				Weapon.EmitSound( sndZoomOut );
				Weapon.SendWeaponAnim( ACT_VM_DEPLOY_1 );

				ReDrawModel();
			}
		}

		// Send the scope state to the client, so it can adjust the player's fov/HUD accordingly
		Weapon.SetNetworkedBool( "Scope", b );
	}

	public void RecoilPower()
	{
		if ( !IsValid( Owner ) || !Owner!.IsPlayer() && !Owner.IsNPC() ) return;
		if ( !Owner.IsOnGround() )
		{
			if ( GetIronsights() == true )
			{
				CSShootBullet( Primary.Damage, Primary.Recoil * 1.7, Primary.NumShots, Primary.Cone );

				Owner.ViewPunch( Angle( math.Rand( -0.5, -2.5 ) * ( Primary.Recoil * 1.7 ), math.Rand( -1, 1 ) * ( Primary.Recoil / 1.7 ), 0 ) );
			}
			else
			{
				CSShootBullet( Primary.Damage, Primary.Recoil, Primary.NumShots, Primary.Cone );
				// Recoil * 2.5

				Owner.ViewPunch( Angle( math.Rand( -0.5, -2.5 ) * ( Primary.Recoil * 2.5 ), math.Rand( -1, 1 ) * ( Primary.Recoil * 2.5 ), 0 ) );
				// Punch the screen * 2.5
			}
		}
		else if ( Owner.IsPlayer() && Owner.KeyDown( (int)bit.bor( bit.bor( bit.bor( IN_FORWARD, IN_BACK ), IN_MOVELEFT ), IN_MOVERIGHT ) ) )
		{
			if ( GetIronsights() == true )
			{
				CSShootBullet( Primary.Damage, Primary.Recoil / 1.5, Primary.NumShots, Primary.Cone );
				// Recoil split by 2 while in the red dot sight

				Owner.ViewPunch( Angle( math.Rand( -0.5, -2.5 ) * ( Primary.Recoil / 1.5 ), math.Rand( -1, 1 ) * ( Primary.Recoil / 5 ), 0 ) );
				// Punch the screen 1.5x less while aiming through the red dot sight
			}
			else
			{
				CSShootBullet( Primary.Damage, Primary.Recoil, Primary.NumShots, Primary.Cone );

				Owner.ViewPunch( Angle( math.Rand( -0.5, -2.5 ) * Primary.Recoil, math.Rand( -1, 1 ) * ( Primary.Recoil * 1.5 ), 0 ) );
			}
		}
		else if ( Owner.IsPlayer() && Owner.Crouching() )
		{
			if ( GetIronsights() == true )
			{
				CSShootBullet( Primary.Damage, Primary.Recoil / 4, Primary.NumShots, Primary.Cone );
				// Put lesser recoil while aiming through teh red dot sight

				Owner.ViewPunch( Angle( math.Rand( -0.5, -2.5 ) * ( Primary.Recoil / 4 ), math.Rand( -1, 1 ) * ( Primary.Recoil / 10 ), 0 ) );
				// Punch the screen 4 times less while aiming through the red dot sight
			}
			else
			{
				CSShootBullet( Primary.Damage, Primary.Recoil / 3.0, Primary.NumShots, Primary.Cone );
				// Recoil / 3

				Owner.ViewPunch( Angle( math.Rand( -0.5, -2.5 ) * ( Primary.Recoil / 3 ), math.Rand( -1, 1 ) * ( Primary.Recoil / 2 ), 0 ) );
				// Screenpunch / 3
			}
		}
		else
		{
			if ( GetIronsights() == true )
			{
				CSShootBullet( Primary.Damage, Primary.Recoil / 3.5, Primary.NumShots, Primary.Cone );
				// Put recoil / 4 when you're in ironsight mod

				Owner.ViewPunch( Angle( math.Rand( -0.5, -2.5 ) * ( Primary.Recoil / 3.5 ), math.Rand( -1, 1 ) * ( Primary.Recoil / 6 ), 0 ) );
				// Punch the screen 6x less hard when you're in ironsight mod
			}
			else
			{
				CSShootBullet( Primary.Damage, Primary.Recoil / 2.5, Primary.NumShots, Primary.Cone );
				// Put normal recoil when you're not in ironsight mod

				if ( Owner.IsPlayer() )
				{
					Owner.ViewPunch( Angle( math.Rand( -0.5, -2.5 ) * Primary.Recoil / 2.5, math.Rand( -1, 1 ) * Primary.Recoil, 0 ) );
				}
				// Punch the screen
			}
		}
	}

	public void CSShootBullet( double dmg, double recoil, double numbul, double cone )
	{
		var bullet = new GameBullet();
		bullet.Num = (int)numbul;
		bullet.Src = Owner!.GetShootPos(); // Bullet Source (start pos)
		bullet.Dir = Owner.GetAimVector(); // Vector/direction of the bullet
		bullet.Spread = Vector( cone, cone, 0 ); // Bullet Spread
		bullet.Tracer = 1; // Tracers per bullet
		bullet.Force = 0.65 * dmg; // Amount of force to apply to physical objects.
		bullet.Damage = dmg; // Amount of bullet damage
		bullet.Callback = tr => HitImpact( Owner, tr, null );
		// bullet.Callback	= function ( a, b, c ) BulletPenetration( 0, a, b, c ) end

		Owner.FireBullets( bullet ); // Fire the round

		Weapon.SendWeaponAnim( ACT_VM_PRIMARYATTACK ); // View model animation

		Owner.MuzzleFlash(); // Default Muzzle flash

		Owner.SetAnimation( PLAYER_ATTACK1 ); // World animation (3rd person)

		if ( ( game.SinglePlayer() && SERVER ) || ( !game.SinglePlayer() && CLIENT ) )
		{
			var eyeang = Owner.EyeAngles();
			eyeang = eyeang with { P = eyeang.P - recoil };
			if ( Owner.IsPlayer() )
			{
				Owner.SetEyeAngles( eyeang );
			}
		}
	}
	// This should be recoded to use real entity bullets, for later then..
	/* function BulletPenetration( hitNum, attacker, tr, dmginfo ) ... (commented out in the Lua) */
}
