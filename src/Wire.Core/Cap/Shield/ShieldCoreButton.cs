using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Shield;

// lua/entities/shield_core_button.lua
// ENT.RenderGroup = RENDERGROUP_BOTH; ENT.Base = "base_anim"; ENT.Type = "anim"
// ENT.PrintName = "Shield Core Button"; ENT.Author = "Gmod4phun"; ENT.Category = "Stargate Carter Addon Pack"
// if SERVER then
// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("ship")) then return end   (GAP: see Register)
// AddCSLuaFile()

public class ShieldCoreButton : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public bool CAP_NotSave = true; // ENT.CAP_NotSave = true;

	/// <summary>self.Parent: set by shield_core when it spawns the button.</summary>
	public Entity? Parent;
	public double NextUse;

	public override void Initialize()
	{
		SetModel( "models/jaanus/thruster_flat.mdl" );
		//self:SetMaterial("james/teltac/gold_plain.vtf")
		SetSolid( SOLID_VPHYSICS );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		NextUse = CurTime();
		SetUseType( SIMPLE_USE );
	}

	/// <summary>ENT:Use(activator, caller, useType, value): the shim's Use carries the activator only.</summary>
	public override void Use( Entity? activator )
	{
		if ( NextUse < CurTime() )
		{
			if ( IsValid( Parent ) )
			{
				( (IShieldCoreTrueUse)Parent! ).TrueUse( activator );
			}
			NextUse = CurTime() + 1;
		}
	}

	/// <summary>The file body: scripted_ents.Register of "shield_core_button".</summary>
	public static void Register( GmodWorld w )
	{
		w.Register( "shield_core_button", () => new ShieldCoreButton() );
	}

	// if CLIENT then function ENT:Draw() end end   (the button draws nothing: the engine layer's model is not rendered)
}
