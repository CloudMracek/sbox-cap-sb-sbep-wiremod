using System;
using System.Collections.Generic;
using Wire.Cap.Weapons;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Ships;

/// <summary>
/// lua/entities/sg_vehicle_base.lua: the CLIENT block (engine sound, CalcView, Draw). The clients of the vehicles derive from this class.
/// </summary>
public abstract class SgVehicleBaseCl : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public bool IsSGVehicle = true;
	public bool IsSGVehicleCustomView;
	public string Vehicle = "";
	public double Dist, UDist;
	public Wire.Gmod.ParticleEmitter FXEmitter = null!;
	public Dictionary<string, bool> SoundsOn = new();
	public CSoundPatch? EngineSound;
	/// <summary>self.Sounds.Engine of the derived entity (ENT.Sounds = { Engine = Sound(...) }).</summary>
	public string? EngineSoundPath;

	public override void Initialize()
	{
		//self:SetShouldDrawInViewMode( true )
		FXEmitter = new Wire.Gmod.ParticleEmitter( GetPos() );
		SoundsOn = new();
		if ( EngineSoundPath != null )
		{
			EngineSound = EngineSound ?? CreateSound( this, EngineSoundPath );
		}
	}

	static CalcViewTable? SGVehBaseCalcView( Entity Player, Vec3 Origin, Ang Angles, double FieldOfView )
	{
		var view = new CalcViewTable();
		var p = Player;
		var self = p.GetNetworkedEntity( "ScriptedVehicle", null );

		if ( self is SgVehicleBaseCl v && IsValid( self ) && v.IsSGVehicle && !v.IsSGVehicleCustomView )
		{
			var pos = self.GetPos() + self.GetUp() * v.UDist + LocalPlayer().GetAimVector().GetNormalized() * v.Dist;
			var face = ((self.GetPos() + Vector( 0, 0, 100 )) - pos).Angle();
			view.origin = pos;
			view.angles = face;
			return view;
		}
		return null;
	}

	public override void Draw()
	{
		DrawModel();
	}

	public override void OnRemove()
	{
		if ( EngineSound != null )
		{
			EngineSound.Stop();
		}
	}

	public override bool Think()
	{
		var p = LocalPlayer();
		var IsDriver = (p.GetNetworkedEntity( Vehicle, null ) == this);
		var IsFlying = p.GetNWBool( "Flying" + Vehicle, false );

		//######### Handle engine sound
		if ( IsFlying && IsDriver )
		{
			// Normal behaviour for Pilot or people who stand outside
			StartClientsideSound( "Engine" );
			//#########  Now add Pitch etc
			var velo = GetVelocity();
			var pitch = GetVelocity().Length;
			double doppler = 0;
			// For the Doppler-Effect!
			if ( !IsDriver )
			{
				// Does the vehicle fly to the player or away from him?
				var dir = (p.GetPos() - GetPos());
				doppler = velo.Dot( dir ) / (150 * dir.Length);
			}
			if ( SoundsOn.GetValueOrDefault( "Engine" ) )
			{
				EngineSound!.ChangePitch( math.Clamp( 60 + pitch / 25, 75, 100 ) + doppler, 0 );
			}
		}
		else
		{
			StopClientsideSound( "Engine" );
		}
		return false;
	}

	//################# Starts a sound clientside @aVoN
	public void StartClientsideSound( string mode )
	{
		if ( !SoundsOn.GetValueOrDefault( mode ) )
		{
			if ( mode == "Engine" && EngineSound != null )
			{
				EngineSound.Stop();
				EngineSound.SetSoundLevel( 90 );
				EngineSound.PlayEx( 1, 100 );
			}
			SoundsOn[mode] = true;
		}
	}

	//################# Stops a sound clientside @aVoN
	public void StopClientsideSound( string mode )
	{
		if ( SoundsOn.GetValueOrDefault( mode ) )
		{
			if ( mode == "Engine" && EngineSound != null )
			{
				EngineSound.FadeOut( 2 );
			}
			SoundsOn.Remove( mode );
		}
	}

	/// <summary>The file body at load: hook.Add("CalcView", "SGVehBaseCalcView", SGVehBaseCalcView).</summary>
	public static void Hooks()
	{
		hook.Add( "CalcView", "SGVehBaseCalcView", a => SGVehBaseCalcView( (Entity)a[0]!, (Vec3)a[1]!, (Ang)a[2]!, Convert.ToDouble( a[3] ) ) );
	}
}
