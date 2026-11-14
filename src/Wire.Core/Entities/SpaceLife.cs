using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Space;

namespace Wire.Entities;

/// <summary>base_rd3_entity as a standalone entity: Active/OOO, a multiplier and the RD wrappers, nothing else.</summary>
public sealed class Rd3Entity : RdDevice
{
	public Rd3Entity( WireWorld w ) : base( w ) { }
}

/// <summary>The shared part of base_air_exchanger and base_temperature_exchanger.</summary>
public abstract class ExchangerBase : RdDevice
{
	public int Damaged;
	public double Range = 256;
	public readonly Dictionary<string, double> BaseResources = new();
	public readonly Dictionary<string, double> Resources = new();
	public string StartSound = "apc_engine_start", StopSound = "apc_engine_stop", AlarmSound = "common/warning.wav";

	protected ExchangerBase( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "On" } );
		WireLib.CreateOutputs( this, new[] { "Out" }, new[] { "NORMAL" } );
	}

	public bool IsActive => Active != 0;
	public double GetRange() => Range;
	public void SetRange( double r ) => Range = r;

	public void AddBaseResource( string res, double amount ) { AddResource( res, 0 ); BaseResources[res] = amount; }
	protected void AddUse( Dictionary<string, double> table, string res, double amount ) { AddResource( res, 0 ); table[res] = amount; }

	public override void TurnOn()
	{
		if ( Active != 0 ) return;
		Sound( StartSound );
		Active = 1;
		Out( "Out", Active );
		OOO = 1;
	}

	public override void TurnOff()
	{
		if ( Active != 1 ) return;
		GameEntity?.StopSound( StartSound );
		Sound( StopSound );
		Active = 0;
		Out( "Out", Active );
		OOO = 0;
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name == "On" ) SetActive( value is double d ? d : 0 );
	}

	public override bool Think()
	{
		if ( Active == 1 )
		{
			foreach ( var kv in BaseResources ) ConsumeResource( kv.Key, kv.Value );
			CheckResources();
		}
		return base.Think();
	}

	public abstract void CheckResources();

	protected bool Lacking( Dictionary<string, double> table )
	{
		foreach ( var kv in table ) if ( GetResourceAmount( kv.Key ) < kv.Value ) { TurnOff(); return true; }
		return false;
	}

	public override void Damage()
	{
		if ( Damaged == 0 ) Damaged = 1;
		if ( Active == 1 && Rand( 1, 10 ) <= 3 ) TurnOff();
	}

	public override void Repair() { base.Repair(); Damaged = 0; }

	protected override void OnRemove()
	{
		base.OnRemove();
		GameEntity?.StopSound( StartSound );
	}
}

/// <summary>base_air_exchanger: gives a person in range breathable air for energy and oxygen, returning carbon dioxide.</summary>
public class AirExchanger : ExchangerBase
{
	public override string ClassName => "base_air_exchanger";
	public override string PrintName => "Air Exchanger";
	public double AirGiven = 5;
	public string LsClass => "air exchanger";

	public AirExchanger( WireWorld w ) : base( w )
	{
		AddBaseResource( "energy", 5 );
		AddUse( Resources, "energy", 5 );
		AddUse( Resources, "oxygen", 5 );
		Sb.AddAirRegulator( this );
	}

	public double UsePerson()
	{
		foreach ( var kv in Resources.ToArray() ) ConsumeResource( kv.Key, kv.Value );
		CheckResources();
		SupplyResource( "carbon dioxide", AirGiven );
		return AirGiven - 5;
	}

	public double UsePersonPressure( double pressure )
	{
		if ( pressure <= 0 ) return 0;
		if ( pressure >= 25 )
		{
			foreach ( var kv in Resources.ToArray() ) ConsumeResource( kv.Key, kv.Value );
			return pressure - 25;
		}
		double tmp = Wire.Gmod.math.Round( pressure / 25 );
		foreach ( var kv in Resources.ToArray() ) ConsumeResource( kv.Key, kv.Value * tmp );
		return 0;
	}

	public override void CheckResources()
	{
		if ( Lacking( BaseResources ) ) return;
		Lacking( Resources );
	}
}

/// <summary>base_temperature_exchanger: pulls the temperature of people in range towards comfortable (288..303 K).</summary>
public class TemperatureExchanger : ExchangerBase
{
	public override string ClassName => "base_temperature_exchanger";
	public override string PrintName => "Temperature Exchanger";
	public double TempGiven = 5;
	public readonly Dictionary<string, double> ToHeat = new();
	public string LsClass => "temperature exchanger";

	public TemperatureExchanger( WireWorld w ) : base( w )
	{
		AddBaseResource( "energy", 5 );
		AddUse( Resources, "water", 5 );
		AddUse( ToHeat, "energy", 5 );
		Sb.AddTemperatureRegulator( this );
	}

	/// <summary>CoolDown(temp): the temperature change to apply to the person.</summary>
	public double CoolDown( double temp )
	{
		double tmp = 0;
		if ( temp < 288 )
		{
			double dif = 288 - temp;
			while ( TempGiven != 0 && tmp < dif && Active == 1 )
			{
				foreach ( var kv in ToHeat.ToArray() ) ConsumeResource( kv.Key, kv.Value );
				CheckResources();
				tmp += TempGiven;
			}
		}
		else if ( temp > 303 )
		{
			double dif = 303 - temp;
			while ( TempGiven != 0 && tmp > dif && Active == 1 )
			{
				foreach ( var kv in Resources.ToArray() ) ConsumeResource( kv.Key, kv.Value );
				CheckResources();
				tmp -= TempGiven;
			}
		}
		CheckResources();
		return tmp;
	}

	public override void CheckResources()
	{
		if ( Lacking( BaseResources ) ) return;
		double t = Sb.Resolve( Pos ).GetTemperature( Pos );
		if ( t > 303 ) Lacking( Resources );
		else if ( t < 288 ) Lacking( ToHeat );
	}
}

/// <summary>other_dispenser: use it to refill the user's suit from the stored oxygen, energy, nitrogen and water.</summary>
public class OtherDispenser : RdDevice
{
	public override string ClassName => "other_dispenser";
	public override string PrintName => "Suit Dispenser";
	public int Damaged;
	const double MaxAmount = 4000, Mul = 1.5, Div = 1 / Mul;

	public OtherDispenser( WireWorld w ) : base( w )
	{
		AddResource( "oxygen", 0 ); AddResource( "energy", 0 ); AddResource( "water", 0 ); AddResource( "nitrogen", 0 );
	}

	public override void Damage() { if ( Damaged == 0 ) Damaged = 1; }
	public override void Repair() { base.Repair(); Damaged = 0; }

	public override void SetActive( double? value, IGamePlayer? caller = null )
	{
		if ( caller == null ) return;
		var suit = LifeSupport.Of( World ).Suit( caller );
		double air = GetResourceAmount( "oxygen" ), energy = GetResourceAmount( "energy" );
		double coolant = GetResourceAmount( "water" ), coolant2 = GetResourceAmount( "nitrogen" );

		double airNeeded = Math.Ceiling( (MaxAmount - suit.Air) * Div );
		if ( airNeeded < air ) { ConsumeResource( "oxygen", airNeeded ); suit.Air = MaxAmount; }
		else if ( air > 0 ) { suit.Air += Math.Floor( air * Mul ); ConsumeResource( "oxygen", air ); }

		double energyNeeded = Math.Ceiling( (MaxAmount - suit.Energy) * Div );
		if ( energyNeeded < energy ) { ConsumeResource( "energy", energyNeeded ); suit.Energy = MaxAmount; }
		else if ( energy > 0 ) { suit.Energy += Math.Floor( energy * Mul ); ConsumeResource( "energy", energy ); }

		double nitrogenNeeded = Math.Ceiling( (MaxAmount - suit.Coolant) * Div / 2 );
		if ( nitrogenNeeded < coolant2 ) { ConsumeResource( "nitrogen", nitrogenNeeded ); suit.Coolant = MaxAmount; }
		else if ( coolant2 > 0 ) { suit.Coolant += Math.Floor( coolant2 * 2 * Mul ); ConsumeResource( "nitrogen", coolant2 ); }

		double coolantNeeded = Math.Ceiling( (MaxAmount - suit.Coolant) * Div );
		if ( coolantNeeded < coolant ) { ConsumeResource( "water", coolantNeeded ); suit.Coolant = MaxAmount; }
		else if ( coolant > 0 ) { suit.Coolant += Math.Floor( coolant * Mul ); ConsumeResource( "water", coolant ); }

		caller.EmitSound( "ambient.steam01", 70, null, null );
		Sounds.Add( "ambient.steam01" );
	}

	public override void Use( IGamePlayer? activator, IGameEntity? caller ) => SetActive( null, activator );
}

/// <summary>other_lamp: a light that draws 4 energy a second.</summary>
public class OtherLamp : RdDevice
{
	public override string ClassName => "other_lamp";
	public override string PrintName => "Lamp";
	public int Damaged;
	protected const double EnergyIncrement = 4;
	/// <summary>The projected texture exists while the lamp is on.</summary>
	public bool Flashlight;
	public virtual double LightFov => 50;
	public virtual double NearZ => 8;
	public double FarZ => 2048;

	public OtherLamp( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "On" } );
		WireLib.CreateOutputs( this, new[] { "On" }, new[] { "NORMAL" } );
	}

	public override void TurnOn()
	{
		if ( Active != 0 ) return;
		Sound( "Buttons.snd17" );
		Active = 1; OOO = 1;
		Out( "On", 1 );
	}

	public void TurnOff( bool warn )
	{
		if ( Active != 1 ) return;
		if ( !warn ) Sound( "Buttons.snd17" );
		Active = 0; OOO = 0;
		Out( "On", 0 );
	}

	public override void TurnOff() => TurnOff( false );

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name != "On" || value is not double d ) return;
		if ( d == 0 ) TurnOff(); else if ( d == 1 ) TurnOn();
	}

	public override void Damage() { if ( Damaged == 0 ) Damaged = 1; }
	public override void Repair() { base.Repair(); Damaged = 0; }

	public override bool Think()
	{
		if ( Active == 1 )
		{
			if ( GetResourceAmount( "energy" ) < EnergyIncrement ) { Sound( "common/warning.wav" ); TurnOff( true ); }
			else ConsumeResource( "energy", EnergyIncrement );
		}
		if ( Active == 1 && !Flashlight ) Flashlight = true;
		else if ( Active == 0 && Flashlight ) Flashlight = false;
		return base.Think();
	}
}

/// <summary>other_spotlight: the lamp with a wider, longer-reaching beam.</summary>
public sealed class OtherSpotlight : OtherLamp
{
	public override string ClassName => "other_spotlight";
	public override string PrintName => "Spotlight";
	public override double LightFov => 100;
	public override double NearZ => 10;
	public OtherSpotlight( WireWorld w ) : base( w ) { }
}

/// <summary>other_probe: reads the environment around it into wire outputs while switched on.</summary>
public class OtherProbe : RdDevice
{
	public override string ClassName => "other_probe";
	public override string PrintName => "Environment Probe";
	public int Damaged;
	const double EnergyIncrement = 4;
	/// <summary>The beep countdown is shared by every probe (a file-level local upstream).</summary>
	static int beepCount = 3;
	/// <summary>The values of ShowOutput (the networked ints 1..9) and the environment name.</summary>
	public readonly double[] Display = new double[10];
	public string DisplayName = "";

	public OtherProbe( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "On" } );
		WireLib.CreateOutputs( this, new[] { "O2 Level", "CO2 Level", "Nitrogen Level", "Hydrogen Level", "Empty Air Level", "Pressure", "Temperature", "Gravity", "On" },
			Enumerable.Repeat( "NORMAL", 9 ).ToArray() );
	}

	public override void TurnOn()
	{
		Sound( "Buttons.snd17" );
		Active = 1; OOO = 1;
		Sense();
		ShowOutput();
		Out( "On", 1 );
	}

	public void TurnOff( bool warn )
	{
		if ( !warn ) Sound( "Buttons.snd17" );
		Active = 0; OOO = 0;
		ShowOutput();
		Out( "On", 0 );
		foreach ( var n in new[] { "O2 Level", "CO2 Level", "Nitrogen Level", "Hydrogen Level", "Empty Air Level", "Pressure", "Temperature", "Gravity" } ) Out( n, 0 );
	}

	public override void TurnOff() => TurnOff( false );

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name == "On" ) SetActive( value is double d ? d : 0 );
	}

	public override void Damage() { if ( Damaged == 0 ) Damaged = 1; }
	public override void Repair() { base.Repair(); Damaged = 0; }

	void Sense()
	{
		if ( GetResourceAmount( "energy" ) <= 0 )
		{
			Sound( "common/warning.wav" );
			TurnOff( true );
			return;
		}
		if ( beepCount > 0 ) beepCount--;
		else { Sound( "Buttons.snd17" ); beepCount = 20; }
		var env = Environment;
		Out( "O2 Level", env.O2Percentage() );
		Out( "CO2 Level", env.Co2Percentage() );
		Out( "Nitrogen Level", env.NPercentage() );
		Out( "Hydrogen Level", env.HPercentage() );
		Out( "Empty Air Level", env.EmptyPercentage() );
		Out( "Pressure", env.GetPressure() );
		Out( "Temperature", env.GetTemperature( Pos ) );
		Out( "Gravity", env.GetGravity() );
		ConsumeResource( "energy", EnergyIncrement );
	}

	void ShowOutput()
	{
		var env = Environment;
		Display[1] = env.O2Percentage(); Display[2] = env.Co2Percentage(); Display[3] = env.NPercentage(); Display[4] = env.HPercentage();
		Display[5] = env.GetPressure(); Display[6] = env.GetTemperature( Pos ); Display[7] = env.GetGravity(); Display[9] = env.EmptyPercentage();
		DisplayName = env.Name;
	}

	public override bool Think()
	{
		if ( Active == 1 ) { Sense(); ShowOutput(); }
		return base.Think();
	}

	/// <summary>Test hook: the shared countdown.</summary>
	public static void ResetBeep( int n = 3 ) => beepCount = n;
}

/// <summary>other_screen: a monitor with a chosen list of resources; costs energy while on.</summary>
public class OtherScreen : RdDevice
{
	public override string ClassName => "other_screen";
	public override string PrintName => "Screen";
	public int Damaged;
	const double EnergyIncrement = 4;
	public readonly List<string> ScreenResources = new();
	/// <summary>The players that were told to open the menu (SetActive).</summary>
	public readonly List<IGamePlayer> MenuOpened = new();

	public OtherScreen( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "On" } );
		WireLib.CreateOutputs( this, new[] { "On" }, new[] { "NORMAL" } );
	}

	double Cost => Wire.Gmod.math.Round( EnergyIncrement * GetMultiplier() );

	public override void TurnOn()
	{
		if ( GetResourceAmount( "energy" ) > Cost )
		{
			if ( Active == 0 ) { Sound( "Buttons.snd17" ); Active = 1; OOO = 1; Out( "On", 1 ); }
		}
		else Sound( "common/warning.wav" );
	}

	public void TurnOff( bool warn )
	{
		if ( Active != 1 ) return;
		if ( !warn ) Sound( "Buttons.snd17" );
		Active = 0; OOO = 0;
		Out( "On", 0 );
	}

	public override void TurnOff() => TurnOff( false );

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name != "On" || value is not double d ) return;
		if ( d == 0 ) TurnOff(); else if ( d == 1 ) TurnOn();
	}

	/// <summary>Use opens the resource menu instead of toggling.</summary>
	public override void SetActive( double? value, IGamePlayer? caller = null ) { if ( caller != null ) MenuOpened.Add( caller ); }

	public override void Use( IGamePlayer? activator, IGameEntity? caller ) => SetActive( null, activator );

	/// <summary>AddLSSCreenResource: true when the resource was new.</summary>
	public bool AddScreenResource( string res )
	{
		if ( ScreenResources.Contains( res ) ) return false;
		ScreenResources.Add( res );
		return true;
	}

	public bool RemoveScreenResource( string res ) => ScreenResources.Remove( res );

	public override void Damage() { if ( Damaged == 0 ) Damaged = 1; }
	public override void Repair() { base.Repair(); Damaged = 0; }

	public override bool Think()
	{
		if ( Active == 1 )
		{
			if ( GetResourceAmount( "energy" ) < Cost ) { Sound( "common/warning.wav" ); TurnOff( true ); }
			else ConsumeResource( "energy", Cost );
		}
		return base.Think();
	}
}

/// <summary>nature_plant: turns CO2 into oxygen while it has water; the temperature of its surroundings scales the rate.</summary>
public class NaturePlant : RdDevice
{
	public override string ClassName => "nature_plant";
	public override string PrintName => "Plant";
	public int Damaged;
	public double Time, Water = 100;

	public NaturePlant( WireWorld w ) : base( w ) { Active = 1; }

	public override void Repair()
	{
		base.Repair();
		Damaged = 0; Time = 0; Water = 100;
	}

	public override void SetActive( double? value, IGamePlayer? caller = null ) => Repair();
	public override void Damage() { if ( Damaged == 0 ) Damaged = 1; }
	protected override void OnRemove() { }

	public override bool Think()
	{
		double waterLevel = WaterLevel2;
		double mul = 1;
		var env = Environment;
		double temperature = env.GetTemperature( Pos );
		if ( temperature < 278 ) mul = 0;
		else if ( temperature < 283 ) mul = 0.25;
		else if ( temperature < 288 ) mul = 0.5;
		else if ( temperature > 303 ) mul = 0.5; // the 308 and 318 steps below it are unreachable upstream as well
		double resWater = GetResourceAmount( "water" );
		if ( waterLevel > 0 )
		{
			if ( Water < 100 )
			{
				if ( Active == 0 ) { SetColour( 255 ); Active = 1; }
				Water += 1;
			}
		}
		else if ( resWater > 0 )
		{
			if ( Active == 0 ) { SetColour( 255 ); Active = 1; }
			ConsumeResource( "water", 1 );
			if ( Water < 100 ) Water += 1;
		}
		else if ( Water > 0 ) Water -= 1;
		else { Active = 0; SetColour( 75 ); }

		if ( Active == 1 )
		{
			double touse = Wire.Gmod.math.Round( 3 * mul );
			double left = env.Convert( Gas.Co2, Gas.O2, touse );
			if ( left > 0 )
			{
				double co2left = ConsumeResource( "carbon dioxide", left );
				SupplyResource( "oxygen", left - co2left );
			}
		}
		OOO = Active;
		return base.Think();
	}
}

/// <summary>nature_dev_tree: a tree that turns whatever air is around into oxygen at a fixed rate.</summary>
public class NatureDevTree : RdDevice
{
	public override string ClassName => "nature_dev_tree";
	public override string PrintName => "Tree";
	public double Rate;

	public NatureDevTree( WireWorld w ) : base( w ) { }

	public void SetRate( double rate ) => Rate = rate;
	public override void OnTakeDamage( double amount ) { }

	public override bool Think()
	{
		if ( Rate > 0 )
		{
			var env = Environment;
			double left = env.Convert( Gas.Co2, Gas.O2, Rate );
			if ( left > 0 )
			{
				left = env.Convert( Gas.Empty, Gas.O2, left );
				if ( left > 0 && env.O2Percentage() < 10 )
				{
					left = env.Convert( Gas.N, Gas.O2, left );
					if ( left > 0 && env.O2Percentage() < 10 ) env.Convert( Gas.H, Gas.O2, left );
				}
			}
		}
		return base.Think();
	}
}
