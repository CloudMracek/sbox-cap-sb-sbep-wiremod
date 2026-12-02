using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.GateExtras;

/// <summary>lua/entities/gravitycontroller.lua (WeltEnSTurm): the gravity controller the gatespawner makes with <c>ConTable</c> set, SERVER and CLIENT blocks.</summary>
public class GravitycontrollerEntity : Entity
{
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	// ENT.Type = "anim"; ENT.Base = "base_gmodentity"
	public string PrintName = "Gravity Controller";
	public string Author = "WeltEnSTurm";
	public string Category = "Stargate";
	public bool IsWire = true;

	// ENT.Spawnable = false; ENT.AdminSpawnable = false
	public string WireDebugName = "GravityController";

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end   (GAP: see GateExtrasClasses.Register)

	// AddCSLuaFile();

	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	/// <summary>self.ConTable: name -> { type, value } (the spawner / the stool make it); the tables are shared, so the Lua writes to fAngBrakePerc stay visible.</summary>
	public Dictionary<string, object?[]>? ConTable
	{
		get => this["ConTable"] as Dictionary<string, object?[]>;
		set => this["ConTable"] = value;
	}
	/// <summary>self.ConTable[name][2]</summary>
	double CT( string key ) => ConTable![key][1] is { } v ? Convert.ToDouble( v ) : 0;

	public CSoundPatch? Sound;
	public PhysObj? phys;
	public double? Weight;
	public bool CanUse, IsGravcontroller, Active, SoundPlaying, HoverMode;
	public double PitchStartup;
	public List<Entity> ConstrainedEntities = new();
	/// <summary>self.ConstrainedEntities.GravControllers (a key of the Lua table beside the entities)</summary>
	public List<Entity> GravControllers = new();
	public double ZPos, ZAddValue, ZAddByKey, HoverSpeed, ZAddMultiplicator, NextHMChange, NextCheckConstrained;
	public List<Entity> LastConstrained = new();
	public double AirbrakeX, AirbrakeY, AirbrakeZ, brakepercent;
	public Vec3? StartVector;
	public Vec3? TargetPos;
	public bool ActiveSPC;
	public Ang VeloC;

	public override void Initialize()
	{
		//math.randomseed(CurTime())
		if ( ConTable == null || ConTable.Count == 0 ) return;
		SetModel( (string)ConTable["sModel"][1]! );
		Sound = CreateSound( this, (string)ConTable["sSound"][1]! );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		phys = GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.Wake();
			if ( Weight != null && Weight != 0 )
			{
				phys.SetMass( Math.Clamp( Weight.Value, 1, 500 ) );
			}
		}
		if ( WireAddon )
		{
			CreateWireInputs( "ZPos", "Hovermode", "Add to Z", "Activate", "AirbrakeX", "AirbrakeY", "AirbrakeZ", "GlobalBrake", "Disable Use" );
			CreateWireOutputs( "Activated" );
		}
		CanUse = true;
		IsGravcontroller = true;
		PitchStartup = 0;
		Active = false;
		ConstrainedEntities = new();

		//Hoverball-like stuff
		ZPos = GetPos().Z;
		ZAddValue = 0;
		ZAddByKey = 0;
		HoverSpeed = 1;
		ZAddMultiplicator = 10;
		NextHMChange = 0;
		NextCheckConstrained = 0;
		LastConstrained = new();
		// if (pewpew and pewpew.NeverEverList and not table.HasValue(pewpew.NeverEverList,self.Entity:GetClass())) then table.insert(pewpew.NeverEverList,self.Entity:GetClass()); end -- pewpew support
		// (GAP: pewpew is not installed in the port, the global is nil)
	}

	// function ENT:UpdateTransmitState() return TRANSMIT_ALWAYS end   (GAP: the shim transmits every scripted entity)

	public override void TriggerInput( string iname, object? v )
	{
		var value = Convert.ToDouble( v ?? 0.0 );
		if ( iname == "Activate" )
		{
			if ( value == 1 )
			{
				ActivateIt( true );
			}
			else
			{
				ActivateIt( false );
			}
		}
		if ( iname == "AirbrakeX" )
		{
			if ( value > 100 )
			{
				value = 100;
			}
			AirbrakeX = value;
		}
		if ( iname == "AirbrakeY" )
		{
			if ( value > 100 )
			{
				value = 100;
			}
			AirbrakeY = value;
		}
		if ( iname == "AirbrakeZ" )
		{
			if ( value > 100 )
			{
				value = 100;
			}
			AirbrakeZ = value;
		}
		if ( iname == "GlobalBrake" )
		{
			if ( value > 100 )
			{
				value = 100;
			}
			brakepercent = value;
		}
		if ( iname == "ZPos" )
		{
			ZPos = value;
		}
		if ( iname == "Hovermode" )
		{
			SetHoverMode( value );
		}
		if ( iname == "Add to Z" )
		{
			ZAddValue = value;
		}
	}

	public void ActivateIt( bool @bool )
	{
		if ( ConTable == null ) return;
		if ( !@bool && Active )
		{
			if ( phys != null && phys.IsValid() )
			{
				phys.Wake();
			}
			SetNetworkedBool( "drawsprite", false );
			Active = false;
			SetWire( "Activated", false );
			foreach ( var e in ConstrainedEntities )
			{
				if ( e is GravitycontrollerEntity ge && ge.IsGravcontroller && ge.Active && e != this )
				{
					return;
				}
			}
		}
		else if ( @bool && !Active )
		{
			if ( CT( "bDrawSprite" ) == 1 ) SetNWBool( "drawsprite", true );
			Sound!.Play();
			SoundPlaying = true;
			Sound.ChangePitch( PitchStartup, 0 );
			Active = true;
			SetWire( "Activated", true );
		}
		ConstrainedEntities = constraint.GetAllConstrainedEntities( this );
		if ( ConTable.ContainsKey( "bBrakeOnly" ) && CT( "bBrakeOnly" ) == 0 || ConTable.ContainsKey( "bSGAPowerNode" ) && CT( "bSGAPowerNode" ) == 1 )
		{
			if ( CT( "bSGAPowerNode" ) == 1 )
			{
				TargetPos = GetPos();
			}
			foreach ( var e in ConstrainedEntities )
			{
				if ( @bool && Active )
				{
					SetEntGravity( e, true );
				}
				else if ( !@bool && !Active )
				{
					SetEntGravity( e, false );
				}
			}
		}
	}

	public override void Use( Entity? a )
	{
		Use( a, null );
	}

	public void Use( Entity? a, Entity? c )
	{
		if ( GetWire( "Disable Use", 0 ) > 0 ) return;
		if ( !a!.KeyPressed( IN_USE ) ) return;
		if ( !( a == Owner ) ) return;
		if ( Active && CanUse )
		{
			ActivateIt( false );
		}
		else if ( !Active && CanUse )
		{
			ActivateIt( true );
		}
	}

	static readonly Vec3 NULLVEC = new( 0, 0, 0 );
	public override void PhysicsUpdate( PhysObj phys )
	{
		if ( !phys.IsValid() ) return;
		var actvel = phys.GetVelocity();
		var vel = NULLVEC;
		var pos = GetPos();
		if ( CT( "bSGAPowerNode" ) != 1 )
		{
			if ( CT( "bRelativeToGrnd" ) == 0 && HoverMode )
			{
				if ( ZAddValue != 0 )
				{
					ZPos = ZPos + ZAddValue;
				}
				// if !self.ZAddByKey then self.ZAddByKey = 0 end   (a number here, never nil)
				if ( ZAddByKey != 0 )
				{
					ZPos = ZPos + ZAddByKey;
				}
			}
			else if ( HoverMode )
			{
				// self.StartVector is never set in the Lua: the multiplication errors and the function ends there
				if ( StartVector == null ) return;
				var trd = new Trace
				{
					start = pos,
					endpos = LocalToWorld( StartVector.Value * CT( "fHeightAboveGrnd" ) ),
					filter = new List<Entity> { this },
					mask = MASK_SHOT_HULL + MASK_WATER,
				};
				var tr = util.TraceLine( trd );
				if ( tr.Hit )
				{
					vel = vel - ( trd.endpos - tr.HitPos ) * CT( "fHoverSpeed" );
				}
			}
			if ( CT( "bGlobalBrake" ) == 0 && !ActiveSPC && ( Active || CT( "bAlwaysBrake" ) == 1 ) )
			{
				var veladd = WorldToLocal( GetVelocity() + pos );
				veladd = new Vec3( veladd.X - veladd.X * CT( "fAirbrakeX" ) / 100, veladd.Y, veladd.Z );
				veladd = new Vec3( veladd.X, veladd.Y - veladd.Y * CT( "fAirbrakeY" ) / 100, veladd.Z );
				veladd = new Vec3( veladd.X, veladd.Y, veladd.Z - veladd.Z * CT( "fAirbrakeZ" ) / 100 );
				vel = vel + LocalToWorld( veladd ) - pos;
			}
			else if ( CT( "bGlobalBrake" ) == 1 && ( Active || CT( "bAlwaysBrake" ) == 1 ) )
			{
				vel = vel + actvel * ( ( 100.0 - CT( "fBrakePercent" ) ) / 100.0 );
			}
			if ( HoverMode && CT( "bRelativeToGrnd" ) == 0 )
			{
				if ( ZPos != 0 )
				{
					vel = vel + new Vec3( 0, 0, ZPos - pos.Z ) * CT( "fHoverSpeed" ) / 3;
				}
			}
			if ( CT( "bAngularBrake" ) == 1 && ( Active || CT( "bAlwaysBrake" ) == 1 ) )
			{
				var avel = phys.GetAngleVelocity();
				if ( CT( "fAngBrakePerc" ) > 100 ) ConTable!["fAngBrakePerc"][1] = 100.0;
				// self.VeloC = (Angle(0,0,0) - avel): the angular velocity is a Vector in the shim
				var veloC = new Vec3( 0, 0, 0 ) - avel;
				phys.AddAngleVelocity( ( CT( "fAngBrakePerc" ) / 100 ) * veloC );
			}
		}
		else if ( Active && TargetPos != null )
		{
			vel = TargetPos.Value - pos - actvel / 2;
		}
		if ( PitchStartup == 100 )
		{
			var soundvel = GetVelocity().Length;
			if ( soundvel > 900 ) soundvel = 900;
			Sound!.ChangePitch( 100 + ( soundvel / 6 ), 0 );
		}
		if ( vel != NULLVEC )
		{
			phys.SetVelocity( vel );
		}
	}

	public void SetHoverMode( double b )
	{
		var crt = CurTime();
		if ( NextHMChange > crt ) return;
		double adp = 0;
		double div = 0;
		GravControllers = new();
		foreach ( var e in ConstrainedEntities )
		{
			if ( e is GravitycontrollerEntity ge && ge.IsGravcontroller )
			{
				adp = adp + e.GetPos().Z;
				div = div + 1;
				GravControllers.Add( e );
			}
		}
		foreach ( var gc in GravControllers )
		{
			var g = (GravitycontrollerEntity)gc;
			g.ZPos = adp / div;
			g.NextHMChange = crt + 1;
			if ( b == 0 )
			{
				g.HoverMode = false;
			}
			else
			{
				g.HoverMode = true;
			}
		}
	}

	public override void OnRemove()
	{
		ActivateIt( false );
		if ( Sound != null )
		{
			Sound.Stop();
		}
	}

	public void SetEntGravity( Entity e, bool b )
	{
		var ephys = e["phys"] as PhysObj;
		if ( ephys == null )
		{
			ephys = e.GetPhysicsObject();
			e["phys"] = ephys;
		}
		if ( ephys != null && ephys.IsValid() )
		{
			var gb = ephys.IsGravityEnabled();
			if ( !b && !gb )
			{
				if ( !( e["environment"] is BaseSbEnvironment env && ( env.IsSpace() || env.IsStar() ) ) )
				{
					ephys.EnableGravity( true );
				}
				e["IgnoreGravity"] = false;
			}
			else if ( b && gb )
			{
				ephys.EnableGravity( false );
				e["IgnoreGravity"] = true;
			}
		}
	}

	public override bool Think()
	{
		if ( ConTable == null || ConTable.Count == 0 ) { Remove(); return false; }
		var crt = CurTime();
		// self.ConTable["bLiveGravity"]==1 compares the { type, value } table with 1: never true
		if ( crt > NextCheckConstrained && false && CT( "bBrakeOnly" ) == 0 || CT( "bSGAPowerNode" ) == 1 )
		{
			var t = constraint.GetAllConstrainedEntities( this );
			foreach ( var e in t )
			{
				// e.phys and IsValid(e.Phys): e.Phys (capital P) is never set, so the branch never runs
			}
			NextCheckConstrained = crt + 1;
		}
		PitchStartup = Math.Clamp( PitchStartup + ( Active ? 1 : -1 ), 0, 100 );
		if ( !Active && PitchStartup == 0 && SoundPlaying )
		{
			Sound!.Stop();
			SoundPlaying = false;
		}
		if ( SoundPlaying )
		{
			Sound!.ChangePitch( PitchStartup, 0 );
		}
		if ( PitchStartup < 100 )
		{
			NextThink( crt );
			return true;
		}
		return false;
	}

	static void GoUp( Entity p, Entity e )
	{
		if ( e == null || !e.IsValid() ) return;
		( (GravitycontrollerEntity)e ).ZAddByKey = ( (GravitycontrollerEntity)e ).CT( "fHoverSpeed" );
	}
	static void GoDown( Entity p, Entity e )
	{
		if ( e == null || !e.IsValid() ) return;
		( (GravitycontrollerEntity)e ).ZAddByKey = -( (GravitycontrollerEntity)e ).CT( "fHoverSpeed" );
	}
	static void GoStop( Entity p, Entity e )
	{
		if ( e == null || !e.IsValid() ) return;
		( (GravitycontrollerEntity)e ).ZAddByKey = 0;
	}
	static void ToggleHovermode( Entity p, Entity e )
	{
		if ( e == null || !e.IsValid() ) return;
		var g = (GravitycontrollerEntity)e;
		if ( !g.HoverMode )
		{
			g.SetHoverMode( 1 );
		}
		else
		{
			g.SetHoverMode( 0 );
		}
	}
	static void FireGravitycontroller( Entity ply, Entity ent )
	{
		if ( !ent.IsValid() ) return;
		var g = (GravitycontrollerEntity)ent;
		if ( g.Active )
		{
			g.ActivateIt( false );
		}
		else
		{
			g.ActivateIt( true );
		}
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		Owner = ply;
		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	// end

	/// <summary>The file body at load: scripted_ents.Register of "gravitycontroller" (server and client class) and the numpad.Register calls.</summary>
	public static void Register( GmodWorld w )
	{
		w.Register( "gravitycontroller", () => new GravitycontrollerEntity() );
		w.Register( "gravitycontroller#cl", () => new GravitycontrollerCl() );
		numpad.Register( "GoUp", GoUp );
		numpad.Register( "GoDown", GoDown );
		numpad.Register( "GoStop", GoStop );
		numpad.Register( "ToggleHoverMode", ToggleHovermode );
		numpad.Register( "FireGravitycontroller", FireGravitycontroller );
	}
}

/// <summary>lua/entities/gravitycontroller.lua, the <c>if CLIENT then</c> block: the glow sprites of an active controller.</summary>
public sealed class GravitycontrollerCl : Entity
{
	public MaterialRef? Glow;

	public override void Initialize()
	{
		Glow = Material( "sprites/light_glow02_add" );
	}

	public override void Draw()
	{
		var drawsprite = GetNetworkedBool( "drawsprite" );
		DrawModel();
		if ( drawsprite )
		{
			var vel = GetVelocity().Length;
			var rad = BoundingRadius();
			var pos = GetPos(); /* + self.Entity:GetUp()*rad/2 */
			vel = vel / 700 + 0.2;
			if ( vel > 1 ) vel = 1;
			render.SetMaterial( Glow! );
			var color = Color( (int)( 70 * vel ), (int)( 180 * vel ), (int)( 255 * vel ), 255 );
			render.DrawSprite( pos, rad * 2, rad * 2, color );
			render.DrawSprite( pos, rad * 3, rad * 3, color );
			render.DrawSprite( pos, rad * 4, rad * 4, color );
		}
	}
}
