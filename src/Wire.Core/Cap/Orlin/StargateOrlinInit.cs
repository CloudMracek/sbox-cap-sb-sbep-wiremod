using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Orlin;

/*
	Stargate Orlin for GarrysMod10
	Copyright (C) 2010  Llapp,Assassin21,aVoN
*/

/// <summary>lua/entities/stargate_orlin/init.lua (server side of the Orlin gate). See <see cref="StargateOrlin"/> in StargateOrlinShared.cs.</summary>
public partial class StargateOrlin
{
	//################# HEADER #################
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end
	//################# Include
	// AddCSLuaFile("cl_init.lua"); AddCSLuaFile("shared.lua"); include("shared.lua"); include("modules/dialling.lua");

	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	//################# Defines
	// Models
	public sealed class ModelsTable
	{
		public string Base = "models/Iziraider/minigate/minigate.mdl";
	}
	public ModelsTable Models = new();

	// Sounds
	/// <summary>ENT.Sounds of init.lua (stored on the gate by <see cref="Initialize"/>, before the base runs). Sounds.Chevron is a table in the Lua: <see cref="SoundsChevron"/>.</summary>
	static Dictionary<string, string> SoundsTable() => new()
	{
		["Gate"] = Sound( "Stargate Orlin.wav" ),
		["Ring"] = Sound( "stargate/universe/gate_roll.mp3" ),
		["Open"] = Sound( "stargate/universe/gate_open.mp3" ),
		["Travel"] = Sound( "stargate/gate_travel.mp3" ),
		["Close"] = Sound( "stargate/universe/gate_close.mp3" ),
		["ChevronDHD"] = Sound( "stargate/universe/chevron.mp3" ),
		["Inbound"] = Sound( "stargate/universe/chevron.mp3" ),
		["Lock"] = Sound( "stargate/universe/chevron_lock.mp3" ),
		["LockDHD"] = Sound( "stargate/universe/chevron.mp3" ),
		["Fail"] = Sound( "stargate/dial_fail.mp3" ),
		["OnButtonLock"] = Sound( "stargate/stargate/dhd/dhd_usual_dial.wav" ),
	};

	/// <summary>ENT.Sounds.Chevron = {Sound("stargate/universe/chevron.mp3"),Sound("stargate/universe/chevron2.mp3")}</summary>
	public string[] SoundsChevron = { Sound( "stargate/universe/chevron.mp3" ), Sound( "stargate/universe/chevron2.mp3" ) };

	//################# SENT CODE ###############

	/// <summary>self.DeactivateGate / self.EHOpen / self.GateActive / self.Jamming</summary>
	public bool DeactivateGate, EHOpen, GateActive, Jamming;

	/// <summary>self.ActiveSound (set by GateSound)</summary>
	public CSoundPatch? ActiveSound;

	/// <summary>
	/// self.IdleSound: in the Lua ENT:IdleSound() overwrites itself on the instance with the sound patch (self.IdleSound = CreateSound(...)),
	/// so the function exists once and the field is the patch afterwards. Here the function and the field are two members.
	/// </summary>
	public CSoundPatch? IdleSoundPatch;

	/// <summary>
	/// self.Ramp: SpawnFunction sets it on the class table (self is ENT there) and the instances read it through the metatable of the scripted entity,
	/// so every Orlin gate sees the ramp of the last SpawnFunction until PostEntityPaste sets its own. <see cref="RampOwn"/> is the instance field.
	/// </summary>
	/// The class table is one per Lua state, so the class field lives in the world (a static was shared by every world: a parallel world's
	/// SpawnFunction replaced the ramp this gate removes).
	public Entity? Ramp { get => RampOwn ?? RampClassOf( World ); set => RampOwn = value; }
	Entity? RampOwn;
	static Entity? RampClassOf( GmodWorld w ) => w.Wire.Globals.TryGetValue( "stargate_orlin.Ramp", out var r ) ? (Entity?)r : null;
	static Entity? RampClass { get => RampClassOf( GmodWorld.Current ); set => GmodWorld.Current.Wire.Globals["stargate_orlin.Ramp"] = value!; }

	public override bool DhdJamming => Jamming; // e.Jamming!=nil and e.Jamming==true (dhd_base)

	protected override StargateSequence NewSequenceTable() => new OrlinSequence( this );

	// The duplicator: ENT:PreEntityCopy / PostEntityPaste below replace the ones of stargate_base (which save the SaveVars), so no save vars exist here.

	//################# Init @assassin21,aVoN,Llapp
	public override void Initialize()
	{
		Sounds = SoundsTable();
		util.PrecacheModel( Models.Base );
		SetModel( Models.Base );
		//self.Entity:SetMaterial("Llapp/minigate/minigate")
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		base.Initialize(); // BaseClass Initialize call
		DeactivateGate = false;
		EHOpen = false;
		GateActive = false;
		Jamming = false;
		SetNetworkedInt( "timer", 0 );
		SetNWInt( "closetimer", 0 );
		SetNWInt( "deactivetimer", 0 );
		IdleSound();
		SetSkin( 0 );
	}

	//#################  Called when stargate_group_system changed
	public override void ChangeSystemType( bool groupsystem, bool reload = false )
	{
		GateWireInputs( groupsystem );
		GateWireOutputs( groupsystem );
		if ( groupsystem )
		{
			SetWire( "Dialing Mode", -1 );
			SetChevrons( 0, 0 );
			WireCharters = "A-Z0-9@#";
		}
		else
		{
			SetWire( "Dialing Mode", -1 );
			SetChevrons( 0, 0 );
			WireCharters = "A-Z1-9@#!";
		}
		if ( reload )
		{
			StarGate.ReloadSystem( groupsystem );
		}
	}

	public override void GateWireInputs( bool groupsystem )
	{
		CreateWireInputs( "Dial Address", "Dial String [STRING]", "Dial Mode", "Start String Dial", "Close", "Transmit [STRING]", "Set Point of Origin", "Disable Menu", "Event Horizon Type [STRING]", "Event Horizon Color [VECTOR]" );
	}

	public override void GateWireOutputs( bool groupsystem )
	{
		CreateWireOutputs( "Active", "Open", "Chevron", "Chevron Locked", "Earth Point of Origin", "Dialing Address [STRING]", "Dialing Mode", "Received [STRING]" );
	}

	public void WireOrigin()
	{
		SetWire( "Earth Point of Origin", IsConceptDHD() );
	}

	//################# @Llapp
	public static Entity? SpawnFunction( Entity p, TraceRes t )
	{
		if ( !t.Hit ) return null;
		var ang = SourceMath.VectorAngles( p.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360;
		var pos = t.HitPos + new Vec3( 0, 0, 57 );
		return SpawnFunctionAt( pos, ang );
	}

	/// <summary>The body of SpawnFunction after ang and pos are known (the host spawns a gate without a player's trace through it).</summary>
	public static StargateOrlin SpawnFunctionAt( Vec3 pos, Ang ang, IGameEntity? backing = null )
	{
		var e0 = ents.Create( "ramp" );
		e0.SetModel( "models/ZsDaniel/minigate-ramp/ramp.mdl" );
		e0.SetPos( pos );
		e0.DrawShadow( true );
		e0.Spawn();
		e0.Activate();
		e0.SetAngles( ang );
		// if CPPI and IsValid(p) and e.CPPISetOwner then e:CPPISetOwner(p) end   (GAP: the prop protection owner is the engine layer's)
		RampClass = e0; // self.Ramp = e;  (self is the class table)
		var phys0 = e0.GetPhysicsObject();
		if ( phys0 != null && phys0.IsValid() )
		{
			phys0.EnableMotion( false );
		}
		var e = backing == null ? (StargateOrlin)ents.Create( "stargate_orlin" ) : GmodWorld.Current.Attach<StargateOrlin>( "stargate_orlin", backing ); // the engine entity of a spawned device stands for the scripted one
		if ( backing == null ) e.SetPos( pos );
		e.DrawShadow( true );
		if ( backing != null ) e.SpawnAngles = new Ang( 0, 0, 0 ); // children are made at the identity pose and rotated with the parent afterwards
		e.Spawn();
		e.Activate();
		e.SpawnAngles = null;
		e.SetPrivate( true );
		e.SetGateName( "Stargate Orlin" );
		e.SetGateGroup( "M@" );
		//e:SetGateAddress("ORLIN0")
		if ( backing == null ) e.SetAngles( ang ); // the pose of an attached gate is its engine entity's
		e.SetWire( "Dialing Mode", -1 );
		constraint.NoCollide( RampClass, e, 0, 0 );
		//timer.Simple(0.5,function()
		constraint.Weld( RampClass, e, 0, 0, 0, true );
		//end);
		var phys = e.GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.EnableMotion( true );
		}
		return e;
	}

	//################# @Llapp, sound file by Assassin21
	public void GateSound()
	{
		util.PrecacheSound( Sounds["Gate"] );
		ActiveSound = CreateSound( this, Sound( Sounds["Gate"] ) );
		ActiveSound!.Play();
		ActiveSound.ChangeVolume( 100, 0.1 );
	}

	//################# @Llapp
	public void IdleSound()
	{
		util.PrecacheSound( "stargate/supergate/chevron.mp3" );
		IdleSoundPatch = CreateSound( this, Sound( "stargate/supergate/chevron.mp3" ) );
	}

	//################# @Llapp
	public void Sparks()
	{
		var pos = new Vec3( 3.7, 0, 45 );
		var rand = math.random( 1, 7 );
		if ( rand == 1 )
		{
			pos = new Vec3( 3.7, 0, 45 );
		}
		else if ( rand == 2 )
		{
			pos = new Vec3( 3.7, 36.5, 26.5 );
		}
		else if ( rand == 3 )
		{
			pos = new Vec3( 3.7, 43, -14 );
		}
		else if ( rand == 4 )
		{
			pos = new Vec3( 3.7, 20.6, -40.5 );
		}
		else if ( rand == 5 )
		{
			pos = new Vec3( 3.7, -20, -40.5 );
		}
		else if ( rand == 6 )
		{
			pos = new Vec3( 3.7, -43, -14.5 );
		}
		else if ( rand == 7 )
		{
			pos = new Vec3( 3.7, -36.5, 26.1 );
		}
		var rang = math.random( -45, 45 );
		SparkEnt!.SetPos( LocalToWorld( pos ) );
		SparkEnt.SetAngles( GetAngles() + new Ang( rang, rang, 0 ) );
		SparkEnt.Fire( "SparkOnce", "", 0 );
		SparkEnt.Fire( "StartSpark", "", 0 );
	}

	//################# @Llapp
	public void LowThink()
	{
		var tim = CurTime();
		if ( IsOpen )
		{
			if ( GetNetworkedInt( "timer" ) == 0 )
			{
				SetNWInt( "timer", (int)math.Round( tim ) + 50 );
				SetNWInt( "closetimer", (int)math.Round( tim ) + 60 );
				DeactivateGate = true;
				GateActive = true;
				JammingGates( true );
			}
			if ( tim >= GetNWInt( "closetimer" ) )
			{
				JammingGates( false );
				AbortDialling();
			}
		}
		else
		{
			if ( DeactivateGate == true )
			{
				if ( GetNWInt( "deactivetimer" ) == 0 )
				{
					SetNWInt( "deactivetimer", (int)math.Round( tim ) + 60 );
					SetNWInt( "timer", 0 );
					SetNWInt( "closetimer", 0 );
					JammingGates( true );
					timer.Simple( 0.2, () =>
					{
						EmitSound( Sounds["Fail"], 90, math.random( 130, 150 ) );
					} );
				}
				if ( tim >= GetNWInt( "deactivetimer" ) )
				{
					DeactivateGate = false;
					SetNWInt( "deactivetimer", 0 );
					EmitSound( "weapons/staff_engage.mp3", 90, math.random( 230, 250 ) );
					JammingGates( false );
				}
			}
			if ( GateActive == true )
			{
				var ran = math.random( 0, 1 );
				if ( ran == 1 )
				{
					Sparks();
					timer.Simple( 0.1, () =>
					{
						if ( IsValid( SparkEnt ) )
						{
							SparkEnt!.Fire( "StopSpark", "", 0 );
						}
					} );
				}
				timer.Simple( 5, () =>
				{
					GateActive = false;
				} );
			}
		}
	}

	//################# @Llapp
	public override bool Think()
	{
		if ( !IsValid( this ) ) return false;

		var tim = CurTime();
		var number = 0;
		if ( Active )
		{
			if ( !IsOpen )
			{
				number = 20;
			}
			else if ( tim < GetNWInt( "timer" ) && IsOpen )
			{
				number = 100;
				if ( EHOpen == false )
				{
					timer.Simple( 2, () => { EHOpen = true; } );
				}
			}
			else if ( tim >= GetNWInt( "timer" ) && IsOpen )
			{
				number = 10;
			}
			SetNWBool( "smoke", true );
			SetSkin( 1 );
			for ( var i = 1; i <= 7; i++ )
			{
				SetNWBool( "chevron" + i, true );
			}
			for ( var i = 1; i <= 7; i++ )
			{
				if ( math.random( 1, number ) == number )
				{
					for ( var j = 1; j <= 7; j++ )
					{
						SetNWBool( "chevron" + j, false );
					}
					if ( EHOpen && IsValid( EventHorizon as Entity ) )
					{
						var target = IsValid( Target ); // local target = self.Target; if (!IsValid(target)) then target = false end
						SubFlicker( target, false, false, 0.3 );
					}
					Sparks();
					timer.Simple( 0.1, () =>
					{
						if ( !IsValid( this ) ) return;
						SetSkin( 0 );
						for ( var j = 1; j <= 7; j++ )
						{
							if ( IsValid( this ) )
							{
								SetNWBool( "chevron" + j, true );
								SparkEnt!.Fire( "StopSpark", "", 0 );
							}
						}
					} );
				}
			}
		}
		else
		{
			EHOpen = false;
			if ( ActiveSound != null )
			{
				ActiveSound.Stop();
			}
			SetNWBool( "smoke", false );
			for ( var i = 1; i <= 7; i++ )
			{
				SetSkin( 0 );
				SetNWBool( "chevron" + i, false );
				SparkEnt!.Fire( "StopSpark", "", 0 );
			}
		}
		LowThink();
		NextThink( CurTime() + 0.1 );
		return true;
	}

	//################# @Llapp
	public bool JammingGates( bool @bool )
	{
		if ( @bool == true )
		{
			if ( Jamming == false )
			{
				Jamming = true;
				for ( var i = 1; i <= 2; i++ )
				{
					StargateBase? gate = null;
					if ( i == 1 )
					{
						gate = this;
					}
					else if ( i == 2 )
					{
						if ( IsValid( Target ) )
						{
							gate = Target;
						}
						else
						{
							return false;
						}
					}
					// function DummyFunction(...) return false; end
					gate!.backups = new GateBackups();
					// gate.backups.AcceptInput = gate.AcceptInput; gate.AcceptInput = DummyFunction;  (no flag: stargate_base has no ENT:AcceptInput, see Dummy* of StargateBase)
					//gate.backups.Use = gate.Use;
					gate.DummyEmergencyShutdown = true; // gate.backups.EmergencyShutdown = gate.EmergencyShutdown; gate.EmergencyShutdown = DummyFunction;
					gate.DummyDeactivateStargate = true; // gate.backups.DeactivateStargate = gate.DeactivateStargate; gate.DeactivateStargate = DummyFunction;
					gate.DummyClose = true; // gate.backups.Close = gate.Close; gate.Close = DummyFunction;
					gate.DummyActivateStargate = true; // gate.backups.ActivateStargate = gate.ActivateStargate; gate.ActivateStargate = DummyFunction;
					gate.DummyOpen = true; // gate.backups.Open = gate.Open; gate.Open = DummyFunction;
					gate.backups.auto_close = gate.auto_close;
					gate.auto_close = false;
					gate.jammed = true;
				}
			}
		}
		else
		{
			if ( Jamming == true )
			{
				for ( var i = 1; i <= 2; i++ )
				{
					Jamming = false;
					StargateBase? gate = null;
					if ( i == 1 )
					{
						gate = this;
					}
					else if ( i == 2 )
					{
						if ( IsValid( Target ) )
						{
							gate = Target;
						}
						else
						{
							return false;
						}
					}
					// gate.AcceptInput = gate.backups.AcceptInput;
					//gate.Use = gate.backups.Use;
					gate!.DummyEmergencyShutdown = false; // gate.EmergencyShutdown = gate.backups.EmergencyShutdown;
					gate.DummyDeactivateStargate = false; // gate.DeactivateStargate = gate.backups.DeactivateStargate;
					gate.DummyClose = false; // gate.Close = gate.backups.Close;
					gate.DummyActivateStargate = false; // gate.ActivateStargate = gate.backups.ActivateStargate;
					gate.DummyOpen = false; // gate.Open = gate.backups.Open;
					gate.auto_close = gate.backups!.auto_close;
					gate.jammed = false;
				}
			}
		}
		return true; // the Lua function returns nothing on these paths
	}

	//################# @Llapp,aVoN
	public override void OnRemove()
	{
		StarGate.StopUpdateGateTemperatures( this );
		if ( timer.Exists( "LowPriorityThink" + EntIndex() ) ) timer.Remove( "LowPriorityThink" + EntIndex() );
		if ( timer.Exists( "ConvarsThink" + EntIndex() ) ) timer.Remove( "ConvarsThink" + EntIndex() );
		JammingGates( false );
		Close();
		StopActions();
		DHDDisable( 0 );
		if ( IsValid( Target ) )
		{
			if ( IsOpen )
			{
				Target!.DeactivateStargate( true );
			}
			else if ( Dialling )
			{
				Target!.EmergencyShutdown( true );
			}
		}
		if ( IsValid( Ramp ) )
		{
			Ramp!.Remove();
		}
		// if (self.HasRD) then StarGate.WireRD.OnRemove(self) end;   (GAP: no resource distribution, HasRD is false)
		RemoveGateFromList();
	}

	// self.Shutdown exists (stargate_base events.lua / lib.lua test it); the extra arguments the sequences pass are ignored by the Lua
	public override bool HasShutdown => true;
	public override void ShutdownGate( bool a, bool b ) => Shutdown();
	public void Shutdown() { } // Not needed but added for example. It is called at the end of ENT:Close or ENT.Sequence:DialFail

	public override void Open()
	{
		if ( DummyOpen ) return; // gate.Open = DummyFunction (JammingGates)
		var e = (IGateEventHorizon)ents.Create( "event_horizon" )!;
		var ee = (Entity)e;
		ee.SetPos( GetPos() );
		ee.SetAngles( GetAngles() );
		ee.SetParent( this );
		// Set another sound to the gate (must be done before spawning it)
		if ( Sounds != null && Sounds.TryGetValue( "Open", out var open ) )
		{
			e.Sounds["Open"] = open;
		}
		ee.Spawn();
		ee.Activate();
		if ( Outbound ) e.SetTarget( Target ); // We tell the Eventhorizon the GATE (not the EH of the gate) where to find the EH of this gate
		if ( IsValid( EventHorizon as Entity ) ) ( (Entity)EventHorizon! ).Remove(); // WORKAROUND for the EH-Stay bug: New EH's will definitely override the old!
		EventHorizon = e;
		constraint.NoCollide( ee, this, 0, 0 );
	}

	public override void DialGate( string address, bool mode = false )
	{
		if ( DeactivateGate ) return;
		var allow_override_dial = false;
		// Someone dials in. Are we getting dialled slowly? If yes, allow dialling out (and abort the dial-in)
		if ( !Outbound && !Active && IsValid( Target ) )
		{
			allow_override_dial = false;
		}
		// We can't dial again while we already dial!
		if ( !allow_override_dial && ( Dialling || IsOpen ) ) return;
		// if(not mode) then mode = true end;   (mode is not used afterwards)

		// I hope this fixes issues the EH staying open
		if ( IsValid( EventHorizon as Entity ) )
		{
			if ( IsOpen || Dialling ) return; // We are opened or dialling - Do not allow additional dialling.
			( (Entity)EventHorizon! ).Remove(); // Remove the EH. We neither are dialling, nor we are opened so it's a bug and the EH stood. Remove it now immediately!
		}
		// Do we override this dial-in?
		if ( allow_override_dial )
		{
			Target!.AbortDialling();
		}
		SetAddress( address );
		SetDialMode( false, true ); // mode
		StartDialling();
	}

	//#################  Use - Open the Dial Menu @aVoN
	public override void Use( Entity? p )
	{
		if ( Jamming ) return;
		if ( IsValid( p ) && p!.IsPlayer() )
		{
			if ( hook.Call( "StarGate.Player.CanDialGate", p, this ) is false ) return; // Not allowed to dial!
			var allowed = true;
			if ( hook.Call( "StarGate.Player.CanModifyGate", p, this ) is false )
			{
				allowed = false; // He is not allowed to modify stuff, so show him the normal dialling dialoge!
			}
			else if ( GateSpawnerProtected ) // It's a protected gate. Can this user change it?
			{
				var a = hook.Call( "StarGate.Player.CanModifyProtectedGate", p, this );
				if ( a == null ) allowed = p.IsAdmin() || game.SinglePlayer();
				else allowed = a is not false;
			}
			var candialg = GetConVar( "stargate_candial_groups_menu" ).GetBool();
			net.Start( "StarGate.VGUI.Menu" );
			net.WriteEntity( this );
			if ( allowed )
			{
				net.WriteInt( 4, 8 );
			}
			else
			{
				net.WriteInt( 2, 8 );
				net.WriteBit( candialg );
			}
			net.Send( p );
		}
	}

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();

		if ( IsValid( Ramp ) )
		{
			dupeInfo["Ramp"] = Ramp!.EntIndex();
		}

		duplicator.StoreEntityModifier( this, "SGOrlinDupeInfo", dupeInfo );
		StarGate.WireRD.PreEntityCopy( this );
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		var dupeInfo = (Dictionary<string, object?>)Ent.EntityMods["SGOrlinDupeInfo"]!;

		if ( dupeInfo.TryGetValue( "Ramp", out var ramp ) && ramp != null )
		{
			Ramp = ( (Dictionary<int, Entity>)CreatedEntities! )[(int)ramp];
		}
		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "stargate_orlin", StarGate.CAP_GmodDuplicator, "Data" ) end
	// -- GAP: the Gmod duplicator class registration is the engine layer's
}
