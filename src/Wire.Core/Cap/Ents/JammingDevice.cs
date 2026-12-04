using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>
/// lua/entities/jamming_device.lua (Madman07): the jamming device (transporters and rings are blocked inside its radius, the transporter reads ENT.CapJammingDevice),
/// the SERVER block. IsEnabled, Size and Immunity are properties over the entity table: the molecular construction device and its numpad toggle write them there.
/// </summary>
public class JammingDevice : Entity
{
	public override string? Type => "anim";
	public string Base = "base_gmodentity";
	public string PrintName = "Jamming Device";
	public string Author = "Madman07";
	public string Contact = "";
	public string Purpose = "";
	public string Instructions = "";
	public string Category = "Stargate Carter Addon Pack";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;
	public bool CapJammingDevice { get => tobool( this["CapJammingDevice"] ); set => this["CapJammingDevice"] = value; }

	public JammingDevice() { CapJammingDevice = true; } // ENT.CapJammingDevice = true (the transporter reads it from the instance)

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end   (GAP: the module is always there)
	// AddCSLuaFile()

	public double Size { get => Convert.ToDouble( this["Size"] ?? 0.0 ); set => this["Size"] = value; }
	/// <summary>self.Immunity: whatever Setup got (true / false / nil).</summary>
	public object? Immunity { get => this["Immunity"]; set => this["Immunity"] = value; }
	public bool IsEnabled { get => tobool( this["IsEnabled"] ); set => this["IsEnabled"] = value; }
	public List<Entity>? Allow;

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		SetName( "Jamming Device" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );

		Size = 100;
		Immunity = false;
		IsEnabled = false;

		Allow = new();

		if ( WireAddon )
		{
			CreateWireInputs( "Activate", "Set Radius" );
			CreateWireOutputs( "Activated" );
		}
	}

	//-----------------------------------SETUP----------------------------------

	public void Setup( double size, object? immunity )
	{
		Size = math.Clamp( size, 1, 1024 );
		Immunity = immunity;
	}

	//-----------------------------------WIRE----------------------------------

	public override void TriggerInput( string variable, object? value )
	{
		if ( variable == "Activate" )
		{
			IsEnabled = util.tobool( value );
			if ( IsEnabled )
			{
				SetWire( "Activated", 1 );
			}
			else
			{
				SetWire( "Activated", 0 );
			}
		}
		else if ( variable == "Set Radius" )
		{
			Size = math.Clamp( Convert.ToDouble( value ?? 0 ), 1, 1024 );
		}
	}

	//-----------------------------------THINK----------------------------------

	public override bool Think()
	{
		ShowOutput( IsEnabled );
		NextThink( CurTime() + 0.25 );
		return true;
	}

	public void ShowOutput( bool active )
	{
		var add = "Off";
		var enabled = 0;
		if ( active )
		{
			add = "On";
			enabled = 1;
		}
		SetOverlayText( "Jamming device (" + add + ")\nSize: " + Lua.Num( Size ) );
	}

	public override void SetOverlayText( string? text )
	{
		SetNetworkedString( "GModOverlayText", text );
	}

	//-----------------------------------USE---------------------------------

	public override void Use( Entity? ply )
	{
		if ( IsEnabled )
		{
			IsEnabled = false;
			Allow = null;
			Allow = new();
			SetWire( "Activated", 0 );
		}
		else
		{
			IsEnabled = true;
			SetWire( "Activated", 1 );
			// for what is this? not work correct
			/*
			for _,v in pairs(player.GetAll()) do
				if StarGate.IsInEllipsoid(v:GetPos(), self.Entity, self.Size) then
					table.insert(self.Allow, v);
				end
			end  */
		}
	}

	// end

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "jamming_device", () => new JammingDevice() );
	}
}
