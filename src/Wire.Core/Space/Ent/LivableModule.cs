using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>
/// sources/spacebuild_sbep/lua/entities/livable_module/shared.lua, init.lua and cl_init.lua: the SBEP Habitable module
/// (ENT.Base = "base_sb_environment"). cl_init.lua is only include('shared.lua').
/// </summary>
public class LivableModule : BaseSbEnvironment
{
	protected RD RDAddon => (RD)CAF2.Of( World.Wire ).GetAddon( "Resource Distribution" )!;
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_sb_environment"
	// ENT.PrintName = "SBEP Habitable module"
	// ENT.Spawnable = false
	// ENT.AdminSpawnable = false
	static LivableModule()
	{
		list.Set( "LSEntOverlayText", "livable_module", new Dictionary<string, object?> { ["HasOOO"] = true, ["resnames"] = new List<object?> { "oxygen", "energy", "water", "nitrogen" } } );
		util.PrecacheSound( "apc_engine_start" );
		util.PrecacheSound( "apc_engine_stop" );
		util.PrecacheSound( "common/warning.wav" );
	}
	public LivableModule() { PrintName = "SBEP Habitable module"; }

	// util.PrecacheSound(...): in the static constructor, as the Lua runs them when the file loads

	public int damaged;
	public double currentsize, maxsize, maxO2Level;
	public string? WireDebugName;

	// self.energy, self.air, self.coolant, self.coolant2 (fields of the entity table; self.air is not sbenvironment.air)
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
		currentsize = BoundingRadius();
		maxsize = BoundingRadius();
		maxO2Level = 100;
		if ( WireAddon )
		{
			WireDebugName = PrintName;
			this["Inputs"] = Wire_CreateInputs( this, new[] { "On", "Gravity", "Max O2 level" } );
			this["Outputs"] = Wire_CreateOutputs( this, new[] { "On", "Oxygen-Level", "Temperature", "Gravity", "Damaged" } );
		}
		else
		{
			this["Inputs"] = new List<Dictionary<string, object?>> { new() { ["Name"] = "On" }, new() { ["Name"] = "Radius" }, new() { ["Name"] = "Gravity" }, new() { ["Name"] = "Max O2 level" } };
		}
		RDAddon.RegisterNonStorageDevice( this ); // CAF.GetAddon("Resource Distribution").RegisterNonStorageDevice(self)
	}

	public virtual void TurnOn( Entity? caller = null )
	{
		if ( ActiveIs( 0 ) )
		{
			EmitSound( "apc_engine_start" );
			this["Active"] = 1.0;
			UpdateSize( sbenvironment["size"], currentsize ); //We turn the forcefield that contains the environment on
			if ( T( environment ) && !T( SB.Call( environment, "IsSpace" ) ) ) //Fill the environment with air if the surounding environment has o2, replace with CO2
			{
				air["o2"] = F( air, "o2" ) + N( SB.Call( environment, "Convert", 0.0, -1.0, math.Round( F( air, "max" ) / 18 ) ) );
			}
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

	public override void PreEntityCopy()
	{
		var LivableModule = new Dictionary<string, object?>();
		LivableModule["Active"] = this["Active"];
		LivableModule["damaged"] = (double)damaged;
		if ( WireAddon )
		{
			// duplicator.StoreEntityModifier(self,"WireDupeInfo",WireLib.BuildDupeInfo(self.Entity))
			// GAP: WireLib.BuildDupeInfo works on the engine entities of the wire layer; an entity of the shim has no wire ports, so there is none.
		}
		duplicator.StoreEntityModifier( this, "livable_module", LivableModule );
	}

	public override void PostEntityPaste( Entity? ply, Entity ent, object? createdEnts )
	{
		if ( WireAddon )
		{
			var emods = ent.EntityMods;
			if ( emods != null && emods.ContainsKey( "WireDupeInfo" ) && emods["WireDupeInfo"] != null )
			{
				// WireLib.ApplyDupeInfo(ply, ent, emods.WireDupeInfo, function(id) return createdEnts[id] end)
				// GAP: see PreEntityCopy.
			}
		}
	}

	/// <summary>function MakeLivableModule( Player, Data ); duplicator.RegisterEntityClass( "livable_module", MakeLivableModule, "Data" ) is the shim's duplicator (not registered: there is none for classes).</summary>
	public static Entity MakeLivableModule( Entity Player, Dictionary<string, object?> Data )
	{
		var ent = GmodWorld.Current.Create( (string)Data["Class"]! );
		// duplicator.DoGeneric( ent, Data ): GAP, the generic position/model of the dupe is applied by the engine layer
		ent.Spawn();
		// duplicator.DoGenericPhysics( ent, Player, Data ): GAP, as above
		ent.SetPlayer( Player );
		var mod = (Dictionary<string, object?>)((Dictionary<string, object?>)Data["EntityMods"]!)["livable_module"]!;
		((LivableModule)ent).damaged = (int)N( mod["damaged"] );
		// if CPPI then ent:CPPISetOwner(Player) end: CPPI is false in S&box
		if ( Lua.RawEq( mod["Active"], 1.0 ) )
		{
			((LivableModule)ent).TurnOn();
		}
		return ent;
	}

	// function ENT:CreateEnvironment and function ENT:UpdateSize are inside --[[ ]] in init.lua: base_sb_environment's are used.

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
			if ( energy == 0 || energy < 3 * math.ceil( maxsize / 1024 ) ) //Don't have enough power to keep the controler\'s think process running, shut it all down
			{
				TurnOff();
				return;
				//Msg("Turning of\n")
			}
			else
			{
				selfair = N( GetResourceAmount( "oxygen" ) );
				coolant = N( GetResourceAmount( "water" ) );
				coolant2 = N( GetResourceAmount( "nitrogen" ) );
				energy = N( GetResourceAmount( "energy" ) );
				//First let check our air supply and try to stabilize it if we got oxygen left in storage at a rate of 10 oxygen per second
				if ( F( air, "o2" ) < F( air, "max" ) * (maxO2Level / 100) )
				{
					//We need some energy to fire the pump!
					var energyneeded = 5 * math.ceil( maxsize / 1024 );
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
					var airamount = math.ceil( 1500 * mul );
					if ( selfair < airamount ) airamount = selfair;
					if ( F( air, "co2" ) > 0 )
					{
						var actual = Convert( 1.0, 0.0, airamount );
						ConsumeResource( "oxygen", actual );
						SupplyResource( "carbon dioxide", actual );
					}
					else if ( F( air, "n" ) > 0 )
					{
						var actual = Convert( 2.0, 0.0, airamount );
						ConsumeResource( "oxygen", actual );
						SupplyResource( "nitrogen", actual );
					}
					else if ( F( air, "h" ) > 0 )
					{
						var actual = Convert( 3.0, 0.0, airamount );
						ConsumeResource( "oxygen", actual );
						SupplyResource( "hydrogen", actual );
					}
					else
					{
						ConsumeResource( "oxygen", airamount );
						air["o2"] = F( air, "o2" ) + airamount;
					}
				}
				else if ( F( air, "o2" ) > F( air, "max" ) )
				{
					var tmp = F( air, "o2" ) - F( air, "max" );
					SupplyResource( "oxygen", tmp );
				}
				//Now let's check the pressure, if pressure is larger then 1 then we need some more power to keep the climate_controls environment stable. We don\' want any leaks do we?
				if ( pressure > 1 )
				{
					ConsumeResource( "energy", (pressure - 1) * 2 * math.ceil( maxsize / 1024 ) );
				}
				if ( temperature < N( sbenvironment["temperature"] ) )
				{
					var dif = N( sbenvironment["temperature"] ) - temperature;
					dif = math.ceil( dif / 100 ); //Change temperature depending on the outside temperature, 5 degrees difference does a lot less then 10000 degrees difference
					sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - dif;
				}
				else if ( temperature > N( sbenvironment["temperature"] ) )
				{
					var dif = temperature - N( sbenvironment["temperature"] );
					dif = math.ceil( dif / 100 );
					sbenvironment["temperature"] = N( sbenvironment["temperature"] ) + dif;
				}
				//Msg("Temperature: "..tostring(self.sbenvironment.temperature).."\n")
				if ( N( sbenvironment["temperature"] ) < 288 )
				{
					//Msg("Heating up?\n")
					if ( N( sbenvironment["temperature"] ) + 60 <= 303 )
					{
						ConsumeResource( "energy", 24 * math.ceil( maxsize / 1024 ) );
						energy = N( GetResourceAmount( "energy" ) );
						if ( energy > 60 * math.ceil( maxsize / 1024 ) )
						{
							//Msg("Enough energy\n")
							sbenvironment["temperature"] = N( sbenvironment["temperature"] ) + 60;
							ConsumeResource( "energy", 60 * math.ceil( maxsize / 1024 ) );
						}
						else
						{
							//Msg("not Enough energy\n")
							sbenvironment["temperature"] = N( sbenvironment["temperature"] ) + math.ceil( (energy / 60 * math.ceil( maxsize / 1024 )) * 60 );
							ConsumeResource( "energy", energy );
						}
					}
					else if ( N( sbenvironment["temperature"] ) + 30 <= 303 )
					{
						ConsumeResource( "energy", 12 * math.ceil( maxsize / 1024 ) );
						energy = N( GetResourceAmount( "energy" ) );
						if ( energy > 30 * math.ceil( maxsize / 1024 ) )
						{
							//Msg("Enough energy\n")
							sbenvironment["temperature"] = N( sbenvironment["temperature"] ) + 30;
							ConsumeResource( "energy", 30 * math.ceil( maxsize / 1024 ) );
						}
						else
						{
							//Msg("not Enough energy\n")
							sbenvironment["temperature"] = N( sbenvironment["temperature"] ) + math.ceil( (energy / 30 * math.ceil( maxsize / 1024 )) * 30 );
							ConsumeResource( "energy", energy );
						}
					}
					else if ( N( sbenvironment["temperature"] ) + 15 <= 303 )
					{
						ConsumeResource( "energy", 6 * math.ceil( maxsize / 1024 ) );
						energy = N( GetResourceAmount( "energy" ) );
						if ( energy > 15 * math.ceil( maxsize / 1024 ) )
						{
							//Msg("Enough energy\n")
							sbenvironment["temperature"] = N( sbenvironment["temperature"] ) + 15;
							ConsumeResource( "energy", 15 * math.ceil( maxsize / 1024 ) );
						}
						else
						{
							//Msg("not Enough energy\n")
							sbenvironment["temperature"] = N( sbenvironment["temperature"] ) + math.ceil( (energy / 15 * math.ceil( maxsize / 1024 )) * 15 );
							ConsumeResource( "energy", energy );
						}
					}
					else
					{
						ConsumeResource( "energy", 2 * math.ceil( maxsize / 1024 ) );
						energy = N( GetResourceAmount( "energy" ) );
						if ( energy > 5 * math.ceil( maxsize / 1024 ) )
						{
							//Msg("Enough energy\n")
							sbenvironment["temperature"] = N( sbenvironment["temperature"] ) + 5;
							ConsumeResource( "energy", 5 * math.ceil( maxsize / 1024 ) );
						}
						else
						{
							//Msg("not Enough energy\n")
							sbenvironment["temperature"] = N( sbenvironment["temperature"] ) + math.ceil( (energy / 5 * math.ceil( maxsize / 1024 )) * 5 );
							ConsumeResource( "energy", energy );
						}
					}
				}
				else if ( N( sbenvironment["temperature"] ) > 303 )
				{
					if ( N( sbenvironment["temperature"] ) - 60 >= 288 )
					{
						ConsumeResource( "energy", 24 * math.ceil( maxsize / 1024 ) );
						if ( coolant2 > 12 * math.ceil( maxsize / 1024 ) )
						{
							sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - 60;
							ConsumeResource( "nitrogen", 12 * math.ceil( maxsize / 1024 ) );
						}
						else if ( coolant > 60 * math.ceil( maxsize / 1024 ) )
						{
							sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - 60;
							ConsumeResource( "water", 60 * math.ceil( maxsize / 1024 ) );
						}
						else
						{
							if ( coolant2 > 0 )
							{
								sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - math.ceil( (coolant2 / 12 * math.ceil( maxsize / 1024 )) * 60 );
								ConsumeResource( "nitrogen", coolant2 );
							}
							else if ( coolant > 0 )
							{
								sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - math.ceil( (coolant / 60 * math.ceil( maxsize / 1024 )) * 60 );
								ConsumeResource( "water", coolant );
							}
						}
					}
					else if ( N( sbenvironment["temperature"] ) - 30 >= 288 )
					{
						ConsumeResource( "energy", 12 * math.ceil( maxsize / 1024 ) );
						if ( coolant2 > 6 * math.ceil( maxsize / 1024 ) )
						{
							sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - 30;
							ConsumeResource( "nitrogen", 6 * math.ceil( maxsize / 1024 ) );
						}
						else if ( coolant > 30 * math.ceil( maxsize / 1024 ) )
						{
							sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - 30;
							ConsumeResource( "water", 30 * math.ceil( maxsize / 1024 ) );
						}
						else
						{
							if ( coolant2 > 0 )
							{
								sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - math.ceil( (coolant2 / 6 * math.ceil( maxsize / 1024 )) * 30 );
								ConsumeResource( "nitrogen", coolant2 );
							}
							else if ( coolant > 0 )
							{
								sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - math.ceil( (coolant / 30 * math.ceil( maxsize / 1024 )) * 30 );
								ConsumeResource( "water", coolant );
							}
						}
					}
					else if ( N( sbenvironment["temperature"] ) - 15 >= 288 )
					{
						ConsumeResource( "energy", 6 * math.ceil( maxsize / 1024 ) );
						if ( coolant2 > 3 * math.ceil( maxsize / 1024 ) )
						{
							sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - 15;
							ConsumeResource( "nitrogen", 3 * math.ceil( maxsize / 1024 ) );
						}
						else if ( coolant > 15 * math.ceil( maxsize / 1024 ) )
						{
							sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - 15;
							ConsumeResource( "water", 15 * math.ceil( maxsize / 1024 ) );
						}
						else
						{
							if ( coolant2 > 0 )
							{
								sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - math.ceil( (coolant2 / 3 * math.ceil( maxsize / 1024 )) * 15 );
								ConsumeResource( "nitrogen", coolant2 );
							}
							else if ( coolant > 0 )
							{
								sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - math.ceil( (coolant / 15 * math.ceil( maxsize / 1024 )) * 15 );
								ConsumeResource( "water", coolant );
							}
						}
					}
					else
					{
						ConsumeResource( "energy", 2 * math.ceil( maxsize / 1024 ) );
						if ( coolant2 > 1 * math.ceil( maxsize / 1024 ) )
						{
							sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - 5;
							ConsumeResource( "nitrogen", 1 * math.ceil( maxsize / 1024 ) );
						}
						else if ( coolant > 5 * math.ceil( maxsize / 1024 ) )
						{
							sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - 5;
							ConsumeResource( "water", 5 * math.ceil( maxsize / 1024 ) );
						}
						else
						{
							if ( coolant2 > 0 )
							{
								sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - math.ceil( (coolant2 / 1 * math.ceil( maxsize / 1024 )) * 5 );
								ConsumeResource( "nitrogen", coolant2 );
							}
							else if ( coolant > 0 )
							{
								sbenvironment["temperature"] = N( sbenvironment["temperature"] ) - math.ceil( (coolant / 5 * math.ceil( maxsize / 1024 )) * 5 );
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
			Wire_TriggerOutput( this, "Damaged", (double)damaged );
		}
	}

	public override bool Think()
	{
		base.Think(); // self.BaseClass.Think(self)
		Climate_Control();
		NextThink( CurTime() + 1 );
		return true;
	}

	// function ENT:OnEnvironment is inside --[[ ]] in init.lua.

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
