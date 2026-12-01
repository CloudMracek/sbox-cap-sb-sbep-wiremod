using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ships;

/// <summary>lua/entities/puddle_jumper/server/sv_control.lua. ENT.PlayerColor is the field of the main file.</summary>
public partial class PuddleJumper
{
	public void ExitJumper( Entity? _ = null ) //################# Get out the jumper@RononDex
	{
		if ( IsValid( Pilot ) )
		{
			StarGateKeyBoard.ResetKeys( Pilot, "PuddleJumper" );

			Pilot!.UnSpectate();
			Pilot.DrawViewModel( true );
			Pilot.DrawWorldModel( true );
			Pilot.Spawn();
			Pilot.SetNetworkedBool( "isFlyingjumper", false );
			Pilot.SetPos( GetPos() + GetForward() * 15 + GetUp() * -40 );
			AllowActivation = false;
			Pilot.SetHealth( health );
			Pilot.SetMoveType( MOVETYPE_WALK );
			Pilot.SetCollisionGroup( COLLISION_GROUP_PLAYER );
			//--self.Pilot:SetScriptedVehicle(NULL)
			Pilot.SetNetworkedEntity( "ScriptedVehicle", null );
			Pilot.SetViewEntity( null );
			Pilot.SetCollisionGroup( COLLISION_GROUP_PLAYER );
			Pilot.SetColor( PlayerColor );
			foreach ( var v in PWeapons )
			{
				Pilot.Give( v );
			}
			Pilot = null;
		}

		if ( IsValid( PilotAvatar ) )
		{
			PilotAvatar!.Remove();
		}

		if ( IsValid( this ) )
		{
			EmitSound( Sounds.Shutdown, 100, 100 );
			SetNetworkedEntity( "jumper", null );
			HoverPos = GetPos();
			SetWire( "Driver", null );

			RemoveDrones(); // Remove the drone props... SO MANY BUGS BECAUSE OF THESE THINGS!
			Roll = 0;
			LiftOff = false;
			Inflight = false;
			Accel.FWD = 0;
			Accel.RIGHT = 0;
			Accel.UP = 0;

			SetNetworkedBool( "JumperInflight", false );

			SpawnToggleButton( Owner );
			SpawnBulkHeadDoor( null, Owner );
			SpawnBackDoor( null, Owner );
			if ( door )
			{
				Door!.SetSolid( SOLID_NONE );
			}
			SpawnOpenedDoor( Owner );
			//self:SpawnSeats();

			ToggleRotorwash( false );

			if ( epodo )
			{
				TogglePods();
			}
			timer.Simple( 0.75, () =>
			{
				AllowActivation = true;
			} );
		}
	}

	public void AutoPilot( bool b )
	{
		if ( b )
		{
			if ( Autopilot ) return;
			var gate = FindGate( 5000 );
			if ( IsValid( gate ) )
			{
				if ( (GetPos() - gate!.GetPos()).Dot( gate.GetForward() ) > 0 )
				{
					var Dist = WorldToLocal( gate.GetPos() ).X;
					if ( Dist < 600 ) Dist = 600;
					AutoAlignPos = gate.GetPos() + gate.GetForward() * Dist;

					//self.AutoAlignAng = Angle(0,0,0)

					var gateRoll = gate.GetAngles().R;
					AutoAlignAng = gate.GetAngles() + Angle( 180, 0, -180 - gateRoll * 2 );

					Autopilot = true;
					AutoGate = gate;
					Pilot!.ChatPrint( "AutoPilot Engaged" );

					if ( epodo )
					{
						TogglePods();
					}

					if ( Truthy( Cloaked ) )
					{
						ToggleCloak();
					}

					if ( Shielded )
					{
						ToggleShield();
					}

					if ( door )
					{
						ToggleDoor();
					}
				}
				else
				{
					Pilot!.ChatPrint( "Please Move to the front of the Stargate" );
				}
			}
			else
			{
				Pilot!.ChatPrint( "You are not in range of a Stargate" );
			}
		}
		else
		{
			AutoAlignPos = null;
			AutoAlignAng = null;
			Autopilot = false;
			AutoGate = null;
			FinalAlignment = false;
			Pilot!.ChatPrint( "AutoPilot Disengaged" );
		}
	}

	public void EnterJumper( Entity ply ) //############### Get in the jumper @ RononDex
	{
		if ( AllowActivation )
		{
			GetPhysicsObject().Wake();
			GetPhysicsObject().EnableMotion( true );
			Inflight = true;
			Pilot = ply;
			SetWire( "Driver", Pilot );
			Roll = 0;
			if ( BulkHead )
			{
				ToggleBulkHead();
			}

			if ( !Truthy( Cloaked ) )
			{
				ToggleRotorwash( true );
			}

			//ply:SetScriptedVehicle(self)
			ply.SetNetworkedEntity( "ScriptedVehicle", this ); // still needed for event horizon
			ply.SetViewEntity( this );

			foreach ( var v in ply.GetWeapons() )
			{
				PWeapons.Add( v.GetClass() );
			}
			health = ply.Health();

			AllowActivation = false;
			LiftOff = true;
			EmitSound( Sounds.Startup, 100, 100 );
			ply.DrawViewModel( false );
			ply.DrawWorldModel( false );

			StartPos = GetPos();

			RemoveAll(); // We need to remove all welded props in order to go through gates properly.

			ply.Spectate( OBS_MODE_CHASE );
			ply.StripWeapons();

			ply.SetNetworkedBool( "isFlyingjumper", true );
			ply.SetNetworkedEntity( "jumper", this );
			SetNetworkedBool( "JumperInflight", true );
			PlayerColor = ply.GetColor();
			ply.SetRenderMode( RENDERMODE_TRANSALPHA );
			ply.SetColor( Color( 255, 255, 255, 0 ) );
			ply.SpectateEntity( this );
			ply.SetMoveType( MOVETYPE_OBSERVER );
			ply.SetCollisionGroup( COLLISION_GROUP_WEAPON );
			ply.SetEyeAngles( GetAngles() );
			if ( !Truthy( Cloaked ) ) { SpawnPilot( GetPos() + GetForward() * 47.5 + GetUp() * -17.5 + GetRight() * 32.5 ); }
			ply.Flashlight( false );
		}
		Entered = true;
		timer.Simple( 0.75, () =>
		{
			AllowActivation = true;
			LiftOff = false;
		} );
	}
}
