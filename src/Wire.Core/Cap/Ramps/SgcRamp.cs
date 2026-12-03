using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ramps;

/// <summary>lua/entities/sgc_ramp.lua, the SERVER block and shared.lua (Copyright (C) 2010 by Llapp): the SGC ramp with alarm and smoke.</summary>
public class SgcRamp : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public string PrintName = "SGC Ramp";
	public string Author = "Llapp (Models are linked to aVoN's Pack)";
	public string Category = "Stargate Carter Addon Pack";

	// ENT.Spawnable = false; ENT.AdminSpawnable = false

	public bool IsRamp = true;

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end   (GAP: see RampClasses.Register)
	// AddCSLuaFile()

	// ENT.CDSIgnore = true;
	public SgcRamp() { CDSIgnore = true; }

	public Entity? Gate;
	public bool irisclose, nalarm;
	public string snd = "";
	public double WireSmoke, WireNormalAlarm;
	public string? NormalAlarm;
	public CSoundPatch? SND;

	public override void Initialize()
	{
		// if (WireAddon) then self.Inputs = WireLib.CreateInputs( self.Entity, {"Activation Alarm", "Smoke"}); end
		CreateWireInputs( "Activation Alarm", "Smoke" );
		SetModel( "models/Zup/ramps/sgc_ramp.mdl" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetNetworkedBool( "sgc_smoke", false );
		var phys = GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.EnableMotion( false );
			phys.EnableGravity( true );
			phys.SetMass( 1000 );
			phys.Wake();
		}
		SetNWBool( "sgc_smoke", false );
		irisclose = true;
		snd = "alarm/SGC_alarm.wav";
		nalarm = false;
		WireSmoke = 0;
		WireNormalAlarm = 0;
	}

	public static Entity? Ramp;

	public static Entity? SpawnFunction( Entity p, TraceRes t )
	{
		if ( !t.HitWorld ) return null;
		var e = ents.Create( "sgc_ramp" );
		e.SetPos( t.HitPos + new Vec3( 0, 0, 148 ) );
		var ang = SourceMath.VectorAngles( p.GetAimVector() );
		ang = new Ang( 0, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360;
		e.SetAngles( ang );
		e.DrawShadow( true );
		Ramp = e; // self.Ramp = e
		e.Spawn();
		e.Activate();
		return e;
	}

	public override void TriggerInput( string variable, object? value )
	{
		if ( variable == "Activation Alarm" )
		{
			WireNormalAlarm = math.tonumber( value );
		}
		else if ( variable == "Smoke" )
		{
			WireSmoke = math.tonumber( value );
		}
	}

	public override void OnRemove()
	{
		if ( this != null && IsValid() )
		{
			Remove();
			SetNWBool( "sgc_smoke", false );
			timer.Stop( "sgcs" );
			timer.Destroy( "sgcs" );
		}
	}

	public void SmokeThink()
	{
		if ( IsValid( Gate ) && WireSmoke >= 0 )
		{
			if ( StargateMembers.IsOpen( Gate ) || StargateMembers.NewActive( Gate ) || WireSmoke > 0 )
			{
				SetNWBool( "sgc_smoke", true );
			}
			else
			{
				timer.Simple( 3, () =>
				{
					if ( IsValid( this ) )
					{
						SetNWBool( "sgc_smoke", false );
					}
				} );
			}
		}
		else
		{
			SetNWBool( "sgc_smoke", false );
		}
	}

	public override bool Think()
	{
		GateFinder();
		SmokeThink();
		LowThink();
		NextThink( CurTime() + 0.1 );
		return true;
	}

	public void GateFinder()
	{
		foreach ( var v in StarGate.GetConstrainedEnts( this, 2 ) ?? new List<Entity>() )
		{
			if ( IsValid( v ) && v.GetClass().Contains( "stargate" ) ) // v:GetClass():find("stargate_*")
			{
				Gate = v;
			}
		}
	}

	public void LowThink()
	{
		if ( IsValid( Gate ) )
		{
			if ( ( ( StargateMembers.Active( Gate ) && WireNormalAlarm == 1 ) || WireNormalAlarm > 1 ) && nalarm == false )
			{
				var snd = this.snd;
				var parsedsound = snd.Trim();
				util.PrecacheSound( parsedsound );
				NormalAlarm = parsedsound;
				SND = CreateSound( this, Sound( NormalAlarm ) );
				AlarmSound( true );
				nalarm = true;
			}
			else if ( ( WireNormalAlarm <= 0 || ( !StargateMembers.Active( Gate ) && WireNormalAlarm <= 1 ) ) && nalarm == true )
			{
				AlarmSound( false );
				nalarm = false;
			}
		}
	}

	public void AlarmSound( bool alarm )
	{
		if ( alarm )
		{
			SND!.Play();
			SND.ChangeVolume( 100, 0.1 );
		}
		else
		{
			SND!.Stop();
		}
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( "anim_ramps", ply, "tool" ) ) { Remove(); return; }
		var PropLimit = GetConVar( "sbox_maxanim_ramps" ).GetInt();
		if ( IsValid( ply ) )
		{
			if ( ply!.GetCount( "CAP_anim_ramps" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"stool_ramp_anim_limit\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Remove();
				return;
			}
			ply.AddCount( "CAP_anim_ramps", this );
		}
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "sgc_ramp", StarGate.CAP_GmodDuplicator, "Data" ) end
	// -- GAP: the Gmod duplicator class registration is the engine layer's

	// end

	// if CLIENT then (the first block: language.Add("ramp", ...) and the client class SgcRampCl) and the second one: language.Add("sgc_ramp", ...)

	public const int RenderGroup = RENDERGROUP_BOTH;

	/// <summary>The file body at load: scripted_ents.Register of "sgc_ramp" (server and client class) and the client language.Add calls.</summary>
	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "sgc_ramp", () => new SgcRamp(), SgcRamp.SpawnFunction );
		w.Register( "sgc_ramp#cl", () => new SgcRampCl() );
		language.Add( "ramp", SGLanguage.GetMessage( "ramp_kill" ) );
		language.Add( "sgc_ramp", SGLanguage.GetMessage( "ramp_kill" ) );
	}
}
