using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Space;

namespace Wire.Entities;

/// <summary>Owner of a <see cref="SbEnv"/>: registers it with the world's spacebuild system and drops it again on removal.</summary>
public abstract class EnvDevice : RdDevice
{
	public abstract SbEnv Env { get; }
	protected EnvDevice( WireWorld w ) : base( w ) { }

	protected T Reg<T>( T env ) where T : SbEnv
	{
		env.PosFn = () => Pos;
		Sb.Add( env );
		return env;
	}

	public double GetSize() => Env.Size;
	public double GetGravity() => Env.GetGravity();
	public double GetAtmosphere() => Env.Atmosphere;
	public double GetPressure() => Env.GetPressure();
	public double GetO2Percentage() => Env.O2Percentage();
	public double GetCO2Percentage() => Env.Co2Percentage();
	public double GetNPercentage() => Env.NPercentage();
	public double GetHPercentage() => Env.HPercentage();
	public double GetEmptyAirPercentage() => Env.EmptyPercentage();
	public double Convert( int a1, int a2, double v ) => Env.Convert( a1, a2, v );
	public void SetSize( double size ) => Env.UpdateSize( Env.Size, Math.Max( 0, size ) );

	protected override void OnRemove()
	{
		Sb.Remove( Env );
		base.OnRemove();
	}
}

/// <summary>base_sb_environment: the bare environment entity (no spherical priority of its own).</summary>
public class SbEnvironmentEntity : EnvDevice
{
	public override string ClassName => "base_sb_environment";
	public override string PrintName => "Environment";
	readonly SbEnv env;
	public override SbEnv Env => env;
	public SbEnvironmentEntity( WireWorld w ) : this( w, new SbEnv() ) { }
	protected SbEnvironmentEntity( WireWorld w, SbEnv e ) : base( w ) { env = Reg( e ); }

	public void CreateEnvironment( double? gravity, double? atmosphere, double? pressure, double? temperature, double o2, double co2, double n, double h, string? name )
		=> Env.CreateEnvironment( gravity, atmosphere, pressure, temperature, o2, co2, n, h, name );
}

/// <summary>base_sb_planet1: radius, gravity, atmosphere, temperatures and a flag word (habitat, unstable, sunburn).</summary>
public class SbPlanet1 : SbEnvironmentEntity
{
	public override string ClassName => "base_sb_planet1";
	public override string PrintName => "Planet";
	public PlanetEnv Planet => (PlanetEnv)Env;
	public SbPlanet1( WireWorld w ) : base( w, new PlanetEnv() ) { }

	public void CreateEnvironment( double radius, double gravity, double atmosphere, double temperature, double temperature2, double flags )
		=> Planet.CreatePlanet1( radius, gravity, atmosphere, temperature, temperature2, flags );
}

/// <summary>base_sb_planet2: the explicit variant with pressure and air percentages.</summary>
public class SbPlanet2 : SbEnvironmentEntity
{
	public override string ClassName => "base_sb_planet2";
	public override string PrintName => "Planet";
	public PlanetEnv Planet => (PlanetEnv)Env;
	public SbPlanet2( WireWorld w ) : base( w, new PlanetEnv() ) { }
	protected SbPlanet2( WireWorld w, PlanetEnv e ) : base( w, e ) { }

	public void CreateEnvironment( double radius, double gravity, double atmosphere, double pressure, double temperature, double temperature2, double o2, double co2, double n, double h, double flags, string name )
		=> Planet.CreatePlanet2( radius, gravity, atmosphere, pressure, temperature, temperature2, o2, co2, n, h, flags, name );
}

/// <summary>base_cube_environment: a planet2 whose volume is a cube.</summary>
public sealed class SbCubeEnvironment : SbPlanet2
{
	public override string ClassName => "base_cube_environment";
	public override string PrintName => "Cube Environment";
	public SbCubeEnvironment( WireWorld w ) : base( w, new CubeEnv() ) { }
}

/// <summary>base_sb_star1: radius and one temperature; the bands are fractions of it.</summary>
public sealed class SbStar1 : SbEnvironmentEntity
{
	public override string ClassName => "base_sb_star1";
	public override string PrintName => "Star";
	public StarEnv Star => (StarEnv)Env;
	public SbStar1( WireWorld w ) : base( w, new StarEnv() ) { }
	public void CreateEnvironment( double radius, double temperature ) => Star.CreateStar1( radius, temperature );
}

/// <summary>base_sb_star2: three explicit band temperatures.</summary>
public sealed class SbStar2 : SbEnvironmentEntity
{
	public override string ClassName => "base_sb_star2";
	public override string PrintName => "Star";
	public StarEnv Star => (StarEnv)Env;
	public SbStar2( WireWorld w ) : base( w, new StarEnv() ) { }
	public void CreateEnvironment( double radius, double temp1, double temp2, double temp3, string name ) => Star.CreateStar2( radius, temp1, temp2, temp3, name );
}

/// <summary>The environment of a gravity controller: it forwards the air queries to the environment around it.</summary>
public sealed class GravityEnv : ArtificialEnv
{
	public Func<SbEnv?> Outer = () => null;
	public override double Convert( int a1, int a2, double v ) => Outer()?.Convert( a1, a2, v ) ?? 0;
	public override double O2Percentage() => Outer()?.O2Percentage() ?? 0;
	public override double Co2Percentage() => Outer()?.Co2Percentage() ?? 0;
	public override double NPercentage() => Outer()?.NPercentage() ?? 0;
	public override double HPercentage() => Outer()?.HPercentage() ?? 0;
	public override double EmptyPercentage() => Outer()?.EmptyPercentage() ?? 0;
	public override double GetPressure() => Outer()?.GetPressure() ?? 0;
	public override void ChangeAtmosphere( double atm ) => Outer()?.ChangeAtmosphere( atm );
	public bool IsActive;
	public override double GetGravity() => IsActive ? Gravity : Outer()?.GetGravity() ?? 0;
	public override double GetTemperature( Vec3 pos, Action<double>? sunburn = null ) => Outer()?.GetTemperature( pos, sunburn ) ?? 0;
	public double GetAtmosphere() => Outer()?.Atmosphere ?? 0;
	public double GetO2() => Outer()?.O2 ?? 0;
	public double GetCO2() => Outer()?.Co2 ?? 0;
	public double GetN() => Outer()?.N ?? 0;
	public double GetH() => Outer()?.H ?? 0;
	public double GetEmptyAir() => Outer()?.Empty ?? 0;
	/// <summary>ChangeGravity only stores the value.</summary>
	public override void ChangeGravity( double g ) { if ( g >= 0 ) Gravity = g; }
}

/// <summary>base_gravity_control: a gravity bubble (radius up to 1024) that costs energy while on.</summary>
public class GravityControl : EnvDevice
{
	public override string ClassName => "base_gravity_control";
	public override string PrintName => "Gravity Controller";
	public override string WireDebugName => PrintName;
	const double EnergyIncrement = 25;
	readonly GravityEnv env = new();
	public override SbEnv Env => env;
	public int Damaged;
	public double CurrentSize = 1024, MaxSize = 1024;

	/// <summary>The environment around the controller (ent.environment).</summary>
	public SbEnv? Outer => Sb.Resolve( Pos, env );

	public GravityControl( WireWorld w ) : base( w )
	{
		Reg( env );
		env.Outer = () => Outer;
		env.CreateEnvironment( 1, 1, 1, 0, 0, 0, 0, 0, null );
		WireLib.CreateInputs( this, new[] { "On", "Radius", "Gravity" } );
		WireLib.CreateOutputs( this, new[] { "On", "Gravity" }, new[] { "NORMAL", "NORMAL" } );
	}

	public override void TurnOn()
	{
		if ( Active != 0 ) return;
		Sound( "apc_engine_start" );
		Active = 1;
		env.IsActive = true;
		env.Size = CurrentSize;
		Out( "On", Active );
		OOO = 1;
	}

	public override void TurnOff()
	{
		if ( Active != 1 ) return;
		Sound( "apc_engine_stop" );
		Active = 0;
		env.IsActive = false;
		env.Size = 0;
		Out( "On", Active );
		OOO = 0;
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		double v = value is double d ? d : 0;
		if ( name == "On" ) SetActive( v );
		else if ( name == "Radius" )
		{
			if ( v >= 0 && v < MaxSize ) { if ( Active == 1 ) env.Size = v; CurrentSize = v; }
			else { if ( Active == 1 ) env.Size = MaxSize; CurrentSize = MaxSize; }
		}
		else if ( name == "Gravity" ) env.Gravity = v <= 0 ? 0 : 1;
	}

	public override void Damage()
	{
		if ( Damaged == 0 ) Damaged = 1;
		if ( Active == 1 && Rand( 1, 10 ) <= 3 ) TurnOff();
	}

	public override void Repair() { base.Repair(); Damaged = 0; }

	public override bool Think()
	{
		if ( Active == 1 )
		{
			double dif = 1;
			var outer = Outer;
			if ( outer != null ) dif = outer.GetGravity() < 0.1 ? env.Gravity / 0.1 : env.Gravity / outer.GetGravity();
			double cost = Wire.Gmod.math.Round( EnergyIncrement * GetMultiplier() + EnergyIncrement * dif * GetMultiplier() );
			if ( GetResourceAmount( "energy" ) < cost ) { Sound( "common/warning.wav" ); TurnOff(); }
			else ConsumeResource( "energy", cost );
		}
		env.Parent = Outer;
		Out( "Gravity", env.Gravity );
		return base.Think();
	}
}

/// <summary>The sealed room of a climate controller; its air is sized by the controller (25 units per 1000 of volume).</summary>
public sealed class ClimateEnv : ArtificialEnv
{
	public Func<SbEnv?> Outer = () => null;
	public Func<string, double, double> Supply = ( _, v ) => v;

	static double R( double v ) => Wire.Gmod.math.Round( v );
	double MaxFor() => R( 25 * (Volume / 1000) * Atmosphere );

	public override void UpdateSize( double oldSize, double newSize )
	{
		if ( oldSize == newSize ) return;
		if ( oldSize < 0 || newSize < 0 ) return;
		var outer = Outer();
		if ( oldSize == 0 )
		{
			Size = newSize;
			O2 = Co2 = N = H = 0;
			Empty = R( 25 * (Volume / 1000) * Atmosphere );
		}
		else if ( newSize == 0 )
		{
			outer?.Convert( Gas.Empty, Gas.O2, O2 );
			outer?.Convert( Gas.Empty, Gas.Co2, Co2 );
			outer?.Convert( Gas.Empty, Gas.N, N );
			outer?.Convert( Gas.Empty, Gas.H, H );
			O2 = Co2 = N = H = Empty = 0;
			Size = 0;
		}
		else
		{
			double f = newSize / oldSize;
			O2 *= f; Co2 *= f; N *= f; H *= f; Empty *= f;
			Size = newSize;
		}
		Max = MaxFor();
		if ( O2 > Max ) O2 = Max + Spill( "oxygen", Gas.O2, O2 - Max );
		if ( Co2 > Max ) Co2 = Max + Spill( "carbon dioxide", Gas.Co2, Co2 - Max );
		if ( N > Max ) N = Max + Spill( "nitrogen", Gas.N, N - Max );
		if ( H > Max ) H = Max + Spill( "hydrogen", Gas.H, H - Max );
	}

	double Spill( string res, int gas, double over )
	{
		over = Supply( res, over );
		var outer = Outer();
		if ( outer != null ) over = outer.Convert( Gas.Empty, gas, over );
		return over;
	}

	public override double GetTemperature( Vec3 pos, Action<double>? sunburn = null ) => Temperature;
}

/// <summary>base_climate_control: a sealed, heated and breathable room of radius up to 4096.</summary>
public class ClimateControl : EnvDevice
{
	public override string ClassName => "base_climate_control";
	public override string PrintName => "Climate Controller";
	public override string WireDebugName => PrintName;
	readonly ClimateEnv env = new();
	public override SbEnv Env => env;
	public int Damaged;
	public double CurrentSize = 1024, MaxSize = 4096, MaxO2Level = 100;

	public SbEnv? Outer => Sb.Resolve( Pos, env );

	public ClimateControl( WireWorld w ) : base( w )
	{
		Reg( env );
		env.Outer = () => Outer;
		env.Supply = ( res, v ) => SupplyResource( res, v );
		env.CreateEnvironment( 1, 1, 1, 0, 0, 0, 0, 0, null );
		WireLib.CreateInputs( this, new[] { "On", "Radius", "Gravity", "Max O2 level" } );
		WireLib.CreateOutputs( this, new[] { "On", "Oxygen-Level", "Temperature", "Gravity" }, new[] { "NORMAL", "NORMAL", "NORMAL", "NORMAL" } );
	}

	double Ceil( double v ) => Math.Ceiling( v );
	/// <summary>ceil(size/maxsize) * ceil(maxsize/1024): the scale of every energy and coolant cost.</summary>
	double Scale => Ceil( env.Size / MaxSize ) * Ceil( MaxSize / 1024 );

	public override void TurnOn()
	{
		if ( Active != 0 ) return;
		Sound( "apc_engine_start" );
		Active = 1;
		env.UpdateSize( env.Size, CurrentSize );
		ConsumeResource( "energy", Scale * 200 );
		Out( "On", Active );
		OOO = 1;
	}

	public override void TurnOff()
	{
		if ( Active != 1 ) return;
		Sound( "apc_engine_stop" );
		Active = 0;
		var outer = Outer;
		if ( outer != null )
		{
			if ( env.O2 > 0 ) { var left = SupplyResource( "oxygen", env.O2 ); outer.Convert( Gas.Empty, Gas.O2, left ); }
			if ( env.Co2 > 0 ) { var left = SupplyResource( "carbon dioxide", env.Co2 ); outer.Convert( Gas.Empty, Gas.Co2, left ); }
			if ( env.N > 0 ) { var left = SupplyResource( "nitrogen", env.N ); outer.Convert( Gas.Empty, Gas.N, left ); }
			if ( env.H > 0 ) { var left = SupplyResource( "hydrogen", env.H ); outer.Convert( Gas.Empty, Gas.H, left ); }
		}
		env.Temperature = 0;
		env.UpdateSize( env.Size, 0 );
		Out( "On", Active );
		OOO = 0;
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		double v = value is double d ? d : 0;
		if ( name == "On" ) SetActive( v );
		else if ( name == "Radius" )
		{
			if ( v >= 0 && v < MaxSize ) { if ( Active == 1 ) env.UpdateSize( env.Size, v ); CurrentSize = v; }
			else { if ( Active == 1 ) env.UpdateSize( env.Size, MaxSize ); CurrentSize = MaxSize; }
		}
		else if ( name == "Gravity" ) env.Gravity = v <= 0 ? 0 : v;
		else if ( name == "Max O2 level" ) MaxO2Level = Math.Clamp( Wire.Gmod.math.Round( v ), 0, 100 );
	}

	public override void Damage()
	{
		if ( Damaged == 0 ) Damaged = 1;
		if ( Active == 1 && Rand( 1, 10 ) <= 3 ) TurnOff();
	}

	public override void Repair() { base.Repair(); Damaged = 0; }

	void Supplied( string res, int gas, double amount )
	{
		var left = SupplyResource( res, amount );
		Outer?.Convert( Gas.Empty, gas, left );
	}

	public void ClimateTick()
	{
		double temperature = 0, pressure = 0;
		var outer = Outer;
		env.Parent = outer;
		if ( outer != null )
		{
			temperature = outer.GetTemperature( Pos, dmg => GameEntity?.TakeDamage( dmg, null, null ) );
			pressure = outer.GetPressure();
		}
		if ( Active == 1 )
		{
			double scale = Scale, c = Ceil( env.Size / MaxSize ), m = Ceil( MaxSize / 1024 );
			double energy = GetResourceAmount( "energy" );
			if ( energy == 0 || energy < scale * 3 ) { TurnOff(); return; }
			ConsumeResource( "energy", scale * 3 );
			double airRes = GetResourceAmount( "oxygen" );
			double coolant = GetResourceAmount( "water" );
			double coolant2 = GetResourceAmount( "nitrogen" );
			energy = GetResourceAmount( "energy" );
			if ( env.O2 < env.Max * (MaxO2Level / 100) )
			{
				double needed = scale * 5;
				double mul = 1;
				if ( energy < needed ) { mul = energy / needed; ConsumeResource( "energy", energy ); }
				else ConsumeResource( "energy", needed );
				double air = Ceil( 5000 * mul );
				if ( airRes < air ) air = airRes;
				if ( env.Empty > 0 )
				{
					double actual = env.Convert( Gas.Empty, Gas.O2, air );
					ConsumeResource( "oxygen", actual );
				}
				else if ( env.Co2 > 0 )
				{
					double actual = env.Convert( Gas.Co2, Gas.O2, air );
					ConsumeResource( "oxygen", actual );
					Supplied( "carbon dioxide", Gas.Co2, actual );
				}
				else if ( env.N > 0 )
				{
					double actual = env.Convert( Gas.N, Gas.O2, air );
					ConsumeResource( "oxygen", actual );
					Supplied( "nitrogen", Gas.N, actual );
				}
				else if ( env.H > 0 )
				{
					double actual = env.Convert( Gas.H, Gas.O2, air );
					ConsumeResource( "oxygen", actual );
					// upstream hands the leftover hydrogen to the outside as CO2
					Supplied( "hydrogen", Gas.Co2, actual );
				}
			}
			else if ( env.O2 > env.Max )
			{
				double extra = env.O2 - env.Max;
				var left = SupplyResource( "oxygen", extra );
				outer?.Convert( Gas.Empty, Gas.O2, left );
			}
			if ( pressure > 1 ) ConsumeResource( "energy", (pressure - 1) * c * 2 * m );
			if ( temperature < env.Temperature ) env.Temperature -= Ceil( (env.Temperature - temperature) / 100 );
			else if ( temperature > env.Temperature ) env.Temperature += Ceil( (temperature - env.Temperature) / 100 );
			double t = env.Temperature;
			if ( t < 283 ) Heat( c, m );
			else if ( t > 308 ) Cool( c, m, coolant, coolant2 );
		}
		Out( "Oxygen-Level", env.O2Percentage() );
		Out( "Temperature", env.Temperature );
		Out( "Gravity", env.Gravity );
	}

	void Heat( double c, double m )
	{
		if ( env.Temperature + 60 <= 308 )
		{
			ConsumeResource( "energy", c * 24 * m );
			double energy = GetResourceAmount( "energy" );
			if ( energy > c * 60 * m ) env.Temperature += 60;
		}
		else
		{
			ConsumeResource( "energy", c * 2 * m );
			double energy = GetResourceAmount( "energy" );
			if ( energy > c * 5 * m ) { env.Temperature += 5; ConsumeResource( "energy", c * 5 * m ); }
			else { env.Temperature += Ceil( energy / c * 5 * m * 5 ); ConsumeResource( "energy", energy ); }
		}
	}

	void Cool( double c, double m, double coolant, double coolant2 )
	{
		double t = env.Temperature;
		// (temperature step, energy factor, nitrogen factor, water factor)
		double step, e, nit, wat;
		if ( t - 60 >= 283 ) { step = 60; e = 24; nit = 12; wat = 60; }
		else if ( t - 30 >= 283 ) { step = 30; e = 12; nit = 6; wat = 30; }
		else if ( t - 15 >= 283 ) { step = 15; e = 6; nit = 3; wat = 15; }
		else { step = 5; e = 2; nit = 1; wat = 5; }
		ConsumeResource( "energy", c * e * m );
		if ( coolant2 > c * nit * m ) { env.Temperature -= step; ConsumeResource( "nitrogen", c * nit * m ); }
		else if ( coolant > c * wat * m ) { env.Temperature -= step; ConsumeResource( "water", c * wat * m ); }
		else if ( coolant2 > 0 ) { env.Temperature -= Ceil( coolant2 / c * nit * m * step ); ConsumeResource( "nitrogen", coolant2 ); }
		else if ( coolant > 0 ) { env.Temperature -= Ceil( coolant / c * wat * m * step ); ConsumeResource( "water", coolant ); }
	}

	public override bool Think()
	{
		ClimateTick();
		return base.Think();
	}
}
