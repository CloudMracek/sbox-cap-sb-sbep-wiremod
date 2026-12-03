using System;
using System.Collections.Generic;
using Wire.Cap.Horizon;
using Wire.Cap.Stargate;
using Wire.Gmod;
using Wire.Space.Caf;
using Wire.Space;
using SB = Wire.Space.SB;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/entities/malp.lua (MALP, RononDex / AlexALX): shared part and the SERVER block. ENT.Type = "anim", ENT.Base = "base_anim".
/// The CLIENT block (keyboard, MALPData usermessage, HUD) is <see cref="MalpCl"/>.
/// GAPS: the wheels, camera and stand are scripted entities (see <see cref="PropPhysics"/>, no engine body), the ball and socket constraints are
/// recorded relations (see <c>constraint.Ballsocket</c>), ENT:PhysicsUpdate-less physics: the wheels move by PhysObj:SetVelocity of the shim.
/// </summary>
public class Malp : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public string PrintName = "MALP";
	public string Author = "RononDex / AlexALX";
	public string Category = "Stargate Carter Addon Pack";
	public string Instructions = "Mobile Analysis Labatory Probe";
	// list.Set("CAP.Entity", ENT.PrintName, ENT);  (Register)
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	public bool HasRD = StarGate.HasResourceDistribution;
	public bool HasWire = true;

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("base")) then return end  (GAP: see Register)

	// AddCSLuaFile()

	public MalpSounds Sounds = new() { Drive = Sound( "vehicles/malp_drive.wav" ) };

	public static Entity? SpawnFunction( Entity pl, TraceRes tr )
	{
		if ( pl.GetCount( "malp" ) > 0 ) return null;
		var e = (Malp)ents.Create( "malp" );
		e.SetPos( tr.HitPos + Vector( 0, 0, 20 ) );
		e.SetAngles( Angle( 0, pl.GetAimVector().Angle().Y, 0 ) );
		e.Spawn();
		e.Activate();
		e.SetVar( "Owner", pl );
		e.Owner = pl;

		e.SpawnWheels( pl ); // Spawn the wheels
		e.SpawnCamera( null, pl ); // Spawn the camera prop
		e.SpawnCamStand( null, pl ); // Spawn the camera stand
		e.SpawnRTCam( null, pl );

		pl.Give( "weapon_malp_remote" );
		pl.SelectWeapon( "weapon_malp_remote" );
		pl.AddCount( "malp", e );
		return e;
	}

	public Entity?[] MalpWheels = new Entity?[7];
	public double Healthh;
	public bool damaged;
	public Dictionary<string, double> environment = new();
	public double NextUse;
	public bool CAF;
	public bool Control, FirstPerson, Destroyed, WireControl;
	public Entity? Controler, Camera, CamStand, RTCamera;
	public Dictionary<int, Entity> gate = new();
	public Entity? pgate;
	public bool SignalLost;
	public double SignalLost2;
	public double? nextphys;
	public double FOV;
	public Vec3 OriginPos = Vec3.Zero;

	public override void Initialize()
	{
		SetModel( "models/madjawa/malp/malp.mdl" );
		SetSolid( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		PhysicsInit( SOLID_VPHYSICS );

		MalpWheels = new Entity?[7];

		Healthh = 1000;
		damaged = false;

		environment = new()
		{
			["gravity"] = 1,
			["habitat"] = 1,
			["atmosphere"] = 1,
			["temperature"] = 288,
			["o2"] = 20.94,
			["co2"] = 0.04,
			["n2"] = 78.08,
			["h2"] = 0,
			["water"] = 0,
		}; // LS Table

		NextUse = CurTime(); // For toggling

		Sounds.LoopSound = CreateSound( this, Sounds.Drive );

		// added by AlexALX
		CreateWireInputs( "Forward", "Left", "Right", "Back" );
		CreateWireOutputs( "Gravity", "Habitat", "Atmosphere", "Temperature", "O2 Percent", "CO2 Percent", "N2 Percent", "H2 Percent", "Water Level" );

		// if (CAF and CAF.GetAddon and CAF.GetAddon("Spacebuild") and table.Count(CAF.GetAddon("Spacebuild"):GetEnvironments())!=0) then self.CAF = true; end
		if ( CAF2.CAF.GetAddon( "Spacebuild" ) is SB sbAddon && sbAddon.GetEnvironments().Count != 0 )
		{
			CAF = true;
		}

		timer.Create( "MALPWire_" + EntIndex(), 0.25, 0, () =>
		{
			if ( IsValid( this ) )
			{
				if ( !damaged )
				{
					if ( CAF )
					{
						var Env = ((SB)CAF2.CAF.GetAddon( "Spacebuild" )!).FindEnvironmentOnPos( GetPos() ) as Entity;

						if ( Env != null && Env["sbenvironment"] is Dictionary<string, object?> sbenv )
						{
							var air = (Dictionary<string, object?>)sbenv["air"]!;
							environment["gravity"] = Num( sbenv["gravity"] );
							environment["temperature"] = Num( sbenv["temperature2"] );
							environment["atmosphere"] = Num( sbenv["atmosphere"] );
							environment["o2"] = Num( air["o2per"] );
							environment["co2"] = Num( air["co2per"] );
							environment["h2"] = Num( air["hper"] );
							environment["n2"] = Num( air["nper"] );
							environment["habitat"] = Num( sbenv["habitat"] );
						}
						else
						{
							var E = (BaseSbEnvironment)Env!;
							environment["gravity"] = Num( E.GetGravity() );
							environment["temperature"] = Num( E.GetTemperature() );
							environment["atmosphere"] = Num( E.GetAtmosphere() );
							environment["o2"] = E.GetO2Percentage();
							environment["co2"] = E.GetCO2Percentage();
							environment["h2"] = E.GetHPercentage();
							environment["n2"] = E.GetNPercentage();
							environment["habitat"] = Num( E["habitat"] );
						}
					}
					else
					{
						var grav = GetPhysicsObject().IsGravityEnabled();
						if ( grav )
						{
							var sv_grav = physenv.GetGravity().Z;
							environment["gravity"] = math.Round( sv_grav * (-1) / 600, 3 );
						}
						else
						{
							environment["gravity"] = 0;
						}
					}
					environment["water"] = WaterLevel();
				}

				SetWire( "Gravity", environment["gravity"] );
				SetWire( "Habitat", environment["habitat"] );
				SetWire( "Atmosphere", environment["atmosphere"] );
				SetWire( "Temperature", environment["temperature"] );
				SetWire( "O2 Percent", environment["o2"] );
				SetWire( "CO2 Percent", environment["co2"] );
				SetWire( "N2 Percent", environment["n2"] );
				SetWire( "H2 Percent", environment["h2"] );
				SetWire( "Water Level", environment["water"] );
			}
		} );
	}

	// `x or 0` of a number that may be nil
	static double Num( object? v ) => v == null ? 0 : Convert.ToDouble( v );

	//########## Spawn our wheel props @RononDex
	public void SpawnWheels( Entity? p )
	{
		util.PrecacheModel( "models/madjawa/malp/malpwheel.mdl" );

		var right = GetRight();
		var forward = GetForward();
		var poss = GetPos();
		var angg = GetAngles();

		var pos = new Vec3[7];
		pos[1] = poss + right * -25;
		pos[2] = poss + right * -25 + forward * 30;
		pos[3] = poss + right * -25 + forward * -30;
		pos[4] = poss + right * 25;
		pos[5] = poss + right * 25 + forward * 30;
		pos[6] = poss + right * 25 + forward * -30;

		var norm = new Vec3[7];
		norm[1] = right * -1;
		norm[2] = right * -1;
		norm[3] = right * -1;
		norm[4] = right;
		norm[5] = right;
		norm[6] = right;

		var ang = new Ang[7];
		ang[1] = angg + Angle( 90, 0, 0 );
		ang[2] = angg + Angle( 90, 0, 0 );
		ang[3] = angg + Angle( 90, 0, 0 );
		ang[4] = angg + Angle( -90, 180, 0 );
		ang[5] = angg + Angle( -90, 180, 0 );
		ang[6] = angg + Angle( -90, 180, 0 );

		for ( var i = 1; i <= 6; i++ )
		{
			var e = ents.Create( "prop_physics" );
			e.SetModel( "models/madjawa/malp/malpwheel.mdl" );
			e.SetPos( pos[i] );
			e.SetAngles( ang[i] );
			e.Spawn();
			e.Activate();
			e.GetPhysicsObject().Wake();
			e.GetPhysicsObject().SetMass( 100 );
			//constraint.Axis(self, e, 0, 0, pos[i], pos[i], 0, 0, 50, 1, norm[i])
			constraint.Ballsocket( this, e, 0, 0, Vector( 0, 20, 0 ), 0, 0, 1 );
			constraint.Ballsocket( this, e, 0, 0, Vector( 0, -20, 0 ), 0, 0, 1 );
			e.AddFlags( FL_DONTTOUCH );
			MalpWheels[i] = e;
			if ( CPPI && IsValid( p ) ) e.CPPISetOwner( p );
		}
	}

	//######### What happens when we remove it @RononDex
	public override void OnRemove()
	{
		if ( Sounds.LoopSound != null )
		{
			Sounds.LoopSound.Stop();
			Sounds.LoopSound = null;
		}
		for ( var i = 1; i <= 6; i++ )
		{
			if ( IsValid( MalpWheels[i] ) )
			{
				MalpWheels[i]!.Remove();
			}
		}
		if ( Control )
		{
			if ( FirstPerson )
			{
				StopSpectate( Controler! );
			}
			UnControl( Controler! );
		}
		UpdateRenderTarget( null );
		timer.Remove( "MALPWire_" + EntIndex() );
		timer.Remove( "MALP_DMG" + EntIndex() );
	}

	//######### Take control @RononDex
	public void StartControl( Entity p )
	{
		if ( IsValid( this ) )
		{
			Control = true;
			Controler = p;
			p.SetNetworkedBool( "ControllingMALP", true );
		}
	}

	//########Loose control @RononDex
	public void UnControl( Entity p )
	{
		if ( IsValid( this ) )
		{
			if ( FirstPerson )
			{
				StopSpectate( p );
			}
			Control = false;
			Controler!.SetNWBool( "ControllingMALP", false );
			Controler = null; // self.Controler=NULL
		}
	}

	public void SendData()
	{
		if ( !IsValid( Controler ) || environment == null ) return;
		umsg.Start( "MALPData", Controler );
		umsg.Entity( this );
		umsg.Bool( SignalLost );
		umsg.Float( environment["gravity"] );
		umsg.Short( (int)environment["habitat"] );
		umsg.Short( (int)environment["atmosphere"] );
		umsg.Short( (int)environment["temperature"] );
		umsg.Float( environment["o2"] );
		umsg.Float( environment["co2"] );
		umsg.Float( environment["n2"] );
		umsg.Float( environment["h2"] );
		umsg.Short( (int)environment["water"] );
		umsg.End();
	}

	public override bool Think()
	{
		if ( Destroyed ) return false;

		SendData();

		/*if(self.HasRD) then
			if(self.FirstPerson) then
				self:Sense()
			end
		end*/

		if ( IsValid( Owner ) )
		{
			var dist = (Owner!.GetPos() - GetPos()).Length;
			if ( dist > 5000 )
			{
				gate = FindGate( 5000 );
				pgate = FindPlayerGate( 5000 );
				if ( IsValid( pgate ) )
				{
					var pg = (StargateBase)pgate!;
					if ( pg.IsOpen )
					{
						((EventHorizonEntity)pg.EventHorizon!).AutoClose = false;
						pg.DisAutoClose = true;
						foreach ( var v in gate.Values )
						{
							var vg = (StargateBase)v;
							if ( vg.EventHorizon == pg.EventHorizon!.Target )
							{
								if ( IsValid( (Entity?)vg.EventHorizon ) )
								{
									((EventHorizonEntity)vg.EventHorizon!).AutoClose = false;
								}
								pg.DisAutoClose = true;
								SignalLost = false;
								UpdateRenderTarget( RTCamera );
							}
						}
					}
					else
					{
						if ( SignalLost2 == 1 )
						{
							SignalLost = true;
						}
						else
						{
							SignalLost = false;
						}
						UpdateRenderTarget( null );
					}
				}
			}
			else
			{
				if ( SignalLost2 == 1 )
				{
					SignalLost = true;
				}
				else
				{
					SignalLost = false;
				}
				UpdateRenderTarget( RTCamera );
			}
		}
		/*
		if(IsValid(self.gate)) then
			if(self.gate.IsOpen) then
				self.gate.EventHorizon.AutoClose=false
				if(IsValid(self.pgate) and IsValid(self.pgate.EventHorizon)) then
					self.pgate.EventHorizon.AutoClose=false
					if(IsValid(self.pgate.EventHorizon.Target) and self.pgate.EventHorizon.Target==self.gate.EventHorizon) then --Only if the player is near the gate that is active with the malps gate
						self.SignalLost=false
						UpdateRenderTarget(self.RTCamera)
					end
				end
			else
				self.SignalLost=true
				UpdateRenderTarget(NULL)
			end
		end
		*/
		if ( IsValid( Controler ) )
		{
			if ( FirstPerson )
			{
				if ( Controler!.KeyDown( "MALP", "CAMUP" ) )
				{
					Camera!.SetAngles( Camera.GetAngles() + Angle( -1, 0, 0 ) );
				}
				else if ( Controler.KeyDown( "MALP", "CAMLEFT" ) )
				{
					Camera!.SetAngles( Camera.GetAngles() + Angle( 0, 1, 0 ) );
					CamStand!.SetAngles( CamStand.GetAngles() + Angle( 0, 1, 0 ) );
				}
				else if ( Controler.KeyDown( "MALP", "CAMRIGHT" ) )
				{
					Camera!.SetAngles( Camera.GetAngles() + Angle( 0, -1, 0 ) );
					CamStand!.SetAngles( CamStand.GetAngles() + Angle( 0, -1, 0 ) );
				}
				else if ( Controler.KeyDown( "MALP", "CAMDOWN" ) )
				{
					Camera!.SetAngles( Camera.GetAngles() + Angle( 1, 0, 0 ) );
				}

				if ( Controler.KeyDown( "MALP", "RESETCAM" ) )
				{
					Camera!.SetAngles( GetAngles() );
				}
			}
		}

		if ( Control )
		{
			if ( IsValid( Controler ) )
			{
				if ( Controler!.KeyDown( "MALP", "CONTROL" ) )
				{
					UnControl( Controler );
				}

				if ( Controler != null && Controler.KeyDown( "MALP", "VIEW" ) )
				{
					if ( NextUse < CurTime() )
					{
						if ( !FirstPerson )
						{
							FirstPersonSpectate( Controler );
						}
						else
						{
							StopSpectate( Controler );
						}
						NextUse = CurTime() + 1;
					}
				}

				PhysicOverdrive(); // Added by Mad
			}
		}

		if ( GetWire( "Left", 0 ) > 0 || GetWire( "Right", 0 ) > 0 || GetWire( "Forward", 0 ) > 0 || GetWire( "Back", 0 ) > 0 )
		{
			PhysicOverdrive( true ); // Added by Mad
			WireControl = true;
		}
		else if ( WireControl )
		{
			WireControl = false;
		}

		// this sohuld be enabled or we have too slow camera rotation @AlexALX
		if ( Control || WireControl )
		{
			NextThink( CurTime() );
			return true;
		}
		else
		{
			NextThink( CurTime() + 1 );
			return true;
		}
	}

	//######### Added by Madman07 to avoid flying malp:p
	public void PhysicOverdrive( bool wire = false )
	{
		// prevent malp flying @AlexALX
		if ( nextphys != null && nextphys > CurTime() ) return;
		nextphys = CurTime() + 0.1;

		double spd = 0;
		double trn = 0;
		var dovel = false;

		if ( !wire && Controler!.KeyDown( "MALP", "LEFT" ) || GetWire( "Left", 0 ) > 0 ) { trn = 70; dovel = true; }
		else if ( !wire && Controler!.KeyDown( "MALP", "RIGHT" ) || GetWire( "Right", 0 ) > 0 ) { trn = -70; dovel = true; }

		if ( !wire && Controler!.KeyDown( "MALP", "FWD" ) || GetWire( "Forward", 0 ) > 0 ) { spd = 160; dovel = true; }
		else if ( !wire && Controler!.KeyDown( "MALP", "BACK" ) || GetWire( "Back", 0 ) > 0 ) { spd = -100; dovel = true; }

		var vel1 = GetForward() * (spd - trn);
		var vel2 = GetForward() * (spd + trn);

		if ( dovel )
		{
			if ( Sounds.LoopSound != null )
			{
				Sounds.LoopSound.Play();
				Sounds.LoopSound.SetSoundLevel( 130 );
				Sounds.LoopSoundFade = false;
			}

			if ( IsValid( MalpWheels[1] ) && IsValid( MalpWheels[1]!.GetPhysicsObject() ) )
			{
				MalpWheels[1]!.GetPhysicsObject().SetVelocity( vel1 );
			}
			if ( IsValid( MalpWheels[2] ) && IsValid( MalpWheels[2]!.GetPhysicsObject() ) )
			{
				MalpWheels[2]!.GetPhysicsObject().SetVelocity( vel1 );
			}
			if ( IsValid( MalpWheels[3] ) && IsValid( MalpWheels[3]!.GetPhysicsObject() ) )
			{
				MalpWheels[3]!.GetPhysicsObject().SetVelocity( vel1 );
			}

			if ( IsValid( MalpWheels[4] ) && IsValid( MalpWheels[4]!.GetPhysicsObject() ) )
			{
				MalpWheels[4]!.GetPhysicsObject().SetVelocity( vel2 );
			}
			if ( IsValid( MalpWheels[5] ) && IsValid( MalpWheels[5]!.GetPhysicsObject() ) )
			{
				MalpWheels[5]!.GetPhysicsObject().SetVelocity( vel2 );
			}
			if ( IsValid( MalpWheels[6] ) && IsValid( MalpWheels[6]!.GetPhysicsObject() ) )
			{
				MalpWheels[6]!.GetPhysicsObject().SetVelocity( vel2 );
			}
		}
		else
		{
			if ( Sounds.LoopSound != null && !Sounds.LoopSoundFade )
			{
				Sounds.LoopSound.FadeOut( 1 );
				Sounds.LoopSoundFade = true;
			}
		}
	}

	public void SpawnCamera( Entity? ent, Entity? p )
	{
		if ( IsValid( this ) )
		{
			var e = ent ?? ents.Create( "prop_physics" );
			e.SetModel( "models/madjawa/malp/malpcam.mdl" );
			e.SetPos( GetPos() + GetRight() * -15 + GetUp() * 35.5 + GetForward() * 32.5 );
			e.SetAngles( GetAngles() );
			e.Spawn();
			e.Activate();
			e.SetParent( this );
			Camera = e;
			if ( CPPI && IsValid( p ) ) e.CPPISetOwner( p );
		}
	}

	public void SpawnCamStand( Entity? ent, Entity? p )
	{
		if ( IsValid( this ) )
		{
			var e = ent ?? ents.Create( "prop_physics" );
			e.SetModel( "models/madjawa/malp/malpcamstand.mdl" );
			e.SetPos( GetPos() + GetRight() * -15 + GetUp() * 35.5 + GetForward() * 32.5 );
			e.SetAngles( GetAngles() );
			e.Spawn();
			e.Activate();
			e.SetParent( this );
			CamStand = e;
			if ( CPPI && IsValid( p ) ) e.CPPISetOwner( p );
		}
	}

	public void FirstPersonSpectate( Entity p )
	{
		FOV = Controler!.GetFOV();
		//self.Controler:Spectate( OBS_MODE_FIXED );
		Controler.SetObserverMode( OBS_MODE_FIXED );
		//self.Controler:DrawViewModel(false)
		Controler.SetMoveType( MOVETYPE_OBSERVER );
		//self.Controler:SetPos(self.Controler:GetPos()+Vector(0,0,-65));
		Controler.SetNWEntity( "MALP", this );
		Controler.SetNWBool( "FirstPerson", true );
		Controler.SetEyeAngles( Camera!.GetAngles() + Angle( 0, 180, 0 ) );
		Controler.SetViewEntity( Camera );
		FirstPerson = true;
		OriginPos = Controler.GetPos();
	}

	public void StopSpectate( Entity p )
	{
		//self.Controler:UnSpectate();
		Controler!.SetMoveType( MOVETYPE_VPHYSICS );
		//self.Controler:DrawViewModel(true)
		Controler.Spawn();
		Controler.SetPos( OriginPos );
		Controler.SetFOV( FOV, 0.3 );
		Controler.SetNWBool( "FirstPerson", false );
		Controler.SetNWEntity( "MALP", null );
		Controler.SetViewEntity( Controler );
		Controler.SelectWeapon( "weapon_malp_remote" );
		FirstPerson = false;
	}

	public Dictionary<int, Entity> FindGate( double dist ) //######### @ aVoN
	{
		var gate = new Dictionary<int, Entity>();
		var pos = GetPos();
		var k = 0;
		foreach ( var v in ents.FindByClass( "stargate_*" ) ) // Find the gates by their class name
		{
			k++;
			var sg_dist = (pos - v.GetPos()).Length;
			if ( dist >= sg_dist )
			{
				dist = sg_dist;
				gate[k] = v;
			}
		}
		return gate; // Returns what we've found, a gate or no gate.
	}

	public void SpawnRTCam( Entity? ent, Entity? p )
	{
		if ( IsValid( this ) )
		{
			var e = ent ?? ents.Create( "gmod_cameraprop" );
			e.SetPos( Camera!.GetPos() );
			e.Spawn();
			e.Activate();
			e.SetParent( Camera );
			e.SetAngles( GetAngles() );
			e.SetRenderMode( RENDERMODE_TRANSALPHA );
			e.SetColor( Color( 255, 255, 255, 0 ) );
			UpdateRenderTarget( e );
			RTCamera = e;
			if ( CPPI && IsValid( p ) ) e.CPPISetOwner( p );
		}
	}

	public Entity? FindPlayerGate( double dist )
	{
		if ( !IsValid( Owner ) ) return null;
		Entity? gate = null;
		var pos = Owner!.GetPos();
		foreach ( var v in ents.FindByClass( "stargate_*" ) ) // Find the gates by their class name
		{
			var sg_dist = (pos - v.GetPos()).Length; // Distance between the player and the gate
			if ( dist >= sg_dist ) // is the defined distance bigger than the distance between the player and gate
			{
				dist = sg_dist;
				gate = v;
			}
		}
		return gate; // Returns what we've found, a gate or no gate.
	}

	public override void OnTakeDamage( Wire.Gmod.DamageInfo dmg )
	{
		if ( Destroyed ) return;
		var damage = dmg.GetDamage();
		Healthh = Healthh - damage / 2;
		if ( Healthh < 300 && !damaged )
		{
			timer.Create( "MALP_DMG" + EntIndex(), 0.05, 0, () =>
			{
				if ( IsValid( this ) ) Sense();
			} );
			damaged = true;
		}

		if ( Healthh < 0 )
		{
			Destroy();
		}
	}

	public void Destroy()
	{
		var effectdata = new EffectData();
		effectdata.SetStart( GetPos() ); // not sure if we need a start and origin (endpoint) for this effect, but whatever
		effectdata.SetOrigin( GetPos() );
		effectdata.SetScale( 2 );
		util.Effect( "HelicopterMegaBomb", effectdata );
		util.Effect( "Explosion", effectdata, true, true );
		constraint.RemoveAll( this );
		SignalLost = true;
		UpdateRenderTarget( null );
		Destroyed = true;
		if ( Sounds.LoopSound != null )
		{
			Sounds.LoopSound.Stop();
			Sounds.LoopSound = null;
		}

		if ( Control && !FirstPerson )
		{
			UnControl( Controler! );
		}
		timer.Remove( "MALP_DMG" + EntIndex() );

		SendData();
	}

	//######### Get Environment info @RononDex
	public void Sense()
	{
		/*if self.planet then
			self.gravity2 = self.gravity
		else
			self.gravity2 = 0
		end*/
		if ( damaged )
		{
			var test = math.random( 1, 14 );
			if ( test <= 2 )
			{
				environment["habitat"] = math.random( 0, 1 );
			}
			else if ( test <= 3 )
			{
				environment["atmosphere"] = math.random( 0, 1 );
			}
			else if ( test <= 4 )
			{
				environment["temperature"] = math.random( 0, 1200 );
			}
			else if ( test <= 5 )
			{
				environment["gravity"] = math.Rand( 0, 10 );
			}
			else if ( test <= 6 )
			{
				double total = 100;
				environment["o2"] = math.Rand( 0, 100 );
				total = total - environment["o2"];
				environment["co2"] = math.Rand( 0, total );
				total = total - environment["co2"];
				environment["n2"] = math.Rand( 0, total );
				total = total - environment["n2"];
				environment["h2"] = math.Rand( 0, total );
			}
			else if ( test <= 7 )
			{
				environment["water"] = math.random( 0, 3 );
			}
			//self.SignalLost2 = math.random(0,1)
		}
		//self.gravity2 = self.gravity2 * 100
	}

	public override void PreEntityCopy()
	{
		var dupeInfo = new MalpDupeInfo();

		dupeInfo.MalpWheels = new Dictionary<int, int>();
		for ( var i = 1; i <= 6; i++ )
		{
			if ( IsValid( MalpWheels[i] ) )
			{
				dupeInfo.MalpWheels[i] = MalpWheels[i]!.EntIndex();
			}
		}

		if ( IsValid( CamStand ) )
		{
			dupeInfo.CamStand = CamStand!.EntIndex();
		}

		if ( IsValid( Camera ) )
		{
			dupeInfo.Camera = Camera!.EntIndex();
		}

		if ( IsValid( RTCamera ) )
		{
			dupeInfo.RTCamera = RTCamera!.EntIndex();
		}

		duplicator.StoreEntityModifier( this, "MALPDupeInfo", dupeInfo );
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		var dupeInfo = (MalpDupeInfo)Ent.EntityMods["MALPDupeInfo"]!;
		var created = (Dictionary<int, Entity>)CreatedEntities!;
		Entity? Created( int? id ) => id != null && created.TryGetValue( id.Value, out var c ) ? c : null;

		if ( dupeInfo.MalpWheels != null )
		{
			for ( var i = 1; i <= 6; i++ )
			{
				if ( dupeInfo.MalpWheels.TryGetValue( i, out var wid ) )
				{
					MalpWheels[i] = Created( wid );
				}
			}
		}

		if ( dupeInfo.Camera != null )
		{
			SpawnCamera( Created( dupeInfo.Camera ), ply );
		}

		if ( dupeInfo.CamStand != null )
		{
			SpawnCamStand( Created( dupeInfo.CamStand ), ply );
		}

		if ( dupeInfo.RTCamera != null )
		{
			SpawnRTCam( Created( dupeInfo.RTCamera ), ply );
		}

		if ( !IsValid( ply ) && game.SinglePlayer() )
		{
			ply = ents.GetByIndex( 1 );
		}

		if ( IsValid( ply ) && ply!.GetCount( "malp" ) > 0 || StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }

		if ( IsValid( ply ) )
		{
			Owner = ply;
			ply!.AddCount( "malp", this );
		}
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "malp", StarGate.CAP_GmodDuplicator, "Data" ) end
	// -- GAP: the Gmod duplicator class registration is the engine layer's (the MALPDupeInfo modifier above carries the data)

	// end

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "malp", () => new Malp(), Malp.SpawnFunction );
		list.Set( "CAP.Entity", new Malp().PrintName, "malp" );
	}
}

/// <summary>ENT.Sounds of the MALP: the drive loop path and its patch.</summary>
public sealed class MalpSounds
{
	public string Drive = "";
	public CSoundPatch? LoopSound;
	public bool LoopSoundFade;
}

/// <summary>dupeInfo of PreEntityCopy / PostEntityPaste (the "MALPDupeInfo" entity modifier).</summary>
public sealed class MalpDupeInfo
{
	public Dictionary<int, int>? MalpWheels;
	public int? CamStand, Camera, RTCamera;
}
