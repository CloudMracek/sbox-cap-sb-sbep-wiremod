using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Space;

namespace Wire.Entities;

/// <summary>
/// base_rd3_entity: a resource-distribution unit with Active/OOO state, a multiplier, life-support damage and the RD wrappers.
/// Positions come from the engine entity, or <see cref="PosOverride"/> (tests, hosts without one).
/// </summary>
public abstract class RdDevice : WireDevice
{
	public override string ClassName => "base_rd3_entity";
	public override string PrintName => "Resource Distribution 3 Entity";
	public override string WireDebugName => PrintName;

	protected RD Rd => RD.Of( World );
	protected SbSystem Sb => SbSystem.Of( World );

	public int Active, OOO;
	/// <summary>ent_extras of the CAF stools: the device type and sub type it was made from.</summary>
	public string CafType = "", CafSubType = "";
	public double Multiplier = 1;
	public double Health = 100, MaxHealth = 100;
	public bool Shield, Exploded;
	public WireColor Colour = new( 255, 255, 255 );
	public Vec3? PosOverride;
	public double? WaterOverride;
	public readonly List<string> Sounds = new();
	/// <summary>math.random(lo, hi), inclusive; tests replace it.</summary>
	public static Func<int, int, int> Rand = ( lo, hi ) => System.Random.Shared.Next( lo, hi + 1 );
	public override bool WantsThink => true;
	/// <summary>Seconds until the next Think (self:NextThink(CurTime() + dt)); devices that think faster set it.</summary>
	protected double ThinkInterval = 1;
	public override bool Think() { NextThink( World.CurTime + ThinkInterval ); return true; }

	protected RdDevice( WireWorld w ) : base( w ) { if ( RegistersWithRd ) Rd.RegisterNonStorageDevice( this ); }

	/// <summary>ENT.Base: base_rd3_entity registers its devices (ENT:RegisterNonStorageDevice); resource_node, the pumps and the valves are base_gmodentity.</summary>
	protected virtual bool RegistersWithRd => true;

	public Vec3 Pos => PosOverride ?? GameEntity?.GetPos() ?? Vec3.Zero;
	public double WaterLevel => WaterOverride ?? GameEntity?.WaterLevel() ?? 0;
	/// <summary>WaterLevel2: the water level, or 3 when a stationary device sits in water the physics level misses.</summary>
	public double WaterLevel2 => WaterLevel;
	public virtual double GetMultiplier() => Multiplier > 0 ? Multiplier : 1;
	public void SetMultiplier( double m ) => Multiplier = m;
	public SbEnv Environment => Sb.Resolve( Pos );

	public double Dist( RdDevice o ) => SourceMath.Distance( Pos, o.Pos );

	protected void Sound( string path ) { Sounds.Add( path ); GameEntity?.EmitSound( path, 70, null, null ); }
	protected void SetColour( int v ) { Colour = new WireColor( v, v, v ); GameEntity?.SetColor( Colour ); }
	protected void SetColour( WireColor c ) { Colour = c; GameEntity?.SetColor( c ); }

	// ---- RD wrappers ----
	public void AddResource( string res, double max, double def = 0 ) { Rd.AddResource( this, res, max, def ); }
	public double ConsumeResource( string res, double amount ) => Rd.ConsumeResource( this, res, amount );
	public double SupplyResource( string res, double amount ) => Rd.SupplyResource( this, res, amount );
	public double GetResourceAmount( string res ) => Rd.GetResourceAmount( this, res );
	public double GetUnitCapacity( string res ) => Rd.GetUnitCapacity( this, res );
	public double GetNetworkCapacity( string res ) => Rd.GetNetworkCapacity( this, res );
	public void LinkTo( int netid ) => Rd.Link( this, netid );
	public void UnlinkRd() => Rd.Unlink( this );
	public int Network => Rd.GetEntityTable( this ).network;

	// ---- activation ----
	public virtual void TurnOn() { }
	public virtual void TurnOff() { }
	/// <summary>SetActive(value, caller): nil toggles.</summary>
	public virtual void SetActive( double? value, IGamePlayer? caller = null )
	{
		if ( value == null ) { if ( Active == 0 ) TurnOn(); else TurnOff(); }
		else if ( value != 0 && Active == 0 ) TurnOn();
		else if ( value == 0 && Active == 1 ) TurnOff();
	}

	public override void Use( IGamePlayer? activator, IGameEntity? caller ) { }

	// ---- life support damage ----
	public virtual void Damage() { }
	public virtual void Repair() { Health = MaxHealth; SetColour( 255 ); }
	public virtual void Destruct() { Exploded = true; Remove(); }

	/// <summary>LS.DamageLS</summary>
	public void DamageLS( double dam )
	{
		if ( Shield || MaxHealth == 0 ) return;
		dam = Math.Floor( dam / 2 );
		if ( Health > 0 )
		{
			Health -= dam;
			if ( Health <= MaxHealth / 2 ) Damage();
		}
		double[] vals = { 200, 175, 150, 125, 100, 75 };
		for ( int i = 0; i < 6; i++ )
			if ( Health <= MaxHealth / (i + 2) ) { SetColour( (int)vals[i] ); }
		if ( Health <= 0 ) { SetColour( 50 ); Destruct(); }
	}

	public virtual void OnTakeDamage( double amount ) { if ( !Shield ) DamageLS( amount ); }

	protected override void OnRemove()
	{
		Rd.Unlink( this );
		Rd.RemoveRDEntity( this );
		Sb.RemoveAirRegulator( this );
		Sb.RemoveTemperatureRegulator( this );
	}

	/// <summary>Wire NORMAL outputs carry doubles; integer literals from the Lua ports are widened here.</summary>
	protected new void Out( string name, double value ) => WireLib.TriggerOutput( this, name, value );
	protected new void Out( string name, object value ) => WireLib.TriggerOutput( this, name, value );
	protected void OnOffOutput( string name = "On" ) => Out( name, (double)Active );
}
