using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using System.Linq;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>
/// lua/entities/base_air_exchanger/shared.lua and init.lua: the Air Exchanger. cl_init.lua is the client side (not translated here).
/// </summary>
public class BaseAirExchanger : BaseRd3Entity
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_rd3_entity"
	// ENT.PrintName = "Air Exchanger"
	static BaseAirExchanger()
	{
		list.Set( "LSEntOverlayText", "base_air_exchanger", new Dictionary<string, object?> { ["HasOOO"] = true, ["num"] = -1.0 } );
	}
	public BaseAirExchanger() { PrintName = "Air Exchanger"; }

	// AddCSLuaFile("cl_init.lua")
	// AddCSLuaFile("shared.lua")

	// include('shared.lua')

	public int damaged;
	public string? WireDebugName;
	public Dictionary<string, double>? baseresources;
	public Dictionary<string, double>? resources;
	public string? startsound, stopsound, alarmsound;
	public double? range, gair;

	protected override bool DefinesTurn => true;

	/// <summary>pairs(t) of a field that is nil: the Lua error.</summary>
	static Dictionary<string, double> Pairs( Dictionary<string, double>? t ) => t ?? throw new InvalidOperationException( "bad argument #1 to 'pairs' (table expected, got nil)" );

	public override void Initialize()
	{
		base.Initialize(); // self.BaseClass.Initialize(self)
		Active = 0;
		damaged = 0;
		if ( WireAddon )
		{
			WireDebugName = PrintName;
			Inputs = Wire_CreateInputs( this, new[] { "On" } );
			Outputs = Wire_CreateOutputs( this, new[] { "Out" } );
		}
		else
		{
			this["Inputs"] = new List<object?> { new Dictionary<string, object?> { ["Name"] = "On" } };
		}
		if ( baseresources == null )
		{
			SetDefault();
		}
		((LS)GetAddon( "Life Support" )!).AddAirRegulator( this );
	}

	public virtual bool IsActive()
	{
		return util.tobool( Active );
	}

	public virtual bool SetStartSound( object? sound )
	{
		if ( !T( sound ) || type( sound ) != "string" ) return false;
		util.PrecacheSound( (string)sound! );
		startsound = (string)sound!;
		return true;
	}

	public virtual bool SetStopSound( object? sound )
	{
		if ( !T( sound ) || type( sound ) != "string" ) return false;
		util.PrecacheSound( (string)sound! );
		stopsound = (string)sound!;
		return true;
	}

	public virtual bool SetAlarmSound( object? sound )
	{
		if ( !T( sound ) || type( sound ) != "string" ) return false;
		util.PrecacheSound( (string)sound! );
		alarmsound = (string)sound!;
		return true;
	}

	public virtual void SetDefault()
	{
		AddBaseResource( "energy", 5 );
		AddUseResource( "energy", 5 );
		AddUseResource( "oxygen", 5 );
		SetAirGiven( 5 );
		SetRange( 256 );
		SetStartSound( "apc_engine_start" );
		SetStopSound( "apc_engine_stop" );
		SetAlarmSound( "common/warning.wav" );
	}

	public virtual bool SetRange( object? amount )
	{
		if ( !T( amount ) || type( amount ) != "number" ) return false;
		range = N( amount );
		return true;
	}

	public virtual double GetRange()
	{
		return range ?? 0;
	}

	public virtual bool SetAirGiven( object? amount )
	{
		if ( !T( amount ) || type( amount ) != "number" ) return false;
		gair = N( amount );
		return true;
	}

	public virtual double UsePerson()
	{
		foreach ( var kv in Pairs( resources ).ToArray() )
		{
			ConsumeResource( kv.Key, kv.Value );
		}
		CheckResources();
		SupplyResource( "carbon dioxide", (gair ?? 0) );
		return (gair ?? 0) - 5;
	}

	public virtual object? UsePersonPressure( object? pressure )
	{
		if ( !T( pressure ) || type( pressure ) != "number" ) return null;
		var p = N( pressure );
		if ( p <= 0 )
		{
			return 0.0;
		}
		if ( p >= 25 )
		{
			foreach ( var kv in Pairs( resources ).ToArray() )
			{
				ConsumeResource( kv.Key, kv.Value );
			}
			return p - 25;
		}
		else
		{
			var tmp = math.Round( p / 25 );
			foreach ( var kv in Pairs( resources ).ToArray() )
			{
				ConsumeResource( kv.Key, kv.Value * tmp );
			}
			return 0.0;
		}
	}

	public virtual string GetLSClass()
	{
		return "air exchanger";
	}

	public virtual bool AddBaseResource( object? resource, object? amount )
	{
		if ( !T( resource ) || type( resource ) != "string" || !T( amount ) || type( amount ) != "number" ) return false;
		if ( baseresources == null )
		{
			baseresources = new();
		}
		AddResource( (string)resource!, 0 );
		baseresources[(string)resource!] = N( amount );
		return true;
	}

	public virtual bool AddUseResource( object? resource, object? amount )
	{
		if ( !T( resource ) || type( resource ) != "string" || !T( amount ) || type( amount ) != "number" ) return false;
		if ( resources == null )
		{
			resources = new();
		}
		AddResource( (string)resource!, 0 );
		resources[(string)resource!] = N( amount );
		return true;
	}

	public virtual Dictionary<string, double> GetBaseResource()
	{
		return baseresources ?? new();
	}

	public virtual Dictionary<string, double> GetResources()
	{
		return resources ?? new();
	}

	public override void TurnOn( Entity? caller = null )
	{
		if ( (Active == 0) )
		{
			EmitSound( startsound! );
			Active = 1;
			if ( WireAddon ) Wire_TriggerOutput( this, "Out", Active );
			SetOOO( 1 );
		}
	}

	public override void TurnOff( Entity? caller = null )
	{
		if ( (Active == 1) )
		{
			StopSound( startsound! );
			EmitSound( stopsound! );
			Active = 0;
			if ( WireAddon ) Wire_TriggerOutput( this, "Out", Active );
			SetOOO( 0 );
		}
	}

	public override void TriggerInput( string iname, object? value )
	{
		if ( (iname == "On") )
		{
			base.SetActive( value is double d ? d : value is int i ? i : null ); // self.BaseClass.SetActive(self, value)
		}
	}

	public override bool Think()
	{
		base.Think(); // self.BaseClass.Think(self)
		if ( (Active == 1) )
		{
			ConsumeBaseResources();
			CheckResources();
		}
		NextThink( CurTime() + 1 );
		return true;
	}

	public virtual void ConsumeBaseResources()
	{
		foreach ( var kv in Pairs( baseresources ).ToArray() )
		{
			ConsumeResource( kv.Key, kv.Value );
		}
	}

	public virtual void CheckResources()
	{
		foreach ( var kv in Pairs( baseresources ).ToArray() )
		{
			if ( GetResourceAmount( kv.Key ) < kv.Value ) { TurnOff(); return; }
		}
		foreach ( var kv in Pairs( resources ).ToArray() )
		{
			if ( GetResourceAmount( kv.Key ) < kv.Value ) { TurnOff(); return; }
		}
	}

	//Still need to check
	//check
	public virtual void Damage()
	{
		if ( (damaged == 0) )
		{
			damaged = 1;
		}
		if ( ((Active == 1) && (math.random( 1, 10 ) <= 3)) )
		{
			TurnOff();
		}
	}

	//check
	public override void Repair()
	{
		base.Repair(); // self.BaseClass.Repair(self)
		SetColor( new WireColor( 255, 255, 255, 255 ) );
		damaged = 0;
	}

	//check 
	public virtual void Destruct()
	{
		// CAF.GetAddon("Life Support"):LS_Destruct(self, true): the LS addon has no LS_Destruct (it is LS.Destruct), calling nil is the Lua error
		throw new InvalidOperationException( "attempt to call method 'LS_Destruct' (a nil value)" );
	}

	//check
	public override void OnRemove()
	{
		base.OnRemove(); // self.BaseClass.OnRemove(self)
		StopSound( "apc_engine_start" );
		((LS)GetAddon( "Life Support" )!).RemoveAirRegulator( this );
	}

	static readonly HashSet<string> Methods = new()
	{
		"IsActive", "SetStartSound", "SetStopSound", "SetAlarmSound", "SetDefault", "SetRange", "GetRange", "SetAirGiven", "UsePerson", "UsePersonPressure", "GetLSClass",
		"AddBaseResource", "AddUseResource", "GetBaseResource", "GetResources", "ConsumeBaseResources", "CheckResources", "Damage", "Destruct",
	};

	public override bool HasMethod( string name ) => Methods.Contains( name ) || base.HasMethod( name );

	public override object? Call( string name, params object?[] args )
	{
		object? a( int i ) => i < args.Length ? args[i] : null;
		switch ( name )
		{
			case "IsActive": return IsActive();
			case "SetStartSound": return SetStartSound( a( 0 ) );
			case "SetStopSound": return SetStopSound( a( 0 ) );
			case "SetAlarmSound": return SetAlarmSound( a( 0 ) );
			case "SetDefault": SetDefault(); return null;
			case "SetRange": return SetRange( a( 0 ) );
			case "GetRange": return GetRange();
			case "SetAirGiven": return SetAirGiven( a( 0 ) );
			case "UsePerson": return UsePerson();
			case "UsePersonPressure": return UsePersonPressure( a( 0 ) );
			case "GetLSClass": return GetLSClass();
			case "AddBaseResource": return AddBaseResource( a( 0 ), a( 1 ) );
			case "AddUseResource": return AddUseResource( a( 0 ), a( 1 ) );
			case "GetBaseResource": return GetBaseResource();
			case "GetResources": return GetResources();
			case "ConsumeBaseResources": ConsumeBaseResources(); return null;
			case "CheckResources": CheckResources(); return null;
			case "Damage": Damage(); return null;
			case "Destruct": Destruct(); return null;
		}
		return base.Call( name, args );
	}
}
