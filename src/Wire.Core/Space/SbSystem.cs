using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Space;

/// <summary>Gas ids of base_sb_environment:Convert.</summary>
public static class Gas { public const int Empty = -1, O2 = 0, Co2 = 1, N = 2, H = 3; }

/// <summary>
/// The sbenvironment table of base_sb_environment and its kin: size, gravity, atmosphere, pressure, temperature and the air mix.
/// Subclasses (planets, stars, cube, artificial) override only what differs upstream.
/// </summary>
public class SbEnv
{
	public double Size, Gravity = 1, Atmosphere = 1, Pressure = 1, Temperature = 288;
	public string Name = "No Name";
	public double O2, Co2, N, H, Empty, Max;
	public double O2Per, Co2Per, NPer, HPer, EmptyPer;
	public Dictionary<string, double> ExtraGas = new();
	/// <summary>SB_StaticEnvironment (space): Convert moves nothing but reports success.</summary>
	public bool Static;
	/// <summary>The environment this one sits inside (ent.environment).</summary>
	public SbEnv? Parent;
	public Vec3 Pos;
	public Func<Vec3>? PosFn;
	public Vec3 Position => PosFn?.Invoke() ?? Pos;
	public int Id;
	public virtual int Priority => 0;
	public virtual bool IsSpace => false;
	public virtual bool IsPlanet => false;
	public virtual bool IsStar => false;
	public bool Removed;

	public double Volume => 4.0 / 3.0 * Math.PI * Size * Size;

	static double R( double v ) => Wire.Gmod.math.Round( v );

	double Amount( double per ) => R( per * 5 * (Volume / 1000) * Atmosphere );
	double MaxAir() => R( 100 * 5 * (Volume / 1000) * Atmosphere );

	/// <summary>base CreateEnvironment(gravity, atmosphere, pressure, temperature, o2, co2, n, h, name).</summary>
	public void CreateEnvironment( double? gravity, double? atmosphere, double? pressure, double? temperature, double o2, double co2, double n, double h, string? name )
	{
		if ( gravity is double g && g >= 0 ) Gravity = g;
		if ( atmosphere is double a ) Atmosphere = Math.Clamp( a, 0, 1 );
		if ( pressure is double p && p >= 0 ) Pressure = p;
		else Pressure = R( Atmosphere * Gravity );
		if ( temperature is double t ) Temperature = t;
		if ( name != null ) Name = name;
		SetPercent( o2, co2, n, h );
		Recompute();
	}

	void SetPercent( double o2, double co2, double n, double h )
	{
		o2 = Math.Clamp( o2, 0, 100 );
		co2 = Math.Clamp( co2, 0, 100 - o2 );
		n = Math.Clamp( n, 0, 100 - o2 - co2 );
		h = Math.Clamp( h, 0, 100 - o2 - co2 - n );
		O2Per = o2; Co2Per = co2; NPer = n; HPer = h;
		EmptyPer = 100 - o2 - co2 - n - h;
	}

	void Recompute()
	{
		O2 = Amount( O2Per ); Co2 = Amount( Co2Per ); N = Amount( NPer ); H = Amount( HPer );
		Max = MaxAir();
		Empty = Math.Max( 0, Max - O2 - Co2 - N - H );
		if ( Max > 0 ) Empty = Amount( EmptyPer );
	}

	/// <summary>UpdateEnvironment: the intended behaviour (only given values change; the Lua indexes nil globals).</summary>
	public void UpdateEnvironment( double? gravity, double? atmosphere, double? pressure, double? temperature, double? o2, double? co2, double? n, double? h )
	{
		if ( gravity is double g && g >= 0 ) Gravity = g;
		if ( atmosphere is double a ) Atmosphere = Math.Clamp( a, 0, 1 );
		if ( pressure is double p && p >= 0 ) Pressure = p;
		if ( temperature is double t ) Temperature = t;
		if ( o2 != null || co2 != null || n != null || h != null )
			SetPercent( o2 ?? O2Per, co2 ?? Co2Per, n ?? NPer, h ?? HPer );
		Recompute();
	}

	/// <summary>UpdateSize(oldsize, newsize)</summary>
	public virtual void UpdateSize( double oldSize, double newSize )
	{
		if ( newSize < 0 ) newSize = 0;
		if ( oldSize == newSize ) return;
		if ( oldSize == 0 )
		{
			Size = newSize;
			Recompute();
			return;
		}
		if ( newSize == 0 )
		{
			if ( Parent != null )
			{
				Parent.Convert( Gas.Empty, Gas.O2, O2 ); Parent.Convert( Gas.Empty, Gas.Co2, Co2 );
				Parent.Convert( Gas.Empty, Gas.N, N ); Parent.Convert( Gas.Empty, Gas.H, H );
			}
			O2 = Co2 = N = H = Empty = Max = 0;
			Size = 0;
			return;
		}
		double f = newSize / oldSize;
		O2 = R( O2 * f ); Co2 = R( Co2 * f ); N = R( N * f ); H = R( H * f ); Empty = R( Empty * f );
		Size = newSize;
		Max = MaxAir();
		double total = O2 + Co2 + N + H + Empty;
		if ( total > Max )
		{
			double over = total - Max;
			foreach ( var id in new[] { Gas.Empty, Gas.O2, Gas.Co2, Gas.N, Gas.H } )
			{
				if ( over <= 0 ) break;
				double have = Get( id );
				double take = Math.Min( have, over );
				Parent?.Convert( Gas.Empty, id, take );
				Add( id, -take );
				over -= take;
			}
		}
	}

	public virtual void ChangeAtmosphere( double atm ) => UpdateEnvironment( null, atm, null, null, null, null, null, null );

	public virtual void ChangeGravity( double g )
	{
		if ( g < 0 ) return;
		Pressure = Gravity > 0 ? Pressure * (g / Gravity) : R( Atmosphere * g );
		Gravity = g;
	}

	public double Get( int id ) => id switch { Gas.Empty => Empty, Gas.O2 => O2, Gas.Co2 => Co2, Gas.N => N, Gas.H => H, _ => 0 };
	void Add( int id, double v )
	{
		switch ( id ) { case Gas.Empty: Empty += v; break; case Gas.O2: O2 += v; break; case Gas.Co2: Co2 += v; break; case Gas.N: N += v; break; case Gas.H: H += v; break; }
	}

	/// <summary>Moves value units of gas a2 into gas a1... exactly: Convert(a1, a2, v) turns v of gas a1 into gas a2; returns the amount moved.</summary>
	public virtual double Convert( int a1, int a2, double v )
	{
		a1 = (int)R( a1 ); a2 = (int)R( a2 ); v = R( v );
		if ( a1 < -1 || a1 > 3 || a2 < -1 || a2 > 3 || a1 == a2 || v < 1 ) return 0;
		if ( Static ) return v;
		v = Math.Min( v, Get( a1 ) );
		if ( v <= 0 ) return 0;
		Add( a1, -v );
		Add( a2, v );
		return v;
	}

	public virtual double GetPressure() => Pressure - (EmptyPercentage() / 100 * Pressure * 0.75);
	double Pct( double x ) => Max > 0 ? x / Max * 100 : 0;
	public virtual double O2Percentage() => Pct( O2 );
	public virtual double Co2Percentage() => Pct( Co2 );
	public virtual double NPercentage() => Pct( N );
	public virtual double HPercentage() => Pct( H );
	public virtual double EmptyPercentage() => Pct( Empty );
	public virtual double GetGravity() => Gravity;

	/// <summary>GetTemperature(ent): artificial and base environments return their temperature.</summary>
	public virtual double GetTemperature( Vec3 pos, Action<double>? sunburn = null ) => Temperature;

	/// <summary>OnEnvironment: does the point belong to this environment, given the current best one?</summary>
	public virtual SbEnv OnEnvironment( Vec3 pos, SbEnv env, SbEnv space )
	{
		double dist = SourceMath.Distance( pos, Position );
		if ( !Inside( pos, dist ) ) return env;
		if ( env == space ) return this;
		if ( env.Priority < Priority ) return this;
		if ( env.Priority == Priority )
		{
			if ( env.Size != 0 )
			{
				if ( Size <= env.Size ) return this;
				if ( dist < SourceMath.Distance( pos, env.Position ) ) return this;
			}
			else return this;
		}
		return env;
	}

	/// <summary>Is the point within this environment's volume (a sphere here).</summary>
	protected virtual bool Inside( Vec3 pos, double dist ) => dist < Size;

	public bool IsOnPlanet()
	{
		for ( var e = this; e != null; e = e.Parent ) if ( e.IsPlanet ) return true;
		return false;
	}
}

/// <summary>The default environment: static, cold, empty.</summary>
public sealed class SpaceEnv : SbEnv
{
	public SpaceEnv() { Name = "Space"; Temperature = 14; Gravity = 0; Atmosphere = 0; Pressure = 0; Static = true; Empty = 1; Max = 1; EmptyPer = 100; }
	public override bool IsSpace => true;
	public override int Priority => 0;
	public override double GetTemperature( Vec3 pos, Action<double>? sunburn = null ) => 14;
	public override SbEnv OnEnvironment( Vec3 pos, SbEnv env, SbEnv space ) => env;
}

/// <summary>base_sb_planet1 / base_sb_planet2.</summary>
public class PlanetEnv : SbEnv
{
	public double Temperature2;
	public bool Habitat, Unstable, Sunburn;
	/// <summary>The sun test of GetTemperature: true when the point is lit. Hosts install a trace; the default says lit.</summary>
	public Func<Vec3, bool> IsLit = _ => true;
	public override int Priority => 1;
	public override bool IsPlanet => true;

	/// <summary>Extract_Bit(1..3, flags): flags above 7 yield nothing.</summary>
	public void SetFlagsV1( double flags )
	{
		bool has( int bit ) => flags <= 7 && flags >= 0 && (((int)flags >> (bit == 1 ? 0 : bit == 2 ? 1 : 2)) & 1) == 1 && bit <= 4;
		Habitat = has( 1 ); Unstable = has( 2 ); Sunburn = has( 3 );
	}

	/// <summary>planet1: CreateEnvironment(radius, gravity, atmosphere, temperature, temperature2, flags).</summary>
	public void CreatePlanet1( double radius, double gravity, double atmosphere, double temperature, double temperature2, double flags )
	{
		SetFlagsV1( flags );
		Size = Math.Max( 0, radius );
		double o2 = 0, co2 = 96.5, n = 3.5, h = 0;
		if ( Habitat ) { o2 = 21; co2 = 0.45; n = 78; h = 0.55; }
		Temperature2 = temperature2;
		CreateEnvironment( gravity, atmosphere, atmosphere, temperature, o2, co2, n, h, "Planet " + Id );
	}

	/// <summary>planet2: flags unstable=bit1, sunburn=bit2.</summary>
	public void CreatePlanet2( double radius, double gravity, double atmosphere, double pressure, double temperature, double temperature2, double o2, double co2, double n, double h, double flags, string name )
	{
		Unstable = ((int)flags & 1) == 1; Sunburn = ((int)flags & 2) == 2;
		Size = Math.Max( 0, radius );
		Temperature2 = temperature2;
		CreateEnvironment( gravity, atmosphere, pressure, temperature, o2, co2, n, h, name );
	}

	public override double GetTemperature( Vec3 pos, Action<double>? sunburn = null )
	{
		bool lit = IsLit( pos );
		if ( lit && Sunburn ) sunburn?.Invoke( 5 );
		double t = lit ? Temperature2 : Temperature;
		if ( lit && Temperature2 == 0 && Temperature2 == Temperature ) return 0;
		return t + t * ((Co2Percentage() - Co2Per) / 100) / 2;
	}
}

/// <summary>base_sb_star1 / base_sb_star2.</summary>
public class StarEnv : SbEnv
{
	public double T1, T2, T3;
	public bool Version2;
	public override int Priority => 2;
	public override bool IsStar => true;

	public void CreateStar1( double radius, double temperature )
	{
		Size = Math.Max( 0, radius ) * 2;
		CreateEnvironment( 0, 1, 100000, 0, 0, 100, 0, 0, "Star" );
		T1 = temperature;
		Temperature = temperature;
	}

	public void CreateStar2( double radius, double temp1, double temp2, double temp3, string name )
	{
		Size = Math.Max( 0, radius );
		CreateEnvironment( 0, 1, 100000, temp1, 0, 100, 0, 0, name );
		T1 = temp1; T2 = temp2; T3 = temp3; Version2 = true;
	}

	public override double GetTemperature( Vec3 pos, Action<double>? sunburn = null )
	{
		double d = SourceMath.Distance( pos, Position );
		if ( !Version2 )
		{
			double t = T1;
			if ( d < Size / 6 ) return t;
			if ( d < Size / 3 ) return t * 2 / 3;
			if ( d < Size / 2 ) return t / 3;
			if ( d < Size * 2 / 3 ) return t / 6;
			return t / 12 <= 14 ? 14 : t / 12;
		}
		if ( d < Size / 6 ) return T1;
		if ( d < Size / 3 ) return T2;
		if ( d < Size / 2 ) return T3;
		if ( d < Size * 2 / 3 ) return T3 / 2;
		return T3 / 4 <= 14 ? 14 : T3 / 4;
	}
}

/// <summary>base_cube_environment: a planet whose volume is the cube of half-extent Size around the entity.</summary>
public class CubeEnv : PlanetEnv
{
	protected override bool Inside( Vec3 pos, double dist )
	{
		var c = Position;
		return pos.X < c.X + Size && pos.X > c.X - Size && pos.Y < c.Y + Size && pos.Y > c.Y - Size && pos.Z < c.Z + Size && pos.Z > c.Z - Size;
	}
}

/// <summary>An environment owned by a gravity or climate controller; it only applies while the controller has a size.</summary>
public class ArtificialEnv : SbEnv
{
	public override int Priority => 4;
}

/// <summary>The spacebuild addon: environment lists, overrides and the periodic check.</summary>
public sealed class SbSystem
{
	/// <summary>CAF.GetAddon("Spacebuild").GetStatus().</summary>
	public bool Enabled = true;
	public readonly SpaceEnv Space = new();
	public readonly List<PlanetEnv> Planets = new();
	public readonly List<StarEnv> Stars = new();
	public readonly List<SbEnv> Environments = new();
	public int PlayerHeatDestroy, EntityHeatDestroy, PressureDamage, PlayerOverride;
	public readonly List<Func<Vec3, bool>> AirRegulators = new();
	public readonly List<object> AirRegulatorDevices = new();
	public readonly List<object> TemperatureRegulatorDevices = new();
	int nextId = 1;

	public static SbSystem Of( WireWorld w )
	{
		if ( w.Globals.TryGetValue( "sb", out var o ) && o is SbSystem s ) return s;
		var n = new SbSystem();
		w.Globals["sb"] = n;
		return n;
	}

	public T Add<T>( T env ) where T : SbEnv
	{
		env.Id = nextId++;
		if ( env is PlanetEnv p ) Planets.Add( p );
		else if ( env is StarEnv s ) Stars.Add( s );
		else Environments.Add( env );
		env.Parent ??= Space;
		return env;
	}

	public void Remove( SbEnv env )
	{
		env.Removed = true;
		if ( env is PlanetEnv p ) Planets.Remove( p );
		else if ( env is StarEnv s ) Stars.Remove( s );
		else Environments.Remove( env );
	}

	/// <summary>PerformEnvironmentCheckOnEnt: resolves the environment containing the position.</summary>
	public SbEnv Resolve( Vec3 pos, SbEnv? exclude = null )
	{
		SbEnv env = Space;
		foreach ( var p in Planets.ToArray() ) if ( p != exclude ) env = p.OnEnvironment( pos, env, Space );
		if ( env == Space ) foreach ( var s in Stars.ToArray() ) if ( s != exclude ) env = s.OnEnvironment( pos, env, Space );
		foreach ( var e in Environments.ToArray() ) if ( e != exclude && e.Size > 0 ) env = e.OnEnvironment( pos, env, Space );
		return env;
	}

	/// <summary>Entities carrying Gravity Plating (ent.grav_plate == 1, set by the grav_plate stool).</summary>
	public readonly HashSet<object> GravPlates = new();
	public bool IsGravPlated( object ent ) => GravPlates.Contains( ent );

	public void AddAirRegulator( object dev ) { if ( !AirRegulatorDevices.Contains( dev ) ) AirRegulatorDevices.Add( dev ); }
	public void RemoveAirRegulator( object dev ) => AirRegulatorDevices.Remove( dev );
	public void AddTemperatureRegulator( object dev ) { if ( !TemperatureRegulatorDevices.Contains( dev ) ) TemperatureRegulatorDevices.Add( dev ); }
	public void RemoveTemperatureRegulator( object dev ) => TemperatureRegulatorDevices.Remove( dev );
}
