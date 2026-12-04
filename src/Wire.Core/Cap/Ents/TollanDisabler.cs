using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>
/// lua/entities/tollan_disabler.lua (Madman07): the Tollan Weapon Disabler, the SERVER block. IsEnabled, Size and Immunity are properties over the entity table:
/// the molecular construction device and its numpad toggle write them there.
/// </summary>
public class TollanDisabler : Entity
{
	public override string? Type => "anim";
	public string Base = "base_gmodentity";
	public string PrintName = "Tollan Disabler Device";
	public string Author = "Madman07";
	public string Contact = "";
	public string Purpose = "";
	public string Instructions = "";
	public string Category = "Stargate Carter Addon Pack";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("devices")) then return end   (GAP: the module is always there)

	// AddCSLuaFile()

	public readonly List<string> Tools = new()
	{
		"weapon_physgun",
		"laserpointer",
		"gmod_tool",
		"gmod_camera",
		"manhack_welder",
		"weapon_oriringcaller",
		"personal_shield",
		"weapon_ringcaller",
		"sodan_cloak",
		"dagger",
		"weapon_jumper_remote",
		"kinoremote",
		"remotecontroller",
		"weapon_crowbar",
		"weapon_physcannon",
		"tool_npc_eof",
		"nox_hands",
	};

	public double Size { get => Convert.ToDouble( this["Size"] ?? 0.0 ); set => this["Size"] = value; }
	/// <summary>self.Immunity: whatever Setup got (true / false / nil).</summary>
	public object? Immunity { get => this["Immunity"]; set => this["Immunity"] = value; }
	public bool IsEnabled { get => tobool( this["IsEnabled"] ); set => this["IsEnabled"] = value; }

	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		SetName( "Tollan Weapon Disabler" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );

		Size = 100;
		Immunity = false;
		IsEnabled = false;

		if ( WireAddon )
		{
			CreateWireInputs( "Activate" );
			CreateWireOutputs( "Activated" );
		}
	}

	//-----------------------------------SETUP----------------------------------

	public void Setup( double size, object? immunity, Entity? owner )
	{
		Size = math.Clamp( size, 1, 1024 );
		Immunity = immunity;
		Owner = owner;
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
	}

	//-----------------------------------THINK----------------------------------

	public override bool Think()
	{
		ShowOutput( IsEnabled );

		if ( IsEnabled )
		{
			foreach ( var v in ents.FindInSphere( GetPos(), Size ) )
			{
				if ( IsValid( v ) && v.IsPlayer() )
				{
					if ( Lua.Truthy( Immunity ) && v == Owner ) return false;
					if ( !IsValid( v.GetActiveWeapon() ) ) return false;
					var active = v.GetActiveWeapon()!.GetClass();

					if ( !table.HasValue( Tools, active ) )
					{
						var allow = hook.Call( "StarGate.TollanDisabler.CanBlockWeapon", null, v, active, this );
						if ( allow is false ) continue;
						var weps = v.GetWeapons() ?? new List<Entity>();
						if ( !table.HasValue( weps, "weapon_physgun" ) ) // (the weapons are entities, so this is never true in the Lua either)
						{
							v.Give( "weapon_physgun" );
						}
						v.SelectWeapon( "weapon_physgun" );
					}
				}
			}
		}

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
		SetOverlayText( "Tollan Weapon Disabler (" + add + ")\nSize: " + Lua.Num( Size ) );
	}

	//-----------------------------------USE---------------------------------

	public override void Use( Entity? ply )
	{
		if ( IsEnabled )
		{
			SetWire( "Activated", 0 );
			IsEnabled = false;
		}
		else
		{
			SetWire( "Activated", 1 );
			IsEnabled = true;
		}
	}

	//-----------------------------------DUPLICATOR----------------------------------

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();

		if ( IsValid( this ) )
		{
			dupeInfo["EntID"] = EntIndex();
		}
		if ( WireAddon )
		{
			dupeInfo["WireData"] = WireLib.BuildDupeInfo( this );
		}

		dupeInfo["Size"] = Size;
		dupeInfo["Immunity"] = Immunity;
		dupeInfo["IsEnabled"] = IsEnabled;

		duplicator.StoreEntityModifier( this, "TollDisDupeInfo", dupeInfo );
	}
	// duplicator.RegisterEntityModifier( "TollDisDupeInfo" , function() end)

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		var dupeInfo = (Dictionary<string, object?>)Ent.EntityMods["TollDisDupeInfo"]!;

		// if dupeInfo.EntID then self.Entity = CreatedEntities[ dupeInfo.EntID ] end
		// (GAP: self.Entity is this entity itself in the shim, the paste hands it over already)

		if ( Ent.EntityMods != null && dupeInfo.GetValueOrDefault( "WireData" ) is Dictionary<string, object?> wd )
		{
			var created = (IReadOnlyDictionary<int, Entity>)CreatedEntities!;
			WireLib.ApplyDupeInfo( ply, Ent, wd, id => created[Convert.ToInt32( id )] );
		}

		Size = Convert.ToDouble( dupeInfo.GetValueOrDefault( "Size" ) ?? 0.0 );
		Immunity = dupeInfo.GetValueOrDefault( "Immunity" );
		IsEnabled = tobool( dupeInfo.GetValueOrDefault( "IsEnabled" ) );

		Owner = ply;
	}

	// end

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "tollan_disabler", () => new TollanDisabler() );
	}
}
