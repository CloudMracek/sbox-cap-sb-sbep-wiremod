using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/dakara_button.lua (Madman07): the buttons of the Dakara building, they toggle its main or its secret door.</summary>
public class DakaraButton : Entity
{
	public string Base = "base_anim";
	public override string? Type => "anim"; // ENT.Type; self.Type of the Lua (1 main door, 2 secret door) is the table field "Type" the building sets
	public string PrintName = "Dakara Buttons";
	public string Author = "Madman07";
	public string Category = "Stargate Carter Addon Pack: Weapons";
	public string WireDebugName = "Dakara Weapon";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	public bool Untouchable = true;

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end   (GAP: the module is always there)

	// AddCSLuaFile();

	/// <summary>self.Parent, set by the building.</summary>
	public DakaraBuildingEntity? Parent => this["Parent"] as DakaraBuildingEntity;
	/// <summary>self.Type (the table field; the entity's ENT.Type is the string "anim").</summary>
	public double? TypeNum => this["Type"] is null ? null : System.Convert.ToDouble( this["Type"] );

	public override void Initialize()
	{
		SetModel( "models/beer/wiremod/numpad.mdl" );
		SetName( "Dakara Button" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );
		SetMaterial( "Iziraider/dakara/stone" );

		var phys = GetPhysicsObject();
		if ( phys.IsValid() )
		{
			phys.Wake();
			phys.SetMass( 1000 ); // make it more solid
		}
	}

	public override void Use( Entity? ply )
	{
		if ( IsValid( Parent ) )
		{
			if ( TypeNum == 1 )
			{
				( (DakaraDoor)Parent!.MainDoor! ).Toggle();
			}
			else if ( TypeNum == 2 )
			{
				( (DakaraDoor)Parent!.SecretDoor! ).Toggle();
			}
		}
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "dakara_building", StarGate.CAP_GmodDuplicator, "Data" ) end  (the duplicator is the engine layer's)

	// end

	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "dakara_button", () => new DakaraButton() );
	}
}
