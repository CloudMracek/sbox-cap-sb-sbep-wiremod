using System;
using System.Collections.Generic;
using Wire.Cap.Shield;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Gmod
{
	public partial class Entity
	{
		/// <summary>entity.isHitByDakaraWave: the field the wave sets on what it hit (nil until then).</summary>
		public bool? isHitByDakaraWave;
		/// <summary>entity.Rep_AI_Disassemble: the method of the replicator entities (nil on every other entity). GAP: no replicator class sets it yet.</summary>
		public Action? Rep_AI_Disassemble;
	}
}

namespace Wire.Cap.Dakara
{
	/// <summary>lua/entities/dakara_wave.lua: the Dakara Energy Wave (PyroSpirit, Madman07 recoded for cap), an expanding sphere that dissolves its targets.</summary>
	public class DakaraWave : Entity
	{
		static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

		// ENT.Type = "anim"
		public string PrintName = "Dakara Energy Wave";
		public string Author = "PyroSpirit, Madman07 (recoded for cap)";
		public string Contact = "forums.facepunchstudios.com";

		// ENT.Spawnable = false; ENT.AdminSpawnable = false

		public int RenderGroup = RENDERGROUP_BOTH;
		public bool DoNotDuplicate = true;

		// if CLIENT then language.Add("dakara_wave", SGLanguage.GetMessage("dakara_energy_kill")) end: see Register

		// if SERVER then
		// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end   (see Register)
		// AddCSLuaFile();

		public bool CAP_NotSave = true;

		static List<Entity> Planets = new();

		public List<Entity> immuneEnts = new();
		public double radius = 0;
		public double cycleInterval = 0.1;
		public bool CanPropagate = false;
		public double ExpansionRate = 100;
		public double MaxRadius = 20000;
		public double SafeZoneRadius = 2000;
		public bool IsShieldPiercing = false;
		public Dictionary<string, CSoundPatch> Sounds = new();

		public List<string>? Target;
		public Entity? disintegrator;

		/// <summary>The file level of the Lua (the Planets table) and scripted_ents.Register("dakara_wave"), once per world.</summary>
		public static void Register( GmodWorld w )
		{
			if ( !StarGate.CheckModule( "entweapon" ) ) return;
			Planets = new List<Entity>();
			foreach ( var logicEnt in ents.FindByClass( "logic_case" ) )
			{
				foreach ( var kv in logicEnt.GetKeyValues() )
				{
					if ( kv.Key == "Case01" && kv.Value as string == "planet" )
					{
						Planets.Add( logicEnt );
						break;
					}
				}
			}
			w.Register( "dakara_wave", () => new DakaraWave() );
			language.Add( "dakara_wave", SGLanguage.GetMessage( "dakara_energy_kill" ) );
		}

		public override void Initialize()
		{
			SetModel( "models/zup/shields/1024_shield.mdl" );
			SetColor( Color( 0, 0, 0, 0 ) );
			SetRenderMode( RENDERMODE_TRANSALPHA );
			DrawShadow( false );
			disintegrator = ents.Create( "env_entity_dissolver" );
			disintegrator.SetKeyValue( "magnitude", "1" );
			disintegrator.SetKeyValue( "dissolvetype", "0" );
			disintegrator.SetPos( GetPos() );
			disintegrator.Spawn();
			disintegrator.Activate();
			timer.Create( "WaveExpanding" + EntIndex(), cycleInterval, 0, () =>
			{
				if ( IsValid( this ) ) radius = radius + ExpansionRate;
			} );
			var effectInfo = new EffectData();
			effectInfo.SetEntity( this );
			effectInfo.SetMagnitude( MaxRadius / 1000 );
			util.Effect( "dakara_wave", effectInfo );
		}

		public void Setup( Vec3 centre, List<Entity>? immuneEnts, List<string>? target, bool propagate, double maxradius )
		{
			Target = target;
			SetPos( centre );
			this.immuneEnts = immuneEnts ?? new List<Entity>();
			CanPropagate = propagate;
			MaxRadius = maxradius;
		}

		public bool ExpandWave()
		{
			if ( radius > MaxRadius )
			{
				End();
				return false;
			}

			DisintegrateTargets();
			HitShields();

			return true;
		}

		public void DisintegrateTargets()
		{
			foreach ( var entity in ents.FindInSphere( GetPos(), radius ) )
			{
				var isValidTarget = IsValidTarget( entity ) && entity.GetPhysicsObject()!.IsValid(); // So it doesn't dissolve stuff like info player start.

				if ( isValidTarget )
				{
					var allow = hook.Call( "StarGate.DarakaWave.Disintegrate", entity, this ); // hook.Call(name,nil,...): the shim's hook.Call has no gamemode argument
					if ( allow is false ) continue;
				}

				if ( isValidTarget )
				{
					foreach ( var immuneEnt in immuneEnts )
					{
						if ( entity == immuneEnt )
						{
							isValidTarget = false;
							break;
						}
					}

					// local isProtectedByShield = self.IsShieldPiercin == false && StargateExtras:IsEntityShielded(entity) == true
					// (the Lua misspells the field: self.IsShieldPiercin is nil, nil == false is false, so IsEntityShielded is never reached)
					var isProtectedByShield = false;

					if ( isProtectedByShield == false )
					{
						if ( isValidTarget && IsEntityATarget( entity ) )
						{
							Msg( "dakara_wave: destroying " + entity + "\n" );

							if ( entity.Rep_AI_Disassemble != null )
							{
								entity.Rep_AI_Disassemble();
							}
							else if ( entity.IsPlayer() )
							{
								entity.Kill();
							}
							else
							{
								disintegrator!.SetPos( entity.GetPos() );
								entity.SetName( entity.ToString() );
								disintegrator.Fire( "Dissolve", entity.GetName(), 0 );
							}
						}
						else if ( entity.IsStargate && CanPropagate ) PropagateThroughGate( entity );
					}

					if ( entity.GetClass() != "shield" || IsShieldPiercing == true )
					{
						entity.isHitByDakaraWave = true;

						var waveDuration = ( ( MaxRadius - radius ) / ExpansionRate ) * cycleInterval;

						timer.Simple( waveDuration, () =>
						{
							if ( IsValid( entity ) )
							{
								entity.isHitByDakaraWave = false;
							}
						} );
					}
				}
			}
		}

		public void PropagateThroughGate( Entity gate )
		{
			foreach ( var v in ents.FindByClass( "stargate_*" ) )
			{
				if ( v.IsStargate && v != gate && v.GetClass() != "stargate_supergate" && v.GetClass() != "stargate_orlin" && v.GetClass() != "stargate_universe" && !( v is StargateBase { GateGalaxy: true } ) )
				{
					var wave = (DakaraWave)ents.Create( "dakara_wave" );
					wave.Setup( v.GetPos(), immuneEnts, Target, false, MaxRadius );
					wave.Spawn();
					wave.Activate();
				}
			}
		}

		public void HitShields()
		{
			foreach ( var entity in ents.FindInSphere( GetPos(), radius ) )
			{
				if ( entity.isHitByDakaraWave != true )
				{
					if ( IsShieldPiercing == false && entity.GetClass() == "shield" )
					{
						var shield = (Wire.Cap.Shield.Shield)entity;
						var distanceToEnt = ( entity.GetPos() - GetPos() ).Length;
						var waveRadiusNeededToEncompassShield = distanceToEnt + shield.Size;

						if ( radius >= waveRadiusNeededToEncompassShield )
						{
							var waveDuration = ( MaxRadius / ExpansionRate ) * cycleInterval;

							shield.Parent!.Strength = 0;
							entity.isHitByDakaraWave = true;

							timer.Simple( waveDuration, () =>
							{
								entity.isHitByDakaraWave = false;
							} );
						}
						else
						{
							shield.Parent!.Strength = Math.Ceiling( shield.Parent.Strength / 2 );
						}

						// entity:Hit(self.Entity, entity:NearestPoint(self:GetPos())): dmg, normal and fireFrequency are nil in the Lua (0 / zero vector here, the shield treats nil as those)
						shield.Hit( this, entity.NearestPoint( GetPos() ), 0, Vec3.Zero, 0 );
					}
				}
			}
		}

		public bool IsEntityATarget( Entity entity )
		{
			var entityClass = entity.GetClass();

			foreach ( var targetType in Target! )
			{
				if ( Wire.LuaPattern.Find( entityClass, targetType ) != null ) return true;
			}

			return false;
		}

		public bool IsValidTarget( Entity entity )
		{
			var entDistance = entity.GetPos().Distance( GetPos() );
			var isAtEdgeOfWave = entDistance >= radius - ( ExpansionRate * 2 );
			var isInSafeZone = entDistance <= SafeZoneRadius;
			var hasParent = IsValid( entity.GetParent() );

			return isAtEdgeOfWave == true &&
				isInSafeZone == false &&
				entity.isHitByDakaraWave != true &&
				entity.IsWorld() == false &&
				hasParent == false &&
				IsPlanet( entity ) == false;
		}

		public bool IsPlanet( Entity entity )
		{
			foreach ( var planet in Planets )
			{
				if ( planet.GetPos() == entity.GetPos() )
				{
					return true;
				}
			}

			return false;
		}

		public bool End()
		{
			if ( timer.Exists( "WaveExpanding" + EntIndex() ) ) timer.Destroy( "WaveExpanding" + EntIndex() );

			foreach ( var entity in ents.FindInSphere( GetPos(), radius ) )
			{
				entity.isHitByDakaraWave = false;
			}

			radius = 0;

			if ( Sounds.TryGetValue( "ambient", out var ambient ) )
			{
				ambient.Stop();
			}

			return true;
		}

		public override bool Think()
		{
			NextThink( CurTime() + cycleInterval );

			var isWaveExpanding = ExpandWave();

			if ( isWaveExpanding )
			{
				return true;
			}
			else
			{
				Remove();
				return false;
			}
		}

		public override void OnRemove()
		{
			End();
			if ( IsValid( disintegrator ) ) disintegrator!.Remove();
		}
	}
}
