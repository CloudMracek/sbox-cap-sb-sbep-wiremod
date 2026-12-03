using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ramps;

/// <summary>lua/entities/icarus_ramp.lua (Copyright 2012 by AlexALX), the SERVER block: the Icarus ramp with alarm, smoke and lightning.</summary>
public class IcarusRamp : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public string PrintName = "Icarus Ramp";
	public string Author = "AlexALX";
	public string Category = "Stargate Carter Addon Pack";

	// ENT.Spawnable = false; ENT.AdminSpawnable = false

	public bool IsRamp = true;

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end   (GAP: see RampClasses.Register)
	// AddCSLuaFile()

	// ENT.CDSIgnore = true;
	public IcarusRamp() { CDSIgnore = true; }

	public Entity? Gate;
	public bool irisclose, nalarm, FullEffects;
	public string snd = "";
	public double WireSmoke, WireNormalAlarm, WireLight;
	public string? NormalAlarm;
	public CSoundPatch? SND;

	public override void Initialize()
	{
		// if (WireAddon) then self.Inputs = WireLib.CreateInputs( self.Entity, {"Activation Alarm","Smoke Mode","Lightning Mode","Make Lightning"}); end
		CreateWireInputs( "Activation Alarm", "Smoke Mode", "Lightning Mode", "Make Lightning" );
		SetModel( "models/zsdaniel/icarus_ramp/icarus_ramp.mdl" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetNetworkedBool( "icarus_smoke", false );
		var phys = GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.EnableMotion( false );
			phys.EnableGravity( true );
			phys.SetMass( 1000 );
			phys.Wake();
		}
		SetNWBool( "icarus_smoke", false );
		irisclose = true;
		snd = "alarm/SGC_alarm.wav";
		nalarm = false;
		WireNormalAlarm = 0;
		FullEffects = false;
		WireSmoke = 0;
		WireLight = 0;
	}

	public static Entity? Ramp;

	public static Entity? SpawnFunction( Entity p, TraceRes t )
	{
		if ( !t.HitWorld ) return null;
		var e = ents.Create( "icarus_ramp" );
		e.SetPos( t.HitPos + new Vec3( 0, 0, 41 ) );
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
		var v = math.tonumber( value );
		if ( variable == "Activation Alarm" )
		{
			WireNormalAlarm = v;
		}
		else if ( variable == "Smoke Mode" )
		{
			WireSmoke = v;
		}
		else if ( variable == "Lightning Mode" )
		{
			WireLight = v;
		}
		else if ( variable == "Make Lightning" )
		{
			if ( v == 1 || v > 3 )
			{
				if ( math.random( 0, 1 ) == 1 )
				{
					ActivateBeam( true );
				}
				else
				{
					ActivateBeam();
				}
			}
			else if ( v == 2 )
			{
				ActivateBeam();
			}
			else if ( v == 3 )
			{
				ActivateBeam( true );
			}
		}
	}

	public override void OnRemove()
	{
		if ( this != null && IsValid() )
		{
			Remove();
			SetNWBool( "icarus_smoke", false );
		}
	}

	public void EffectThink()
	{
		if ( IsValid( Gate ) && WireLight >= 0 )
		{
			var chevron = StargateMembers.GetWire( Gate, "Chevron", 0, true );
			var locked = StargateMembers.GetWire( Gate, "Chevron Locked", 0, true );
			if ( StargateMembers.NewActive( Gate ) && ( ( chevron == 8 && locked == 0 ) || chevron == 9 || chevron == -9 || ( WireLight == 1 && ( locked == 1 || chevron < -6 ) ) ) || WireLight >= 2 )
			{
				if ( math.random( 0, 1 ) == 1 )
				{
					CreateBeam();
					if ( math.random( 0, 1 ) == 1 )
					{
						timer.Simple( 0.25, () =>
						{
							if ( IsValid( this ) )
							{
								CreateBeam();
							}
						} );
					}
				}
				if ( FullEffects && math.random( 0, 1 ) == 1 )
				{
					timer.Simple( 0.5, () =>
					{
						if ( IsValid( this ) )
						{
							CreateBeam();
						}
					} );
				}

				if ( StargateMembers.IsOpen( Gate ) && math.random( 0, 1 ) == 1 )
				{
					timer.Simple( 0.75, () =>
					{
						if ( IsValid( this ) )
						{
							CreateBeam();
						}
					} );
				}

				if ( math.random( 0, 3 ) == 1 )
				{
					timer.Simple( 3.0, () =>
					{
						if ( IsValid( this ) )
						{
							CreateBeam();
						}
					} );
				}

				if ( !FullEffects )
				{
					timer.Simple( 1.5, () =>
					{
						if ( IsValid( this ) )
						{
							if ( WireSmoke >= 0 )
							{
								SetNWBool( "icarus_smoke", true );
							}
							FullEffects = true;
						}
					} );
				}
				else
				{
					if ( WireSmoke >= 2 )
					{
						SetNWBool( "icarus_smoke", true );
					}
					else if ( WireSmoke < 0 )
					{
						SetNWBool( "icarus_smoke", false );
					}
				}
			}
			else
			{
				if ( StargateMembers.NewActive( Gate ) && WireSmoke == 1 )
				{
					timer.Simple( 1.0, () =>
					{
						if ( IsValid( this ) )
						{
							SetNWBool( "icarus_smoke", true );
						}
					} );
				}
				else
				{
					if ( WireSmoke >= 2 )
					{
						SetNWBool( "icarus_smoke", true );
					}
					else
					{
						SetNWBool( "icarus_smoke", false );
					}
				}
				FullEffects = false;
			}
		}
		else
		{
			FullEffects = false;
			if ( WireSmoke >= 2 )
			{
				SetNWBool( "icarus_smoke", true );
			}
			else
			{
				SetNWBool( "icarus_smoke", false );
			}
		}
	}

	public override bool Think()
	{
		GateFinder();
		EffectThink();
		LowThink();
		NextThink( CurTime() + 0.1 );
		return true;
	}

	public void ActivateBeam( bool right = false )
	{
		// math.random(-180,-200): the upper limit is below the lower one; LuaJIT does not check it (floor(r*(hi-lo+1))+lo), so the double overload
		var rnd_forw = math.random( -180.0, -200.0 );
		var rnd_forw2 = math.random( -185.0, -195.0 );

		var rnd_right = math.random( 50, 115 );

		// ugly, but havn't ideas how do this better
		double up = -225, rm = 12, dw = -210;
		if ( rnd_right >= 110 && rnd_right <= 115 )
		{
			( up, rm, dw ) = ( -205, 15, -190 );
		}
		else if ( rnd_right >= 105 && rnd_right < 110 )
		{
			( up, rm, dw ) = ( -210, 13, -200 );
		}
		else if ( rnd_right >= 100 && rnd_right < 105 )
		{
			( up, rm, dw ) = ( -215, 10, -200 );
		}
		else if ( rnd_right >= 95 && rnd_right < 100 )
		{
			( up, rm, dw ) = ( -220, 12, -205 );
		}
		else if ( rnd_right >= 90 && rnd_right < 95 )
		{
			( up, rm, dw ) = ( -225, 11, -210 );
		}
		else if ( rnd_right >= 85 && rnd_right < 90 )
		{
			( up, rm, dw ) = ( -230, 9, -210 );
		}
		else if ( rnd_right >= 80 && rnd_right < 85 )
		{
			( up, rm, dw ) = ( -235, 8, -212 );
		}
		else if ( rnd_right >= 75 && rnd_right < 80 )
		{
			( up, rm, dw ) = ( -238, 10, -217 );
		}
		else if ( rnd_right >= 70 && rnd_right < 75 )
		{
			( up, rm, dw ) = ( -242, 10, -218 );
		}
		else if ( rnd_right >= 60 && rnd_right < 70 )
		{
			( up, rm, dw ) = ( -243, 9, -220 );
		}
		else if ( rnd_right >= 50 && rnd_right < 60 )
		{
			( up, rm, dw ) = ( -247, 7, -225 );
		}

		var startpos = GetPos() + GetForward() * ( rnd_forw ) + GetRight() * ( rnd_right ) - GetUp() * ( up );
		var endpos = GetPos() + GetForward() * ( rnd_forw2 ) + GetRight() * ( rnd_right - rm ) - GetUp() * ( dw );
		if ( right )
		{
			startpos = GetPos() + GetForward() * ( rnd_forw ) + GetRight() * ( rnd_right * ( -1 ) ) - GetUp() * ( up );
			endpos = GetPos() + GetForward() * ( rnd_forw2 ) + GetRight() * ( rnd_right * ( -1 ) - rm * ( -1 ) ) - GetUp() * ( dw );
		}

		var fx = new EffectData();
		fx.SetOrigin( startpos );
		fx.SetStart( endpos );
		util.Effect( "icarus_zap", fx );
	}

	public void CreateBeam()
	{
		var rnd = math.random( 0, 4 );
		if ( rnd >= 0 && rnd <= 1 )
		{
			ActivateBeam();
		}
		else if ( rnd == 2 )
		{
			ActivateBeam();
			ActivateBeam( true );
		}
		else
		{
			ActivateBeam( true );
		}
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
			if ( StargateMembers.NewActive( Gate ) || StargateMembers.IsOpen( Gate ) || WireLight >= 2 )
			{
				SetSkin( 1 );
			}
			else
			{
				SetSkin( 0 );
			}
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

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "icarus_ramp", StarGate.CAP_GmodDuplicator, "Data" ) end
	// -- GAP: the Gmod duplicator class registration is the engine layer's

	// end

	// if CLIENT then (IcarusRampCl) ... language.Add("ramp", ...) / language.Add("icarus_ramp", ...)

	public const int RenderGroup = RENDERGROUP_BOTH;

	/// <summary>The file body at load: scripted_ents.Register of "icarus_ramp" (server and client class) and the client language.Add calls.</summary>
	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "icarus_ramp", () => new IcarusRamp(), IcarusRamp.SpawnFunction );
		w.Register( "icarus_ramp#cl", () => new IcarusRampCl() );
		language.Add( "ramp", SGLanguage.GetMessage( "ramp_kill" ) );
		language.Add( "icarus_ramp", SGLanguage.GetMessage( "ramp_kill" ) );
	}
}
