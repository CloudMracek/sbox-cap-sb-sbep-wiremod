using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>
/// lua/entities/base_gravity_control/shared.lua and init.lua: the Gravity Regulator (ENT.Base = "base_sb_environment").
/// cl_init.lua only includes shared.lua.
/// </summary>
public class BaseGravityControl : BaseSbEnvironment
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_sb_environment"
	// ENT.PrintName = "Gravity Regulator"
	static BaseGravityControl()
	{
		list.Set( "LSEntOverlayText", "base_gravity_control", new Dictionary<string, object?> { ["HasOOO"] = true, ["resnames"] = new List<object?> { "energy" } } );
		util.PrecacheSound( "apc_engine_start" );
		util.PrecacheSound( "apc_engine_stop" );
		util.PrecacheSound( "common/warning.wav" );
	}
	public BaseGravityControl() { PrintName = "Gravity Regulator"; }

	// AddCSLuaFile("cl_init.lua")
	// AddCSLuaFile("shared.lua")
	// util.PrecacheSound(...): in the static constructor, as the Lua runs them when the file loads

	// include('shared.lua')
	const double Energy_Increment = 25;

	public int damaged;
	public double currentsize, maxsize;
	public string? WireDebugName;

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
		currentsize = 1024;
		maxsize = 1024;
		if ( WireAddon )
		{
			WireDebugName = PrintName;
			this["Inputs"] = Wire_CreateInputs( this, new[] { "On", "Radius", "Gravity" } );
			this["Outputs"] = Wire_CreateOutputs( this, new[] { "On", "Gravity" } );
		}
		else
		{
			this["Inputs"] = new List<Dictionary<string, object?>> { new() { ["Name"] = "On" }, new() { ["Name"] = "Radius" }, new() { ["Name"] = "Gravity" } };
		}
	}

	public virtual void TurnOn( Entity? caller = null )
	{
		if ( ActiveIs( 0 ) )
		{
			EmitSound( "apc_engine_start" );
			this["Active"] = 1.0;
			sbenvironment["size"] = currentsize;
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
			sbenvironment["size"] = 0.0;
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
		else if ( (iname == "Radius") )
		{
			if ( N( value ) >= 0 && N( value ) < maxsize )
			{
				if ( ActiveIs( 1 ) )
				{
					sbenvironment["size"] = value;
				}
				currentsize = N( value );
			}
			else
			{
				if ( ActiveIs( 1 ) )
				{
					sbenvironment["size"] = maxsize;
				}
				currentsize = maxsize;
			}
		}
		else if ( (iname == "Gravity") )
		{
			double gravity = 1;
			if ( N( value ) <= 0 )
			{
				gravity = 0;
			}
			sbenvironment["gravity"] = gravity;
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

	public override bool Think()
	{
		base.Think(); // self.BaseClass.Think(self)
		if ( ActiveIs( 1 ) )
		{
			double dif = 1;
			if ( T( environment ) )
			{
				if ( N( SB.Call( environment, "GetGravity" ) ) < 0.1 )
				{
					dif = N( sbenvironment["gravity"] ) / 0.1;
				}
				else
				{
					dif = N( sbenvironment["gravity"] ) / N( SB.Call( environment, "GetGravity" ) );
				}
			}
			if ( (N( GetResourceAmount( "energy" ) ) < math.Round( (Energy_Increment * N( GetMultiplier() )) + (Energy_Increment * dif * N( GetMultiplier() )) )) )
			{
				EmitSound( "common/warning.wav" );
				TurnOff();
			}
			else
			{
				ConsumeResource( "energy", math.Round( (Energy_Increment * N( GetMultiplier() )) + (Energy_Increment * dif * N( GetMultiplier() )) ) );
			}
		}
		NextThink( CurTime() + 1 );
		return true;
	}

	//Overrides

	public override object? OnEnvironment( object? ent, object? environment_, object? space )
	{
		if ( !T( ent ) ) return null;

		if ( ((Entity)ent!).GetClass() == GetClass() )
		{
			if ( ReferenceEquals( environment, ent ) ) return null;
		}

		base.OnEnvironment( ent, null, null ); // self.BaseClass.OnEnvironment(self, ent): the function returns nothing
		return null;
	}

	public override double GetO2Percentage()
	{
		if ( T( environment ) )
		{
			return N( SB.Call( environment, "GetO2Percentage" ) );
		}
		return 0;
	}

	public override double GetEmptyAirPercentage()
	{
		if ( T( environment ) )
		{
			return N( SB.Call( environment, "GetEmptyAirPercentage" ) );
		}
		return 0;
	}

	public override double GetCO2Percentage()
	{
		if ( T( environment ) )
		{
			return N( SB.Call( environment, "GetCO2Percentage" ) );
		}
		return 0;
	}

	public override double GetNPercentage()
	{
		if ( T( environment ) )
		{
			return N( SB.Call( environment, "GetNPercentage" ) );
		}
		return 0;
	}

	public override double GetHPercentage()
	{
		if ( T( environment ) )
		{
			return N( SB.Call( environment, "GetHPercentage" ) );
		}
		return 0;
	}

	public override object? ChangeAtmosphere( object? newatmosphere )
	{
		if ( T( environment ) )
		{
			return SB.Call( environment, "ChangeAtmosphere", newatmosphere );
		}
		return null;
	}

	public override object? GetGravity()
	{
		if ( ActiveIs( 1 ) )
		{
			return T( Get( sbenvironment, "gravity" ) ) ? sbenvironment["gravity"] : 0.0;
		}
		else if ( T( environment ) )
		{
			return SB.Call( environment, "GetGravity" );
		}
		return 0.0;
	}

	public override void UpdatePressure( object? ent )
	{
		if ( T( environment ) )
		{
			SB.Call( environment, "UpdatePressure", ent );
		}
	}

	public override object? Convert( object? air1, object? air2, object? value )
	{
		if ( T( environment ) )
		{
			return SB.Call( environment, "Convert", air1, air2, value );
		}
		return 0.0;
	}

	public override object? GetAtmosphere()
	{
		if ( T( environment ) )
		{
			return SB.Call( environment, "GetAtmosphere" );
		}
		return 0.0;
	}

	public override object? ChangeGravity( object? newgravity )
	{
		if ( T( newgravity ) && N( newgravity ) >= 0 )
		{
			sbenvironment["gravity"] = newgravity;
		}
		return null;
	}

	public override object? GetPressure()
	{
		if ( T( environment ) )
		{
			return SB.Call( environment, "GetPressure" );
		}
		return 0.0;
	}

	public override object? GetTemperature( object? ent = null )
	{
		if ( T( environment ) )
		{
			return SB.Call( environment, "GetTemperature", ent );
		}
		return 0.0;
	}

	public override double GetO2()
	{
		if ( T( environment ) )
		{
			return N( SB.Call( environment, "GetO2" ) );
		}
		return 0;
	}

	public override double GetEmptyAir()
	{
		if ( T( environment ) )
		{
			return N( SB.Call( environment, "GetEmptyAir" ) );
		}
		return 0;
	}

	public override double GetCO2()
	{
		if ( T( environment ) )
		{
			return N( SB.Call( environment, "GetCO2" ) );
		}
		return 0;
	}

	public override double GetN()
	{
		if ( T( environment ) )
		{
			return N( SB.Call( environment, "GetN" ) );
		}
		return 0;
	}

	public override double GetH()
	{
		if ( T( environment ) )
		{
			return N( SB.Call( environment, "GetH" ) );
		}
		return 0;
	}

	static readonly HashSet<string> OwnMethods = new() { "TurnOn", "TurnOff", "Damage", "Destruct" };

	public override bool HasMethod( string name ) => OwnMethods.Contains( name ) || base.HasMethod( name );

	public override object? Call( string name, params object?[] args )
	{
		switch ( name )
		{
			case "TurnOn": TurnOn( Arg( args, 1 ) as Entity ); return null;
			case "TurnOff": TurnOff( Arg( args, 1 ) as Entity ); return null;
			case "Damage": Damage(); return null;
			case "Destruct": Destruct(); return null;
		}
		return base.Call( name, args );
	}
}
