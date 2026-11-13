using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Weapons;

/// <summary>lua/effects/zat_tracer.lua (Zat-Tracer for GarrysMod10, Copyright (C) 2007 aVoN): the blue beam and the energy bolt with its sinus particles.</summary>
public sealed class ZatTracer : EffectBase
{
	public static MaterialRef ZatShotC = Material( "jintopack/trail" );
	public static MaterialRef ZatBeamC = Material( "effects/tool_tracer" );

	public static void Load( GmodWorld w ) => w.RegisterEffect( "zat_tracer", () => new ZatTracer() );

	MaterialRef ZatShot = ZatShotC, ZatBeam = ZatBeamC;
	Vec3 endpos, start, normal, MainBeamStart;
	double Created, scale, speed, ShotLength, BeamFraction, sgn, length;
	WireColor[] Color = Array.Empty<WireColor>();
	Entity? Owner_;
	bool IsSpectating, Life, hasNormal;
	double[] MainBeamTexCoord = Array.Empty<double>();
	double? Started;

	//################### Init @aVoN
	public override void Init( EffectData data )
	{
		endpos = data.GetStart();
		if ( endpos == new Vec3( 0, 0, 0 ) ) return;
		ZatShot = Material( "jintopack/trail" );
		ZatBeam = Material( "effects/tool_tracer" );
		Created = CurTime();
		scale = 10;
		speed = 15000;
		Color = new[] { GmodLib.Color( 40, 142, 255, 255 ), GmodLib.Color( 138, 193, 255, 255 ) };
		ShotLength = 130; // Tracers energy-beam length
		BeamFraction = 0;
		Owner_ = data.GetEntity();
		Entity.SetParent( Owner_ );
		// Feeded by the server
		IsSpectating = false;
		start = data.GetOrigin();
		if ( data.GetScale() == 1 )
			IsSpectating = true;
		var sgnT = new double[] { 1, -1 };
		sgn = sgnT[math.random( 1, 2 ) - 1]; // For the Zat-Sinus effect: make it start from top or from below (randomness is cool)
		// Mainbeam texturecoordinate randomness
		MainBeamTexCoord = new double[] { math.random( -2, 2 ) / 10.0, math.random( -1, 1 ) / 10.0 };
		Life = true;
		Entity.SetRenderBoundsWS( start, endpos );
	}

	//################### Render the tracer @aVoN
	public override void Render()
	{
		if ( !Life ) return;
		if ( !hasNormal )
		{
			// Failsafe
			if ( !( Owner_ != null && Owner_.IsValid() ) )
			{
				Life = false;
				return;
			}
			// Calculate normal and shootpos
			Entity? viewmodel;
			if ( Owner_ == LocalPlayer() && !IsSpectating )
				viewmodel = Owner_.GetViewModel();
			else
			{
				if ( Owner_.IsPlayer() )
					viewmodel = Owner_.GetActiveWeapon();
				else
					// For NPCs (Because NPC:GetActiveWeapon() is currently serverside)
					// http://www.garrysmod.com/bugs/view.php?id=802 and http://www.garrysmod.com/bugs/view.php?id=801
					viewmodel = Owner_.GetNetworkedEntity( "zat" );
			}
			// Failsafe
			if ( IsValid( viewmodel ) )
			{
				var attach = viewmodel!.GetAttachment( 1 );
				// Failsafe
				if ( attach == null )
				{
					Life = false;
					return;
				}
				start = attach.Pos;
			}
			normal = SourceMath.Normalized( endpos - start );
			length = ( endpos - start ).Length;
			hasNormal = true;
			// Avoid ugly beams on too short distances
			if ( length < 500 )
				MainBeamTexCoord = new[] { -0.1, -0.1 };
			MainBeamStart = start;
		}
		// The main-Beam is getting established
		render.SetMaterial( ZatBeam );
		var multiplyer = Math.Sin( ( CurTime() - Created ) * speed / 2000 );
		if ( multiplyer < 0 ) Life = false;
		Color[0] = Color[0] with { A = 255 * math.Clamp( multiplyer, 0, 1 ) };
		Color[1] = Color[1] with { A = Color[0].A };
		if ( multiplyer > BeamFraction ) BeamFraction = multiplyer;
		render.DrawBeam( MainBeamStart, start + ( endpos - start ) * BeamFraction, scale * 2, MainBeamTexCoord[0], MainBeamTexCoord[1], Color[0] );
		// Create a tracer beam - The actual energy-beam
		if ( Color[0].A >= 150 || Started != null )
		{
			Started ??= CurTime();
			var delta = normal * ( ( CurTime() - Started.Value ) * speed );
			// We reached the End completely - Stop the effect
			var len = delta.Length;
			if ( len >= length * 3 )
			{
				Life = false;
				return;
			}
			MainBeamStart = start + delta / 5; // Let the mainbeam shrink
			if ( len >= length ) return; // End for the tracer
			var st = start + normal * ShotLength;
			var end = start;
			render.SetMaterial( ZatShot );
			render.DrawBeam( st + delta, end + delta, scale * 4, 1, 0, Color[1] );
			// That adds some cool particles (the sinus-wave)
			var em = ParticleEmitter( Entity.GetPos() );
			for ( var i = 1; i <= Math.Floor( FrameTime() * speed / 5 ); i++ )
			{
				var diff = delta + normal * i * 5;
				var pos = start + diff + new Vec3( 0, 0, sgn * scale * Math.Sin( diff.Length / 70 ) );
				var pt = em.Add( "sprites/gmdm_pickups/light", pos );
				//pt:SetVelocity(VectorRand()*math.random(5,15)+Vector(0,0,-math.random(75,150)));
				pt.SetDieTime( 2000 / speed );
				pt.SetStartAlpha( Color[1].A );
				pt.SetEndAlpha( 0 );
				pt.SetStartSize( math.random( 5, 16 ) );
				pt.SetStartSize( 5 );
				pt.SetEndSize( 0 );
				pt.SetRoll( 0 );
				pt.SetRollDelta( math.random( -10, 10 ) );
				pt.SetColor( 40, 142, 255 );
			}
			//em:Finish();
		}
	}

	//################### Think @aVoN
	public override bool Think()
	{
		if ( Life ) Entity.SetRenderBoundsWS( start, endpos );
		return Life;
	}
}
