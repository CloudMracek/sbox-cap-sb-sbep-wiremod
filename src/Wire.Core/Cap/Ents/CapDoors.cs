using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>
/// lua/entities/cap_doors.lua (Madman07): the door of a cap_doors_frame, the SERVER block. The fields the frame, the spawner and the Lucian door opener write
/// through the table (Frame, DoorModel, Delay, Sound, OpenSound, CloseSound, Shake, Open, Close) are properties over the entity table, as in the Lua.
/// </summary>
public class CapDoors : Entity
{
	public string Base = "base_anim";
	public override string? Type => "anim";
	public string PrintName = "Cap Doors";
	public string Author = "Madman07";
	public string Category = "Stargate Carter Addon Pack";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	public bool AutomaticFrameAdvance = true;

	public bool Untouchable = true;

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end   (GAP: the module is always there)

	// AddCSLuaFile();

	public bool CanDoAnim { get => tobool( this["CanDoAnim"] ); set => this["CanDoAnim"] = value; }
	public double Delay { get => Convert.ToDouble( this["Delay"] ?? 0.0 ); set => this["Delay"] = value; }
	public bool Sound { get => tobool( this["Sound"] ); set => this["Sound"] = value; }
	public string OpenSound { get => (string)( this["OpenSound"] ?? "" ); set => this["OpenSound"] = value; }
	public string CloseSound { get => (string)( this["CloseSound"] ?? "" ); set => this["CloseSound"] = value; }
	public double PlaybackRate { get => Convert.ToDouble( this["PlaybackRate"] ?? 0.0 ); set => this["PlaybackRate"] = value; }
	public bool Shake { get => tobool( this["Shake"] ); set => this["Shake"] = value; }
	public bool Open { get => tobool( this["Open"] ); set => this["Open"] = value; }
	/// <summary>self.Close: true or nil.</summary>
	public bool Close_ { get => tobool( this["Close"] ); set => this["Close"] = value ? true : null; }
	public Entity? Frame { get => this["Frame"] as Entity; set => this["Frame"] = value; }

	// ENT.Close is the table field "Close" of the Lua (the lockdown fix); Entity has no member of that name but it is kept apart from the methods

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		SetName( "Doors" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		CanDoAnim = true;
		Delay = 2.5;
		Sound = false;
		OpenSound = "";
		CloseSound = "";
		PlaybackRate = 1;
		Shake = false;
	}

	public override bool Think()
	{
		if ( !CanDoAnim ) //run often only if doors are busy
		{
			NextThink( CurTime() );
			return true;
		}
		return false;
	}

	public void Toggle()
	{
		if ( CanDoAnim )
		{
			CanDoAnim = false;
			timer.Create( "Close" + EntIndex(), Delay, 1, () => //How long until we can do the anim again?
			{
				CanDoAnim = true;
				if ( Close_ ) // lockdown fix
				{
					Close_ = false;
					Toggle();
					timer.Simple( 2.5, () =>
					{
						if ( IsValid( this ) && IsValid( Frame ) && tobool( Frame!["Lockdown"] ) && !Open )
						{
							Frame!.EmitSound( ( (CapDoorsFrame)Frame ).Sounds["LockedDest"], 100, 100 );
						}
					} );
				}
			} );
			if ( Shake ) util.ScreenShake( GetPos(), 2, 6, 4, 400 );
			SetPlaybackRate( PlaybackRate );
			if ( Open )
			{
				Open = false;
				SetNotSolid( false );
				ResetSequence( LookupSequence( "close" ) ); // play the sequence
				if ( Sound )
				{
					EmitSound( CloseSound, 100, math.random( 90, 110 ) );
				}
			}
			else
			{
				Open = true;
				SetNotSolid( true );
				ResetSequence( LookupSequence( "open" ) ); // play the sequence
				if ( Sound )
				{
					EmitSound( OpenSound, 100, math.random( 90, 110 ) );
				}
			}
		}
	}

	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	//-----------------------------------DUPLICATOR----------------------------------

	public override void PreEntityCopy()
	{
		var dupeInfo = new System.Collections.Generic.Dictionary<string, object?>();

		if ( IsValid( this ) )
		{
			dupeInfo["EntID"] = EntIndex();
		}
		if ( IsValid( Frame ) )
		{
			dupeInfo["EntIDFrame"] = Frame!.EntIndex();
			if ( WireAddon )
			{
				dupeInfo["WireData"] = WireLib.BuildDupeInfo( Frame );
			}
		}

		dupeInfo["DoorModel"] = Frame!["DoorModel"]; // a nil Frame raises the Lua error here too

		duplicator.StoreEntityModifier( this, "DupeInfo", dupeInfo );
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		var dupeInfo = (System.Collections.Generic.Dictionary<string, object?>)Ent.EntityMods["DupeInfo"]!;

		// if dupeInfo.EntID then self.Entity = CreatedEntities[ dupeInfo.EntID ] end
		// (GAP: self.Entity is this entity itself in the shim, the paste hands it over already)
		if ( dupeInfo.GetValueOrDefault( "EntID" ) != null )
		{
			Frame = SgTurretBaseEntity.Created( CreatedEntities, dupeInfo.GetValueOrDefault( "EntIDFrame" ) );
		}

		if ( IsValid( Frame ) )
		{
			Frame!["DoorModel"] = dupeInfo.GetValueOrDefault( "DoorModel" );
		}

		if ( WireAddon && dupeInfo.GetValueOrDefault( "WireData" ) is System.Collections.Generic.Dictionary<string, object?> wd )
		{
			var created = (System.Collections.Generic.IReadOnlyDictionary<int, Entity>)CreatedEntities!;
			WireLib.ApplyDupeInfo( ply, Ent, wd, id => created[Convert.ToInt32( id )] );
		}
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "cap_doors", StarGate.CAP_GmodDuplicator, "Data" ) end  (the duplicator is the engine layer's)

	// end

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "cap_doors", () => new CapDoors() );
		w.Register( "cap_doors#cl", () => new CapDoorsCl() );
	}
}

/// <summary>lua/entities/cap_doors.lua, the <c>if CLIENT then</c> block: the door is drawn between two clip planes (door clipping).</summary>
public class CapDoorsCl : Entity
{
	public double clipDist1, clipDist2, offset;
	public Vec3 dir;

	public override void Draw()
	{
		clipDist1 = 0; // clipping plane 1 distance
		clipDist2 = 0; // clipping plane 2 distance
		dir = Vector( 0, 0, 1 ); // direction vector of the doors
		offset = 0; // offset of clipping plane (for destiny bridge door)

		if ( GetModel() == "models/madman07/doors/atl_door1.mdl" || GetModel() == "models/madman07/doors/atl_door2.mdl" )
		{
			clipDist1 = 50;
			clipDist2 = 50;
			dir = GetRight();
		}
		else if ( GetModel() == "models/madman07/doors/dest_door.mdl" )
		{
			clipDist1 = 40;
			clipDist2 = 40;
			dir = GetRight();
		}
		else if ( GetModel() == "models/madman07/doors/atl_door3.mdl" )
		{
			clipDist1 = 78;
			clipDist2 = 46;
			dir = GetRight();
		}
		else if ( GetModel() == "models/cryptalchemy_models/destiny/bridge_door/bridge_door.mdl" )
		{
			clipDist1 = 0.1;
			clipDist2 = 137;
			dir = GetUp();
			offset = 0.2;
		}
		else
		{
			clipDist1 = 50;
			clipDist2 = 50;
			dir = GetRight();
		}

		var normal = dir * clipDist1;
		var distance = normal.Dot( GetPos() - normal ) + offset;
		var normal2 = dir * -clipDist2;
		var distance2 = normal2.Dot( GetPos() - normal2 );

		var oldclip = render.EnableClipping( true );
		render.PushCustomClipPlane( normal, distance );
		render.PushCustomClipPlane( normal2, distance2 );
		SetupBones();
		DrawModel();
		render.PopCustomClipPlane();
		render.PopCustomClipPlane();
		render.EnableClipping( oldclip );
	}
}
