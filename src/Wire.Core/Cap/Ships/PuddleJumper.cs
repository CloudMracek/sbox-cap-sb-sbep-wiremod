using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Shield;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ships;

/// <summary>
/// lua/entities/puddle_jumper/shared.lua and lua/entities/puddle_jumper/init.lua (Puddle Jumper V4, RononDex, aVoN, Iziraider): ENT.Type = "vehicle", ENT.Base = "base_anim". The server
/// files server/sv_toggles, sv_drones, sv_spawn, sv_control, sv_physics and sv_damage are the other partial files of this class (PuddleJumperSv*.cs).
/// GAPS: the seats (prop_vehicle_prisoner_pod), the model sequences and their durations, the cloak (cloaking), the drone (drone), the doors (prop_physics) and the
/// buttons (jumper_button) are the engine layer's entities: the shim keeps what the Lua sets on them. Resource Distribution does not exist (HasRD is false).
/// </summary>
public partial class PuddleJumper : Entity, IDroneParent
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// shared.lua
	// Use the Stargate addon to add LS, RD and Wire support to this entity
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	public bool HasRD = StarGate.HasResourceDistribution;
	public bool HasWire = true;

	public int RenderGroup = RENDERGROUP_OPAQUE;
	public override string? Type => "vehicle";
	public string PrintName = "Puddle Jumper";
	public string Author = "RononDex, Iziraider, Rafael De Jongh";
	public string Category = "Stargate Carter Addon Pack: Ships";
	// ENT.AutomaticFrameAdvance = true (Entity.AutomaticFrameAdvance)

	// list.Set("CAP.Entity", ENT.PrintName, ENT);  (Register)

	public bool InJumper( Entity p )
	{
		var (bound1, bound2) = GetCollisionBounds();
		var pos = WorldToLocal( p.GetPos() );
		if ( (pos.X > bound1.X + 20) && (pos.X < bound2.X - 100) && (pos.Y > bound1.Y + 70) && (pos.Y < bound2.Y - 70) && (pos.Z > bound1.Z) && (pos.Z < bound2.Z) )
		{
			return true;
		}
		return false;
	}

	// init.lua
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("ship")) then return end  (GAP: see Register)
	// AddCSLuaFile("cl_init.lua") AddCSLuaFile("shared.lua") include("shared.lua") include("server/sv_*.lua")  (partial class files)

	static readonly Vec3 COCKPIT_POS = Vector( 19.5255, 3.0715, -50.6359 ); // Center of Cockpit

	public bool CDSIgnore = true; // CDS Immunity
	public void gcbt_breakactions() { } // GCombat invulnarability!
	public bool hasdamagecase = true; // GCombat invulnarability!

	public PuddleJumperSounds Sounds = new()
	{
		Cloak = Sound( "jumper/puddlejumpercloak2.wav" ),
		Uncloak = Sound( "jumper/JumperUnCloak.mp3" ),
		Startup = Sound( "jumper/puddlestartup2.wav" ),
		EnginePodOpen = Sound( "jumper/Drivepods1.mp3" ),
		EnginePodClose = Sound( "jumper/Drivepods2.mp3" ),
		Explosion = Sound( "jumper/JumperExplosion.mp3" ),
		Door = Sound( "jumper/jumperreardoor.wav" ),
		Shutdown = Sound( "jumper/jumperpowerdown.wav" ),
		Drone = Sound( "weapons/drone_shot.mp3" ),
		BulkDoor = Sound( "jumper/jumpcentdoor.wav" ),
	};

	public Dictionary<string, string> Gibs = new()
	{
		["Gib1"] = "models/Iziraider/jumper/gibs/backdoor.mdl",
		["Gib2"] = "models/Iziraider/jumper/gibs/front.mdl",
		["Gib3"] = "models/Iziraider/jumper/gibs/internal.mdl",
		["Gib4"] = "models/Iziraider/jumper/gibs/wepleft.mdl",
		["Gib5"] = "models/Iziraider/jumper/gibs/wepright.mdl",
		["Gib6"] = "models/Iziraider/jumper/gibs/wingleft.mdl",
		["Gib7"] = "models/Iziraider/jumper/gibs/wingright.mdl",
	};

	// ---- the fields of the ENT table (self.X) ----
	public double Roll;
	public bool Engine; // Is the engine not damaged?
	public bool AllowActivation; // Can we get in?
	public bool CanDoCloak, CanCloak;
	public object? Cloaked; // Even though bools are false by default, i need to set it here for the SWep (Status stores the cloak entity in it, ToggleCloak a bool)
	public bool CanOpenPods, CanShoot, CanWepPods, CanShield, CanHaveLS;
	public List<string> PWeapons = new();
	public double EntHealth;
	public bool IsJumper;
	public string Vehicle = "";
	public Ang EHAngles;
	public double AutoAccel;
	public Entity?[] Buttons = new Entity?[5];
	public bool door, BulkHead;
	public bool Hover;
	public Entity?[] Seats = new Entity?[10];
	public Entity? FrontSeat, FrontPassenger;
	public Vec3 Target;
	public double DroneMaxSpeed, TrackTime;
	public Dictionary<Entity, bool> Drones = new();
	public int DroneCount, MaxDrones;
	// IDroneParent: what drone.lua reads of self.Parent (the Lua table fields)
	double IDroneParent.TrackTime => TrackTime;
	bool IDroneParent.Track => Track;
	Vec3 IDroneParent.Target => Target;
	Dictionary<Entity, bool> IDroneParent.Drones => Drones;
	int IDroneParent.DroneCount { get => DroneCount; set => DroneCount = value; }
	public int On;
	public JumperAccel Accel = new();
	public double grav_plate;
	public bool ImmuneOwner; // Cloak var
	public Entity? Pilot, Shields, Door, BulkDoor, OpenedDoor, PilotAvatar, Cloak, Rotorwash, Drone;
	public Entity? DroneProp1, DroneProp2, DroneProp3, DroneProp4, DroneProp5, DroneProp6;
	public bool Inflight, Done, Exited, Autopilot, FinalAlignment, Entered, LiftOff, Shielded, WaterDamage, CollisionDmg, FlashOn, HoverAlways, Track;
	public bool epodo, CantCloak, CloakPods, WepPods, AnimCloaked, DronePropsMade, FinalDrone, CanDoPods, RunningAnimation, PositionSet, EyeTrack;
	public Entity? AutoGate;
	public Vec3? AutoAlignPos, HoverPos, StartPos;
	public Ang? AutoAlignAng;
	public Ang? PilotAngle;
	public string? PilotAnim;
	public int WepPodSeq, BulkDoorSeq, doorseq, sequence;
	public double health;
	public double num, num2, num3;
	public Entity? Owner_;

	// server/sv_toggles.lua: ENT.NextUse / ENT.Flashlight are tables of the ENT: every jumper shares them (the entity table is a shallow copy)
	public static JumperNextUse NextUse = new();
	public static Entity?[] Flashlight = new Entity?[3];
	// server/sv_drones.lua
	public static Dictionary<int, bool> DronePropFired = new() { };
	// server/sv_control.lua
	public WireColor PlayerColor = new( 255, 255, 255, 255 );

	//############### Makes it spawn
	public static Entity? SpawnFunction( Entity pl, TraceRes tr )
	{
		if ( !tr.HitWorld ) return null;

		var PropLimit = GetConVar( "CAP_ships_max" ).GetInt();
		if ( pl.GetCount( "CAP_ships" ) + 1 > PropLimit )
		{
			pl.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_ships\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return null;
		}

		var e = (PuddleJumper)ents.Create( "puddle_jumper" );
		e.SetPos( tr.HitPos + Vector( 0, 0, 60 ) );
		e.SetAngles( Angle( 0, pl.GetAimVector().Angle().Y, 0 ) );
		e.Spawn();
		e.Activate();
		e.SetVar( "Owner", pl );
		// Spawn the doors
		e.SpawnBackDoor( null, pl );
		e.SpawnBulkHeadDoor( null, pl );
		e.SpawnToggleButton( pl );
		e.SpawnShieldGen( pl );
		//e:SpawnOpenedDoor();
		e.Owner = pl;

		pl.AddCount( "CAP_ships", e );
		pl.Give( "weapon_jumper_remote" );
		pl.SelectWeapon( "weapon_jumper_remote" );
		return e;
	}

	public void HangarSpawn( Entity pl )
	{
		SetVar( "Owner", pl );
		// Spawn the doors
		SpawnBackDoor( null, pl );
		SpawnBulkHeadDoor( null, pl );
		SpawnToggleButton( pl );
		SpawnShieldGen( pl );
		//e:SpawnOpenedDoor();
	}

	//################# Over filled Init function @ RononDex
	public override void Initialize()
	{
		//######### Jumper Vars
		Roll = 0;
		Engine = true; // Is the engine not damaged?
		AllowActivation = true; // Can we get in?
		CanDoCloak = true;
		CanCloak = true;
		Cloaked = false; // Even though bools are false by default, i need to set it here for the SWep
		CanOpenPods = true;
		CanShoot = true;
		CanWepPods = true;
		CanShield = true;
		CanHaveLS = true;
		PWeapons = new();
		EntHealth = 500;
		IsJumper = true;
		Vehicle = "PuddleJumper";

		EHAngles = Angle( 0, 0, 0 );
		AutoAccel = 0;
		Buttons = new Entity?[5];

		door = false;
		BulkHead = false;

		//############## Standard Crap
		SetModel( "models/Iziraider/jumper/jumper.mdl" ); // Hooray Izi's model
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		StartMotionController();
		SetUseType( SIMPLE_USE );
		SetRenderMode( RENDERMODE_TRANSALPHA );
		CreateWireInputs( "X", "Y", "Z", "Target [VECTOR]", "Cloak", "Shield", "Toggle Light", "AutoDestruct" );
		CreateWireOutputs( "Shield Strength", "Shield Enabled", "Health", "Driver [ENTITY]" );

		Hover = true;
		SpawnSeats();
		//############ Drone vars
		Target = Vector( 0, 0, 0 );
		DroneMaxSpeed = 6000;
		TrackTime = 1000000;
		Drones = new();
		DroneCount = 0;
		MaxDrones = 6;
		On = 1;

		Accel = new JumperAccel { FWD = 0, RIGHT = 0, UP = 0 };

		if ( HasRD )
		{
			if ( CanHaveLS )
			{
				grav_plate = 1;
			}
		}

		// Cloak var
		ImmuneOwner = true; // We can see the jumper when cloaked, no one else can

		var phys = GetPhysicsObject();

		if ( phys.IsValid() )
		{
			phys.Wake();
			phys.SetMass( 100000 );
		}
	}

	public override void OnRemove() //######### @ RononDex
	{
		if ( Inflight && IsValid( Pilot ) )
		{
			if ( !Done )
			{
				ExitJumper();
			}
		}

		if ( IsValid( Shields ) )
		{
			Shields!.Remove();
		}

		foreach ( var v in Seats )
		{
			if ( IsValid( v ) )
			{
				v!.Remove();
			}
		}
		RemoveAll();
	}

	public override bool Think() //######### Do a lot of stuff@ RononDex
	{
		//######### This stops the bug, of your health going below 0 and not blowing up
		if ( EntHealth <= 1 )
		{
			DoKill();
		}

		if ( !Inflight )
		{
			foreach ( var v in ents.GetAll() )
			{
				if ( v.IsPlayer() )
				{
					if ( Truthy( Cloaked ) )
					{
						if ( InJumper( v ) )
						{
							v.SetNoTarget( true );
						}
						else
						{
							v.SetNoTarget( false );
						}
					}
					else
					{
						v.SetNoTarget( false );
					}
				}
			}
		}
		//####### This sends necessary information to the client
		if ( IsValid( Pilot ) )
		{
			umsg.Start( "jumperData", Pilot );
			umsg.Entity( this );
			umsg.Short( DroneCount );
			umsg.Bool( epodo );
			umsg.Bool( CantCloak );
			umsg.Bool( Truthy( Cloaked ) );
			umsg.Bool( CanShield );
			umsg.Bool( CanShoot );
			umsg.Short( (int)EntHealth );
			umsg.Bool( Engine );
			umsg.Bool( Inflight );
			umsg.End();
		}

		if ( Truthy( Cloaked ) )
		{
			umsg.Start( "JumperCloakData", Owner );
			umsg.Entity( this );
			umsg.Bool( CloakPods );
			umsg.Bool( door );
			umsg.Bool( BulkHead );
			umsg.Bool( WepPods );
			umsg.Bool( AnimCloaked );
			umsg.End();
		}
		//####### Keep giving us air, coolant etc.
		if ( HasRD )
		{
			if ( CanHaveLS )
			{
				LSSupport();
			}
		}

		//######### Apply water pressure damage
		if ( WaterLevel() >= 1 )
		{
			GetPhysicsObject().SetMass( 100 ); //Sink slowly
			if ( Shields != null )
			{
				var sg = (ShipShieldGenerator)Shields;
				if ( !sg.Enabled() )
				{
					WaterDamage = true;
					if ( !RunningAnimation )
					{
						TakeDamage( 1 );
					}
					else
					{
						TakeDamage( 0.1 );
					}
					timer.Simple( 0.5, () =>
					{
						WaterDamage = false;
					} );
				}
				else
				{
					((ShipShield)sg.Shield!).DrawBubbleEffect( false, true );
					sg.Strength = sg.Strength - 5;
				}
			}
		}

		//######## This fixes a bug since the first Jumper V2.5 i made, when people couldn't hover
		if ( !Hover )
		{
			if ( Inflight )
			{
				Hover = true;
			}
		}

		if ( IsValid( FrontPassenger ) )
		{
			if ( FrontPassenger!.KeyDown( IN_RELOAD ) )
			{
				OpenDHD( FrontPassenger );
			}
		}

		//########## Mostly key presses
		if ( IsValid( Pilot ) && Inflight )
		{
			Pilot!.SetPos( GetPos() );
			Pilot.SetColor( Color( 255, 255, 255, 0 ) );
			if ( Exited && Autopilot )
			{
				AutoPilot( false );
			}

			if ( !DronePropsMade )
			{
				if ( WepPods )
				{
					if ( FinalDrone )
					{
						if ( DroneCount == 0 )
						{
							FinalDrone = false;
							for ( var i = 1; i <= 6; i++ )
							{
								DronePropFired[i] = false;
							}
							RemoveDrones(); // Make sure that there are no old models
							if ( !Truthy( Cloaked ) )
							{
								SpawnDroneProps();
							}
						}
					}
				}
				else if ( !WepPods && DroneCount == 0 )
				{
					for ( var i = 1; i <= 6; i++ )
					{
						if ( DronePropFired.GetValueOrDefault( i ) )
						{
							DronePropFired[i] = false;
						}
					}
				}
			}

			if ( Pilot.KeyDown( Vehicle, "TRACK" ) ) // TRACK!!!!!!
			{
				Track = true;
			}
			else
			{
				Track = false;
			}

			if ( Pilot.KeyDown( Vehicle, "AUTOPILOT" ) )
			{
				if ( NextUse.Autopilot < CurTime() )
				{
					if ( !Autopilot )
					{
						AutoPilot( true );
					}
					else
					{
						AutoPilot( false );
					}
					NextUse.Autopilot = CurTime() + 1;
				}
			}

			if ( Pilot.KeyDown( Vehicle, "LIGHT" ) )
			{
				ToggleLight();
			}

			if ( Pilot.KeyDown( Vehicle, "DHD" ) )
			{
				OpenDHD( Pilot ); // Open DHD for pilot
			}

			if ( !Autopilot )
			{
				if ( Pilot.KeyDown( Vehicle, "FIRE" ) )
				{
					if ( !Truthy( Cloaked ) )
					{
						FireDrone();
					}
					else
					{
						ToggleCloak();
					}
				}

				if ( epodo )
				{
					if ( CanWepPods )
					{
						if ( Pilot.KeyDown( Vehicle, "WEPPODS" ) )
						{
							RemoveDrones();
							ToggleWeaponPods();
						}
					}
				}

				if ( IsValid( this ) )
				{
					if ( Pilot.KeyDown( Vehicle, "BOOM" ) )
					{
						DoKill();
					}
				}

				if ( IsValid( Pilot ) )
				{
					if ( Pilot.KeyDown( Vehicle, "SPD" ) )
					{
						TogglePods();
					}

					if ( Pilot.KeyDown( Vehicle, "CLOAK" ) )
					{
						ToggleCloak();
					}

					if ( Pilot.KeyDown( Vehicle, "SHIELD" ) )
					{
						ToggleShield();
					}

					if ( Pilot.KeyDown( Vehicle, "HOVER" ) )
					{
						if ( NextUse.Hover < CurTime() )
						{
							if ( !HoverAlways )
							{
								HoverAlways = true;
								Pilot.PrintMessage( HUD_PRINTTALK, "Engine Standby: ON" );
							}
							else
							{
								HoverAlways = false;
								Pilot.PrintMessage( HUD_PRINTTALK, "Engine Standby: OFF" );
							}
							NextUse.Hover = CurTime() + 1;
						}
					}

					if ( !epodo )
					{
						if ( Pilot.KeyDown( Vehicle, "DOOR" ) )
						{
							ToggleDoor();
						}
					}

					if ( AllowActivation )
					{
						if ( Pilot.KeyDown( Vehicle, "EXIT" ) )
						{
							ExitJumper();
						}
					}
				}
			}
		}

		if ( IsValid( Shields ) )
		{
			var sg = (ShipShieldGenerator)Shields!;
			if ( sg.Depleted == true )
			{
				SetWire( "Shield Enabled", -1 );
				SetWire( "Shield Strength", sg.Strength );
			}
			else
			{
				SetWire( "Shield Enabled", sg.Enabled() );
				SetWire( "Shield Strength", sg.Strength );
			}
		}
		else
		{
			SetWire( "Shield Enabled", 0 );
			SetWire( "Shield Strength", 0 );
		}
		SetWire( "Health", EntHealth );

		if ( Inflight || NextUse.Door > CurTime() || NextUse.BulkHead > CurTime() )
		{
			NextThink( CurTime() );
			return true;
		}
		return false;
	}

	public override void Use( Entity? ply ) //######### What happens when you press E?@ RononDex
	{
		var pos = WorldToLocal( ply!.GetPos() ) - COCKPIT_POS;
		if ( (pos.X > -20 && pos.X < 100) && (pos.Y > -90 && pos.Y < 90) && (pos.Z > -2 && pos.Z < 80) )
		{
			if ( !Inflight )
			{
				if ( ply.KeyDown( Vehicle, "CLOAK" ) && IsValid( FrontSeat ) )
				{
					ply.EnterVehicle( FrontSeat! );
				}
				else
				{
					EnterJumper( ply );
				}
			}
		}
	}

	public void ShowOutput() //####### Dummy function for drones @RononDex
	{
	}

	public void OpenDHD( Entity? p ) //######### @ aVoN
	{
		if ( !IsValid( p ) ) return;
		var e = FindGate( 5000 );
		if ( !IsValid( e ) ) return;
		if ( hook.Call( "StarGate.Player.CanDialGate", p, e ) is false ) return; // GAMEMODE dropped (the shim's hook.Call has no gamemode argument)
		net.Start( "StarGate.VGUI.Menu" );
		net.WriteEntity( e );
		net.WriteInt( 1, 8 );
		net.Send( p );
	}

	public Entity? FindGate( double dist ) //######### @ aVoN
	{
		Entity? gate = null;
		var pos = GetPos();
		foreach ( var v in ents.FindByClass( "stargate_*" ) )
		{
			if ( !v.IsStargate || (v is StargateBase vsg && vsg.IsSupergate) ) continue;
			var sg_dist = (pos - v.GetPos()).Length;
			if ( dist >= sg_dist )
			{
				dist = sg_dist;
				gate = v;
			}
		}
		return gate;
	}

	public bool Enabled()
	{
		return Cloak != null && Cloak.IsValid();
	}

	//############## Add wire inputs
	public override void TriggerInput( string k, object? v ) //######### @ RononDex
	{
		if ( !EyeTrack && k == "X" )
		{
			PositionSet = true;
			Target = Target with { X = Convert.ToDouble( v ) };
		}
		else if ( !EyeTrack && k == "Y" )
		{
			PositionSet = true;
			Target = Target with { Y = Convert.ToDouble( v ) };
		}
		else if ( !EyeTrack && k == "Z" )
		{
			PositionSet = true;
			Target = Target with { Z = Convert.ToDouble( v ) };
		}
		else if ( !EyeTrack && k == "Target" )
		{
			PositionSet = true;
			Target = (Vec3)v!;
		}

		if ( k == "Cloak" )
		{
			if ( Num( v ) >= 1 )
			{
				ToggleCloak();
			}
		}
		if ( k == "Toggle Light" )
		{
			if ( Num( v ) >= 1 )
			{
				ToggleLight();
			}
		}

		if ( k == "AutoDestruct" )
		{
			if ( Num( v ) >= 1 )
			{
				DoKill();
			}
		}

		if ( k == "Shield" )
		{
			if ( Num( v ) >= 1 )
			{
				ToggleShield();
			}
		}
	}

	// `(v or 0)`
	static double Num( object? v ) => v == null || v is false ? 0 : v is bool ? 1 : Convert.ToDouble( v );

	//####### Give us air @RononDex
	public void LSSupport()
	{
		var ent_pos = GetPos();

		if ( IsValid( this ) )
		{
			foreach ( var p in player.GetAll() ) // Find all players
			{
				var pos = (p.GetPos() - ent_pos).Length; // Where they are in relation to the jumper
				if ( pos < 400 && p["suit"] is Dictionary<string, object?> suit ) // If they're close enough
				{
					if ( !StarGate.RDThree() )
					{
						if ( Num( suit["air"] ) < 100 ) { suit["air"] = 100.0; } // They get air
						if ( Num( suit["energy"] ) < 100 ) { suit["energy"] = 100.0; } // and energy
						if ( Num( suit["coolant"] ) < 100 ) { suit["coolant"] = 100.0; } // and coolant
					}
					else
					{
						// We need double the amount of LS3(No idea why)
						if ( Num( suit["air"] ) < 200 ) { suit["air"] = 200.0; } // They get air
						if ( Num( suit["energy"] ) < 200 ) { suit["energy"] = 200.0; } // and energy
						if ( Num( suit["coolant"] ) < 200 ) { suit["coolant"] = 200.0; } // and coolant
					}
				}
			}
		}
	}

	//####### Avoids the annoying bug that i've had since the start. When a player suicides the jumper now blows up @RononDex
	static object? JumperPlayerDeath( object?[] a )
	{
		var p = (Entity)a[0]!;
		var Jumper = p.GetNetworkedEntity( "jumper" ) as PuddleJumper;
		if ( IsValid( Jumper ) && Jumper!.Inflight )
		{
			if ( Jumper.Pilot == p )
			{
				Jumper.ExitJumper();
				if ( !Jumper.Done )
				{
					Jumper.DoKill();
				}
			}
		}
		return null;
	}

	static object? PuddleJumperSeatExit( object?[] a )
	{
		var p = a[0] as Entity;
		var v = a[1] as Entity;
		if ( IsValid( p ) && IsValid( v ) )
		{
			if ( v!["IsJumperSeat"] is true )
			{
				var Jumper = (PuddleJumper)v["Jumper"]!;
				v.SetThirdPersonMode( false );
				p!.SetNetworkedBool( "JumperPassenger", false );
				p.SetNetworkedEntity( "JumperSeat", null );
				p.SetPos( Jumper.GetPos() + Jumper.GetUp() * -30 + Jumper.GetForward() * -100 );
				if ( v["FrontSeat"] is true )
				{
					((PuddleJumper)v.GetParent()!).FrontPassenger = null;
				}
			}
		}
		return null;
	}

	static object? PuddleJumperSeatEnter( object?[] a )
	{
		var p = a[0] as Entity;
		var v = a[1] as Entity;
		if ( IsValid( v ) )
		{
			if ( IsValid( p ) )
			{
				if ( v!["IsJumperSeat"] is true )
				{
					p!.SetNetworkedEntity( "JumperSeat", v );
					p.SetNetworkedEntity( "JumperPassenger", v.GetParent() );
					p.SetNetworkedBool( "JumperPassenger", true );
					if ( v["FrontSeat"] is true )
					{
						((PuddleJumper)v.GetParent()!).FrontPassenger = p;
					}
				}
			}
		}
		return null;
	}

	public override void PreEntityCopy()
	{
		var dupeInfo = new PuddleJumperDupeInfo();

		if ( IsValid( Door ) )
		{
			dupeInfo.Door = Door!.EntIndex();
		}

		if ( IsValid( BulkDoor ) )
		{
			dupeInfo.BulkDoor = BulkDoor!.EntIndex();
		}

		if ( IsValid( OpenedDoor ) )
		{
			dupeInfo.OpenerDoor = OpenedDoor!.EntIndex();
		}

		duplicator.StoreEntityModifier( this, "JumperDupeInfo", dupeInfo );
		StarGate.WireRD.PreEntityCopy( this );
	}

	public void PostEntityPaste( Entity ply, Entity Ent, Dictionary<int, Entity> CreatedEntities )
	{
		var dupeInfo = (PuddleJumperDupeInfo)Ent.EntityMods["JumperDupeInfo"]!;

		if ( dupeInfo.Door != null )
		{
			SpawnBackDoor( CreatedEntities.GetValueOrDefault( dupeInfo.Door.Value ) );
		}

		if ( dupeInfo.BulkDoor != null )
		{
			SpawnBulkHeadDoor( CreatedEntities.GetValueOrDefault( dupeInfo.BulkDoor.Value ) );
		}

		if ( dupeInfo.OpenerDoor != null && IsValid( CreatedEntities.GetValueOrDefault( dupeInfo.OpenerDoor.Value ) ) )
		{
			timer.Simple( 0.1, () => { if ( IsValid( CreatedEntities.GetValueOrDefault( dupeInfo.OpenerDoor.Value ) ) ) CreatedEntities[dupeInfo.OpenerDoor.Value].Remove(); } ); // fix
		}

		SpawnToggleButton( ply );
		SpawnShieldGen( ply );

		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }

		if ( IsValid( ply ) )
		{
			var PropLimit = GetConVar( "CAP_ships_max" ).GetInt();
			if ( ply.GetCount( "CAP_ships" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_ships\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Remove();
				return;
			}
			ply.AddCount( "CAP_ships", Ent );
		}

		Owner = ply;
		SetVar( "Owner", ply );
		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	/// <summary>The file level part of init.lua: the hooks and the registration (run once per world).</summary>
	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "puddle_jumper", () => new PuddleJumper(), PuddleJumper.SpawnFunction );
		list.Set( "CAP.Entity", new PuddleJumper().PrintName, "puddle_jumper" );

		hook.Add( "PlayerDeath", "JumperPlayerDeath", JumperPlayerDeath );
		hook.Add( "PlayerSilentDeath", "JumperPlayerDeath", JumperPlayerDeath );
		hook.Add( "PlayerLeaveVehicle", "PuddleJumperSeatExit", PuddleJumperSeatExit );
		hook.Add( "PlayerEnteredVehicle", "PuddleJumperSeatEnter", PuddleJumperSeatEnter );

		// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "puddle_jumper", StarGate.CAP_GmodDuplicator, "Data" ) end  (the duplicator is the engine layer's)
	}
}

/// <summary>ENT.Sounds of the Puddle Jumper (init.lua).</summary>
public sealed class PuddleJumperSounds
{
	public string Cloak = "", Uncloak = "", Startup = "", EnginePodOpen = "", EnginePodClose = "", Explosion = "", Door = "", Shutdown = "", Drone = "", BulkDoor = "";
}

/// <summary>self.Accel of the jumper.</summary>
public sealed class JumperAccel
{
	public double FWD, RIGHT, UP;
}

/// <summary>ENT.NextUse of sv_toggles.lua (and NextUse.DroneFire of sv_drones.lua).</summary>
public sealed class JumperNextUse
{
	public double Shields = CurTime(), WepPods = CurTime(), BulkHead = CurTime(), Light = CurTime(), Door = CurTime(), EnginePods = CurTime(), Autopilot = CurTime(), Hover = CurTime();
	public double DroneFire = CurTime();
}

/// <summary>dupeInfo of PreEntityCopy / PostEntityPaste (the "JumperDupeInfo" entity modifier). OpenerDoor is the spelling of the Lua.</summary>
public sealed class PuddleJumperDupeInfo
{
	public int? Door, BulkDoor, OpenerDoor;
}
