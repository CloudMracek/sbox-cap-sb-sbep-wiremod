using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>
/// lua/entities/other_dispenser/shared.lua and init.lua: the Suit Dispenser. cl_init.lua only includes shared.lua.
/// </summary>
public class OtherDispenser : BaseRd3Entity
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_rd3_entity"
	// ENT.PrintName = "Suit Dispenser"
	static OtherDispenser()
	{
		list.Set( "LSEntOverlayText", "other_dispenser", new Dictionary<string, object?> { ["resnames"] = new List<object?> { "oxygen", "energy", "water", "nitrogen" } } );
		util.PrecacheSound( "ambient.steam01" );
	}
	public OtherDispenser() { PrintName = "Suit Dispenser"; }

	// AddCSLuaFile( "cl_init.lua" )
	// AddCSLuaFile( "shared.lua" )
	// util.PrecacheSound(...): in the static constructor, as the Lua runs them when the file loads

	// include('shared.lua')

	public int damaged;
	public string? WireDebugName;
	// self.air, self.energy, self.coolant, self.coolant2 (fields of the entity table)
	double energy { get => N( this["energy"] ); set => this["energy"] = value; }
	double selfair { get => N( this["air"] ); set => this["air"] = value; }
	double coolant { get => N( this["coolant"] ); set => this["coolant"] = value; }
	double coolant2 { get => N( this["coolant2"] ); set => this["coolant2"] = value; }

	public override void Initialize()
	{
		base.Initialize(); // self.BaseClass.Initialize(self)
		damaged = 0;
		AddResource( "oxygen", 0 );
		AddResource( "energy", 0 );
		AddResource( "water", 0 );
		AddResource( "nitrogen", 0 );
		if ( WireAddon )
		{
			WireDebugName = PrintName;
		}
	}

	public virtual void Damage()
	{
		if ( (damaged == 0) ) damaged = 1;
	}

	public override void Repair()
	{
		base.Repair(); // self.BaseClass.Repair(self)
		SetColor( new WireColor( 255, 255, 255, 255 ) );
		damaged = 0;
	}

	public virtual void Destruct()
	{
		if ( LSAddon != null )
		{
			LSAddon.Destruct( this, true );
		}
	}

	static void quiet_steam( Entity ent )
	{
		ent.StopSound( "ambient.steam01" );
	}

	const double MaxAmount = 4000;
	const double Multiplier = 1.5;
	const double Divider = 1 / Multiplier;

	public override void SetActive( double? value, Entity? caller = null )
	{
		selfair = GetResourceAmount( "oxygen" );
		energy = GetResourceAmount( "energy" );
		coolant = GetResourceAmount( "water" );
		coolant2 = GetResourceAmount( "nitrogen" );

		var suit = (caller ?? throw new InvalidOperationException( "attempt to index local 'caller' (a nil value)" ))["suit"] as Dictionary<string, object?> ?? throw new InvalidOperationException( "attempt to index field 'suit' (a nil value)" );

		var air_needed = math.ceil( (MaxAmount - N( suit["air"] )) * Divider );
		if ( (air_needed < selfair) )
		{
			ConsumeResource( "oxygen", air_needed );
			suit["air"] = MaxAmount;
		}
		else if ( (selfair > 0) )
		{
			suit["air"] = N( suit["air"] ) + math.floor( selfair * Multiplier );
			ConsumeResource( "oxygen", selfair );
		}

		var energy_needed = math.ceil( (MaxAmount - N( suit["energy"] )) * Divider );
		if ( (energy_needed < energy) )
		{
			ConsumeResource( "energy", energy_needed );
			suit["energy"] = MaxAmount;
		}
		else if ( (energy > 0) )
		{
			suit["energy"] = N( suit["energy"] ) + math.floor( energy * Multiplier );
			ConsumeResource( "energy", energy );
		}

		var nitrogen_needed = math.ceil( ((MaxAmount - N( suit["coolant"] )) * Divider) / 2 );
		if ( (nitrogen_needed < coolant2) )
		{
			ConsumeResource( "nitrogen", nitrogen_needed );
			suit["coolant"] = MaxAmount;
		}
		else if ( (coolant2 > 0) )
		{
			suit["coolant"] = N( suit["coolant"] ) + math.floor( coolant2 * 2 * Multiplier );
			ConsumeResource( "nitrogen", coolant2 );
		}

		var coolant_needed = math.ceil( (MaxAmount - N( suit["coolant"] )) * Divider );
		if ( (coolant_needed < coolant) )
		{
			ConsumeResource( "water", coolant_needed );
			suit["coolant"] = MaxAmount;
		}
		else if ( (coolant > 0) )
		{
			suit["coolant"] = N( suit["coolant"] ) + math.floor( coolant * Multiplier );
			ConsumeResource( "water", coolant );
		}

		caller.EmitSound( "ambient.steam01" );
		timer.Simple( 3, () => quiet_steam( caller ) );
	}

	public override bool HasMethod( string name ) => name is "Damage" or "Destruct" || base.HasMethod( name );

	public override object? Call( string name, params object?[] args )
	{
		switch ( name )
		{
			case "Damage": Damage(); return null;
			case "Destruct": Destruct(); return null;
		}
		return base.Call( name, args );
	}
}
