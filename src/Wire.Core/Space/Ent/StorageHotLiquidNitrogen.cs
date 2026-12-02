using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>
/// lua/entities/storage_hot_liquid_nitrogen/shared.lua and init.lua: the Hot Liquid Nitrogen Tank. cl_init.lua only includes shared.lua and adds the language entry.
/// </summary>
public class StorageHotLiquidNitrogen : BaseRd3Entity
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_rd3_entity"
	// ENT.PrintName = "Hot Liquid Nitrogen Tank"
	static StorageHotLiquidNitrogen()
	{
		list.Set( "LSEntOverlayText", "storage_hot_liquid_nitrogen", new Dictionary<string, object?> { ["num"] = -1.0 } );
	}
	public StorageHotLiquidNitrogen() { PrintName = "Hot Liquid Nitrogen Tank"; }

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
			Outputs = Wire_CreateOutputs( this, new[] { "Hot Liquid Nitrogen", "Max Hot Liquid Nitrogen" } );
		}
		else
		{
			this["Inputs"] = new List<object?> { new Dictionary<string, object?> { ["Name"] = "Vent" } };
		}
		custom["masschangeoverride"] = true; // self.caf.custom.masschangeoverride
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
		if ( (damaged == 0) )
		{
			damaged = 1;
			EmitSound( "PhysicsCannister.ThrusterLoop" ); //Change to a new Liquid Vent/Escaping Sound
		}
	}

	public override void Repair()
	{
		base.Repair(); // self.BaseClass.Repair(self)
		SetColor( new WireColor( 255, 255, 255, 255 ) );
		StopSound( "PhysicsCannister.ThrusterLoop" ); //Change to a new air Vent/Escaping Sound
		damaged = 0;
	}

	public virtual void Destruct()
	{
		if ( LSAddon != null )
		{
			LSAddon.Destruct( this, true );
		}
	}

	public override void OnRemove()
	{
		base.OnRemove(); // self.BaseClass.OnRemove(self)
		StopSound( "PhysicsCannister.ThrusterLoop" ); //Change to a new Liquid Vent/Escaping Sound
	}

	public virtual void Leak()
	{
		var coolant = GetResourceAmount( "hot liquid nitrogen" );
		if ( (coolant >= 100) )
		{
			ConsumeResource( "hot liquid nitrogen", 100 );
		}
		else
		{
			ConsumeResource( "hot liquid nitrogen", coolant );
			StopSound( "PhysicsCannister.ThrusterLoop" ); //Change to a new Liquid Vent/Escaping Sound
		}
	}

	public virtual void UpdateMass()
	{
		var mul = 0.12;
		var div = math.Round( GetNetworkCapacity( "hot liquid nitrogen" ) / N( this["MAXRESOURCE"] ) );
		var mass = N( this["mass"] ) + ((GetResourceAmount( "hot liquid nitrogen" ) * mul) / div); // self.mass = default mass + need a good multiplier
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
		var coolant = GetResourceAmount( "hot liquid nitrogen" );
		var maxcoolant = GetNetworkCapacity( "hot liquid nitrogen" );
		Wire_TriggerOutput( this, "Hot Liquid Nitrogen", coolant );
		Wire_TriggerOutput( this, "Max Hot Liquid Nitrogen", maxcoolant );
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
