using System;
using System.Collections.Generic;
using Wire.Space;

namespace Wire.Entities;

/// <summary>The storage_* template: a Vent input, damage that leaks, and wire outputs of the stored amount and the network capacity.</summary>
public abstract class StorageDevice : RdDevice
{
	public int Damaged;
	public bool Vent;
	/// <summary>self.mass (default mass) and the mass derived from the contents.</summary>
	public double BaseMass = 10, Mass = 10;
	/// <summary>self.MAXRESOURCE: the capacity of this unit alone.</summary>
	public double MaxResource;
	public bool LeakSoundOn;

	protected StorageDevice( WireWorld w, string[] outputs ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Vent" } );
		WireLib.CreateOutputs( this, outputs, new[] { "NORMAL", "NORMAL" } );
	}

	protected abstract string Res { get; }
	protected virtual double MassFactor => 0.02;
	protected abstract void Leak();
	protected abstract void UpdateWireOutput();

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name == "Vent" ) Vent = value is double d && d == 1;
	}

	public override void Damage() { if ( Damaged == 0 ) { Damaged = 1; LeakSoundOn = true; Sounds.Add( "PhysicsCannister.ThrusterLoop" ); } }
	public override void Repair() { base.Repair(); Damaged = 0; LeakSoundOn = false; }

	public void UpdateMass()
	{
		double div = Wire.Gmod.math.Round( MaxResource > 0 ? GetNetworkCapacity( Res ) / MaxResource : 0 );
		if ( div == 0 ) return;
		Mass = BaseMass + GetResourceAmount( Res ) * MassFactor / div;
		var phys = GameEntity?.GetPhysicsObject();
		if ( phys != null && phys.IsValid && phys.GetMass() != Mass ) { phys.SetMass( Mass ); phys.Wake(); }
	}

	public override bool Think()
	{
		if ( Damaged == 1 || Vent ) Leak();
		AfterLeak();
		UpdateWireOutput();
		UpdateMass();
		return base.Think();
	}

	protected virtual void AfterLeak() { }
}

/// <summary>storage_energy: an energy cell that discharges (and zaps swimmers) when damaged or vented.</summary>
public sealed class StorageEnergy : StorageDevice
{
	public override string ClassName => "storage_energy";
	public override string PrintName => "Energy Cell";
	public int Zaps;
	public StorageEnergy( WireWorld w ) : base( w, new[] { "Energy", "Max Energy" } ) { }
	protected override string Res => "energy";

	protected override void Leak()
	{
		double energy = GetResourceAmount( "energy" );
		if ( energy <= 0 ) return;
		if ( WaterLevel2 > 0 )
		{
			Zaps++;
			var g = World.Game;
			if ( g != null )
				foreach ( var e in g.FindInSphere( Pos, 600 ) )
					if ( e is IGamePlayer p && p.WaterLevel() > 0 ) { Zaps++; p.TakeDamage( energy / 100, null, null ); }
			ConsumeResource( "energy", energy );
		}
		else if ( Rand( 1, 10 ) < 2 )
		{
			Zaps++;
			ConsumeResource( "energy", Rand( 200, 2000 ) );
		}
	}

	protected override void UpdateWireOutput()
	{
		Out( "Energy", GetResourceAmount( "energy" ) );
		Out( "Max Energy", GetNetworkCapacity( "energy" ) );
	}
}

/// <summary>storage_gas: oxygen, carbon dioxide, hydrogen or nitrogen; leaks into the environment.</summary>
public sealed class StorageGas : StorageDevice
{
	public override string ClassName => "storage_gas";
	public override string PrintName => "Gas Tank";
	public string Resource = "oxygen";
	public StorageGas( WireWorld w ) : base( w, new[] { "Storage", "Max Storage" } ) { }
	protected override string Res => Resource;

	int GasId => Resource switch { "oxygen" => Gas.O2, "carbon dioxide" => Gas.Co2, "hydrogen" => Gas.H, "nitrogen" => Gas.N, _ => -2 };

	protected override void Leak()
	{
		double air = GetResourceAmount( Resource );
		double am = Wire.Gmod.math.Round( MaxResource > 0 ? air / MaxResource * 1000 : 0 );
		double moved = air >= am ? am : air;
		ConsumeResource( Resource, moved );
		if ( GasId != -2 ) Environment.Convert( Gas.Empty, GasId, moved );
		if ( air < am ) LeakSoundOn = false;
	}

	protected override void UpdateWireOutput()
	{
		Out( "Storage", GetResourceAmount( Resource ) );
		Out( "Max Storage", GetNetworkCapacity( Resource ) );
	}

	protected override void OnRemove()
	{
		double air = GetResourceAmount( Resource );
		if ( GasId != -2 ) Environment.Convert( Gas.Empty, GasId, air );
		base.OnRemove();
	}
}

/// <summary>A liquid tank (water, heavy water, liquid nitrogen, hot liquid nitrogen): loses 100 a second while leaking.</summary>
public abstract class LiquidTank : StorageDevice
{
	protected LiquidTank( WireWorld w, string[] outputs ) : base( w, outputs ) { }
	protected abstract string[] OutNames { get; }

	protected override void Leak()
	{
		double c = GetResourceAmount( Res );
		if ( c >= 100 ) ConsumeResource( Res, 100 );
		else { ConsumeResource( Res, c ); LeakSoundOn = false; }
	}

	protected override void UpdateWireOutput()
	{
		Out( OutNames[0], GetResourceAmount( Res ) );
		Out( OutNames[1], GetNetworkCapacity( Res ) );
	}
}

public sealed class StorageLiquidWater : LiquidTank
{
	public override string ClassName => "storage_liquid_water";
	public override string PrintName => "Water Tank";
	public StorageLiquidWater( WireWorld w ) : base( w, new[] { "Water", "Max Water" } ) { }
	protected override string Res => "water";
	protected override double MassFactor => 0.3;
	protected override string[] OutNames => new[] { "Water", "Max Water" };
}

public sealed class StorageLiquidHvywater : LiquidTank
{
	public override string ClassName => "storage_liquid_hvywater";
	public override string PrintName => "Heavy Water Tank";
	public StorageLiquidHvywater( WireWorld w ) : base( w, new[] { "Heavy Water", "Max Heavy Water" } ) { }
	protected override string Res => "heavy water";
	protected override double MassFactor => 0.15;
	protected override string[] OutNames => new[] { "Heavy Water", "Max Heavy Water" };
}

public sealed class StorageLiquidNitrogen : LiquidTank
{
	public override string ClassName => "storage_liquid_nitrogen";
	public override string PrintName => "Liquid Nitrogen Tank";
	public StorageLiquidNitrogen( WireWorld w ) : base( w, new[] { "Liquid Nitrogen", "Max Liquid Nitrogen" } ) { }
	protected override string Res => "liquid nitrogen";
	protected override double MassFactor => 0.03;
	protected override string[] OutNames => new[] { "Liquid Nitrogen", "Max Liquid Nitrogen" };
}

public sealed class StorageHotLiquidNitrogen : LiquidTank
{
	public override string ClassName => "storage_hot_liquid_nitrogen";
	public override string PrintName => "Hot Liquid Nitrogen Tank";
	public StorageHotLiquidNitrogen( WireWorld w ) : base( w, new[] { "Hot Liquid Nitrogen", "Max Hot Liquid Nitrogen" } ) { }
	protected override string Res => "hot liquid nitrogen";
	protected override double MassFactor => 0.12;
	protected override string[] OutNames => new[] { "Hot Liquid Nitrogen", "Max Hot Liquid Nitrogen" };
}

/// <summary>storage_gas_steam: steam leaks as hydrogen and oxygen and condenses to water when the planet is cold.</summary>
public sealed class StorageGasSteam : StorageDevice
{
	public override string ClassName => "storage_gas_steam";
	public override string PrintName => "Steam Tank";
	public StorageGasSteam( WireWorld w ) : base( w, new[] { "Steam", "Max Steam" } ) { }
	protected override string Res => "steam";

	void Release( double amount )
	{
		var env = Environment;
		env.Convert( Gas.Empty, Gas.H, amount * 2 );
		env.Convert( Gas.Empty, Gas.O2, Wire.Gmod.math.Round( amount / 2 ) );
	}

	protected override void Leak()
	{
		double air = GetResourceAmount( "steam" );
		if ( air >= 100 )
		{
			ConsumeResource( "steam", 100 );
			var env = Environment;
			env.Convert( Gas.Empty, Gas.H, 200 );
			env.Convert( Gas.Empty, Gas.O2, 50 );
		}
		else { ConsumeResource( "steam", air ); Release( air ); LeakSoundOn = false; }
	}

	void Condense( double dif )
	{
		double div = Wire.Gmod.math.Round( MaxResource > 0 ? GetNetworkCapacity( "steam" ) / MaxResource : 0 );
		if ( div == 0 ) return;
		double actual = Math.Ceiling( GetResourceAmount( "steam" ) / div );
		double remove = Math.Ceiling( Math.Ceiling( 0.1 * actual ) * dif );
		ConsumeResource( "steam", remove );
		SupplyResource( "water", remove );
	}

	/// <summary>Whether spacebuild is running (GetStatus); without it steam condenses at a fixed rate.</summary>
	public bool SpacebuildOn = true;

	protected override void AfterLeak()
	{
		if ( SpacebuildOn )
		{
			SbEnv? planet = null;
			for ( var e = Environment; e != null; e = e.Parent ) if ( e.IsPlanet ) { planet = e; break; }
			if ( planet != null )
			{
				double t = planet.GetTemperature( Pos );
				if ( t < 350 ) Condense( Math.Floor( (350 - t) / 30 ) );
			}
		}
		else Condense( 0.5 );
	}

	protected override void UpdateWireOutput()
	{
		Out( "Steam", GetResourceAmount( "steam" ) );
		Out( "Max Steam", GetNetworkCapacity( "steam" ) );
	}

	protected override void OnRemove()
	{
		double air = GetResourceAmount( "steam" );
		ConsumeResource( "steam", air );
		Release( air );
		base.OnRemove();
	}
}

/// <summary>storage_cache: every resource in one box, with per-resource vent and leak switches.</summary>
public sealed class StorageCache : StorageDevice
{
	public override string ClassName => "storage_cache";
	public override string PrintName => "Storage Cache";
	public bool VentEn, VentOxy, VentCo2, VentHyd, VentNit, VentWat, VentHwWat, VentLnit;
	public double VentAmount = 1000;
	protected override string Res => "energy";
	protected override void Leak() { }
	public StorageCache( WireWorld w ) : base( w, new[] { "Energy", "Max Energy" } )
	{
		WireLib.AdjustInputs( this, new[] { "Vent Amount", "Expel Energy", "Vent Oxygen", "Vent Co2", "Vent Hydrogen", "Vent Nitrogen", "Leak Water", "Leak Heavy Water", "Leak Liquid Nitrogen" } );
		var names = new[] { "Energy", "Oxygen", "Co2", "Hydrogen", "Nitrogen", "Liquid Nit", "Water", "Hvy Water", "Max Energy", "Max Oxygen", "Max Co2", "Max Hydrogen", "Max Nitrogen", "Max Water", "Max Hvy Water", "Max Liquid Nit" };
		var types = new string[names.Length];
		for ( int i = 0; i < types.Length; i++ ) types[i] = "NORMAL";
		WireLib.AdjustOutputs( this, names, types );
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		var v = value is double d ? d : 0;
		bool on = v == 1;
		switch ( name )
		{
			case "Vent Amount": VentAmount = v != 0 ? Math.Abs( v ) : 1000; break;
			case "Expel Energy": VentEn = on; break;
			case "Vent Oxygen": VentOxy = on; break;
			case "Vent Co2": VentCo2 = on; break;
			case "Vent Hydrogen": VentHyd = on; break;
			case "Vent Nitrogen": VentNit = on; break;
			case "Leak Water": VentWat = on; break;
			// upstream sets venthwat on enabling but venthwwat on disabling, and Think reads venthwat: once on it stays on
			case "Leak Heavy Water": if ( on ) VentHwWat = true; else VentHwWatTypo = false; break;
			case "Leak Liquid Nitrogen": VentLnit = on; break;
		}
	}
	/// <summary>The never-read venthwat of the Lua typo.</summary>
	public bool VentHwWatTypo;

	void VentGas( string res, int id )
	{
		double air = GetResourceAmount( res );
		double amt = Math.Min( air, VentAmount );
		if ( amt <= 0 ) return;
		ConsumeResource( res, amt );
		Environment.Convert( Gas.Empty, id, amt );
	}

	void Drain( string res )
	{
		double amt = Math.Min( GetResourceAmount( res ), VentAmount );
		if ( amt > 0 ) ConsumeResource( res, amt );
	}

	void ExpEnergy()
	{
		double energy = GetResourceAmount( "energy" );
		if ( energy <= 0 ) return;
		if ( WaterLevel > 0 )
		{
			var g = World.Game;
			if ( g != null )
				foreach ( var e in g.FindInSphere( Pos, 600 ) )
					if ( e is IGamePlayer p && p.WaterLevel() > 0 ) p.TakeDamage( p.WaterLevel() * energy / 100, null, null );
			ConsumeResource( "energy", Math.Min( energy, GetUnitCapacity( "energy" ) ) );
		}
		else ConsumeResource( "energy", Math.Min( energy, VentAmount ) );
	}

	public override bool Think()
	{
		bool d = Damaged == 1;
		if ( d || VentEn ) ExpEnergy();
		if ( d || VentOxy ) VentGas( "oxygen", Gas.O2 );
		if ( d || VentNit ) VentGas( "nitrogen", Gas.N );
		if ( d || VentHyd ) VentGas( "hydrogen", Gas.H );
		if ( d || VentCo2 ) VentGas( "carbon dioxide", Gas.Co2 );
		if ( d || VentWat ) Drain( "water" );
		if ( d || VentHwWat ) Drain( "heavy water" );
		if ( d || VentLnit ) Drain( "liquid nitrogen" );
		UpdateWireOutput();
		UpdateMass();
		NextThink( World.CurTime + ThinkInterval );
		return true;
	}

	protected override void UpdateWireOutput()
	{
		Out( "Energy", GetResourceAmount( "energy" ) );
		Out( "Oxygen", GetResourceAmount( "oxygen" ) );
		Out( "Co2", GetResourceAmount( "carbon dioxide" ) );
		Out( "Hydrogen", GetResourceAmount( "hydrogen" ) );
		Out( "Nitrogen", GetResourceAmount( "nitrogen" ) );
		Out( "Liquid Nit", GetResourceAmount( "liquid nitrogen" ) );
		Out( "Water", GetResourceAmount( "water" ) );
		Out( "Hvy Water", GetResourceAmount( "heavy water" ) );
		Out( "Max Energy", GetNetworkCapacity( "energy" ) );
		Out( "Max Oxygen", GetNetworkCapacity( "oxygen" ) );
		Out( "Max Co2", GetNetworkCapacity( "carbon dioxide" ) );
		Out( "Max Hydrogen", GetNetworkCapacity( "hydrogen" ) );
		Out( "Max Nitrogen", GetNetworkCapacity( "nitrogen" ) );
		Out( "Max Water", GetNetworkCapacity( "water" ) );
		Out( "Max Hvy Water", GetNetworkCapacity( "heavy water" ) );
		Out( "Max Liquid Nit", GetNetworkCapacity( "liquid nitrogen" ) );
	}

	protected override void OnRemove()
	{
		var env = Environment;
		env.Convert( Gas.Empty, Gas.O2, GetResourceAmount( "oxygen" ) );
		env.Convert( Gas.Empty, Gas.Co2, GetResourceAmount( "carbon dioxide" ) );
		env.Convert( Gas.Empty, Gas.H, GetResourceAmount( "hydrogen" ) );
		env.Convert( Gas.Empty, Gas.N, GetResourceAmount( "nitrogen" ) );
		base.OnRemove();
	}
}
