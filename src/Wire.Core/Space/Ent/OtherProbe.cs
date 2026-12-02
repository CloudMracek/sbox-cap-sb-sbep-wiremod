using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>
/// lua/entities/other_probe/shared.lua and init.lua: the Atmospheric Probe. cl_init.lua is the client side (OtherProbeClInit.cs: language entry "Environment Probe",
/// DoNormalDraw).
/// </summary>
public partial class OtherProbe : BaseRd3Entity
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_rd3_entity"
	// ENT.PrintName = "Atmospheric Probe"
	static OtherProbe()
	{
		list.Set( "LSEntOverlayText", "other_probe", new Dictionary<string, object?> { ["HasOOO"] = false, ["resnames"] = new List<object?> { "energy" } } );
		util.PrecacheSound( "Buttons.snd17" );
	}
	public OtherProbe() { PrintName = "Atmospheric Probe"; }

	// AddCSLuaFile("cl_init.lua")
	// AddCSLuaFile("shared.lua")

	// util.PrecacheSound(...): in the static constructor, as the Lua runs them when the file loads

	// include('shared.lua')

	const double Energy_Increment = 4;
	/// <summary>`local BeepCount = 3` at the file level: one upvalue shared by every probe.</summary>
	static double BeepCount = 3;

	public int damaged;
	public string? WireDebugName;

	protected override bool DefinesTurn => true;

	public override void Initialize()
	{
		base.Initialize(); // self.BaseClass.Initialize(self)
		Active = 0;
		damaged = 0;
		if ( WireAddon )
		{
			WireDebugName = PrintName;
			Inputs = Wire_CreateInputs( this, new[] { "On" } );
			Outputs = Wire_CreateOutputs( this, new[] { "O2 Level", "CO2 Level", "Nitrogen Level", "Hydrogen Level", "Empty Air Level", "Pressure", "Temperature", "Gravity", "On" } );
		}
		else
		{
			this["Inputs"] = new List<object?> { new Dictionary<string, object?> { ["Name"] = "On" } };
		}
		//self:ShowOutput()
	}

	public override void TurnOn( Entity? caller = null )
	{
		EmitSound( "Buttons.snd17" );
		Active = 1;
		SetOOO( 1 );
		Sense();
		ShowOutput();
		if ( WireAddon ) Wire_TriggerOutput( this, "On", 1 );
	}

	/// <summary>ENT:TurnOff(warn)</summary>
	public virtual void TurnOffWarn( object? warn )
	{
		if ( (!T( warn )) ) EmitSound( "Buttons.snd17" );
		Active = 0;
		SetOOO( 0 );
		ShowOutput();
		if ( WireAddon )
		{
			Wire_TriggerOutput( this, "On", 0 );
			Wire_TriggerOutput( this, "O2 Level", 0 );
			Wire_TriggerOutput( this, "CO2 Level", 0 );
			Wire_TriggerOutput( this, "Nitrogen Level", 0 );
			Wire_TriggerOutput( this, "Hydrogen Level", 0 );
			Wire_TriggerOutput( this, "Empty Air Level", 0 );
			Wire_TriggerOutput( this, "Pressure", 0 );
			Wire_TriggerOutput( this, "Temperature", 0 );
			Wire_TriggerOutput( this, "Gravity", 0 );
		}
	}

	public override void TurnOff( Entity? caller = null ) => TurnOffWarn( null );

	public override void TriggerInput( string iname, object? value )
	{
		if ( (iname == "On") )
		{
			SetActive( value is double d ? d : value is int i ? i : null );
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

	public virtual void Sense()
	{
		if ( (GetResourceAmount( "energy" ) <= 0) )
		{
			EmitSound( "common/warning.wav" );
			TurnOffWarn( true );
			return;
		}
		else
		{
			if ( (BeepCount > 0) )
			{
				BeepCount = BeepCount - 1;
			}
			else
			{
				EmitSound( "Buttons.snd17" );
				BeepCount = 20; //30 was a little long, 3 times a minute is ok
			}
		}
		if ( WireAddon )
		{
			var environment = this["environment"];
			if ( T( environment ) )
			{
				Wire_TriggerOutput( this, "O2 Level", SB.Call( environment, "GetO2Percentage" ) );
				Wire_TriggerOutput( this, "CO2 Level", SB.Call( environment, "GetCO2Percentage" ) );
				Wire_TriggerOutput( this, "Nitrogen Level", SB.Call( environment, "GetNPercentage" ) );
				Wire_TriggerOutput( this, "Hydrogen Level", SB.Call( environment, "GetHPercentage" ) );
				Wire_TriggerOutput( this, "Empty Air Level", SB.Call( environment, "GetEmptyAirPercentage" ) );
				Wire_TriggerOutput( this, "Pressure", SB.Call( environment, "GetPressure" ) );
				Wire_TriggerOutput( this, "Temperature", SB.Call( environment, "GetTemperature", this ) );
				Wire_TriggerOutput( this, "Gravity", SB.Call( environment, "GetGravity" ) );
			}
		}
		ConsumeResource( "energy", Energy_Increment );
	}

	/// <summary>`x or 0` of a Lua value, as the number SetNetworkedInt takes.</summary>
	static int OrZero( object? v ) => (int)N( T( v ) ? v : 0.0 );

	public virtual void ShowOutput()
	{
		// the networked keys are the numbers 1..9 of the Lua, the shim's networked values are keyed by strings
		var environment = this["environment"] ?? throw new InvalidOperationException( "attempt to index field 'environment' (a nil value)" );
		SetNetworkedInt( "1", OrZero( SB.Call( environment, "GetO2Percentage" ) ) );
		SetNetworkedInt( "2", OrZero( SB.Call( environment, "GetCO2Percentage" ) ) );
		SetNetworkedInt( "3", OrZero( SB.Call( environment, "GetNPercentage" ) ) );
		SetNetworkedInt( "4", OrZero( SB.Call( environment, "GetHPercentage" ) ) );
		SetNetworkedInt( "5", OrZero( SB.Call( environment, "GetPressure" ) ) );
		SetNetworkedInt( "6", OrZero( SB.Call( environment, "GetTemperature", this ) ) );
		SetNetworkedInt( "7", OrZero( SB.Call( environment, "GetGravity" ) ) );
		SetNetworkedString( "8", T( SB.Call( environment, "GetEnvironmentName" ) ) ? (string)SB.Call( environment, "GetEnvironmentName" )! : "" );
		SetNetworkedInt( "9", OrZero( SB.Call( environment, "GetEmptyAirPercentage" ) ) );
	}

	public override bool Think()
	{
		base.Think(); // self.BaseClass.Think(self)

		if ( (Active == 1) )
		{
			Sense();
			ShowOutput();
		}

		NextThink( CurTime() + 1 );
		return true;
	}

	public override bool HasMethod( string name ) => name is "Damage" or "Destruct" or "Sense" or "ShowOutput" || base.HasMethod( name );

	public override object? Call( string name, params object?[] args )
	{
		switch ( name )
		{
			case "TurnOff": TurnOffWarn( args.Length > 0 ? args[0] : null ); return null;
			case "Damage": Damage(); return null;
			case "Destruct": Destruct(); return null;
			case "Sense": Sense(); return null;
			case "ShowOutput": ShowOutput(); return null;
		}
		return base.Call( name, args );
	}
}
