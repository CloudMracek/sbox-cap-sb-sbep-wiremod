using System;
using System.Collections.Generic;
using Wire.Space;

namespace Wire.Entities;

/// <summary>livable_module (SBEP): a habitable hull section; a climate controller the size of its own model, energy costs by size class only.</summary>
public class LivableModule : EnvDevice
{
	public override string ClassName => "livable_module";
	public override string PrintName => "SBEP Habitable module";
	public override string WireDebugName => PrintName;
	readonly ArtificialEnv env = new();
	public override SbEnv Env => env;
	public int Damaged;
	double? maxSize, currentSize;
	/// <summary>self.maxsize: the bounding radius of the model, read when the module is first needed.</summary>
	public double MaxSize { get => maxSize ??= GameEntity?.BoundingRadius() ?? 0; set => maxSize = value; }
	public double CurrentSize { get => currentSize ??= MaxSize; set => currentSize = value; }
	public double MaxO2Level = 100;

	public SbEnv? Outer => Sb.Resolve( Pos, env );

	public LivableModule( WireWorld w ) : base( w )
	{
		Reg( env );
		env.CreateEnvironment( 1, 1, 1, 0, 0, 0, 0, 0, null );
		WireLib.CreateInputs( this, new[] { "On", "Gravity", "Max O2 level" } );
		WireLib.CreateOutputs( this, new[] { "On", "Oxygen-Level", "Temperature", "Gravity", "Damaged" }, new[] { "NORMAL", "NORMAL", "NORMAL", "NORMAL", "NORMAL" } );
	}

	double M => Math.Ceiling( MaxSize / 1024 );

	public override void TurnOn()
	{
		if ( Active != 0 ) return;
		Sound( "apc_engine_start" );
		Active = 1;
		var outer = Outer;
		env.Parent = outer;
		env.UpdateSize( env.Size, CurrentSize );
		if ( outer != null && !outer.IsSpace )
			env.O2 += outer.Convert( Gas.O2, Gas.Empty, Wire.Gmod.math.Round( env.Max / 18 ) );
		Out( "On", Active );
		OOO = 1;
	}

	public override void TurnOff()
	{
		if ( Active != 1 ) return;
		GameEntity?.StopSound( "apc_engine_start" );
		Sound( "apc_engine_stop" );
		Active = 0;
		var outer = Outer;
		env.Parent = outer;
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
		else if ( name == "Gravity" ) env.Gravity = v <= 0 ? 0 : v;
		else if ( name == "Max O2 level" ) MaxO2Level = Math.Clamp( Wire.Gmod.math.Round( v ), 0, 100 );
	}

	public override void Damage()
	{
		if ( Damaged == 0 ) Damaged = 1;
		if ( Active == 1 && Rand( 1, 10 ) <= 3 ) TurnOff();
	}

	public override void Repair() { base.Repair(); Damaged = 0; }

	public override void Destruct() { Sb.Remove( env ); base.Destruct(); }

	protected override void OnRemove()
	{
		GameEntity?.StopSound( "apc_engine_start" );
		base.OnRemove();
	}

	public override Dictionary<string, object> Settings => new() { ["Active"] = (double)Active, ["damaged"] = (double)Damaged };

	/// <summary>MakeLivableModule: restores the damage and switches on again when it was on.</summary>
	public void Restore( IReadOnlyDictionary<string, object> s )
	{
		Damaged = (int)Num( s, "damaged", 0 );
		if ( Num( s, "Active", 0 ) == 1 ) TurnOn();
	}

	void Heat( double m )
	{
		double t = env.Temperature;
		double step = t + 60 <= 303 ? 60 : t + 30 <= 303 ? 30 : t + 15 <= 303 ? 15 : 5;
		double e = step switch { 60 => 24, 30 => 12, 15 => 6, _ => 2 };
		ConsumeResource( "energy", e * m );
		double energy = GetResourceAmount( "energy" );
		if ( energy > step * m ) { env.Temperature += step; ConsumeResource( "energy", step * m ); }
		else { env.Temperature += Math.Ceiling( energy / step * m * step ); ConsumeResource( "energy", energy ); }
	}

	void Cool( double m, double coolant, double coolant2 )
	{
		double t = env.Temperature;
		double step = t - 60 >= 288 ? 60 : t - 30 >= 288 ? 30 : t - 15 >= 288 ? 15 : 5;
		double e = step switch { 60 => 24, 30 => 12, 15 => 6, _ => 2 };
		double nit = step switch { 60 => 12, 30 => 6, 15 => 3, _ => 1 };
		double wat = step;
		ConsumeResource( "energy", e * m );
		if ( coolant2 > nit * m ) { env.Temperature -= step; ConsumeResource( "nitrogen", nit * m ); }
		else if ( coolant > wat * m ) { env.Temperature -= step; ConsumeResource( "water", wat * m ); }
		else if ( coolant2 > 0 ) { env.Temperature -= Math.Ceiling( coolant2 / nit * m * step ); ConsumeResource( "nitrogen", coolant2 ); }
		else if ( coolant > 0 ) { env.Temperature -= Math.Ceiling( coolant / wat * m * step ); ConsumeResource( "water", coolant ); }
	}

	/// <summary>ENT:Climate_Control: holds the module's air and temperature steady while it is on.</summary>
	public void ClimateControl()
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
			double m = M;
			double energy = GetResourceAmount( "energy" );
			if ( energy == 0 || energy < 3 * m ) { TurnOff(); return; }
			double airRes = GetResourceAmount( "oxygen" );
			double coolant = GetResourceAmount( "water" );
			double coolant2 = GetResourceAmount( "nitrogen" );
			if ( env.O2 < env.Max * (MaxO2Level / 100) )
			{
				double needed = 5 * m, mul = 1;
				if ( energy < needed ) { mul = energy / needed; ConsumeResource( "energy", energy ); }
				else ConsumeResource( "energy", needed );
				double air = Math.Ceiling( 1500 * mul );
				if ( airRes < air ) air = airRes;
				if ( env.Co2 > 0 ) { double a = env.Convert( Gas.Co2, Gas.O2, air ); ConsumeResource( "oxygen", a ); SupplyResource( "carbon dioxide", a ); }
				else if ( env.N > 0 ) { double a = env.Convert( Gas.N, Gas.O2, air ); ConsumeResource( "oxygen", a ); SupplyResource( "nitrogen", a ); }
				else if ( env.H > 0 ) { double a = env.Convert( Gas.H, Gas.O2, air ); ConsumeResource( "oxygen", a ); SupplyResource( "hydrogen", a ); }
				else { ConsumeResource( "oxygen", air ); env.O2 += air; }
			}
			else if ( env.O2 > env.Max ) SupplyResource( "oxygen", env.O2 - env.Max );
			if ( pressure > 1 ) ConsumeResource( "energy", (pressure - 1) * 2 * m );
			if ( temperature < env.Temperature ) env.Temperature -= Math.Ceiling( (env.Temperature - temperature) / 100 );
			else if ( temperature > env.Temperature ) env.Temperature += Math.Ceiling( (temperature - env.Temperature) / 100 );
			if ( env.Temperature < 288 ) Heat( m );
			else if ( env.Temperature > 303 ) Cool( m, coolant, coolant2 );
		}
		Out( "Oxygen-Level", env.O2Percentage() );
		Out( "Temperature", env.Temperature );
		Out( "Gravity", env.Gravity );
		Out( "Damaged", (double)Damaged );
	}

	public override bool Think()
	{
		ClimateControl();
		NextThink( World.CurTime + 1 );
		return true;
	}
}

/// <summary>sbep_base_sprite: a glow sprite that follows an entity and removes itself ten seconds after the entity is gone.</summary>
public class SbepSprite : WireDevice
{
	public override string ClassName => "sbep_base_sprite";
	public override string PrintName => "SBEP Sprite";
	public override bool WantsThink => true;

	/// <summary>SRT: sprite type -> RotMode.</summary>
	public static readonly Dictionary<string, bool> Types = new()
	{
		["SWSH"] = false, ["SWDH"] = false, ["DWSH"] = false, ["DWDH"] = false, ["ESML"] = true, ["ELRG"] = true, ["INSR"] = false,
		["LRC1"] = false, ["LRC2"] = false, ["LRC3"] = false, ["LRC4"] = false, ["LRC5"] = false, ["LRC6"] = false, ["MBSH"] = false,
		["MOD1x1"] = false, ["MOD2x1"] = false, ["MOD3x1"] = false, ["MOD3x2"] = false, ["MOD1x1e"] = false, ["MOD3x2e"] = false,
	};

	public string Type = "SWSH";
	public bool RotMode;
	public IGameEntity? SEO;
	public Vec3? Offset;
	public Ang? Dir;
	public bool Following;
	double td, ts;
	bool set;

	public SbepSprite( WireWorld w ) : base( w ) { ts = w.CurTime; }

	/// <summary>ENT:SetSpriteType: false for an unknown type.</summary>
	public bool SetSpriteType( string type )
	{
		if ( !Types.TryGetValue( type, out var rot ) ) return false;
		Type = type;
		RotMode = rot;
		return true;
	}

	public string GetSpriteType() => Type;

	public override bool Think()
	{
		if ( td > 0 && World.CurTime > ts + td ) { Remove(); return false; }
		if ( SEO is not { IsValid: true } )
		{
			if ( !set ) { ts = World.CurTime; set = true; }
			td = 10;
			return false;
		}
		td = 0;
		if ( Offset == null || Dir == null ) Following = false;
		if ( Following )
		{
			var me = GameEntity;
			me?.SetPos( SEO.LocalToWorld( Offset!.Value ) );
			me?.SetAngles( SEO.LocalToWorldAngles( Dir!.Value ) );
		}
		NextThink( World.CurTime + 0.02 );
		return true;
	}

	/// <summary>PreEntityCopy / PostEntityPaste: sprites are not duplicated.</summary>
	public void PreEntityCopy() => Remove();
}
