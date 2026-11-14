using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Tollan;

/*
	Stargate SENT for GarrysMod10
	Copyright (C) 2007  aVoN

	This program is free software: you can redistribute it and/or modify
	it under the terms of the GNU General Public License as published by
	the Free Software Foundation, either version 3 of the License, or
	(at your option) any later version.

	This program is distributed in the hope that it will be useful,
	but WITHOUT ANY WARRANTY; without even the implied warranty of
	MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
	GNU General Public License for more details.

	You should have received a copy of the GNU General Public License
	along with this program.  If not, see <http://www.gnu.org/licenses/>.
*/

/// <summary>lua/entities/stargate_tollan/init.lua (server side of the Tollan gate). See <see cref="StargateTollan"/> in StargateTollanShared.cs.</summary>
public partial class StargateTollan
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
		public string Base = "models/AlexALX/Stargate_Cebt/sgtbase.mdl";
		public string Chevron = "models/AlexALX/Stargate_Cebt/sgtchev.mdl";
	}
	public ModelsTable Models = new();

	// Sounds
	/// <summary>ENT.Sounds of init.lua (stored on the gate by <see cref="Initialize"/>, before the base runs).</summary>
	static Dictionary<string, string> SoundsTable() => new()
	{
		["Open"] = Sound( "stargate/sg1/open.mp3" ),
		["Travel"] = Sound( "stargate/gate_travel.mp3" ),
		["Close"] = Sound( "stargate/gate_close.mp3" ),
		["ChevronDHD"] = Sound( "stargate/dhd_sg1.mp3" ),
		["Inbound"] = Sound( "stargate/chevron_incoming.mp3" ),
		["Fail"] = Sound( "stargate/dial_fail.mp3" ),
		["OnButtonLock"] = Sound( "stargate/stargate/dhd/dhd_usual_dial.wav" ),
	};

	// ENT.chevron_posd / ENT.chevron_poss: the members of the base (stargate_base init.lua reads them), set by the Tollan values in the constructor of this part
	static Vec3[] ChevronPosd() => new[]
	{
		Vector( 0, 72.9496, 86.4997 ),
		Vector( 0, 111.3255, 19.6062 ),
		Vector( 0, 96.8318, -55.8982 ),
		Vector( 0, -97.6934, -56.3638 ),
		Vector( 0, -111.6171, 19.7085 ),
		Vector( 0, -72.7159, 86.5669 ),
		Vector( 0, -0.1033, 113.0031 ),
		Vector( 0, 38.3674, -105.9060 ),
		Vector( 0, -38.3754, -105.8053 ),
	};

	static Vec3[] ChevronPoss() => new[]
	{
		Vector( 3.5, 72.9496, 86.4997 ),
		Vector( 3.5, 111.3255, 19.6062 ),
		Vector( 3.5, 96.8318, -55.8982 ),
		Vector( 3.5, -97.6934, -56.3638 ),
		Vector( 3.5, -111.6171, 19.7085 ),
		Vector( 3.5, -72.7159, 86.5669 ),
		Vector( 3.5, -0.1033, 113.0031 ),
		Vector( 3.5, 38.3674, -105.9060 ),
		Vector( 3.5, -38.3754, -105.8053 ),
	};

	protected override StargateSequence NewSequenceTable() => new TollanSequence( this );

	// stargate_tollan has no save vars of its own: the duplicator of the base (PreEntityCopy / PostEntityPaste) stores the ones of the base.

	//################# SENT CODE ###############

	//################# Init @aVoN,Assassin21
	public override void Initialize()
	{
		Sounds = SoundsTable();
		chevron_posd = ChevronPosd();
		chevron_poss = ChevronPoss();
		util.PrecacheModel( Models.Base );
		util.PrecacheModel( Models.Chevron );
		SetModel( Models.Base );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		base.Initialize(); // BaseClass Initialize call
		AddChevron();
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
		{
			StarGate.ReloadSystem( groupsystem );
		}
	}

	public override void GateWireInputs( bool groupsystem )
	{
		CreateWireInputs( "Dial Address", "Dial String [STRING]", "Dial Mode", "Start String Dial", "Close", "Disable Autoclose", "Transmit [STRING]", "Activate chevron number [STRING]", "Set Point of Origin", "Disable Menu", "Event Horizon Type [STRING]", "Event Horizon Color [VECTOR]" );
	}

	public override void GateWireOutputs( bool groupsystem )
	{
		CreateWireOutputs( "Active", "Open", "Inbound", "Chevron", "Chevron Locked", "Chevrons [STRING]", "Earth Point of Origin", "Dialing Address [STRING]", "Dialing Mode", "Dialing Symbol [STRING]", "Dialed Symbol [STRING]", "Received [STRING]" );
	}

	public void WireOrigin()
	{
		if ( !Outbound && IsValid( Target ) )
		{
			SetWire( "Earth Point of Origin", Target!.IsConceptDHD() );
		}
		else
		{
			SetWire( "Earth Point of Origin", IsConceptDHD() );
		}
	}

	//################# Either allow the player to spawn this or not
	public static Entity? SpawnFunction( Entity p, TraceRes t )
	{
		if ( !t.Hit ) return null;
		var e = (StargateTollan)ents.Create( "stargate_tollan" );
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
		}
	}

	//################# Activates or deactivates a chevron @aVoN
	public override void ActivateChevron( int chev = 0, bool b = false )
	{
		if ( Chevron == null ) return;
		if ( chev >= 0 && chev < Chevron.Length && Chevron[chev] != null )
		{
			if ( b )
			{
				if ( IsValid( Chevron[chev] ) )
				{
					Chevron[chev]!.Fire( "skin", 1 );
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
				Chevron[chev]!.Fire( "skin", 0 );
				SetNWBool( "chevron" + chev, false ); // Dynamic light of the chevron
			}
		}
	}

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
				{
					SetNWBool( "ActChevronsL", true );
				}
				else
				{
					SetNWBool( "ActChevronsL", false );
				}
				if ( sound && act ) ChevronSound( 7, true, true );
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
	}

	//################# Makes chevron 7 go up and down @aVoN
	public void Chevron7Animation( bool fast = false )
	{
		// Up and down animation
		var delay = 0.4;
		if ( fast ) delay = 0;
	}

	//################# Chevron locking sound? @aVoN
	public void ChevronSound( int chev, bool fast = false, bool inbound = false )
	{
		if ( fast && !IsValid( Chevron[chev] ) ) return;
		if ( !fast && !IsValid( Chevron[7] ) ) return;
		var snd = Sounds["ChevronDHD"]; // Fast dial with DHD
		if ( !fast || inbound )
		{
			snd = Sounds["Inbound"];
		}
		EmitSound( snd, 90, math.random( 97, 104 ) );
	}

	// self.Shutdown exists (stargate_base events.lua / lib.lua test it); the extra arguments the sequences pass are ignored by the Lua
	public override bool HasShutdown => true;
	public override void ShutdownGate( bool a, bool b ) => Shutdown();
	public void Shutdown()
	{
		if ( IsValid( this ) )
		{
			SetNWBool( "ActChevronsL", false );
		}
	}

	public override double DialSlowTime( int chevs, StargateBase? caller )
	{
		var dly = 17.0;
		if ( chevs == 8 ) dly = 19;
		else if ( chevs == 9 ) dly = 21;
		if ( caller!.EventHorizonData.OpeningDelay > EventHorizonData.OpeningDelay )
		{
			dly = dly - ( caller.EventHorizonData.OpeningDelay - EventHorizonData.OpeningDelay );
		}
		dly = dly - caller.DialFastTime;
		return dly;
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "stargate_tollan", StarGate.CAP_GmodDuplicator, "Data" ) end   (the duplicator of the shim: see StargateBase PreEntityCopy)
}
