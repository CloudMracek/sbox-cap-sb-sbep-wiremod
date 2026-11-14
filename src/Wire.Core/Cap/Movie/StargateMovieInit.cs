using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Ramps;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Movie;

/*
	Stargate SENT for GarrysMod10
	Copyright (C) 2007  aVoN

	Movie Stargate for Garry's Mod
	File modified By AlexALX
	(c) 2010 by http://alex-php.net/
*/

/// <summary>lua/entities/stargate_movie/init.lua (server side of the Movie gate). See <see cref="StargateMovie"/> in StargateMovieShared.cs.</summary>
public partial class StargateMovie
{
	//################# HEADER #################
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end   (GAP: see MovieClasses.Register)
	// AddCSLuaFile("cl_init.lua"); AddCSLuaFile("shared.lua"); include("shared.lua"); include("modules/dialling.lua"); include("modules/wire_dial.lua");

	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	//################# Defines
	// Models
	public sealed class ModelsTable
	{
		public string Base = "models/Madman07/Stargate/base_movie.mdl";
		public string Ring = "models/Madman07/Stargate/ring_sg1.mdl";
		public string Chevron = "models/Madman07/Stargate/chevron.mdl";
		public string ChevronMovie = "models/Madman07/Stargate/chevron_movie.mdl";
	}
	public ModelsTable Models = new();

	// Sounds
	/// <summary>ENT.SoundsBak of init.lua. Sounds.Chevron is a table in the Lua: <see cref="SoundsBakChevron"/>.</summary>
	public Dictionary<string, string> SoundsBak = new()
	{
		["Open"] = Sound( "AlexALX/stargate/movie/open.mp3" ),
		["Travel"] = Sound( "stargate/gate_travel.mp3" ),
		["Close"] = Sound( "AlexALX/stargate/movie/close.mp3" ),
		["ChevronDHD"] = Sound( "stargate/chevron_dhd.mp3" ),
		["Inbound"] = Sound( "stargate/chevron_incoming.mp3" ),
		["Lock"] = Sound( "AlexALX/stargate/movie/lock.mp3" ),
		["LockDHD"] = Sound( "stargate/chevron_lock_dhd.mp3" ),
		["Fail"] = Sound( "stargate/dial_fail_nc.mp3" ),
		["Slow"] = Sound( "AlexALX/stargate/gate_roll_long.wav" ),
		["Chev9Dial"] = Sound( "stargate/universe/fail3.wav" ),
		["OnButtonLock"] = Sound( "stargate/stargate/dhd/dhd_usual_dial.wav" ),
	};
	/// <summary>ENT.SoundsBak.Chevron = {Sound("AlexALX/stargate/movie/locked.mp3"),Sound("AlexALX/stargate/movie/unlocked.mp3")}</summary>
	public string[] SoundsBakChevron = { Sound( "AlexALX/stargate/movie/locked.mp3" ), Sound( "AlexALX/stargate/movie/unlocked.mp3" ) };

	/// <summary>ENT.SoundsClassic of init.lua.</summary>
	public Dictionary<string, string> SoundsClassic = new()
	{
		["Open"] = Sound( "stargate/sg1/open.mp3" ),
		["Travel"] = Sound( "stargate/gate_travel.mp3" ),
		["Close"] = Sound( "stargate/gate_close.mp3" ),
		["ChevronDHD"] = Sound( "stargate/chevron_dhd.mp3" ),
		["Inbound"] = Sound( "stargate/chevron_incoming.mp3" ),
		["Lock"] = Sound( "stargate/chevron_lock.mp3" ),
		["LockDHD"] = Sound( "stargate/chevron_lock_dhd.mp3" ),
		["Fail"] = Sound( "stargate/dial_fail_sg1.mp3" ),
		["Fail_NC"] = Sound( "stargate/dial_fail_nc.mp3" ),
		["Slow"] = Sound( "AlexALX/stargate/gate_roll_long.wav" ),
		["Chev9Dial"] = Sound( "stargate/universe/fail3.wav" ),
		["OnButtonLock"] = Sound( "stargate/stargate/dhd/dhd_usual_dial.wav" ),
	};

	// ENT.Sounds = ENT.SoundsBak;   (stored on the gate by Initialize, before the base runs)

	public string[] SGCChevron =
	{
		Sound( "AlexALX/stargate/movie/sgc_chevron.mp3" ),
		Sound( "AlexALX/stargate/movie/sgc_chevron2.mp3" ),
	};

	public string[] SGCLock =
	{
		Sound( "stargate/sg1/lock.mp3" ),
		Sound( "stargate/sg1/lock_2.mp3" ),
		Sound( "stargate/sg1/lock_3.mp3" ),
	};

	public string[] ButtChevSounds =
	{
		Sound( "stargate/chevron/chev_usual_1.wav" ),
		Sound( "stargate/chevron/chev_usual_2.wav" ),
		Sound( "stargate/chevron/chev_usual_3.wav" ),
		Sound( "stargate/chevron/chev_usual_4.wav" ),
		Sound( "stargate/chevron/chev_usual_5.wav" ),
		Sound( "stargate/chevron/chev_usual_6.wav" ),
		Sound( "stargate/chevron/chev_usual_7.wav" ),
	};

	//################# Added by AlexALX

	// The keys of the Lua tables are numbers or strings; tonumber(symbol) or symbol is the same text, so they are kept as the one character text.
	public Dictionary<string, double> SymbolsLockGroup = new()
	{
		["?"] = 0, ["0"] = 9,
		["J"] = 18, ["K"] = 27,
		["N"] = 36, ["T"] = 45,
		["R"] = 54, ["3"] = 63,
		["M"] = 72, ["B"] = 81,
		["Z"] = 90, ["X"] = 99,
		["*"] = 108, // not exists on dhd
		["H"] = 117, ["6"] = 126,
		["9"] = 135, ["I"] = 144,
		["G"] = 153, ["P"] = 162,
		["L"] = 171, ["#"] = 180,
		["@"] = 189, ["Q"] = 198,
		["F"] = 207, ["S"] = 216,
		["1"] = 225, ["E"] = 234,
		["4"] = 243, ["A"] = 252,
		["U"] = 261, ["8"] = 270,
		["5"] = 279, ["O"] = 288,
		["C"] = 297, ["W"] = 306,
		["7"] = 315, ["2"] = 324,
		["Y"] = 333, ["V"] = 342,
		["D"] = 351,
	};

	public Dictionary<string, double> SymbolsLockConceptGroup = new()
	{
		["#"] = 0, ["0"] = 9,
		["J"] = 18, ["K"] = 27,
		["N"] = 36, ["T"] = 45,
		["R"] = 54, ["3"] = 63,
		["M"] = 72, ["B"] = 81,
		["Z"] = 90, ["X"] = 99,
		["*"] = 108, // not exists on dhd
		["H"] = 117, ["6"] = 126,
		["9"] = 135, ["I"] = 144,
		["G"] = 153, ["P"] = 162,
		["L"] = 171, ["?"] = 180,
		["@"] = 189, ["Q"] = 198,
		["F"] = 207, ["S"] = 216,
		["1"] = 225, ["E"] = 234,
		["4"] = 243, ["A"] = 252,
		["U"] = 261, ["8"] = 270,
		["5"] = 279, ["O"] = 288,
		["C"] = 297, ["W"] = 306,
		["7"] = 315, ["2"] = 324,
		["Y"] = 333, ["V"] = 342,
		["D"] = 351,
	};

	public Dictionary<string, double> SymbolsLockGalaxy = new()
	{
		["?"] = 0, ["!"] = 9,
		["J"] = 18, ["K"] = 27,
		["N"] = 36, ["T"] = 45,
		["R"] = 54, ["3"] = 63,
		["M"] = 72, ["B"] = 81,
		["Z"] = 90, ["X"] = 99,
		["*"] = 108, // not exists on dhd
		["H"] = 117, ["6"] = 126,
		["9"] = 135, ["I"] = 144,
		["G"] = 153, ["P"] = 162,
		["L"] = 171, ["#"] = 180,
		["@"] = 189, ["Q"] = 198,
		["F"] = 207, ["S"] = 216,
		["1"] = 225, ["E"] = 234,
		["4"] = 243, ["A"] = 252,
		["U"] = 261, ["8"] = 270,
		["5"] = 279, ["O"] = 288,
		["C"] = 297, ["W"] = 306,
		["7"] = 315, ["2"] = 324,
		["Y"] = 333, ["V"] = 342,
		["D"] = 351,
	};

	public Dictionary<string, double> SymbolsLockConceptGalaxy = new()
	{
		["#"] = 0, ["!"] = 9,
		["J"] = 18, ["K"] = 27,
		["N"] = 36, ["T"] = 45,
		["R"] = 54, ["3"] = 63,
		["M"] = 72, ["B"] = 81,
		["Z"] = 90, ["X"] = 99,
		["*"] = 108, // not exists on dhd
		["H"] = 117, ["6"] = 126,
		["9"] = 135, ["I"] = 144,
		["G"] = 153, ["P"] = 162,
		["L"] = 171, ["?"] = 180,
		["@"] = 189, ["Q"] = 198,
		["F"] = 207, ["S"] = 216,
		["1"] = 225, ["E"] = 234,
		["4"] = 243, ["A"] = 252,
		["U"] = 261, ["8"] = 270,
		["5"] = 279, ["O"] = 288,
		["C"] = 297, ["W"] = 306,
		["7"] = 315, ["2"] = 324,
		["Y"] = 333, ["V"] = 342,
		["D"] = 351,
	};

	/// <summary>self.SymbolsLock / self.SymbolsLockConcept (set by ChangeSystemType)</summary>
	public Dictionary<string, double> SymbolsLock = new(), SymbolsLockConcept = new();

	// self.Ring / self.Chevron / ... : the fields of the gate
	/// <summary>self.Ring: the func_rotating of AddRing (self.Ring.Moving and self.Ring.WireMoving are its fields).</summary>
	public FuncRotating? Ring;
	public string DiallingSymbol = "";
	/// <summary>self.DiallingChevron: "" (null) or the chevron number tonumber(chev) of SetDiallingSymbol.</summary>
	public int? DiallingChevron;
	public int RingSpeed;
	public int RingDir = -1;
	public bool IsConcept, RingInbound;
	/// <summary>self.RingSymbol7Chev</summary>
	public string RingSymbol7Chev = "";
	public bool ClassicMode, LightMode, ChevLight, Classic;
	public CSoundPatch? RingSound;
	double tickRateRelation;
	public double[] tickSlowDial = Array.Empty<double>(), tickSlowerDial = Array.Empty<double>();

	public override bool DhdRingWireMoving => Ring != null && Ring.WireMoving;

	protected override StargateSequence NewSequenceTable() => new MovieSequence( this );

	// The save vars of the duplicator (stargate_base PreEntityCopy / PostEntityPaste): the Lua fields live on the entity table, here they are the members.
	protected override bool TryGetSaveVar( string name, out object? value )
	{
		switch ( name )
		{
			case "RingInbound": value = RingInbound; return true;
			case "ChevLight": value = ChevLight; return true;
			case "Classic": value = Classic; return true;
		}
		return base.TryGetSaveVar( name, out value );
	}

	protected override bool TrySetSaveVar( string name, object? value )
	{
		switch ( name )
		{
			case "RingInbound": RingInbound = value is true; return true;
			case "ChevLight": ChevLight = value is true; return true;
			case "Classic": Classic = value is true; return true;
		}
		return base.TrySetSaveVar( name, value );
	}

	//################# SENT CODE ###############

	//################# Init @aVoN
	public override void Initialize()
	{
		Sounds = SoundsBak; // ENT.Sounds = ENT.SoundsBak;
		util.PrecacheModel( Models.Base );
		util.PrecacheModel( Models.Chevron );
		util.PrecacheModel( Models.Ring );
		util.PrecacheModel( Models.ChevronMovie );
		SetModel( Models.Base );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		base.Initialize(); // BaseClass Initialize call
		DiallingSymbol = "";
		DiallingChevron = null; // ""
		RingSymbol = "";
		RingSymbol7Chev = "";
		RingSpeed = 0;
		RingDir = -1;
		ClassicMode = false;
		LightMode = false;
		AddRing();
		AddChevron();
		IsConcept = false;
		RingInbound = false;
		ChevLight = false;
		Classic = false;
		hook.Add( "Tick", this, ( e, a ) => { RingTickMovie(); return null; } );

		// Cache for tickrate rate calculations, save some CPU time
		tickRateRelation = 66.666668156783 / ( 1 / engine.TickInterval() );
		tickSlowDial = tickRateCalc( 17, 0.4 );
		tickSlowerDial = tickRateCalc( 17, 2 );
	}

	public double[] tickRateCalc( double inBetween, double diff )
	{
		// Adjusting ranges to actually be big enough so it works with the set Tickrate.
		var n = inBetween + diff * tickRateRelation;
		var n2 = inBetween - diff * tickRateRelation;

		return new[] { n, n2 };
	}

	//#################  Called when stargate_group_system changed
	public override void ChangeSystemType( bool groupsystem, bool reload = false )
	{
		var delay = 3.5;
		if ( reload ) delay = 1.5;
		if ( groupsystem )
		{
			if ( GateSpawnerSpawned )
			{
				timer.Simple( delay, () =>
				{
					if ( IsValid( this ) )
						GateWireInputs( groupsystem );
				} );
				timer.Simple( 2.25, () =>
				{
					if ( IsValid( this ) )
					{
						GateWireOutputs( groupsystem );
						SetWire( "Dialing Mode", -1 );
						SetChevrons( 0, 0 );
					}
				} );
			}
			else
			{
				GateWireInputs( groupsystem );
				GateWireOutputs( groupsystem );
				SetWire( "Dialing Mode", -1 );
				SetChevrons( 0, 0 );
			}
			SymbolsLock = SymbolsLockGroup;
			SymbolsLockConcept = SymbolsLockConceptGroup;
			WireCharters = "A-Z0-9@#";
		}
		else
		{
			if ( GateSpawnerSpawned )
			{
				timer.Simple( delay, () =>
				{
					if ( IsValid( this ) )
						GateWireInputs( groupsystem );
				} );
				timer.Simple( 2.25, () =>
				{
					if ( IsValid( this ) )
					{
						GateWireOutputs( groupsystem );
						SetWire( "Dialing Mode", -1 );
						SetChevrons( 0, 0 );
					}
				} );
			}
			else
			{
				GateWireInputs( groupsystem );
				GateWireOutputs( groupsystem );
				SetWire( "Dialing Mode", -1 );
				SetChevrons( 0, 0 );
			}
			SymbolsLock = SymbolsLockGalaxy;
			SymbolsLockConcept = SymbolsLockConceptGalaxy;
			WireCharters = "A-Z1-9@#!";
			if ( GetGateAddress().Contains( '0' ) ) SetGateAddress( "" );
			else if ( GetGateAddress() != "" )
			{
				foreach ( var v in ents.FindByClass( "stargate_*" ) )
				{
					if ( this != v && v is StargateBase { IsStargate: true } sg && v.GetClass() != "stargate_supergate" && sg.GetGateAddress() != "" )
					{
						var address = GetGateAddress();
						var a = sg.GetGateAddress().Select( c => c.ToString() ).ToArray(); // string.Explode("", ...)
						if ( address.Contains( a[0] ) && address.Contains( a[1] ) && address.Contains( a[2] ) && address.Contains( a[3] ) && address.Contains( a[4] ) && address.Contains( a[5] ) ) SetGateAddress( "" );
					}
				}
			}
		}
		if ( reload )
			StarGate.ReloadSystem( groupsystem );
	}

	public override void GateWireInputs( bool groupsystem )
	{
		CreateWireInputs( "Dial Address", "Dial String [STRING]", "Dial Mode", "Start String Dial", "Close", "Disable Autoclose", "Transmit [STRING]", "Chevron Light", "Classic Mode", "Rotate Ring", "Ring Speed Mode", "Chevron Encode", "Chevrons Lock", "Encode Symbol [STRING]", "Lock Symbol [STRING]", "Activate chevron numbers [STRING]", "SGC Type", "Set Point of Origin", "Disable Menu", "Event Horizon Type [STRING]", "Event Horizon Color [VECTOR]" );
	}

	public override void GateWireOutputs( bool groupsystem )
	{
		CreateWireOutputs( "Active", "Open", "Inbound", "Chevron", "Chevron Locked", "Chevrons [STRING]", "Ring Symbol [STRING]", "Ring Rotation", "Ring Chev7 Symbol [STRING]", "Earth Point of Origin", "Dialing Address [STRING]", "Dialing Mode", "Dialing Symbol [STRING]", "Dialed Symbol [STRING]", "SGC Type", "Received [STRING]" );
	}

	public void WireOrigin()
	{
		if ( !Outbound && IsValid( Target ) )
			SetWire( "Earth Point of Origin", Target!.IsConceptDHD() );
		else
			SetWire( "Earth Point of Origin", IsConceptDHD() );
	}


	//################# Either allow the player to spawn this or not
	public static Entity? SpawnFunction( Entity p, TraceRes t )
	{
		if ( !t.Hit ) return null;
		var e = (StargateMovie)ents.Create( "stargate_movie" );
		e.SetPos( t.HitPos + new Vec3( 0, 0, 90 ) );
		e.Spawn();
		e.Activate();
		//################# Set correct angle for the spawned prop
		var ang = SourceMath.VectorAngles( p.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360
		e.SetAngles( ang );
		e.SetGateGroup( "M@" );
		e.SetLocale( true );
		e.CartersRamps( t ); // put gate on carters ramps @Llapp
		e.SetWire( "Dialing Mode", -1 );
		return e;
	}

	//################# Creates the ring for the gate @aVoN
	public void AddRing()
	{
		var pos = GetPos();
		var e = (FuncRotating)ents.Create( "func_rotating" );
		e.SetKeyValue( "spawnflags", 4 + 16 ); // rotate around x-axis
		e.SetKeyValue( "rendermode", 10 ); // dont draw,or the game crashes on touch
		e.SetKeyValue( "maxspeed", 30 );
		e.SetKeyValue( "friction", 100 );
		e.SetModel( Models.Ring ); // Dummy model, or the game crashes if you touch the func_rotating
		e.SetParent( this );
		e.SetPos( pos );
		e.Spawn();
		e.Activate();
		Ring = e;
		// self.Ring.Entity = e (the entity itself)
		SetNWEntity( "EntRing", e );
		//Spawn the "real" ring (model)
		var e2 = ents.Create( "prop_dynamic_override" );
		e2.SetModel( Models.Ring );
		e2.SetKeyValue( "solid", 0 );
		e2.SetPos( pos );
		e2.SetParent( Ring );
		e2.SetDerive( this ); // Derive Material/Color from "Parent"
		e2.DrawShadow( false );
		e2.Spawn();
		e2.Activate();
	}

	public void ActivateRingSound( double pitch )
	{
		util.PrecacheSound( Sounds["Slow"] );
		RingSound = CreateSound( this, Sounds["Slow"] );
		RingSound!.ChangePitch( pitch, 0 );
		RingSound.SetSoundLevel( 94 );
		RingSound.PlayEx( 1, pitch );
	}

	//################# Makes it rotate or stop @aVoN
	public override void ActivateRing( bool b = false ) => ActivateRing( b, false, null, false, null );

	/// <summary>ENT:ActivateRing(b,classic,loop,fast,dir): loop nil is null, fast nil is false, dir nil is null.</summary>
	public void ActivateRing( bool b, bool classic, bool? loop, bool fast = false, int? dir = null )
	{
		if ( !IsValid( Ring ) ) return;
		if ( b )
		{
			if ( !fast )
			{
				IsConcept = IsConceptDHD();
				SetWire( "Earth Point of Origin", IsConcept );
			}
			double pitch = 97;
			if ( loop != true )
			{
				Ring!.SetKeyValue( "maxspeed", 30 );
				Ring.SetKeyValue( "spawnflags", 4 + 16 );
				//self.Ring.Moving = true;
			}
			else
			{
				Ring!.SetKeyValue( "spawnflags", 4 );
				if ( RingSpeed == 1 )
				{
					Ring.SetKeyValue( "maxspeed", 30 );
				}
				else if ( RingSpeed == 2 )
				{
					Ring.SetKeyValue( "maxspeed", 45 );
					pitch = 102;
				}
				else if ( RingSpeed == 3 )
				{
					Ring.SetKeyValue( "maxspeed", 60 );
					pitch = 106;
				}
				else if ( RingSpeed == -1 )
				{
					Ring.SetKeyValue( "maxspeed", 7.5 );
					pitch = 93;
				}
				else
				{
					Ring.SetKeyValue( "maxspeed", 15 );
					pitch = 95;
				}
			}
			ActivateRingSound( pitch );
			if ( dir == null || RingDir != dir )
			{
				if ( RingDir == 1 ) RingDir = -1; else RingDir = 1;
				Ring.Fire( "Reverse", "", 0 ); // Reverse direction first
			}
			Ring.Fire( "start", "", 0 );
			SetWire( "Ring Rotation", RingDir );
			if ( loop == true || loop == null )
				Ring.WireMoving = true;
		}
		else
		{
			if ( RingSound != null && loop != true )
			{
				RingSound.Stop();
				SetWire( "Ring Rotation", 0 );
			}
			Ring!.Fire( "stop", "", 0 );
			Ring.Moving = false;
			Ring.WireMoving = false;
			WireEncodeSymbol = "";
			WireLockSymbol = "";
			SetNWBool( "ActRotRingL", false );
		}
	}

	public void SetRingMoving()
	{
		if ( IsValid( Ring ) )
			Ring!.Moving = true;
	}

	public void StopRingSound()
	{
		if ( RingSound != null )
		{
			RingSound.Stop();
			SetWire( "Ring Rotation", 0 );
		}
	}

	// Damn, I spent the whole day and night for calculating this formula.
	public bool StopFormula( double? y, double? x, double n, double n2 )
	{
		if ( y == null || x == null ) return false;
		var stop = false;
		double b, c;
		if ( RingDir == -1 )
		{
			if ( x < n )
			{
				b = 360 - ( n - x.Value );
				if ( x < n2 )
				{
					c = 360 - ( n2 - x.Value );
					if ( y >= b && y <= c ) { stop = true; }
				}
				else
				{
					c = x.Value - n2;
					if ( y >= b && c <= y ) { stop = true; }
				}
			}
			else
			{
				b = x.Value - n;
				c = x.Value - n2;
				if ( y >= b && y <= c ) { stop = true; }
			}
		}
		else if ( RingDir == 1 )
		{
			// local b   (a fresh local in the Lua; b is assigned in every branch below)
			if ( x >= ( 360 - n ) )
			{
				b = ( x.Value + n ) - 360;
				if ( x >= ( 360 - n2 ) )
				{
					c = ( x.Value + n2 ) - 360;
					if ( y <= b && y >= c ) { stop = true; }
				}
				else
				{
					c = x.Value + n2;
					if ( y <= b && c >= y ) { stop = true; }
				}
			}
			else
			{
				b = x.Value + n;
				c = x.Value + n2;
				if ( y <= b && y >= c ) { stop = true; }
			}
		}
		return stop;
	}

	/// <summary>symbols[tonumber(symbol) or symbol]: nil in Lua when the symbol is not on the ring.</summary>
	static double? SymAngle( Dictionary<string, double> symbols, string symbol ) => symbols.TryGetValue( symbol, out var v ) ? v : null;

	/// <summary>The chevron offset of the ring tick: need = need - (40*chevron) (sign -1) or angle2 = angle2 + (40*chevron) (sign +1); 0 when the chevron is not one of the listed.</summary>
	static double ChevOffset( double chevron )
	{
		if ( chevron <= 3 ) return 40 * chevron;
		else if ( chevron >= 4 && chevron < 7 ) return 40 * ( chevron + 2 );
		else if ( chevron == 8 ) return 40 * 4;
		else if ( chevron == 9 ) return 40 * 5;
		return 0;
	}

	//################# Think function added by AlexALX
	public void RingTickMovie()
	{
		//for _,self in pairs(ents.FindByClass("stargate_movie")) do
		if ( IsValid( Ring ) )
		{
			if ( Outbound && Ring!.Moving && DiallingSymbol != "" && DiallingChevron != null )
			{
				var angle = math.NormalizeAngle( Ring.GetLocalAngles().R ) + 3;
				var isconcept = IsConcept;
				if ( angle < 0 ) angle = angle + 360;
				var angle2 = angle;
				var symbols = SymbolsLock;
				if ( isconcept ) symbols = SymbolsLockConcept;
				var need = SymAngle( symbols, DiallingSymbol );
				if ( need == null ) { AbortDialling(); Ring.Moving = false; }
				else
				{
					need = need + 3;
					double chevron = DiallingChevron.Value;
					need = need - ChevOffset( chevron );
					if ( need < 0 ) need = need + 360;
					var stop = StopFormula( angle, need, tickSlowDial[0], tickSlowDial[1] ); //(angle >= need-0.3 and angle <= need+0.3);
					if ( stop && !Shutingdown )
					{
						ActivateRing( false, false, true );
						DHDSetAllBusy();
						Ring.Moving = false;
						PauseActions( true );
					}
					angle2 = angle2 + ChevOffset( chevron );
					if ( angle2 >= 360 ) angle2 = angle2 - 360;
					var reset = true;
					var reset2 = true;
					foreach ( var (k, v0) in symbols )
					{
						var v = v0 + 3;
						var symbol = StopFormula( angle2, v, tickSlowerDial[0], tickSlowerDial[1] );
						if ( symbol )
						{
							SetWire( "Ring Symbol", k ); // Wire
							RingSymbol = k;
							reset = false;
						}
						var symbol2 = StopFormula( angle, v, tickSlowerDial[0], tickSlowerDial[1] );
						if ( symbol2 )
						{
							SetWire( "Ring Chev7 Symbol", k ); // Wire
							RingSymbol7Chev = k;
							reset2 = false;
						}
					}
					if ( reset && RingSymbol != "" )
					{
						SetWire( "Ring Symbol", "" ); // Wire
						RingSymbol = "";
					}
					if ( reset2 && RingSymbol7Chev != "" )
					{
						SetWire( "Ring Chev7 Symbol", "" ); // Wire
						RingSymbol7Chev = "";
					}
				}
			}
			if ( Ring!.WireMoving && ( WireEncodeSymbol != "" || WireLockSymbol != "" ) )
			{
				var angle = math.NormalizeAngle( Ring.GetLocalAngles().R ); //+3;
				var isconcept = IsConcept;
				if ( angle < 0 ) angle = angle + 360;
				var angle2 = angle;
				var symbols = SymbolsLock;
				if ( isconcept ) symbols = SymbolsLockConcept;
				var nsym = WireEncodeSymbol;
				var @lock = false;
				if ( WireLockSymbol != "" ) { nsym = WireLockSymbol; @lock = true; }
				var need = SymAngle( symbols, nsym );
				if ( need == null ) { AbortDialling(); Ring.Moving = false; }
				else
				{
					//need = need+3;
					double chevron = 1;
					if ( DiallingChevron != null )
					{
						if ( Outbound && Ring.Moving )
							chevron = DiallingChevron.Value;
						else
							chevron = DiallingChevron.Value + 1;
					}
					if ( chevron == 7 ) chevron = 8;
					if ( @lock ) chevron = 7;
					need = need - ChevOffset( chevron );
					if ( need < 0 ) need = need + 360;
					if ( @lock )
					{
						var stop = StopFormula( angle2, need, tickSlowDial[0], tickSlowDial[1] ); //(angle >= need-0.3 and angle <= need+0.3);
						if ( stop && !Shutingdown )
						{
							ActivateRing( false, false, true );
							SetNWBool( "ActRotRingL", false );
							Ring.WireMoving = false;
							BlockWire( true );
							WireEncodeSymbol = "";
							WireLockSymbol = "";
							timer.Simple( 1, () =>
							{
								if ( IsValid( this ) )
									Chevron7Lock();
							} );
						}
					}
					else
					{
						var stop = StopFormula( angle, need, tickSlowDial[0], tickSlowDial[1] ); //(angle >= need-0.3 and angle <= need+0.3);
						if ( stop && !Shutingdown )
						{
							ActivateRing( false, false, true );
							SetNWBool( "ActRotRingL", false );
							Ring.WireMoving = false;
							BlockWire( true );
							WireEncodeSymbol = "";
							WireLockSymbol = "";
							timer.Simple( 1, () =>
							{
								if ( IsValid( this ) )
									EncodeChevron();
							} );
						}
					}
					angle2 = angle2 + ChevOffset( chevron );
					if ( angle2 >= 360 ) angle2 = angle2 - 360;
					var reset = true;
					var reset2 = true;
					foreach ( var (k, v) in symbols )
					{
						//v = v+3;
						var symbol = StopFormula( angle2, v, tickSlowerDial[0], tickSlowerDial[1] );
						if ( symbol )
						{
							SetWire( "Ring Symbol", k ); // Wire
							RingSymbol = k;
							reset = false;
						}
						var symbol2 = StopFormula( angle, v, tickSlowerDial[0], tickSlowerDial[1] );
						if ( symbol2 )
						{
							SetWire( "Ring Chev7 Symbol", k ); // Wire
							RingSymbol7Chev = k;
							reset2 = false;
						}
					}
					if ( reset && RingSymbol != "" )
					{
						SetWire( "Ring Symbol", "" ); // Wire
						RingSymbol = "";
					}
					if ( reset2 && RingSymbol7Chev != "" )
					{
						SetWire( "Ring Chev7 Symbol", "" ); // Wire
						RingSymbol7Chev = "";
					}
				}
			}
			else if ( Ring.WireMoving )
			{
				var angle = math.NormalizeAngle( Ring.GetLocalAngles().R ) + 3;
				var isconcept = IsConcept;
				if ( angle < 0 ) angle = angle + 360;
				var angle2 = angle;
				double chevron = 1;
				if ( DiallingChevron != null )
				{
					if ( Outbound && Ring.Moving )
						chevron = DiallingChevron.Value;
					else
						chevron = DiallingChevron.Value + 1;
				}
				if ( chevron == 7 ) chevron = 8;
				angle2 = angle2 + ChevOffset( chevron );
				if ( angle2 >= 360 ) angle2 = angle2 - 360;
				var reset = true;
				var reset2 = true;
				var symbols = SymbolsLock;
				if ( isconcept ) symbols = SymbolsLockConcept;
				foreach ( var (k, v0) in symbols )
				{
					// special fix for 360/0 symbol, still might not work right on lower tickrates
					var v = v0 + 3;

					var wiredial = tickRateCalc( v, 2 );
					var symbol = ( angle >= wiredial[1] && angle <= wiredial[0] );
					if ( symbol )
					{
						SetWire( "Ring Chev7 Symbol", k ); // Wire
						RingSymbol7Chev = k;
						reset = false;
					}

					var symbol2 = ( angle2 >= wiredial[1] && angle2 <= wiredial[0] );
					if ( symbol2 )
					{
						SetWire( "Ring Symbol", k ); // Wire
						RingSymbol = k;
						reset2 = false;
					}
				}
				if ( reset && RingSymbol7Chev != "" )
				{
					SetWire( "Ring Chev7 Symbol", "" ); // Wire
					RingSymbol7Chev = "";
				}
				if ( reset2 && RingSymbol != "" )
				{
					SetWire( "Ring Symbol", "" ); // Wire
					RingSymbol = "";
				}
			}
		}
		//end
	}
	//hook.Add("Tick", "RingTick Movie", RingTickMovie);

	public void SetDiallingSymbol( string? symbol, int? chev )
	{
		if ( symbol != null && chev != null )
		{
			DiallingSymbol = symbol;
			DiallingChevron = chev;
		}
	}

	//################# Adds all chevrons @aVoN
	public void AddChevron()
	{
		Chevron = new Entity?[10];
		var pos = GetPos();
		var angForw = SourceMath.AngleVectors( GetAngles() ).Up; // Angle:Up()
		var ang = GetAngles();
		for ( var i = 1; i <= 9; i++ )
		{
			var e = ents.Create( "prop_dynamic_override" );
			if ( i == 9 ) e.SetModel( Models.ChevronMovie );
			else e.SetModel( Models.Chevron );
			e.SetParent( this );
			e.SetDerive( this ); // Derive Material/Color from "Parent"
			e.DrawShadow( false );
			e.SetPos( pos );
			var a = angForw * ( i * 40 );
			e.SetAngles( ang - new Ang( a.X, a.Y, a.Z ) );
			e.Spawn();
			e.Activate();
			if ( i >= 6 ) Chevron[i - 2] = e;
			else if ( i <= 3 ) Chevron[i] = e;
			else if ( i == 4 || i == 5 ) Chevron[i + 4] = e;
			e.SetDerive( this ); // Derive Material/Color from "Parent"
			if ( i == 9 )
				e.Fire( "skin", 2 );
			else
				e.Fire( "skin", 6 );
		}
	}

	static double N( object? v ) => v switch { double d => d, int i => i, bool b => b ? 1 : 0, string s => tonumber( s ) ?? 0, _ => 0 };

	//################# Wire input @aVoN / AlexALX
	public override void TriggerInput( string k, object? v, bool mobile, Entity? mdhd, bool ignore = false )
	{
		TriggerInputDefault( k, v, mobile, mdhd );
		if ( k == "Rotate Ring" && !Active && ( !NewActive || WireManualDial ) && !WireBlock )
		{
			if ( N( v ) >= 1 )
			{
				if ( IsValid( Ring ) && !Ring!.WireMoving && ( CheckEnergy( true, true ) || WireManualDial ) )
				{
					int? dir = null;
					if ( N( v ) == 2 ) dir = 1; else if ( N( v ) >= 3 ) dir = -1;
					ActivateRing( true, false, true, false, dir );
					SetNWBool( "ActRotRingL", true );
				}
			}
			else
			{
				ActivateRing( false, false, false );
				SetNWBool( "ActRotRingL", false );
			}
		}
		else if ( k == "Chevron Encode" && !Active && ( !NewActive || WireManualDial ) && !WireBlock )
		{
			if ( N( v ) >= 1 )
				EncodeChevron();
		}
		else if ( k == "Chevrons Lock" && !Active && ( !NewActive || WireManualDial ) && !WireBlock )
		{
			if ( N( v ) >= 1 )
			{
				RingSymbol = RingSymbol7Chev;
				Chevron7Lock();
			}
		}
		else if ( k == "Ring Speed Mode" && !Active && ( !NewActive || WireManualDial ) )
		{
			if ( N( v ) == 1 )
			{
				RingSpeed = 1;
				if ( !NewActive || WireManualDial )
				{
					Ring!.SetKeyValue( "maxspeed", 30 );
					if ( Ring.WireMoving ) Ring.Fire( "start", "", 0 );
					if ( RingSound != null ) RingSound.ChangePitch( 97, 0 );
				}
			}
			else if ( N( v ) == 2 )
			{
				RingSpeed = 2;
				if ( !NewActive || WireManualDial )
				{
					Ring!.SetKeyValue( "maxspeed", 45 );
					if ( Ring.WireMoving ) Ring.Fire( "start", "", 0 );
					if ( RingSound != null ) RingSound.ChangePitch( 102, 0 );
				}
			}
			else if ( N( v ) >= 3 )
			{
				RingSpeed = 3;
				if ( !NewActive || WireManualDial )
				{
					Ring!.SetKeyValue( "maxspeed", 60 );
					if ( Ring.WireMoving ) Ring.Fire( "start", "", 0 );
					if ( RingSound != null ) RingSound.ChangePitch( 106 );
				}
			}
			else if ( N( v ) <= -1 )
			{
				RingSpeed = -1;
				if ( !NewActive || WireManualDial )
				{
					Ring!.SetKeyValue( "maxspeed", 7.5 );
					if ( Ring.WireMoving ) Ring.Fire( "start", "", 0 );
					if ( RingSound != null ) RingSound.ChangePitch( 93, 0 );
				}
			}
			else
			{
				RingSpeed = 0;
				if ( !NewActive || WireManualDial )
				{
					Ring!.SetKeyValue( "maxspeed", 15 );
					if ( Ring.WireMoving ) Ring.Fire( "start", "", 0 );
					if ( RingSound != null ) RingSound.ChangePitch( 95, 0 );
				}
			}
		}
		else if ( k == "Activate chevron numbers" && !NewActive && !WireManualDial )
		{
			var vs = v as string ?? "";
			if ( vs != "" && CheckEnergy( true, true ) )
			{
				var chevs = TrimExplodeChars( System.Text.RegularExpressions.Regex.Replace( vs, "[^0-9]", "" ) );
				var sound = true;
				var act = false;
				var action = Sequence.New();
				for ( var i = 1; i <= 9; i++ )
				{
					var ci = i;
					if ( ci <= chevs.Count && tonumber( chevs[ci - 1] ) >= 1 )
					{
						if ( tonumber( chevs[ci - 1] ) >= 2 ) sound = false;
						if ( Classic || ChevLight )
						{
							ActivateChevronLight( ci, true );
						}
						if ( !Classic )
						{
							ActivateChevron( ci, true );
							sound = false;
						}
						action.Add( Act.Of( () => SetChevrons( ci, 1 ), 0.01 ) ); // Wire;
						act = true;
					}
					else
					{
						ActivateChevron( ci, false );
						action.Add( Act.Of( () => SetChevrons( ci, 0 ), 0.01 ) ); // Wire;
					}
				}
				RunActions( action );
				if ( vs != "000000000" )
					SetNWBool( "ActChevronsL", true );
				else
					SetNWBool( "ActChevronsL", false );
				if ( sound && act ) ChevronSound( 7, true, true, false, true, true );
			}
			else
			{
				for ( var i = 1; i <= 9; i++ )
				{
					ActivateChevron( i );
					SetChevrons( 0, 0 );
				}
				SetNWBool( "ActChevronsL", false );
			}
		}
		else if ( k == "SGC Type" )
		{
			if ( N( v ) >= 1 )
			{
				RingInbound = true;
				SetNWBool( "ActSGCT", true );
				SetWire( "SGC Type", true );
			}
			else
			{
				RingInbound = false;
				SetNWBool( "ActSGCT", false );
				SetWire( "SGC Type", false );
			}
		}
		else if ( k == "Chevron Light" )
		{
			if ( N( v ) >= 1 )
			{
				ChevLight = true;
				SetNWBool( "ActMChevL", true );
			}
			else
			{
				ChevLight = false;
				SetNWBool( "ActMChevL", false );
			}
		}
		else if ( k == "Classic Mode" )
		{
			if ( N( v ) >= 1 )
			{
				Classic = true;
				SetNWBool( "ActMCl", true );
			}
			else
			{
				Classic = false;
				SetNWBool( "ActMCl", false );
			}
			if ( !Active && ( !NewActive || WireManualDial ) )
				ApplyClassic();
		}
		else if ( k == "Encode Symbol" && !Active && ( !NewActive || WireManualDial ) && !WireBlock )
		{
			if ( v is string vs && vs != "" && vs.Length == 1 && !Ring!.WireMoving )
			{
				if ( GetWire( "Chevron", 0, true ) == 0 )
				{
					WireManualDial = true;
					var action = Sequence.New();
					action = Sequence.SeqFirstActivation();
					RunActions( action );
				}
				Ring.WireMoving = true;
				ActivateRing( true );
				SetNWBool( "ActRotRingL", true );
				WireEncodeSymbol = vs;
				SetWire( "Dialing Symbol", vs );
			}
		}
		else if ( k == "Lock Symbol" && !Active && ( !NewActive || WireManualDial ) && !WireBlock )
		{
			if ( v is string vs && vs != "" && vs.Length == 1 && !Ring!.WireMoving )
			{
				if ( GetWire( "Chevron", 0, true ) == 0 )
				{
					WireManualDial = true;
					var action = Sequence.New();
					action = Sequence.SeqFirstActivation();
					RunActions( action );
				}
				Ring.WireMoving = true;
				SetNWBool( "ActRotRingL", true );
				ActivateRing( true );
				WireLockSymbol = vs;
				SetWire( "Dialing Symbol", vs );
			}
		}
	}

	//#################  When getting removed..
	public override void OnRemove()
	{
		StarGate.StopUpdateGateTemperatures( this );
		if ( timer.Exists( "LowPriorityThink" + EntIndex() ) ) timer.Remove( "LowPriorityThink" + EntIndex() );
		if ( timer.Exists( "ConvarsThink" + EntIndex() ) ) timer.Remove( "ConvarsThink" + EntIndex() );
		Close(); // Close the horizon
		StopActions(); // Stop all actions and sounds
		DHDDisable( 0 ); // Shutdown near DHD's
		if ( RingSound != null )
			RingSound.Stop();
		if ( IsValid( Target ) )
		{
			if ( IsOpen )
				Target!.DeactivateStargate( true );
			else if ( Dialling )
				Target!.EmergencyShutdown( true );
		}
		// if (self.HasRD) then StarGate.WireRD.OnRemove(self) end;   (GAP: no resource distribution, HasRD is false)
		RemoveGateFromList();
	}

	//################# Activates or deactivates a chevron @aVoN
	public override void ActivateChevron( int chev = 0, bool b = false ) => ActivateChevron( chev, b, false, false );

	/// <summary>ENT:ActivateChevron(chev,b,inbound,nosound)</summary>
	public void ActivateChevron( int chev, bool b, bool inbound, bool nosound )
	{
		if ( Chevron == null ) return;
		if ( chev >= 0 && chev < Chevron.Length && Chevron[chev] != null )
		{
			if ( b && Chevron[chev]!.GetNetworkedString( "ChevAnim" ) != "chevlocked" )
			{
				if ( !IsValid( Chevron[chev] ) )
				{
					Sparks( chev );
					timer.Simple( 0.1, () =>
					{
						SparkEnt!.Fire( "StopSpark", "", 0 );
					} );
					return;
				}
				Chevron[chev]!.Fire( "SetAnimation", "Lock", 0 );
				Chevron[chev]!.SetNetworkedString( "ChevAnim", "chevlocked" );
				if ( !nosound ) ChevronSound( chev, true, inbound, false );
			}
			else if ( !b && Chevron[chev]!.GetNWString( "ChevAnim" ) == "chevlocked" )
			{
				Chevron[chev]!.Fire( "SetAnimation", "UnLock", 0 );
				Chevron[chev]!.SetNWString( "ChevAnim", "chevunlocked" );
				if ( !nosound ) ChevronSound( chev, true, false, true );
			}
			if ( !b )
				ActivateChevronLight( chev, false );
		}
	}

	public void ActivateChevronLight( int chev, bool b )
	{
		if ( Chevron == null ) return;
		if ( chev >= 0 && chev < Chevron.Length && Chevron[chev] != null )
		{
			if ( b )
			{
				if ( IsValid( Chevron[chev] ) )
				{
					Chevron[chev]!.Fire( "skin", 1 );
					SetNWBool( "chevron" + chev, true ); // Dynamic light of the chevron
				}
				else
				{
					Sparks( chev );
					timer.Simple( 0.1, () =>
					{
						SparkEnt!.Fire( "StopSpark", "", 0 );
					} );
				}
			}
			else
			{
				if ( chev == 7 )
					Chevron[chev]!.Fire( "skin", 2 );
				else
					Chevron[chev]!.Fire( "skin", 6 );
				SetNWBool( "chevron" + chev, false ); // Dynamic light of the chevron
			}
		}
	}

	//################# Makes chevrons go up and down @aVoN
	public void ChevronAnimation( int chev, bool classic )
	{
		if ( !IsValid( Chevron[chev] ) )
		{
			Sparks( chev );
			timer.Simple( 0.1, () =>
			{
				SparkEnt!.Fire( "StopSpark", "", 0 );
			} );
			//self:AbortDialling();
			return;
		}
		if ( classic )
		{
			if ( RingInbound )
				Chevron[chev]!.Fire( "SetAnimation", "LockUnlock", 0.4 );
			else
				Chevron[chev]!.Fire( "SetAnimation", "LockUnlockLong", 0 );
		}
		else
			Chevron[chev]!.Fire( "SetAnimation", "LockUnlockMovie", 0 );
	}

	//################# Chevron locking sound? @aVoN
	public void ChevronSound( int chev, bool fast = false, bool inbound = false, bool b = false, bool classic = false, bool wire = false )
	{
		if ( !IsValid( Chevron[chev] ) ) return;
		var snd = SoundsBakChevron[0]; // Fast dial with DHD
		if ( classic )
			snd = SoundsClassic["ChevronDHD"];
		// Manual slowdial
		if ( !fast )
		{
			if ( classic )
			{
				if ( RingInbound )
					snd = SGCChevron[math.random( 1, 2 ) - 1];
				else
					snd = SoundsClassic["Lock"];
			}
			else
				snd = SoundsBak["Lock"];
		}
		// Inbound dial
		if ( inbound && classic )
			snd = SoundsClassic["Inbound"];
		if ( b == true && !classic )
			snd = SoundsBakChevron[1];
		if ( chev == 7 && !inbound && classic )
			snd = SoundsClassic["Lock"];
		if ( classic && RingInbound )
		{
			if ( chev == 7 && !wire )
				snd = SGCLock[math.random( 1, 3 ) - 1];
			else if ( inbound )
				snd = ButtChevSounds[math.random( 1, 7 ) - 1];
		}
		EmitSound( snd, 90, math.random( 97, 104 ) );
	}

	// self.Shutdown exists (stargate_base events.lua / lib.lua test it); the extra arguments the sequences pass are ignored by the Lua
	public override bool HasShutdown => true;
	public override void ShutdownGate( bool a, bool b ) => Shutdown();
	public void Shutdown() // It is called at the end of ENT:Close or ENT.Sequence:DialFail
	{
		DiallingSymbol = "";
		DiallingChevron = null; // ""
		RingSymbol = "";
		RingSymbol7Chev = "";
		WireDialledAddress = new();
		WireManualDial = false;
		WireEncodeSymbol = "";
		WireLockSymbol = "";
		WireBlock = false;
		if ( IsValid( this ) )
		{
			SetNWBool( "ActChevronsL", false );
			SetNWBool( "ActRotRingL", false );
			SetWire( "Ring Symbol", "" ); // Wire
			SetWire( "Ring Chev7 Symbol", "" ); // Wire
			ApplyClassic();
		}
	}

	public void ApplyClassic()
	{
		if ( Classic )
		{
			Sounds = SoundsClassic;
			EventHorizonData = EventHorizonDataClassic;
			EventHorizonKawoosh = "sg1";
		}
		else
		{
			Sounds = SoundsBak;
			EventHorizonData = EventHorizonDataBak;
			EventHorizonKawoosh = "movie";
		}
	}

	public override void DialFailSound()
	{
		if ( Classic )
		{
			if ( Sounds.TryGetValue( "Fail_NC", out var nc ) && GetWire( "Chevron", 0, true ) == 0 )
				EmitSound( nc, 90, math.random( 90, 92 ) );
			else
				EmitSound( Sounds["Fail"], 90, math.random( 95, 105 ) );
		}
		else
			EmitSound( Sounds["Fail"], 90, math.random( 87, 88 ) );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "stargate_movie", StarGate.CAP_GmodDuplicator, "Data" ) end   (the duplicator of the shim: see StargateBase PreEntityCopy)
}
