using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>
/// lua/entities/generator_energy_fusion/shared.lua and init.lua: the Fusion Reactor. cl_init.lua includes shared.lua and adds the language entry
/// ("Fusion Generator").
/// </summary>
public class GeneratorEnergyFusion : BaseRd3Entity
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_rd3_entity"
	// ENT.PrintName = "Fusion Reactor"
	static GeneratorEnergyFusion()
	{
		list.Set( "LSEntOverlayText", "generator_energy_fusion", new Dictionary<string, object?> { ["HasOOO"] = true, ["num"] = 2.0, ["resnames"] = new List<object?> { "water", "heavy water" }, ["genresnames"] = new List<object?> { "energy", "steam", "water" } } );
		util.PrecacheSound( "explode_9" );
		util.PrecacheSound( "ambient/levels/labs/electric_explosion4.wav" );
		util.PrecacheSound( "ambient/levels/labs/electric_explosion3.wav" );
		util.PrecacheSound( "ambient/levels/labs/electric_explosion1.wav" );
		util.PrecacheSound( "ambient/explosions/exp2.wav" );
		util.PrecacheSound( "k_lab.ambient_powergenerators" );
		util.PrecacheSound( "ambient/machines/thumper_startup1.wav" );
		util.PrecacheSound( "coast.siren_citizen" );
		util.PrecacheSound( "common/warning.wav" );
	}
	public GeneratorEnergyFusion() { PrintName = "Fusion Reactor"; }

	// AddCSLuaFile("cl_init.lua")
	// AddCSLuaFile("shared.lua")

	// util.PrecacheSound(...): in the static constructor, as the Lua runs them when the file loads

	// include('shared.lua')
	// Was 2200, increased
	const double Energy_Increment = 5000;
	const double Coolant_Increment = 45; //WATER NOW -- 15 nitrogen produced per 150 energy, so 45 is about 450 energy , 2000 - 450 = 1550 energy left - the requirements to generate the N
	const double HW_Increment = 1;

	public int damaged, critical, hwcount;
	/// <summary>self.time</summary>
	public int time;
	public string? WireDebugName;

	/// <summary>`WireLib` (the global table of the wire addon; the S&amp;box wire is always there).</summary>
	static bool WireLib => WireAddon;

	protected override bool DefinesTurn => true;

	public override void Initialize()
	{
		base.Initialize(); // self.BaseClass.Initialize(self)
		Active = 0;
		damaged = 0;
		critical = 0;
		hwcount = 0;
		time = 0;
		if ( WireLib )
		{
			WireDebugName = PrintName;
			Inputs = Wire_CreateInputs( this, new[] { "On" } );
			Outputs = Wire_CreateOutputs( this, new[] { "On", "Output" } );
			Outputs = Wire_CreateOutputs( this, new[] { "On", "Output" } );
		}
		else
		{
			this["Inputs"] = new List<object?> { new Dictionary<string, object?> { ["Name"] = "On" } };
		}
	}

	public override void TurnOn( Entity? caller = null )
	{
		if ( (Active == 0) )
		{
			Active = 1;
			EmitSound( "k_lab.ambient_powergenerators" );
			EmitSound( "ambient/machines/thumper_startup1.wav" );
			if ( WireLib ) Wire_TriggerOutput( this, "On", 1 );
			SetOOO( 1 );
		}
	}

	public override void TurnOff( Entity? caller = null )
	{
		if ( (Active == 1) )
		{
			Active = 0;
			StopSound( "k_lab.ambient_powergenerators" );
			StopSound( "coast.siren_citizen" );
			if ( WireLib )
			{
				Wire_TriggerOutput( this, "On", 0 );
				Wire_TriggerOutput( this, "Output", 0 );
			}
			SetOOO( 0 );
		}
	}

	public override void TriggerInput( string iname, object? value )
	{
		if ( (iname == "On") )
		{
			SetActive( value is double d ? d : value is int i ? i : null );
		}
	}

	public virtual void Damage()
	{
		if ( (damaged == 0) ) damaged = 1;
	}

	public override void Repair()
	{
		base.Repair(); // self.BaseClass.Repair(self)
		SetColor( new WireColor( 255, 255, 255, 255 ) );
		damaged = 0;
		critical = 0;
		hwcount = 0;
		StopSound( "coast.siren_citizen" );
	}

	public virtual void Destruct()
	{
		StopSound( "coast.siren_citizen" );
		if ( (GetResourceAmount( "energy" ) < 100000) || (GetConVarNumber( "LS_AllowNukeEffect" ) == 0) )
		{
			LSAddon!.Destruct( this );
		}
		else // !!oh shi-
		{
			ConsumeResource( "energy", GetResourceAmount( "energy" ) );
			var effectdata = new EffectData();
			effectdata.SetMagnitude( 1 );

			var Pos = GetPos();

			effectdata.SetOrigin( Pos );
			effectdata.SetScale( 23000 );
			util.Effect( "warpcore_breach", effectdata );
			var players = player.GetAll();
			foreach ( var ply in players )
			{
				ply.EmitSound( "explode_9" );
			}
			EmitSound( "explode_9" );

			var blastradius = 3000;

			foreach ( var ent in constraint.GetAllConstrainedEntities( this ) )
			{
				if ( ent != this )
				{
					if ( ent.GetClass().Contains( "prop" ) )
					{
						var delay = (math.random( 300.0, 700.0 ) / 100);
						ent.SetSolid( SOLID_NONE ); //we don't need to be crunching the phys collisions too
						ent.DrawShadow( false );
						ent.SetKeyValue( "exploderadius", "1" );
						ent.SetKeyValue( "explodedamage", "1" );
						ent.Fire( "break", "", delay );
						ent.Fire( "kill", "", delay + 1 );
						ent.Fire( "enablemotion", "", 0 ); //bye bye fort that took you 4 hours to make
						constraint.RemoveAll( ent );
					}
					else
					{
						if ( (ent.IsValid()) && !(ent.IsPlayer() || (SB.Has( ent, "IsPlanet" ) && T( SB.Call( ent, "IsPlanet" ) )) || (SB.Has( ent, "IsStar" ) && T( SB.Call( ent, "IsStar" ) ))) )
						{
							ent.Remove();
						}
					}
				}
			}
			int movetype;
			foreach ( var found in ents.FindInSphere( Pos, blastradius ) )
			{
				movetype = found.GetMoveType();
				if ( (movetype == 2 || movetype == 3 || movetype == 5 || movetype == 6 || movetype == 8 || movetype == 9) )
				{
					var entpos = found.LocalToWorld( found.OBBCenter() ); //more accurate than getpos
					var vecang = entpos - Pos;
					if ( vecang.Z < 0 ) vecang = vecang with { Z = 0 };
					vecang = SourceMath.Normalized( vecang ); // vecang:Normalize()

					if ( found.IsNPC() ) //ugh, messy
					{
						util.BlastDamage( this, GetPlayer(), found.GetPos(), 256, 512 );
					}
					else if ( found.IsPlayer() )
					{
						found.SetModel( "models/player/charple.mdl" );
						util.BlastDamage( this, GetPlayer(), found.GetPos(), 256, 512 );
					}
					else if ( found.IsValid() )
					{

						var physobj = found.GetPhysicsObject();
						double mass = 1;
						if ( (IsValid( physobj )) )
						{
							mass = physobj!.GetMass();
						}

						if ( (found.GetMoveType() != 6) || !IsValid( physobj ) ) //if it's not a physics object...
						{
							found.SetVelocity( vecang * (170 * mass) ); //push it away
						}
						else if ( found.GetClass().Contains( "ragdoll" ) ) //if it's a ragdoll...
						{
							physobj!.ApplyForceCenter( vecang * (8e4 * mass) ); //push it away anyway :D
						}
						else // if it is a physics object...
						{
							physobj!.ApplyForceOffset( vecang * (8e4 * mass), entpos + new Vec3( math.random( -20, 20 ), math.random( -20, 20 ), math.random( 20, 40 ) ) ); //still push it away
						}

						util.BlastDamage( this, GetPlayer(), Pos - vecang * 64, 384, 1000 ); //splode it
					}
				}
			}

			var shake = ents.Create( "env_shake" );
			shake.SetKeyValue( "amplitude", "16" );
			shake.SetKeyValue( "duration", "6" );
			shake.SetKeyValue( "radius", 1 );
			shake.SetKeyValue( "spawnflags", 5 );
			shake.SetKeyValue( "frequency", "240" );
			shake.SetPos( Pos );
			shake.Spawn();
			shake.Fire( "StartShake", "", 0.6 );
			shake.Fire( "kill", "", 8 );

			//shatter all glass
			foreach ( var v in ents.FindByClass( "func_breakable_surf" ) )
			{
				var dist = (v.GetPos() - Pos).Length;
				v.Fire( "Shatter", "", dist / 19e3 );
			}

			foreach ( var v in ents.FindByClass( "func_breakable" ) )
			{
				var dist = (v.GetPos() - Pos).Length;
				v.Fire( "break", "", dist / 19e3 );
			}
			StopSound( "k_lab.ambient_powergenerators" );
			StopSound( "coast.siren_citizen" );
			StopSound( "common/warning.wav" );
			StopSound( "ambient/levels/labs/electric_explosion3.wav" );
			StopSound( "ambient/levels/labs/electric_explosion4.wav" );
			StopSound( "ambient/levels/labs/electric_explosion1.wav" );
			Remove();
		}
	}

	public override void OnRemove()
	{
		StopSound( "k_lab.ambient_powergenerators" );
		StopSound( "coast.siren_citizen" );
		StopSound( "common/warning.wav" );
		StopSound( "ambient/levels/labs/electric_explosion3.wav" );
		StopSound( "ambient/levels/labs/electric_explosion4.wav" );
		StopSound( "ambient/levels/labs/electric_explosion1.wav" );
		base.OnRemove(); // self.BaseClass.OnRemove(self)
	}

	public virtual void Extract_Energy()
	{
		var inc = Energy_Increment;

		if ( (critical == 1) )
		{
			var ang = GetAngles();
			var pos = (GetPos() + (SourceMath.AngleVectors( ang ).Up * BoundingRadius()));
			var test = math.random( 1, 10 );
			Action<Vec3?, double?>? zapme = null;
			if ( LSAddon != null )
			{
				zapme = LSAddon.ZapMe;
			}
			var right = SourceMath.AngleVectors( ang ).Right; // ang:Right()
			if ( (test <= 2) )
			{
				if ( zapme != null )
				{
					zapme( (pos + (right * 90)), 5 );
					zapme( (pos - (right * 90)), 5 );
				}
				EmitSound( "ambient/levels/labs/electric_explosion3.wav" );
				inc = 0;
			}
			else if ( (test <= 4) )
			{
				if ( zapme != null )
				{
					zapme( (pos + (right * 90)), 3 );
					zapme( (pos - (right * 90)), 3 );
				}
				EmitSound( "ambient/levels/labs/electric_explosion4.wav" );
				inc = math.ceil( inc / 4 );
			}
			else if ( (test <= 6) )
			{
				if ( zapme != null )
				{
					zapme( (pos + (right * 90)), 2 );
					zapme( (pos - (right * 90)), 2 );
				}
				EmitSound( "ambient/levels/labs/electric_explosion1.wav" );
				inc = math.ceil( inc / 2 );
			}
		}

		if ( (GetResourceAmount( "water" ) < math.ceil( Coolant_Increment * GetMultiplier() )) )
		{
			if ( LSAddon != null )
			{
				LSAddon.DamageLS( this, math.Round( 15 - (15 * (GetResourceAmount( "water" ) / math.ceil( Coolant_Increment * GetMultiplier() ))) ) );
			}
			var Smoke = ents.Create( "env_smoketrail" );
			Smoke.SetKeyValue( "opacity", 1 );
			Smoke.SetKeyValue( "spawnrate", 10 );
			Smoke.SetKeyValue( "lifetime", 2 );
			Smoke.SetKeyValue( "startcolor", "180 180 180" );
			Smoke.SetKeyValue( "endcolor", "255 255 255" );
			Smoke.SetKeyValue( "minspeed", 15 );
			Smoke.SetKeyValue( "maxspeed", 30 );
			Smoke.SetKeyValue( "startsize", (BoundingRadius() / 2) );
			Smoke.SetKeyValue( "endsize", BoundingRadius() );
			Smoke.SetKeyValue( "spawnradius", 10 );
			Smoke.SetKeyValue( "emittime", 300 );
			Smoke.SetKeyValue( "firesprite", "sprites/firetrail.spr" );
			Smoke.SetKeyValue( "smokesprite", "sprites/whitepuff.spr" );
			Smoke.SetPos( GetPos() );
			Smoke.SetParent( this );
			Smoke.Spawn();
			Smoke.Activate();
			Smoke.Fire( "kill", "", 1 );

			if ( (critical == 0) )
			{
				if ( time > 3 )
				{
					EmitSound( "common/warning.wav" );
					time = 0;
				}
				else
				{
					time = time + 1;
				}
			}
			else
			{
				if ( time > 1 )
				{
					StopSound( "coast.siren_citizen" );
					EmitSound( "coast.siren_citizen" );
					time = 0;
				}
				else
				{
					time = time + 1;
				}
			}

			//only supply 5-25% of the normal amount
			if ( (inc > 0) ) inc = math.ceil( inc / math.random( 12 - math.ceil( 8 * (GetResourceAmount( "water" ) / math.ceil( Coolant_Increment * GetMultiplier() )) ), 20.0 ) );
		}
		else
		{
			var consumed = ConsumeResource( "water", math.ceil( Coolant_Increment * GetMultiplier() ) );
			SupplyResource( "steam", math.ceil( consumed * 0.92 ) );
			SupplyResource( "water", math.ceil( consumed * 0.08 ) );
		}

		//heavy water check (water adds stability)
		if ( (GetResourceAmount( "heavy water" ) <= 0) )
		{
			if ( (inc > 0) )
			{
				//instability varying the output from 20-80% of normal
				var hwmult = math.random( 20.0, 80.0 ) / 100;
				inc = math.ceil( inc * hwmult );
			}
		}
		else
		{
			hwcount = hwcount + 1;
			if ( (hwcount >= 5) )
			{
				ConsumeResource( "heavy water", math.ceil( HW_Increment * GetMultiplier() ) );
				hwcount = 0;
			}
		}

		//the money shot!
		if ( (inc > 0) )
		{
			inc = math.ceil( inc * GetMultiplier() );
			SupplyResource( "energy", inc );
		}
		if ( WireLib ) Wire_TriggerOutput( this, "Output", inc );

		/*   	     Base: 2000

				w/Critical: 0-1000

				wo/Coolant: 100-500

				wo/Heavy W: 500-2100

					 --- Worst case---

				w/Critical: 0-1000
				wo/Coolant: 50-250
				wo/Heavy W: 2.5-275 */
	}

	public virtual void Leak() //leak cause this is like with storage, make be it could leak radation?
	{
		if ( (GetResourceAmount( "energy" ) >= 100000) )
		{
			if ( (critical == 0) )
			{
				critical = 1;
			}
		}
		else
		{
			if ( (critical == 1) )
			{
				StopSound( "coast.siren_citizen" );
				critical = 0;
			}
		}
		//chance to leak additional heavy water
		if ( (math.random( 1, 10 ) <= 2) )
		{
			ConsumeResource( "heavy water", HW_Increment );
		}
	}

	public override bool Think()
	{
		base.Think(); // self.BaseClass.Think(self)

		if ( (Active == 1) )
		{
			Extract_Energy();
		}

		if ( (damaged == 1) )
		{
			Leak();
		}

		NextThink( CurTime() + 1 );
		return true;
	}

	public override bool HasMethod( string name ) => name is "Damage" or "Repair" or "Destruct" or "Extract_Energy" or "Leak" || base.HasMethod( name );

	public override object? Call( string name, params object?[] args )
	{
		switch ( name )
		{
			case "Damage": Damage(); return null;
			case "Destruct": Destruct(); return null;
			case "Extract_Energy": Extract_Energy(); return null;
			case "Leak": Leak(); return null;
		}
		return base.Call( name, args );
	}
}
