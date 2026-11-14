using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Wire.Cap.Ramps;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Universe;

/*
	Stargate Universe for GarrysMod10
	Copyright (C) 2011  Llapp
	Edited by AlexALX
*/

/// <summary>lua/entities/stargate_universe/init.lua (server side of the Universe gate). See <see cref="StargateUniverse"/> in StargateUniverseShared.cs.</summary>
public partial class StargateUniverse
{
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("base")) then return end   (GAP: see UniverseClasses.Register)
	// AddCSLuaFile("cl_init.lua"); AddCSLuaFile("shared.lua"); include("shared.lua"); include("modules/dialling.lua"); include("modules/wire_dial.lua");

	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public sealed class ModelsTable
	{
		public string Base = "models/The_Sniper_9/Universe/Stargate/universegate.mdl";
		public string Ring = "models/Iziraider/ring/ring.mdl";
		public string Chevrons = "models/The_Sniper_9/Universe/Stargate/universechevrons.mdl";
		public string Symbol = "models/The_Sniper_9/Universe/Stargate/symbolon.mdl";
	}
	public ModelsTable Models = new();

	/// <summary>ENT.Sounds of init.lua (stored on the gate by <see cref="Initialize"/>, before the base runs).</summary>
	static Dictionary<string, string> SoundsTable() => new()
	{
		["Open"] = Sound( "stargate/universe/gate_open.mp3" ),
		["Travel"] = Sound( "stargate/gate_travel.mp3" ),
		["Close"] = Sound( "stargate/universe/gate_close.mp3" ),
		["ChevronDHD"] = Sound( "stargate/universe/chevron.mp3" ),
		["Inbound"] = Sound( "stargate/universe/chevron.mp3" ),
		["Lock"] = Sound( "stargate/universe/chevron_lock.mp3" ),
		["LockDHD"] = Sound( "stargate/universe/chevron.mp3" ),
		["Chevron"] = Sound( "stargate/universe/chevlocked.wav" ),
		["Fail"] = Sound( "stargate/universe/fail3.wav" ),
		["Activate"] = Sound( "stargate/universe/Stargate Begin Roll.mp3" ),
		["GateRoll"] = Sound( "stargate/universe/Long_Gate_Roll.wav" ),
		["StopRoll"] = Sound( "stargate/universe/Chevron2.mp3" ),
		["EndRoll"] = Sound( "stargate/universe/endroll.mp3" ),
	};

	public sealed class MatsTable
	{
		public string Off = "The_Sniper_9/Universe/Stargate/UniverseChevronOff.vmt";
		public string On = "The_Sniper_9/Universe/Stargate/UniverseChevronOn.vmt";
	}
	public MatsTable Mats = new();

	public sealed class MatsSymbTable
	{
		public string Off = "the_sniper_9/universe/stargate/symbols.vmt";
		public string On = "the_sniper_9/universe/stargate/symbolson.vmt";
		public WireColor ColOff = Color( 70, 70, 70 );
	}
	public MatsSymbTable MatsSymb = new();

	//################# Added by AlexALX

	// The keys of the Lua tables are numbers or strings; tonumber(symbol) or symbol is the same text, so they are kept as the one character text.
	public Dictionary<string, int[]> SymbolsLockGroup = new()
	{
		["Z"] = new[] { 8, 1 },
		["B"] = new[] { 16, 2 },
		["9"] = new[] { 24, 3 },
		["J"] = new[] { 32, 4 },
		["Q"] = new[] { 48, 6 },
		["N"] = new[] { 56, 7 },
		["L"] = new[] { 64, 8 },
		["M"] = new[] { 72, 9 },
		["V"] = new[] { 88, 11 },
		["K"] = new[] { 96, 12 },
		["O"] = new[] { 104, 13 },
		["6"] = new[] { 112, 14 },
		["D"] = new[] { 128, 16 },
		["C"] = new[] { 136, 17 },
		["W"] = new[] { 144, 18 },
		["Y"] = new[] { 152, 19 },
		["#"] = new[] { 168, 21 },
		["R"] = new[] { 176, 22 },
		["@"] = new[] { 184, 23 },
		["S"] = new[] { 192, 24 },
		["8"] = new[] { 208, 26 },
		["A"] = new[] { 216, 27 },
		["P"] = new[] { 224, 28 },
		["U"] = new[] { 232, 29 },
		["T"] = new[] { 248, 31 },
		["7"] = new[] { 256, 32 },
		["H"] = new[] { 264, 33 },
		["5"] = new[] { 272, 34 },
		["4"] = new[] { 288, 36 },
		["I"] = new[] { 296, 37 },
		["G"] = new[] { 304, 38 },
		["0"] = new[] { 312, 39 },
		["1"] = new[] { 328, 41 },
		["2"] = new[] { 336, 42 },
		["E"] = new[] { 344, 43 },
		["3"] = new[] { 352, 44 },

		// not visible on model
		["F"] = new[] { 80, 10 },
		["X"] = new[] { 280, 35 },
	};

	public Dictionary<string, int[]> SymbolsLockGalaxy = new()
	{
		["Z"] = new[] { 8, 1 },
		["B"] = new[] { 16, 2 },
		["9"] = new[] { 24, 3 },
		["J"] = new[] { 32, 4 },
		["Q"] = new[] { 48, 6 },
		["N"] = new[] { 56, 7 },
		["L"] = new[] { 64, 8 },
		["M"] = new[] { 72, 9 },
		["V"] = new[] { 88, 11 },
		["K"] = new[] { 96, 12 },
		["O"] = new[] { 104, 13 },
		["6"] = new[] { 112, 14 },
		["D"] = new[] { 128, 16 },
		["C"] = new[] { 136, 17 },
		["W"] = new[] { 144, 18 },
		["Y"] = new[] { 152, 19 },
		["#"] = new[] { 168, 21 },
		["R"] = new[] { 176, 22 },
		["@"] = new[] { 184, 23 },
		["S"] = new[] { 192, 24 },
		["8"] = new[] { 208, 26 },
		["A"] = new[] { 216, 27 },
		["P"] = new[] { 224, 28 },
		["U"] = new[] { 232, 29 },
		["T"] = new[] { 248, 31 },
		["7"] = new[] { 256, 32 },
		["H"] = new[] { 264, 33 },
		["5"] = new[] { 272, 34 },
		["4"] = new[] { 288, 36 },
		["I"] = new[] { 296, 37 },
		["G"] = new[] { 304, 38 },
		["!"] = new[] { 312, 39 },
		["1"] = new[] { 328, 41 },
		["2"] = new[] { 336, 42 },
		["E"] = new[] { 344, 43 },
		["3"] = new[] { 352, 44 },

		// not visible on model
		["F"] = new[] { 80, 10 },
		["X"] = new[] { 280, 35 },
	};

	/// <summary>self.SymbolsLock (set by ChangeSystemType)</summary>
	public Dictionary<string, int[]> SymbolsLock = new();

	/// <summary>self.SymbolsLock[tonumber(symbol) or symbol]: nil in Lua when the symbol is not on the gate (indexing it then is an error in the Lua).</summary>
	public int[] SymLock( string symbol )
	{
		if ( !SymbolsLock.TryGetValue( symbol, out var v ) ) throw new InvalidOperationException( "attempt to index a nil value (SymbolsLock[" + symbol + "])" );
		return v;
	}

	// self.Gate / self.Chevron / self.Symbols ... : the fields of the gate
	public Entity? Gate;
	public new Entity? Chevron; // self.Chevron is the single chevron entity here, the table of chevrons in stargate_base
	public Entity?[] Symbols = new Entity?[46];
	public double[] ColR = new double[46], ColG = new double[46], ColB = new double[46], ColA = new double[46];
	public Ang AngGate;
	public bool Speed;
	public int InboundSymbols, SpinSpeed;
	public bool Stop, PlaySp, SpinBack, StopRollSP, WireSpinSpeed, ActSymSound, WireSpinDir;
	public double Speroll;
	public string DiallingSymbol = "";
	public WireColor? BeforeCloakColor;
	public CSoundPatch? ActivateSound, StopRollS, RollSound;
	double tickRateRelation;
	public double[] tickSlowDial = Array.Empty<double>(), tickSlowerDial = Array.Empty<double>(), tickWireSlowDial = Array.Empty<double>(), tickWireSlowerDial = Array.Empty<double>();

	/// <summary>self.Gate.Moving: a field the Lua puts on the prop entity of the ring.</summary>
	public bool GateMoving
	{
		get => Gate != null && Gate["Moving"] is true;
		set { if ( Gate != null ) Gate["Moving"] = value; }
	}

	public override bool DhdStop => Stop;
	public override bool DhdGateMoving => GateMoving;

	protected override StargateSequence NewSequenceTable() => new UniverseSequence( this );
	/// <summary>self.Sequence of the Universe gate: ENT.Sequence of dialling.lua.</summary>
	public UniverseSequence Seq => (UniverseSequence)Sequence;

	//--################# SENT CODE ###############

	public override void Initialize()
	{
		Sounds = SoundsTable();
		SetModel( Models.Base );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetRenderMode( RENDERMODE_TRANSALPHA );
		SetColor( Color( 0, 0, 0, 1 ) ); //this make the entity invisible but alpha must be 1 for dynamic lights!
		DeriveIgnoreParent = true;
		base.Initialize(); // BaseClass Initialize call
		AddModels();
		Speed = false;
		AddSymbols();
		InboundSymbols = 0;
		SpinSpeed = 0;
		Stop = false;
		PlaySp = false;
		Speroll = 0;
		DiallingSymbol = "";
		RingSymbol = "";
		SpinBack = false;
		StopRollSP = false;
		WireSpin = false;
		WireSpinSpeed = false;
		ActSymSound = false;
		WireSpinDir = false;

		hook.Add( "StarGate.Cloacking.BeforeCloak", this, ( e, a ) => { BeforeCloak( a[0] as Entity, a[1] as Entity ); return null; } );
		hook.Add( "StarGate.Cloacking.AfterUnCloak", this, ( e, a ) => { AfterUnCloak( a[0] as Entity, a[1] as Entity ); return null; } );

		hook.Add( "Tick", this, ( e, a ) => { RingTickUniverse(); return null; } );

		// Cache for tickrate rate calculations, save some CPU time
		tickRateRelation = 66.666668156783 / ( 1 / engine.TickInterval() );
		tickSlowDial = tickRateCalc( 12.125, 0.8 );
		tickSlowerDial = tickRateCalc( 12.125, 1.5 );
		tickWireSlowDial = tickRateCalc( 24.5, 1 );
		tickWireSlowerDial = tickRateCalc( 24.5, 1.5 );
	}

	public double[] tickRateCalc( double inBetween, double diff )
	{
		// Adjusting ranges to actually be big enough so it works with the set Tickrate.
		var n = inBetween + diff * tickRateRelation;
		var n2 = inBetween - diff * tickRateRelation;

		return new[] { n, n2 };
	}

	public void BeforeCloak( Entity? entity, Entity? cloacking_device )
	{
		if ( entity!.GetClass() == "stargate_universe" )
			BeforeCloakColor = Gate!.GetColor();
	}

	public void AfterUnCloak( Entity? entity, Entity? cloacking_device )
	{
		if ( entity!.GetClass() == "stargate_universe" )
			SetColor( BeforeCloakColor ?? Color( 255, 255, 255, 1 ) );
	}

	//#################  Called when stargate_group_system changed
	public override void ChangeSystemType( bool groupsystem, bool reload = false )
	{
		var delay = 4.5;
		if ( reload ) delay = 2.5;
		if ( groupsystem )
		{
			if ( GateSpawnerSpawned )
			{
				timer.Simple( delay, () =>
				{
					if ( IsValid( this ) )
						GateWireInputs( groupsystem );
				} );
				timer.Simple( 2, () =>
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
				timer.Simple( 2, () =>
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
		CreateWireInputs( "Dial Address", "Dial String [STRING]", "Dial Mode", "Start String Dial", "Close", "Disable Autoclose", "Transmit [STRING]", "Rotate Ring", "Ring Speed Mode", "Encode Symbol", "Symbols Lock", "Force Encode Symbol [STRING]", "Force Lock Symbol [STRING]", "Inbound Symbols", "Activate Chevrons", "Activate All Symbols", "Activate Symbols [STRING]", "Activate Symbols Sound", "Disable Menu", "Event Horizon Type [STRING]", "Event Horizon Color [VECTOR]" );
	}

	public override void GateWireOutputs( bool groupsystem )
	{
		CreateWireOutputs( "Active", "Open", "Inbound", "Chevron", "Chevron Locked", "Ring Symbol [STRING]", "Ring Rotation", "Dialing Address [STRING]", "Dialing Mode", "Dialing Symbol [STRING]", "Dialed Symbol [STRING]", "Received [STRING]" );
	}

	public static Entity? SpawnFunction( Entity p, TraceRes t )
	{
		if ( !t.Hit ) return null;
		var ang = SourceMath.VectorAngles( p.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360
		var pos = t.HitPos + new Vec3( 0, 0, 90 );
		var e = (StargateUniverse)ents.Create( "stargate_universe" );
		e.SetPos( pos );
		e.DrawShadow( false );
		e.Spawn();
		e.Activate();
		e.SetAngles( ang );
		e.SetGateGroup( "U@#" );
		e.SetLocale( true );
		e.CartersRamps( t ); // put gate on carters ramps
		e.SetWire( "Dialing Mode", -1 );
		return e;
	}

	public Entity AddModels()
	{
		var pos = GetPos();
		var e2 = ents.Create( "prop_dynamic_override" );
		e2.SetModel( Models.Base );
		e2.SetKeyValue( "solid", 0 );
		e2.SetPos( pos );
		e2.SetParent( this );
		e2.DrawShadow( true );
		e2.SetDerive( this );
		e2.Spawn();
		e2.Activate();
		Gate = e2;
		// self.Gate.Entity = e2 (the entity itself)
		GateMoving = false;
		SetNWEntity( "EntRing", e2 );
		AngGate = Gate.GetAngles();
		var e3 = ents.Create( "prop_dynamic_override" );
		e3.SetModel( Models.Chevrons );
		e3.SetKeyValue( "solid", 0 );
		e3.SetPos( pos );
		e3.SetParent( Gate );
		e3.DrawShadow( true );
		e3.SetDerive( this );
		e3.Spawn();
		e3.Activate();
		Chevron = e3;
		return e2;
	}

	public void AddSymbols()
	{
		Symbols = new Entity?[46];
		ColR = new double[46];
		ColG = new double[46];
		ColB = new double[46];
		ColA = new double[46];
		var pos = Gate!.GetPos() + Gate.GetForward() * 0.05;
		var angForw = SourceMath.AngleVectors( Gate.GetAngles() ).Up; // Angle:Up()
		var ang = Gate.GetAngles();
		for ( var i = 1; i <= 45; i++ )
		{
			var e = ents.Create( "prop_dynamic_override" );
			e.SetModel( Models.Symbol );
			e.SetKeyValue( "solid", 0 );
			e.SetParent( Gate );
			e.SetMaterial( MatsSymb.Off );
			//e:SetDerive(self.Gate); -- Derive Material/Color from "Parent"
			e.DrawShadow( false );
			e.SetDerive( this );
			e.SetPos( pos );
			var a = angForw * ( i * 8 );
			e.SetAngles( ang - new Ang( a.X, a.Y, a.Z ) );
			e.Spawn();
			e.Activate();
			Symbols[i] = e;
			var color = e.GetColor();
			ColR[i] = color.R;
			ColG[i] = color.G;
			ColB[i] = color.B;
			ColA[i] = color.A;
			e.SetColor( MatsSymb.ColOff );
		}
	}

	public override void DeriveOnSetColor( WireColor color )
	{
		base.DeriveOnSetColor( color );
		if ( Chevron == null ) return;
		var coloff = MatsSymb.ColOff;
		var colon = Color( 255, 255, 255 );
		if ( Chevron.GetColor() != Color( 255, 255, 255 ) )
		{
			coloff = Chevron.GetColor();
			colon = Chevron.GetColor();
			coloff = coloff with { R = coloff.R * ( MatsSymb.ColOff.R / 255 ) };
			coloff = coloff with { G = coloff.G * ( MatsSymb.ColOff.R / 255 ) };
			coloff = coloff with { B = coloff.B * ( MatsSymb.ColOff.R / 255 ) };
		}

		for ( var i = 1; i <= 45; i++ )
		{
			var On = Symbols[i]!.GetMaterial() == MatsSymb.On;
			if ( On )
				Symbols[i]!.SetColor( colon );
			else
				Symbols[i]!.SetColor( coloff );
		}
	}

	//############### Change the Universe Symbol Skin
	public void ChangeSkin( int skin, bool inbound = false, string? symbol = null )
	{
		// if(skin)then  (a number is always true in Lua)
		if ( IsValid( this ) )
		{
			if ( skin > 1 && symbol != null && symbol != "" && ( !inbound || InboundSymbols == 1 ) )
			{
				var i = SymLock( symbol )[1]; //self.SymbolPositions[skin-1];
				//self.Symbols[i]:SetColor(Color(self.ColR[i],self.ColG[i],self.ColB[i],self.ColA[i]));
				var col = Color( 255, 255, 255 );
				if ( Chevron!.GetColor() != Color( 255, 255, 255 ) )
					col = Chevron.GetColor();
				Symbols[i]!.SetColor( col );
				Symbols[i]!.SetMaterial( MatsSymb.On );
			}
			else if ( skin == 0 )
			{
				for ( var i = 1; i <= 45; i++ )
				{
					var c = Symbols[i]!.GetColor();
					var col = MatsSymb.ColOff;
					if ( Chevron!.GetColor() != Color( 255, 255, 255 ) )
					{
						col = Chevron.GetColor();
						col = col with { R = col.R * ( MatsSymb.ColOff.R / 255 ) };
						col = col with { G = col.G * ( MatsSymb.ColOff.R / 255 ) };
						col = col with { B = col.B * ( MatsSymb.ColOff.R / 255 ) };
					}
					if ( ColA[i] == c.A )
					{
						//self.Symbols[i]:SetColor(self.MatsSymb.ColOff);
						Symbols[i]!.SetColor( col );
						Symbols[i]!.SetMaterial( MatsSymb.Off );
					}
				}
				Chevron!.SetMaterial( Mats.Off );
			}
			else if ( skin == 1 )
				Chevron!.SetMaterial( Mats.On );
		}
	}

	//############# Activate/Deactivate all symbols by AlexALX
	public void ActivateSymbols( bool deactivate = false, string? syms = null )
	{
		if ( !IsValid( this ) ) return;
		if ( syms != null && syms != "" )
		{
			var s = Regex.Replace( syms, "[^" + WireCharters + "]", "" ).Select( c => c.ToString() ).ToList(); // :TrimExplode("")
			for ( var i = 1; i <= 45; i++ )
			{
				Symbols[i]!.SetColor( MatsSymb.ColOff );
				Symbols[i]!.SetMaterial( MatsSymb.Off );
			}
			var s2 = "";

			var col = Color( 255, 255, 255 ); //Color(self.ColR[i],self.ColG[i],self.ColB[i],self.ColA[i])
			if ( Chevron!.GetColor() != Color( 255, 255, 255 ) )
				col = Chevron.GetColor();

			foreach ( var v in s )
			{
				if ( s2.Contains( v ) ) continue;
				var i = SymLock( v )[1]; //self.SymbolPositions[skin-1];
				Symbols[i]!.SetColor( col );
				Symbols[i]!.SetMaterial( MatsSymb.On );
				s2 = s2 + v;
			}
			if ( ActSymSound && s.Count > 0 )
				ChevronSound( 1 );
		}
		else
		{
			if ( !deactivate )
			{
				var col = Color( 255, 255, 255 ); //Color(self.ColR[i],self.ColG[i],self.ColB[i],self.ColA[i])
				if ( Chevron!.GetColor() != Color( 255, 255, 255 ) )
					col = Chevron.GetColor();

				for ( var i = 1; i <= 45; i++ )
				{
					Symbols[i]!.SetColor( col );
					Symbols[i]!.SetMaterial( MatsSymb.On );
				}
			}
			else
			{
				var col = MatsSymb.ColOff;
				if ( Chevron!.GetColor() != Color( 255, 255, 255 ) )
				{
					col = Chevron.GetColor();
					col = col with { R = col.R * ( MatsSymb.ColOff.R / 255 ) };
					col = col with { G = col.G * ( MatsSymb.ColOff.R / 255 ) };
					col = col with { B = col.B * ( MatsSymb.ColOff.R / 255 ) };
				}

				for ( var i = 1; i <= 45; i++ )
				{
					Symbols[i]!.SetColor( col );
					Symbols[i]!.SetMaterial( MatsSymb.Off );
				}
			}
		}
	}

	//############# Activate Sound
	public void ActivateGateSound()
	{
		util.PrecacheSound( Sounds["Activate"] );
		ActivateSound = CreateSound( this, Sounds["Activate"] );
		ActivateSound!.ChangePitch( 95, 0 );
		ActivateSound.SetSoundLevel( 94 );
		ActivateSound.PlayEx( 1, 97 );
	}

	public void StopRollSound()
	{
		util.PrecacheSound( Sounds["StopRoll"] );
		StopRollSP = true;
		StopRollS = CreateSound( this, Sounds["StopRoll"] );
		StopRollS!.ChangePitch( 95, 0 );
		StopRollS.SetSoundLevel( 94 );
		StopRollS.PlayEx( 1, 107 );
	}

	//############# stop at started position
	public void StopAtStartPos()
	{
		Stop = true;
	}

	public void SetStop( bool stop )
	{
		Stop = stop;
	}

	public void SpinSound( bool spin )
	{
		if ( spin )
		{
			util.PrecacheSound( Sounds["GateRoll"] );
			RollSound = CreateSound( this, Sounds["GateRoll"] );
			RollSound!.ChangePitch( 95, 0 );
			RollSound.SetSoundLevel( 99 );
			RollSound.PlayEx( 1, 85 );
			StopRollSP = false;
		}
		else
		{
			if ( RollSound != null )
				RollSound.Stop();
		}
	}

	//############# let the gate rotate with acc/decc @llapp
	// total recode by AlexALX, making it undepent to server tickrate/fps
	public void Rotation( double sse )
	{
		var spr = Speroll;
		var e = this;
		var g = Gate;
		if ( !IsValid( g ) || SpinSpeed == 0 ) return;
		var mul = 66 / ( 1 / FrameTime() );
		if ( mul < 1 ) mul = 1;
		var (speed, sspeed, sspeed2) = (1 * mul, 0.02 * mul, 0.18 * mul);
		if ( WireSpin && !WireSpinSpeed ) (speed, sspeed, sspeed2) = (0.5 * mul, 0.01 * mul, 0.09 * mul);
		if ( sse == 1 && spr < speed )
			spr = math.Clamp( spr + speed, spr, spr + sspeed * mul );
		else if ( sse == 2 && spr > sspeed )
			spr = math.Clamp( spr - speed, spr - sspeed * mul, spr );
		else if ( sse == -1 && spr > -speed )
			spr = math.Clamp( spr - speed, spr - sspeed * mul, spr );
		else if ( sse == -2 && spr < -sspeed )
			spr = math.Clamp( spr + speed, spr, spr + sspeed * mul );
		if ( ( ( spr >= sspeed && spr <= sspeed2 ) || ( spr <= -sspeed && spr >= -sspeed2 ) ) && ( sse == 2 || sse == -2 ) )
		{
			SpinSound( false );
			SetWire( "Ring Rotation", 0 );
			StopRollSound();
			/*if (not timer.Exists("SGUniRotFix"..self:EntIndex())) then
				timer.Create("SGUniRotFix"..self:EntIndex(),0.4,1,function()
					self.SpinSpeed = 0;
					self.WireSpin = false;
				end)
			end*/
		}
		else if ( spr > 0 && spr < sspeed || spr < 0 && spr > -sspeed )
		{
			//timer.Remove("SGUniRotFix"..self:EntIndex())
			spr = 0;
			SpinSpeed = 0;
			WireSpin = false; // fix for manual spin rotation bug
			//self.Speed = 0;
		}
		Speroll = spr;
		if ( spr != 0 )
		{
			g!.SetParent( null );
			g.SetAngles( g.GetAngles() + new Ang( 0, 0, spr ) );
			g.SetParent( e );
		}
		if ( Stop && spr >= speed )
		{
			var y = math.NormalizeAngle( Gate!.GetLocalAngles().R );
			//if (y<0) then y = y+360 end
			var ys = 25;
			if ( y > -ys && y < 0 )
				SetSpeed( false );
		}

		if ( spr == 0 && Stop )
		{
			g!.SetAngles( e.GetAngles() );
			Stop = false;
			if ( PlaySp )
				PlaySp = false;
		}
	}

	public override bool Think()
	{
		if ( !IsValid( this ) ) return false;
		Rotation( SpinSpeed );
		UpdateEntity();
		NextThink( CurTime() + ( 1.0 / 66 ) ); // fix for tickrate >66, this is lua limitation due to float precision
		return true;
	}

	public void UpdateEntity()
	{
		__SetColor( Color( 0, 0, 0, 1 ) );
	}

	// Damn, I spent the whole day and night for calculating this formula.
	public bool StopFormula( double? y, double? x, double n, double n2 )
	{
		if ( y == null || x == null ) return false;
		var stop = false;
		double b, c;
		if ( SpinSpeed == 1 )
		{
			if ( x < n )
			{
				b = 360 - ( n - x.Value );
				if ( x < n2 )
				{
					c = 360 - ( n2 - x.Value );
					if ( y >= b && y <= c ) stop = true;
				}
				else
				{
					c = x.Value - n2;
					if ( y >= b && c <= y ) stop = true;
				}
			}
			else
			{
				b = x.Value - n;
				c = x.Value - n2;
				if ( y >= b && y <= c ) stop = true;
			}
		}
		else if ( SpinSpeed == -1 )
		{
			if ( x >= ( 360 - n ) )
			{
				b = ( x.Value + n ) - 360;
				if ( x >= ( 360 - n2 ) )
				{
					c = ( x.Value + n2 ) - 360;
					if ( y <= b && y >= c ) stop = true;
				}
				else
				{
					c = x.Value + n2;
					if ( y <= b && c >= y ) stop = true;
				}
			}
			else
			{
				b = x.Value + n;
				c = x.Value + n2;
				if ( y <= b && y >= c ) stop = true;
			}
		}
		return stop;
	}

	//################# Tick function added by AlexALX
	public void RingTickUniverse()
	{
		//for _,self in pairs(ents.FindByClass("stargate_universe")) do
		if ( IsValid( Gate ) )
		{
			if ( ( Outbound || WireSpin ) && GateMoving )
			{
				var y = math.NormalizeAngle( Gate!.GetLocalAngles().R );
				if ( y < 0 ) y = y + 360;
				var reset = true;
				var symbols = SymbolsLock;
				var (s1, s2, s3, s4) = (tickSlowerDial[0], tickSlowerDial[1], tickSlowDial[0], tickSlowDial[1]);
				if ( WireSpinSpeed || !WireSpin )
					(s1, s2, s3, s4) = (tickWireSlowerDial[0], tickWireSlowerDial[1], tickWireSlowDial[0], tickWireSlowDial[1]);
				foreach ( var k in symbols.Keys.ToList() ) // pairs(symbols)
				{
					var symbol = StopFormula( y, SymLock( k )[0], s1, s2 );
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
				var nsym = DiallingSymbol;
				var lock_ = false;
				var encode = false;
				if ( WireEncodeSymbol != "" ) { nsym = WireEncodeSymbol; encode = true; }
				if ( WireLockSymbol != "" ) { nsym = WireLockSymbol; lock_ = true; }
				if ( nsym != "" )
				{
					if ( !SymbolsLock.ContainsKey( nsym ) ) { AbortDialling(); GateMoving = false; }
					else
					{
						double x = SymLock( nsym )[0];
						if ( StopFormula( y, x, s3, s4 ) && !Shutingdown )
						{
							if ( encode || lock_ )
							{
								//print(y)
								TriggerInput( "Rotate Ring", 0.0 );
								timer.Simple( 1, () =>
								{
									if ( IsValid( this ) )
									{
										if ( lock_ )
											Chevron7Lock();
										else
											EncodeChevron();
									}
								} );
							}
							else
							{
								//print(y)
								SetSpeed( false );
								DHDSetAllBusy();
								GateMoving = false;
								PauseActions( true );
							}
						}
					}
				}
			}
		}
		//end
	}
	//hook.Add("Tick", "RingTick Universe", RingTickUniverse);

	public void SetDiallingSymbol( string? symbol )
	{
		if ( symbol != null )
			DiallingSymbol = symbol;
	}

	//############# Set gate direction
	public void SetSpeed( bool speed, bool speed2 = false )
	{
		Speed = speed;
		if ( IsValid( this ) )
		{
			if ( speed )
			{
				if ( speed2 )
				{
					SpinSpeed = -1;
					SetWire( "Ring Rotation", 1 );
				}
				else
				{
					SpinSpeed = 1;
					SetWire( "Ring Rotation", -1 );
				}
				SpinSound( true );
				SetWire( "Ring Symbol", "" );
				timer.Create( "RingTickDelay" + EntIndex(), 1.3, 1, () => { if ( IsValid( this ) ) RingTickDelay(); } );
				//self.Gate.Moving = true;
			}
			else
			{
				if ( timer.Exists( "RingTickDelay" + EntIndex() ) ) timer.Remove( "RingTickDelay" + EntIndex() );
				if ( SpinSpeed == -1 )
					SpinSpeed = -2;
				else if ( SpinSpeed == 1 )
					SpinSpeed = 2;
				GateMoving = false;
				WireEncodeSymbol = "";
				WireLockSymbol = "";
				SetNWBool( "ActRotRingL", false );
			}
		}
	}

	public void RingTickDelay()
	{
		if ( IsValid( this ) && IsValid( Gate ) )
			GateMoving = true;
	}

	//############# Activates or deactivates dynamic lights of chevrons
	public void ActivateLights( bool active )
	{
		if ( IsValid( this ) )
		{
			if ( active )
			{
				for ( var i = 1; i <= 18; i++ )
				{
					SetNetworkedEntity( "GateLights", Gate );
					SetNetworkedBool( "chevron" + i, true );
				}
			}
			else
			{
				for ( var i = 1; i <= 18; i++ )
				{
					SetNetworkedEntity( "GateLights", null );
					SetNWBool( "chevron" + i, false );
				}
			}
		}
	}

	//############# Fix the Spin Bugs
	public void FixSpin( double number )
	{
		SetNetworkedEntity( "SpinNumber", number );
	}
	public void FixSpinOnChevron( bool @bool )
	{
		SetNetworkedEntity( "ChevronBool", @bool );
	}

	//############# Activates/Deactivates the Steam effect
	public void Smoke( bool smoke )
	{
		if ( smoke )
			SetNWBool( "Smoke", true );
		else
			SetNWBool( "Smoke", false );
	}

	public void SpinFailChecker( bool sb )
	{
		if ( sb )
			SpinBack = true;
		else
			SpinBack = false;
	}

	//############# Activates Sound and Steam
	public void StopWithSteam( bool fast, bool outbound, bool fail = false ) // muss noch verbessert werden!!!!
	{
		double delay;
		if ( outbound && !fast )
			delay = 3.5;
		else
		{
			if ( fast && fail )
				delay = 2;
			else
				delay = 0;
		}
		timer.Simple( delay, () =>
		{
			if ( IsValid( this ) )
				Smoke( true );
		} );
		timer.Simple( delay + 3, () =>
		{
			if ( IsValid( this ) )
				Smoke( false );
		} );
	}

	//################# Chevron locking sound
	public void ChevronSound( int chev )
	{
		util.PrecacheSound( Sounds["Chevron"] );
		EmitSound( Sounds["Chevron"], 90, math.random( 95, 100 ) );
	}

	//##############################################################################################################
	//##############################################################################################################
	//################################################  EVENT  #####################################################
	//##############################################################################################################
	//##############################################################################################################

	static double N( object? v ) => v switch { double d => d, int i => i, bool b => b ? 1 : 0, string s => tonumber( s ) ?? 0, _ => 0 };

	//################# Wire input @aVoN
	public override void TriggerInput( string k, object? v, bool mobile, Entity? mdhd, bool ignore = false )
	{
		TriggerInputDefault( k, v, mobile, mdhd );
		if ( k == "Rotate Ring" && !Active && ( !NewActive || WireManualDial ) && ( !WireBlock || ignore ) )
		{
			if ( N( v ) >= 1 )
			{
				if ( !WireSpin && ( CheckEnergy( true, true ) || WireManualDial ) )
				{
					WireSpin = true;
					bool? dir = null;
					if ( N( v ) == 2 ) dir = true; else if ( N( v ) >= 3 ) dir = false;
					if ( dir == null || dir != WireSpinDir )
					{
						if ( WireSpinDir )
							WireSpinDir = false;
						else
							WireSpinDir = true;
					}
					SetSpeed( true, WireSpinDir );
					WireBlock = true;
					if ( timer.Exists( "StarGate.Universe.WireBlock_" + EntIndex() ) )
						timer.Remove( "StarGate.Universe.WireBlock_" + EntIndex() );
					timer.Create( "StarGate.Universe.WireBlock_" + EntIndex(), 0.1, 1, () =>
					{
						if ( IsValid( this ) )
							WireBlock = false;
					} );
					SetNWBool( "ActRotRingL", true );
				}
			}
			else if ( WireSpin )
			{
				//self.WireSpin = false;
				SetSpeed( false );
				WireBlock = true;
				if ( timer.Exists( "StarGate.Universe.WireBlock_" + EntIndex() ) )
					timer.Remove( "StarGate.Universe.WireBlock_" + EntIndex() );
				timer.Create( "StarGate.Universe.WireBlock_" + EntIndex(), 1.0, 1, () =>
				{
					if ( IsValid( this ) )
						WireBlock = false;
				} );
				SetNWBool( "ActRotRingL", false );
			}
		}
		else if ( k == "Ring Speed Mode" && IsValid( Gate ) && !Active && ( !NewActive || WireManualDial ) )
		{
			if ( N( v ) >= 1 )
			{
				WireSpinSpeed = true;
				if ( Speroll > 0 ) Speroll = Speroll * 2;
			}
			else
			{
				WireSpinSpeed = false;
				if ( Speroll > 0 ) Speroll = Speroll / 2;
			}
		}
		else if ( k == "Encode Symbol" && !Active && ( !NewActive || WireManualDial ) && !WireBlock && !WireSpin )
		{
			if ( N( v ) >= 1 )
				EncodeChevron();
		}
		else if ( k == "Symbols Lock" && !Active && ( !NewActive || WireManualDial ) && !WireBlock && !WireSpin )
		{
			if ( N( v ) >= 1 )
				Chevron7Lock();
		}
		else if ( k == "Inbound Symbols" )
		{
			if ( N( v ) == 1 )
				InboundSymbols = 1;
			else if ( N( v ) >= 2 )
				InboundSymbols = 2;
			else
				InboundSymbols = 0;
			SetNWInt( "ActSymsI", InboundSymbols );
		}
		else if ( k == "Activate All Symbols" && !NewActive && !WireManualDial )
		{
			if ( N( v ) >= 1 && CheckEnergy( true, true ) )
			{
				ActivateSymbols();
				SetNWBool( "ActSymsAL", true );
			}
			else
			{
				ActivateSymbols( true );
				SetNWBool( "ActSymsAL", false );
			}
		}
		else if ( k == "Activate Symbols" && !NewActive && !WireManualDial )
		{
			if ( ( v as string ?? "" ) != "" && CheckEnergy( true, true ) )
				ActivateSymbols( false, (string)v! );
			else
				ActivateSymbols( true );
		}
		else if ( k == "Activate Symbols Sound" )
		{
			if ( N( v ) >= 1 )
				ActSymSound = true;
			else
				ActSymSound = false;
		}
		else if ( k == "Activate Chevrons" && !NewActive && !WireManualDial )
		{
			if ( N( v ) >= 1 && CheckEnergy( true, true ) )
			{
				EmitSound( Sounds["Activate"], 90, math.random( 95, 100 ) );
				Chevron!.SetMaterial( "The_Sniper_9/Universe/Stargate/UniverseChevronOn.vmt" );
				SetNWBool( "ActChevronsL", true );
			}
			else
			{
				Chevron!.SetMaterial( "The_Sniper_9/Universe/Stargate/UniverseChevronOff.vmt" );
				SetNWBool( "ActChevronsL", false );
			}
		}
		else if ( k == "Force Encode Symbol" && IsValid( Gate ) && !Active && ( !NewActive || WireManualDial ) && !WireBlock && !WireSpin )
		{
			if ( v is string vs && vs != "" && vs.Length == 1 && !GateMoving )
			{
				if ( GetWire( "Chevron", 0, true ) == 0 )
				{
					WireManualDial = true;
					var action = Sequence.New();
					action = Seq.SeqFirstActivation(); // self.Sequence:SeqFirstActivation(t)
					RunActions( action );
					timer.Simple( 1.4, () =>
					{
						if ( IsValid( this ) )
						{
							TriggerInput( "Rotate Ring", 1.0, mobile, mdhd, true );
							WireEncodeSymbol = vs;
							SetWire( "Dialing Symbol", vs );
						}
					} );
				}
				else
				{
					TriggerInput( "Rotate Ring", 1.0, mobile, mdhd );
					WireEncodeSymbol = vs;
					SetWire( "Dialing Symbol", vs );
				}
			}
		}
		else if ( k == "Force Lock Symbol" && IsValid( Gate ) && !Active && ( !NewActive || WireManualDial ) && !WireBlock && !WireSpin )
		{
			if ( v is string vs && vs != "" && vs.Length == 1 && !GateMoving )
			{
				if ( GetWire( "Chevron", 0, true ) == 0 )
				{
					WireManualDial = true;
					var action = Sequence.New();
					action = Seq.SeqFirstActivation(); // self.Sequence:SeqFirstActivation(t)
					RunActions( action );
					timer.Simple( 1.4, () =>
					{
						if ( IsValid( this ) )
						{
							TriggerInput( "Rotate Ring", 1.0, mobile, mdhd, true );
							WireEncodeSymbol = vs; // (sic) the original sets WireEncodeSymbol here too
							SetWire( "Dialing Symbol", vs );
						}
					} );
				}
				else
				{
					TriggerInput( "Rotate Ring", 1.0, mobile, mdhd );
					WireEncodeSymbol = vs; // (sic)
					SetWire( "Dialing Symbol", vs );
				}
			}
		}
	}

	//#############################################################
	public void BearingSetSkin( bool BearingLight )
	{
		if ( IsValid( this ) )
		{
			double delay = 0;
			var k = 0;
			foreach ( var v in StarGate.GetConstrainedEnts( this, 2 ) ?? new List<Entity>() )
			{
				k++;
				if ( IsValid( v ) )
				{
					if ( v.GetClass() == "bearing" )
					{
						var vv = v;
						timer.Create( "Bearing" + k + EntIndex(), delay, 1,
							() =>
							{
								if ( IsValid( vv ) )
								{
									if ( BearingLight )
										( vv as BearingEntity )?.Bearing( true );
									else
										( vv as BearingEntity )?.Bearing( false );
								}
							} );
					}
					else if ( v.GetClass() == "floorchevron" && v["BearingMode"] is true )
					{
						var vv = v;
						timer.Create( "FloorChevronBM" + k + EntIndex(), delay, 1,
							() =>
							{
								if ( IsValid( vv ) )
								{
									if ( BearingLight )
										vv.FloorChev( true );
									else
										vv.FloorChev( false );
								}
							} );
					}
				}
			}
		}
	}

	// FloorChevron
	public void FloorChevron( bool FloorChevLight )
	{
		if ( IsValid( this ) )
		{
			double delay = 0;
			var k = 0;
			foreach ( var v in StarGate.GetConstrainedEnts( this, 2 ) ?? new List<Entity>() )
			{
				k++;
				if ( IsValid( v ) && v.GetClass() == "floorchevron" )
				{
					var vv = v;
					timer.Create( "FloorChevron" + k + EntIndex(), delay, 1,
						() =>
						{
							if ( IsValid( vv ) )
							{
								if ( FloorChevLight )
									vv.FloorChev( true );
								else
									vv.FloorChev( false );
							}
						} );
				}
			}
		}
	}

	//SGU Ramp
	public void SguRampSetSkin( bool rampchevlight, bool rampchevlightoff = false )
	{
		if ( IsValid( this ) )
		{
			double delay = 0;
			var k = 0;
			foreach ( var v in StarGate.GetConstrainedEnts( this, 2 ) ?? new List<Entity>() )
			{
				k++;
				if ( v.IsValid() && v.GetClass().Contains( "sgu_ramp" ) )
				{
					var vv = v;
					timer.Create( "SguRamp" + k + EntIndex(), delay, 1,
						() =>
						{
							if ( IsValid( vv ) )
							{
								if ( rampchevlight )
									( vv as SguRamp )?.SguRampSkin( 2 );
								else
									( vv as SguRamp )?.SguRampSkin( 1 );
								if ( rampchevlightoff ) ( vv as SguRamp )?.SguRampSkin( 0 );
							}
						} );
				}
			}
		}
	}

	//#################  When getting removed..
	public override void OnRemove()
	{
		StarGate.StopUpdateGateTemperatures( this );
		if ( timer.Exists( "LowPriorityThink" + EntIndex() ) ) timer.Remove( "LowPriorityThink" + EntIndex() );
		if ( timer.Exists( "ConvarsThink" + EntIndex() ) ) timer.Remove( "ConvarsThink" + EntIndex() );
		if ( timer.Exists( "RingTickDelay" + EntIndex() ) ) timer.Remove( "RingTickDelay" + EntIndex() );

		Close(); // Close the horizon
		StopActions(); // Stop all actions and sounds
		DHDDisable( 0 ); // Shutdown near DHD's
		if ( IsValid( Target ) )
		{
			if ( IsOpen )
				Target!.DeactivateStargate( true );
			else if ( Dialling )
				Target!.EmergencyShutdown( true );
		}
		if ( RollSound != null )
			RollSound.Stop();
		// if (self.HasRD) then StarGate.WireRD.OnRemove(self) end;   (GAP: no resource distribution, HasRD is false)
		RemoveGateFromList();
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
		WireSpin = false;
		WireSpinDir = false;
		WireBlock = false;
		WireEncodeSymbol = "";
		WireLockSymbol = "";
		if ( IsValid( Gate ) )
			GateMoving = false;
		if ( IsValid( this ) )
		{
			SetNWBool( "ActChevronsL", false );
			SetNWBool( "ActRotRingL", false );
			SetNWBool( "ActSymsL", false );
			SetWire( "Ring Symbol", "" ); // Wire
			if ( timer.Exists( "RingTickDelay" + EntIndex() ) ) timer.Remove( "RingTickDelay" + EntIndex() );
		}
	}

	//################# Close wormhole (effect) @aVoN
	public void Close( bool ignore = false, bool fast = false )
	{
		// self.DialType = self.DialType or {}; if (self.DialType.Fast==nil) then self.DialType.Fast = false end  (DialType is never nil here)
		StopActions();
		// Remove the EH
		if ( EventHorizon != null && EventHorizon.IsValid() )
			EventHorizon.Shutdown( ignore );
		// Stop all chevrons
		var action = Sequence.New( new[]
		{
			Act.Of( () => SetStatus( true, true ), 0 ),
			Act.Pause( 2.7 ),
		} );
		action.Add( Act.Of<bool>( SetShutdown, 0, true ) );
		for ( var i = 1; i <= 9; i++ )
			action.Add( Act.Of<int, bool>( ActivateChevron, 0, i, false ) );
		action.Add( Act.Of( () => SetStatus( false, false ), 0 ) ); // Add the "close" flag
		action.Add( Act.Of<string, object?>( SetWire, 0, "Chevron", 0 ) ); // Wire
		action.Add( Act.Of<string, object?>( SetWire, 0, "Chevron Locked", 0 ) ); // Wire
		action.Add( Act.Of<string, object?>( SetWire, 0, "Dialing Address", "" ) ); // Wire
		action.Add( Act.Of<string, object?>( SetWire, 0, "Dialing Symbol", "" ) ); // Wire
		action.Add( Act.Of<string, object?>( SetWire, 0, "Dialed Symbol", "" ) ); // Wire
		action.Add( Act.Of<string, object?>( SetWire, 0, "Received", "" ) ); // Wire
		// Add additional shutdown sequences
		// if(self.Shutdown) then  (ENT:Shutdown exists)
		action.Add( Act.Of( Shutdown, 0 ) );
		action.Add( Act.Of<int, bool, string?>( ChangeSkin, 0, 0, false, null ) ); // @Llapp, needs to change the skin to default!
		action.Add( Act.Of<bool, string?>( ActivateSymbols, 0, true, null ) ); // lights off of symbols
		action.Add( Act.Of<bool>( BearingSetSkin, 0, false ) ); // change the bearing skin
		action.Add( Act.Of<bool, bool>( SguRampSetSkin, 0, false, true ) ); // change the sgu ramp skin
		action.Add( Act.Of<bool>( FloorChevron, 0, false ) ); // change the floor chevron skin
		action.Add( Act.Of<bool>( ActivateLights, 1.2, false ) ); // lights off of chevs
		if ( Outbound && !DialType.Fast || WireSpin )
		{
			action.Add( Act.Of<bool, bool>( SetSpeed, 0, true, false ) ); // Fix the StartAtStopPos
			action.Add( Act.Of( StopAtStartPos, 1.5 ) ); // Stop at Started Position
		}
		action.Add( Act.Of<bool, bool, bool>( StopWithSteam, 0, DialType.Fast, Outbound, false ) ); // Stop at Started Position
		action.Add( Act.Of<double, bool>( DHDDisable, 0, 0, true ) );
		action.Add( Act.Of<bool>( SpinFailChecker, 0, false ) );
		action.Add( Act.Of<bool>( SetShutdown, 0, false ) );
		RunActions( action );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "stargate_universe", StarGate.CAP_GmodDuplicator, "Data" ) end
	// -- GAP: the Gmod duplicator class registration is the engine layer's
}

/// <summary>ENT.Sequence:DialFail of init.lua (the rest of ENT.Sequence is in UniverseDialling.cs and UniverseWireDial.cs).</summary>
public partial class UniverseSequence
{
	//################# DialFail sequence @aVoN
	public override ActionList DialFail( bool instant_stop = false, bool play_sound = false, bool fail = false )
	{
		Ent.StopActions();
		if ( timer.Exists( "RingTickDelay" + Ent.EntIndex() ) ) timer.Remove( "RingTickDelay" + Ent.EntIndex() );
		var action = New();
		double delay = 1.5;
		var y = math.NormalizeAngle( Ent.Gate!.GetLocalAngles().R );
		action.Add( Act.Of<bool>( Ent.SetShutdown, 0, true ) );
		if ( ( y >= 0.25 || y <= -0.25 ) && ( Ent.WireSpin || Ent.WireManualDial ) )
		{
			Ent.WireSpin = false;
			double delay2 = 0; // local delay of the block
			if ( Ent.WireManualDial )
			{
				delay2 = 1;
				if ( Ent.WireSpinDir )
				{
					action.Add( Act.Of<bool, bool>( Ent.SetSpeed, delay2, false, false ) ); // Stop at Started Position
					delay2 = 0;
				}
			}
			action.Add( Act.Of<bool, bool>( Ent.SetSpeed, delay2, true, false ) ); // Stop at Started Position
		}
		if ( Ent.DialType.Fast || Ent.WireManualDial )
			action.Add( Act.Of( Ent.StopAtStartPos, 1 ) ); // Stop at Started Position
		if ( instant_stop ) delay = 0;
		action.Add( Act.Of( () => Ent.SetStatus( false, true, true ), 0 ) ); // We need to keep in "dialling" mode to get around with conflicts
		if ( Ent.Active || play_sound )
			action.Add( Act.Of<string, double, double>( Ent.EmitSound, 0, Ent.Sounds["Fail"], 90, math.random( 95, 105 ) ) ); // Fail sound
		action.Add( Act.Of<double, bool>( Ent.DHDDisable, delay, 1.5, true ) ); // Shutdown EVERY DHD
		action.Add( Act.Of<bool>( Ent.ActivateRing, 0, false ) ); // Deactivate ring (if existant);
		// Stop all chevrons (if active only!)
		if ( Ent.Active || play_sound )
		{
			for ( var i = 1; i <= 9; i++ )
				action.Add( Act.Of<int, bool>( Ent.ActivateChevron, 0, i, false ) );
		}
		// if(self.Shutdown) then  (ENT:Shutdown exists)
		action.Add( Act.Of( Ent.Shutdown, 0 ) );
		action.Add( Act.Of<int, bool, string?>( Ent.ChangeSkin, 0, 0, false, null ) ); // @Llapp, needs to change the skin to default!
		action.Add( Act.Of<bool>( Ent.FloorChevron, 0, false ) ); // change the floor chevron skin
		action.Add( Act.Of<bool, string?>( Ent.ActivateSymbols, 0, true, null ) ); // lights off of symbols
		action.Add( Act.Of<bool>( Ent.BearingSetSkin, 0, false ) ); // change the bearing skin
		action.Add( Act.Of<bool, bool>( Ent.SguRampSetSkin, 0, false, true ) ); // change the sgu ramp skin

		double number = 0;
		// if(self.Entity:GetNetworkedEntity( "SpinNumber", number ))then  (a number is always true)
		number = Ent.GetNetworkedEntity( "SpinNumber", number );
		double lightdelay = 0;
		if ( number == 2 || number == 4 || number == 6 || number == 8 )
			lightdelay = 1.6;
		action.Add( W( "Dialing Address", "" ) ); // Wire
		action.Add( W( "Dialing Symbol", "" ) ); // Wire
		action.Add( W( "Dialed Symbol", "" ) ); // Wire
		action.Add( Act.Of<bool>( Ent.ActivateLights, lightdelay, false ) ); // lights off of chevs -- verbessern
		if ( Ent.Outbound || fail ) // and self.SpinBack
		{
			if ( !Ent.DialType.Fast )
			{
				var chevron = Ent.GetNetworkedEntity( "ChevronBool", false );
				if ( number == 1 || number == 3 || number == 5 || number == 7 || number == 9 )
				{
					action.Add( Act.Of<bool, bool>( Ent.SetSpeed, 2, false, false ) ); // Pause the ring
					//action:Add({f=self.StopRollSound,v={self},d=0});
					action.Add( Act.Of<bool, bool>( Ent.SetSpeed, 0, true, false ) ); // Fix the StartAtStopPos
				}
				else
					action.Add( Act.Of<bool, bool>( Ent.SetSpeed, 0, true, false ) ); // Fix the StartAtStopPos
				Ent.SetNetworkedEntity( "SpinNumber", 0 );
				Ent.SetNetworkedEntity( "ChevronBool", false );
			}
		}
		action.Add( Act.Of<bool, bool, bool>( Ent.StopWithSteam, 0, Ent.DialType.Fast, Ent.Outbound, fail ) );
		if ( !Ent.DialType.Fast )
		{
			if ( fail && Ent.Outbound )
				action.Add( Act.Of<bool, bool>( Ent.SetSpeed, 0, true, false ) );
			action.Add( Act.Of( Ent.StopAtStartPos, 1.5 ) ); // Stop at Started Position
		}

		action.Add( W( "Dialing Address", "" ) ); // Wire
		action.Add( W( "Dialing Symbol", "" ) ); // Wire
		action.Add( W( "Dialed Symbol", "" ) ); // Wire
		action.Add( W( "Received", "" ) ); // Wire
		action.Add( Act.Of( () => Ent.SetStatus( false, false ), 0.8 ) ); // Make the Wire-Value of "-7" = dial-fail stay longer so people's script work along with the sound
		action.Add( W( "Chevron", 0 ) ); // Wire
		action.Add( W( "Chevron Locked", 0 ) ); // Wire
		action.Add( Act.Of<bool>( Ent.SpinFailChecker, 0, false ) );
		action.Add( Act.Of<bool>( Ent.SetShutdown, 0, false ) );
		return action;
	}
}
