using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>
/// lua/entities/generator_ramscoop/shared.lua and init.lua: the Ram Scoop. cl_init.lua only includes shared.lua.
/// </summary>
public class GeneratorRamscoop : BaseRd3Entity
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_rd3_entity"
	// ENT.PrintName = "Ram Scoop"
	static GeneratorRamscoop()
	{
		list.Set( "LSEntOverlayText", "generator_ramscoop", new Dictionary<string, object?> { ["HasOOO"] = true } );
	}
	public GeneratorRamscoop() { PrintName = "Ram Scoop"; }

	// AddCSLuaFile("cl_init.lua")
	// AddCSLuaFile("shared.lua")

	// include('shared.lua')

	public int damaged, sequence, thinkcount;
	public double NscoopSpeed;
	public string? WireDebugName;

	protected override bool DefinesTurn => true;

	public override void Initialize()
	{
		base.Initialize(); // self.BaseClass.Initialize(self)
		Active = 0;
		damaged = 0;
		sequence = -1;
		thinkcount = 0;
		NscoopSpeed = 0;
		if ( WireAddon )
		{
			WireDebugName = PrintName;
			Outputs = Wire_CreateOutputs( this, new[] { "Out" } );
		}
		custom["resource"] = "hydrogen"; // self.caf.custom.resource
	}

	public override void TurnOn( Entity? caller = null )
	{
		if ( (Active == 0) )
		{
			Active = 1;
			SetOOO( 1 );
		}
	}

	public override void TurnOff( Entity? caller = null )
	{
		if ( (Active == 1) )
		{
			Active = 0;
			SetOOO( 0 );
			if ( WireAddon ) Wire_TriggerOutput( this, "Out", 0 );
		}
	}

	public override void SetActive( double? value, Entity? caller = null ) //disable use, lol
	{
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
	}

	public virtual void Destruct()
	{
		if ( LSAddon != null )
		{
			LSAddon.Destruct( this, true );
		}
	}

	public virtual void Extract_Energy()
	{
		double inc = 0;
		if ( (damaged == 0) )
		{
			if ( NscoopSpeed > 1 )
			{
				inc = math.Round( math.Clamp( NscoopSpeed * 0.1, 1, 200 ) );
			}
			else
			{
				inc = 1;
			}
			SupplyResource( (string?)custom["resource"], inc );
		}
		if ( WireAddon ) Wire_TriggerOutput( this, "Out", inc );
	}

	public virtual void GenEnergy()
	{
		double waterlevel = 0;
		if ( true ) // if CAF then
		{
			waterlevel = this.WaterLevel2();
		}
		else
		{
			waterlevel = WaterLevel();
		}
		if ( (waterlevel > 1) )
		{
			TurnOff();
			Destruct();
		}
		else
		{
			Extract_Energy();
		}
	}

	public override bool Think()
	{
		base.Think(); // self.BaseClass.Think(self)
		thinkcount = thinkcount + 1;
		if ( thinkcount == 10 )
		{
			var SBa = GetAddon( "Spacebuild" ) as SB;
			if ( SBa != null && SBa.GetStatus() )
			{
				if ( T( this["environment"] ) )
				{
					var planet = SB.Call( this["environment"], "IsOnPlanet" );
					if ( !(T( planet )) )
					{
						TurnOn();
					}
					else
					{
						TurnOff();
					}
				}
			}
			else
			{
				TurnOff();
			}
			if ( (Active == 1) )
			{
				GenEnergy();
			}
			thinkcount = 0;
		}
		if ( IsValid( GetParent() ) ) //Determines whether to get local velocity from the Gyropod, or the entity it is parented to, if it exists
		{
			var par = GetParent()!;
			var parpos = par.GetPos();
			var parvel = par.GetVelocity();
			var speed = par.WorldToLocal( parpos + parvel ).Length;
			var phys = par.GetPhysicsObject()!;
			var angvel = phys.GetAngleVelocity();
			var angspeed = angvel.Length;
			if ( angspeed > speed )
			{
				NscoopSpeed = angspeed;
			}
			else
			{
				NscoopSpeed = speed;
			}
		}
		else
		{
			var ent = this;
			var entpos = ent.GetPos();
			var entvel = ent.GetVelocity();
			var speed = ent.WorldToLocal( entpos + entvel ).Length;
			var phys = ent.GetPhysicsObject()!;
			var angvel = phys.GetAngleVelocity();
			var angspeed = angvel.Length;
			if ( angspeed > speed )
			{
				NscoopSpeed = angspeed;
			}
			else
			{
				NscoopSpeed = speed;
			}
		}
		NextThink( CurTime() + 0.1 );
		return true;
	}

	public override bool HasMethod( string name ) => name is "Damage" or "Repair" or "Destruct" or "Extract_Energy" or "GenEnergy" || base.HasMethod( name );

	public override object? Call( string name, params object?[] args )
	{
		switch ( name )
		{
			case "Damage": Damage(); return null;
			case "Destruct": Destruct(); return null;
			case "Extract_Energy": Extract_Energy(); return null;
			case "GenEnergy": GenEnergy(); return null;
		}
		return base.Call( name, args );
	}
}
