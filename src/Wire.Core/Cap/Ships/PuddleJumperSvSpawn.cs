using System;
using System.Collections.Generic;
using Wire.Cap.Shield;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ships;

/// <summary>lua/entities/puddle_jumper/server/sv_spawn.lua. GAPS: ents.Create("cloaking"), ("jumper_button"), ("prop_vehicle_prisoner_pod") and ("prop_physics" with a model of the jumper) are the entities of the engine layer.</summary>
public partial class PuddleJumper
{
	//###### Spawn the shield @RononDex
	public void SpawnShieldGen( Entity? p )
	{
		if ( IsValid( this ) )
		{
			var e = ents.Create( "ship_shield_generator" );
			e.SetPos( GetPos() + GetForward() * -125 );
			e.SetAngles( GetAngles() );
			e.SetParent( this );
			e.Spawn();
			e.Activate();
			e.AddFlags( FL_DONTTOUCH );
			e.SetSolid( SOLID_NONE );
			e.SetColor( Color( 255, 255, 255, 0 ) );
			e.SetRenderMode( RENDERMODE_TRANSALPHA );
			e["JumperPart"] = true;
			Shields = e;
			var sg = (ShipShieldGenerator)e;
			sg.StrengthMultiplier = new[] { 0.1, 0.5, -5 };
			sg.SetShieldColor( 1, 0.98, 0.94 );
			if ( CPPI && IsValid( p ) && e.CPPISetOwner != null ) e.CPPISetOwner( p! );
		}
	}

	//###### Spawn the solid doors @RononDex
	public void SpawnBackDoor( Entity? ent, Entity? p = null )
	{
		var e = ent ?? ents.Create( "prop_physics" );
		e.SetModel( Gibs["Gib1"] );
		e.SetPos( GetPos() );
		e.SetAngles( GetAngles() );
		e.Spawn();
		e.Activate();
		e.AddFlags( FL_DONTTOUCH );
		e.SetColor( Color( 255, 255, 255, 0 ) );
		e.SetRenderMode( RENDERMODE_TRANSALPHA );
		e["JumperPart"] = true;
		if ( ent == null ) constraint.Weld( e, this, 0, 0, 0, true );
		Door = e;
		if ( CPPI && IsValid( p ) && e.CPPISetOwner != null ) e.CPPISetOwner( p! );
	}

	public void SpawnBulkHeadDoor( Entity? ent, Entity? p = null )
	{
		var e = ent ?? ents.Create( "prop_physics" );
		e.SetModel( Gibs["Gib3"] );
		e.SetPos( GetPos() );
		e.SetAngles( GetAngles() );
		e.Spawn();
		e.Activate();
		e.AddFlags( FL_DONTTOUCH );
		e.SetRenderMode( RENDERMODE_TRANSALPHA );
		e.SetColor( Color( 255, 255, 255, 0 ) );
		e["JumperPart"] = true;
		if ( ent == null ) constraint.Weld( e, this, 0, 0, 0, true );
		BulkDoor = e;
		if ( CPPI && IsValid( p ) && e.CPPISetOwner != null ) e.CPPISetOwner( p! );
	}

	//############# Cloak @ aVoN
	public void Status( bool b, bool nosound = false )
	{
		if ( b )
		{
			if ( !Enabled() )
			{
				var e = ents.Create( "cloaking" );
				e["Size"] = 80.0;
				e.SetPos( GetPos() + GetForward() * -100 );
				e.SetAngles( GetAngles() );
				e.SetParent( this );
				e.Spawn();
				EmitSound( Sounds.Cloak, 100, math.random( 80, 100 ) );
				if ( e != null && e.IsValid() && !Truthy( e["Disable"] ) ) // When our new cloak mentioned, that there is already a cloak
				{
					Cloak = e;
					Cloaked = e;
					return;
				}
			}
		}
		else
		{
			if ( Enabled() )
			{
				Cloak!.Remove();
				Cloak = null;
				EmitSound( Sounds.Uncloak, 80, math.random( 90, 110 ) );
			}
		}
		return;
	}

	public void SpawnToggleButton( Entity? p )
	{
		var e = new Entity?[5];
		for ( var i = 1; i <= 4; i++ )
		{
			e[i] = ents.Create( "jumper_button" );
			e[i]!.Spawn();
			e[i]!.Activate();
			e[i]!.SetParent( this );
			e[i]!.AddFlags( FL_DONTTOUCH );
			if ( !Truthy( Cloaked ) )
			{
				e[i]!.SetColor( Color( 64, 65, 48, 127.5 ) );
			}
			else
			{
				e[i]!.SetColor( Color( 255, 255, 255, 0 ) );
			}
			e[i]!.SetRenderMode( RENDERMODE_TRANSALPHA );
			e[i]!["Parent"] = this;
			//constraint.Weld(e[i],self,0,0,0,true);
			e[i]!["JumperPart"] = true;
			Buttons[i] = e[i];
			if ( i == 1 )
			{
				e[i]!["RearDoor"] = true;
				e[i]!["Bulkhead"] = false;
				e[i]!.SetPos( GetPos() - GetForward() * 238 + GetRight() * 38 + GetUp() * 12 );
				e[i]!.SetAngles( GetAngles() + Angle( 47.535, 47, 39.105 ) );
			}
			else if ( i == 2 )
			{
				e[i]!["RearDoor"] = true;
				e[i]!["Bulkhead"] = false;
				e[i]!.SetPos( GetPos() - GetForward() * 224 + GetRight() * -38 + GetUp() * 8 );
				e[i]!.SetAngles( GetAngles() + Angle( 47.535, 47, 39.105 ) );
			}
			else if ( i == 3 )
			{
				e[i]!["RearDoor"] = false;
				e[i]!["Bulkhead"] = true;
				e[i]!.SetPos( GetPos() - GetForward() * 40 + GetRight() * 29 + GetUp() * 12 );
				e[i]!.SetAngles( GetAngles() + Angle( 90, 0, 0 ) );
			}
			else if ( i == 4 )
			{
				e[i]!["RearDoor"] = false;
				e[i]!["Bulkhead"] = true;
				e[i]!.SetPos( GetPos() - GetForward() * 32 + GetRight() * -29 + GetUp() * 12 );
				e[i]!.SetAngles( GetAngles() + Angle( 90, 0, 0 ) );
			}
			if ( CPPI && IsValid( p ) && e[i]!.CPPISetOwner != null ) e[i]!.CPPISetOwner( p! );
		}
	}

	public void SpawnOpenedDoor( Entity? p = null )
	{
		var d = ents.Create( "prop_physics" );
		d.SetPos( GetPos() - GetForward() * 145 + GetUp() * 140 );
		d.SetModel( "models/Iziraider/jumper/gibs/backdoor.mdl" );
		d.SetAngles( GetAngles() - Angle( 60, 0, 0 ) );
		d.SetParent( this );
		d["JumperPart"] = true;
		d.Spawn();
		d.Activate();
		d.AddFlags( FL_DONTTOUCH );
		d.SetRenderMode( RENDERMODE_TRANSALPHA );
		d.SetSolid( SOLID_NONE );
		d.SetColor( Color( 255, 255, 255, 0 ) );
		d.DrawShadow( false );
		if ( CPPI && IsValid( p ) && d.CPPISetOwner != null ) d.CPPISetOwner( p! );

		constraint.Weld( d, this, 0, 0, 0, true );
		OpenedDoor = d;
	}

	public void SpawnSeats( Entity? p = null )
	{
		var e = new Entity?[10];
		Seats = new Entity?[10];
		for ( var i = 1; i <= 9; i++ )
		{
			e[i] = ents.Create( "prop_vehicle_prisoner_pod" );
			e[i]!.SetAngles( GetAngles() );
			if ( i == 1 )
			{
				e[i]!.SetPos( GetPos() + GetRight() * 40 + GetForward() * -60 + GetUp() * -30 );
			}
			else if ( i == 2 )
			{
				SetAngles( GetAngles() + Angle( 0, 180, 0 ) );
				e[i]!.SetPos( GetPos() + GetRight() * -40 + GetForward() * -60 + GetUp() * -30 );
			}
			else if ( i == 3 )
			{
				e[i]!.SetPos( GetPos() + GetRight() * 40 + GetForward() * -95 + GetUp() * -30 );
			}
			else if ( i == 4 )
			{
				SetAngles( GetAngles() + Angle( 0, 180, 0 ) );
				e[i]!.SetPos( GetPos() + GetRight() * -40 + GetForward() * -95 + GetUp() * -30 );
			}
			else if ( i == 5 )
			{
				e[i]!.SetPos( GetPos() + GetRight() * 40 + GetForward() * -132 + GetUp() * -30 );
			}
			else if ( i == 6 )
			{
				SetAngles( GetAngles() + Angle( 0, 180, 0 ) );
				e[i]!.SetPos( GetPos() + GetRight() * -40 + GetForward() * -132 + GetUp() * -30 );
			}
			else if ( i == 7 )
			{
				e[i]!.SetPos( GetPos() + GetRight() * 40 + GetForward() * -165 + GetUp() * -30 );
			}
			else if ( i == 8 )
			{
				SetAngles( GetAngles() + Angle( 0, 180, 0 ) );
				e[i]!.SetPos( GetPos() + GetRight() * -40 + GetForward() * -165 + GetUp() * -30 );
			}
			else if ( i == 9 )
			{
				e[i]!.SetAngles( GetAngles() + Angle( 0, -90, 0 ) );
				e[i]!.SetPos( GetPos() + GetRight() * 30 + GetUp() * -25 + GetForward() * 50 );
				e[i]!["FrontSeat"] = true;
				FrontSeat = e[i];
			}
			e[i]!.SetModel( "models/nova/airboat_seat.mdl" );
			e[i]!.SetRenderMode( RENDERMODE_TRANSALPHA );
			e[i]!.SetColor( Color( 255, 255, 255, 0 ) );
			e[i]!.Spawn();
			e[i]!.Activate();
			e[i]!.SetParent( this );
			e[i]!.AddFlags( FL_DONTTOUCH );
			e[i]!["IsJumperSeat"] = true;
			e[i]!["Jumper"] = this;
			e[i]!["CloakNoDraw"] = true;
			Seats[i] = e[i];
			if ( CPPI && IsValid( p ) && e[i]!.CPPISetOwner != null ) e[i]!.CPPISetOwner( p! );
		}
	}

	public void SpawnPilot( Vec3 pos )
	{
		if ( IsValid( Pilot ) )
		{
			var e = ents.Create( "prop_physics" );
			e.SetModel( Pilot!.GetModel() );
			e.SetPos( pos );
			var ang = GetAngles();
			if ( PilotAngle != null )
			{
				ang = GetAngles() + PilotAngle.Value;
			}
			e.SetAngles( ang );
			e.SetParent( this );
			e.Spawn();
			e.Activate();

			var anim = "sit_rollercoaster";
			if ( PilotAnim != null )
			{
				anim = PilotAnim;
			}
			e.SetSequence( e.LookupSequence( anim ) );

			PilotAvatar = e;
			SetNWEntity( "PilotAvatar", e );
		}
	}

	public void RemoveAll()
	{
		foreach ( var v in Buttons )
		{
			if ( IsValid( v ) )
			{
				v!.Remove();
			}
		}

		if ( IsValid( OpenedDoor ) )
		{
			OpenedDoor!.Remove();
		}

		if ( IsValid( Door ) )
		{
			Door!.Remove();
		}

		if ( IsValid( PilotAvatar ) )
		{
			PilotAvatar!.Remove();
		}

		if ( IsValid( BulkDoor ) )
		{
			BulkDoor!.Remove();
		}
	}
}
