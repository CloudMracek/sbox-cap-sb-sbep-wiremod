using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>
/// lua/entities/storage_cache/shared.lua and init.lua: the Storage Cache. cl_init.lua only includes shared.lua.
/// </summary>
public class StorageCache : BaseRd3Entity
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_rd3_entity"
	// ENT.PrintName = "Storage Cache"
	static StorageCache()
	{
		list.Set( "LSEntOverlayText", "storage_cache", new Dictionary<string, object?> { ["num"] = -1.0 } );
		util.PrecacheSound( "ambient.steam01" );
	}
	public StorageCache() { PrintName = "Storage Cache"; }

	// AddCSLuaFile("cl_init.lua")
	// AddCSLuaFile("shared.lua")
	// util.PrecacheSound(...): in the static constructor, as the Lua runs them when the file loads
	//Extra Resources Added by DataSchmuck for the McBuild's Community
	// include('shared.lua')

	public int damaged;
	public bool venten, ventoxy, ventco2, venthyd, ventnit, ventwat, venthwwat, ventlnit;
	/// <summary>self.venthwat: never initialised (nil), set by the "Leak Heavy Water" input (a typo of the original, kept)</summary>
	public bool venthwat;
	public double ventamount;
	/// <summary>self.maxenergy</summary>
	public double maxenergy;
	public string? WireDebugName;

	/// <summary>`value ~= x` of a wire input value.</summary>
	static bool Ne( object? value, double x ) => !(value is double d && d == x || value is int i && i == x);

	public override void Initialize()
	{
		base.Initialize(); // self.BaseClass.Initialize(self)
		damaged = 0;
		venten = false;
		ventoxy = false;
		ventco2 = false;
		venthyd = false;
		ventnit = false;
		ventwat = false;
		venthwwat = false;
		ventlnit = false;
		ventamount = 1000;
		if ( WireAddon )
		{
			WireDebugName = PrintName;
			Inputs = Wire_CreateInputs( this, new[] { "Vent Amount", "Expel Energy", "Vent Oxygen", "Vent Co2", "Vent Hydrogen", "Vent Nitrogen", "Leak Water", "Leak Heavy Water", "Leak Liquid Nitrogen" } );
			Outputs = Wire_CreateOutputs( this, new[] { "Energy", "Oxygen", "Co2", "Hydrogen", "Nitrogen", "Liquid Nit", "Water", "Hvy Water", "Max Energy", "Max Oxygen", "Max Co2", "Max Hydrogen", "Max Nitrogen", "Max Liquid Nit", "Max Water", "Max Hvy Water" } );
		}
		else
		{
			this["Inputs"] = new List<object?> { new Dictionary<string, object?> { ["Name"] = "Vent" } };
		}
		custom["masschangeoverride"] = true; // self.caf.custom.masschangeoverride
	}

	public override void TriggerInput( string iname, object? value )
	{
		if ( (iname == "Expel Energy") )
		{
			if ( (Ne( value, 1 )) )
			{
				venten = false;
			}
			else
			{
				venten = true;
			}
		}
		else if ( (iname == "Vent Oxygen") )
		{
			if ( (Ne( value, 1 )) )
			{
				ventoxy = false;
			}
			else
			{
				ventoxy = true;
			}
		}
		else if ( (iname == "Vent Co2") )
		{
			if ( (Ne( value, 1 )) )
			{
				ventco2 = false;
			}
			else
			{
				ventco2 = true;
			}
		}
		else if ( (iname == "Vent Hydrogen") )
		{
			if ( (Ne( value, 1 )) )
			{
				venthyd = false;
			}
			else
			{
				venthyd = true;
			}
		}
		else if ( (iname == "Vent Nitrogen") )
		{
			if ( (Ne( value, 1 )) )
			{
				ventnit = false;
			}
			else
			{
				ventnit = true;
			}
		}
		else if ( (iname == "Leak Water") )
		{
			if ( (Ne( value, 1 )) )
			{
				ventwat = false;
			}
			else
			{
				ventwat = true;
			}
		}
		else if ( (iname == "Leak Heavy Water") )
		{
			if ( (Ne( value, 1 )) )
			{
				venthwwat = false;
			}
			else
			{
				venthwat = true;
			}
		}
		else if ( (iname == "Leak Liquid Nitrogen") )
		{
			if ( (Ne( value, 1 )) )
			{
				ventlnit = false;
			}
			else
			{
				ventlnit = true;
			}
		}
		else if ( (iname == "Vent Amount") )
		{
			if ( (Ne( value, 0 )) )
			{
				ventamount = math.abs( N( value ) );
			}
			else
			{
				ventamount = 1000;
			}
		}
	}

	public virtual void Damage()
	{
		if ( (damaged == 0) )
		{
			damaged = 1;
			EmitSound( "PhysicsCannister.ThrusterLoop" );
			EmitSound( "ambient.steam01" );
		}
	}

	public override void Repair()
	{
		base.Repair(); // self.BaseClass.Repair(self)
		SetColor( new WireColor( 255, 255, 255, 255 ) );
		damaged = 0;
		StopSound( "PhysicsCannister.ThrusterLoop" );
		StopSound( "ambient.steam01" );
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
		var air = GetResourceAmount( "oxygen" );
		var co2 = GetResourceAmount( "carbon dioxide" );
		var hydrogen = GetResourceAmount( "hydrogen" );
		var nitrogen = GetResourceAmount( "nitrogen" );
		if ( T( this["environment"] ) )
		{
			SB.Call( this["environment"], "Convert", -1.0, 0.0, air );
			SB.Call( this["environment"], "Convert", -1.0, 1.0, co2 );
			SB.Call( this["environment"], "Convert", -1.0, 3.0, hydrogen );
			SB.Call( this["environment"], "Convert", -1.0, 2.0, nitrogen );
		}
		StopSound( "PhysicsCannister.ThrusterLoop" );
		StopSound( "ambient.steam01" );
	}

	public virtual void LeakHvyWater()
	{
		var heavywater = GetResourceAmount( "heavy water" );
		if ( (heavywater >= ventamount) )
		{
			ConsumeResource( "heavy water", ventamount );
		}
		else
		{
			ConsumeResource( "heavy water", heavywater );
			StopSound( "PhysicsCannister.ThrusterLoop" ); //Change to a new Liquid Vent/Escaping Sound
		}
	}

	public virtual void LeakLqdNitrogen()
	{
		var liquidnitrogen = GetResourceAmount( "liquid nitrogen" );
		if ( (liquidnitrogen >= ventamount) )
		{
			ConsumeResource( "liquid nitrogen", ventamount );
		}
		else
		{
			ConsumeResource( "liquid nitrogen", liquidnitrogen );
			StopSound( "PhysicsCannister.ThrusterLoop" ); //Change to a new Liquid Vent/Escaping Sound
		}
	}

	public virtual void VentCo2()
	{
		var co2 = GetResourceAmount( "carbon dioxide" );
		if ( (co2 >= ventamount) )
		{
			ConsumeResource( "carbon dioxide", ventamount );
			if ( T( this["environment"] ) )
			{
				SB.Call( this["environment"], "Convert", -1.0, 1.0, ventamount );
			}
		}
		else
		{
			ConsumeResource( "carbon dioxide", co2 );
			if ( T( this["environment"] ) )
			{
				SB.Call( this["environment"], "Convert", -1.0, 1.0, co2 );
			}
			StopSound( "PhysicsCannister.ThrusterLoop" ); //Change to a new co2 Vent/Escaping Sound
		}
	}

	public virtual void VentO2()
	{
		var air = GetResourceAmount( "oxygen" );
		if ( (air > 0) )
		{
			if ( (air >= ventamount) )
			{
				ConsumeResource( "oxygen", ventamount );
				if ( T( this["environment"] ) )
				{
					SB.Call( this["environment"], "Convert", -1.0, 0.0, ventamount );
				}
			}
			else
			{
				ConsumeResource( "oxygen", air );
				if ( T( this["environment"] ) )
				{
					SB.Call( this["environment"], "Convert", -1.0, 0.0, air );
				}
				StopSound( "PhysicsCannister.ThrusterLoop" );
			}
		}
	}

	public virtual void VentHydrogen()
	{
		var hydrogen = GetResourceAmount( "hydrogen" );
		if ( (hydrogen >= ventamount) )
		{
			ConsumeResource( "hydrogen", ventamount );
			if ( T( this["environment"] ) )
			{
				SB.Call( this["environment"], "Convert", -1.0, 3.0, ventamount );
			}
		}
		else
		{
			ConsumeResource( "hydrogen", hydrogen );
			if ( T( this["environment"] ) )
			{
				SB.Call( this["environment"], "Convert", -1.0, 3.0, hydrogen );
			}
			StopSound( "PhysicsCannister.ThrusterLoop" ); //Change to a new air Vent/Escaping Sound
		}
	}

	public virtual void VentNitrogen()
	{
		var nitrogen = GetResourceAmount( "nitrogen" );
		if ( (nitrogen >= ventamount) )
		{
			ConsumeResource( "nitrogen", ventamount );
			if ( T( this["environment"] ) )
			{
				SB.Call( this["environment"], "Convert", -1.0, 2.0, ventamount );
			}
		}
		else
		{
			ConsumeResource( "nitrogen", nitrogen );
			if ( T( this["environment"] ) )
			{
				SB.Call( this["environment"], "Convert", -1.0, 2.0, nitrogen );
			}
			StopSound( "PhysicsCannister.ThrusterLoop" ); //Change to a new air Vent/Escaping Sound
		}
	}

	/// <summary>`zapme(...)` of ExpEnergy: no local zapme in this file and no such global in the addon, so the call is the Lua error.</summary>
	static void zapme( Vec3 pos, double magnitude ) => throw new InvalidOperationException( "attempt to call global 'zapme' (a nil value)" );

	public virtual void ExpEnergy()
	{
		var energy = GetResourceAmount( "energy" );
		if ( (energy > 0) )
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
				zapme( GetPos(), 1 );
				var tmp = ents.FindInSphere( GetPos(), 600 );
				foreach ( var ply in tmp )
				{
					if ( (ply.IsPlayer() && ply.WaterLevel() > 0) ) //??? wont that be zaping any player in any water??? should do a dist check first and have damage based on dist
					{
						zapme( ply.GetPos(), 1 );
						ply.TakeDamage( (ply.WaterLevel() * energy / 100), null );
					}
				}
				maxenergy = GetUnitCapacity( "energy" );
				if ( (energy >= maxenergy) ) //??? loose all energy on net when damaged and in water??? that sounds crazy to me
				{
					ConsumeResource( "energy", maxenergy );
				}
				else
				{
					ConsumeResource( "energy", energy );
				}
			}
			else
			{
				if ( (energy >= ventamount) )
				{
					ConsumeResource( "energy", ventamount );
				}
				else
				{
					ConsumeResource( "energy", energy );
				}
			}
		}
	}

	public virtual void LeakWater()
	{
		var water = GetResourceAmount( "water" );
		if ( (water > 0) )
		{
			if ( (water >= ventamount) )
			{
				ConsumeResource( "water", ventamount );
			}
			else
			{
				ConsumeResource( "water", water );
				StopSound( "ambient.steam01" );
			}
		}
	}

	public virtual void UpdateMass()
	{
		/*local RD = CAF.GetAddon("Resource Distribution")
		 local mul = 0.5
		 local div = math.Round(RD.GetNetworkCapacity(self, "carbon dioxide")/self.MAXRESOURCE)
		 local mass = self.mass + ((RD.GetResourceAmount(self, "carbon dioxide") * mul)/div) -- self.mass = default mass + need a good multiplier
		 local phys = self:GetPhysicsObject()
		 if (phys:IsValid()) then
			 if phys:GetMass() ~= mass then
				 phys:SetMass(mass)
				 phys:Wake()
			 end
		 end*/
	}

	public override bool Think()
	{
		base.Think(); // self.BaseClass.Think(self)

		if ( (damaged == 1 || venten) )
		{
			ExpEnergy();
		}
		if ( (damaged == 1 || ventoxy) )
		{
			VentO2();
		}
		if ( (damaged == 1 || ventnit) )
		{
			VentNitrogen();
		}
		if ( (damaged == 1 || venthyd) )
		{
			VentHydrogen();
		}
		if ( (damaged == 1 || ventco2) )
		{
			VentCo2();
		}
		if ( (damaged == 1 || ventwat) )
		{
			LeakWater();
		}
		if ( (damaged == 1 || venthwat) )
		{
			LeakHvyWater();
		}
		if ( (damaged == 1 || ventlnit) )
		{
			LeakLqdNitrogen();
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
		var air = GetResourceAmount( "oxygen" );
		var nitrogen = GetResourceAmount( "nitrogen" );
		var liquidnitrogen = GetResourceAmount( "liquid nitrogen" );
		var hydrogen = GetResourceAmount( "hydrogen" );
		var co2 = GetResourceAmount( "carbon dioxide" );
		var heavywater = GetResourceAmount( "heavy water" );
		var energy = GetResourceAmount( "energy" );
		var coolant = GetResourceAmount( "water" );
		var maxnitrogen = GetNetworkCapacity( "nitrogen" );
		var maxliquidnitrogen = GetNetworkCapacity( "liquid nitrogen" );
		var maxhydrogen = GetNetworkCapacity( "hydrogen" );
		var maxco2 = GetNetworkCapacity( "carbon dioxide" );
		var maxheavywater = GetNetworkCapacity( "heavy water" );
		var maxair = GetNetworkCapacity( "oxygen" );
		var maxcoolant = GetNetworkCapacity( "water" );
		var maxenergy = GetNetworkCapacity( "energy" );
		Wire_TriggerOutput( this, "Hydrogen", hydrogen );
		Wire_TriggerOutput( this, "Co2", co2 );
		Wire_TriggerOutput( this, "Nitrogen", nitrogen );
		Wire_TriggerOutput( this, "Liquid Nit", liquidnitrogen );
		Wire_TriggerOutput( this, "Hvy Water", heavywater );
		Wire_TriggerOutput( this, "Oxygen", air );
		Wire_TriggerOutput( this, "Energy", energy );
		Wire_TriggerOutput( this, "Water", coolant );
		Wire_TriggerOutput( this, "Max Oxygen", maxair );
		Wire_TriggerOutput( this, "Max Energy", maxenergy );
		Wire_TriggerOutput( this, "Max Water", maxcoolant );
		Wire_TriggerOutput( this, "Max Hvy Water", maxheavywater );
		Wire_TriggerOutput( this, "Max Co2", maxco2 );
		Wire_TriggerOutput( this, "Max Nitrogen", maxnitrogen );
		Wire_TriggerOutput( this, "Max Liquid Nit", maxliquidnitrogen );
		Wire_TriggerOutput( this, "Max Hydrogen", maxhydrogen );
	}

	public override bool HasMethod( string name ) => name is "Damage" or "Repair" or "Destruct" or "LeakHvyWater" or "LeakLqdNitrogen" or "VentCo2" or "VentO2" or "VentHydrogen" or "VentNitrogen" or "ExpEnergy" or "LeakWater" or "UpdateMass" or "UpdateWireOutput" || base.HasMethod( name );

	public override object? Call( string name, params object?[] args )
	{
		switch ( name )
		{
			case "Damage": Damage(); return null;
			case "Destruct": Destruct(); return null;
			case "LeakHvyWater": LeakHvyWater(); return null;
			case "LeakLqdNitrogen": LeakLqdNitrogen(); return null;
			case "VentCo2": VentCo2(); return null;
			case "VentO2": VentO2(); return null;
			case "VentHydrogen": VentHydrogen(); return null;
			case "VentNitrogen": VentNitrogen(); return null;
			case "ExpEnergy": ExpEnergy(); return null;
			case "LeakWater": LeakWater(); return null;
			case "UpdateMass": UpdateMass(); return null;
			case "UpdateWireOutput": UpdateWireOutput(); return null;
		}
		return base.Call( name, args );
	}
}
