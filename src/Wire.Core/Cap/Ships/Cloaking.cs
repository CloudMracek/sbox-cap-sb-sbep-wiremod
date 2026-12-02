using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Ships;

/// <summary>
/// lua/entities/cloaking.lua (Cloaking for GarrysMod10, Copyright (C) 2007 aVoN): the cloaking field, server part. ENT.Type = "anim", ENT.Base = "base_anim".
/// The client part (Draw, the HUDDrawTargetID hook) is <see cref="CloakingCl"/>. The fields the Lua sets on other entities (e.IsCloaked, e.CloakStart,
/// e.OldAlpha ...) are table fields of those entities.
/// The cloaking effect itself is lua/effects/cloaking.lua (CloakingEffect.cs, util.Effect "cloaking" raises it); CPPI is nil in the shim, so the friends of the owner are never sent.
/// </summary>
public sealed class Cloaking : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public override string? Type => "anim";
	public string PrintName = "Cloaking";
	public string Author = "aVoN";
	public string WireDebugName = "Cloaking";
	public bool CAP_NotSave = true;
	public bool Spawnable = false, AdminSpawnable = false;

	//################# HEADER #################
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("base")) then return end
	// AddCSLuaFile();

	public sealed class SoundsT { public string Hit = Sound( "shields/shield_hit.mp3" ); }
	public SoundsT Sounds = new();
	public Cloaking()
	{
		this["IgnoreTouch"] = true; // For staff blasts
		this["NotTeleportable"] = true;
		this["NoDissolve"] = true;
		this["CDSIgnore"] = true; // CDS Immunity
		// function ENT:gcbt_breakactions() end; ENT.hasdamagecase = true; -- GCombat invulnarability!
		this["hasdamagecase"] = true;
	}

	// ---- self.* members ----
	/// <summary>self.Size is read before it is set (self.Size or 300): the field the creator may write (e["Size"] = ...).</summary>
	public double Size;
	bool sizeSet;
	public Entity? Parent;
	public Dictionary<string, bool> Disallowed = new(), Exceptions = new();
	/// <summary>self.nocollide: shared with Catdaemon's shield and the staff weapon (same table name).</summary>
	public Dictionary<Entity, bool> nocollide = new();
	bool startTouchDummy, endTouchDummy; // self.StartTouch = function() end; self.EndTouch = function() end

	// table fields of the cloaked entities
	static double? Num( Entity e, string k ) => e[k] is { } v && !( v is bool ) ? Convert.ToDouble( v ) : null;
	static Entity? Ent( Entity e, string k ) => e[k] as Entity;

	//################# SENT CODE ###############

	static bool netPooled;

	//################# Init @aVoN
	public override void Initialize()
	{
		if ( !netPooled ) { util.AddNetworkString( "Stargate.Cloak.Friends" ); netPooled = true; }
		if ( !( this["Size"] is { } sv ) ) { sv = 300.0; } // Make it by default at least fit for one player
		Size = Convert.ToDouble( sv );
		sizeSet = true;
		Parent = GetParent();
		SetNetworkedInt( "size", (int)Size );
		SetNWEntity( "parent", Parent );
		SetMoveType( MOVETYPE_NONE );
		SetSolid( SOLID_VPHYSICS );
		PhysicsInitSphere( Size ); // Seems even when it say "Sphere" to create a Cubic PhysObject
		DrawShadow( false );
		SetNotSolid( true );
		var classnames = StarGateCfg.Get( "cloaking", "classnames", "" ).ToLowerInvariant();
		Disallowed = new();
		foreach ( var v in StarGateCfg.TrimExplode( classnames, "," ) )
		{
			Disallowed[v] = true;
		}
		var exceptions = StarGateCfg.Get( "cloaking", "exceptions", "" ).ToLowerInvariant();
		Exceptions = new();
		foreach ( var v in StarGateCfg.TrimExplode( exceptions, "," ) )
		{
			Exceptions[v] = true;
		}
		var offset = new Vec3( Size, Size, Size );
		SetCollisionBounds( -1 * offset, offset );
		// To be compatible to Catdaemons shield and/or my staffweapon, I will use the same Table name and method like he does
		nocollide = new();
		if ( Size > 1 )
		{
			foreach ( var v in ents.FindInSphere( GetPos(), Size ) )
			{
				var @class = v.GetClass().ToLowerInvariant();
				if ( IsValid( v ) && !v.IsWeapon() && !Disallowed.ContainsKey( @class ) )
				{
					// Should fix some fuck with adv dupe (but not all!)
					var movetype = v.GetMoveType();
					if ( @class != "prop_physics" && ( !v.CreatedByMap() || movetype == MOVETYPE_VPHYSICS ) || movetype == MOVETYPE_VPHYSICS && v.GetSolid() == SOLID_VPHYSICS )
					{
						if ( !( movetype == MOVETYPE_NONE ) ) // Fix for wraith harvestere'd things
						{
							nocollide[v] = true;
							// Add deriving entities (e.g. Stargate Chevrons)
							foreach ( var vv in v.GetDerived() )
							{
								nocollide[vv] = true;
							}
						}
					}
				}
			}
		}
		//################# Fetch all things in a sphere to make it nocollide
		nocollide[game.GetWorld()] = true;
		// Constrained? Add constrained entities to the list, but only do 30 passes to save performances (must fit for most contraptions)
		if ( tobool( Parent!["CloakAttached"] ) && constraint.HasConstraints( Parent ) )
		{
			foreach ( var v in StarGate.GetConstrainedEnts( Parent, 60 )! )
			{
				nocollide[v] = true;
				// Add deriving entities (e.g. Stargate Chevrons)
				foreach ( var vv in v.GetDerived() )
				{
					nocollide[vv] = true;
				}
				if ( tobool( v["IsUniverseGate"] ) )
				{
					if ( v["Gate"] is Entity g ) nocollide[g] = true;
					if ( v["Chevron"] is Entity c ) nocollide[c] = true;
					if ( v["Symbols"] is IEnumerable<Entity> syms ) foreach ( var s in syms ) nocollide[s] = true;
				}
			}
		}

		// After we got all entities for cloaking, cloak them now!
		foreach ( var k in nocollide.Keys.ToList() )
		{
			if ( IsValid( k ) && k != this )
			{
				// Cloak all entities
				if ( !( IsValid( Ent( k, "IsCloaked" ) ) ) )
				{
					Cloak( k, true );
				}
				else
				{
					nocollide.Remove( k );
				}
			}
		}

		if ( CPPI )
		{
			var owner = Parent!.GetVar( "Owner" ) as Entity;
			if ( owner != null && owner.IsValid() && owner.IsPlayer() )
			{
				var tbl = owner.CPPIGetFriends();
				if ( tbl != null )
				{
					net.Start( "Stargate.Cloak.Friends" );
					net.WriteEntity( owner );
					net.WriteTable( owner.CPPIGetFriends() );
					net.Broadcast();
				}
			}
		}

		// The most important thing: Makes the cloak trigger Touch() events, even when it's not solid. Only call it here after we ran the shit above!
		SetTrigger( true );
		var phys = GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.EnableCollisions( false );
		}
	}

	//################# Prevent PVS bug/drop of all networkes vars (Let's hope, it works) @aVoN
	public int UpdateTransmitState() => TRANSMIT_ALWAYS;

	//################# The most important part - This cloaks the props (if not already cloaked) @aVoN
	public override void StartTouch( Entity e )
	{
		if ( startTouchDummy ) return;
		if ( Size == 1 ) return; // Just "cloak attached" props...
		if ( !IsValid( e ) ) return;
		if ( nocollide.TryGetValue( e, out var nc ) && nc ) return; // We have already cloaked this!
		if ( IsValid( Ent( e, "IsCloaked" ) ) ) return; // Cloaked by another (valid) cloaking gen
		if ( Disallowed.ContainsKey( e.GetClass().ToLowerInvariant() ) ) return; // Do not allow theses classes!
		if ( e.GetMoveType() == MOVETYPE_NONE ) return; // Do not cloak stuff in a wraith harvester!
		// Show cloaking fade on all props
		if ( Parent!["Owner"] != e && Parent.Owner != e )
		{
			FieldPenetrated( e );
		}
		if ( !tobool( e["IgnoreTouch"] ) )
		{
			Cloak( e, true );
			// Cloak deriving entities of this too! (E.g. the parented chevrons on stargates)
			foreach ( var v in e.GetDerived() )
			{
				Cloak( v, true );
			}
			if ( tobool( e["IsUniverseGate"] ) )
			{
				Cloak( (Entity)e["Gate"]!, true );
				Cloak( (Entity)e["Chevron"]!, true );
				if ( e["Symbols"] is IEnumerable<Entity> syms ) foreach ( var s in syms ) Cloak( s, true );
			}
		}
	}

	//################# This uncloakes the props (if not already uncloaked) @aVoN
	public override void EndTouch( Entity e )
	{
		if ( endTouchDummy ) return;
		if ( Size == 1 ) return; // Just "cloak attached" props...
		if ( !IsValid( e ) ) return;
		if ( !( nocollide.TryGetValue( e, out var nc ) && nc ) ) return; // Not cloaked by us!
		//if(not (e.IsCloaked and e.IsCloaked:IsValid() and e.IsCloaked == self.Entity)) then return end; -- Cloaked by another (valid) cloaking gen
		//if(e:IsWeapon() and e:GetParent():IsValid()) then return end; -- No weapons, someone holds
		Cloak( e, false );
		// Cloak deriving entities of this too! (E.g. the parented chevrons on stargates)
		foreach ( var v in e.GetDerived() )
		{
			Cloak( v, false );
		}
		if ( tobool( e["IsUniverseGate"] ) )
		{
			Cloak( (Entity)e["Gate"]!, false );
			Cloak( (Entity)e["Chevron"]!, false );
			if ( e["Symbols"] is IEnumerable<Entity> syms ) foreach ( var s in syms ) Cloak( s, false );
		}
		// Show cloaking fade on all props
		var cloak = this;
		if ( Parent!["Owner"] != e && Parent.Owner != e )
		{
			// Doing that in a timer avoids ugly flickering
			timer.Simple( 0.2,
				() =>
				{
					if ( IsValid( cloak ) && IsValid( e ) )
					{
						FieldPenetrated( e, true );
					}
				}
			);
		}
	}

	//################# What shall we do now, when we are going to get deleted? @aVoN
	public override void OnRemove()
	{
		// First of all, stop the touch thingies interfering!
		startTouchDummy = true;
		endTouchDummy = true;
		var uncloak_table = new Dictionary<Entity, bool>( nocollide ); // Must be a copy, or it will fail if we are using self.nocollide directly: We are "indexing" it and at the same time we delete stuff from it. That was the actual "not uncloaking everything correctly" bug
		foreach ( var k in uncloak_table.Keys )
		{
			if ( IsValid( k ) )
			{
				Cloak( k, false );
				// Uncloak deriving entities (e.g. for the chevrons on the stargate) - REMOVEd due to problems. Should not be necessary here anymore
				/*
				for _,v in pairs(k:GetDerived()) do
					self:Cloak(v,false);
				end
				*/
			}
		}
	}

	//################# When the field is penetrated, we make all cloaked props visible for a short moment @aVoN
	public void FieldPenetrated( Entity e, bool check_last_penetrated = false )
	{
		var time = CurTime();
		if ( Num( e, "CloakStart" ) is not { } cs || ( CurTime() - cs > 2 ) )
		{
			foreach ( var k in nocollide.Keys.ToList() )
			{
				if ( k != e && k != null && k.IsValid() && ( !check_last_penetrated || ( time - ( Num( k, "LastPenetrated" ) ?? 0 ) ) > 1.2 ) )
				{
					CloakingEffect( k, 0.7 );
					k["LastPenetrated"] = time;
				}
			}
		}
	}

	//################# Draw the cloaking effect @aVoN
	public void CloakingEffect( Entity e, double scale )
	{
		var fx = new EffectData();
		var pos = e.GetPos();
		fx.SetOrigin( pos );
		fx.SetStart( pos );
		fx.SetEntity( e );
		fx.SetScale( scale );
		util.Effect( "cloaking", fx, true, true );
	}

	//################# Cloak an entity @aVoN
	public void Cloak( Entity e, bool b )
	{
		if ( e.IsWeapon() ) return;
		if ( ( e.GetModel() ?? "" ).Contains( '*' ) ) return; // Do not cloak brushes (like athmospheres in spacebuild)

		var phys = e.GetPhysicsObject();
		var @class = e.GetClass();
		if ( e.GetCollisionGroup() == COLLISION_GROUP_PROJECTILE || ( phys != null && phys.IsValid() ) || @class == "prop_dynamic" || tobool( e["CAP_ForceCloak"] ) )
		{
			// special hook
			if ( hook.Call( "StarGate.Cloacking.Before" + ( b ? "Cloak" : "UnCloak" ), e, this ) is false ) return;

			var time = CurTime();
			if ( ( Num( e, "LastCloakEvent" ) ?? 0 ) + 0.1 > time ) return;
			e["LastCloakEvent"] = time;
			// Undo our old timers
			var id = "cloak" + e.EntIndex();
			if ( timer.Exists( id + "end1" ) )
			{
				timer.Destroy( id + "end1" );
				if ( Num( e, "OldAlpha" ) is { } oa && b )
				{
					var color = GetColor();
					e.SetColor( Color( color.R, color.G, color.B, oa ) );
					e.SetRenderMode( (int)( Num( e, "CloakRenderMode" ) ?? 0 ) );
					//e:SetKeyValue("renderamt",e.OldAlpha); -- OLD METHOD
					e["OldAlpha"] = null;
				}
			}

			if ( timer.Exists( id + "end2" ) ) timer.Destroy( id + "end2" );
			if ( timer.Exists( id + "start" ) ) timer.Destroy( id + "start" );
			if ( timer.Exists( id + "matstart1" ) ) timer.Destroy( id + "matstart1" );
			if ( timer.Exists( id + "matstart2" ) ) timer.Destroy( id + "matstart2" );

			// Handle cloaking!
			if ( b )
			{
				if ( Num( e, "OldAlpha" ) == null )
				{
					var color = e.GetColor();
					// Must be NW'ed, so cloaked props can be seen by the owner (if he wishes too) - Handled in the cloak effect
					e.SetNWVector( "cloak_color", new Vec3( color.R, color.G, color.B ) );
					e.SetNWInt( "alpha", (int)color.A );
					e["OldAlpha"] = color.A; // So we wont accidently take the color of a cloaked prop when it goes into field, fast out and back into it
				}
				e["CloakStart"] = time;
				if ( tobool( Parent!["ImmuneOwner"] ) && !tobool( e["CloakNoDraw"] ) )
				{
					var owner = Parent.GetVar( "Owner" ) as Entity;
					if ( owner != null && owner.IsValid() && owner.IsPlayer() )
					{
						e.SetNWEntity( "cloak_player", owner );
					}
				}
				else
				{
					e.SetNWEntity( "cloak_player", this ); // Must be here as dummy SENT
				}
				if ( tobool( Parent["PhaseShifting"] ) )
				{
					e["CloakCollisionGroup"] = e.GetCollisionGroup();
					e.SetCollisionGroup( COLLISION_GROUP_WORLD );
				}

				double alpha = 0;
				// Some special SENTs need to get drawn. Alpha 0 stops drawing at all (even Lua ENT:Draw functions). Workaround for eg harvester
				if ( Exceptions.ContainsKey( e.GetClass() ) ) alpha = 1;
				// Avoids lag in multiplayer
				timer.Create( id + "start", 0.1, 1,
					() =>
					{
						if ( IsValid( e ) )
						{
							e["CloakRenderMode"] = (double)e.GetRenderMode();
							e.SetRenderMode( RENDERMODE_TRANSALPHA ); // Old Method - Rendermode may fuck up some visuals so we use SetColor instead
							//e:SetKeyValue("renderamt",alpha);  -- Old Method
							var color = e.GetColor();
							e.SetColor( Color( color.R, color.G, color.B, alpha ) );
							e["Material"] = e.GetMaterial();
							if ( e.IsPlayer() || e.IsNPC() )
							{
								e["__SGCloacked"] = true;
								if ( e.IsPlayer() )
								{
									e.SetNetworkedBool( "CloakCloaked", true );
								}
								if ( IsValid( e.GetActiveWeapon() ) )
								{
									var aw = e.GetActiveWeapon()!;
									aw["WeaponRenderMode"] = (double)aw.GetRenderMode();
									if ( aw.GetMaterial() != "models/effects/vol_light001" )
									{
										aw["WeaponMaterial"] = aw.GetMaterial();
									}
									else
									{
										aw["WeaponMaterial"] = "";
									}
									aw.SetRenderMode( RENDERMODE_TRANSALPHA );
									aw.Fire( "alpha", alpha, 0 );
									var wcolor = aw.GetColor();
									aw.SetColor( Color( wcolor.R, wcolor.G, wcolor.B, alpha ) );
									timer.Create( id + "matstart1", 2.0, 1, () => { if ( IsValid( e ) ) e.GetActiveWeapon()!.SetMaterial( "models/effects/vol_light001" ); } );
								}
							}
							timer.Create( id + "matstart2", 2.0, 1, () =>
							{
								if ( IsValid( e ) )
								{
									e.SetMaterial( "models/effects/vol_light001" );
									hook.Call( "StarGate.Cloacking.AfterCloak", e, this ); // GAMEMODE dropped (the shim's hook.Call has no gamemode argument)
								}
							} );
						}
					}
				);
				e["IsCloaked"] = this;
				CloakingEffect( e, 2 );
				nocollide[e] = true;
			}
			else
			{
				var delay = math.Clamp( time - ( Num( e, "CloakStart" ) ?? 0 ), 0, 2 );
				// Make it reset it's alpha
				double? old_alpha = Num( e, "OldAlpha" );
				void reset_cloak( Entity e2, bool second = false )
				{
					if ( IsValid( e2 ) )
					{
						if ( e2.IsPlayer() || e2.IsNPC() ) old_alpha = 255; // Should fix problems with harvesters
						//e:SetKeyValue("renderamt",old_alpha or 255); -- Old Method
						e2.SetRenderMode( (int)( Num( e2, "CloakRenderMode" ) ?? 0 ) );
						var color = e2.GetColor();
						e2.SetColor( Color( color.R, color.G, color.B, old_alpha ?? 255 ) );
						if ( ( e2.IsPlayer() || e2.IsNPC() ) && IsValid( e2.GetActiveWeapon() ) )
						{
							var aw = e2.GetActiveWeapon()!;
							if ( Num( aw, "WeaponRenderMode" ) is { } wrm )
							{
								aw.SetRenderMode( (int)wrm );
							}
							aw.Fire( "alpha", old_alpha, 0 );
							var wcolor = aw.GetColor();
							aw.SetColor( Color( wcolor.R, wcolor.G, wcolor.B, old_alpha ?? 0 ) );
						}
						e2["OldAlpha"] = null;
						if ( second ) hook.Call( "StarGate.Cloacking.AfterUnCloak", e2, this ); // GAMEMODE dropped (the shim's hook.Call has no gamemode argument)
					}
				}
				if ( e.IsPlayer() || e.IsNPC() )
				{
					e["__SGCloacked"] = false;
					if ( e.IsPlayer() )
					{
						e.SetNetworkedBool( "CloakCloaked", false );
					}
					if ( IsValid( e.GetActiveWeapon() ) && e.GetActiveWeapon()!["WeaponMaterial"] is string wm )
					{
						e.GetActiveWeapon()!.SetMaterial( wm );
					}
				}
				e.SetMaterial( e["Material"] as string ?? "" );
				timer.Create( id + "end1", delay - 0.1, 1, () => reset_cloak( e ) ); // The first uncloak (make sure things will be synched with the effect)
				timer.Create( id + "end2", delay + 0.3, 4, () => reset_cloak( e, true ) ); // The last effect - Make really, sure, everything has his correct alpha (For multiplayer to compensate lag)
				if ( Num( e, "CloakCollisionGroup" ) is { } ccg )
				{
					e.SetCollisionGroup( (int)ccg );
					e["CloakCollisionGroup"] = null;
				}
				e["CloakStart"] = null;
				e["IsCloaked"] = null;
				CloakingEffect( e, -2 );
				nocollide.Remove( e );
			}
		}
	}

	/// <summary>The file level part: the hooks, the registration of the server and client classes, run once per world.</summary>
	public static void Register( GmodWorld w )
	{
		w.Register( "cloaking", () => new Cloaking() );
		w.Register( "cloaking#cl", () => new CloakingCl() );
		Wire.Cap.Ships.CloakingEffect.Load( w ); // lua/effects/cloaking.lua

		hook.Add( "PlayerDeath", "StarGate.Cloak.PlayerDeath", a =>
		{
			var ply = (Entity)a[0]!;
			ply["__SGCloacked"] = false;
			ply.SetNetworkedBool( "CloakCloaked", false );
			return null;
		} );

		hook.Add( "PlayerSilentDeath", "StarGate.Cloak.PlayerDeath", a =>
		{
			var ply = (Entity)a[0]!;
			ply["__SGCloacked"] = false;
			ply.SetNetworkedBool( "CloakCloaked", false );
			return null;
		} );

		hook.Add( "PlayerSwitchWeapon", "StarGate.WeaponCloak.Changed", a =>
		{
			var ply = a[0] as Entity; var oldWeapon = a[1] as Entity; var newWeapon = a[2] as Entity;
			if ( ply == null || !IsValid( ply ) || !ply.IsPlayer() || !IsValid( oldWeapon ) || !IsValid( newWeapon ) ) return null;

			if ( ply["__SGCloacked"] is true )
			{
				if ( oldWeapon!["WeaponMaterial"] is string wm )
				{
					oldWeapon.SetMaterial( wm );
				}
				if ( Num( oldWeapon, "WeaponRenderMode" ) is { } wrm )
				{
					oldWeapon.SetRenderMode( (int)wrm );
				}
				oldWeapon.Fire( "alpha", 255, 0 );
				var color = oldWeapon.GetColor();
				oldWeapon.SetColor( Color( color.R, color.G, color.B, 255 ) );

				timer.Simple( 0.05, () =>
				{
					if ( IsValid( newWeapon ) )
					{
						newWeapon!["WeaponRenderMode"] = (double)newWeapon.GetRenderMode();
						newWeapon["WeaponMaterial"] = newWeapon.GetMaterial();
						newWeapon.SetRenderMode( RENDERMODE_TRANSALPHA );
						newWeapon.Fire( "alpha", 0, 0 );
						newWeapon.SetMaterial( "models/effects/vol_light001" );
						var c2 = newWeapon.GetColor();
						newWeapon.SetColor( Color( c2.R, c2.G, c2.B, 0 ) );
					}
				} );
			}
			return null;
		} );

		// the client hook of the file (if CLIENT then ... end)
		CloakingCl.Hooks();
	}
}

/// <summary>lua/entities/cloaking.lua, the <c>if CLIENT then</c> half (aVoN): the refraction sprite and the HUDDrawTargetID hook.</summary>
public sealed class CloakingCl : Entity
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate==nil or StarGate.MaterialCopy==nil) then return end
	public static readonly MaterialRef Material_ = StarGate.MaterialCopy( "CloakMuzzle", "effects/strider_bulge_dudv" );

	double Created;

	//################### Init @aVoN
	public override void Initialize()
	{
		Created = CurTime();
	}

	//################### Init @aVoN
	public override void Draw()
	{
		if ( render.GetDXLevel() >= 90 )
		{
			var size = GetNetworkedInt( "size", 0 ) + 100;
			var parent = GetNWEntity( "parent", this );
			if ( IsValid( parent ) )
			{
				var multiply = math.Clamp( parent!.GetVelocity().Length / 30000, 0, 1 ) * math.Clamp( ( CurTime() - Created ) / 2, 0, 1 );
				Material_.SetFloat( "$refractamount", multiply );
			}
			render.UpdateScreenEffectTexture();
			render.SetMaterial( Material_ );
			render.DrawSprite( GetPos(), size, size, Color( 255, 255, 255, 255 ) );
		}
	}

	/// <summary>The file level hook of the client block: HUDDrawTargetID.</summary>
	internal static void Hooks()
	{
		// Stops making players "recognizeable" if they are cloaked (E.g. by looking at them - Before you e.g. saw "Catdaemon - Health 100" if you lookaed at a cloaked player. Now, you dont see anything if he is cloaked
		hook.Add( "HUDDrawTargetID", "StarGate.Cloak", a =>
		{
			var tr = util.GetPlayerTrace( LocalPlayer() );
			var trace = util.TraceLine( tr );
			if ( !trace.Hit ) return null;
			if ( !trace.HitNonWorld ) return null;

			if ( trace.Entity!.IsPlayer() )
			{
				if ( trace.Entity.GetNWBool( "CloakCloaked", false ) ) return false;
			}
			return null;
		} );
	}
}
