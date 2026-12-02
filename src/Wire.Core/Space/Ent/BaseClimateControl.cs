using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>
/// lua/entities/base_climate_control/shared.lua and init.lua: the Climate Regulator (ENT.Base = "base_sb_environment").
/// cl_init.lua is the client side (not translated here).
/// </summary>
public class BaseClimateControl : BaseSbEnvironment
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_sb_environment"
	// ENT.PrintName = "Climate Regulator"
	static BaseClimateControl()
	{
		list.Set( "LSEntOverlayText", "base_climate_control", new Dictionary<string, object?> { ["HasOOO"] = true, ["resnames"] = new List<object?> { "oxygen", "energy", "water", "nitrogen" } } );
		util.PrecacheSound( "apc_engine_start" );
		util.PrecacheSound( "apc_engine_stop" );
		util.PrecacheSound( "common/warning.wav" );
	}
	public BaseClimateControl() { PrintName = "Climate Regulator"; }

	//if not GAMEMODE.IsSpacebuildDerived then return end --Dont register the climate Control!
	// AddCSLuaFile("cl_init.lua")
	// AddCSLuaFile("shared.lua")
	// util.PrecacheSound(...): in the static constructor, as the Lua runs them when the file loads

	// include('shared.lua')

	public int damaged;
	public double currentsize, maxsize, maxO2Level;
	public string? WireDebugName;

	// self.energy, self.air, self.coolant, self.coolant2 (fields of the entity table)
	double energy { get => N( this["energy"] ); set => this["energy"] = value; }
	double selfair { get => N( this["air"] ); set => this["air"] = value; }
	double coolant { get => N( this["coolant"] ); set => this["coolant"] = value; }
	double coolant2 { get => N( this["coolant2"] ); set => this["coolant2"] = value; }

	/// <summary>self.environment</summary>
	object? environment => this["environment"];
	/// <summary>self.Active == value</summary>
	bool ActiveIs( double v ) => Lua.RawEq( this["Active"], v );

	public override void Initialize()
	{
		base.Initialize(); // self.BaseClass.Initialize(self)
		this["Active"] = 0.0;
		damaged = 0;
		CreateEnvironment( 1.0, 1.0, 1.0, 0.0, 0.0, 0.0, 0.0, 0.0 );
		currentsize = 1024;
		maxsize = 4096;
		maxO2Level = 100;
		if ( WireAddon )
		{
			WireDebugName = PrintName;
			this["Inputs"] = Wire_CreateInputs( this, new[] { "On", "Radius", "Gravity", "Max O2 level" } );
			this["Outputs"] = Wire_CreateOutputs( this, new[] { "On", "Oxygen-Level", "Temperature", "Gravity" } );
		}
		else
		{
			this["Inputs"] = new List<Dictionary<string, object?>> { new() { ["Name"] = "On" }, new() { ["Name"] = "Radius" }, new() { ["Name"] = "Gravity" }, new() { ["Name"] = "Max O2 level" } };
		}
	}

	public virtual void TurnOn( Entity? caller = null )
	{
		if ( ActiveIs( 0 ) )
		{
			EmitSound( "apc_engine_start" );
			this["Active"] = 1.0;
			UpdateSize( sbenvironment["size"], currentsize ); //We turn the forcefield that contains the environment on
			/*if self.environment and not self.environment:IsSpamath.ceil( N( sbenvironment["size"] ) / maxsize ) then --Fill the environment with air if the surounding environment has o2, replace with CO2
				self.sbenvironment.air.o2 = self.sbenvironment.air.o2 + self.environment:Convert(0, -1, math.Round(self.sbenvironment.air.max/18))
				self.sbenvironment.air.empty = self.sbenvironment.air.empty - self.sbenvironment.air.o2
			end*/
			var oxygen = GetResourceAmount( "oxygen" );
			/*if oxygen >= math.ceil(self.sbenvironment.air.max/ 18) then
				local left = RD.ConsumeResource(self, "oxygen", math.ceil(self.sbenvironment.air.max/ 18) )
				self.sbenvironment.air.o2 = math.ceil(self.sbenvironment.air.max/ 18) - left
				self.sbenvironment.air.empty = self.sbenvironment.air.empty - self.sbenvironment.air.o2
			elseif oxygen > 0 then
				local left = RD.ConsumeResource(self, "oxygen", oxygen )
				self.sbenvironment.air.o2 = oxygen - left
				self.sbenvironment.air.empty = self.sbenvironment.air.empty - self.sbenvironment.air.o2
			end*/
			ConsumeResource( "energy", math.ceil( N( sbenvironment["size"] ) / maxsize ) * 200 * math.ceil( maxsize / 1024 ) );
			if ( WireAddon ) Wire_TriggerOutput( this, "On", this["Active"] );
			SetOOO( 1.0 );
		}
	}

	public virtual void TurnOff( Entity? caller = null )
	{
		if ( ActiveIs( 1 ) )
		{
			StopSound( "apc_engine_start" );
			EmitSound( "apc_engine_stop" );
			this["Active"] = 0.0;
			if ( T( environment ) ) //flush all resources into the environment if we are in one (used for the slownes of the SB updating process, we don't want errors do we?)
			{
				if ( F( air, "o2" ) > 0 )
				{
					var left = SupplyResource( "oxygen", air["o2"] );
					SB.Call( environment, "Convert", -1.0, 0.0, left );
				}
				if ( F( air, "co2" ) > 0 )
				{
					var left = SupplyResource( "carbon dioxide", air["co2"] );
					SB.Call( environment, "Convert", -1.0, 1.0, left );
				}
				if ( F( air, "n" ) > 0 )
				{
					var left = SupplyResource( "nitrogen", air["n"] );
					SB.Call( environment, "Convert", -1.0, 2.0, left );
				}
				if ( F( air, "h" ) > 0 )
				{
					var left = SupplyResource( "hydrogen", air["h"] );
					SB.Call( environment, "Convert", -1.0, 3.0, left );
				}
			}
			sbenvironment["temperature"] = 0.0;
			UpdateSize( sbenvironment["size"], 0.0 ); //We turn the forcefield that contains the environment off!
			if ( WireAddon ) Wire_TriggerOutput( this, "On", this["Active"] );
			SetOOO( 0.0 );
		}
	}

	public override void TriggerInput( string iname, object? value )
	{
		if ( (iname == "On") )
		{
			SetActive( value );
		}
		else if ( (iname == "Radius") )
		{
			if ( N( value ) >= 0 && N( value ) < maxsize )
			{
				if ( ActiveIs( 1 ) )
				{
					UpdateSize( sbenvironment["size"], value );
				}
				currentsize = N( value );
			}
			else
			{
				if ( ActiveIs( 1 ) )
				{
					UpdateSize( sbenvironment["size"], maxsize ); //Default value
				}
				currentsize = maxsize;
			}
		}
		else if ( (iname == "Gravity") )
		{
			var gravity = value;
			if ( N( value ) <= 0 )
			{
				gravity = 0.0;
			}
			sbenvironment["gravity"] = gravity;
		}
		else if ( (iname == "Max O2 level") )
		{
			double level = 100;
			level = math.Clamp( math.Round( N( value ) ), 0, 100 );
			maxO2Level = level;
		}
	}

	public virtual void Damage()
	{
		if ( (damaged == 0) )
		{
			damaged = 1;
		}
		if ( (ActiveIs( 1 ) && (math.random( 1, 10 ) <= 3)) )
		{
			TurnOff();
		}
	}

	public override void Repair()
	{
		base.Repair(); // self.BaseClass.Repair(self)
		SetColor( new WireColor( 255, 255, 255, 255 ) );
		damaged = 0;
	}

	public virtual void Destruct()
	{
		SBAddon.RemoveEnvironment( this );
		// CAF.GetAddon("Life Support").LS_Destruct(self, true): the LS addon has no LS_Destruct (it is LS.Destruct), calling nil is the Lua error
		throw new InvalidOperationException( "attempt to call field 'LS_Destruct' (a nil value)" );
	}

	public override void OnRemove()
	{
		SBAddon.RemoveEnvironment( this );
		base.OnRemove(); // self.BaseClass.OnRemove(self)
		StopSound( "apc_engine_start" );
	}

	public override void UpdateSize( object? oldsize, object? newsize )
	{
		if ( Lua.RawEq( oldsize, newsize ) ) return;
		if ( T( oldsize ) && T( newsize ) && type( oldsize ) == "number" && type( newsize ) == "number" && N( oldsize ) >= 0 && N( newsize ) >= 0 )
		{
			if ( N( oldsize ) == 0 )
			{
				sbenvironment["size"] = newsize;
				air["o2"] = 0.0;
				air["co2"] = 0.0;
				air["n"] = 0.0;
				air["h"] = 0.0;
				air["empty"] = math.Round( 25 * (GetVolume() / 1000) * F( sbenvironment, "atmosphere" ) );
			}
			else if ( N( newsize ) == 0 )
			{
				var tomuch = air["o2"];
				if ( T( environment ) )
				{
					tomuch = SB.Call( environment, "Convert", -1.0, 0.0, tomuch );
				}
				tomuch = air["co2"];
				if ( T( environment ) )
				{
					tomuch = SB.Call( environment, "Convert", -1.0, 1.0, tomuch );
				}
				tomuch = air["n"];
				if ( T( environment ) )
				{
					tomuch = SB.Call( environment, "Convert", -1.0, 2.0, tomuch );
				}
				tomuch = air["h"];
				if ( T( environment ) )
				{
					tomuch = SB.Call( environment, "Convert", -1.0, 3.0, tomuch );
				}
				air["o2"] = 0.0;
				air["co2"] = 0.0;
				air["n"] = 0.0;
				air["h"] = 0.0;
				air["empty"] = 0.0;
				sbenvironment["size"] = 0.0;
			}
			else
			{
				air["o2"] = (N( newsize ) / N( oldsize )) * F( air, "o2" );
				air["co2"] = (N( newsize ) / N( oldsize )) * F( air, "co2" );
				air["n"] = (N( newsize ) / N( oldsize )) * F( air, "n" );
				air["h"] = (N( newsize ) / N( oldsize )) * F( air, "h" );
				air["empty"] = (N( newsize ) / N( oldsize )) * F( air, "empty" );
				sbenvironment["size"] = newsize;
			}
			air["max"] = math.Round( 25 * (GetVolume() / 1000) * F( sbenvironment, "atmosphere" ) );
			if ( F( air, "o2" ) > F( air, "max" ) )
			{
				var tomuch = F( air, "o2" ) - F( air, "max" );
				var tm = SupplyResource( "oxygen", tomuch );
				if ( T( environment ) )
				{
					tm = SB.Call( environment, "Convert", -1.0, 0.0, tm );
				}
				air["o2"] = F( air, "max" ) + N( tm );
			}
			if ( F( air, "co2" ) > F( air, "max" ) )
			{
				var tomuch = F( air, "co2" ) - F( air, "max" );
				var tm = SupplyResource( "carbon dioxide", tomuch );
				if ( T( environment ) )
				{
					tm = SB.Call( environment, "Convert", -1.0, 1.0, tm );
				}
				air["co2"] = F( air, "max" ) + N( tm );
			}
			if ( F( air, "n" ) > F( air, "max" ) )
			{
				var tomuch = F( air, "n" ) - F( air, "max" );
				var tm = SupplyResource( "nitrogen", tomuch );
				if ( T( environment ) )
				{
					tm = SB.Call( environment, "Convert", -1.0, 2.0, tm );
				}
				air["n"] = F( air, "max" ) + N( tm );
			}
			if ( F( air, "h" ) > F( air, "max" ) )
			{
				var tomuch = F( air, "h" ) - F( air, "max" );
				var tm = SupplyResource( "hydrogen", tomuch );
				if ( T( environment ) )
				{
					tm = SB.Call( environment, "Convert", -1.0, 3.0, tm );
				}
				air["h"] = F( air, "max" ) + N( tm );
			}
		}
	}

	public virtual void Climate_Control()
	{
		double temperature = 0;
		double pressure = 0;
		if ( T( environment ) )
		{
			temperature = N( SB.Call( environment, "GetTemperature", this ) );
			pressure = N( SB.Call( environment, "GetPressure" ) );
			//Msg("Found environment, updating\n")
		}
		//Msg("Temperature: "..tostring(temperature)..", pressure: " ..tostring(pressure).."\n")
		if ( ActiveIs( 1 ) ) //Only do something if the device is on
		{
			energy = N( GetResourceAmount( "energy" ) );
			if ( energy == 0 || energy < math.ceil( N( sbenvironment["size"] ) / maxsize ) * 3 * math.ceil( maxsize / 1024 ) ) //Don't have enough power to keep the controler\'s think process running, shut it all down
			{
				TurnOff();
				return;
				//Msg("Turning of\n")
			}
			else
			{
				ConsumeResource( "energy", math.ceil( N( sbenvironment["size"] ) / maxsize ) * 3 * math.ceil( maxsize / 1024 ) );
				selfair = N( GetResourceAmount( "oxygen" ) );
				coolant = N( GetResourceAmount( "water" ) );
				coolant2 = N( GetResourceAmount( "nitrogen" ) );
				energy = N( GetResourceAmount( "energy" ) );
				//First let check our air supply and try to stabilize it if we got oxygen left in storage at a rate of 5 oxygen per second
				if ( F( air, "o2" ) < F( air, "max" ) * (maxO2Level / 100) )
				{
					//We need some energy to fire the pump!
					var energyneeded = math.ceil( N( sbenvironment["size"] ) / maxsize ) * 5 * math.ceil( maxsize / 1024 );
					double mul = 1;
					if ( energy < energyneeded )
					{
						mul = energy / energyneeded;
						ConsumeResource( "energy", energy );
					}
					else
					{
						ConsumeResource( "energy", energyneeded );
					}
					var airamount = math.ceil( 5000 * mul );
					if ( selfair < airamount ) airamount = selfair;
					if ( F( air, "empty" ) > 0 )
					{
						var actual = Convert( -1.0, 0.0, airamount );
						ConsumeResource( "oxygen", actual );
					}
					else if ( F( air, "co2" ) > 0 )
					{
						var actual = Convert( 1.0, 0.0, airamount );
						ConsumeResource( "oxygen", actual );
						var left = SupplyResource( "carbon dioxide", actual );
						if ( T( environment ) )
						{
							SB.Call( environment, "Convert", -1.0, 1.0, left );
						}
					}
					else if ( F( air, "n" ) > 0 )
					{
						var actual = Convert( 2.0, 0.0, airamount );
						ConsumeResource( "oxygen", actual );
						var left = SupplyResource( "nitrogen", actual );
						if ( T( environment ) )
						{
							SB.Call( environment, "Convert", -1.0, 2.0, left );
						}
					}
					else if ( F( air, "h" ) > 0 )
					{
						var actual = Convert( 3.0, 0.0, airamount );
						ConsumeResource( "oxygen", actual );
						var left = SupplyResource( "hydrogen", actual );
						if ( T( environment ) )
						{
							SB.Call( environment, "Convert", -1.0, 1.0, left );
						}
					}
				}
				else if ( F( air, "o2" ) > F( air, "max" ) )
				{
					var tmp = F( air, "o2" ) - F( air, "max" );
					var left = SupplyResource( "oxygen", tmp );
					if ( T( environment ) )
					{
						SB.Call( environment, "Convert", -1.0, 0.0, left );
					}
				}
				//Now let's check the pressure, if pressure is larger then 1 then we need some more power to keep the climate_controls environment stable. We don\' want any leaks do we?
				if ( pressure > 1 )
				{
					ConsumeResource( "energy", (pressure - 1) * math.ceil( N( sbenvironment["size"] ) / maxsize ) * 2 * math.ceil( maxsize / 1024 ) );
				}
				if ( temperature < F( sbenvironment, "temperature" ) )
				{
					var dif = F( sbenvironment, "temperature" ) - temperature;
					dif = math.ceil( dif / 100 ); //Change temperature depending on the outside temperature, 5? difference does a lot less then 10000? difference
					sbenvironment["temperature"] = F( sbenvironment, "temperature" ) - dif;
				}
				else if ( temperature > F( sbenvironment, "temperature" ) )
				{
					var dif = temperature - F( sbenvironment, "temperature" );
					dif = math.ceil( dif / 100 );
					sbenvironment["temperature"] = F( sbenvironment, "temperature" ) + dif;
				}
				//Msg("Temperature: "..tostring(self.sbenvironment.temperature).."\n")
				if ( F( sbenvironment, "temperature" ) < 283 )
				{
					//Msg("Heating up?\n")
				if ( (N( sbenvironment["temperature"] ) + 60 <= 308) )
				{
					ConsumeResource( "energy", math.ceil( N( sbenvironment["size"] ) / maxsize ) * 24 * math.ceil( maxsize / 1024 ) );
					energy = N( GetResourceAmount( "energy" ) );
					if ( (energy > math.ceil( N( sbenvironment["size"] ) / maxsize ) * 60 * math.ceil( maxsize / 1024 )) )
					{
						//Msg("Enough energy\n")
						sbenvironment["temperature"] = N( sbenvironment["temperature"] ) + 60;
						ConsumeResource( "energy", math.ceil( N( sbenvironment["size"] ) / maxsize ) * 60 * math.ceil( maxsize / 1024 ) );
					}
					else
					{
						//Msg("not Enough energy\n")
						sbenvironment["temperature"] = N( sbenvironment["temperature"] ) + math.ceil( (energy / math.ceil( N( sbenvironment["size"] ) / maxsize ) * 60 * math.ceil( maxsize / 1024 )) * 60 );
						ConsumeResource( "energy", energy );
					}
				}
				else if ( (N( sbenvironment["temperature"] ) + 30 <= 308) )
				{
					ConsumeResource( "energy", math.ceil( N( sbenvironment["size"] ) / maxsize ) * 12 * math.ceil( maxsize / 1024 ) );
					energy = N( GetResourceAmount( "energy" ) );
					if ( (energy > math.ceil( N( sbenvironment["size"] ) / maxsize ) * 30 * math.ceil( maxsize / 1024 )) )
					{
						//Msg("Enough energy\n")
						sbenvironment["temperature"] = N( sbenvironment["temperature"] ) + 30;
						ConsumeResource( "energy", math.ceil( N( sbenvironment["size"] ) / maxsize ) * 30 * math.ceil( maxsize / 1024 ) );
					}
					else
					{
						//Msg("not Enough energy\n")
						sbenvironment["temperature"] = N( sbenvironment["temperature"] ) + math.ceil( (energy / math.ceil( N( sbenvironment["size"] ) / maxsize ) * 30 * math.ceil( maxsize / 1024 )) * 30 );
						ConsumeResource( "energy", energy );
					}
				}
				else if ( (N( sbenvironment["temperature"] ) + 15 <= 308) )
				{
					ConsumeResource( "energy", math.ceil( N( sbenvironment["size"] ) / maxsize ) * 6 * math.ceil( maxsize / 1024 ) );
					energy = N( GetResourceAmount( "energy" ) );
					if ( (energy > math.ceil( N( sbenvironment["size"] ) / maxsize ) * 15 * math.ceil( maxsize / 1024 )) )
					{
						//Msg("Enough energy\n")
						sbenvironment["temperature"] = N( sbenvironment["temperature"] ) + 15;
						ConsumeResource( "energy", math.ceil( N( sbenvironment["size"] ) / maxsize ) * 15 * math.ceil( maxsize / 1024 ) );
					}
					else
					{
						//Msg("not Enough energy\n")
						sbenvironment["temperature"] = N( sbenvironment["temperature"] ) + math.ceil( (energy / math.ceil( N( sbenvironment["size"] ) / maxsize ) * 15 * math.ceil( maxsize / 1024 )) * 15 );
						ConsumeResource( "energy", energy );
					}
				}
				else
				{
					ConsumeResource( "energy", math.ceil( N( sbenvironment["size"] ) / maxsize ) * 2 * math.ceil( maxsize / 1024 ) );
					energy = N( GetResourceAmount( "energy" ) );
					if ( (energy > math.ceil( N( sbenvironment["size"] ) / maxsize ) * 5 * math.ceil( maxsize / 1024 )) )
					{
						//Msg("Enough energy\n")
						sbenvironment["temperature"] = N( sbenvironment["temperature"] ) + 5;
						ConsumeResource( "energy", math.ceil( N( sbenvironment["size"] ) / maxsize ) * 5 * math.ceil( maxsize / 1024 ) );
					}
					else
					{
						//Msg("not Enough energy\n")
						sbenvironment["temperature"] = N( sbenvironment["temperature"] ) + math.ceil( (energy / math.ceil( N( sbenvironment["size"] ) / maxsize ) * 5 * math.ceil( maxsize / 1024 )) * 5 );
						ConsumeResource( "energy", energy );
					}
				}
				}
				else if ( F( sbenvironment, "temperature" ) > 308 )
				{
				if ( (N( sbenvironment["temperature"] ) - 60 >= 283) )
				{
					ConsumeResource( "energy", math.ceil( N( sbenvironment["size"] ) / maxsize ) * 24 * math.ceil( maxsize / 1024 ) );
					if ( (coolant2 > math.ceil( N( sbenvironment["size"] ) / maxsize ) * 12 * math.ceil( maxsize / 1024 )) )
					{
						sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - 60;
						ConsumeResource( "nitrogen", math.ceil( N( sbenvironment["size"] ) / maxsize ) * 12 * math.ceil( maxsize / 1024 ) );
					}
					else if ( (coolant > math.ceil( N( sbenvironment["size"] ) / maxsize ) * 60 * math.ceil( maxsize / 1024 )) )
					{
						sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - 60;
						ConsumeResource( "water", math.ceil( N( sbenvironment["size"] ) / maxsize ) * 60 * math.ceil( maxsize / 1024 ) );
					}
					else
					{
						if ( (coolant2 > 0) )
						{
							sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - math.ceil( (coolant2 / math.ceil( N( sbenvironment["size"] ) / maxsize ) * 12 * math.ceil( maxsize / 1024 )) * 60 );
							ConsumeResource( "nitrogen", coolant2 );
						}
						else if ( (coolant > 0) )
						{
							sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - math.ceil( (coolant / math.ceil( N( sbenvironment["size"] ) / maxsize ) * 60 * math.ceil( maxsize / 1024 )) * 60 );
							ConsumeResource( "water", coolant );
						}
					}
				}
				else if ( (N( sbenvironment["temperature"] ) - 30 >= 283) )
				{
					ConsumeResource( "energy", math.ceil( N( sbenvironment["size"] ) / maxsize ) * 12 * math.ceil( maxsize / 1024 ) );
					if ( (coolant2 > math.ceil( N( sbenvironment["size"] ) / maxsize ) * 6 * math.ceil( maxsize / 1024 )) )
					{
						sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - 30;
						ConsumeResource( "nitrogen", math.ceil( N( sbenvironment["size"] ) / maxsize ) * 6 * math.ceil( maxsize / 1024 ) );
					}
					else if ( (coolant > math.ceil( N( sbenvironment["size"] ) / maxsize ) * 30 * math.ceil( maxsize / 1024 )) )
					{
						sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - 30;
						ConsumeResource( "water", math.ceil( N( sbenvironment["size"] ) / maxsize ) * 30 * math.ceil( maxsize / 1024 ) );
					}
					else
					{
						if ( (coolant2 > 0) )
						{
							sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - math.ceil( (coolant2 / math.ceil( N( sbenvironment["size"] ) / maxsize ) * 6 * math.ceil( maxsize / 1024 )) * 30 );
							ConsumeResource( "nitrogen", coolant2 );
						}
						else if ( (coolant > 0) )
						{
							sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - math.ceil( (coolant / math.ceil( N( sbenvironment["size"] ) / maxsize ) * 30 * math.ceil( maxsize / 1024 )) * 30 );
							ConsumeResource( "water", coolant );
						}
					}
				}
				else if ( (N( sbenvironment["temperature"] ) - 15 >= 283) )
				{
					ConsumeResource( "energy", math.ceil( N( sbenvironment["size"] ) / maxsize ) * 6 * math.ceil( maxsize / 1024 ) );
					if ( (coolant2 > math.ceil( N( sbenvironment["size"] ) / maxsize ) * 3 * math.ceil( maxsize / 1024 )) )
					{
						sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - 15;
						ConsumeResource( "nitrogen", math.ceil( N( sbenvironment["size"] ) / maxsize ) * 3 * math.ceil( maxsize / 1024 ) );
					}
					else if ( (coolant > math.ceil( N( sbenvironment["size"] ) / maxsize ) * 15 * math.ceil( maxsize / 1024 )) )
					{
						sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - 15;
						ConsumeResource( "water", math.ceil( N( sbenvironment["size"] ) / maxsize ) * 15 * math.ceil( maxsize / 1024 ) );
					}
					else
					{
						if ( (coolant2 > 0) )
						{
							sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - math.ceil( (coolant2 / math.ceil( N( sbenvironment["size"] ) / maxsize ) * 3 * math.ceil( maxsize / 1024 )) * 15 );
							ConsumeResource( "nitrogen", coolant2 );
						}
						else if ( (coolant > 0) )
						{
							sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - math.ceil( (coolant / math.ceil( N( sbenvironment["size"] ) / maxsize ) * 15 * math.ceil( maxsize / 1024 )) * 15 );
							ConsumeResource( "water", coolant );
						}
					}
				}
				else
				{
					ConsumeResource( "energy", math.ceil( N( sbenvironment["size"] ) / maxsize ) * 2 * math.ceil( maxsize / 1024 ) );
					if ( (coolant2 > math.ceil( N( sbenvironment["size"] ) / maxsize ) * 1 * math.ceil( maxsize / 1024 )) )
					{
						sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - 5;
						ConsumeResource( "nitrogen", math.ceil( N( sbenvironment["size"] ) / maxsize ) * 1 * math.ceil( maxsize / 1024 ) );
					}
					else if ( (coolant > math.ceil( N( sbenvironment["size"] ) / maxsize ) * 5 * math.ceil( maxsize / 1024 )) )
					{
						sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - 5;
						ConsumeResource( "water", math.ceil( N( sbenvironment["size"] ) / maxsize ) * 5 * math.ceil( maxsize / 1024 ) );
					}
					else
					{
						if ( (coolant2 > 0) )
						{
							sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - math.ceil( (coolant2 / math.ceil( N( sbenvironment["size"] ) / maxsize ) * 1 * math.ceil( maxsize / 1024 )) * 5 );
							ConsumeResource( "nitrogen", coolant2 );
						}
						else if ( (coolant > 0) )
						{
							sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - math.ceil( (coolant / math.ceil( N( sbenvironment["size"] ) / maxsize ) * 5 * math.ceil( maxsize / 1024 )) * 5 );
							ConsumeResource( "water", coolant );
						}
					}
				}
				}
			}
		}
		if ( WireAddon )
		{
			Wire_TriggerOutput( this, "Oxygen-Level", GetO2Percentage() );
			Wire_TriggerOutput( this, "Temperature", N( sbenvironment["temperature"] ) );
			Wire_TriggerOutput( this, "Gravity", N( sbenvironment["gravity"] ) );
		}
	}

	public override bool Think()
	{
		base.Think(); // self.BaseClass.Think(self)
		Climate_Control();
		NextThink( CurTime() + 1 );
		return true;
	}

	static readonly HashSet<string> OwnMethods = new() { "TurnOn", "TurnOff", "Damage", "Destruct", "Climate_Control" };

	public override bool HasMethod( string name ) => OwnMethods.Contains( name ) || base.HasMethod( name );

	public override object? Call( string name, params object?[] args )
	{
		switch ( name )
		{
			case "TurnOn": TurnOn( Arg( args, 1 ) as Entity ); return null;
			case "TurnOff": TurnOff( Arg( args, 1 ) as Entity ); return null;
			case "Damage": Damage(); return null;
			case "Destruct": Destruct(); return null;
			case "Climate_Control": Climate_Control(); return null;
		}
		return base.Call( name, args );
	}
}
