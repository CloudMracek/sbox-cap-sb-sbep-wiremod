using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>
/// lua/entities/other_spotlight/shared.lua and init.lua: the Life Support SpotLight. cl_init.lua only includes shared.lua.
/// The env_projectedtexture it creates is an engine entity: the host realises it (ents.Create / Spawn / Input are the shim's calls).
/// </summary>
public class OtherSpotlight : BaseRd3Entity
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_rd3_entity"
	// ENT.PrintName = "Life Support SpotLight"
	static OtherSpotlight()
	{
		list.Set( "LSEntOverlayText", "other_spotlight", new Dictionary<string, object?> { ["HasOOO"] = true, ["resnames"] = new List<object?> { "energy" } } );
		util.PrecacheSound( "Buttons.snd17" );
	}
	public OtherSpotlight() { PrintName = "Life Support SpotLight"; }

	// AddCSLuaFile("cl_init.lua")
	// AddCSLuaFile("shared.lua")

	// util.PrecacheSound(...): in the static constructor, as the Lua runs them when the file loads

	// include('shared.lua')

	const double Energy_Increment = 4;

	public int damaged;
	public string? WireDebugName;
	public Entity? flashlight;

	protected override bool DefinesTurn => true;

	public override void Initialize()
	{
		base.Initialize(); // self.BaseClass.Initialize(self)
		Active = 0;
		damaged = 0;
		flashlight = null;
		if ( WireAddon )
		{
			WireDebugName = PrintName;
			Inputs = Wire_CreateInputs( this, new[] { "On" } );
			Outputs = Wire_CreateOutputs( this, new[] { "On" } );
		}
		else
		{
			this["Inputs"] = new List<object?> { new Dictionary<string, object?> { ["Name"] = "On" } };
		}
	}

	public override void TurnOn( Entity? caller = null )
	{
		if ( Active == 0 )
		{
			EmitSound( "Buttons.snd17" );
			Active = 1;
			SetOOO( 1 );
			if ( WireAddon ) Wire_TriggerOutput( this, "On", 1 );
		}
	}

	/// <summary>ENT:TurnOff(warn)</summary>
	public virtual void TurnOffWarn( object? warn )
	{
		if ( Active == 1 )
		{
			if ( (!T( warn )) ) EmitSound( "Buttons.snd17" );
			Active = 0;
			SetOOO( 0 );
			if ( WireAddon )
			{
				Wire_TriggerOutput( this, "On", 0 );
			}
		}
	}

	public override void TurnOff( Entity? caller = null ) => TurnOffWarn( null );

	public override void TriggerInput( string iname, object? value )
	{
		if ( (iname == "On") )
		{
			if ( value is double or int && N( value ) == 0 )
			{
				TurnOff();
			}
			else if ( value is double or int && N( value ) == 1 )
			{
				TurnOn();
			}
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

	public override bool Think()
	{
		base.Think(); // self.BaseClass.Think(self)

		if ( (Active == 1) )
		{
			if ( (GetResourceAmount( "energy" ) < Energy_Increment) )
			{
				EmitSound( "common/warning.wav" );
				TurnOffWarn( true );
			}
			else
			{
				ConsumeResource( "energy", Energy_Increment );
			}
		}
		if ( Active == 1 && flashlight == null )
		{
			//self:SetOn(true)
			var angForward = GetAngles() + new Ang( 0, 0, 0 );

			flashlight = ents.Create( "env_projectedtexture" );
			flashlight.SetParent( this );

			// The local positions are the offsets from parent..
			flashlight.SetLocalPos( new Vec3( 0, 0, 0 ) );
			flashlight.SetLocalAngles( new Ang( 0, 0, 0 ) );

			// Looks like only one flashlight can have shadows enabled!
			flashlight.SetKeyValue( "enableshadows", 1.0 );
			flashlight.SetKeyValue( "farz", 2048.0 );
			flashlight.SetKeyValue( "nearz", 10.0 );

			//the size of the light
			flashlight.SetKeyValue( "lightfov", 100.0 );

			// Color.. white is default
			flashlight.SetKeyValue( "lightcolor", "255 255 255" );
			flashlight.Spawn();
			flashlight.Input( "SpotlightTexture", NULL, NULL, "effects/flashlight001" );
		}
		else if ( Active == 0 && flashlight != null )
		{
			SafeRemoveEntity( flashlight );
			flashlight = null;
		}
		NextThink( CurTime() + 1 );
		return true;
	}

	public override bool HasMethod( string name ) => name is "Damage" or "Destruct" || base.HasMethod( name );

	public override object? Call( string name, params object?[] args )
	{
		switch ( name )
		{
			case "TurnOff": TurnOffWarn( args.Length > 0 ? args[0] : null ); return null;
			case "Damage": Damage(); return null;
			case "Destruct": Destruct(); return null;
		}
		return base.Call( name, args );
	}
}
