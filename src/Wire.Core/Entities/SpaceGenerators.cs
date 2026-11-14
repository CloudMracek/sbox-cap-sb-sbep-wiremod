using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Space;

namespace Wire.Entities;

/// <summary>
/// The shared shell of the life support generators with overdrive: On/Overdrive/Mute/Multiplier inputs, the idle and
/// overdrive sounds, damage that may switch the device off, and a 1 s Think that runs <see cref="Proc"/> while active.
/// </summary>
public abstract class OdGenerator : RdDevice
{
	public int Overdrive, Damaged;
	public double LastUsed;
	public int Mute;
	/// <summary>self.Multiplier, the wire input (not the volume multiplier of GetMultiplier).</summary>
	public double WireMul = 1;

	protected OdGenerator( WireWorld w, string[] outputs ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "On", "Overdrive", "Mute", "Multiplier" } );
		WireLib.CreateOutputs( this, outputs, outputs.Select( _ => "NORMAL" ).ToArray() );
	}

	/// <summary>Work done once a second while active.</summary>
	protected abstract void Proc();
	protected virtual bool OverdriveDamages => Overdrive == 1;

	public override void TurnOn()
	{
		if ( Active == 0 )
		{
			if ( Mute == 0 ) Sound( "Airboat_engine_idle" );
			Active = 1;
			Out( "On", Active );
			OOO = 1;
		}
		else if ( Overdrive == 0 ) TurnOnOverdrive();
	}

	public override void TurnOff()
	{
		if ( Active == 1 )
		{
			if ( Mute == 0 ) { Sounds.Add( "stop:Airboat_engine_idle" ); Sound( "Airboat_engine_stop" ); }
			Active = 0;
			Overdrive = 0;
			Out( "On", Active );
			OOO = 0;
		}
	}

	public void TurnOnOverdrive()
	{
		if ( Active == 1 )
		{
			if ( Mute == 0 ) { Sound( "Airboat_engine_idle" ); Sound( "apc_engine_start" ); }
			OOO = 2;
			Overdrive = 1;
			Out( "Overdrive", Overdrive );
		}
	}

	public void TurnOffOverdrive()
	{
		if ( Active == 1 && Overdrive == 1 )
		{
			if ( Mute == 0 ) Sound( "Airboat_engine_idle" );
			OOO = 1;
			Overdrive = 0;
			Out( "Overdrive", Overdrive );
		}
	}

	public override void SetActive( double? value, IGamePlayer? caller = null )
	{
		if ( value != null )
		{
			if ( value != 0 && Active == 0 ) TurnOn();
			else if ( value == 0 && Active == 1 ) TurnOff();
		}
		else if ( Active == 0 ) { LastUsed = World.CurTime; TurnOn(); }
		else if ( World.CurTime - LastUsed < 2 && Overdrive == 0 ) TurnOnOverdrive();
		else { Overdrive = 0; TurnOff(); }
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		var v = value is double d ? d : 0;
		switch ( name )
		{
			case "On": SetActive( v ); break;
			case "Overdrive": if ( v > 0 ) TurnOnOverdrive(); else TurnOffOverdrive(); break;
			case "Mute": Mute = v > 0 ? 1 : 0; break;
			case "Multiplier": WireMul = v > 0 ? v : 1; break;
		}
	}

	public override void Damage()
	{
		if ( Damaged == 0 ) Damaged = 1;
		if ( Active == 1 && Rand( 1, 10 ) <= 4 ) TurnOff();
	}

	public override void Repair() { base.Repair(); Damaged = 0; }

	/// <summary>The overdrive wear: LS.DamageLS(self, math.random(2, 3)).</summary>
	protected void Wear() => DamageLS( Rand( 2, 3 ) );

	public override bool Think()
	{
		if ( Active == 1 ) Proc();
		return base.Think();
	}

	protected static double Ceil( double v ) => Math.Ceiling( v );
	protected static double Rnd( double v ) => Wire.Gmod.math.Round( v );
	protected double Od => Overdrive;
}

public sealed class GeneratorGas : OdGenerator
{
	public override string ClassName => "generator_gas";
	public override string PrintName => "Gas Compressor";
	/// <summary>caf.custom.resource: oxygen, carbon dioxide, hydrogen or nitrogen.</summary>
	public string Resource = "oxygen";
	public GeneratorGas( WireWorld w ) : base( w, new[] { "On", "Overdrive", "EnergyUsage", "GasProduction" } ) { }

	public override bool Think()
	{
		if ( Active == 1 )
		{
			if ( WaterLevel > 1 ) { SetColour( 50 ); TurnOff(); Destruct(); return base.Think(); }
		}
		return base.Think();
	}

	protected override void Proc()
	{
		double energy = GetResourceAmount( "energy" );
		double mul = 1;
		var env = Environment;
		if ( env.IsSpace || env.IsStar ) mul = 0;
		else if ( !env.IsPlanet ) mul = 0.5;
		double einc = Ceil( (10 + Od * 10) * GetMultiplier() ) * WireMul;
		Out( "EnergyUsage", Rnd( einc ) );
		if ( energy >= einc )
		{
			double ainc = Ceil( (80 + Od * 80) * mul * GetMultiplier() );
			if ( Overdrive == 1 ) { ainc *= 2; Wear(); }
			ConsumeResource( "energy", einc );
			if ( ainc > 0 )
			{
				ainc = ainc * GetMultiplier() * WireMul;
				Out( "GasProduction", Rnd( ainc ) );
				int id = Resource switch { "oxygen" => Gas.O2, "carbon dioxide" => Gas.Co2, "hydrogen" => Gas.H, "nitrogen" => Gas.N, _ => -2 };
				if ( id != -2 )
				{
					double usage = env.Convert( id, Gas.Empty, ainc );
					double left = SupplyResource( Resource, usage );
					env.Convert( Gas.Empty, id, left );
				}
				else SupplyResource( Resource, ainc );
			}
		}
		else TurnOff();
	}
}

public sealed class GeneratorGasO2hWater : OdGenerator
{
	public override string ClassName => "generator_gas_o2h_water";
	public override string PrintName => "Water Air Extractor";
	public GeneratorGasO2hWater( WireWorld w ) : base( w, new[] { "On", "Overdrive", "EnergyUsage", "WaterUsage", "OxygenProduction", "HydrogenProduction" } ) { }

	protected override void Proc()
	{
		double energy = GetResourceAmount( "energy" ), water = GetResourceAmount( "water" );
		double einc = Rnd( (150 + Od * 150) * GetMultiplier() ) * WireMul;
		double winc = Rnd( (500 + Od * 500) * GetMultiplier() ) * WireMul;
		if ( energy >= einc && water >= winc )
		{
			if ( Overdrive == 1 ) Wear();
			ConsumeResource( "energy", einc ); Out( "EnergyUsage", einc );
			ConsumeResource( "water", winc ); Out( "WaterUsage", winc );
			winc = Rnd( winc * 1 );
			double o2 = Rnd( winc / 2 );
			double leftO2 = SupplyResource( "oxygen", o2 );
			Out( "OxygenProduction", o2 );
			double h = winc * 2;
			double leftH = SupplyResource( "hydrogen", h );
			Out( "HydrogenProduction", h );
			var env = Environment;
			env.Convert( Gas.Empty, Gas.O2, leftO2 );
			env.Convert( Gas.Empty, Gas.H, leftH );
		}
		else TurnOff();
	}
}

public sealed class GeneratorGasSteam : OdGenerator
{
	public override string ClassName => "generator_gas_steam";
	public override string PrintName => "Water Heater";
	public int Time;
	public GeneratorGasSteam( WireWorld w ) : base( w, new[] { "On", "Overdrive", "EnergyUsage", "WaterUsage", "SteamProduction" } ) { }
	public override void Repair() { base.Repair(); }

	protected override void Proc()
	{
		double energy = GetResourceAmount( "energy" ), water = GetResourceAmount( "water" );
		double einc = Ceil( (100 + Od * 100) * GetMultiplier() ) * WireMul;
		Out( "EnergyUsage", einc );
		double winc0 = 10 + Od * 10;
		Out( "WaterUsage", winc0 );
		double winc = Ceil( winc0 * GetMultiplier() ) * WireMul;
		if ( Time > 5 - Od * 2 )
		{
			if ( energy >= einc && water >= winc )
			{
				if ( Overdrive == 1 ) Wear();
				ConsumeResource( "energy", einc );
				ConsumeResource( "water", winc );
				double steam = Ceil( (10 + Od * 10) * GetMultiplier() * WireMul );
				double left = SupplyResource( "steam", steam );
				Out( "SteamProduction", steam );
				if ( left > 0 )
				{
					var env = Environment;
					env.Convert( Gas.Empty, Gas.H, left * 2 );
					env.Convert( Gas.Empty, Gas.O2, Rnd( left / 2 ) );
				}
			}
			else TurnOff();
		}
		else
		{
			if ( Overdrive == 1 ) Wear();
			Time++;
			ConsumeResource( "energy", einc );
			ConsumeResource( "water", winc );
		}
	}
}

public sealed class GeneratorLiquidHvywater : OdGenerator
{
	public override string ClassName => "generator_liquid_hvywater";
	public override string PrintName => "Heavy Water Electrolyzer";
	public GeneratorLiquidHvywater( WireWorld w ) : base( w, new[] { "On", "Overdrive", "WaterUsage", "EnergyUsage", "HeavyWaterProduction" } ) { }

	protected override void Proc()
	{
		double energy = GetResourceAmount( "energy" ), water = GetResourceAmount( "water" );
		double einc = Ceil( (200 + Od * 200 * 3) * GetMultiplier() ) * WireMul;
		Out( "EnergyUsage", Rnd( einc ) );
		double winc = Ceil( (400 + Od * 400 * 3) * GetMultiplier() ) * WireMul;
		Out( "WaterUsage", Rnd( winc ) );
		if ( energy >= einc && water >= winc )
		{
			if ( Overdrive == 1 ) Wear();
			ConsumeResource( "energy", einc );
			ConsumeResource( "water", winc );
			double hw = Ceil( 4 * GetMultiplier() ) * WireMul * (1 + Od * 2);
			SupplyResource( "heavy water", hw );
			Out( "HeavyWaterProduction", hw );
		}
		else TurnOff();
	}
}

public sealed class GeneratorLiquidNitrogen : OdGenerator
{
	public override string ClassName => "generator_liquid_nitrogen";
	public override string PrintName => "Liquid Nitrogen Generator";
	public GeneratorLiquidNitrogen( WireWorld w ) : base( w, new[] { "On", "Overdrive", "EnergyUsage", "NitrogenUsage", "LiquidNitrogenProduction" } ) { }

	protected override void Proc()
	{
		double energy = GetResourceAmount( "energy" ), nitrogen = GetResourceAmount( "nitrogen" );
		double einc = Ceil( (450 + Od * 450) * GetMultiplier() ) * WireMul;
		Out( "EnergyUsage", Rnd( einc ) );
		double winc = Ceil( (60 + Od * 60) * GetMultiplier() ) * WireMul;
		Out( "NitrogenUsage", Rnd( winc ) );
		if ( energy >= einc && nitrogen >= winc )
		{
			if ( Overdrive > 0 ) Wear();
			ConsumeResource( "energy", einc );
			ConsumeResource( "nitrogen", winc );
			double ln = Ceil( (45 + Od * 45) * GetMultiplier() ) * WireMul;
			SupplyResource( "liquid nitrogen", ln );
			Out( "LiquidNitrogenProduction", Rnd( ln ) );
		}
		else TurnOff();
	}
}

/// <summary>generator_liquid_water: the water pump; thinks every 0.1 s and works on every tenth.</summary>
public sealed class GeneratorLiquidWater : OdGenerator
{
	public override string ClassName => "generator_liquid_water";
	public override string PrintName => "Water Pump";
	public int ThinkCount;
	public GeneratorLiquidWater( WireWorld w ) : base( w, new[] { "On", "Overdrive", "EnergyUsage", "WaterProduction" } ) { ThinkInterval = 0.1; }

	public override bool Think()
	{
		ThinkCount++;
		if ( ThinkCount == 10 ) { if ( Active == 1 ) Proc(); ThinkCount = 0; }
		NextThink( World.CurTime + 0.1 );
		return true;
	}

	protected override void Proc()
	{
		double energy = GetResourceAmount( "energy" );
		double einc = 10 + Od * 10 * 3;
		var env = Environment;
		double temp = env.GetTemperature( Pos );
		double water = WaterLevel2;
		einc = Ceil( einc * GetMultiplier() ) * WireMul;
		Out( "EnergyUsage", Rnd( einc ) );
		if ( water > 0 && energy >= einc && temp < 308 )
		{
			double winc = Ceil( 80 * (water / 3) ) * WireMul;
			if ( Overdrive == 1 ) { winc *= 3; Wear(); }
			winc = Ceil( winc * GetMultiplier() );
			ConsumeResource( "energy", einc );
			SupplyResource( "water", winc );
			Out( "WaterProduction", Rnd( winc ) );
		}
		else TurnOff();
	}
}

/// <summary>generator_liquid_water2: the hydrogen fuel cell.</summary>
public sealed class GeneratorLiquidWater2 : OdGenerator
{
	public override string ClassName => "generator_liquid_water2";
	public override string PrintName => "Hydrogen Fuel Cell";
	public GeneratorLiquidWater2( WireWorld w ) : base( w, new[] { "On", "Overdrive", "EnergyProduction", "HydrogenUsage", "OxygenUsage", "WaterProduction" } ) { }

	protected override void Proc()
	{
		double o2 = GetResourceAmount( "oxygen" ), h = GetResourceAmount( "hydrogen" );
		double einc = Rnd( (125 + Od * 125) * GetMultiplier() * WireMul );
		double winc = Rnd( (200 + Od * 200) * GetMultiplier() ) * WireMul;
		double cH = winc * 2, cO = Rnd( winc / 2 );
		if ( h >= cH && o2 >= cO )
		{
			if ( Overdrive == 1 ) Wear();
			ConsumeResource( "hydrogen", cH ); Out( "HydrogenUsage", cH );
			ConsumeResource( "oxygen", cO ); Out( "OxygenUsage", cO );
			einc = Rnd( einc );
			SupplyResource( "energy", einc ); Out( "EnergyProduction", einc );
			winc = Rnd( winc );
			SupplyResource( "water", winc ); Out( "WaterProduction", winc );
		}
		else TurnOff();
	}
}

public sealed class GeneratorRecyclerLiqNitrogen : OdGenerator
{
	public override string ClassName => "generator_recycler_liq_nitrogen";
	public override string PrintName => "Liquid Nitrogen Recycler";
	public GeneratorRecyclerLiqNitrogen( WireWorld w ) : base( w, new[] { "On", "Overdrive", "HotLiquidNitrogenUsage", "EnergyUsage", "LiquidNitrogenProduction" } ) { }

	protected override void Proc()
	{
		double energy = GetResourceAmount( "energy" ), water = GetResourceAmount( "water" ), nitrogen = GetResourceAmount( "nitrogen" );
		double einc = Ceil( (100 + Od * 100) * GetMultiplier() ) * WireMul;
		Out( "EnergyUsage", Rnd( einc ) );
		double winc = Ceil( (80 + Od * 80) * GetMultiplier() ) * WireMul;
		Out( "HotLiquidNitrogenUsage", Rnd( winc ) );
		if ( energy >= einc && water >= winc && nitrogen >= winc )
		{
			if ( Overdrive > 0 ) Wear();
			ConsumeResource( "energy", einc );
			ConsumeResource( "hot liquid nitrogen", winc );
			ConsumeResource( "liquid nitrogen", Ceil( (10 + Od * 10) * GetMultiplier() ) );
			SupplyResource( "liquid nitrogen", winc );
			Out( "LiquidNitrogenProduction", Rnd( winc ) );
		}
		else TurnOff();
	}
}

public sealed class GeneratorRecyclerNitrogen : OdGenerator
{
	public override string ClassName => "generator_recycler_nitrogen";
	public override string PrintName => "Nitrogen Recycler";
	public GeneratorRecyclerNitrogen( WireWorld w ) : base( w, new[] { "On", "Overdrive", "EnergyUsage", "LiquidNitrogenUsage", "NitrogenProduction", "WaterProduction" } ) { }

	protected override void Proc()
	{
		double energy = GetResourceAmount( "energy" ), ln = GetResourceAmount( "liquid nitrogen" );
		double einc = Ceil( (100 + Od * 100) * GetMultiplier() ) * WireMul;
		Out( "EnergyUsage", Rnd( einc ) );
		double winc = Ceil( (80 + Od * 80) * GetMultiplier() ) * WireMul;
		Out( "LiquidNitrogenUsage", Rnd( winc ) );
		if ( energy >= einc && ln >= winc )
		{
			if ( Overdrive > 0 ) Wear();
			ConsumeResource( "energy", einc );
			ConsumeResource( "liquid nitrogen", winc );
			double n = Ceil( (35 + Od * 35) * GetMultiplier() ) * WireMul;
			SupplyResource( "nitrogen", n ); Out( "NitrogenProduction", n );
			SupplyResource( "water", n ); Out( "WaterProduction", n );
		}
		else TurnOff();
	}
}

public sealed class GeneratorEnergySteamTurbine : OdGenerator
{
	public override string ClassName => "generator_energy_steam_turbine";
	public override string PrintName => "Steam Turbine";
	public GeneratorEnergySteamTurbine( WireWorld w ) : base( w, new[] { "On", "Overdrive", "SteamUsage", "EnergyProduction", "WaterProduction" } ) { }

	protected override void Proc()
	{
		double steam = GetResourceAmount( "steam" );
		double sinc = Ceil( (10 + Od * 10) * WireMul * GetMultiplier() );
		Out( "SteamUsage", Rnd( sinc ) );
		if ( steam >= sinc )
		{
			double einc = Ceil( (90 + Od * 90) * WireMul * GetMultiplier() );
			double winc = Ceil( (10 + Od * 10) * WireMul * GetMultiplier() );
			ConsumeResource( "steam", sinc );
			Out( "EnergyProduction", Rnd( einc ) );
			Out( "WaterProduction", Rnd( winc ) );
			SupplyResource( "energy", einc );
			SupplyResource( "water", winc );
		}
		else TurnOff();
	}
}
