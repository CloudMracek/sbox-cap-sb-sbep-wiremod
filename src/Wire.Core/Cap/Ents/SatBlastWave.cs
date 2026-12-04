using System;
using System.Collections.Generic;
using Wire.Cap.Shield;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>
/// lua/entities/sat_blast_wave.lua (Satellite Blast Wave, Copyright (C) 2010 Madman07, GPL v3): the expanding wave of the Ori satellite's shot.
/// The shared functions (GetEntRadius, GetEntPos) are in both <see cref="SatBlastWave"/> and <see cref="SatBlastWaveCl"/>, as the Lua file runs on both sides.
/// </summary>
public class SatBlastWave : Entity
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public override string? Type => "anim";
	public string Base = "base_anim";
	public int RenderGroup = RENDERGROUP_BOTH; // GAP: RenderGroup not modelled
	public bool DoNotDuplicate = true;

	public double GetEntRadius()
	{
		return GetNetworkedInt( "blast_radius", 5 );
	}

	public Vec3 GetEntPos()
	{
		return GetPos();
	}

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end
	// AddCSLuaFile()

	// ENT.CAP_NotSave = true
	public SatBlastWave() { this["CAP_NotSave"] = true; }

	public static readonly string SoundShoot = "weapons/ag3_explosion_wave_effect.wav"; // ENT.Sounds.Shoot = Sound(...)

	public double Radius;
	public Vec3 SplodePos;
	public List<Entity> Entities = new();

	public override void Initialize()
	{
		SetCollisionGroup( COLLISION_GROUP_NONE );
		SetRenderMode( RENDERMODE_NONE );
		SetMoveType( MOVETYPE_NONE );
		SetSolid( SOLID_NONE );
		DrawShadow( false );

		Radius = 5;
		SplodePos = GetPos() + new Vec3( 0, 0, 4 );
		timer.Simple( 8, () => { if ( IsValid( this ) ) Remove(); } );

		EmitSound( SoundShoot, 100, math.random( 98, 102 ) );

		SetNetworkedInt( "blast_radius", 0 );
		Entities = new List<Entity>();

		var shake = ents.Create( "env_shake" );
		shake.SetKeyValue( "amplitude", "16" );
		shake.SetKeyValue( "duration", 8 );
		shake.SetKeyValue( "radius", 15000 );
		shake.SetKeyValue( "frequency", 230 );
		shake.SetPos( GetPos() );
		shake.Spawn();
		shake.Fire( "StartShake", "", 0.6 );
		shake.Fire( "kill", "", 8 );

		//shatter glass
		foreach ( var v in ents.FindByClass( "func_breakable*" ) )
		{
			var dist = ( v.GetPos() - SplodePos ).Length;
			if ( dist < 7 * 2300 )
			{
				v.Fire( "Shatter", "", dist / 17e3 );
			}
		}

		// General big damage thing.
		//util.BlastDamage(self.Entity, self.Entity, self.SplodePos, 2300, 4100)
		// this creating bugs that kill player in shield, we still have damage in think function so...
	}

	public override bool Think()
	{
		Radius = Radius + 100;
		SetNetworkedInt( "blast_radius", (int)Radius );

		foreach ( var v in ents.FindInSphere( GetPos(), Radius ) )
		{
			if ( IsValid( v ) )
			{
				var allow = hook.Call( "StarGate.SatBlast.DamageEnt", null, v );
				if ( allow is false ) continue;

				var zrange = v.GetPos().Z - GetPos().Z;
				if ( zrange < 500 && zrange > -500 )
				{
					var cls = v.GetClass();

					if ( cls.Contains( "prop" ) ) // string.find(class,"prop") ~= nil
					{
						v.Fire( "enablemotion", "", 0 );
						constraint.RemoveAll( v );
					}

					var phys = v.GetPhysicsObject();
					if ( IsValid( phys ) )
					{
						var pos = v.LocalToWorld( v.OBBCenter() );
						var dir = SourceMath.Normalized( pos - GetPos() ); // :GetNormal()
						phys.ApplyForceCenter( dir * 40000 * phys.GetMass() );
					}

					if ( !Entities.Contains( v ) )
					{
						Entities.Add( v );

						if ( v.IsNPC() )
						{
							v.Fire( "kill", "", 0.1 );
						}
						else if ( v.IsPlayer() )
						{
							if ( v.Alive() && !v.HasGodMode() )
							{
								v.SetModel( "models/player/charple.mdl" );
								v.Kill();
							}
						}
						else if ( cls == "npc_strider" )
						{
							v.Fire( "break", "", 0.3 );
						}
						else if ( cls == "shield" || cls == "ship_shield" || cls == "shaped_shield" )
						{
							var sp = ShieldParentOf( v );
							sp!.Strength = sp.Strength - 100;
						}

						foreach ( var c in ents.FindByClass( "func_breakable*" ) )
						{
							var dist = ( c.GetPos() - GetPos() ).Length;
							var range = dist - Radius;
							if ( range < 200 && range > -200 )
							{
								v.Fire( "Shatter", "", range / 17e3 );
							}
						}
					}
				}
			}
		}

		DamageShields();

		NextThink( CurTime() + 0.1 );
		return true;
	}

	/// <summary>v.Parent of the shield classes (the Lua reads the field of whichever of the three it has).</summary>
	static ShieldParent? ShieldParentOf( Entity v ) => v switch
	{
		Wire.Cap.Shield.Shield s => s.Parent,
		ShipShield s => s.Parent,
		ShieldCoreBuble s => s.Parent,
		_ => null,
	};

	public void DamageShields()
	{
		foreach ( var v in StarGate.FindEntInsideSphere( SplodePos, Radius, "shield" ) )
		{
			var dmgmul = 1 / Math.Pow( SplodePos.Distance( v.GetPos() ) * 50 / 100, 2 );
			// v:Hit(self.Entity, self.SplodePos, dmg): the normal and fireFrequency are nil in the Lua (the zero vector and 0 here, as the shield reads nil)
			( (Wire.Cap.Shield.Shield)v ).Hit( this, SplodePos, 1e7 * ( 20 - Radius / 100 ) * dmgmul, Vec3.Zero, 0 );
		}
	}

	// end

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "sat_blast_wave", () => new SatBlastWave() );
		w.Register( "sat_blast_wave#cl", () => new SatBlastWaveCl() );
	}
}

/// <summary>lua/entities/sat_blast_wave.lua, the <c>if CLIENT then</c> block.</summary>
public class SatBlastWaveCl : Entity
{
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then language.Add("sat_blast_wave",SGLanguage.GetMessage("sat_blask_wave")); end

	public double GetEntRadius()
	{
		return GetNetworkedInt( "blast_radius", 5 );
	}

	public Vec3 GetEntPos()
	{
		return GetPos();
	}

	public double Relative;
	public Vec3 StartPos;
	public Wire.Gmod.ParticleEmitter? Emitter;

	public override void Initialize()
	{
		Relative = 0;
		StartPos = GetEntPos();
		Emitter = Wire.Gmod.Gmod.ParticleEmitter( StartPos );
	}

	public override void Draw()
	{
	}

	public override bool Think()
	{
		Relative = GetEntRadius() / 1000;

		if ( Relative > 15 ) return true;

		if ( Relative < 6 )
		{
			var num = (int)( Relative * 25 );
			var ang = new Ang( 90, 0, 0 );
			var fw = SourceMath.AngleVectors( ang ).Up;
			var ri = SourceMath.AngleVectors( ang ).Right;
			var spawn = new Vec3[num + 1];

			for ( var i = 1; i <= num; i++ )
			{
				var Ang = i * Math.PI * 2 / num;
				spawn[i] = StartPos + Relative * 1000 * ( Math.Sin( Ang ) * ri + Math.Cos( Ang ) * fw );
			}

			for ( var i = 1; i <= num; i++ )
			{
				var part = Emitter!.Add( "sprites/gmdm_pickups/light", spawn[i] );
				part.SetVelocity( new Vec3( 0, 0, 0 ) );
				part.SetDieTime( 0.5 );
				part.SetStartAlpha( 255 );
				part.SetEndAlpha( 0 );
				part.SetStartSize( math.random( 600, 680 ) );
				part.SetEndSize( math.random( 520, 600 ) );
				part.SetRoll( math.Rand( 20, 80 ) );
				part.SetRollDelta( math.random( -1, 1 ) );
				part.SetColor( 255, math.random( 100, 200 ), math.random( 50, 100 ) );

				var part2 = Emitter.Add( "sprites/gmdm_pickups/light", StartPos );
				part2.SetVelocity( new Vec3( 0, 0, 0 ) );
				part2.SetDieTime( 0.5 );
				part2.SetStartAlpha( 255 );
				part2.SetEndAlpha( 0 );
				part2.SetStartSize( math.random( 600, 680 ) );
				part2.SetEndSize( math.random( 520, 600 ) );
				part2.SetRoll( math.Rand( 20, 80 ) );
				part2.SetRollDelta( math.random( -1, 1 ) );
				part2.SetColor( 255, math.random( 100, 200 ), math.random( 50, 100 ) );
			}
		}
		return true;
	}
}
