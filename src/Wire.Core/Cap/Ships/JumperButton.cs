using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ships;

/// <summary>
/// lua/entities/jumper_button.lua (RononDex): the button of the puddle jumper that opens the rear door and the bulkhead. ENT.Base = "base_anim", ENT.Type = "anim".
/// The fields Parent, RearDoor and Bulkhead are set by the jumper (sv_spawn.lua) after Spawn, so Initialize reads them as nil (kept). The client half is
/// <see cref="JumperButtonCl"/>.
/// </summary>
public class JumperButton : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public override string? Type => "anim";
	public int RenderGroup = RENDERGROUP_BOTH;
	public string PrintName = "Jumper Button";
	public string Author = "RononDex";
	public string Category = "Stargate Carter Addon Pack";

	// if SERVER then
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("ship")) then return end  (GAP: see Register)
	// AddCSLuaFile()

	public bool CAP_NotSave = true;

	// the fields the jumper sets on the entity table
	public Entity? Parent_;
	public bool RearDoor, Bulkhead, BulkHead;
	public double NextUse;

	public JumperButton()
	{
		// ENT.Parent is a table field; the field of the entity table is what the jumper's e["Parent"] = ... sets
	}

	public override void Initialize()
	{
		SetModel( "models/jaanus/thruster_flat.mdl" );

		SetSolid( SOLID_VPHYSICS );
		//self:PhysicsInit(SOLID_VPHYSICS)
		SetMoveType( MOVETYPE_VPHYSICS );
		NextUse = CurTime();
		SetUseType( SIMPLE_USE );
		SetNWEntity( "Jumper", ParentField );
		SetNWBool( "BulkHead", Bulkhead );
	}

	/// <summary>self.Parent: the table field the jumper writes with e["Parent"] = self.</summary>
	Entity? ParentField => this["Parent"] as Entity;

	public override void Use( Entity? activator )
	{
		if ( NextUse < CurTime() )
		{
			var rearDoor = this["RearDoor"] is true;
			var bulkhead = this["Bulkhead"] is true;
			if ( rearDoor && !BulkHead )
			{
				((PuddleJumper)ParentField!).ToggleDoor();
			}
			else if ( bulkhead && !rearDoor )
			{
				((PuddleJumper)ParentField!).ToggleBulkHead();
			}
			SetNWBool( "Use", true );
			NextUse = CurTime() + 1;
		}
	}

	public override bool Think()
	{
		if ( NextUse < CurTime() )
		{
			// self:SetNWInt("Use", false): SetNWInt takes a number, GMod raises "number expected, got boolean" here and the "Use" bool is never cleared (kept: no call)
		}
		return true;
	}
	// end

	/// <summary>The file level part: the registration of the server and client classes, run once per world.</summary>
	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "jumper_button", () => new JumperButton() );
		w.Register( "jumper_button#cl", () => new JumperButtonCl() );
	}
}

/// <summary>lua/entities/jumper_button.lua, the "if CLIENT then" block.</summary>
public class JumperButtonCl : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public override void Draw() { DrawModel(); }

	public override bool Think()
	{
		var On = GetNWBool( "Use" );
		var e = GetParent();
		var b = GetNWBool( "BulkHead" );
		var c = e?["CurrentCloak"] as Entity;
		if ( On )
		{
			if ( IsValid( c ) )
			{
				if ( b )
				{
					PuddleJumperCl.FxCall( c!, "ToggleJumperBulkHead", false );
				}
				else
				{
					PuddleJumperCl.FxCall( c!, "ToggleJumperDoor", false );
				}
			}
		}
		return true;
	}
}
