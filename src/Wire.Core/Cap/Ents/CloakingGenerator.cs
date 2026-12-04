using System;
using Wire.Cap.Ships;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>
/// lua/entities/cloaking_generator.lua (aVoN, Cloaking for GarrysMod10): the generator of a cloaking field, the SERVER block.
/// GAPS: Resource Distribution is not part of the addon (AddResource / GetResource / ConsumeResource answer as with no RD: the default, nothing consumed);
/// RenderGroup is not modelled; ImmuneOwner and PhaseShifting are table fields the molecular construction device writes (nothing here reads them).
/// </summary>
public class CloakingGenerator : Entity
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public override string? Type => "anim";
	public string Base = "base_gmodentity";
	public string PrintName = "Cloaking Generator";
	public string Author = "aVoN";
	public string WireDebugName = "Cloaking Generator";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;
	public int RenderGroup = RENDERGROUP_OPAQUE; // GAP: RenderGroup not modelled; This FUCKING THING avoids the clipping bug I have had for ages since stargate BETA 1.0. DAMN!

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end -- When you need to add LifeSupport and Wire capabilities, you NEED TO CALL this before anything else or it wont work!

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("base")) then return end   (GAP: the module is always there)

	//################# HEADER #################
	// AddCSLuaFile();

	public static class SoundsT
	{
		public static readonly string[] Fail = { Sound( "buttons/button19.wav" ), Sound( "buttons/combine_button2.wav" ) };
		public static readonly string Cloak = Sound( "npc/strider/striderx_alert4.wav" );
		public static readonly string Uncloak = Sound( "npc/turret_floor/die.wav" );
	}

	//################# SENT CODE ###############

	public double ConsumeAmmount, MaxSize;
	/// <summary>self.Size: nil until SetSize or the creator sets it; the Lua reads it with the field of the table.</summary>
	public double Size { get => Convert.ToDouble( this["Size"] ?? 0.0 ); set => this["Size"] = value; }
	public Cloaking? Cloak;

	//################# Init @aVoN
	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		ConsumeAmmount = StarGateCfg.Get( "cloaking", "energy", 300.0 ); // Energy needed for cloaking (per second)
		MaxSize = StarGateCfg.Get( "cloaking", "max_size", 1024.0 );
		AddResource( "energy", 1 );
		CreateWireInputs( "Activate", "Disable Use" );
		CreateWireOutputs( "Active" );
		SetUseType( SIMPLE_USE );
		var phys = GetPhysicsObject();
		if ( phys.IsValid() )
		{
			phys.Wake();
			phys.SetMass( 10 );
		}
	}

	//################# Prevent PVS bug/drop of all networkes vars (Let's hope, it works) @aVoN
	// function ENT:UpdateTransmitState() return TRANSMIT_ALWAYS end;   (Entity.UpdateTransmitState of the shim, no-op: networked values always reach)

	//################# Anti-Crash @aVoN
	public void SetSize( double size )
	{
		Size = math.Clamp( size, 1, MaxSize );
	}

	//################# Wire input @aVoN
	public override void TriggerInput( string k, object? v )
	{
		if ( k == "Activate" )
		{
			if ( Convert.ToDouble( v ?? 0 ) >= 1 )
			{
				Status( true );
			}
			else
			{
				Status( false );
			}
		}
	}

	//#################  Claok @aVoN
	public override void Use( Entity? p )
	{
		if ( GetWire( "Disable Use", 0 ) > 0 ) return;
		if ( Enabled() )
		{
			Status( false );
		}
		else
		{
			Status( true );
		}
	}

	//################# Is the shield enabled? @aVoN
	public bool Enabled()
	{
		return Cloak != null && Cloak.IsValid();
	}

	//################# Activates or deactivates the shield @aVoN
	public void Status( bool b, bool nosound = false )
	{
		if ( b )
		{
			if ( !Enabled() )
			{
				var energy = GetResource( "energy", ConsumeAmmount );
				if ( energy >= ConsumeAmmount )
				{
					var e = (Cloaking)ents.Create( "cloaking" );
					e["Size"] = Size;
					e.SetPos( GetPos() );
					e.SetAngles( GetAngles() );
					e.SetParent( this );
					e.Spawn();
					if ( !nosound )
					{
						EmitSound( SoundsT.Cloak, 80, math.random( 80, 100 ) );
					}
					if ( e != null && e.IsValid() && !Lua.Truthy( e["Disable"] ) ) // When our new cloak mentioned, that there is already a cloak
					{
						Cloak = e;
						ShowOutput( true );
						return;
					}
				}
			}
		}
		else
		{
			if ( Enabled() )
			{
				// Give back the energy, we took when it was enagaged
				Cloak!.Remove();
				Cloak = null;
				ShowOutput( false );
				if ( !nosound )
				{
					EmitSound( SoundsT.Uncloak, 80, math.random( 90, 110 ) );
				}
			}
			return;
		}
		// Fail animation
		EmitSound( SoundsT.Fail[0], 90, math.random( 90, 110 ) );
		EmitSound( SoundsT.Fail[1], 90, math.random( 90, 110 ) );
	}

	//################# Think @aVoN
	public override bool Think()
	{
		var enabled = Enabled();
		if ( enabled )
		{
			// Consume energy
			var energy = GetResource( "energy", ConsumeAmmount );
			// Make the shield consume more power depending on it's strength
			ConsumeResource( "energy", math.Clamp( ConsumeAmmount, 1, energy ) );
			if ( energy < ConsumeAmmount )
			{
				Status( false );
				return false;
			}
		}
		ShowOutput( enabled );
		NextThink( CurTime() + 1 );
		return true;
	}

	//#################  Updates the overlay text @aVoN
	public void ShowOutput( bool enabled )
	{
		var add = "Off";
		if ( enabled )
		{
			add = "On";
		}
		SetWire( "Active", enabled );
		SetOverlayText( "Cloaking Generator (" + add + ")\nSize: " + Lua.Num( Size ) );
	}

	// end

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "cloaking_generator", () => new CloakingGenerator() );
	}
}
