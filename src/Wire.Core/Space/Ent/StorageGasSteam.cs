using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>
/// lua/entities/storage_gas_steam/shared.lua and init.lua: the Steam Tank. cl_init.lua only includes shared.lua.
/// </summary>
public class StorageGasSteam : BaseRd3Entity
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_rd3_entity"
	// ENT.PrintName = "Steam Tank"
	static StorageGasSteam()
	{
		list.Set( "LSEntOverlayText", "storage_gas_steam", new Dictionary<string, object?> { ["num"] = -1.0 } );
	}
	public StorageGasSteam() { PrintName = "Steam Tank"; }

	// AddCSLuaFile("cl_init.lua")
	// AddCSLuaFile("shared.lua")
	// include('shared.lua')
	//Todo: Add Cooldown? = toWater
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
			Outputs = Wire_CreateOutputs( this, new[] { "Steam", "Max Steam" } );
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

	public override void OnRemove()
	{
		base.OnRemove(); // self.BaseClass.OnRemove(self)
		var air = GetResourceAmount( "steam" );
		ConsumeResource( "steam", air );
		if ( T( this["environment"] ) )
		{
			var O2 = math.Round( air / 2 );
			var H = air * 2;
			SB.Call( this["environment"], "Convert", -1.0, 3.0, H );
			SB.Call( this["environment"], "Convert", -1.0, 0.0, O2 );
		}
		StopSound( "PhysicsCannister.ThrusterLoop" ); //Change to a new air Vent/Escaping Sound
	}

	public virtual void Damage()
	{
		if ( (damaged == 0) )
		{
			damaged = 1;
			EmitSound( "PhysicsCannister.ThrusterLoop" ); //Change to a new air Vent/Escaping Sound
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

	public virtual void Leak()
	{
		var air = GetResourceAmount( "steam" );
		if ( (air >= 100) )
		{
			ConsumeResource( "steam", 100 );
			if ( T( this["environment"] ) )
			{
				SB.Call( this["environment"], "Convert", -1.0, 3.0, 200.0 );
				SB.Call( this["environment"], "Convert", -1.0, 0.0, 50.0 );
			}
		}
		else
		{
			ConsumeResource( "steam", air );
			if ( T( this["environment"] ) )
			{
				var O2 = math.Round( air / 2 );
				var H = air * 2;
				SB.Call( this["environment"], "Convert", -1.0, 3.0, H );
				SB.Call( this["environment"], "Convert", -1.0, 0.0, O2 );
			}
			StopSound( "PhysicsCannister.ThrusterLoop" ); //Change to a new air Vent/Escaping Sound
		}
	}

	public virtual void UpdateMass()
	{
		var mul = 0.02;
		var div = math.Round( GetNetworkCapacity( "steam" ) / N( this["MAXRESOURCE"] ) );
		var mass = N( this["mass"] ) + ((GetResourceAmount( "steam" ) * mul) / div); // self.mass = default mass + need a good multiplier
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
		var SBa = GetAddon( "Spacebuild" ) as SB;
		if ( SBa != null && SBa.GetStatus() )
		{
			if ( T( this["environment"] ) )
			{
				var planet = SB.Call( this["environment"], "IsOnPlanet" );
				if ( (T( planet ) && N( SB.Call( planet, "GetTemperature", this ) ) < 350) )
				{
					var dif = 350 - N( SB.Call( planet, "GetTemperature", this ) );
					dif = math.floor( dif / 30 );
					var div = math.Round( GetNetworkCapacity( "steam" ) / N( this["MAXRESOURCE"] ) );
					var actual = math.ceil( (GetResourceAmount( "steam" )) / div );
					var toremove = math.ceil( math.ceil( 0.1 * actual ) * dif );
					ConsumeResource( "steam", toremove );
					SupplyResource( "water", toremove );
				}
			}
		}
		else
		{
			var dif = 0.5;
			var div = math.Round( GetNetworkCapacity( "steam" ) / N( this["MAXRESOURCE"] ) );
			var actual = math.ceil( (GetResourceAmount( "steam" )) / div );
			var toremove = math.ceil( math.ceil( 0.1 * actual ) * dif );
			ConsumeResource( "steam", toremove );
			SupplyResource( "water", toremove );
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
		var air = GetResourceAmount( "steam" );
		var maxair = GetNetworkCapacity( "steam" );
		Wire_TriggerOutput( this, "Steam", air );
		Wire_TriggerOutput( this, "Max Steam", maxair );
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
