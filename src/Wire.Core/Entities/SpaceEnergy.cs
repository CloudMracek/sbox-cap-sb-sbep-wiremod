using System;
using Wire.Space;

namespace Wire.Entities;

/// <summary>generator_energy_fusion: 5000 energy a second from water (and heavy water), going critical past 100000 stored energy.</summary>
public sealed class GeneratorEnergyFusion : RdDevice
{
	public override string ClassName => "generator_energy_fusion";
	public override string PrintName => "Fusion Reactor";
	public int Damaged, Critical, HwCount, Time;
	/// <summary>LS_AllowNukeEffect</summary>
	public bool AllowNukeEffect = true;
	public bool Nuked;

	public GeneratorEnergyFusion( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "On" } );
		WireLib.CreateOutputs( this, new[] { "On", "Output" }, new[] { "NORMAL", "NORMAL" } );
	}

	public override void TurnOn()
	{
		if ( Active == 0 ) { Active = 1; Sound( "k_lab.ambient_powergenerators" ); Sound( "ambient/machines/thumper_startup1.wav" ); Out( "On", 1 ); OOO = 1; }
	}
	public override void TurnOff()
	{
		if ( Active == 1 ) { Active = 0; Out( "On", 0 ); Out( "Output", 0 ); OOO = 0; }
	}
	public override void TriggerInput( string name, object value, OutputIterator? iter ) { if ( name == "On" ) SetActive( value is double d ? d : 0 ); }
	public override void Damage() { if ( Damaged == 0 ) Damaged = 1; }
	public override void Repair() { base.Repair(); Damaged = 0; Critical = 0; HwCount = 0; }

	public override void Destruct()
	{
		if ( GetResourceAmount( "energy" ) < 100000 || !AllowNukeEffect ) { base.Destruct(); return; }
		ConsumeResource( "energy", GetResourceAmount( "energy" ) );
		Nuked = true;
		var g = World.Game;
		g?.PlayEffect( "warpcore_breach", new GameEffect { Origin = Pos, Magnitude = 1, Scale = 23000 } );
		Remove();
	}

	void ExtractEnergy()
	{
		double inc = 5000;
		double coolant = Math.Ceiling( 45 * GetMultiplier() );
		if ( Critical == 1 )
		{
			int test = Rand( 1, 10 );
			if ( test <= 2 ) { Sound( "ambient/levels/labs/electric_explosion3.wav" ); inc = 0; }
			else if ( test <= 4 ) { Sound( "ambient/levels/labs/electric_explosion4.wav" ); inc = Math.Ceiling( inc / 4 ); }
			else if ( test <= 6 ) { Sound( "ambient/levels/labs/electric_explosion1.wav" ); inc = Math.Ceiling( inc / 2 ); }
		}
		double water = GetResourceAmount( "water" );
		if ( water < coolant )
		{
			DamageLS( Wire.Gmod.math.Round( 15 - 15 * (water / coolant) ) );
			if ( Critical == 0 )
			{
				if ( Time > 3 ) { Sound( "common/warning.wav" ); Time = 0; } else Time++;
			}
			else
			{
				if ( Time > 1 ) { Sound( "coast.siren_citizen" ); Time = 0; } else Time++;
			}
			if ( inc > 0 )
				inc = Math.Ceiling( inc / Rand( 12 - (int)Math.Ceiling( 8 * (water / coolant) ), 20 ) );
		}
		else
		{
			double consumed = ConsumeResource( "water", coolant );
			SupplyResource( "steam", Math.Ceiling( consumed * 0.92 ) );
			SupplyResource( "water", Math.Ceiling( consumed * 0.08 ) );
		}
		if ( GetResourceAmount( "heavy water" ) <= 0 )
		{
			if ( inc > 0 ) inc = Math.Ceiling( inc * (Rand( 20, 80 ) / 100.0) );
		}
		else
		{
			HwCount++;
			if ( HwCount >= 5 ) { ConsumeResource( "heavy water", Math.Ceiling( 1 * GetMultiplier() ) ); HwCount = 0; }
		}
		if ( inc > 0 )
		{
			inc = Math.Ceiling( inc * GetMultiplier() );
			SupplyResource( "energy", inc );
		}
		Out( "Output", inc );
	}

	void Leak()
	{
		if ( GetResourceAmount( "energy" ) >= 100000 ) { if ( Critical == 0 ) Critical = 1; }
		else if ( Critical == 1 ) Critical = 0;
		if ( Rand( 1, 10 ) <= 2 ) ConsumeResource( "heavy water", 1 );
	}

	public override bool Think()
	{
		if ( Active == 1 ) ExtractEnergy();
		if ( Damaged == 1 ) Leak();
		return base.Think();
	}
}

/// <summary>generator_energy_hydro: 100 energy a second scaled by how far it is submerged; works every tenth think of 0.1 s.</summary>
public sealed class GeneratorEnergyHydro : RdDevice
{
	public override string ClassName => "generator_energy_hydro";
	public override string PrintName => "Hydro Generator";
	public int Damaged, ThinkCount;
	public GeneratorEnergyHydro( WireWorld w ) : base( w ) { WireLib.CreateOutputs( this, new[] { "Out" }, new[] { "NORMAL" } ); ThinkInterval = 0.1; }
	public override void Damage() { if ( Damaged == 0 ) Damaged = 1; }
	public override void Repair() { base.Repair(); Damaged = 0; }
	public override void SetActive( double? value, IGamePlayer? caller = null ) { }

	void Extract()
	{
		double wl = WaterLevel2;
		wl = wl > 0 ? wl / 3 : 1.0 / 3;
		double energy = Wire.Gmod.math.Round( 100 * GetMultiplier() * wl );
		SupplyResource( "energy", energy );
		Out( "Out", energy );
	}

	public void GenEnergy()
	{
		if ( WaterLevel2 > 0 )
		{
			if ( Active == 0 ) { Active = 1; OOO = 1; }
			if ( Damaged == 1 ) { if ( Rand( 1, 10 ) < 6 ) Extract(); }
			else Extract();
		}
		else if ( Active == 1 ) { Active = 0; OOO = 0; Out( "Out", 0 ); }
	}

	public override bool Think()
	{
		ThinkCount++;
		if ( ThinkCount == 10 ) { GenEnergy(); ThinkCount = 0; }
		return base.Think();
	}
}

/// <summary>generator_energy_solar: 8 energy scaled by the atmosphere and the sunlight (the host supplies the light factor).</summary>
public sealed class GeneratorEnergySolar : RdDevice
{
	public override string ClassName => "generator_energy_solar";
	public override string PrintName => "Solar Panel";
	public int Damaged;
	/// <summary>The light on the panel, 0..1 (the Lua traces from every sun and the map's sun direction); hosts install the trace.</summary>
	public Func<GeneratorEnergySolar, double> Sunlight = _ => 1;
	public GeneratorEnergySolar( WireWorld w ) : base( w ) { WireLib.CreateOutputs( this, new[] { "Out" }, new[] { "NORMAL" } ); }
	public override void SetActive( double? value, IGamePlayer? caller = null ) { }
	public override void TurnOn() { if ( Active == 0 ) { Active = 1; OOO = 1; } }
	public override void TurnOff() { if ( Active == 1 ) { Active = 0; OOO = 0; Out( "Out", 0 ); } }
	public override void Damage() { if ( Damaged == 0 ) Damaged = 1; }
	public override void Repair() { base.Repair(); Damaged = 0; }

	void Extract( double mul )
	{
		if ( mul == 0 ) return;
		double inc = Math.Ceiling( 8 / (Environment.Atmosphere + 1) );
		if ( Damaged == 1 ) inc = Math.Ceiling( inc / 2 );
		if ( inc > 0 )
		{
			inc = Math.Ceiling( inc * GetMultiplier() * mul );
			SupplyResource( "energy", inc );
		}
		Out( "Out", inc );
	}

	public void GenEnergy()
	{
		if ( WaterLevel2 > 1 ) { TurnOff(); return; }
		double light = Math.Clamp( Sunlight( this ), 0, 1 );
		if ( light > 0 ) { TurnOn(); Extract( light ); }
		else TurnOff();
	}

	public override bool Think() { GenEnergy(); return base.Think(); }
}

/// <summary>generator_energy_wind: random output on planets with an atmosphere above 0.2; destroyed when submerged.</summary>
public sealed class GeneratorEnergyWind : RdDevice
{
	public override string ClassName => "generator_energy_wind";
	public override string PrintName => "Wind Generator";
	public int Damaged, ThinkCount;
	public double PlaybackRate = 1;
	public GeneratorEnergyWind( WireWorld w ) : base( w ) { WireLib.CreateOutputs( this, new[] { "Out" }, new[] { "NORMAL" } ); ThinkInterval = 0.1; }
	public override void SetActive( double? value, IGamePlayer? caller = null ) { }
	public override void TurnOn() { if ( Active == 0 ) { Active = 1; OOO = 1; } }
	public override void TurnOff() { if ( Active == 1 ) { Active = 0; OOO = 0; Out( "Out", 0 ); } }
	public override void Damage() { if ( Damaged == 0 ) Damaged = 1; }
	public override void Repair() { base.Repair(); Damaged = 0; }

	void Extract()
	{
		double inc = 0;
		if ( Damaged == 0 )
		{
			var planet = EnvironmentPlanet();
			if ( planet != null && planet.Atmosphere > 0.2 )
				inc = Rand( 1, (int)(100 * planet.Atmosphere) );
			if ( inc > 0 )
			{
				double e = Math.Ceiling( Math.Floor( inc * 100 ) * GetMultiplier() );
				SupplyResource( "energy", e );
				Out( "Out", e );
			}
			else Out( "Out", 0 );
		}
	}

	SbEnv? EnvironmentPlanet()
	{
		for ( SbEnv? e = Environment; e != null; e = e.Parent ) if ( e.IsPlanet ) return e;
		return null;
	}

	public override bool Think()
	{
		ThinkCount++;
		if ( ThinkCount == 10 )
		{
			var planet = EnvironmentPlanet();
			if ( planet != null && planet.Atmosphere > 0 ) { PlaybackRate = planet.Atmosphere; TurnOn(); }
			else TurnOff();
			if ( Active == 1 )
			{
				if ( WaterLevel2 > 1 ) { TurnOff(); Destruct(); }
				else Extract();
			}
			ThinkCount = 0;
		}
		return base.Think();
	}
}

/// <summary>generator_ramscoop: collects hydrogen or nitrogen by speed in space.</summary>
public sealed class GeneratorRamscoop : RdDevice
{
	public override string ClassName => "generator_ramscoop";
	public override string PrintName => "Ram Scoop";
	public int Damaged, ThinkCount;
	public double ScoopSpeed;
	/// <summary>caf.custom.resource: hydrogen, or nitrogen for the nitrogen scoop.</summary>
	public string Resource = "hydrogen";
	/// <summary>The speed of the parent (or itself), local space; hosts set it from the physics.</summary>
	public Func<double>? SpeedFn;
	public GeneratorRamscoop( WireWorld w ) : base( w ) { WireLib.CreateOutputs( this, new[] { "Out" }, new[] { "NORMAL" } ); ThinkInterval = 0.1; }
	public override void SetActive( double? value, IGamePlayer? caller = null ) { }
	public override void TurnOn() { if ( Active == 0 ) { Active = 1; OOO = 1; } }
	public override void TurnOff() { if ( Active == 1 ) { Active = 0; OOO = 0; Out( "Out", 0 ); } }
	public override void Damage() { if ( Damaged == 0 ) Damaged = 1; }
	public override void Repair() { base.Repair(); Damaged = 0; }

	void Extract()
	{
		double inc = 0;
		if ( Damaged == 0 )
		{
			inc = ScoopSpeed > 1 ? Wire.Gmod.math.Round( Math.Clamp( ScoopSpeed * 0.1, 1, 200 ) ) : 1;
			SupplyResource( Resource, inc );
		}
		Out( "Out", inc );
	}

	public override bool Think()
	{
		ThinkCount++;
		if ( ThinkCount == 10 )
		{
			if ( !Environment.IsOnPlanet() ) TurnOn(); else TurnOff();
			if ( Active == 1 )
			{
				if ( WaterLevel2 > 1 ) { TurnOff(); Destruct(); }
				else Extract();
			}
			ThinkCount = 0;
		}
		if ( SpeedFn != null ) ScoopSpeed = SpeedFn();
		return base.Think();
	}
}

/// <summary>base_terraformer: a generator shell whose On input opens the terraform menu (client side); it produces nothing by itself.</summary>
public sealed class BaseTerraformer : OdGenerator
{
	public override string ClassName => "base_terraformer";
	public override string PrintName => "Planet Terraformer";
	public BaseTerraformer( WireWorld w ) : base( w, new[] { "On", "Overdrive", "EnergyUsage", "GasProduction" } ) { }
	protected override void Proc() { }
	/// <summary>SetActive opens the menu for the caller; the host shows it.</summary>
	public IGamePlayer? MenuFor;
	public override void SetActive( double? value, IGamePlayer? caller = null ) { MenuFor = caller; }
}
