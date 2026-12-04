using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>
/// lua/entities/tac_bomb.lua (Ronon Dex, Rafael De Jongh, AlexALX): the thrown tac of weapon_sg_tac. The SWEP sets Owner, IsThrownTac, Stun, Kill and Smoke on it
/// (table fields: written through the indexer, Kill is also the Entity:Kill of the shim).
/// </summary>
public class TacBomb : Entity
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public override string? Type => "anim";
	public string Base = "base_anim";
	public string PrintName = "Tac";
	public string Author = "Ronon Dex, Rafael De Jongh, AlexALX";
	public string Contact = "";
	public bool Spawnable = false;
	public bool AdminSpawnable = false;
	public int RenderGroup = RENDERGROUP_BOTH; // GAP: RenderGroup not modelled

	//if (1==1) then return end -- temporary disabled

	// if SERVER then
	// AddCSLuaFile();

	public double MaxShoots, MaxTargets, ThinkInterval, Range, BlastRange, BlastDamage, Shoots, Targets;
	public bool Destroyed;

	public override void Initialize()
	{
		SetModel( "models/boba_fett/tac/w_tac.mdl" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetRenderMode( RENDERMODE_NORMAL );

		MaxShoots = StarGateCfg.Get( "tac", "max_shoots", 50.0 );
		MaxTargets = StarGateCfg.Get( "tac", "max_targets", 5.0 );
		ThinkInterval = StarGateCfg.Get( "tac", "shoot_interval", 0.5 );
		Range = StarGateCfg.Get( "tac", "range", 800.0 );
		BlastRange = StarGateCfg.Get( "tac", "blast_range", 200.0 );
		BlastDamage = StarGateCfg.Get( "tac", "blast_damage", 200.0 );

		Shoots = 0;
	}

	public override void Use( Entity? ply )
	{
		if ( IsValid( Owner ) && ply == Owner )
		{
			if ( !ply!.HasWeapon( "weapon_sg_tac" ) )
			{
				ply.Give( "weapon_sg_tac" );
				ply.GetWeapon( "weapon_sg_tac" )!["Ammo"] = 1.0;
			}
			else
			{
				ply.GetWeapon( "weapon_sg_tac" )!["Ammo"] = Convert.ToDouble( ply.GetWeapon( "weapon_sg_tac" )!["Ammo"] ) + 1;
			}
			ResetSwep();
			Remove();
		}
	}

	public override bool Think()
	{

		if ( tobool( this["IsThrownTac"] ) )
		{
			if ( tobool( this["Stun"] ) || tobool( this["Kill"] ) )
			{
				Targets = 0;
				foreach ( var v in ents.FindInSphere( GetPos(), Range ) )
				{
					if ( v.IsPlayer() && v.Alive() || v.IsNPC() )
					{
						if ( IsValid( v ) )
						{
							if ( !( v == Owner ) )
							{
								if ( tobool( this["Kill"] ) )
								{
									if ( MaxTargets > 0 && Targets >= MaxTargets )
									{
										return false; // return; (the Think ends without NextThink: the engine thinks again at once)
									}
									var allow = hook.Call( "StarGate.Tac.DamagePlayer", null, v, this );
									if ( allow == null || tobool( allow ) )
									{
										if ( MaxShoots > 0 && Shoots >= MaxShoots )
										{
											Destroy();
											return false;
										}
										var bullet = new GameBullet
										{
											Src = GetPos(),
											Attacker = Backing,
											Dir = SourceMath.Normalized( v.LocalToWorld( v.OBBCenter() ) - GetPos() ),
											Spread = new Vec3( 0.01, 0.01, 0.01 ),
											Num = 1,
											Damage = 200,
											Force = 55,
											Tracer = 1,
											TracerName = "zat_tracer",
										};
										FireBullets( bullet );
										Shoots = Shoots + 1;
										Targets = Targets + 1;
									}
								}
								else if ( tobool( this["Stun"] ) )
								{
									var ent = v;
									timer.Simple( 3, () =>
									{
										if ( IsValid( ent ) && ( ent.IsPlayer() && ent.Alive() || ent.IsNPC() ) && !tobool( ent["Stunned"] ) )
										{
											if ( IsValid( this ) )
											{
												var allow = hook.Call( "StarGate.Tac.StunPlayer", null, ent, this );
												if ( allow == null || tobool( allow ) )
												{
													StunEnt( ent );
													this["Stun"] = false;
													//timer.Simple(10, function() self:Remove() end);
													ResetSwep();
													Remove();
												}
											}
										}
									} );
								}
							}
						}
					}
				}
			}
		}

		NextThink( CurTime() + ThinkInterval );
		return true;
	}

	public void StartSmoke()
	{
		if ( tobool( this["Smoke"] ) )
		{
			for ( var i = 1; i <= 6; i++ )
			{
				var sfx = new EffectData();
				sfx.SetOrigin( GetPos() );
				util.Effect( "tac_smoke", sfx, true, true );
			}
			ResetSwep();
			Remove();
		}
	}

	//########### Stun the player or NPC @RononDex, Person8880
	public void StunEnt( Entity Ent )
	{

		if ( IsValid( Ent ) )
		{
			if ( Ent.IsPlayer() && !Ent.HasGodMode() )
			{
				if ( !tobool( Ent["Stunned"] ) )
				{
					var model = Ent.GetModel();
					var Ragdoll = ents.Create( "prop_ragdoll" );
					var EntID = Ent.EntIndex();

					Ent["Stunned"] = true;
					Ent.Freeze( true );
					Ent.SetNoDraw( true );
					Ent.SetNotSolid( true );
					Ent.DrawViewModel( false );
					Ent.DrawWorldModel( false );
					Ent.SendLua( "LocalPlayer().Stunned = true" );
					Ent.SetNWEntity( "StunRagdoll", Ragdoll );

					Ent.SetNWInt( "TacStunned", (int)CurTime() ); // GAP: SetNWInt takes an int, the Lua stores the fractional CurTime()

					Ragdoll.SetModel( model );
					Ragdoll.SetPos( Ent.GetPos() );
					Ragdoll.Owner = Owner;
					Ragdoll.Spawn();
					Ragdoll.Activate();
					//Kill the player when their ragdoll is destroyed, in case a Stargate eats it or something...
					Ragdoll.CallOnRemove( "RagdollRemoved", _ =>
					{
						if ( IsValid( Ent ) && tobool( Ent["Stunned"] ) )
						{
							if ( timer.Exists( "EnergyPulseStun" + EntID ) )
							{
								timer.Destroy( "EnergyPulseStun" + EntID );
							}
							Ent["Stunned"] = null;
							Ent.SendLua( "LocalPlayer().Stunned = nil" );
							Ent.SetNWEntity( "StunRagdoll", null );
							Ent.Freeze( false );
							Ent.SetNoDraw( false );
							Ent.SetNotSolid( false );
							Ent.DrawViewModel( true );
							Ent.DrawWorldModel( true );
							Ent.SetPos( Ragdoll.GetPos() );
							Ent.Kill();
						}

						hook.Remove( "EntityTakeDamage", "StunRagdollDamage" + EntID );
					} );

					//Damage hook to transfer damage on the ragdoll to the player, killing them if necessary.
					hook.Add( "EntityTakeDamage", "StunRagdollDamage" + EntID, a =>
					{
						var ent = a[0] as Entity;
						var dmginfo = (Wire.Gmod.DamageInfo)a[4]!;
						if ( ent == Ragdoll && tobool( Ent["Stunned"] ) )
						{
							var amount = dmginfo.GetDamage();
							if ( dmginfo.GetDamageType() == 1 )
							{
								amount = amount * 0.05;
							}
							var NewHP = Ent.Health() - amount;
							if ( NewHP <= 0 )
							{
								Ent["Stunned"] = null;
								Ent.SendLua( "LocalPlayer().Stunned = nil" );
								Ent.SetNWEntity( "StunRagdoll", null );
								Ent.Freeze( false );
								Ent.SetNoDraw( false );
								Ent.SetNotSolid( false );
								Ent.DrawViewModel( true );
								Ent.DrawWorldModel( true );
								Ent.SetPos( Ragdoll.GetPos() );
								Ent.Kill();

								Ragdoll.Remove();
							}
							else
							{
								Ent.SetHealth( NewHP );
							}
						}
						return null;
					} );

					timer.Create( "TacStun" + EntID, 10, 1, () =>
					{
						if ( IsValid( Ent ) && tobool( Ent["Stunned"] ) )
						{
							Ent["Stunned"] = null;
							Ent.SendLua( "LocalPlayer().Stunned = nil" );
							Ent.SetNWEntity( "StunRagdoll", null );
							Ent.Freeze( false );
							Ent.SetNoDraw( false );
							Ent.SetNotSolid( false );
							Ent.DrawViewModel( true );
							Ent.DrawWorldModel( true );
							if ( IsValid( Ragdoll ) )
							{
								Ent.SetPos( Ragdoll.GetPos() );
							}
						}

						hook.Remove( "EntityTakeDamage", "StunRagdollDamage" + EntID );

						if ( IsValid( Ragdoll ) )
						{
							Ragdoll.Remove();
						}
					} );
				}
			}
			else if ( Ent.IsNPC() )
			{
				if ( !tobool( Ent["Stunned"] ) )
				{
					var model = Ent.GetModel();
					var Weapon = Ent.GetActiveWeapon();
					var Ragdoll = ents.Create( "prop_ragdoll" );
					var EntID = Ent.EntIndex();

					var State = Ent.GetNPCState();
					Ent.SetNPCState( NPC_STATE_NONE );
					Ent.SetNoDraw( true );
					Ent.SetNotSolid( true );
					Ent.CapabilitiesRemove( CAP_USE_WEAPONS );
					Ent["Stunned"] = true;

					if ( IsValid( Weapon ) )
					{
						Weapon!.SetNoDraw( true );
					}

					Ragdoll.SetModel( model );
					Ragdoll.SetPos( Ent.GetPos() );
					Ragdoll.Owner = Owner;
					Ragdoll.Spawn();
					Ragdoll.Activate();
					//Kill the NPC when their ragdoll is destroyed.
					Ragdoll.CallOnRemove( "RagdollRemoved", _ =>
					{
						if ( IsValid( Ent ) && tobool( Ent["Stunned"] ) )
						{
							if ( timer.Exists( "EnergyPulseStun" + EntID ) )
							{
								timer.Destroy( "EnergyPulseStun" + EntID );
							}
							Ent["Stunned"] = null;
							Ent.SetNoDraw( false );
							Ent.SetNotSolid( false );
							Ent.SetPos( Ragdoll.GetPos() );
							Ent.SetHealth( 0 );
							Ent.SetNPCState( NPC_STATE_DEAD );
						}

						hook.Remove( "EntityTakeDamage", "StunRagdollDamage" + EntID );
					} );
					//This can be a bit buggy, the NPCs sometimes just stand there for a few seconds then die after being flung around.
					hook.Add( "EntityTakeDamage", "StunRagdollDamage" + EntID, a =>
					{
						var ent = a[0] as Entity;
						var dmginfo = (Wire.Gmod.DamageInfo)a[4]!;
						var amount = dmginfo.GetDamage();
						if ( ent == Ragdoll )
						{
							var NewHP = Ent.Health() - amount;
							if ( NewHP <= 0 )
							{
								Ent["Stunned"] = null;
								Ent.SetNoDraw( false );
								Ent.SetNotSolid( false );
								Ent.SetPos( Ragdoll.GetPos() );
								Ent.SetHealth( 0 );
								Ent.SetNPCState( NPC_STATE_DEAD );

								Ragdoll.Remove();
							}
							else
							{
								Ent.SetHealth( NewHP );
							}
						}
						return null;
					} );

					timer.Create( "TacStun" + EntID, 10, 1, () =>
					{
						if ( IsValid( Ent ) && tobool( Ent["Stunned"] ) )
						{
							Ent["Stunned"] = null;
							Ent.SetNPCState( State );
							Ent.SetNoDraw( false );
							Ent.SetNotSolid( false );
							Ent.SetPos( Ragdoll.GetPos() );
							Ent.CapabilitiesAdd( CAP_USE_WEAPONS );

							if ( IsValid( Weapon ) )
							{
								Weapon!.SetNoDraw( false );
							}
						}

						hook.Remove( "EntityTakeDamage", "StunRagdollDamage" + EntID );

						if ( IsValid( Ragdoll ) )
						{
							Ragdoll.Remove();
						}
					} );
				}
			}
		}

		var fx = new EffectData();
		fx.SetStart( Ent.GetPos() );
		fx.SetOrigin( Ent.GetPos() );
		fx.SetScale( 10 );
		fx.SetMagnitude( 10 );
		fx.SetEntity( Ent );
		util.Effect( "TeslaHitBoxes", fx );
	}

	public override void OnTakeDamage( Wire.Gmod.DamageInfo dmg )
	{

		Destroy();

	}

	public void Destroy()
	{
		if ( Destroyed || !IsValid( this ) ) return;
		var e = this;
		/*
		for k,v in pairs(ents.FindInSphere(e:GetPos(),200)) do
			if(IsValid(v)) then
				if(not (v==self)) then
					local allow = hook.Call("StarGate.Tac.KillOrDamage",nil,v,self);
					if (allow==nil or allow) then
						if(v:IsPlayer()) then
							if(not (v==self.Owner) and not v:HasGodMode()) then
								v:Kill();
							end
						elseif(v:IsNPC()) then
							v:Health(0);
						else
							v:TakeDamage(100);
						end
					end
				end
			end
		end*/

		Destroyed = true; // FIX FOR CRASH!
		util.BlastDamage( Owner, this, GetPos(), BlastRange, BlastDamage );

		var fx = new EffectData();
		fx.SetOrigin( GetPos() );
		fx.SetMagnitude( 50 );
		util.Effect( "Explosion", fx, true, true );
		Remove();

		ResetSwep();
	}

	public void ResetSwep()
	{
		var tac = Owner!.GetWeapon( "weapon_sg_tac" );
		if ( IsValid( tac ) )
		{
			tac!["ThrownTac"] = false;
			tac["CanThrow"] = true;
			tac.SetNWBool( "CanThrow", true );
			if ( Convert.ToDouble( tac["Ammo"] ) <= 0 )
			{
				tac.Remove();
			}
		}
	}

	// end

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "tac_bomb", () => new TacBomb() );
		w.Register( "tac_bomb#cl", () => new TacBombCl() );
		// hook.Add("HUDPaint","TacStunFlash",FlashStun)
		hook.Add( "HUDPaint", "TacStunFlash", _ => { TacBombCl.FlashStun(); return null; } );
	}
}

/// <summary>lua/entities/tac_bomb.lua, the <c>if CLIENT then</c> block.</summary>
public class TacBombCl : Entity
{
	// local started = false;
	static double? Started
	{
		get => GmodWorld.Current.Wire.Globals.TryGetValue( "tac_bomb#cl.started", out var v ) ? v as double? : null;
		set => GmodWorld.Current.Wire.Globals["tac_bomb#cl.started"] = value;
	}

	public override void Draw()
	{
		DrawModel();
	}

	public override bool Think()
	{

		Started = LocalPlayer().GetNWInt( "TacStunned" ); // the Lua's 0 default stays 0 (a number, truthy in Lua)
		return true;
	}

	public static void FlashStun()
	{
		if ( Started == null ) return; // if(not started) then return end;
		var time = CurTime() - Started.Value;
		var mul = Math.Cos( math.Clamp( time, 0, 1 ) * 2 * Math.PI ); // Will do the job in 1/4 second
		if ( mul < 0 || time > 0.25 )
		{
			Started = null;
			return;
		}
		surface.SetDrawColor( 255, 255, 255, mul * 255 );
		surface.DrawRect( 0, 0, ScrW(), ScrH() );
	}
}
