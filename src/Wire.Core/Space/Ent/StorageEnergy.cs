using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>
/// lua/entities/storage_energy/shared.lua and init.lua: the Energy Cell. cl_init.lua only includes shared.lua.
/// </summary>
public class StorageEnergy : BaseRd3Entity
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_rd3_entity"
	// ENT.PrintName = "Energy Cell"
	static StorageEnergy()
	{
		list.Set( "LSEntOverlayText", "storage_energy", new Dictionary<string, object?> { ["num"] = -1.0 } );
	}
	public StorageEnergy() { PrintName = "Energy Cell"; }

	// AddCSLuaFile("cl_init.lua")
	// AddCSLuaFile("shared.lua")
	// include('shared.lua')

	/// <summary>self.energy</summary>
	public double energy;
	public int damaged;
	public bool vent;
	public string? WireDebugName;

	public override void Initialize()
	{
		base.Initialize(); // self.BaseClass.Initialize(self)
		energy = 0;
		damaged = 0;
		vent = false;
		if ( WireAddon )
		{
			WireDebugName = PrintName;
			Inputs = Wire_CreateInputs( this, new[] { "Vent" } );
			Outputs = Wire_CreateOutputs( this, new[] { "Energy", "Max Energy" } );
		}
		else
		{
			this["Inputs"] = new List<object?> { new Dictionary<string, object?> { ["Name"] = "Vent" } };
		}
	}

	public override void TriggerInput( string iname, object? value )
	{
		if ( (iname == "Vent") )
		{
			if ( (!Equals( value, 1.0 ) && !Equals( value, 1 )) )
			{
				vent = false;
			}
			else
			{
				vent = true;
			}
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
	}

	public virtual void Destruct()
	{
		if ( LSAddon != null )
		{
			LSAddon.Destruct( this, true );
		}
	}

	public virtual void Leak()
	{
		var energy = GetResourceAmount( "energy" );
		Action<Vec3?, double?>? zapme = null;
		if ( LSAddon != null ) // `if CAF.GetAddon("Life Support") then` (CAF is not tested here)
		{
			zapme = LSAddon.ZapMe;
		}
		if ( energy > 0 )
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
			if ( (waterlevel > 0) )
			{
				if ( zapme != null )
				{
					zapme( GetPos(), 1 );
				}
				var tmp = ents.FindInSphere( GetPos(), 600 ); //Better check in next version
				foreach ( var ply in tmp )
				{
					if ( (ply.IsPlayer()) )
					{
						if ( (ply.WaterLevel() > 0) )
						{
							if ( zapme != null )
							{
								zapme( ply.GetPos(), 1 );
							}
							ply.TakeDamage( (energy / 100), null );
						}
					}
				}
				ConsumeResource( "energy", energy );
			}
			else
			{
				if ( (math.random( 1, 10 ) < 2) )
				{
					if ( zapme != null )
					{
						zapme( GetPos(), 1 );
					}
					var dec = math.random( 200, 2000 );
					ConsumeResource( "energy", dec );
				}
			}
		}
	}

	public override bool Think()
	{
		base.Think(); // self.BaseClass.Think(self)
		if ( ((damaged == 1 || vent)) )
		{
			Leak();
		}
		if ( WireAddon )
		{
			UpdateWireOutput();
		}
		NextThink( CurTime() + 1 );
		return true;
	}

	public virtual void UpdateWireOutput()
	{
		var energy = GetResourceAmount( "energy" );
		var maxenergy = GetNetworkCapacity( "energy" );
		Wire_TriggerOutput( this, "Energy", energy );
		Wire_TriggerOutput( this, "Max Energy", maxenergy );
	}

	public override bool HasMethod( string name ) => name is "Damage" or "Repair" or "Destruct" or "Leak" or "UpdateWireOutput" || base.HasMethod( name );

	public override object? Call( string name, params object?[] args )
	{
		switch ( name )
		{
			case "Damage": Damage(); return null;
			case "Destruct": Destruct(); return null;
			case "Leak": Leak(); return null;
			case "UpdateWireOutput": UpdateWireOutput(); return null;
		}
		return base.Call( name, args );
	}
}
