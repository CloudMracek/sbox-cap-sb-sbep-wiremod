using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>
/// lua/entities/cap_doors_frame.lua (Madman07): the frame with the wire inputs; it spawns the cap_doors door (DoorModel) and welds it.
/// DoorModel, Door, Lockdown and NoButtons are properties over the entity table: the gate spawner, the cap_doors entity and the doors tools write them there.
/// </summary>
public class CapDoorsFrame : Entity
{
	public string Base = "base_anim";
	public override string? Type => "anim";
	public string PrintName = "Doors";
	public string Author = "Madman07";
	public string Instructions = "";
	public string Contact = "madman097@gmail.com";
	public string Category = "Stargate Carter Addon Pack";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end   (GAP: the module is always there)

	// AddCSLuaFile()

	public readonly Dictionary<string, string> Sounds = new()
	{
		["DestOpen"] = Sound( "door/dest_door_open.wav" ),
		["DestClose"] = Sound( "door/dest_door_close.wav" ),
		["LockedDest"] = Sound( "gmod4phun/dest_door_lock_new.wav" ),
		["Lock"] = Sound( "door/dest_door_lock.wav" ),
		["AtlOpen"] = Sound( "door/atlantis_door_open.wav" ),
		["AtlClose"] = Sound( "door/atlantis_door_close.wav" ),
		["DestBridgeOpen"] = Sound( "cryptalchemy_sounds/destiny/bridge_door/bridge_door_open.wav" ),
		["DestBridgeClose"] = Sound( "cryptalchemy_sounds/destiny/bridge_door/bridge_door_close.wav" ),
	};

	public string? DoorModel { get => this["DoorModel"] as string; set => this["DoorModel"] = value; }
	public CapDoors? Door { get => this["Door"] as CapDoors; set => this["Door"] = value; }
	public bool Lockdown { get => tobool( this["Lockdown"] ); set => this["Lockdown"] = value; }
	public double NoButtons { get => Convert.ToDouble( this["NoButtons"] ?? 0.0 ); set => this["NoButtons"] = value; }
	public PhysObj? Phys, DoorPhys;

	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		SetName( "Doors" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		NoButtons = 0;

		Lockdown = false;
		CreateWireInputs( "Toggle", "Lockdown", "Disable Buttons Mode" );
		CreateWireOutputs( "Opened" );

		if ( DoorModel != null )
		{
			var ent = (CapDoors)ents.Create( "cap_doors" );
			//ent:SetAngles(self:GetAngles());
			ent.SetPos( GetPos() );
			ent.SetModel( DoorModel );
			ent.Spawn();
			ent.Activate();
			constraint.NoCollide( this, ent, 0, 0 ); // be sure it wont flip out!
			//ent:SetAngles(self:GetAngles());
			//ent:SetPos(self:GetPos());
			constraint.Weld( this, ent, 0, 0, 0, true );
			ent.Delay = 2.5;
			ent.Sound = false;
			Door = ent;
			ent.Frame = this;
			DoorPhys = ent.GetPhysicsObject();
			if ( /* CPPI and */ IsValid( Owner ) /* and ent.CPPISetOwner */ ) ent.CPPISetOwner( Owner ); // GAP: CPPI only records the owner
		}

		Phys = GetPhysicsObject();
	}

	public void SoundType( double t )
	{
		Door!.Sound = true;
		if ( t == 1 )
		{
			Door.OpenSound = Sounds["DestOpen"];
			Door.CloseSound = Sounds["DestClose"];
		}
		else if ( t == 3 )
		{
			Door.OpenSound = Sounds["DestBridgeOpen"];
			Door.CloseSound = Sounds["DestBridgeClose"];
			Door.Delay = 6.5;
			//self.Door.Shake = true;
		}
		else
		{
			Door.OpenSound = Sounds["AtlOpen"];
			Door.CloseSound = Sounds["AtlClose"];
		}
	}

	public override bool Think()
	{
		// fix for physics
		if ( IsValid( Phys ) && IsValid( DoorPhys ) )
		{
			bool mot = Phys!.IsMotionEnabled(), dmot = DoorPhys!.IsMotionEnabled();

			if ( !mot && dmot )
			{
				DoorPhys.EnableMotion( false );
			}
			else if ( mot && !dmot )
			{
				DoorPhys.EnableMotion( true );
			}
		}

		NextThink( CurTime() + 0.1 );
		return true;
	}

	public override void OnRemove()
	{
		if ( IsValid( Door ) ) Door!.Remove();
	}

	public override void TriggerInput( string variable, object? value )
	{
		var v = Convert.ToDouble( value ?? 0 );
		if ( variable == "Toggle" && v > 0 )
		{
			Toggle();
		}
		else if ( variable == "Lockdown" )
		{
			if ( v == 1 )
			{
				if ( Door!.Open )
				{
					if ( !Door.CanDoAnim )
					{
						Door.Close_ = true;
					}
					Toggle();
					if ( !Door.Close_ )
					{
						timer.Simple( 2.5, () =>
						{
							if ( IsValid( this ) && IsValid( Door ) && Lockdown && !Door!.Open )
							{
								EmitSound( Sounds["LockedDest"], 100, 100 );
							}
						} );
					}
				}
				Lockdown = true;
			}
			else
			{
				Lockdown = false;
			}
		}
		else if ( variable == "Disable Buttons Mode" )
		{
			if ( v >= 2 )
			{
				NoButtons = 2;
			}
			else if ( v == 1 )
			{
				NoButtons = 1;
			}
			else
			{
				NoButtons = 0;
			}
		}
	}

	public void Toggle( bool no_snd = false )
	{
		if ( !IsValid( Door ) ) return;
		if ( !Lockdown )
		{
			Door!.Toggle();
			SetWire( "Opened", Door.Open );
		}
		else if ( Door!.GetModel() == "models/madman07/doors/dest_door.mdl" && !no_snd )
		{
			EmitSound( Sounds["LockedDest"], 100, math.random( 90, 110 ) );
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
		if ( IsValid( Door ) )
		{
			dupeInfo["EntIDDoor"] = Door!.EntIndex();
		}
		if ( WireAddon )
		{
			dupeInfo["WireData"] = WireLib.BuildDupeInfo( this );
		}

		if ( GetMaterial() == "Madman07/doors/atlwall_red" )
		{
			dupeInfo["Mat"] = true;
		}

		dupeInfo["DoorModel"] = DoorModel;

		duplicator.StoreEntityModifier( this, "DupeInfo", dupeInfo );
	}
	// duplicator.RegisterEntityModifier( "DupeInfo" , function() end)

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		var dupeInfo = (Dictionary<string, object?>)Ent.EntityMods["DupeInfo"]!;

		DoorModel = dupeInfo.GetValueOrDefault( "DoorModel" ) as string;
		Owner = ply;

		if ( dupeInfo.GetValueOrDefault( "EntID" ) != null )
		{
			// self.Entity = CreatedEntities[ dupeInfo.EntID ]   (GAP: self.Entity is this entity itself in the shim, the paste hands it over already)
			DoorModel = dupeInfo.GetValueOrDefault( "DoorModel" ) as string;
		}
		if ( dupeInfo.GetValueOrDefault( "EntIDDoor" ) != null )
		{
			if ( IsValid( Door ) ) Door!.Remove();
			Door = SgTurretBaseEntity.Created( CreatedEntities, dupeInfo["EntIDDoor"] ) as CapDoors;
			if ( IsValid( Door ) )
			{
				Door!.Frame = this;
				if ( DoorModel == "models/madman07/doors/dest_door.mdl" || DoorModel == "models/madman07/doors/dest_frame.mdl" ) SoundType( 1 );
				else if ( DoorModel == "models/cryptalchemy_models/destiny/bridge_door/bridge_door.mdl" ) SoundType( 3 );
				else SoundType( 2 );
				DoorPhys = Door.GetPhysicsObject();
			}
		}

		if ( Ent.EntityMods != null && dupeInfo.GetValueOrDefault( "WireData" ) is Dictionary<string, object?> wd )
		{
			var created = (IReadOnlyDictionary<int, Entity>)CreatedEntities!;
			WireLib.ApplyDupeInfo( ply, Ent, wd, id => created[Convert.ToInt32( id )] );
		}

		if ( dupeInfo.GetValueOrDefault( "Mat" ) != null )
		{
			SetMaterial( "Madman07/doors/atlwall_red" );
		}

		Owner = ply;
	}

	// end

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "cap_doors_frame", () => new CapDoorsFrame() );
	}
}
