namespace Wire.Cap.Transport;

using System;
using Wire.Gmod;
using Gmod = Wire.Gmod.Gmod;
using G = Wire.Gmod.GmodGlobals;

/// <summary>
/// lua/entities/cap_doors_contr.lua (SERVER block). The Atlantis transporter's buttons are made from it (ents.Create("cap_doors_contr")).
/// GAPS: StarGate.LifeSupportAndWire (no Resource Distribution), duplicator.RegisterEntityClass (the engine layer's). The doors of the
/// non-Atlantis case (cap_doors_frame: .NoButtons, .Lockdown, .Door.Open, :Toggle(no_sound)) are engine entities with no scripted class:
/// their fields are read through the entity's table (<c>Entity["..."]</c>) and Toggle through <see cref="Entity.Fire"/>, as the shim offers.
/// </summary>
public class CapDoorsContr : Entity
{
	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public const string PrintName = "Door Controller";
	public const string Author = "Madman07";
	public const string Instructions = "";
	public const string Contact = "madman097@gmail.com";
	public const string Category = "Stargate Carter Addon Pack";

	public const bool Spawnable = false;
	public const bool AdminSpawnable = false;

	// ENT.RenderGroup = RENDERGROUP_BOTH; ENT.AutomaticFrameAdvance = true
	public CapDoorsContr()
	{
		AutomaticFrameAdvance = true;
	}

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "cap_doors_contr", () => new CapDoorsContr() );
	}

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end

	public static readonly (string PressDest, string LockedDest, string PressAtl, string PressGoa, string PressGoa2, string PressOri, string PressOri2) Sounds = (
		"door/dest_door_button.wav",
		"gmod4phun/dest_door_lock_new.wav",
		"door/atlantis_door_chime.wav",
		"button/ring_button1.mp3",
		"button/ring_button2.mp3",
		"button/ancient_button1.wav",
		"button/ancient_button2.wav" );

	public bool Pressed;
	public bool Atlantis;
	/// <summary>self.AtlTP / self.AtlDoor: set by atlantis_transporter:CreateDoors (and PostEntityPaste).</summary>
	public AtlantisTransporter? AtlTP;
	public AtlantisTransporterDoors[]? AtlDoor;
	public int TypeS;

	// -----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		SetName( "Door Controller" );
		PhysicsInit( G.SOLID_VPHYSICS );
		SetMoveType( G.MOVETYPE_VPHYSICS );
		SetSolid( G.SOLID_VPHYSICS );
		SetUseType( G.SIMPLE_USE );

		CreateWireInputs( "Press" );
		CreateWireOutputs( "Pressed" );
		Pressed = false;
		Atlantis = false;

		if ( GetModel() == "models/iziraider/destinybutton/destinybutton.mdl" ) TypeS = 1;
		else if ( GetModel() == "models/boba_fett/props/buttons/atlantis_button.mdl" ) TypeS = 2;
		else if ( GetModel() == "models/madman07/ring_panel/goauld_panel.mdl" ) TypeS = 3;
		else if ( GetModel() == "models/madman07/ring_panel/ancient/panel.mdl" ) TypeS = 4;
		else TypeS = 5;
	}

	public override void TriggerInput( string variable, object? value )
	{
		var v = value is double d ? d : value is int i ? i : 0.0;
		if ( variable == "Press" && v > 0 )
		{
			PressButton();
		}
	}

	public override void Use( Entity? activator )
	{
		PressButton();
	}

	public void PressButton()
	{
		if ( Pressed ) return;
		if ( TypeS == 1 ) // if its Destiny door
		{
			var frame = FindDoor(); // apparently it returns the frame, so thats good
			if ( Gmod.IsValid( frame ) )
			{
				if ( !Gmod.tobool( frame!["Lockdown"] ) )
				{
					if ( !Gmod.tobool( ((Entity?)frame["Door"])?["Open"] ) )
					{
						SetSkin( 1 );
					}
					else
					{
						SetSkin( 2 );
					}
				}
				else if ( Gmod.tobool( frame["Lockdown"] ) )
				{
					SetSkin( 3 );
				}
			}
		}
		else
		{
			SetSkin( 1 );
		}
		SetWire( "Pressed", 1 );
		Pressed = true;
		timer.Create( "Skin" + EntIndex(), 1, 1, () =>
		{
			if ( IsValid() )
			{
				SetSkin( 0 );
				SetWire( "Pressed", 0 );
				Pressed = false;
			}
		} );

		var no_sound = false;
		if ( TypeS == 1 )
		{
			var frame = FindDoor(); // apparently it returns the frame, so thats good
			if ( Gmod.IsValid( frame ) )
			{
				if ( !Gmod.tobool( frame!["Lockdown"] ) )
				{
					EmitSound( Sounds.PressDest, 100, Random.Shared.Next( 90, 111 ) );
				}
				else if ( Gmod.tobool( frame["Lockdown"] ) )
				{
					no_sound = true;
					EmitSound( Sounds.LockedDest, 100, Random.Shared.Next( 90, 111 ) );
				}
			}
		}
		else if ( TypeS == 3 )
		{
			var SoundToPlay = Random.Shared.Next( 0, 2 );
			if ( SoundToPlay == 1 )
			{
				EmitSound( Sounds.PressGoa, 100, Random.Shared.Next( 90, 111 ) );
			}
			else
			{
				EmitSound( Sounds.PressGoa2, 100, Random.Shared.Next( 90, 111 ) );
			}
		}
		else if ( TypeS == 4 || TypeS == 5 )
		{
			var SoundToPlay = Random.Shared.Next( 0, 2 );
			if ( SoundToPlay == 1 )
			{
				EmitSound( Sounds.PressOri, 100, Random.Shared.Next( 90, 111 ) );
			}
			else
			{
				EmitSound( Sounds.PressOri2, 100, Random.Shared.Next( 90, 111 ) );
			}
		}
		else EmitSound( Sounds.PressAtl, 100, Random.Shared.Next( 90, 111 ) );

		if ( Atlantis && Gmod.IsValid( AtlTP ) && AtlTP!.Busy ) return;

		if ( Atlantis && AtlDoor != null )
		{
			if ( Gmod.IsValid( AtlDoor[0] ) )
			{
				AtlDoor[0].Toggle();
			}
			if ( Gmod.IsValid( AtlDoor[1] ) )
			{
				AtlDoor[1].Toggle();
			}
		}
		else
		{
			var door = FindDoor();
			// door.NoButtons==0 or door.Owner==self.Owner
			if ( Gmod.IsValid( door ) && (Convert.ToDouble( door!["NoButtons"] ?? 0.0 ) == 0 || door.Owner == Owner) ) door.Fire( "Toggle", no_sound ? "1" : "", 0 ); // GAP: door:Toggle(no_sound) of the engine's cap_doors_frame
		}
	}

	public Entity? FindDoor()
	{
		Entity? door = null;
		double dist = 1000;
		var pos = GetPos();
		foreach ( var v in ents.FindByClass( "cap_doors_frame" ) )
		{
			if ( v["NoButtons"] is { } nb && Convert.ToDouble( nb ) == 2 ) continue;
			var door_dist = (pos - v.GetPos()).Length;
			if ( dist >= door_dist )
			{
				dist = door_dist;
				door = v;
			}
		}
		return door;
	}

	// -----------------------------------DUPLICATOR----------------------------------

	public void PostEntityPaste( Entity? ply, Entity Ent, System.Collections.Generic.IReadOnlyDictionary<int, Entity> CreatedEntities )
	{
		Owner = ply;
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "cap_doors_contr", StarGate.CAP_GmodDuplicator, "Data" ) end
	// GAP: the engine layer's duplicator copies the entity.
}
