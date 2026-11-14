using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/weapons/weapon_zat.lua (Zat'nik'tel for GarrysMod10, Copyright (C) 2007 aVoN): the zat. One class for the shared part and the SERVER
/// block; the CLIENT block (icons, language, GetViewModelPosition) is the static members at the end.
/// ENT fields the Lua puts on other entities (ZatMode, LastZat, ZatIgnore) live in their Tbl, as in GMod.
/// </summary>
public class WeaponZat : Swep
{
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("weapon")) then return end
	public WeaponZat()
	{
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		PrintName = SGLanguage.GetMessage( "weapon_zat" );
		Category = SGLanguage.GetMessage( "weapon_cat" );
		// end
		Author = "aVoN";
		Contact = "http://forums.facepunchstudios.com/aVoN";
		Purpose = "Paralyze,Kill and let things disappear";
		Instructions = "Aim,fire,then ask questions";
		Base = "weapon_base";
		Slot = 1;
		SlotPos = 4;
		DrawAmmo = true;
		DrawCrosshair = true;
		ViewModel = "models/v_zat_tauri.mdl";
		WorldModel = "models/w_zat.mdl";
		HoldType = "pistol";

		// primary.
		Primary.ClipSize = -1;
		Primary.DefaultClip = 50;
		Primary.Automatic = false;
		Primary.Ammo = "GaussEnergy";

		// secondary
		Secondary.ClipSize = -1;
		Secondary.DefaultClip = -1;
		Secondary.Automatic = false;
		Secondary.Ammo = "none";
	}

	/// <summary>SWEP.Sounds (SERVER).</summary>
	public sealed class SoundTable { public string[] Shot = { "zat/zat_shot1.mp3", "zat/zat_shot2.mp3" }; public string Deploy = "zat/zat_engage.mp3", Holster = "zat/zat_holster.mp3"; }
	public SoundTable Sounds = new();

	// Theses entities can't get dissolved!
	public string[] ProtectedEntities = { "func_", "prop_door_rotating" };

	public double? LastShot;
	public double MaxSize, KillDistance, DissolveDistance;

	/// <summary>The file level part: list.Set("CAP.Weapon", ...), list.Add("NPCUsableWeapons", ...), run once per world.</summary>
	public static void Load( GmodWorld w, Func<Swep> make )
	{
		w.Enter();
		var swep = make();
		// spawnables.
		list.Set( "CAP.Weapon", swep.PrintName ?? "", swep );
		// Add weapon for NPCs
		list.Add( "NPCUsableWeapons", new NpcWeapon( "weapon_zat", swep.PrintName ?? "" ) );
	}

	// ENT.ZatMode / ENT.LastZat of the entities the zat hit (nil is null).
	static int? ZatMode( Entity v ) => v["ZatMode"] switch { int i => i, double d => (int)d, _ => null };
	static double? LastZat( Entity v ) => v["LastZat"] switch { double d => d, int i => i, _ => null };

	//################### Deploy @aVoN
	public override bool Deploy()
	{
		Weapon.SendWeaponAnim( ACT_VM_DRAW ); // Animation
		if ( SERVER && IsValid( Owner ) )
		{
			Owner!.EmitSound( Sounds.Deploy, 90 );
		}
		return true;
	}

	//################### Holster @aVoN
	public override bool Holster()
	{
		Weapon.SendWeaponAnim( ACT_VM_HOLSTER ); // Animation
		// This fixes a gay bug, where the Zat's animation fades out and the new selected weapon too fast in so the new selected weapon has the Zat's model!
		var p = Owner!;
		if ( p.IsPlayer() )
		{
			timer.Simple( 0.5,
				() =>
				{
					if ( p != null && p.IsValid() && p.Alive() )
					{
						var w = p.GetActiveWeapon();
						if ( w != null && w.IsValid() )
						{
							w.SendWeaponAnim( ACT_VM_DRAW );
						}
					}
				}
			);
		}
		if ( SERVER ) Owner!.EmitSound( Sounds.Holster, 90 );
		return true;
	}

	//################### Shoot @aVoN
	public override bool? PrimaryAttack()
	{
		if ( Weapon.GetNextPrimaryFire() > CurTime() ) return null;
		if ( !IsValid( Owner ) || ( Owner!.IsPlayer() && Owner.GetAmmoCount( Primary.Ammo ) <= 0 ) ) return null;
		// Shot
		double add = 0.25;
		if ( ( LastShot ?? 0 ) + 1 > CurTime() )
		{
			add = 0;
			LastShot = CurTime() - 0.3;
		}
		else
		{
			LastShot = CurTime();
		}
		if ( SERVER ) SVPrimaryAttack( add == 0 );
		var e = Weapon;
		// Sync the animation with the show
		timer.Simple( add,
			() =>
			{
				if ( e != null && e.IsValid() )
				{
					e.SendWeaponAnim( ACT_VM_PRIMARYATTACK );
				}
			}
		);
		Weapon.SetNextPrimaryFire( CurTime() + 0.4 + add );
		return null;
	}

	//################### We don't have secondary @aVoN
	public override bool? SecondaryAttack() => false;

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("weapon")) then return end
	// AddCSLuaFile();

	//################### Init the SWEP @aVoN
	public override void Initialize()
	{
		// Sets how fast and how much shots an NPC shall do
		SetNPCFireRate( 0.8 );
		SetNPCMinBurst( 0 );
		SetNPCMaxBurst( 0 );
		// Set holdtype, depending on NPCs, so it doesn't look too strange
		timer.Simple( 0.2,
			() =>
			{
				if ( !IsValid( this ) ) return; // (IsValid(self) and self.SetWeaponHoldType)
				if ( Owner != null && Owner.IsValid() && Owner.IsNPC() )
				{
					var cls = Owner.GetClass();
					if ( cls != "npc_metropolice" && cls.Contains( "combine" ) )
					{
						SetWeaponHoldType( "ar2" );
					}
				}
			}
		);
		MaxSize = StarGateCfg.Get( "zat", "max_size", 110.0 );
		KillDistance = StarGateCfg.Get( "zat", "kill_distance", 100.0 );
		DissolveDistance = StarGateCfg.Get( "zat", "dissolve_distance", 60.0 );
		SetWeaponHoldType( HoldType );
	}

	//################### Initialize the shot @aVoN
	public void SVPrimaryAttack( bool fast )
	{
		var snd = Sounds.Shot[0];
		double delay = 0.4;
		if ( fast )
		{
			delay = 0;
			snd = Sounds.Shot[1];
		}
		Owner!.EmitSound( snd, 90, math.random( 96, 102 ) );
		// Maily needed for NPCs, because NPC:GetActiveWeapon() is currently Serverside. Furthermore, I can't put that into "Deploy" because it isn't called on NPCs
		// http://www.garrysmod.com/bugs/view.php?id=802 and http://www.garrysmod.com/bugs/view.php?id=801
		Owner.SetNetworkedEntity( "zat", Weapon );
		// Tracer and shot
		timer.Simple( delay, () => { if ( IsValid( this ) ) DoShoot(); } );
	}

	//################### Start a target-Trace @aVoN
	public (TraceRes, List<Entity?>) TraceForTargets( Vec3 pos, Vec3 normal, IEnumerable<Entity?> exception )
	{
		var targets = new List<Entity?>();
		var trace = StarGate.Trace.New( pos, normal * 8192, exception );
		if ( trace.Hit && IsValid( trace.Entity ) ) // We hit one person directly.
		{
			targets.Add( trace.Entity );
		}
		else // Not hit anyone - Do a circular trace to increase the probability to hit someone!
		{
			var ang = SourceMath.VectorAngles( normal );
			var euler_matrix = MMatrix.EulerRotationMatrix( ang.P, ang.Y, ang.R );
			for ( var i = 1; i <= 10; i++ )
			{
				var rad = i * 36 * Math.PI / 180;
				var origin = euler_matrix * ( 10 * new Vec3( 0, Math.Cos( rad ), Math.Sin( rad ) ) );
				trace = StarGate.Trace.New( origin + pos, normal * 8192, exception );
				if ( trace.Hit && trace.Entity!.IsValid() && !targets.Contains( trace.Entity ) )
				{
					targets.Add( trace.Entity );
					break;
				}
			}
		}
		return (trace, targets);
	}

	//################### Do the shot @aVoN
	public void DoShoot()
	{
		var p = Owner;
		if ( !IsValid( p ) ) return;
		if ( Owner!.IsPlayer() ) TakePrimaryAmmo( 1 ); // Take one Ammo
		var pos = p!.GetShootPos();
		// This checks, if we are actually shooting in first person mode or spectating out selve from a camera (Workaround due to clientside limitations)
		double spectating = 1;
		if ( p.IsPlayer() && p.GetViewEntity() == p ) spectating = 0;
		//################### Multiple-Tracelines to hit an enemy much better
		var (trace, targets) = TraceForTargets( pos, p.GetAimVector(), new List<Entity?> { p } );
		//################### Muzzle
		var fx = new EffectData();
		fx.SetScale( 0 );
		fx.SetOrigin( pos );
		fx.SetEntity( p );
		fx.SetAngles( new Ang( 40, 142, 255 ) );
		fx.SetRadius( 64 );
		util.Effect( "energy_muzzle", fx, true );
		//################### The Zat-Tracer
		fx = new EffectData();
		fx.SetScale( spectating );
		fx.SetOrigin( pos );
		fx.SetStart( trace.HitPos );
		fx.SetEntity( p );
		util.Effect( "zat_tracer", fx, true );
		//################### Hit the shield? Do a flicker effect FIXME: I Really should movethese HasEnergy <=> Depleted shit to the shield soon
		if ( IsValid( trace.Entity ) )
		{
			var cls = trace.Entity!.GetClass();
			if ( cls == "shield" )
			{
				if ( tobool( ( (IHitReturns)trace.Entity ).HitReturning( Weapon, trace.HitPos, 3, -1 * trace.Normal ) ) ) return;
			}
			else if ( cls == "shield_core_buble" )
			{
				if ( tobool( ( (IHitReturns)trace.Entity ).HitReturning( Weapon, trace.HitPos, 3, trace.Normal ) ) ) return;
			}
			else if ( cls == "event_horizon" )
			{
				// Event horizon! Make the shot go through! (This will make the zat only go through ONE (1!) time. So for any idiot, trying to shout the shot through 1000 gates: Be disappointed. It's not my intention to add idiotic-special cases!)
				// GAP (native stargate simulation only, until the cutover): its event_horizon is not a scripted entity of the shim; Target, TeleportVectorWithEffect, EnterEffect and Sounds.Teleport come through Entity.EventHorizon (IEventHorizon).
				var eh = trace.Entity.EventHorizon;
				if ( eh != null && IsValid( eh.Target ) && trace.Entity.GetForward().Dot( trace.Normal ) < 0 )
				{
					var (npos, normal) = eh.TeleportVectorWithEffect( trace.HitPos, trace.Normal );
					(trace, targets) = TraceForTargets( npos, normal, new List<Entity?> { p, trace.Entity, eh.Target } ); // Reset the traces!
					// Now draw a new Zat-Trace!
					var fx2 = new EffectData();
					fx2.SetScale( 1 );
					fx2.SetOrigin( npos );
					fx2.SetStart( trace.HitPos );
					util.Effect( "zat_tracer", fx2, true );
					// I have no clue, why this is necessary, but atleast one person has a problem with this line http://mantis.39051.vs.webtropia.com/view.php?id=7
					if ( IsValid( trace.Entity ) )
					{
						trace.Entity!.EmitSound( Sounds.Shot[1], 90, math.random( 96, 102 ) );
					}
				}
				else
				{
					eh?.EnterEffect( trace.HitPos, math.random( 5, 10 ) );
					var tsnd = eh?.TeleportSounds ?? Array.Empty<string>();
					if ( tsnd.Count > 0 ) trace.Entity.EmitSound( tsnd[math.random( 1, tsnd.Count ) - 1], 90, math.random( 90, 110 ) );
					return;
				}
			}
		}
		if ( targets.Count == 0 && trace.Hit ) // Still nothing?, well do a FindInSphere
		{
			targets = ents.FindInSphere( trace.HitPos, 50 ).Cast<Entity?>().ToList();
			// Only allow props with physics
			// (targets[k] = nil leaves a hole in the Lua table, pairs skips it: the entry is dropped)
			targets.RemoveAll( v => !Entity.IsValid( v!.GetPhysicsObject() ) );
		}
		//################### Hiteffect
		if ( trace.Hit && !trace.HitSky && !( trace.Entity != null && trace.Entity.IsValid() ) )
		{
			StunEffect( NULL, trace.HitPos + trace.HitNormal * 10, 0 ); // Nothing hit - Just to zapping on the e.g. the wall
		}
		//################### Check for near objects - The will get stunned too
		targets = FindNearEnts( targets );
		//################### Dissolve check
		var disallow_dissolve = new HashSet<Entity>(); // Just a table where I put (constrained) ents into which are not allowed to get dissolved
		var already_checked = new HashSet<Entity>(); // Just so I don't need to do the check again and again
		//################### We hit something
		foreach ( var v in targets.ToList() )
		{
			if ( IsValid( v ) && ZatMode( v! ) != 3 && !tobool( v!["ZatIgnore"] ) ) // Only valid props which are physically
			{
				var phys = v.GetPhysicsObject();
				if ( Entity.IsValid( phys ) )
				{
					var cls = v.GetClass();
					var vpos = v.GetPos();
					var health = v.Health();
					// Quick-reference. Makes the script faster than calling v:IsNPC() all the time
					var IS_NPC = v.IsNPC();
					var IS_PLAYER = v.IsPlayer();
					var low_hp = ( IS_NPC || IS_PLAYER ) && health != 0 && health < 20 && health != 8; // For NPCs and Players
					//################### Needed for disintegration and the size of the hiteffect
					var size = v.BoundingRadius();
					var dist = ( v.NearestPoint( trace.HitPos ) - trace.HitPos ).Length;
					StunEffect( v, vpos, size * math.Clamp( dist / 25, 1, 10 ) );
					//################### Apply some recoil to the prop we hit
					if ( v == trace.Entity )
					{
						phys!.ApplyForceOffset( math.Clamp( phys.GetMass(), 0, 500 ) * ( trace.Normal * 0.7 + VectorRand() * 0.3 ) * 100, trace.HitPos );
					}
					//################### Paralyze
					if ( ( LastZat( v ) == null || LastZat( v ) + 15 < CurTime() ) && !low_hp )
					{
						if ( health > 1 )
						{
							v.TakeDamage( 1, p ); // Apply some damage - Just to draw an Hit effect on the hud on player's screen and play NPC's pain-noise
						}
						if ( IS_PLAYER && !v.HasGodMode() )
						{
							// Old health and armor
							var armor = v.Armor();
							// New health and armor
							var new_health = math.Clamp( health - health / ( 1.3 * math.Clamp( armor / 100, 1, 5 ) ) + math.random( -20, 20 ), 10, health );
							var new_armor = math.Clamp( armor - armor / 3 + math.random( -20, 20 ), 0, armor );
							v.SetHealth( new_health );
							v.SetArmor( new_armor );
							//################### Slowdown
							// Garry fucked up SprintDisable/Enable with the latest updates
							//v:SprintDisable();
							//timer.Create("StarGate.UnParalyze",4,1,v.SprintEnable,v);
							// I hope this is not interfearing with any gamemodes... Blame garry if the zat makes you slow down permanently then!
							GAMEMODE.SetPlayerSpeed( v, 150, 150 );
							timer.Destroy( "StarGate.UnParalyze" ); // Always start a fresh timer!
							timer.Create( "StarGate.UnParalyze", 4, 1, () => { if ( IsValid( v ) ) GAMEMODE.SetPlayerSpeed( v, 250, 500 ); } );
							if ( new_health >= 150 ) return; // He has had too much health. He will need more hits to die!
						}
						else if ( IS_NPC )
						{
							var new_health = math.Clamp( health / 2 + math.random( -20, 20 ), 1, health );
							v.SetHealth( new_health );
							//################### Clear the NPC's state and sequence to make them stop for a moment
							v.ExitScriptedSequence();
							if ( cls == "npc_antlionguarg" )
							{
								v.SetNPCState( NPC_STATE_IDLE );
							}
							else
							{
								var previous_state = v.GetNPCState();
								v.SetNPCState( NPC_STATE_NONE );
								timer.Simple( 2, () => { if ( v.IsValid() ) v.SetNPCState( previous_state ); } );
							}
							if ( new_health >= 90 ) return; // (return false)
						}
						v["ZatMode"] = 1;
					}
					//################### Kill
					else if ( ( ZatMode( v ) == 1 || low_hp ) && dist < KillDistance )
					{
						if ( IS_PLAYER || IS_NPC )
						{
							if ( ( IS_PLAYER && !v.HasGodMode() ) || IS_NPC )
							{
								v.SetHealth( 1 ); // Small health, easier kill
								var offset = new Vec3( 0, 0, 50 );
								if ( IS_NPC )
								{
									offset = new Vec3( 0, 0, 30 ); // A bit more down
								}
								else
								{
									v.SetArmor( 0 ); // Remove all armor
								}
								v.SetShouldServerRagdoll( true ); // Will make you able to vaporize with next shot.
								v.TakeDamage( 10, p ); // Will kill, definately (Exept for rollermines)
							}
							//################### Check for NPC-Ragdolls to make them dissovle when hit with the next shot
							if ( IS_NPC )
							{
								foreach ( var r in ents.FindInSphere( vpos, 60 ) )
								{
									if ( IsValid( r ) && r.GetClass() == "prop_ragdoll" )
									{
										// Make the NPC's ragdoll valid for dissolve
										r["ZatMode"] = 2;
										r["LastZat"] = CurTime();
										// Apply some force to the ragdoll
										if ( Entity.IsValid( r.GetPhysicsObject() ) )
										{
											r.GetPhysicsObject()!.ApplyForceCenter( ( trace.Normal * 0.7 + VectorRand() * 0.3 ) * 60000 );
										}
										break;
									}
								}
							}
							else
							{
								v["LastZat"] = null;
								return;
							}
						}
						else
						{
							// Destroy breakable props
							if ( phys!.IsMoveable() && health != 0 )
							{
								v.SetHealth( 1 );
								v.TakeDamage( 10, p );
							}
						}
						v["ZatMode"] = 2;
					}
					//################### Disintegrate (Either allowed on valid props or ragdolls)
					else if ( ZatMode( v ) == 2 && StarGateCfg.Get( "zat", "dissolve", true ) )
					{
						if ( ( !disallow_dissolve.Contains( v ) && !IS_PLAYER && !MapObject( v ) && phys!.IsMoveable() && size < MaxSize && dist < DissolveDistance ) || cls == "prop_ragdoll" )
						{
							//################### It is constrained - Check with what and decide whether to dissolve or not
							if ( !already_checked.Contains( v ) && constraint.HasConstraints( v ) )
							{
								var entities = StarGate.GetConstrainedEnts( v, 8 );
								if ( entities != null )
								{
									var allow = true;
									if ( entities.Count > 20 ) // Contraption bigger than 20 props - Don't allow dissolve!
									{
										allow = false;
									}
									else
									{
										foreach ( var e in entities )
										{
											already_checked.Add( e );
											// Constrained to World = Energy goes into the world - No dissolve possible
											if ( e.IsWorld() )
											{
												allow = false;
												break;
											}
											// Valid phyisical object?
											var ephys = e.GetPhysicsObject();
											if ( Entity.IsValid( ephys ) )
											{
												// One part is frozen: So the whole contraption can't get dissolved
												if ( !ephys!.IsMoveable() )
												{
													allow = false;
													break;
												}
												var esize = e.BoundingRadius();
												if ( esize > 110 || ( ( e.NearestPoint( vpos ) - vpos ).Length + esize ) > MaxSize )
												{
													allow = false;
													break;
												}
											}
										}
									}
									// Tell the script, not to check the ents which are marked as "undissolveable"
									if ( !allow )
									{
										foreach ( var e in entities )
										{
											disallow_dissolve.Add( e );
											e["ZatMode"] = null;
											e["LastZat"] = null;
										}
										return;
									}
								}
							}
							//################### Do the dissolve effect
							double desintegration_time = 2;
							var dfx = new EffectData();
							dfx.SetScale( desintegration_time );
							dfx.SetEntity( v );
							v.SetRenderMode( 2 );
							v.SetKeyValue( "renderamt", 0 );
							util.Effect( "zat_disintegrate", dfx );
							v.SetCollisionGroup( COLLISION_GROUP_DEBRIS );
							timer.Simple( desintegration_time + 0.3, () => { if ( v.IsValid() ) v.Remove(); } );
							v["ZatMode"] = 3; // Killed!
						}
					}
					v["LastZat"] = CurTime();
				}
			}
		}
	}

	//################### The Zat-Stun-Effect @aVoN
	/// <param name="eIsNil">Lua nil for e. NULL is C# null in the shim but a truthy userdata in Lua, so the dummy below is only made for a real nil.</param>
	public void StunEffect( Entity? e, Vec3 pos, double size, bool eIsNil = false )
	{
		var fx = new EffectData();
		fx.SetOrigin( pos );
		fx.SetScale( size ); // A type of refect ammount. As bigger the Entity is, as less energy-zaps
		fx.SetEntity( e );
		util.Effect( "zat_impact", fx, true );
		// Create a dummy SENT, so we can have the TeslaHitboxes where we shot
		if ( eIsNil )
		{
			e = ents.Create( "prop_dynamic_override" );
			e.SetKeyValue( "rendermode", 10 );
			e.SetColor( GmodLib.Color( 255, 255, 255, 1 ) );
			e.SetModel( "models/gibs/hgibs.mdl" );
			e.SetPos( pos );
			e.Spawn();
			e.Fire( "Kill", 0, 1.1 );
		}
		//################### Do zapping-effects
		if ( IsValid( e ) )
		{
			timer.Create( "Zapping" + e!.EntIndex(), 0.1, Math.Floor( 10 / math.Clamp( size / 100, 1, 5 ) ), () =>
			{
				var zfx = new EffectData();
				zfx.SetStart( pos );
				zfx.SetOrigin( pos );
				zfx.SetScale( 10 );
				zfx.SetMagnitude( 10 );
				zfx.SetEntity( e );
				util.Effect( "TeslaHitBoxes", zfx );
			} );
		}
	}

	//################### Findes near ents @aVoN
	public List<Entity?> FindNearEnts( List<Entity?> entities, HashSet<Entity>? checked_ = null, int? passes_ = null )
	{
		var @checked = checked_ ?? new HashSet<Entity>();
		var passes = ( passes_ ?? 0 ) + 1;
		foreach ( var e in entities.ToList() ) // (pairs over a table that grows: the entries added below are visited by the next pass)
		{
			if ( !@checked.Contains( e! ) )
			{
				@checked.Add( e! );
				var radius = e!.BoundingRadius();
				if ( radius < 120 )
				{
					var pos = e.GetPos();
					foreach ( var v in ents.FindInSphere( pos, radius + 50 ) ) // Finding entities near that prop in most cases
					{
						if ( !@checked.Contains( v ) && Entity.IsValid( v.GetPhysicsObject() ) )
						{
							// Check for distance between both entities
							var my_nearest = v.NearestPoint( pos );
							if ( entities.Count == 6 ) break;
							if ( ( e.NearestPoint( my_nearest ) - my_nearest ).Length < 30 )
							{
								entities.Add( v );
							}
						}
					}
					if ( entities.Count == 6 ) break;
				}
			}
		}
		if ( entities.Count < 6 && passes < 4 ) // Whatever comes first - Too much entities or too much passes will break the recursive search
		{
			return FindNearEnts( entities, @checked, passes );
		}
		return entities;
	}

	//################### We dont want dematerialize mapobjects @aVoN
	public bool MapObject( Entity e )
	{
		if ( e.GetModel().Contains( '*' ) ) return true;
		var cls = e.GetClass();
		foreach ( var v in ProtectedEntities )
		{
			if ( cls.Contains( v ) ) return true;
		}
		return false;
	}

	// end

	// if CLIENT then
	// GAP: icons, killicons and language are the engine layer's. The calls the Lua makes, with their arguments:

	/// <summary>The CLIENT block of the file: the calls it makes at load.</summary>
	public static void LoadClient()
	{
		// Inventory Icon
		if ( FileExists( "materials/VGUI/weapons/zat_inventory.vmt" ) ) WepSelectIcon = surface.GetTextureID( "VGUI/weapons/zat_inventory" );
		// Kill Icon
		if ( FileExists( "materials/VGUI/weapons/zat_killicon.vmt" ) )
		{
			killicon.Add( "weapon_zat", "VGUI/weapons/zat_killicon", GmodLib.Color( 255, 255, 255 ) );
		}
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		language.Add( "GaussEnergy_ammo", SGLanguage.GetMessage( "naquadah" ) );
		language.Add( "weapon_zat", SGLanguage.GetMessage( "weapon_zat" ) );
	}
	public static int WepSelectIcon;

	//################### Positions the viewmodel correctly @aVoN
	public static (Vec3, Ang) GetViewModelPosition( Vec3 p, Ang a )
	{
		var v = SourceMath.AngleVectors( a );
		p = p + 1 * v.Up - v.Forward - 4 * v.Right;
		return (p, a);
	}

	// end
}
