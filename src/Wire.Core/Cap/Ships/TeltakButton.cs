using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ships;

/// <summary>
/// lua/entities/teltak_button.lua: the buttons inside the Tel'Tak that toggle its doors. ENT.Base = "base_anim", ENT.Type = "anim".
/// The fields Parent, RearDoor and Bulkhead are set by the Tel'Tak (SpawnButtons) after Spawn. The client half is <see cref="TeltakButtonCl"/>.
/// </summary>
public class TeltakButton : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public override string? Type => "anim";
	public int RenderGroup = RENDERGROUP_BOTH;
	public string PrintName = "Tel'Tak Button";
	public string Author = "RononDex";
	public string Category = "Stargate Carter Addon Pack";

	// if SERVER then
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("ship")) then return end  (GAP: see Register)
	// AddCSLuaFile()

	public bool CAP_NotSave = true;
	// ENT.CAP_ForceCloak = true: cloaking.lua reads it off the entity (e.CAP_ForceCloak), so it is on the entity table too

	// the fields the Tel'Tak sets on the entity table
	public SgVehicleTeltac? Parent_;
	public bool RearDoor, Bulkhead;
	/// <summary>self.BulkHead: never assigned by anything (SpawnButtons sets .Bulkhead), so it is always nil and "not self.BulkHead" is always true (kept).</summary>
	public bool BulkHead;
	public bool TelTakPart;
	public double NextUse;

	public TeltakButton()
	{
		this["CAP_ForceCloak"] = true;
	}

	public override void Initialize()
	{
		SetModel( "models/jaanus/thruster_flat.mdl" );
		SetMaterial( "james/teltac/gold_plain.vtf" );
		SetSolid( SOLID_VPHYSICS );
		//self:PhysicsInit(SOLID_VPHYSICS)
		SetMoveType( MOVETYPE_VPHYSICS );
		NextUse = CurTime();
		SetUseType( SIMPLE_USE );
	}

	public override void Use( Entity? activator )
	{
		if ( NextUse < CurTime() )
		{
			if ( RearDoor && !BulkHead )
			{
				Parent_!.ToggleDoors( "ine" );
			}
			else if ( Bulkhead && !RearDoor )
			{
				Parent_!.ToggleDoors( "inc" );
			}
			else
			{
				Parent_!.ToggleDoors( "out" );
			}
			NextUse = CurTime() + 1;
		}
	}

	/// <summary>The file level part: the registration of the server and client classes, run once per world.</summary>
	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "teltak_button", () => new TeltakButton() );
		w.Register( "teltak_button#cl", () => new TeltakButtonCl() );
	}
}

/// <summary>lua/entities/teltak_button.lua, the "if CLIENT then" block.</summary>
public class TeltakButtonCl : Entity
{
	public override void Draw() { DrawModel(); }
}
