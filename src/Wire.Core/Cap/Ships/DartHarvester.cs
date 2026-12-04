using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ships;

/// <summary>
/// lua/entities/dart_harvester.lua (Wraith Harvester, Catdaemon / aVoN): the SERVER block. ENT.Base = "base_gmodentity", ENT.Type = "anim",
/// ENT.CAP_NotSave = true; not spawnable, the dart creates it.
/// </summary>
public class DartHarvester : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// ENT.WireDebugName = "Wraith Harvester"; ENT.PrintName = "Wraith Harvester"; ENT.Spawnable = false; ENT.AdminSpawnable = false
	public bool CAP_NotSave = true;

	/// <summary>The restore table of a sucked up entity: { MoveType, Solid, Color, Bones, RenderMode, Weapons, ActiveWeapon }.</summary>
	public sealed class Restore
	{
		public int MoveType, Solid, RenderMode;
		public WireColor Color;
		public List<HarvesterBone> Bones = new();
		public List<string>? Weapons;
		public string? ActiveWeapon;
	}
	/// <summary>{ Entity = physobj, Position = local position }.</summary>
	public sealed class HarvesterBone { public PhysObj Entity = null!; public Vec3 Position; }

	//################# Gets the beam normal @aVoN
	public Vec3 GetBeamNormal()
	{
		if ( GetNetworkedBool( "always_down", false ) )
		{
			return Vector( 0, 0, -1000 );
		}
		return GetUp() * 1000;
	}

	//################# Header
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("ship")) then return end   (GAP: the module is always there)
	// AddCSLuaFile();
	// Defines
	public static class SoundsT
	{
		public static readonly string SuckLoop = Sound( "tech/wraith_cullbeam.wav" );
		public static readonly string Spit = Sound( "ambient/levels/labs/electric_explosion4.wav" );
		public static readonly string Suck = Sound( "ambient/levels/labs/electric_explosion1.wav" );
		public static readonly string[] Shutdown = { Sound( "ambient/levels/labs/electric_explosion2.wav" ), Sound( "vehicles/apc/apc_shutdown.wav" ) };
	}
	//################# SENT CODE

	public CSoundPatch Sound_ = null!; // self.Sound
	public double MaxEnts;
	public bool AllowConstrained, AllowPlayers, AllowFrozen;
	public double ConsumeEnergy;
	public Dictionary<string, bool> Disallowed = new();
	public Dictionary<Entity, Restore> Ents = new();

	//################# Init @Catdaemon
	public override void Initialize()
	{
		Sound_ = CreateSound( this, SoundsT.SuckLoop )!;
		//self.Entity:SetModel("models/props_c17/pottery03a.mdl"); -- Done by the STOOL now @aVoN
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetNetworkedBool( "on", false );
		// Use the StarGate Pack's config @aVoN
		MaxEnts = StarGateCfg.Get( "harvester", "max_ents", 5.0 );
		AllowConstrained = StarGateCfg.Get( "harvester", "allow_constrained", false );
		AllowPlayers = StarGateCfg.Get( "harvester", "allow_players", true );
		AllowFrozen = StarGateCfg.Get( "harvester", "allow_frozen", false );
		ConsumeEnergy = StarGateCfg.Get( "harvester", "energy", 100.0 );
		Disallowed = new();
		foreach ( var v in StarGateCfg.TrimExplode( StarGateCfg.Get( "harvester", "disallowed_entities", "" ), "," ) )
		{
			Disallowed[v] = true;
		}
		Ents = new();
		var phys = GetPhysicsObject();
		if ( IsValid( phys ) )
		{
			phys!.Wake();
		}
	}

	//################# OnRemove @Catdaemon
	public override void OnRemove()
	{
		Sound_.Stop();
		Spit( true );
	}

	//################# Turns on or off @aVoN
	public void TurnOn( bool b )
	{
		var state = GetNetworkedBool( "on" );
		if ( b && !state )
		{
			SetNetworkedBool( "on", true );
			Sound_.Play();
			Sound_.SetSoundLevel( 85 );
			NextThink( CurTime() );
		}
		else if ( state )
		{
			SetNWBool( "on", false );
			Sound_.FadeOut( 1 );
		}
	}

	//################# Spit, it out! @Catdaemon,aVoN
	public void Spit( bool override_ = false )
	{
		var pos = GetPos();
		//local trace = util.QuickTrace(pos,self:GetBeamNormal(),self.Entity);
		var trace = StarGate.Trace.New( pos, GetBeamNormal(), this );
		foreach ( var (k, v) in Ents.ToList() )
		{
			if ( IsValid( k ) )
			{
				// Respawn effect
				var fx = new EffectData();
				fx.SetStart( pos );
				fx.SetOrigin( trace.HitPos );
				fx.SetEntity( k );
				fx.SetScale( 0 ); // 0 means "spit out";
				util.Effect( "wraithbeam", fx );
				EmitSound( SoundsT.Spit, 90, 130 );
				// Special settings for a player
				if ( k.IsPlayer() )
				{
					k.SetParent( null );
					k["DisableSpawning"] = null; // Allow him again to spawn things
					k["DisableSuicide"] = null; // Allow him to commit suicide again
					k["DisableNoclip"] = null;
					k.UnSpectate();
					k.DrawViewModel( true );
					k.DrawWorldModel( true );
					k.Spawn();
					// Just to be 100% sure!
					k.SetColor( new WireColor( 255, 255, 255, 255 ) );
					timer.Simple( 0, () =>
					{
						if ( k != null && IsValid( k ) )
						{
							k.SetColor( new WireColor( 255, 255, 255, 255 ) ); // Make sure!
						}
					} );
					// FIXME: Does sometimes not work. Timer is NO SOLUTION as the fucking timer lags players
					foreach ( var w in v.Weapons! )
					{
						if ( !k.HasWeapon( w ) )
						{
							k.Give( w );
						}
					}
					// This is a workaround for my own scripts. Using SelectWeapon two times (or just frequently) results into a spawnlag
					if ( v.ActiveWeapon != null )
					{
						k["DefaultWeapon"] = v.ActiveWeapon;
						timer.Simple( 0, () =>
						{
							// We found out, WeaponManager is either in the wrong addon-load-order or not installed. So select it this way!
							if ( IsValid( k ) && k["DefaultWeapon"] is string dw )
							{
								k.SelectWeapon( dw );
								k["DefaultWeapon"] = null;
							}
						} );
					}
				}
				// General settings
				k.SetMoveType( v.MoveType );
				k.SetSolid( v.Solid );
				k.SetParent( null ); // Again!
				k.SetPos( trace.HitPos - trace.HitNormal * k.OBBMins().Z );
				k.SetAngles( new Ang( 0, 0, 0 ) );
				//Failsafe
				timer.Simple( 0.5, () =>
				{
					if ( k != null && IsValid( k ) )
					{
						k.SetColor( v.Color );
						k.SetRenderMode( v.RenderMode );
					}
				} );
				// Fix up the bones
				// Now, let's change the bone's positions!
				foreach ( var bone in v.Bones )
				{
					if ( IsValid( bone.Entity ) )
					{
						bone.Entity.SetPos( k.LocalToWorld( bone.Position ) );
					}
				}
				// Wake the entity up
				if ( v.MoveType == MOVETYPE_VPHYSICS )
				{
					var phys = k.GetPhysicsObject();
					if ( IsValid( phys ) )
					{
						phys!.EnableMotion( true );
						phys.Wake();
					}
				}
				Ents.Remove( k );
				k["LastWraith"] = CurTime(); // Necessary to avoid ugly conflicts
				if ( !override_ ) break;
			}
			else
			{
				Ents.Remove( k );
			}
		}
	}

	//################# Init @Catdaemon,aVoN
	public bool Allowed( Entity e )
	{
		if ( !IsValid( e.GetPhysicsObject() ) ) return false; // fix
		if ( !( Ents.ContainsKey( e ) || Disallowed.ContainsKey( e.GetClass() ) || e.IsStargate || e.IsDHD || e.IsRings || e.IsPlayer() && e.HasGodMode() || e == game.GetWorld() || e.GetModel().Contains( '*' ) ) ) // "*" in modelname is always a brush/map entity
		{
			var allow = hook.Call( "StarGate.Harvester.Ent", null, e, this );
			if ( allow is false ) return false;
			return true;
		}
		return false;
	}

	//################# Get's an entities bone's for suckup (taken from my teleportation module) @aVoN
	public List<HarvesterBone> GetBones( Entity e )
	{
		// And as well, get the bones of an object
		var bones = new List<HarvesterBone>();
		if ( e.IsVehicle() || e.GetClass() == "prop_ragdoll" )
		{
			for ( var i = 0; i <= e.GetPhysicsObjectCount() - 1; i++ )
			{
				var bone = e.GetPhysicsObjectNum( i );
				if ( IsValid( bone ) )
				{
					bones.Add( new HarvesterBone
					{
						Entity = bone!,
						Position = e.WorldToLocal( bone!.GetPos() ),
						//Velocity=e:WorldToLocal(pos+bone:GetVelocity()), -- Not required
					} );
				}
			}
		}
		return bones;
	}

	//################# Think @Catdaemon,aVoN
	public override bool Think()
	{
		if ( GetNWBool( "on" ) && Ents.Count < MaxEnts )
		{
			var pos = GetPos();
			//local trace = util.QuickTrace(pos,self:GetBeamNormal(),self.Entity);
			var trace = StarGate.Trace.New( pos, GetBeamNormal(), this );
			if ( IsValid( trace.Entity ) && trace.Entity!.GetClass() == "shield" )
			{
				trace.Entity.Hit( this, trace.HitPos, 0, Vec3.Zero, 0 ); // Lua: Hit(self.Entity,trace.HitPos,0): normal and frequency are nil
			}
			var time = CurTime();
			foreach ( var v in ents.FindInSphere( trace.HitPos, 100 ) )
			{
				if ( IsValid( GetParent() ) && v == GetParent() ) continue; // Prevent fucking crash! @ AlexALX
				if ( Ents.Count >= MaxEnts ) return false;
				if ( v != this && ( pos - trace.HitPos ).Length > 110 && Allowed( v ) && ( v["LastWraith"] as double? ?? 0 ) + 0.7 < time )
				{
					if ( !( v.IsConstrained() && !AllowConstrained ) && !IsValid( v.GetParent() ) )
					{
						var phys = v.GetPhysicsObject();
						if ( ( IsValid( phys ) && ( AllowFrozen || phys!.IsMoveable() ) ) || ( v.IsPlayer() && AllowPlayers ) )
						{
							var fx = new EffectData();
							fx.SetStart( v.GetPos() );
							fx.SetEntity( v );
							fx.SetOrigin( pos );
							fx.SetScale( 1 ); // 1 means "suck in"
							util.Effect( "wraithbeam", fx );
							//self.Entity:EmitSound(self.Sounds.Suck,90,100);
							// Store restore informations
							var restore = new Restore
							{
								MoveType = v.GetMoveType(),
								Solid = v.GetSolid(),
								Color = v.GetColor(),
								Bones = GetBones( v ),
								RenderMode = v.GetRenderMode(),
							};
							// Attach the Entity to the harvester
							v.SetRenderMode( RENDERMODE_TRANSALPHA );
							v.SetColor( new WireColor( 0, 0, 0, 0 ) );
							v.SetSolid( SOLID_NONE );
							v.SetMoveType( MOVETYPE_NONE );
							v.SetPos( pos );
							v.SetParent( this );
							// Now, let's change the bone's positions!
							foreach ( var bone in restore.Bones )
							{
								bone.Entity.SetPos( v.LocalToWorld( bone.Position ) );
							}
							// Make players spectate the harvester
							if ( v.IsPlayer() )
							{
								v["DisableSpawning"] = true; // Can't spawn props
								v["DisableSuicide"] = true; // Can't suicide
								v["DisableNoclip"] = true; // Disallows him to move or change his movetypez
								v.Spectate( OBS_MODE_CHASE );
								v.SpectateEntity( this );
								v.DrawViewModel( false );
								v.DrawWorldModel( false );
								restore.Weapons = new();
								foreach ( var w in v.GetWeapons() )
								{
									restore.Weapons.Add( w.GetClass() );
								}
								var w2 = v.GetActiveWeapon();
								if ( w2 != null && IsValid( w2 ) )
								{
									restore.ActiveWeapon = w2.GetClass();
								}
								v.StripWeapons();
							}
							Ents[v] = restore;
							// We will just add ONE entity every 0.2 seconds (better, trust me)
							NextThink( CurTime() + 0.2 );
							return true;
						}
					}
				}
			}
			NextThink( CurTime() + 0.2 );
			return true;
		}
		else
		{
			NextThink( CurTime() + 1 );
			return true;
		}
	}

	public static void Register( GmodWorld w )
	{
		w.Register( "dart_harvester", () => new DartHarvester() );
		w.Register( "dart_harvester#cl", () => new DartHarvesterCl() );
	}
}
