using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>
/// lua/entities/storage_gas/shared.lua and init.lua: the Gas Tank. cl_init.lua only includes shared.lua.
/// </summary>
public class StorageGas : BaseRd3Entity
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_rd3_entity"
	// ENT.PrintName = "Gas Tank"
	static StorageGas()
	{
		list.Set( "LSEntOverlayText", "storage_gas", new Dictionary<string, object?> { ["num"] = -1.0 } );
	}
	public StorageGas() { PrintName = "Gas Tank"; }

	// AddCSLuaFile("cl_init.lua")
	// AddCSLuaFile("shared.lua")
	// include('shared.lua')

	public int damaged;
	public bool vent;
	public string? WireDebugName;

	public override void Initialize()
	{
		base.Initialize(); // self.BaseClass.Initialize(self)
		damaged = 0;
		vent = false;
		if ( WireAddon )
		{
			WireDebugName = PrintName;
			Inputs = Wire_CreateInputs( this, new[] { "Vent" } );
			Outputs = Wire_CreateOutputs( this, new[] { "Storage", "Max Storage" } );
		}
		else
		{
			this["Inputs"] = new List<object?> { new Dictionary<string, object?> { ["Name"] = "Vent" } };
		}
		custom["masschangeoverride"] = true; // self.caf.custom.masschangeoverride
		custom["resource"] = "oxygen"; // self.caf.custom.resource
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

	public override void OnRemove()
	{
		base.OnRemove(); // self.BaseClass.OnRemove(self)
		var air = GetResourceAmount( (string?)custom["resource"] );
		if ( T( this["environment"] ) )
		{
			if ( (string?)custom["resource"] == "oxygen" )
			{
				SB.Call( this["environment"], "Convert", -1.0, 0.0, air );
			}
			else if ( (string?)custom["resource"] == "carbon dioxide" )
			{
				SB.Call( this["environment"], "Convert", -1.0, 1.0, air );
			}
			else if ( (string?)custom["resource"] == "hydrogen" )
			{
				SB.Call( this["environment"], "Convert", -1.0, 3.0, air );
			}
			else if ( (string?)custom["resource"] == "nitrogen" )
			{
				SB.Call( this["environment"], "Convert", -1.0, 2.0, air );
			}
		}
		StopSound( "PhysicsCannister.ThrusterLoop" );
	}

	public virtual void Damage()
	{
		if ( (damaged == 0) )
		{
			damaged = 1;
			EmitSound( "PhysicsCannister.ThrusterLoop" );
		}
	}

	public override void Repair()
	{
		base.Repair(); // self.BaseClass.Repair(self)
		SetColor( new WireColor( 255, 255, 255, 255 ) );
		StopSound( "PhysicsCannister.ThrusterLoop" );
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
		var air = GetResourceAmount( (string?)custom["resource"] );
		var mul = air / N( this["MAXRESOURCE"] );
		var am = math.Round( mul * 1000 );
		if ( (air >= am) )
		{
			ConsumeResource( (string?)custom["resource"], am );
			if ( T( this["environment"] ) )
			{
				if ( (string?)custom["resource"] == "oxygen" )
				{
					SB.Call( this["environment"], "Convert", -1.0, 0.0, am );
				}
				else if ( (string?)custom["resource"] == "carbon dioxide" )
				{
					SB.Call( this["environment"], "Convert", -1.0, 1.0, am );
				}
				else if ( (string?)custom["resource"] == "hydrogen" )
				{
					SB.Call( this["environment"], "Convert", -1.0, 3.0, am );
				}
				else if ( (string?)custom["resource"] == "nitrogen" )
				{
					SB.Call( this["environment"], "Convert", -1.0, 2.0, am );
				}
			}
		}
		else
		{
			ConsumeResource( (string?)custom["resource"], air );
			if ( T( this["environment"] ) )
			{
				if ( (string?)custom["resource"] == "oxygen" )
				{
					SB.Call( this["environment"], "Convert", -1.0, 0.0, air );
				}
				else if ( (string?)custom["resource"] == "carbon dioxide" )
				{
					SB.Call( this["environment"], "Convert", -1.0, 1.0, air );
				}
				else if ( (string?)custom["resource"] == "hydrogen" )
				{
					SB.Call( this["environment"], "Convert", -1.0, 3.0, air );
				}
				else if ( (string?)custom["resource"] == "nitrogen" )
				{
					SB.Call( this["environment"], "Convert", -1.0, 2.0, air );
				}
			}
			StopSound( "PhysicsCannister.ThrusterLoop" );
		}
	}

	public virtual void UpdateMass()
	{
		var mul = 0.02;
		if ( (string?)custom["resource"] == "oxygen" )
		{
			mul = 0.02;
		}
		else if ( (string?)custom["resource"] == "carbon dioxide" )
		{
			mul = 0.02;
		}
		else if ( (string?)custom["resource"] == "hydrogen" )
		{
			mul = 0.02;
		}
		else if ( (string?)custom["resource"] == "nitrogen" )
		{
			mul = 0.02;
		}
		var div = math.Round( GetNetworkCapacity( (string?)custom["resource"] ) / N( this["MAXRESOURCE"] ) );
		var mass = N( this["mass"] ) + ((GetResourceAmount( (string?)custom["resource"] ) * mul) / div); // self.mass = default mass + need a good multiplier
		var phys = GetPhysicsObject();
		if ( IsValid( phys ) )
		{
			if ( phys!.GetMass() != mass )
			{
				phys.SetMass( mass );
				phys.Wake();
			}
		}
	}

	public override bool Think()
	{
		base.Think(); // self.BaseClass.Think(self)
		if ( (damaged == 1 || vent) )
		{
			Leak();
		}
		if ( WireAddon )
		{
			UpdateWireOutput();
		}
		UpdateMass();
		NextThink( CurTime() + 1 );
		return true;
	}

	public virtual void UpdateWireOutput()
	{
		var air = GetResourceAmount( (string?)custom["resource"] );
		var maxair = GetNetworkCapacity( (string?)custom["resource"] );
		Wire_TriggerOutput( this, "Storage", air );
		Wire_TriggerOutput( this, "Max Storage", maxair );
	}

	public override bool HasMethod( string name ) => name is "Damage" or "Repair" or "Destruct" or "Leak" or "UpdateMass" or "UpdateWireOutput" || base.HasMethod( name );

	public override object? Call( string name, params object?[] args )
	{
		switch ( name )
		{
			case "Damage": Damage(); return null;
			case "Destruct": Destruct(); return null;
			case "Leak": Leak(); return null;
			case "UpdateMass": UpdateMass(); return null;
			case "UpdateWireOutput": UpdateWireOutput(); return null;
		}
		return base.Call( name, args );
	}
}
