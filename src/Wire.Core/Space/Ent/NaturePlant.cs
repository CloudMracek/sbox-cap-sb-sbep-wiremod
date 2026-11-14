using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>
/// lua/entities/nature_plant/shared.lua and init.lua: the Air Hydroponics plant. cl_init.lua is the client side (language entry, DoNormalDraw; not translated here).
/// </summary>
public partial class NaturePlant : BaseRd3Entity
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_rd3_entity"
	// ENT.PrintName = "Air Hydroponics"
	public NaturePlant() { PrintName = "Air Hydroponics"; }

	// AddCSLuaFile("cl_init.lua")
	// AddCSLuaFile("shared.lua")
	// include('shared.lua')

	public int damaged;
	public double time, water, resco2, reswater;

	public override void Initialize()
	{
		base.Initialize(); // self.BaseClass.Initialize(self)
		damaged = 0;
		time = 0;
		water = 100;
		Active = 1;
		ShowOutput();
	}

	public override void Repair()
	{
		base.Repair(); // self.BaseClass.Repair(self)
		SetColor( new WireColor( 255, 255, 255, 255 ) );
		damaged = 0;
		time = 0;
		water = 100;
		ShowOutput();
	}

	public override void SetActive( double? value, Entity? caller = null )
	{
		Repair();
	}

	public virtual void Destruct()
	{
		if ( LSAddon != null )
		{
			LSAddon.Destruct( this, true );
		}
	}

	public virtual void ShowOutput()
	{
		// GetNetworkedInt(1) / SetNetworkedInt(1, ...): the key is the number 1 of the Lua, the shim's networked values are keyed by strings
		if ( GetNetworkedInt( "1" ) != water )
		{
			SetNetworkedInt( "1", (int)water );
		}
	}

	public virtual void Damage()
	{
		if ( (damaged == 0) ) damaged = 1;
	}

	public override void OnRemove()
	{
		//nothing
	}

	public override bool Think()
	{
		base.Think(); // self.BaseClass.Think(self)
		double waterlevel = 0;
		if ( true ) // if CAF then
		{
			waterlevel = this.WaterLevel2();
		}
		else
		{
			waterlevel = WaterLevel();
		}
		double mul = 1;
		var environment = this["environment"];
		if ( T( environment ) && environment is Entity env && env.HasMethod( "GetTemperature" ) )
		{
			var temperature = N( SB.Call( env, "GetTemperature", this ) );
			if ( temperature < 278 )
			{
				mul = 0;
			}
			else if ( temperature < 283 )
			{
				mul = 0.25;
			}
			else if ( temperature < 288 )
			{
				mul = 0.5;
			}
			else if ( temperature > 303 )
			{
				mul = 0.5;
			}
			else if ( temperature > 308 )
			{
				mul = 0.25;
			}
			else if ( temperature > 318 )
			{
				mul = 0;
			}
		}
		resco2 = GetResourceAmount( "carbon dioxide" );
		reswater = GetResourceAmount( "water" );
		if ( waterlevel > 0 )
		{
			if ( water < 100 )
			{
				if ( Active == 0 )
				{
					SetColor( new WireColor( 255, 255, 255, 255 ) );
					Active = 1;
				}
				water = water + 1;
				ShowOutput();
			}
		}
		else if ( reswater > 0 )
		{
			if ( Active == 0 )
			{
				SetColor( new WireColor( 255, 255, 255, 255 ) );
				Active = 1;
			}
			ConsumeResource( "water", 1 );
			if ( water < 100 )
			{
				water = water + 1;
			}
			ShowOutput();
		}
		else if ( water > 0 )
		{
			water = water - 1;
			ShowOutput();
		}
		else
		{
			Active = 0;
			SetColor( new WireColor( 75, 75, 75, 255 ) );
			ShowOutput();
		}
		if ( Active == 1 )
		{
			var touse = math.Round( 3 * mul );
			if ( T( environment ) )
			{
				var left = N( SB.Call( environment, "Convert", 1.0, 0.0, touse ) );
				if ( left > 0 )
				{
					var co2left = ConsumeResource( "carbon dioxide", left );
					SupplyResource( "oxygen", left - co2left );
				}
			}
			else
			{
				var co2left = ConsumeResource( "carbon dioxide", touse );
				SupplyResource( "oxygen", touse - co2left );
			}
		}
		if ( GetNetworkedInt( "OOO" ) != Active )
		{
			SetOOO( Active );
		}
		NextThink( CurTime() + 1 );
		return true;
	}

	public override bool HasMethod( string name ) => name is "Destruct" or "ShowOutput" or "Damage" || base.HasMethod( name );

	public override object? Call( string name, params object?[] args )
	{
		switch ( name )
		{
			case "Destruct": Destruct(); return null;
			case "ShowOutput": ShowOutput(); return null;
			case "Damage": Damage(); return null;
		}
		return base.Call( name, args );
	}
}
