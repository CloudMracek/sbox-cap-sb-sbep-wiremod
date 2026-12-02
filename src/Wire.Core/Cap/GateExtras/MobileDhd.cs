using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.GateExtras;

/// <summary>lua/entities/mobile_dhd.lua (aVoN / AlexALX), the SERVER block: the mobile DHD that locks to the nearest gate.</summary>
public class MobileDhdEntity : Entity
{
	/*
		DHD SENT for GarrysMod10
		Copyright (C) 2007  aVoN
		(GNU GPL v3, see the licence header of the original file)
	*/

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	// ENT.Type = "anim"; ENT.Base = "base_gmodentity"
	public string PrintName = "DHD (Mobile)";
	public string Author = "aVoN / AlexALX";
	public string WireDebugName = "Mobile DHD";

	// ENT.Spawnable = false; ENT.AdminSpawnable = false

	// if SERVER then

	//################# HEADER #################
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("base")) then return end   (GAP: see GateExtrasClasses.Register)
	//################# Include
	// AddCSLuaFile();

	//################# SENT CODE #################

	public double Range;
	public Entity? LockedGate;

	//################# Init @aVoN
	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );
		Range = StarGateCfg.Get( "mobile_dhd", "range", 3000.0 );
		//################# Wire!
		CreateWireInputs( "Dial Address", "Dial String [STRING]", "Dial Mode", "Transmit [STRING]", "Start String Dial", "Close", "Disable Autoclose" );
		CreateWireOutputs( "Active", "Open", "Inbound", "Chevron", "Chevron Locked", "Chevrons [STRING]", "Dialing Address [STRING]", "Dialing Mode", "Dialing Symbol [STRING]", "Dialed Symbol [STRING]", "Received [STRING]" );
		//################# Set physic and entity properties
		var phys = GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.Wake();
			phys.SetMass( 10 );
		}
		LockedGate = null; // NULL
	}

	//################# Find nearest stargate @aVoN
	// FIXME: Add this to the stargate lib!
	public Entity? FindGate()
	{
		if ( IsValid( LockedGate ) ) return LockedGate;
		Entity? gate = null;
		var dist = Range;
		var pos = GetPos();
		foreach ( var v in ents.FindByClass( "stargate_*" ) )
		{
			if ( v is StargateBase sv && sv.IsStargate && !sv.IsSupergate && ( !IsValid( sv.LockedMDHD ) || sv.LockedMDHD == this ) )
			{
				var sg_dist = ( pos - v.GetPos() ).Length;
				if ( dist >= sg_dist )
				{
					dist = sg_dist;
					gate = v;
				}
			}
		}
		return gate;
	}

	public override void Touch( Entity ent )
	{
		if ( !IsValid( LockedGate ) )
		{
			if ( ent.GetClass().Contains( "stargate" ) )
			{
				var gate = FindGate();
				if ( IsValid( gate ) && gate == ent && gate is StargateBase sg && !IsValid( sg.LockedMDHD ) )
				{
					LockedGate = gate;
					SetNWEntity( "LockedGate", gate );
					sg.LockedMDHD = this;
					sg.SetNWEntity( "LockedMDHD", this );
					var ed = new EffectData();
					ed.SetEntity( this );
					util.Effect( "propspawn", ed, true, true );
				}
			}
		}
	}

	//################# Update the speech bubbles @aVoN
	public override bool Think()
	{
		SetOverlayText( "Mobile DHD" );
		NextThink( CurTime() + 5 );
		return true;
	}

	//################# Use @aVoN
	public override void Use( Entity? p )
	{
		OpenMenu( p );
	}

	//################# Open the menue @aVoN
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

	//################# Wire input - Relay to the gate @aVoN
	public override void TriggerInput( string k, object? v )
	{
		var gate = FindGate();
		if ( IsValid( gate ) && gate is StargateBase sg )
		{
			sg.TriggerInput( k, v, true, this );
		}
	}

	public override void OnRemove()
	{
		if ( IsValid( LockedGate ) && LockedGate is StargateBase sg )
		{
			sg.LockedMDHD = null;
			sg.SetNWEntity( "LockedMDHD", null );
		}
	}

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();

		if ( IsValid( LockedGate ) )
		{
			dupeInfo["LockedGate"] = LockedGate!.EntIndex();
		}

		duplicator.StoreEntityModifier( this, "StarGateMDHDInfo", dupeInfo );
		StarGate.WireRD.PreEntityCopy( this );
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }

		var dupeInfo = Ent.EntityMods["StarGateMDHDInfo"] as Dictionary<string, object?>;
		var created = CreatedEntities as Dictionary<int, Entity>;
		if ( dupeInfo != null && dupeInfo.TryGetValue( "LockedGate", out var lg ) && lg is int id && created != null && created.TryGetValue( id, out var cg ) && cg is StargateBase csg )
		{
			LockedGate = cg;
			SetNWEntity( "LockedGate", LockedGate );
			csg.LockedMDHD = this;
			cg.SetNWEntity( "LockedMDHD", this );
		}

		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	// end

	/// <summary>The file body at load: scripted_ents.Register of "mobile_dhd".</summary>
	public static void Register( GmodWorld w ) => w.Register( "mobile_dhd", () => new MobileDhdEntity() );
}
