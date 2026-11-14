using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Ramps;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Infinity;

/*
	Stargate SENT for GarrysMod10
	Copyright (C) 2007  aVoN
*/

/// <summary>lua/entities/stargate_infinity/init.lua (server side of the SG1 gate). See <see cref="StargateInfinity"/> in StargateInfinityShared.cs.</summary>
public partial class StargateInfinity
{
	//################# HEADER #################
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end   (GAP: see InfinityClasses.Register)
	// AddCSLuaFile("cl_init.lua"); AddCSLuaFile("shared.lua"); include("shared.lua"); include("modules/dialling.lua"); include("modules/wire_dial.lua");

	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	//################# Defines
	// Models
	public sealed class ModelsTable
	{
		public string Base = "models/Madman07/Stargate/base.mdl";
		public string Ring = "models/Madman07/Stargate/ring_sg1.mdl";
		public string Chevron = "models/Madman07/Stargate/chevron.mdl";
	}
	public ModelsTable Models = new();

	// Sounds
	/// <summary>ENT.Sounds of init.lua (stored on the gate by <see cref="Initialize"/>, before the base runs). Sounds.Chevron is a table in the Lua: <see cref="SoundsChevron"/>.</summary>
	static Dictionary<string, string> SoundsTable() => new()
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
	/// <summary>ENT.Sounds.Chevron = {Sound("stargate/chevron.mp3"),Sound("stargate/chevron2.mp3")}</summary>
	public string[] SoundsChevron = { Sound( "stargate/chevron.mp3" ), Sound( "stargate/chevron2.mp3" ) };

	public string[] SGCChevron =
	{
		Sound( "stargate/sgc_chevron.mp3" ),
		Sound( "stargate/sgc_chevron2.mp3" ),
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
	public int RingSpeed;
	public int RingDir = -1;
	public bool IsConcept, RingInbound;
	public CSoundPatch? RingSound;
	double tickRateRelation;
	public double[] tickSlowDial = Array.Empty<double>(), tickSlowerDial = Array.Empty<double>();

	public override bool DhdRingWireMoving => Ring != null && Ring.WireMoving;

	protected override StargateSequence NewSequenceTable() => new InfinitySequence( this );

	// The save vars of the duplicator (stargate_base PreEntityCopy / PostEntityPaste): the Lua fields live on the entity table, here they are the members.
	protected override bool TryGetSaveVar( string name, out object? value )
	{
		switch ( name )
		{
			case "RingInbound": value = RingInbound; return true;
			case "Chev9Special": value = Chev9Special; return true;
		}
		return base.TryGetSaveVar( name, out value );
	}

	protected override bool TrySetSaveVar( string name, object? value )
	{
		switch ( name )
		{
			case "RingInbound": RingInbound = value is true; return true;
			case "Chev9Special": Chev9Special = value is true; return true;
		}
		return base.TrySetSaveVar( name, value );
	}

	//################# SENT CODE ###############

	//################# Init @aVoN
	public override void Initialize()
	{
		Sounds = SoundsTable();
		util.PrecacheModel( Models.Base );
		util.PrecacheModel( Models.Chevron );
		util.PrecacheModel( Models.Ring );
		SetModel( Models.Base );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		Fire( "skin", 1 );
		base.Initialize(); // BaseClass Initialize call
		DiallingSymbol = "";
		RingSymbol = "";
		RingSpeed = 0;
		RingDir = -1;
		AddRing();
		AddChevron();
		IsConcept = false;
		RingInbound = false;
		hook.Add( "Tick", this, ( e, a ) => { RingTickInfinity(); return null; } );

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
		CreateWireInputs( "Dial Address", "Dial String [STRING]", "Dial Mode", "Start String Dial", "Close", "Disable Autoclose", "Transmit [STRING]", "Rotate Ring", "Ring Speed Mode", "Chevron Encode", "Chevron 7 Lock", "Encode Symbol [STRING]", "Lock Symbol [STRING]", "Activate chevron numbers [STRING]", "SGC Type", "9 Chevron Mode", "Set Point of Origin", "Disable Menu", "Event Horizon Type [STRING]", "Event Horizon Color [VECTOR]" );
	}

	public override void GateWireOutputs( bool groupsystem )
	{
		CreateWireOutputs( "Active", "Open", "Inbound", "Chevron", "Chevron Locked", "Chevrons [STRING]", "Ring Symbol [STRING]", "Ring Rotation", "Earth Point of Origin", "Dialing Address [STRING]", "Dialing Mode", "Dialing Symbol [STRING]", "Dialed Symbol [STRING]", "SGC Type", "9 Chevron Mode", "Received [STRING]" );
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
		var e = (StargateInfinity)ents.Create( "stargate_infinity" );
		e.SetPos( t.HitPos + new Vec3( 0, 0, 90 ) );
		e.Spawn();
		e.Activate();
		//################# Set correct angle for the spawned prop
		var ang = SourceMath.VectorAngles( p.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360
		e.SetAngles( ang );
		e.SetGateGroup( "M@" );
		e.SetLocale( true );
		e.CartersRamps( t );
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
		e2.Fire( "skin", 1 );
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
	public override void ActivateRing( bool b = false ) => ActivateRing( b, null, false, null );

	/// <summary>ENT:ActivateRing(b,loop,fast,dir): loop nil is null, fast nil is false, dir nil is null.</summary>
	public void ActivateRing( bool b, bool? loop, bool fast = false, int? dir = null )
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
					//self.LockValues = {18.9,14.9};
				}
				else if ( RingSpeed == 2 )
				{
					Ring.SetKeyValue( "maxspeed", 45 );
					pitch = 102;
					//self.LockValues = {29.2,27.8};
				}
				else if ( RingSpeed == 3 )
				{
					Ring.SetKeyValue( "maxspeed", 60 );
					pitch = 106;
					//self.LockValues = {34.6,33.3};
				}
				else if ( RingSpeed == -1 )
				{
					Ring.SetKeyValue( "maxspeed", 7.5 );
					pitch = 93;
					//self.LockValues = {5.2,3.2};
				}
				else
				{
					Ring.SetKeyValue( "maxspeed", 15 );
					pitch = 95;
					//self.LockValues = {10.8,7.8};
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
			//local keys = self.Ring:GetKeyValues();
			Ring!.Fire( "stop", "", 0 );
			Ring.Moving = false;
			Ring.WireMoving = false;
			WireEncodeSymbol = "";
			WireLockSymbol = "";
			SetNWBool( "ActRotRingL", false );
			/*
			local angle = tonumber(math.NormalizeAngle(self.Ring.Entity:GetLocalAngles().r));
			timer.Simple(2.0,function()
				print(tonumber(math.NormalizeAngle(self.Ring.Entity:GetLocalAngles().r)) - angle);
			end)
			*/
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

	//################# Think function added by AlexALX
	public void RingTickInfinity()
	{
		//for k,self in pairs(ents.FindByClass("stargate_infinity")) do
		if ( IsValid( Ring ) )
		{
			if ( Outbound && Ring!.Moving && DiallingSymbol != "" )
			{
				var angle = math.NormalizeAngle( Ring.GetLocalAngles().R ) + 3;
				var isconcept = IsConcept;
				if ( angle < 0 ) angle = angle + 360;
				var symbols = SymbolsLock;
				if ( isconcept ) symbols = SymbolsLockConcept;
				var need = SymAngle( symbols, DiallingSymbol );
				if ( need == null ) { AbortDialling(); Ring.Moving = false; }
				else
				{
					need = need + 3;
					var stop = StopFormula( angle, need, tickSlowDial[0], tickSlowDial[1] ); //(angle >= need-0.3 and angle <= need+0.3);
					if ( stop && !Shutingdown )
					{
						ActivateRing( false, true );
						DHDSetAllBusy();
						Ring.Moving = false;
						PauseActions( true );
					}
					var reset = true;
					foreach ( var (k, v0) in symbols )
					{
						var v = v0 + 3;
						var symbol = StopFormula( angle, v, tickSlowerDial[0], tickSlowerDial[1] );
						if ( symbol )
						{
							SetWire( "Ring Symbol", k ); // Wire
							RingSymbol = k;
							reset = false;
						}
					}
					if ( reset && RingSymbol != "" )
					{
						SetWire( "Ring Symbol", "" ); // Wire
						RingSymbol = "";
					}
				}
			}
			if ( Ring!.WireMoving && ( WireEncodeSymbol != "" || WireLockSymbol != "" ) )
			{
				var angle = math.NormalizeAngle( Ring.GetLocalAngles().R ); //+3;
				var isconcept = IsConcept;
				if ( angle < 0 ) angle = angle + 360;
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
					var stop = StopFormula( angle, need, tickSlowDial[0], tickSlowDial[1] ); //(angle >= need-0.3 and angle <= need+0.3);
					if ( stop && !Shutingdown )
					{
						ActivateRing( false, true );
						SetNWBool( "ActRotRingL", false );
						Ring.WireMoving = false;
						BlockWire( true );
						WireEncodeSymbol = "";
						WireLockSymbol = "";
						timer.Simple( 0.87, () =>
						{
							if ( IsValid( this ) )
							{
								if ( @lock )
									Chevron7Lock();
								else
									EncodeChevron();
							}
						} );
					}
					var reset = true;
					foreach ( var (k, v) in symbols )
					{
						//v = v+3;
						var symbol = StopFormula( angle, v, tickSlowerDial[0], tickSlowerDial[1] );
						if ( symbol )
						{
							SetWire( "Ring Symbol", k ); // Wire
							RingSymbol = k;
							reset = false;
						}
					}
					if ( reset && RingSymbol != "" )
					{
						SetWire( "Ring Symbol", "" ); // Wire
						RingSymbol = "";
					}
				}
			}
			else if ( Ring.WireMoving )
			{
				var angle = math.NormalizeAngle( Ring.GetLocalAngles().R ) + 3;
				var isconcept = IsConcept;
				if ( angle < 0 ) angle = angle + 360;
				var reset = true;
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
						SetWire( "Ring Symbol", k ); // Wire
						RingSymbol = k;
						reset = false;
					}
				}
				if ( reset && RingSymbol != "" )
				{
					SetWire( "Ring Symbol", "" ); // Wire
					RingSymbol = "";
				}
			}
		}
		//end
	}
	//hook.Add("Tick", "RingTick SG1", RingTickInfinity);

	public void SetDiallingSymbol( string? symbol )
	{
		if ( symbol != null )
			DiallingSymbol = symbol;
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
			e.SetModel( Models.Chevron );
			e.SetParent( this );
			e.SetDerive( this ); // Derive Material/Color from "Parent"
			e.DrawShadow( false );
			e.SetPos( pos );
			var a = angForw * ( i * 40 );
			e.SetAngles( ang - new Ang( a.X, a.Y, a.Z ) );
			e.Spawn();
			e.Activate();
			e.Fire( "skin", 4 );
			if ( i >= 6 ) Chevron[i - 2] = e;
			else if ( i <= 3 ) Chevron[i] = e;
			else if ( i == 4 || i == 5 ) Chevron[i + 4] = e;
			e.SetDerive( this ); // Derive Material/Color from "Parent"
		}
	}

	static double N( object? v ) => v switch { double d => d, int i => i, bool b => b ? 1 : 0, string s => tonumber( s ) ?? 0, _ => 0 };

	//################# Wire input @aVoN / AlexALX
	public override void TriggerInput( string k, object? v, bool mobile, Entity? mdhd, bool ignore = false )
	{
		TriggerInputDefault( k, v, mobile, mdhd );
		if ( k == "Activate chevron numbers" && !NewActive && !WireManualDial )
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
						ActivateChevron( ci, true );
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
				if ( sound && act ) ChevronSound( 7, true, true, true );
			}
			else
			{
				for ( var i = 1; i <= 9; i++ )
				{
					ActivateChevron( i, false );
					SetChevrons( 0, 0 );
				}
				SetNWBool( "ActChevronsL", false );
			}
		}
		else if ( k == "Rotate Ring" && !Active && ( !NewActive || WireManualDial ) && !WireBlock )
		{
			if ( N( v ) >= 1 )
			{
				if ( IsValid( Ring ) && !Ring!.WireMoving && ( CheckEnergy( true, true ) || WireManualDial ) )
				{
					int? dir = null;
					if ( N( v ) == 2 ) dir = 1; else if ( N( v ) >= 3 ) dir = -1;
					ActivateRing( true, true, false, dir );
					SetNWBool( "ActRotRingL", true );
				}
			}
			else
			{
				ActivateRing( false );
				SetNWBool( "ActRotRingL", false );
			}
		}
		else if ( k == "Chevron Encode" && !Active && ( !NewActive || WireManualDial ) && !WireBlock )
		{
			if ( N( v ) >= 1 )
				EncodeChevron();
		}
		else if ( k == "Chevron 7 Lock" && !Active && ( !NewActive || WireManualDial ) && !WireBlock )
		{
			if ( N( v ) >= 1 )
				Chevron7Lock();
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
					if ( RingSound != null ) RingSound.ChangePitch( 106, 0 );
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
		else if ( k == "9 Chevron Mode" )
		{
			Chev9Special = util.tobool( v );
			SetNWBool( "Chev9Special", util.tobool( v ) );
			SetWire( "9 Chevron Mode", Chev9Special );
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
	public override void ActivateChevron( int chev = 0, bool b = false )
	{
		if ( Chevron == null ) return;
		if ( Chev9Special )
			chev = Chev9Spec( chev );
		if ( chev >= 0 && chev < Chevron.Length && Chevron[chev] != null )
		{
			if ( b )
			{
				if ( IsValid( Chevron[chev] ) )
				{
					Chevron[chev]!.Fire( "skin", 5 );
					SetNetworkedBool( "chevron" + chev, true ); // Dynamic light of the chevron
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
				Chevron[chev]!.Fire( "skin", 4 );
				SetNWBool( "chevron" + chev, false ); // Dynamic light of the chevron
			}
		}
	}

	//################# Makes chevron 7 go up and down @aVoN
	public void Chevron7Animation( bool nodelay = false, bool inbound = false )
	{
		if ( !IsValid( Chevron[7] ) )
		{
			Sparks( 7 );
			timer.Simple( 0.1, () =>
			{
				SparkEnt!.Fire( "StopSpark", "", 0 );
			} );
			AbortDialling();
			return;
		}
		// Up and down animation
		var delay = 0.4;
		if ( RingInbound ) nodelay = false;
		if ( nodelay ) delay = 0;
		if ( nodelay )
			Chevron[7]!.Fire( "SetAnimation", "LockUnlockLong", delay );
		else
			Chevron[7]!.Fire( "SetAnimation", "LockUnlock", delay );
	}

	//################# Chevron locking sound? @aVoN
	public void ChevronSound( int chev, bool fast = false, bool inbound = false, bool wire = false )
	{
		if ( fast && !IsValid( Chevron[chev] ) ) return;
		if ( !fast && !IsValid( Chevron[7] ) ) return;
		var snd = Sounds["ChevronDHD"]; // Fast dial with DHD
		// Manual slowdial
		if ( !fast )
		{
			if ( RingInbound )
				snd = SGCChevron[math.random( 1, 2 ) - 1];
			else
				snd = SoundsChevron[math.random( 1, 2 ) - 1];
		}
		// Inbound dial
		if ( inbound )
			snd = Sounds["Inbound"];
		if ( chev == 7 && !inbound )
		{
			snd = Sounds["Lock"];
			if ( fast )
			{
				//	snd = self.Sounds.LockDHD; -- Seems like I haven used that in REALLY really earlier times. Not needed anymore!
			}
		}
		if ( RingInbound )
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
		RingSymbol = "";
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
		}
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "stargate_infinity", StarGate.CAP_GmodDuplicator, "Data" ) end   (the duplicator of the shim: see StargateBase PreEntityCopy)
}
