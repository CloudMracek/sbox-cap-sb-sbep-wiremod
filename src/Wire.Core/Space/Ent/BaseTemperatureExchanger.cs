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
/// lua/entities/base_temperature_exchanger/shared.lua and init.lua: the Temperature Exchanger. cl_init.lua is the client side (not translated here).
/// </summary>
public class BaseTemperatureExchanger : BaseRd3Entity
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_rd3_entity"
	// ENT.PrintName = "Temperature Exchanger"
	static BaseTemperatureExchanger()
	{
		list.Set( "LSEntOverlayText", "base_temperature_exchanger", new Dictionary<string, object?> { ["HasOOO"] = true, ["num"] = -1.0 } );
	}
	public BaseTemperatureExchanger() { PrintName = "Temperature Exchanger"; }

	// AddCSLuaFile("cl_init.lua")
	// AddCSLuaFile("shared.lua")

	// include('shared.lua')

	public int damaged;
	public string? WireDebugName;
	public Dictionary<string, double>? baseresources;
	public Dictionary<string, double>? resources, resources2;
	public string? startsound, stopsound, alarmsound;
	public double? range;
	public double gtemp;

	protected override bool DefinesTurn => true;

	/// <summary>pairs(t) of a field that is nil: the Lua error.</summary>
	static Dictionary<string, double> Pairs( Dictionary<string, double>? t ) => t ?? throw new InvalidOperationException( "bad argument #1 to 'pairs' (table expected, got nil)" );

	public override void Initialize()
	{
		base.Initialize(); // self.BaseClass.Initialize(self)
		Active = 0;
		damaged = 0;
		gtemp = 0;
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
		((LS)GetAddon( "Life Support" )!).AddTemperatureRegulator( this );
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
		AddResourceToCool( "water", 5 );
		AddResourceToHeat( "energy", 5 );
		SetTempGiven( 5 );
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

	public virtual bool SetTempGiven( object? amount )
	{
		if ( !T( amount ) || type( amount ) != "number" ) return false;
		gtemp = N( amount );
		return true;
	}

	public virtual object? CoolDown( object? temp )
	{
		if ( !T( temp ) || type( temp ) != "number" ) return false;
		var t = N( temp );
		double tmp = 0;
		if ( t < 288 )
		{
			var dif = 288 - t;
			while ( (gtemp != 0 && tmp < dif && Active == 1) )
			{
				foreach ( var kv in Pairs( resources2 ).ToArray() )
				{
					ConsumeResource( kv.Key, kv.Value );
				}
				CheckResources();
				tmp = tmp + gtemp;
			}
		}
		else if ( t > 303 )
		{
			var dif = 303 - t;
			while ( (gtemp != 0 && tmp > dif && Active == 1) )
			{
				foreach ( var kv in Pairs( resources ).ToArray() )
				{
					ConsumeResource( kv.Key, kv.Value );
				}
				CheckResources();
				tmp = tmp - gtemp;
			}
		}
		CheckResources();
		return tmp;
	}

	public virtual string GetLSClass()
	{
		return "temperature exchanger";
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

	public virtual bool AddResourceToCool( object? resource, object? amount )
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

	public virtual bool AddResourceToHeat( object? resource, object? amount )
	{
		if ( !T( resource ) || type( resource ) != "string" || !T( amount ) || type( amount ) != "number" ) return false;
		if ( resources2 == null )
		{
			resources2 = new();
		}
		AddResource( (string)resource!, 0 );
		resources2[(string)resource!] = N( amount );
		return true;
	}

	public virtual Dictionary<string, double> GetBaseResource()
	{
		return baseresources ?? new();
	}

	public virtual Dictionary<string, double> GetResourcesToCool()
	{
		return resources ?? new();
	}

	public virtual Dictionary<string, double> GetResourcesToHeat()
	{
		return resources2 ?? new();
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
		var tmp = N( SB.Call( this["environment"], "GetTemperature", this ) );
		if ( tmp > 303 )
		{
			foreach ( var kv in Pairs( resources ).ToArray() )
			{
				if ( GetResourceAmount( kv.Key ) < kv.Value ) { TurnOff(); return; }
			}
		}
		else if ( tmp < 288 )
		{
			foreach ( var kv in Pairs( resources2 ).ToArray() )
			{
				if ( GetResourceAmount( kv.Key ) < kv.Value ) { TurnOff(); return; }
			}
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
		StopSound( startsound! );
		((LS)GetAddon( "Life Support" )!).RemoveTemperatureRegulator( this );
	}

	static readonly HashSet<string> Methods = new()
	{
		"IsActive", "SetStartSound", "SetStopSound", "SetAlarmSound", "SetDefault", "SetRange", "GetRange", "SetTempGiven", "CoolDown", "GetLSClass",
		"AddBaseResource", "AddResourceToCool", "AddResourceToHeat", "GetBaseResource", "GetResourcesToCool", "GetResourcesToHeat", "ConsumeBaseResources", "CheckResources", "Damage", "Destruct",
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
			case "SetTempGiven": return SetTempGiven( a( 0 ) );
			case "CoolDown": return CoolDown( a( 0 ) );
			case "GetLSClass": return GetLSClass();
			case "AddBaseResource": return AddBaseResource( a( 0 ), a( 1 ) );
			case "AddResourceToCool": return AddResourceToCool( a( 0 ), a( 1 ) );
			case "AddResourceToHeat": return AddResourceToHeat( a( 0 ), a( 1 ) );
			case "GetBaseResource": return GetBaseResource();
			case "GetResourcesToCool": return GetResourcesToCool();
			case "GetResourcesToHeat": return GetResourcesToHeat();
			case "ConsumeBaseResources": ConsumeBaseResources(); return null;
			case "CheckResources": CheckResources(); return null;
			case "Damage": Damage(); return null;
			case "Destruct": Destruct(); return null;
		}
		return base.Call( name, args );
	}
}
