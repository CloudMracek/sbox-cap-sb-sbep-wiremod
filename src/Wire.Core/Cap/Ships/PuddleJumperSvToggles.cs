using System;
using System.Collections.Generic;
using Wire.Cap.Shield;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ships;

/// <summary>lua/entities/puddle_jumper/server/sv_toggles.lua. ENT.NextUse and ENT.Flashlight are the static tables of the main file. GAPS: Entity:SequenceDuration is the model's, env_rotorwash_emitter and env_projectedtexture are the engine layer's entities.</summary>
public partial class PuddleJumper
{
	//########## Toggle the shield @RononDex
	public override void ToggleShield()
	{
		if ( IsValid( this ) )
		{
			if ( CanShield )
			{
				if ( NextUse.Shields < CurTime() )
				{
					if ( IsValid( Shields ) )
					{
						var sg = (ShipShieldGenerator)Shields!;
						if ( !Shielded )
						{
							if ( !sg.Enabled() )
							{
								sg.Status( true );
								Shielded = true;
								CanCloak = false;
							}
						}
						else
						{
							if ( sg.Enabled() )
							{
								sg.Status( false );
								Shielded = false;
								CanCloak = true;
							}
						}
					}
					NextUse.Shields = CurTime() + 1;
				}
			}
		}
	}

	//########## Toggle the drone weapon pods @RononDex
	public void ToggleWeaponPods()
	{
		if ( epodo )
		{
			if ( NextUse.WepPods < CurTime() )
			{
				if ( CanWepPods )
				{
					if ( !WepPods )
					{
						WepPodSeq = LookupSequence( "wepo" );
						WepPods = true;
						RemoveDrones(); // Remove any invalid models
						timer.Simple( 0.5, () =>
						{
							if ( WepPods )
							{
								if ( !DronePropsMade )
								{
									if ( !Truthy( Cloaked ) )
									{
										SpawnDroneProps();
									}
								}
							}
						} );
					}
					else
					{
						WepPodSeq = LookupSequence( "wepc" );
						WepPods = false;
						RemoveDrones();
					}
					NextUse.WepPods = CurTime() + SequenceDuration( WepPodSeq );
					ResetSequence( WepPodSeq );
					SetPlaybackRate( 1 );
				}
			}
		}
	}

	//########## Toggle the bulk head doors @RononDex
	public void ToggleBulkHead()
	{
		if ( epodo )
		{
			TogglePods();
		}

		if ( NextUse.BulkHead < CurTime() )
		{
			if ( !BulkHead )
			{
				if ( door )
				{
					BulkDoorSeq = LookupSequence( "dobulko" );
				}
				else
				{
					BulkDoorSeq = LookupSequence( "dcbulko" );
				}
				BulkHead = true;
				if ( !Inflight )
				{
					BulkDoor!.SetSolid( SOLID_NONE );
				}
			}
			else
			{
				if ( door )
				{
					BulkDoorSeq = LookupSequence( "dobulkc" );
				}
				else
				{
					BulkDoorSeq = LookupSequence( "dcbulkc" );
				}
				BulkHead = false;
				if ( !Inflight )
				{
					BulkDoor!.SetSolid( SOLID_VPHYSICS );
				}
			}
			EmitSound( Sounds.BulkDoor, 100, 100 );
			ResetSequence( BulkDoorSeq );
			SetPlaybackRate( 0.80 );
			NextUse.BulkHead = CurTime() + SequenceDuration( BulkDoorSeq );
		}
	}

	//######### Toggle the rotorwash effect @RononDex
	public void ToggleRotorwash( bool b )
	{
		if ( b )
		{
			var e = ents.Create( "env_rotorwash_emitter" );
			e.SetPos( GetPos() );
			e.Spawn();
			e.Activate();
			e.SetParent( this );
			Rotorwash = e;
		}
		else
		{
			if ( IsValid( Rotorwash ) )
			{
				Rotorwash!.Remove();
			}
		}
	}

	// ENT.Flashlight = {} ENT.Flashlight[1] = NULL ENT.Flashlight[2] = NULL  (the static Flashlight of the main file)
	//######### Torches for dark places @RononDex
	public void ToggleLight()
	{
		var PosTable = new[]
		{
			GetPos() + GetForward() * 150 + GetRight() * -65 + GetUp() * -25,
			GetPos() + GetForward() * 150 + GetRight() * 65 + GetUp() * -25,
		};

		if ( NextUse.Light < CurTime() )
		{
			for ( var i = 1; i <= 2; i++ )
			{
				if ( !FlashOn )
				{
					var e = ents.Create( "env_projectedtexture" );
					e.SetParent( this );
					e.SetPos( PosTable[i - 1] );
					e.SetAngles( GetAngles() );
					e.SetKeyValue( "enableshadows", 1 );
					e.SetKeyValue( "farz", 2048 );
					e.SetKeyValue( "nearz", 8 );
					e.SetKeyValue( "lightfov", 70 );
					e.SetKeyValue( "lightcolor", "255 255 255 255" );
					e.Input( "SpotlightTexture", null, null, "effects/flashlight001" );
					e.Spawn();
					Flashlight[i] = e;
					if ( i == 2 )
					{
						FlashOn = true;
					}
				}
				else
				{
					if ( IsValid( Flashlight[i] ) )
					{
						SafeRemoveEntity( Flashlight[i] );
						if ( i == 2 )
						{
							FlashOn = false;
							//return;
						}
					}
				}
			}
			NextUse.Light = CurTime() + 1;
		}
	}

	public void ToggleDoor() //############# Toggle Door @ RononDex
	{
		if ( epodo )
		{
			TogglePods();
		}

		if ( NextUse.Door < CurTime() )
		{
			if ( !door )
			{
				if ( BulkHead )
				{
					doorseq = LookupSequence( "bodooro" );
				}
				else
				{
					doorseq = LookupSequence( "bcdooro" );
				}
				door = true;
				if ( !Inflight )
				{
					if ( IsValid( Door ) )
					{
						Door!.SetSolid( SOLID_NONE );
					}
					if ( HoverAlways && IsValid( OpenedDoor ) )
					{
						OpenedDoor!.SetSolid( SOLID_VPHYSICS );
					}
				}
			}
			else
			{
				if ( BulkHead )
				{
					doorseq = LookupSequence( "bodoorc" );
				}
				else
				{
					doorseq = LookupSequence( "bcdoorc" );
				}
				door = false;
				if ( !Inflight )
				{
					if ( HoverAlways && IsValid( OpenedDoor ) )
					{
						OpenedDoor!.SetSolid( SOLID_NONE );
					}
					if ( IsValid( Door ) )
					{
						Door!.SetSolid( SOLID_VPHYSICS );
					}
				}
			}
			NextUse.Door = CurTime() + SequenceDuration( doorseq );
		}
		ResetSequence( doorseq );
		SetPlaybackRate( 0.675 );
		EmitSound( Sounds.Door, 100, 100 );
	}

	public void ToggleCloak() //############# Toggle Cloak @ RononDex
	{
		if ( CanCloak )
		{
			if ( CanDoCloak )
			{
				if ( Truthy( Cloaked ) )
				{
					Status( false );

					if ( Inflight )
					{
						ToggleRotorwash( true );
					}
					if ( WepPods )
					{
						if ( !DronePropsMade )
						{
							SpawnDroneProps();
						}
					}
					AnimCloaked = false;
					CanDoCloak = false;
					CanShield = true;

					if ( IsValid( Pilot ) )
					{
						Pilot!.SetNoTarget( false );
						SpawnPilot( GetPos() + GetForward() * 47.5 + GetUp() * -17.5 + GetRight() * 32.5 );
					}

					timer.Simple( 1.75, () =>
					{
						CanDoCloak = true;
						Cloaked = false;
						ToggleButtonColor();
						SetNetworkedBool( "Cloaked", false );
					} );
				}
				else
				{
					Status( true );

					if ( IsValid( Pilot ) )
					{
						Pilot!.SetNoTarget( true );
						if ( IsValid( PilotAvatar ) )
						{
							PilotAvatar!.Remove();
						}
					}
					Cloaked = true;
					ToggleButtonColor();
					if ( WepPods )
					{
						if ( DronePropsMade )
						{
							RemoveDrones();
						}
					}
					if ( Inflight )
					{
						ToggleRotorwash( false );
					}
					AnimCloaked = true;
					CanShield = false;
					SetNetworkedBool( "Cloaked", true );
					CanDoCloak = false;
					timer.Simple( 2, () => { CanDoCloak = true; } );
				}
			}
		}
	}

	public void TogglePods() //############# Toggle Engine Pods @ RononDex
	{
		if ( door )
		{
			ToggleDoor();
		}

		if ( BulkHead )
		{
			ToggleBulkHead();
		}

		if ( CanOpenPods )
		{
			if ( NextUse.EnginePods < CurTime() )
			{
				if ( !epodo )
				{
					sequence = LookupSequence( "epodo" ); // Open the drive pods
					epodo = true;
					EmitSound( Sounds.EnginePodOpen, 100, 100 );
					CanDoPods = false;
					CloakPods = true;
				}
				else
				{
					CanDoPods = false;
					sequence = LookupSequence( "epodc" );
					EmitSound( Sounds.EnginePodClose, 100, 100 );
					Roll = 0;
					if ( WepPods )
					{
						ToggleWeaponPods();
					}
					RemoveDrones();
					CloakPods = false;
					timer.Simple( 1, () =>
					{
						epodo = false;
					} );
				}
				ResetSequence( sequence );
				SetPlaybackRate( 0.9 );
				NextUse.EnginePods = CurTime() + SequenceDuration( sequence );
			}
		}
	}

	public void ToggleButtonColor()
	{
		if ( Inflight ) return;
		foreach ( var v in Buttons )
		{
			if ( IsValid( v ) )
			{
				v!.Remove();
			}
		}
		SpawnToggleButton( Owner );
	}
}
