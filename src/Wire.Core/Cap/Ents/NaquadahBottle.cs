using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/naquadah_bottle.lua (JDM12989, aVoN, Dr.Mckay, AlexALX): SERVER and CLIENT blocks.</summary>
public class NaquadahBottleEntity : Entity
{
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	// ENT.Type = "anim"; ENT.Base = "base_gmodentity"
	public string PrintName = "Naquadah Bottle";
	public string Author = "JDM12989 and aVoN Edited by Dr.Mckay, AlexALX";
	public string Contact = "";
	public string WireDebugName = "Naquadah Bottle";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	// if SERVER then

	//################# HEADER #################
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("energy")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile();
	//################# SENT CODE ###############

	public double MaxEnergy, MaxStorage, Naquadah;
	public bool enabled, depleted, disabled, resfix;
	public double health;

	//################# Init @JDM12989
	public override void Initialize()
	{
		SetModel( "models/sandeno/naquadah_bottle.mdl" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		MaxEnergy = StarGateCfg.Get( "naquadah_bottle", "capacity", 30000.0 );    //@meeces2911 WHAT is this energy ment to be, it was set to 500!? that it not very much energy ... ? Did you want 500 NE ?
		MaxStorage = StarGateCfg.Get( "naquadah_bottle", "energy_capacity", 10000.0 );
		enabled = false;
		Naquadah = MaxEnergy; //Naquadah energy @Anorr
		AddResource( "energy", MaxStorage ); // Maximum energy to store in a Naquadah Bottle is 800 units
		SupplyResource( "energy", MaxStorage );
		CreateWireOutputs( "Active", "Naquadah %", "Naquadah Energy" );
		CreateWireInputs( "Disable" );
		health = 50;

		var phys = GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.Wake();
			phys.SetMass( 5 );
		}
	}

	//################# Spawn the SENT @JDM12989
	public static Entity? SpawnFunction( Entity p, TraceRes t )
	{
		if ( !t.Hit ) return null;
		var e = ents.Create( "naquadah_bottle" );
		e.SetPos( t.HitPos + new Vec3( 0, 0, 10 ) );
		e.Spawn();
		return e;
	}

	//################# Adds the annoying overlay speechbubble to this SENT @JDM12989
	public void ShowOutput( double v, bool force = false )
	{
		var add = "(Off)";
		if ( enabled ) add = "(Active)";
		SetOverlayText( "Naquadah Bottle " + add + "\n" + Lua.Num( v ) + "%" );
	}

	//################# Think @JDM12989
	public override bool Think()
	{
		// ok this code is buggy, maybe will fix later @AlexALX
		/*if (not self.enabled and self.Naquadah<=0 and energy>0) then
			if(not self.resfix) then
				if (energy<self.MaxEnergy) then
					self:ConsumeResource("energy",energy);
					self.Naquadah = energy;
				else
					self:ConsumeResource("energy",self.MaxEnergy);   -- This is to remove the excess energy stored in an energy cell, if ZPM is disabled.
					self.Naquadah = self.MaxEnergy;  -- This is adding the removed energy back into the ZPM
				end
				self.depleted = false;
			end
			self.resfix = true;
		end */
		if ( depleted || !StarGate.HasResourceDistribution ) { NextThink( CurTime() + 0.5 ); return true; }
		var energy = GetResource( "energy" );
		var NE = Naquadah;
		var my_capacity = GetUnitCapacity( "energy" );
		var nw_capacity = GetNetworkCapacity( "energy" );
		var percent = ( NE / MaxEnergy ) * 100;
		if ( !disabled )
		{
			resfix = false;
			if ( StarGate.WireRD.Connected( this ) ) // We are connected to a network - Enable Naquadah
			{
				if ( !enabled )
				{
					SetMaterial( "models/sandeno/liquid.vmt" );
					enabled = true;
				}
			}
			else
			{
				if ( enabled )
				{
					SetMaterial( "" );
					enabled = false;
				}
			}
		}
		else
		{
			enabled = false;
		}
		// No Naquadah Energy available anymore - We are depleted!
		if ( NE <= 0 )
		{
			AddResource( "energy", 0 );
			timer.Simple( 0.1, () => { if ( IsValid( this ) ) SetMaterial( "models/sandeno/base.vmt" ); } );
			depleted = true;
			enabled = false;
			SetOverlayText( "Naquada Bottle\nDepleted" );
		}
		// Energy conversion when availeble storage @Anorr,aVoN
		if ( enabled && !disabled && energy < nw_capacity )
		{
			var rate = ( my_capacity + nw_capacity ) / 2; // Two passes until it filled the full network
			rate = math.Clamp( rate, 0, NE );
			rate = math.Clamp( rate, 0, nw_capacity - energy );
			SupplyResource( "energy", rate );
			Naquadah = Naquadah - rate;
		}
		if ( depleted )
		{
			//Dev_Unlink_All(self.Entity);
			SetWire( "Active", -1 );
			SetWire( "Naquadah Energy", 0 );
			SetWire( "Naquadah %", 0 );
		}
		else
		{
			ShowOutput( percent );
			SetWire( "Active", enabled );
			SetWire( "Naquadah Energy", (double)Math.Floor( NE ) );
			SetWire( "Naquadah %", percent );
		}
		NextThink( CurTime() + 0.5 );
		return true;
	}

	//Using aVoN's Wire class thingy ??
	public override void TriggerInput( string name, object? value )
	{
		if ( name == "Disable" )
		{
			if ( Convert.ToDouble( value ) == 1 )
			{
				SetWire( "Disabled", 1 );
				disabled = true;
			}
			else
			{
				SetWire( "Disabled", 0 );
				disabled = false;
			}
		}
	}

	public override void OnTakeDamage( Wire.Gmod.DamageInfo dmg )
	{
		health = health - dmg.GetDamage();

		if ( health < 1 )
		{
			Boom();
		}
	}

	public void Boom()
	{
		var fx = new EffectData();
		fx.SetOrigin( GetPos() );
		util.Effect( "Explosion", fx );
		Remove();
	}

	public override void Use( Entity? ply )
	{
		if ( ply!.IsPlayer() )
		{
			if ( Naquadah > 0 )
			{
				ply.GiveAmmo( 50, "CombineCannon" );
				ply.EmitSound( "items/ammo_pickup.wav", 100, 100 );
			}
			Remove();
		}
	}

	// end

	// if CLIENT then
	// ENT.RenderGroup = RENDERGROUP_BOTH; -- This FUCKING THING avoids the clipping bug I have had for ages since stargate BETA 1.0. DAMN!
	public const int RenderGroup = RENDERGROUP_BOTH;
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then language.Add("naquadah_bottle",SGLanguage.GetMessage("stool_naq_bottle")); end
	// end

	public static void Register( GmodWorld w ) => w.Register( "naquadah_bottle", () => new NaquadahBottleEntity(), NaquadahBottleEntity.SpawnFunction );
}
