using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/dakara_door.lua (Madman07): the two doors of the Dakara building.</summary>
public class DakaraDoor : Entity
{
	public string Base = "base_anim";
	public override string? Type => "anim"; // ENT.Type; self.Type of the Lua (1 main door, 2 secret door) is the table field "Type" the building sets
	public string PrintName = "Dakara Doors";
	public string Author = "Madman07";
	public string Category = "Stargate Carter Addon Pack";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	public bool AutomaticFrameAdvance = true;

	public bool Untouchable = true;

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end   (GAP: the module is always there)

	// AddCSLuaFile();

	public bool CanDoAnim, Sound, Open;
	public double Delay, PlaybackRate;
	public string OpenSound = "", CloseSound = "";

	/// <summary>self.Parent, set by the building.</summary>
	public DakaraBuildingEntity? Parent => this["Parent"] as DakaraBuildingEntity;
	/// <summary>self.Type (the table field; the entity's ENT.Type is the string "anim").</summary>
	public double? TypeNum => this["Type"] is null ? null : System.Convert.ToDouble( this["Type"] );

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		SetName( "Doors" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		CanDoAnim = true;
		Delay = 5;
		Sound = false;
		OpenSound = "";
		CloseSound = "";
		PlaybackRate = 1;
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
			} );
			var shakepos = Vector( 1, 1, 1 );
			if ( TypeNum == 1 )
			{
				shakepos = Parent!.LocalToWorld( Vector( 608, 105, 277 ) );
				sound.Play( "dakara/dakara_door.wav", shakepos, 100, 100 );
			}
			else if ( TypeNum == 2 )
			{
				shakepos = Parent!.LocalToWorld( Vector( 550, 330, 277 ) );
				sound.Play( "dakara/dakara_door.wav", shakepos, 100, 100 );
			}
			util.ScreenShake( shakepos, 2, 6, 4, 400 );
			SetPlaybackRate( PlaybackRate );
			if ( Open )
			{
				Open = false;
				SetNotSolid( false );
				ResetSequence( LookupSequence( "close" ) ); // play the sequence
			}
			else
			{
				Open = true;
				SetNotSolid( true );
				ResetSequence( LookupSequence( "open" ) ); // play the sequence
			}
		}
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "dakara_door", StarGate.CAP_GmodDuplicator, "Data" ) end  (the duplicator is the engine layer's)

	// end

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "dakara_door", () => new DakaraDoor() );
	}
}
