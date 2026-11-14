using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Ramps;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Atlantis;

/*
	Stargate SENT for GarrysMod10
	Copyright (C) 2007  aVoN
*/

/// <summary>lua/entities/stargate_atlantis/init.lua (server side of the Atlantis gate). See <see cref="StargateAtlantis"/> in StargateAtlantisShared.cs.</summary>
public partial class StargateAtlantis
{
	//################# HEADER #################
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("base")) then return end
	//################# Include
	// AddCSLuaFile("cl_init.lua"); AddCSLuaFile("shared.lua"); include("shared.lua"); include("modules/dialling.lua");

	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	//################# Defines
	// Models
	public sealed class ModelsTable
	{
		public string Base = "models/Madman07/Stargate/base_atlantis.mdl";
		public string Chevron = "models/Madman07/Stargate/chevron.mdl";
		public string[] Dial = { "", "models/zup/stargate/sga_dial_part1.mdl", "models/zup/stargate/sga_dial_part2.mdl" }; // 1 based
		public string[] Incoming = { "", "models/zup/stargate/sga_incoming_part1.mdl", "models/zup/stargate/sga_incoming_part2.mdl" }; // 1 based
	}
	public ModelsTable Models = new();

	// Sounds
	/// <summary>ENT.Sounds of init.lua (stored on the gate by <see cref="Initialize"/>, before the base runs).</summary>
	static Dictionary<string, string> SoundsTable() => new()
	{
		["Ring"] = Sound( "stargate/gate_roll_atlantis.mp3" ),
		["Ring2"] = Sound( "stargate/atlantis/roll.wav" ),
		["Open"] = Sound( "stargate/atlantis/open.mp3" ),
		["Travel"] = Sound( "stargate/gate_travel.mp3" ),
		["Close"] = Sound( "stargate/gate_close.mp3" ),
		["Chevron"] = Sound( "stargate/chevron_atlantis.mp3" ),
		["Chevron2"] = Sound( "stargate/atlantis/chevron.mp3" ),
		["Inbound"] = Sound( "stargate/chevron_atlantis_incoming.mp3" ),
		["Lock"] = Sound( "stargate/chevron_lock_atlantis.mp3" ),
		["LockInbound"] = Sound( "stargate/chevron_lock_atlantis_incoming.mp3" ),
		["Fail"] = Sound( "stargate/dial_fail_atlantis.mp3" ),
		["OnButtonLock"] = Sound( "stargate/chevron_lock_atlantis_incoming.mp3" ),
	};

	// In which slot do the chevron a lock? (1 based like the Lua tables)
	public int[] ChevronLocks = { 0, 4, 8, 12, 24, 28, 32, 36, 16, 20 };
	public int[] ChevronLocksb = { 0, 4, 8, 12, 24, 28, 32, 36, 16, 20 };
	public int[] ChevronLocks8o = { 0, 4, 8, 12, 24, 28, 32, 16, 36, 20 };
	public int[] ChevronLocks9o = { 0, 4, 8, 12, 24, 28, 32, 16, 20, 36 };
	//ENT.AlwaysFast = true; -- Tells the activation code in stargate_base/events.lua:ActivateStargate() not to add a delay when called by this gate here (Atlantis always dials fast!)

	/// <summary>self.Ring = {Dial={},Incoming={}} (1 based)</summary>
	public sealed class RingTable
	{
		public Entity?[] Dial = new Entity?[3];
		public Entity?[] Incoming = new Entity?[3];
	}
	public RingTable Ring = new();

	/// <summary>self.SpinLight / self.AtlType / self.AtlTypeAct / self.FasterDial / self.RingSnd</summary>
	public double SpinLight;
	public bool AtlType, AtlTypeAct, FasterDial;
	public CSoundPatch? RingSnd;

	protected override StargateSequence NewSequenceTable() => new AtlantisSequence( this );

	// The save vars of the duplicator (stargate_base PreEntityCopy / PostEntityPaste): the Lua fields live on the entity table, here they are the members.
	protected override bool TryGetSaveVar( string name, out object? value )
	{
		switch ( name )
		{
			case "AtlType": value = AtlType; return true;
		}
		return base.TryGetSaveVar( name, out value );
	}

	protected override bool TrySetSaveVar( string name, object? value )
	{
		switch ( name )
		{
			case "AtlType": AtlType = value is true; return true;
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
		util.PrecacheModel( Models.Dial[1] );
		util.PrecacheModel( Models.Incoming[1] );
		util.PrecacheModel( Models.Dial[2] );
		util.PrecacheModel( Models.Incoming[2] );

		SetModel( Models.Base );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		Fire( "skin", 1 );
		base.Initialize(); // BaseClass Initialize call
		AddRing();
		AddChevron();
		SpinLight = 1;
		AtlType = false;
		AtlTypeAct = false;
		FasterDial = false;

		timer.Create( "AtlTypeThink" + EntIndex(), 5.0, 0, () => { if ( IsValid( this ) ) AtlTypeThink(); } );
	}

	//#################  Called when stargate_group_system changed
	public override void ChangeSystemType( bool groupsystem, bool reload = false )
	{
		// ENT:ChangeSystemType(groupsystem) takes no second argument: the "reload" of the last test below is a global of the Lua that is never set
		GateWireInputs( groupsystem );
		if ( groupsystem )
		{
			if ( GateSpawnerSpawned )
			{
				timer.Simple( 1.75, () =>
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
				GateWireOutputs( groupsystem );
				SetWire( "Dialing Mode", -1 );
				SetChevrons( 0, 0 );
			}
			WireCharters = "A-Z0-9@#";
		}
		else
		{
			if ( GateSpawnerSpawned )
			{
				timer.Simple( 1.75, () =>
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
				GateWireOutputs( groupsystem );
				SetWire( "Dialing Mode", -1 );
				SetChevrons( 0, 0 );
			}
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
		// if (reload) then StarGate.ReloadSystem(groupsystem); end   (reload is nil in the Lua: never runs)
	}

	public override void GateWireInputs( bool groupsystem )
	{
		CreateWireInputs( "Dial Address", "Dial String [STRING]", "Dial Mode", "Start String Dial", "Close", "Disable Autoclose", "Transmit [STRING]", "Turn on ring light", "Activate chevron numbers [STRING]", "Disable Menu", "Atlantis Type", "Alternative Slow Dial", "Event Horizon Type [STRING]", "Event Horizon Color [VECTOR]" );
	}

	public override void GateWireOutputs( bool groupsystem )
	{
		CreateWireOutputs( "Active", "Open", "Inbound", "Chevron", "Chevron Locked", "Chevrons [STRING]", "Active Glyph", "Dialing Address [STRING]", "Dialing Mode", "Dialing Symbol [STRING]", "Dialed Symbol [STRING]", "Atlantis Type", "Alternative Slow Dial", "Received [STRING]" );
	}

	//################# Either allow the player to spawn this or not
	public static Entity? SpawnFunction( Entity p, TraceRes t )
	{
		if ( !t.Hit ) return null;
		var e = (StargateAtlantis)ents.Create( "stargate_atlantis" );
		e.SetPos( t.HitPos + new Vec3( 0, 0, 90 ) );
		e.Spawn();
		e.Activate();
		//################# Set correct angle for the spawned prop
		var ang = SourceMath.VectorAngles( p.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360
		e.SetAngles( ang );
		e.SetGateGroup( "P@" );
		e.SetLocale( true );
		e.CartersRamps( t );
		e.SetWire( "Dialing Mode", -1 );
		return e;
	}

	//################# Creates the ring for the gate @aVoN
	public void AddRing()
	{
		var pos = GetPos();
		Ring = new RingTable();
		for ( var i = 1; i <= 2; i++ )
		{
			var e = ents.Create( "prop_dynamic_override" );
			e.SetModel( Models.Dial[i] );
			e.SetPos( pos );
			e.SetParent( this );
			e.SetDerive( this ); // Derive Material/Color from "Parent"
			e.DrawShadow( false );
			e.Spawn();
			e.Activate();
			e.SetRenderMode( RENDERMODE_TRANSALPHA );
			Ring.Dial[i] = e;
			e = ents.Create( "prop_dynamic_override" );
			e.SetModel( Models.Incoming[i] );
			e.SetPos( pos );
			e.SetParent( this );
			e.SetDerive( this ); // Derive Material/Color from "Parent"
			e.DrawShadow( false );
			e.Spawn();
			e.Activate();
			e.SetRenderMode( RENDERMODE_TRANSALPHA );
			Ring.Incoming[i] = e;
		}
	}

	//################# Turns on a light on the ring @aVoN
	public void RingLight( double light, bool inbound = false, bool shutdown = false, bool atlantis = false )
	{
		var ring = Ring.Dial;
		if ( inbound ) ring = Ring.Incoming;
		var col = GetColor();
		if ( atlantis )
		{
			for ( var i = 1; i <= 2; i++ )
			{
				col = col with { A = 100 };
				ring[i]!.SetColor( col );
			}
			AtlTypeAct = true;
		}
		else
		{
			for ( var i = 1; i <= 2; i++ )
			{
				col = col with { A = 255 };
				ring[i]!.SetColor( col );
			}
			AtlTypeAct = false;
		}
		var part = 1;
		if ( light < 0 )
			light = light + 36;
		else if ( light > 36 )
			light = light - 36;
		if ( light > 18 )
		{
			part = 2; // Take second  ring part
			light = light - 18;
			// Deactivate the other ring part. We don't need it anymore
			ring[1]!.Fire( "SetBodyGroup", 0 );
		}
		else
		{
			// Deactivate the other ring part. We don't need it anymore
			ring[2]!.Fire( "SetBodyGroup", 0 );
		}
		//############# 36 glyph fix by Llapp #############
		if ( light == 0 && SpinLight == 17 && !shutdown )
		{
			light = 18;
			part = 2;
		}
		SpinLight = light;
		if ( part == 2 )
			SetWire( "Active Glyph", light + 18 );
		else
			SetWire( "Active Glyph", light );
		ring[part]!.Fire( "SetBodyGroup", light );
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
			if ( i >= 6 ) Chevron[i - 2] = e;
			else if ( i <= 3 ) Chevron[i] = e;
			else if ( i == 4 || i == 5 ) Chevron[i + 4] = e;
			e.SetDerive( this ); // Derive Material/Color from "Parent"
			e.Fire( "skin", 2 );
		}
	}

	static double N( object? v ) => v switch { double d => d, int i => i, bool b => b ? 1 : 0, string s => tonumber( s ) ?? 0, _ => 0 };

	//################# Wire input @aVoN / AlexALX
	public override void TriggerInput( string k, object? v, bool mobile, Entity? mdhd, bool ignore = false )
	{
		TriggerInputDefault( k, v, mobile, mdhd );
		if ( k == "Activate chevron numbers" && !NewActive )
		{
			var vs = v as string ?? "";
			if ( vs != "" && CheckEnergy( true, true ) )
			{
				var chevs = TrimExplodeChars( System.Text.RegularExpressions.Regex.Replace( vs, "[^0-9]", "" ) );
				var action = Sequence.New();
				for ( var i = 1; i <= 9; i++ )
				{
					var ci = i;
					if ( ci <= chevs.Count && tonumber( chevs[ci - 1] ) >= 1 )
					{
						ActivateChevron( ci, true );
						action.Add( Act.Of( () => SetChevrons( ci, 1 ), 0.01 ) ); // Wire;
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
		else if ( k == "Turn on ring light" && !NewActive )
		{
			if ( N( v ) >= 2 && CheckEnergy( true, true ) )
			{
				RingLight( 36, true );
				SetNWBool( "ActRingL", true );
			}
			else if ( N( v ) == 1 && CheckEnergy( true, true ) )
			{
				RingLight( 36, true, false, true );
				SetNWBool( "ActRingL", true );
			}
			else
			{
				RingLight( 0, true );
				RingLight( 0, false );
				Fire( "SetBodyGroup", 0, 0.05 ); // Needs a certain delay
				SetNWBool( "ActRingL", false );
			}
		}
		else if ( k == "Disable Menu" )
		{
			DisMenu = util.tobool( v );
			SetNWBool( "DisMenu", util.tobool( v ) );
		}
		else if ( k == "Atlantis Type" )
		{
			AtlType = util.tobool( v );
			SetNWBool( "AtlType", util.tobool( v ) );
			AtlTypeThink();
			SetWire( "Atlantis Type", util.tobool( v ) );
		}
		else if ( k == "Alternative Slow Dial" )
		{
			FasterDial = util.tobool( v );
			SetNWBool( "FasterDial", util.tobool( v ) );
			SetWire( "Alternative Slow Dial", util.tobool( v ) );
		}
	}

	//################# Activates or deactivates a chevron @aVoN
	public override void ActivateChevron( int chev = 0, bool b = false ) => ActivateChevron( chev, b, false, null, false );

	/// <summary>ENT:ActivateChevron(chev,b,inbound,body,fasterdial): body nil is null.</summary>
	public void ActivateChevron( int chev, bool b, bool inbound, int? body = null, bool fasterdial = false )
	{
		if ( Chevron == null ) return;
		if ( chev >= 0 && chev < Chevron.Length && Chevron[chev] != null )
		{
			if ( b )
			{
				if ( IsValid( Chevron[chev] ) )
				{
					Chevron[chev]!.Fire( "skin", 3 );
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
				if ( !inbound )
					Fire( "SetBodyGroup", body );
				if ( !inbound && ( !fasterdial || chev == 7 ) ) // "not fast": the global "fast" of the Lua is never set
					RingSound( false );
			}
			else
			{
				Chevron[chev]!.Fire( "skin", 2 );
				if ( body != null )
					Fire( "SetBodyGroup", body );
				else
					Fire( "SetBodyGroup", 0 );
				SetNWBool( "chevron" + chev, false ); // Dynamic light of the chevron
				//if(not inbound and not fast)then
				//    self:RingSound(false);
				//end
			}
		}
	}

	//#################  When getting removed..
	public override void OnRemove()
	{
		StarGate.StopUpdateGateTemperatures( this );
		if ( timer.Exists( "LowPriorityThink" + EntIndex() ) ) timer.Remove( "LowPriorityThink" + EntIndex() );
		if ( timer.Exists( "ConvarsThink" + EntIndex() ) ) timer.Remove( "ConvarsThink" + EntIndex() );
		if ( timer.Exists( "AtlTypeThink" + EntIndex() ) ) timer.Remove( "AtlTypeThink" + EntIndex() );

		Close(); // Close the horizon
		StopActions(); // Stop all actions and sounds
		DHDDisable( 0 ); // Shutdown near DHD's
		if ( RingSnd != null )
			RingSound( false );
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

	//################# SlowDial Sound @Llapp
	public void RingSound( bool play )
	{
		if ( play )
		{
			RingSnd ??= CreateSound( this, Sounds["Ring2"] );
			RingSnd.ChangePitch( 95, 0 );
			RingSnd.SetSoundLevel( 94 );
			RingSnd.PlayEx( 1, 97 );
		}
		else
		{
			if ( RingSnd != null )
				RingSnd.Stop();
		}
	}

	public void AtlTypeThink()
	{
		if ( !Active && !NewActive )
		{
			if ( AtlType )
			{
				if ( AtlTypeAct )
				{
					if ( !CheckEnergy( true, true ) )
						RingLight( 0, true, true );
				}
				else
				{
					if ( CheckEnergy( true, true ) )
						RingLight( 36, true, false, true );
				}
			}
			else if ( AtlTypeAct )
				RingLight( 0, true, true );
		}
	}

	//################# Stops the gate's lights
	// self.Shutdown exists (stargate_base events.lua / lib.lua test it)
	public override bool HasShutdown => true;
	public override void ShutdownGate( bool a, bool b ) => Shutdown( a, b );
	public void Shutdown( bool fail = false, bool play_sound = false )
	{
		// if(not (self and self.RingLight)) then return end;
		if ( play_sound )
		{
			RingLight( 0, true, true );
			RingLight( 0, false, true );
			if ( IsValid( this ) )
				Fire( "SetBodyGroup", 0, 0.05 ); // Needs a certain delay
		}
		if ( IsValid( this ) )
		{
			SetNWBool( "ActChevronsL", false );
			SetNWBool( "ActRingL", false );
		}
		RingSound( false );
		if ( AtlType && CheckEnergy( true, true ) )
			RingLight( 36, true, false, true );
	}

	public override double DialSlowTime( int chevs, StargateBase? caller )
	{
		var dly = 21.33;
		if ( FasterDial )
		{
			dly = 12.7;
			if ( chevs == 8 ) dly = 16.5;
			else if ( chevs == 9 ) dly = 19.7;
		}
		else
		{
			if ( chevs == 8 ) dly = 27.15;
			else if ( chevs == 9 ) dly = 31.65;
		}
		if ( caller!.EventHorizonData.OpeningDelay > EventHorizonData.OpeningDelay )
			dly = dly - ( caller.EventHorizonData.OpeningDelay - EventHorizonData.OpeningDelay );
		dly = dly - caller.DialFastTime;
		return dly;
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "stargate_atlantis", StarGate.CAP_GmodDuplicator, "Data" ) end   (the duplicator of the shim: see StargateBase PreEntityCopy)
}
