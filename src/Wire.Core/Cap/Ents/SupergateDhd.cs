using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>
/// lua/entities/supergate_dhd.lua (DHD SENT for GarrysMod10, Copyright (C) 2007 aVoN, GPL v3): the DHD that dials the nearest stargate_supergate within 6000 units.
/// </summary>
public class SupergateDhd : Entity
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end -- When you need to add LifeSupport and Wire capabilities, you NEED TO CALL this before anything else or it wont work!
	public override string? Type => "anim";
	public string Base = "base_gmodentity";
	public string PrintName = "DHD (Supergate)";
	public string Author = "aVoN";
	public string WireDebugName = "Supergate DHD";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	// if SERVER then

	//################## HEADER #################
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end

	//################## Include
	// AddCSLuaFile();

	public bool CDSIgnore = true; // CDS Immunity
	public void gcbt_breakactions() { } public bool hasdamagecase = true; // GCombat invulnarability!

	//################## SENT CODE #################

	public double Range;

	//################## Init @aVoN
	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );
		Range = 6000;
		//################## Wire!
		CreateWireInputs( "Dial Address", "Dial String [STRING]", "Dial Mode", "Start String Dial", "Close", "Disable Autoclose" );
		CreateWireOutputs( "Active", "Open", "Inbound", "Dialing Address [STRING]", "Dialing Mode" );
		//################## Set physic and entity properties
		var phys = GetPhysicsObject();
		if ( phys.IsValid() )
		{
			phys.Wake();
			phys.SetMass( 10 );
		}
		// if (pewpew and pewpew.NeverEverList and not table.HasValue(pewpew.NeverEverList,self.Entity:GetClass())) then table.insert(pewpew.NeverEverList,self.Entity:GetClass()); end -- pewpew support (no pewpew here)
	}

	//################## Find nearest stargate @aVoN
	// FIXME: Add this to the stargate lib!
	public Entity? FindGate()
	{
		Entity? gate = null;
		var dist = Range;
		var pos = GetPos();
		foreach ( var v in ents.FindByClass( "stargate_supergate" ) )
		{
			if ( v.IsStargate )
			{
				var sg_dist = (pos - v.GetPos()).Length;
				if ( dist >= sg_dist )
				{
					dist = sg_dist;
					gate = v;
				}
			}
		}
		return gate;
	}

	//################## Update the speech bubbles @aVoN
	public override bool Think()
	{
		SetOverlayText( "Supergate DHD" );
		NextThink( CurTime() + 5 );
		return true;
	}

	//################## Use @aVoN
	public override void Use( Entity? p )
	{
		OpenMenu( p );
	}

	//################## Open the menue @aVoN
	public void OpenMenu( Entity? p )
	{
		if ( !IsValid( p ) ) return;
		var e = FindGate();
		if ( !IsValid( e ) ) return;
		if ( hook.Call( "StarGate.Player.CanDialGate", p, e ) is false ) return; // GAMEMODE dropped (the shim's hook.Call has no gamemode argument)
		net.Start( "StarGate.VGUI.Menu" );
		net.WriteEntity( e );
		net.WriteInt( 1, 8 );
		net.Send( p );
	}

	//################## Wire input - Relay to the gate @aVoN
	public override void TriggerInput( string k, object? v )
	{
		var gate = FindGate();
		if ( IsValid( gate ) && gate is StargateBase sg )
		{
			sg.TriggerInput( k, v, true, this );
		}
	}

	// end

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "supergate_dhd", () => new SupergateDhd() );
	}
}
