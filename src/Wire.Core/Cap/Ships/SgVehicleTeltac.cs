using System;
using System.Collections.Generic;
using Wire.Cap.Rings;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ships;

/// <summary>
/// lua/entities/sg_vehicle_teltac.lua (Tel'Tak, RononDex / Madman07 / James / Rafael De Jongh): the SERVER block. ENT.Type = "vehicle", ENT.Base = "sg_vehicle_base".
/// GAPS: SetNetworkedInt takes an int in the shim (the fractional damage is truncated); the duplicator is the engine layer's; RenderGroup is not modelled;
/// the Hyperspace X / Y / Z of an unset axis is nil in the Lua (Vector(nil,..) errors), here 0.
/// </summary>
public class SgVehicleTeltac : SgVehicleBase
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// ENT.RenderGroup = RENDERGROUP_BOTH   (GAP: RenderGroup is not modelled)
	public const string PrintName_ = "TelTak";
	// ENT.Author = "RononDex, Madman07, James, Rafael De Jongh"
	public bool AutomaticFrameAdvance = true; // ENT.AutomaticFrameAdvance = true

	public bool IsSGVehicleCustomView = true; // ENT.IsSGVehicleCustomView = true
	public double EntHealth = 20000; // ENT.EntHealth = 20000;

	//########Header########--
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("ship")) then return end   (GAP: the module is always there)
	// AddCSLuaFile()

	public static readonly string ModelPath = "models/James/teltac/teltac.mdl"; // Model(path): the path (precaching is the engine layer's)

	public static class SoundsT
	{
		public static readonly string Cloak = Sound( "jumper/puddlejumpercloak2.wav" );
		public static readonly string Uncloak = Sound( "jumper/JumperUnCloak.mp3" );
		public static readonly string Open = Sound( "teltak/teltak_outterdoor_open.wav" );
		public static readonly string Close = Sound( "teltak/teltak_outterdoor_close.wav" );
		public static readonly string OpenC = Sound( "teltak/teltak_centerdoor_open.wav" );
		public static readonly string CloseC = Sound( "teltak/teltak_centerdoor_close.wav" );
	}

	public bool Gibs = true; // ENT.Gibs = true;
	public static readonly Dictionary<string, string> GibTable = new() // ENT.GibTable
	{
		["Chair"] = "models/James/teltac/gib_chair.mdl",
		["Engine"] = "models/James/teltac/gib_engine.mdl",
		["Panel1"] = "models/James/teltac/gib_panel1.mdl",
		["Panel2"] = "models/James/teltac/gib_panel2.mdl",
		["Wing1"] = "models/James/teltac/gib_wing1.mdl",
		["Wing2"] = "models/James/teltac/gib_wing2.mdl",
	};

	static readonly Vec3 COCKPIT_POS = Vector( 365.02545166016, 1.2539007663727, 74.670593261719 );
	static readonly Vec3 DOOR_POS = Vector( 158.8932, 5.9064, 47.4537 );
	static readonly Vec3 DOORE_POS = Vector( -162.5597, 5.3606, 47.9206 );

	public double BlastMaxVel, BlastCount, MaxBlasts, BlastsFired, RollSpeed;
	public Dictionary<object, object?> Blasts = new();
	public double TeltakHealth, HyperspaceDist, MaxCharge, LastUse;
	public bool CanCloak, CanDoCloak, ImmuneOwner, RingBusy, Open, CanJump, CanFire, CooledDown, WeaponAllowed, Charging;
	public bool Cloaked, DestSet, HyperVector;
	public Vec3 HyperspaceVector;
	public string? BeamTimer, PreviousPilot;
	public Entity? Cloak, RingPanel, Door, Door2, Door3;
	public RingBaseAncient? InRing, OutRing;

	public SgVehicleTeltac()
	{
		Model = ModelPath; // ENT.Model
	}

	public static Entity? SpawnFunction( Entity pl, TraceRes tr ) //######## Pretty useless unless we can spawn it @RononDex
	{
		if ( !tr.HitWorld ) return null;

		var PropLimit = GetConVar( "CAP_ships_max" ).GetInt();
		if ( pl.GetCount( "CAP_ships" ) + 1 > PropLimit )
		{
			pl.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_ships\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return null;
		}

		var e = (SgVehicleTeltac)ents.Create( "sg_vehicle_teltac" );
		e.SetPos( tr.HitPos + Vector( 0, 0, 180 ) );
		e.Spawn();
		e.Activate();
		e.SetVar( "Owner", pl );
		e.SpawnRings( pl );
		e.SpawnRingPanel( pl );
		e.SpawnDoor( pl );
		e.SpawnButtons( pl );
		//e:ToggleDoors("out")
		e.SetWire( "Health", e.GetNetworkedInt( "health" ) );
		pl.Give( "weapon_ringcaller" );
		pl.AddCount( "CAP_ships", e );
		e.Owner = pl;
		return e;
	}

	public override void Initialize() //######## What happens when it first spawns(Set Model, Physics etc.) @RononDex
	{
		base.Initialize();

		Vehicle = "Teltak";
		BlastMaxVel = 10000000;
		Blasts = new();
		BlastCount = 0;
		MaxBlasts = (4);
		BlastsFired = 0;
		SetNetworkedInt( "health", (int)EntHealth );
		ExitPos = GetPos() + Vector( 0, 0, 120 );
		ShouldRotorwash = true;

		CreateWireInputs( "Hyperspace [VECTOR]", "Hyperspace X", "Hyperspace Y", "Hyperspace Z", "Cloak" );

		CanUse = false;

		//######### Flight Vars
		Accel = new SgVehicleAccel();
		Accel.FWD = 0;
		Accel.RIGHT = 0;
		Accel.UP = 0;
		ForwardSpeed = 1000;
		BackwardSpeed = -1000;
		UpSpeed = 750;
		MaxSpeed = 1750;
		RightSpeed = 750;
		Accel.SpeedForward = 20;
		Accel.SpeedRight = 10;
		Accel.SpeedUp = 10;
		RollSpeed = 0;
		num = 0;
		num2 = 0;
		num3 = 0;
		Roll = 0;
		Hover = true;
		GoesRight = true;
		GoesUp = true;
		CanDoAnim = true;

		CanCloak = true;
		CanDoCloak = true;
		ImmuneOwner = true;

		RingBusy = false;

		HoverPos = GetPos();
		HoverAlways = true; // let me hover always :)
		CreateWireOutputs( "Health" );

		var phys = GetPhysicsObject();
		if ( phys.IsValid() )
		{
			phys.Wake();
			phys.SetMass( 20000 );
		}

		Open = false;

		HyperspaceDist = 0;
		MaxCharge = StarGateCfg.Get( "teltak", "jump_distance", 15000.0 ); //Max Jump Distance
		CanJump = true;
		CanFire = true;
		CooledDown = true; //Beam Cooldown
		TeltakHealth = GetNetworkedInt( "health" );
		WeaponAllowed = StarGateCfg.Get( "teltak", "allow_beam_weapon", true );
	}

	public override void Bang( Entity? p = null )
	{
		base.Bang();

		var velocity = GetVelocity();
		foreach ( var v in GibTable.Values )
		{
			var k = ents.Create( "prop_physics" );
			k.SetPos( GetPos() );
			k.SetAngles( GetAngles() );
			k.SetModel( v );
			k.PhysicsInit( SOLID_VPHYSICS );
			k.SetMoveType( MOVETYPE_VPHYSICS );
			k.SetSolid( SOLID_VPHYSICS );
			k.Activate();
			k.Spawn();
			k.Ignite( 10, 10 );
			k.GetPhysicsObject().SetVelocity( velocity * 1000 + VectorRand() * 40000 );
			k.GetPhysicsObject().ApplyForceCenter( velocity * 1000 + VectorRand() * 40000 );
			k.Fire( "Kill", "", 10 );
		}
	}

	public override void OnTakeDamage( Wire.Gmod.DamageInfo dmg ) //########## Gliders aren't invincible are they? @RononDex
	{
		double health = GetNetworkedInt( "health" );
		SetNetworkedInt( "health", (int)(health - dmg.GetDamage()) ); // Sets heath(Takes away damage from health)
		SetWire( "Health", health - dmg.GetDamage() );

		if ( health - dmg.GetDamage() <= 1500 )
		{
			CanFire = false;
		}

		if ( health - dmg.GetDamage() <= 1000 )
		{
			CanCloak = false;
		}

		if ( health - dmg.GetDamage() <= 500 )
		{
			CanJump = false;
		}

		if ( (health - dmg.GetDamage()) <= 0 )
		{
			Bang(); // Go boom
		}

		TeltakHealth = health;
	}

	public override void OnRemove()
	{
		if ( IsValid( RingPanel ) ) { RingPanel!.Remove(); }
		if ( IsValid( InRing ) ) { InRing!.Remove(); }
		if ( IsValid( OutRing ) )
		{
			if ( OutRing!.Laser )
			{
				OutRing.StopLaser();
			}
			OutRing.Remove();
		}
		if ( IsValid( Door ) ) { Door!.Remove(); }
		if ( IsValid( Door2 ) ) { Door2!.Remove(); }
		if ( IsValid( Door3 ) ) { Door3!.Remove(); }
		base.OnRemove();
	}

	public override bool Think()
	{
		base.Think();

		if ( HasRD )
		{
			LSSupport();
		}

		if ( IsValid( InRing != null ? OutRing : InRing ) ) // IsValid(self.InRing and self.OutRing)
		{
			if ( Inflight && !LandingMode )
			{
				InRing!.Busy = true;
				OutRing!.Busy = true;
				RingBusy = true;
			}
			else if ( ((LandingMode && Inflight) || !Inflight) && RingBusy )
			{
				InRing!.Busy = false;
				OutRing!.Busy = false;
				RingBusy = false;
			}
		}

		if ( Inflight && LandingMode )
		{
			Accel.FWD = 0;
			Accel.RIGHT = 0;
		}

		if ( Inflight )
		{
			if ( IsValid( Pilot ) )
			{
				if ( Pilot!.KeyDown( Vehicle, "CLOAK" ) )
				{
					ToggleCloak();
				}
				else if ( Pilot.KeyDown( Vehicle, "DOOR" ) )
				{
					ToggleDoors( "out" );
				}

				if ( CanJump )
				{
					if ( Pilot.KeyDown( Vehicle, "HYPERSPACE" ) && !OutRing!.Laser )
					{
						if ( HyperspaceDist < MaxCharge )
						{
							HyperspaceDist = HyperspaceDist + (250 + math.Round( TeltakHealth / EntHealth * 100 ));
						}
						Charging = true;
					}
					else
					{
						Charging = false;
						if ( HyperspaceDist < (MaxCharge / 4) )
						{
							HyperspaceDist = 0;
						}
					}
				}

				Pilot.SetNetworkedBool( "Charging", Charging );

				if ( !Charging && HyperspaceDist > (MaxCharge / 4) )
				{
					HyperSpace();
					HyperspaceDist = 0;

				}
				Pilot.SetNWInt( "Charge", (int)HyperspaceDist );

				if ( !LandingMode && OutRing!.Laser )
				{
					OutRing.StopLaser();
				}

				if ( WeaponAllowed )
				{
					if ( Pilot.KeyDown( Vehicle, "FIRE" ) )
					{
						if ( !Cloaked && CanFire && CooledDown && LandingMode )
						{
							if ( !OutRing!.Laser )
							{
								OutRing.StartLaser();
								OutRing.Busy = true;
								timer.Simple( 30, () =>
								{
									if ( IsValid( this ) )
									{
										CooledDown = false;
										if ( IsValid( OutRing ) )
										{
											OutRing!.Busy = false;
											OutRing.StopLaser();
										}
										if ( IsValid( Pilot ) )
										{
											BeamTimer = "BeamCooldown" + Pilot!.SteamID();
										}
										else
										{
											BeamTimer = "BeamCooldown" + EntIndex();
										}
										timer.Create( BeamTimer, 60, 1, () =>
										{
											if ( IsValid( this ) )
											{
												CooledDown = true;
											}
										} );
									}
								} );
							}
						}
					}

					if ( !CooledDown )
					{
						Pilot.SetNWInt( "BeamCooldown", (int)(timer.TimeLeft( BeamTimer! ) ?? 0) );
					}
				}
			}

		}

		return false;
	}

	public override void Enter( Entity p )
	{
		base.Enter( p );
		Pilot!.SetNWInt( "MaxCharge", (int)MaxCharge );
	}

	public override void Exit( bool kill = false )
	{
		ExitPos = GetPos() + Vector( 0, 0, 120 );
		CanUse = false;
		Pilot!.SetNWInt( "BeamCooldown", 0 );
		HyperspaceDist = 0;
		Charging = false;
		PreviousPilot = Pilot.SteamID();
		//self:IntertialDampning(false);
		base.Exit( kill );
	}

	public static Dictionary<int, Entity> Buttons = new(); // ENT.Buttons = {}: the table of the class, shared by every Tel'Tak
	public void SpawnButtons( Entity? p )
	{
		var e = new TeltakButton[6];
		for ( var i = 1; i <= 5; i++ )
		{
			e[i] = (TeltakButton)ents.Create( "teltak_button" );
			e[i].Spawn();
			e[i].Activate();
			//constraint.Weld(e[i],self,0,0,0,true);
			e[i].SetParent( this );
			e[i].SetRenderMode( RENDERMODE_TRANSALPHA );
			e[i].Parent_ = this;
			e[i].TelTakPart = true;
			Buttons[i] = e[i];
			if ( i == 1 )
			{
				e[i].RearDoor = false;
				e[i].Bulkhead = true;
				e[i].SetPos( GetPos() - GetForward() * -178 + GetRight() * -35 + GetUp() * 105 );
				e[i].SetAngles( GetAngles() + Angle( 0, 90, 84 ) );
			}
			else if ( i == 2 )
			{
				e[i].RearDoor = false;
				e[i].Bulkhead = true;
				e[i].SetPos( GetPos() - GetForward() * -136 + GetRight() * 35 + GetUp() * 105 );
				e[i].SetAngles( GetAngles() + Angle( 0, 90, 90 ) );
			}
			else if ( i == 3 )
			{
				e[i].RearDoor = true;
				e[i].Bulkhead = false;
				e[i].SetPos( GetPos() - GetForward() * 142 + GetRight() * -30 + GetUp() * 105 );
				e[i].SetAngles( GetAngles() + Angle( 0, 90, 90 ) );
			}
			else if ( i == 4 )
			{
				e[i].RearDoor = true;
				e[i].Bulkhead = false;
				e[i].SetPos( GetPos() - GetForward() * 200 + GetRight() * 30 + GetUp() * 105 );
				e[i].SetAngles( GetAngles() + Angle( 0, 90, 90 ) );
			}
			else if ( i == 5 )
			{
				e[i].RearDoor = false;
				e[i].Bulkhead = false;
				e[i].SetPos( GetPos() - GetForward() * -285 + GetRight() * 149 + GetUp() * 105 );
				e[i].SetAngles( GetAngles() + Angle( 90, 0, 90 ) );
			}
			if ( CPPI && IsValid( p ) && e[i].CPPISetOwner != null ) e[i].CPPISetOwner( p! );
		}
	}

	public void ToggleDoors( string d, bool? set = null )
	{
		if ( d == "out" && IsValid( Door ) )
		{
			if ( Open )
			{
				SetPlaybackRate( 0.4 );
				ResetSequence( LookupSequence( "unhide" ) );
				Open = false;
				Door!.SetSolid( SOLID_VPHYSICS );
				Door.EmitSound( SoundsT.Open, 80, 98 );
			}
			else if ( !Open )
			{
				SetPlaybackRate( 0.4 );
				ResetSequence( LookupSequence( "hide" ) );
				Open = true;
				Door!.SetSolid( SOLID_NONE );
				if ( IsValid( Cloak ) )
				{
					((Cloaking)Cloak!).Cloak( Door, true );
				}
				Door.EmitSound( SoundsT.Close, 80, 100 );
			}
		}
		else if ( d == "inc" && IsValid( Door2 ) )
		{
			if ( tobool( Door2!["Open"] ) )
			{
				timer.Simple( 0.2, () =>
				{
					if ( IsValid( this ) )
					{
						Door2!.SetPlaybackRate( 0.5 );
						Door2.ResetSequence( Door2.LookupSequence( "open" ) );
						Door2["Open"] = false;
						Door2.SetSolid( SOLID_VPHYSICS );
					}
				} );
				Door2.EmitSound( SoundsT.CloseC, 80, 98 );
			}
			else
			{
				Door2!.SetPlaybackRate( 0.5 );
				Door2.ResetSequence( Door2.LookupSequence( "close" ) );
				Door2["Open"] = true;
				Door2.SetSolid( SOLID_NONE );
				if ( IsValid( Cloak ) )
				{
					((Cloaking)Cloak!).Cloak( Door2, true );
				}
				Door2.EmitSound( SoundsT.OpenC, 80, 100 );
			}
		}
		else if ( d == "ine" && IsValid( Door3 ) )
		{
			if ( tobool( Door3!["Open"] ) )
			{
				timer.Simple( 0.2, () =>
				{
					if ( IsValid( this ) )
					{
						Door3!.SetPlaybackRate( 0.5 );
						Door3.ResetSequence( Door3.LookupSequence( "open" ) );
						Door3["Open"] = false;
						Door3.SetSolid( SOLID_VPHYSICS );
					}
				} );
				Door3.EmitSound( SoundsT.CloseC, 80, 98 );
			}
			else
			{
				Door3!.SetPlaybackRate( 0.5 );
				Door3.ResetSequence( Door3.LookupSequence( "close" ) );
				Door3["Open"] = true;
				Door3.SetSolid( SOLID_NONE );
				if ( IsValid( Cloak ) )
				{
					((Cloaking)Cloak!).Cloak( Door3, true );
				}
				Door3.EmitSound( SoundsT.OpenC, 80, 100 );
			}
		}
		RunningAnim = true;
	}

	public void SpawnDoor( Entity? p )
	{
		var e = ents.Create( "prop_physics" );
		e.SetModel( "models/props_c17/door01_left.mdl" );
		e.SetPos( GetPos() + GetRight() * 170 + GetForward() * 270 + GetUp() * 103 );
		e.SetAngles( GetAngles() + Angle( 0, 90, 0 ) );
		e.Spawn();
		e.Activate();
		e.SetColor( Color( 255, 255, 255, 0 ) );
		e.SetRenderMode( RENDERMODE_TRANSALPHA );
		constraint.Weld( this, e, 0, 0, 0, true );
		constraint.NoCollide( this, e, 0, 0 );
		e.SetParent( this );
		if ( CPPI && IsValid( p ) && e.CPPISetOwner != null ) e.CPPISetOwner( p! );
		Door = e;

		e = ents.Create( "prop_physics" );
		e.SetModel( "models/James/teltac/inner_door.mdl" );
		e.SetPos( GetPos() + GetForward() * 300 );
		e.SetAngles( GetAngles() );
		e.Spawn();
		e.Activate();
		constraint.Weld( this, e, 0, 0, 0, true );
		e.SetParent( this );
		Door2 = e;
		if ( CPPI && IsValid( p ) && e.CPPISetOwner != null ) e.CPPISetOwner( p! );

		var d = ents.Create( "prop_physics" );
		d.SetModel( "models/James/teltac/inner_door.mdl" );
		d.SetPos( GetPos() + GetForward() * -40 );
		d.SetAngles( GetAngles() );
		d.Spawn();
		d.Activate();
		constraint.Weld( this, d, 0, 0, 0, true );
		d.SetParent( this );
		Door3 = d;
		if ( CPPI && IsValid( p ) && d.CPPISetOwner != null ) d.CPPISetOwner( p! );
	}

	// function ENT:IntertialDampning(b) ... end   (inside a /* */ block comment in the Lua: dead code)

	public override void Use( Entity? p )
	{
		if ( LastUse > CurTime() ) return; // self.LastUse and self.LastUse>CurTime()
		LastUse = CurTime() + 1;

		base.Use( p );

		var pos = WorldToLocal( p!.GetPos() ) - COCKPIT_POS;
		var d_pos = WorldToLocal( p.GetPos() ) - DOOR_POS;
		var de_pos = WorldToLocal( p.GetPos() ) - DOORE_POS;

		if ( !Inflight )
		{
			if ( (pos.X > -80 && pos.X < 100) && //Allow player if he is 30 units away from COCKPIT_POS in left/right direction
				(pos.Y > -100 && pos.Y < 100) && //Allow, if 30 units away from COCKPIT_POS in froward/backward dir
				(pos.Z > -30 && pos.Z < 70) // Allow, if in range of -2 or + 30 in z-direction
			)
			{
				CanUse = true;

				//self:IntertialDampning(true);

				Enter( p );
				if ( Open )
				{
					ToggleDoors( "out" );
				}
			}
		}
	}

	public void SpawnRings( Entity? p )
	{
		var e = (RingBaseAncient)ents.Create( "ring_base_ancient" );
		e.SetModel( e.BaseModel );
		e.SetPos( LocalToWorld( Vector( 0, 0, 7 ) ) );
		e.Spawn();
		e.Activate();
		e.SetAngles( GetAngles() + Angle( 180, 0, 0 ) );
		constraint.Weld( this, e, 0, 0, 0, true );
		e.SetParent( this );
		e["DirOverride"] = true;
		e["Dir"] = -1;
		OutRing = e;
		if ( CPPI && IsValid( p ) && e.CPPISetOwner != null ) e.CPPISetOwner( p! );

		e = (RingBaseAncient)ents.Create( "ring_base_ancient" );
		e.SetModel( e.BaseModel );
		e.SetPos( LocalToWorld( Vector( 0, -5, 44 ) ) );
		e.Spawn();
		e.Activate();
		e.SetAngles( GetAngles() );
		constraint.Weld( this, e, 0, 0, 0, true );
		e.SetParent( this );
		e["DirOverride"] = true;
		e["Dir"] = 1;
		InRing = e;
		if ( CPPI && IsValid( p ) && e.CPPISetOwner != null ) e.CPPISetOwner( p! );
	}

	public void SpawnRingPanel( Entity? p )
	{
		var e = ents.Create( "ring_panel_goauld" );
		e.SetPos( GetPos() + GetForward() * 137 + GetRight() * -50 + GetUp() * 100 );
		e.SetAngles( GetAngles() + Angle( 0, 180, 0 ) );
		e.Spawn();
		e.Activate();
		constraint.Weld( this, e, 0, 0, 0, true );
		e.SetParent( this );
		RingPanel = e;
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
				e["Size"] = 350.0;
				e.SetPos( GetPos() + Vector( 0, 0, 70 ) );
				e.SetAngles( GetAngles() );
				e.SetParent( this );
				e.Spawn();
				EmitSound( SoundsT.Cloak, 100, math.random( 80, 100 ) );
				if ( e != null && e.IsValid() && !tobool( e["Disable"] ) ) // When our new cloak mentioned, that there is already a cloak
				{
					Cloak = e;
					Cloaked = true; // self.Cloaked = e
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
				EmitSound( SoundsT.Uncloak, 80, math.random( 90, 110 ) );
			}
		}
		return;
	}

	public bool Enabled()
	{
		return Cloak != null && Cloak.IsValid();
	}

	public void ToggleCloak() //############# Toggle Cloak @ RononDex
	{
		if ( CanCloak )
		{
			if ( CanDoCloak )
			{
				if ( Cloaked )
				{
					Status( false );
					if ( Inflight )
					{
						Rotorwash( true );
					}
					Cloaked = false;
					CanDoCloak = false;
					timer.Simple( 2, () => { CanDoCloak = true; } );
				}
				else
				{
					Status( true );
					Cloaked = true;
					if ( Inflight )
					{
						Rotorwash( false );
					}
					CanDoCloak = false;
					timer.Simple( 2, () => { CanDoCloak = true; } );
				}
			}
		}
	}

	public void HyperSpace()
	{
		Vec3 Ofs;
		if ( !HyperVector )
		{
			Ofs = Vector( HyperspacePos["X"], HyperspacePos["Y"], HyperspacePos["Z"] ) - GetPos();
		}
		else
		{
			Ofs = HyperspaceVector - GetPos();
		}
		var fx = new EffectData();
		fx.SetOrigin( GetPos() );
		fx.SetEntity( this );
		util.Effect( "propspawn", fx );
		EmitSound( "ambient/levels/citadel/weapon_disintegrate2.wav", 500 );
		EmitSound( "npc/turret_floor/die.wav", 450, 70 );

		var ed = new EffectData();
		ed.SetEntity( this );
		ed.SetOrigin( GetPos() + (Ofs.GetNormalized() * math.Clamp( BoundingRadius() * 5, 180, 4092 )) );
		util.Effect( "jump_in", ed, true, true );

		var ed2 = new EffectData();
		ed2.SetEntity( this );
		ed2.SetOrigin( GetPos() + (Ofs.GetNormalized() * math.Clamp( BoundingRadius() * 5, 180, 4092 )) );
		util.Effect( "jump_out", ed2, true, true );

		if ( !DestSet )
		{
			SetPos( GetPos() + GetForward() * HyperspaceDist );
		}
		else
		{
			if ( HyperVector )
			{
				SetPos( HyperspaceVector );
			}
			else
			{
				SetPos( Vector( HyperspacePos["X"], HyperspacePos["Y"], HyperspacePos["Z"] ) );
			}
		}
	}

	/// <summary>ENT.HyperspacePos = {}: the table of the class, shared by every Tel'Tak (an unset axis is nil in the Lua, 0 here).</summary>
	public static readonly Dictionary<string, double> HyperspacePos = new() { ["X"] = 0, ["Y"] = 0, ["Z"] = 0 };
	public override void TriggerInput( string k, object? v )
	{
		if ( k == "Hyperspace" )
		{
			HyperspaceVector = (Vec3)v!;
			HyperVector = true;
			DestSet = true;
		}
		else if ( k == "Hyperspace X" )
		{
			HyperspacePos["X"] = Convert.ToDouble( v );
			DestSet = true;
			HyperVector = false;
		}
		else if ( k == "Hyperspace Y" )
		{
			HyperspacePos["Y"] = Convert.ToDouble( v );
			DestSet = true;
			HyperVector = false;
		}
		else if ( k == "Hyperspace Z" )
		{
			HyperspacePos["Z"] = Convert.ToDouble( v );
			DestSet = true;
			HyperVector = false;
		}
		else if ( k == "Cloak" )
		{
			ToggleCloak();
		}
	}

	//####### Give us air @RononDex
	public void LSSupport()
	{
		var ent_pos = GetPos();

		if ( IsValid( this ) )
		{
			foreach ( var p in player.GetAll() ) // Find all players
			{
				var pos = (p.GetPos() - ent_pos).Length; // Where they are in relation to the jumper
				if ( pos < 800 && p["suit"] is Dictionary<string, object?> suit ) // If they're close enough
				{
					if ( !StarGate.RDThree() )
					{
						suit["air"] = 100.0; // They get air
						suit["energy"] = 100.0; // and energy
						suit["coolant"] = 100.0; // and coolant
					}
					else
					{
						suit["air"] = 200.0; // We need double the amount of LS3(No idea why)
						suit["coolant"] = 200.0;
						suit["energy"] = 200.0;
					}
				}
			}
		}
	}

	public override void PreEntityCopy()
	{
		var dupeInfo = new TelTakDupeInfo();

		if ( IsValid( RingPanel ) ) dupeInfo.RingPanel = RingPanel!.EntIndex();
		if ( IsValid( InRing ) ) dupeInfo.InRing = InRing!.EntIndex();
		if ( IsValid( OutRing ) ) dupeInfo.OutRing = OutRing!.EntIndex();
		if ( IsValid( Door ) ) dupeInfo.Door = Door!.EntIndex();
		if ( IsValid( Door2 ) ) dupeInfo.Door2 = Door2!.EntIndex();
		if ( IsValid( Door3 ) ) dupeInfo.Door3 = Door3!.EntIndex();

		duplicator.StoreEntityModifier( this, "TelTakDupeInfo", dupeInfo );
		StarGate.WireRD.PreEntityCopy( this );
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		var created = (Dictionary<int, Entity>)CreatedEntities!;
		var dupeInfo = (TelTakDupeInfo)Ent.EntityMods["TelTakDupeInfo"]!;

		if ( dupeInfo.RingPanel != null ) RingPanel = created.GetValueOrDefault( dupeInfo.RingPanel.Value );
		if ( dupeInfo.InRing != null ) InRing = created.GetValueOrDefault( dupeInfo.InRing.Value ) as RingBaseAncient;
		if ( dupeInfo.OutRing != null ) OutRing = created.GetValueOrDefault( dupeInfo.OutRing.Value ) as RingBaseAncient;
		if ( dupeInfo.Door != null ) { Door = created.GetValueOrDefault( dupeInfo.Door.Value ); Door!.SetColor( Color( 255, 255, 255, 0 ) ); Door.SetRenderMode( RENDERMODE_TRANSALPHA ); }
		if ( dupeInfo.Door2 != null ) Door2 = created.GetValueOrDefault( dupeInfo.Door2.Value );
		if ( dupeInfo.Door3 != null ) Door3 = created.GetValueOrDefault( dupeInfo.Door3.Value );

		SpawnButtons( ply );

		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }

		if ( IsValid( ply ) )
		{
			var PropLimit = GetConVar( "CAP_ships_max" ).GetInt();
			if ( ply!.GetCount( "CAP_ships" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_ships\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Remove();
				return;
			}
			ply.AddCount( "CAP_ships", Ent );
		}

		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "sg_vehicle_teltac", StarGate.CAP_GmodDuplicator, "Data" ) end  (the duplicator is the engine layer's)

	public static void Register( GmodWorld w )
	{
		Wire.Cap.Rings.RingClasses.Register( w.Wire ); // ring_base_ancient / ring_panel_goauld, which the Tel'Tak spawns
		w.Enter();
		list.Set( "CAP.Entity", PrintName_, "sg_vehicle_teltac" );
		TeltakButton.Register( w );
		w.Register( "sg_vehicle_teltac", () => new SgVehicleTeltac(), SpawnFunction );
		SgVehicleTeltacCl.Load( w );
	}
}

/// <summary>The table the Tel'Tak stores with duplicator.StoreEntityModifier(self, "TelTakDupeInfo", ...): the entity indexes of its parts.</summary>
public sealed class TelTakDupeInfo
{
	public int? RingPanel, InRing, OutRing, Door, Door2, Door3;
}
