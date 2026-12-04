#pragma warning disable CS0162 // the CLIENT / SERVER consts of the shim keep the "if CLIENT" blocks of the Lua; the engine layer runs the client ones
using System;
using Wire.Cap.Rings;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/weapons/weapon_hand_device.lua (JDM12989 &amp; aVoN): the Goa'uld hand device. Left click does the current mode (push, kill beam, call nearest rings, ring dial menu),
/// right click changes the mode.
/// GAPS: SWEP.WepSelectIcon / surface.GetTextureID, language.Add and SWEP:GetViewModelPosition are the engine layer's (the Lua is written below);
/// SetNWBool("Mode", number) stores a bool in GMod, so the client reads the default of GetNetworkedInt (kept: a bool is stored);
/// the hd_push / hd_kill effects are the client files of the effects batch.
/// </summary>
public class WeaponHandDevice : Swep
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("weapon")) then return end

	public WeaponHandDevice()
	{
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		Category = SGLanguage.GetMessage( "weapon_cat" );
		PrintName = SGLanguage.GetMessage( "weapon_hand_device" );
		// end
		Author = "JDM12989 & aVoN";
		Contact = "";
		Purpose = "";
		Instructions = "Left Click = Push/Kill/Rings\nRight Click = Change Mode";
		Base = "weapon_base";
		Slot = 3;
		SlotPos = 3;
		DrawAmmo = true;
		DrawCrosshair = true;
		ViewModel = "models/weapons/v_models/v_hdevice.mdl";
		WorldModel = "models/w_hdevice.mdl";
		HoldType = "slam";

		// primary.
		Primary.ClipSize = -1;
		Primary.DefaultClip = 100;
		Primary.Automatic = true;
		Primary.Ammo = "Battery";

		// secondary
		Secondary.ClipSize = -1;
		Secondary.DefaultClip = -1;
		Secondary.Automatic = false;
		Secondary.Ammo = "none";

		// if SERVER then
		AttackMode = 1;
		MaxAmmo = 100;
		Delay = 5;
		TimeOut = 0.25; // Time in seconds, a target will be tracked when hit with the beam
		// end
	}

	/// <summary>The file level part: list.Set("CAP.Weapon", SWEP.PrintName or "", SWEP) and the client's kill icon, run once per world.</summary>
	public static void Load( GmodWorld w, Func<Swep> make )
	{
		w.Enter();
		var swep = make();
		// spawnables.
		list.Set( "CAP.Weapon", swep.PrintName ?? "", swep );

		// if CLIENT then
		// Inventory Icon: SWEP.WepSelectIcon = surface.GetTextureID("VGUI/weapons/hand_inventory") (GAP, see above)
		// Kill Icon
		if ( !SERVER && gmfile.Exists( "materials/VGUI/weapons/hand_killicon.vmt", "GAME" ) )
		{
			killicon.Add( "weapon_hand_device", "VGUI/weapons/hand_killicon", Color( 255, 255, 255 ) );
		}
		// language.Add("Battery_ammo", ...) / language.Add("weapon_hand_device", ...) (GAP, see above)
		// end
	}

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "weapon_hand_device", () => new WeaponHandDevice() );
		Load( w, () => new WeaponHandDevice() );
	}

	//################### Dummys for the client @ aVoN
	// function SWEP:PrimaryAttack() return false end / function SWEP:SecondaryAttack() return false end (the server redefines both below)

	// to cancel out default reload function
	public override void Reload() { }

	// if SERVER then
	public static class SoundsT
	{
		public static readonly string[] Shot = { Sound( "weapons/hd_shot1.mp3" ), Sound( "weapons/hd_shot2.mp3" ) };
		public static readonly string SwitchMode = Sound( "buttons/button5.wav" );
	}

	public double AttackMode, MaxAmmo, Delay, TimeOut;
	public double? LastSound, LastHit, LastThink;
	public Entity? Target;

	//################### Deploay the SWEP @ Gmod4phun
	public override bool Deploy()
	{
		Weapon.SendWeaponAnim( ACT_VM_DRAW );
		return true;
	}

	//################### Init the SWEP @ jdm12989
	public override void Initialize()
	{
		if ( !SERVER ) { SetWeaponHoldType( HoldType ); return; }
		SetWeaponHoldType( "melee" );
	}

	public override bool? PrimaryAttack() => PrimaryAttack( false );

	//################### Initialize the shot @ jdm12989
	public bool? PrimaryAttack( bool fast )
	{
		if ( !SERVER ) return false;
		var ammo = Weapon.Clip1();
		var delay = 0.0;
		if ( AttackMode == 1 && ammo >= 20 && !fast )
		{
			Weapon.SendWeaponAnim( ACT_VM_PRIMARYATTACK );
			timer.Simple( 0.25, () => { if ( IsValid( this ) ) Weapon.SendWeaponAnim( ACT_VM_IDLE ); } );
			Owner!.EmitSound( SoundsT.Shot[0], 90, math.random( 96, 102 ) );
			PushEffect();
			delay = 0.3;
			Weapon.SetNextPrimaryFire( CurTime() + 0.8 );
		}
		else if ( AttackMode == 2 && ammo >= 3 )
		{
			Weapon.SendWeaponAnim( ACT_VM_RECOIL1 );
			timer.Simple( 0.5, () => { if ( IsValid( this ) ) Weapon.SendWeaponAnim( ACT_VM_IDLE ); } );
			Owner!.SetNetworkedBool( "shooting_hand", true );
			var time = CurTime();
			if ( ( LastSound ?? 0 ) + 0.9 < time )
			{
				LastSound = time;
				Owner.EmitSound( SoundsT.Shot[1], 90, math.random( 96, 102 ) );
			}
			Weapon.SetNextPrimaryFire( CurTime() + 0.1 );
		}
		else
		{
			Weapon.SetNextPrimaryFire( CurTime() + 0.5 );
		}
		var e = this;
		timer.Simple( delay,
			() =>
			{
				if ( IsValid( e ) && IsValid( e.Owner ) )
				{
					e.DoShoot();
				}
			}
		);
		return true;
	}

	//################### Secondary Attack @ aVoN
	public override bool? SecondaryAttack()
	{
		if ( !SERVER ) return false;
		//Change our Mode
		var modes = 4; // When you want to add more modes, jdm...
		AttackMode = math.Clamp( Lua.Mod( AttackMode + 1, modes + 1 ), 1, modes );
		EmitSound( SoundsT.SwitchMode ); // Make some mode-change sounds
		//self.Owner:SetAmmo(self.Secondary.Ammo,self.AttackMode);
		Weapon.SetNWBool( "Mode", true ); // Tell client, what mode we are in (a bool is stored, see GAPS)
		Owner!["__HandDeviceMode"] = AttackMode; // So modes are saved accross "session" (if he died it's the last mode he used it before)
		return null;
	}

	//################### Reset Mode @ aVoN
	public override void OwnerChanged()
	{
		if ( !SERVER ) return;
		AttackMode = Owner!["__HandDeviceMode"] is { } m ? Convert.ToDouble( m ) : 1;
		Weapon.SetNWBool( "Mode", true );
	}

	//################### Do the shot @ jdm12989
	public void DoShoot()
	{
		var p = Owner;
		if ( !IsValid( p ) ) return;
		var pos = p!.GetShootPos();
		var normal = p.GetAimVector();
		var ammo = Weapon.Clip1();
		// push attack
		if ( AttackMode == 1 )
		{
			if ( ammo >= 20 )
			{
				TakePrimaryAmmo( 20 );
				var direction = p.GetForward() * 10000;
				foreach ( var v in ents.FindInSphere( pos + ( 100 * normal ), 75 ) )
				{
					if ( v != Owner )
					{
						var phys = v.GetPhysicsObject();
						if ( phys.IsValid() )
						{
							var allow = hook.Call( "StarGate.HandDevice.Push", v, p );
							if ( allow == null || Lua.Truthy( allow ) )
							{
								if ( v.IsNPC() || v.IsPlayer() && !v.HasGodMode() )
								{
									if ( v.IsPlayer() )
									{
										v.SetMoveType( MOVETYPE_WALK );
									}
									v.SetVelocity( direction );
								}
								// if(v.TakeDamage) then (every entity has it)
								v.TakeDamage( 70, p );
								phys.ApplyForceOffset( direction, pos );
							}
						}
					}
				}
			}
		}
		else if ( AttackMode == 2 ) // Kill-Beam
		{
			if ( ammo >= 3 )
			{
				if ( p.GetNetworkedBool( "handdevice_depleted", false ) )
				{
					p.SetNWBool( "handdevice_depleted", false );
				}
				TakePrimaryAmmo( 1 );
				KillEffect();
				var time = CurTime();
				if ( Target == null || ( LastHit ?? 0 ) + TimeOut < time )
				{
					LastHit = time;
					var trace = util.QuickTrace( pos, normal * 200, new Entity?[] { p } ); // Limit this to 200 units
					if ( trace.Hit ) // We hit someone or something
					{
						if ( trace.Entity != null && trace.Entity.IsValid() )
						{
							if ( trace.Entity.IsPlayer() || trace.Entity.IsNPC() )
							{
								Target = trace.Entity;
							}
						}
					}
					else
					{
						Target = null;
					}
				}
				if ( IsValid( Target ) )
				{
					TakePrimaryAmmo( 2 ); // When we hit someone, take 2 additional ammo!
					Target!.TakeDamage( 8, p );
					if ( Target.IsPlayer() && !Target.HasGodMode() )
					{
						//################### Slowdown
						// Garry fucked up SprintDisable/Enable with the latest updates
						//self.Target:SprintDisable();
						//timer.Create("StarGate.UnParalyze",4,1,self.Target.SprintEnable,self.Target);
						// I hope this is not interfearing with any gamemodes... Blame garry if the handdevices makes you slow down permanently then!
						GAMEMODE.SetPlayerSpeed( Target, 80, 80 );
						timer.Destroy( "StarGate.UnParalyze" ); // Always start a fresh timer!
						timer.Create( "StarGate.UnParalyze", 4, 1, () => { if ( IsValid( this ) && IsValid( Target ) ) GAMEMODE.SetPlayerSpeed( Target!, 250, 500 ); } );
					}
				}
				else
				{
					Target = null;
				}
			}
			else
			{
				p.SetNWBool( "handdevice_depleted", true );
			}
		}
		else if ( AttackMode == 3 ) // Call nearest rings
		{
			var ring = FindClosestRings();
			if ( IsValid( ring ) && !ring!.Busy )
			{
				ring.SetRange = 0;
				ring.Dial( "" );
				Weapon.SetNextPrimaryFire( CurTime() + 3 );
			}
		}
		else if ( AttackMode == 4 )
		{
			var ring = FindClosestRings();
			if ( IsValid( ring ) && !ring!.Busy )
			{
				Owner!["RingDialEnt"] = ring;
				umsg.Start( "RingTransporterShowWindowCap", Owner );
				umsg.End();
			}
		}
	}

	//################### Think @ jdm12989
	public override bool Think()
	{
		if ( !SERVER ) return false;
		if ( AttackMode == 2 && Owner!.GetNWBool( "shooting_hand", false ) && !Owner.KeyDown( IN_ATTACK ) )
		{
			Owner.SetNWBool( "shooting_hand", false );
		}
		var time = CurTime();
		if ( ( LastThink ?? 0 ) + 0.1 < time )
		{
			LastThink = time;
			//primary reserve
			var ammo = Owner!.GetAmmoCount( Primary.Ammo );
			if ( ammo > Delay )
			{
				Owner.RemoveAmmo( (int)( ammo - Delay ), Primary.Ammo );
			}
			//primary ammo
			var clip = Weapon.Clip1();
			var set = (int)math.Clamp( clip + 1, 0, MaxAmmo );
			Weapon.SetClip1( set );
		}
		return false;
	}

	//################### Do a push @ jdm12989
	public void PushEffect()
	{
		var e = Owner;
		// Timer fixes bug, where you cant see your own effect
		timer.Simple( 0.1,
			() =>
			{
				if ( e != null && e.IsValid() )
				{
					var fx = new EffectData();
					fx.SetEntity( e );
					fx.SetOrigin( e.GetPos() );
					util.Effect( "hd_push", fx, true, true );
				}
			}
		);
	}

	// FIXME: SERIOUSLY, this needs to put into clientside!!!!!
	//################### Do the beam effect@aVoN
	public void KillEffect()
	{
		double spectating = 1;
		if ( Owner!.IsPlayer() && Owner.GetViewEntity() == Owner ) { spectating = 0; }
		var fx = new EffectData();
		fx.SetScale( spectating );
		fx.SetEntity( Owner );
		fx.SetOrigin( Owner.GetShootPos() );
		util.Effect( "hd_kill", fx, true, true );
	}

	//################### Find Closest Rings @aVoN
	public RingBase? FindClosestRings()
	{
		RingBase? ring = null;
		var pos = Owner!.GetPos();
		var trace = util.TraceLine( util.GetPlayerTrace( Owner ) );
		var dist = 100.0;
		// First check if we are aiming at a ring to call
		foreach ( var v in ents.FindInSphere( trace.HitPos, 100 ) )
		{
			if ( v.GetClass().Contains( "ring_base" ) && !( (RingBase)v ).Busy ) // :find("ring_base_*") is a Lua pattern: "ring_base" and any number of "_"
			{
				var len = ( trace.HitPos - v.GetPos() ).Length;
				if ( len < dist )
				{
					dist = len;
					ring = (RingBase)v;
				}
			}
		}
		// Not found a ring? Well, call closest
		if ( ring == null )
		{
			var dist2 = 500.0; // local dist = 500 (shadows the first one)
			foreach ( var v in ents.FindByClass( "ring_base_*" ) )
			{
				var len = ( pos - v.GetPos() ).Length;
				if ( len < dist2 )
				{
					dist2 = len;
					ring = (RingBase)v;
				}
			}
		}
		return ring;
	}
	// end

	// if CLIENT then

	//################### Positions the viewmodel correctly @aVoN
	// function SWEP:GetViewModelPosition(p,a)
	//	p = p - 7*a:Up() - 6*a:Forward() + 1*a:Right();
	//	a:RotateAroundAxis(a:Right(),20);
	//	a:RotateAroundAxis(a:Up(),5);
	//	return p,a;
	// end   (GAP: the engine layer positions the viewmodel)

	//################### Tell a player how to use this @aVoN
	public override void DrawHUD()
	{
		var mode = "Push";
		var @int = Weapon.GetNetworkedInt( "Mode", 1 );
		if ( @int == 1 )
		{
			mode = "Push";
		}
		else if ( @int == 2 )
		{
			mode = "Cook Brain";
		}
		else if ( @int == 3 )
		{
			mode = "Call Nearest Rings";
		}
		else if ( @int == 4 )
		{
			mode = "Open Ring Dial Menu";
		}
		draw.WordBox( 8, ScrW() - 188, ScrH() - 120, "Primary: " + mode, "Default", Color( 0, 0, 0, 80 ), Color( 255, 220, 0, 220 ) );
	}
	// end
}
