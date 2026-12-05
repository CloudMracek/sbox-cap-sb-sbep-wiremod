using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Stargate;

// ======================================================================================================================================
// lua/entities/stargate_base/init.lua, Copyright (C) 2007 aVoN
// ======================================================================================================================================

public abstract partial class StargateBase : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	//################# HEADER #################

	// Reload handler
	// Someone just entered lua_reloadents into console. Therefore, remove all stargates in the map or they will get all fucked
	// if(CurTime() > 10) then StarGate.CallReload(_) end;
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("base",true)) then return end
	// (file level, run by the loader of the Lua; the C# class is registered by the Register method of the gate classes)

	//Include
	// AddCSLuaFile("cl_init.lua"); AddCSLuaFile("shared.lua");
	// include("shared.lua"); include("modules/lib.lua"); include("modules/wire_lib.lua"); include("modules/events.lua");
	// (the files are the partial class StargateBase of StargateBase*.cs)

	// Defines
	// ENT.CDSIgnore = true; -- CDS Immunity
	protected StargateBase() { CDSIgnore = true; IsStargate = true; /* ENT.IsStargate = true (shared.lua), the field of Entity */ }
	// function ENT:gcbt_breakactions() end; ENT.hasdamagecase = true; -- GCombat invulnarability!
	public void gcbt_breakactions() { }
	public bool hasdamagecase = true;

	public Vec3[] chevron_posd =
	{
		Vector( 0, 88.2829, 104.5427 ),
		Vector( 0, 134.7614, 23.2695 ),
		Vector( 0, 118.6142, -68.3697 ),
		Vector( 0, -118.5464, -68.4004 ),
		Vector( 0, -134.9181, 22.6665 ),
		Vector( 0, -86.8867, 105.0110 ),
		Vector( 0, 0.0461, 136.2538 ),
		Vector( 0, 47.0651, -128.8588 ),
		Vector( 0, -46.6631, -128.9825 ),
	};

	public Vec3[] chevron_poss =
	{
		Vector( 6, 88.2829, 104.5427 ),
		Vector( 6, 134.7614, 23.2695 ),
		Vector( 6, 118.6142, -68.3697 ),
		Vector( 6, -118.5464, -68.4004 ),
		Vector( 6, -134.9181, 22.6665 ),
		Vector( 6, -86.8867, 105.0110 ),
		Vector( 6, 0.0461, 136.2538 ),
		Vector( 6, 47.0651, -128.8588 ),
		Vector( 6, -46.6631, -128.9825 ),
	};

	/// <summary>ENT.UnstableSound = Sound("stargate/orlin/gateflicker.wav");</summary>
	public string UnstableSound = Sound( "stargate/orlin/gateflicker.wav" );

	// ---- the fields of the gate (self.*) ----
	public bool HasRD;
	public Dictionary<string, string> Sounds = new();

	public double DHDRange, WormHoleJumpNDMG, EnergyTransInterval, MaxEnergyTransfer, ResTransInterval, MaxResTransfer, WormHoleJumpDMG, InboundDelay;
	public bool DialBlocked, DialBlockedWorld, EnergyTransfer, ResTransfer;
	public Dictionary<string, bool> ResTransferClasses = new();
	public bool GatePrivat, GateLocal, GateGalaxy, GateBlocked, Virus, Jumped, Jumping, NoxDialingType, NoxIrisReactivated, Shutingdown, Chev9Special;
	public string GateName = "", GateAddress = "", GateGroup = "";
	/// <summary>self.DialledAddress: the symbols (strings) of the address, "DIAL" at the end.</summary>
	public List<string> DialledAddress = new();
	public List<string> WireDialledAddress = new();
	public bool IsOpen, Dialling, Active, NewActive, Outbound;
	public bool WireManualDial, WireBlock, WireSpin;
	// The members the DHD reads off the gate classes that define them (self.Jamming of stargate_orlin, self.Stop and self.Gate.Moving of stargate_universe,
	// self.Ring.WireMoving of stargate_sg1 / infinity / movie / atlantis); nil (false) on a gate that does not have them.
	public virtual bool DhdJamming => false;
	public virtual bool DhdStop => false;
	public virtual bool DhdGateMoving => false;
	public virtual bool DhdRingWireMoving => false;
	public string WireEncodeSymbol = "", WireLockSymbol = "";
	/// <summary>self.DialType: {Inbound, Fast, Nox}</summary>
	public DialTypeTable DialType = new();
	public int[] WireChevrons = new int[10];
	public double EnergyConsume = 10, LastDistance, LastEnergy;
	public bool ConnectionSGU, ConnectionGalaxy;
	public double[] chev_health = Enumerable.Repeat( 5000.0, 9 ).ToArray();
	public bool[] chev_destroyed = new bool[9];
	public bool ChevDestroyed, DisAutoClose; // DisMenu: the field of Entity
	public string EventHorizonType = "", DefEventHorizonType = "";
	public string? EventHorizonKawoosh;
	/// <summary>self.CustomEHType / self.CustomEHColor / self.EHColor (TriggerInputDefault "Event Horizon Type" / "Event Horizon Color")</summary>
	public bool CustomEHType, CustomEHColor;
	public WireColor EHColor;
	/// <summary>self.WireCharters: the characters of the address of the symbol set in use (set by ChangeSystemType).</summary>
	public string WireCharters = "";
	public string RingSymbol = "";
	/// <summary>self.Target: the gate at the other end.</summary>
	public StargateBase? Target;
	/// <summary>self.EventHorizon: the event horizon entity.</summary>
	public new IGateEventHorizon? EventHorizon;
	/// <summary>self.Actions: the number of timers the RunActions made.</summary>
	public int Actions;
	/// <summary>ENT.ScrAddress / ENT.ScrSymCnt (lib.lua)</summary>
	public string ScrAddress = "H5C?W#3E*";
	public int[] ScrSymCnt = { 3, 8 };
	/// <summary>self.OrigColor (ENT:DeriveOnSetColor)</summary>
	public WireColor OrigColor = new( 255, 255, 255, 255 );
	/// <summary>self.Sequence: this gate's own copy of the Sequence table (ENT:RegisterSequenceTable).</summary>
	public StargateSequence Sequence = null!;
	/// <summary>self.Chevron[i]: the chevron entities of the gates that have nine (the Universe gate has one, which hides this).</summary>
	public Entity?[] Chevron = new Entity?[10];
	public bool Cooldown, jammed;
	/// <summary>
	/// GAP: stargate_orlin JammingGates (and StarGate.JamRemoteGate) rebind instance functions in Lua (gate.Close = DummyFunction, gate.backups.Close = the old one).
	/// A C# method cannot be rebound per instance, so each of these functions starts with the test of its flag (the flag is the rebinding, restoring the
	/// backup is clearing it). gate.AcceptInput = DummyFunction has no flag: stargate_base defines no ENT:AcceptInput, so the dummy changes nothing.
	/// </summary>
	/// <summary>The fields of the entity table other scripts read off a gate (StarGate.IsStargateOpen, IsStargateOutbound, IsStargateDialling, UnJamGate ...).</summary>
	protected override object? TblMember( string key ) => key switch
	{
		"IsOpen" => IsOpen,
		"Outbound" => Outbound,
		"Dialling" => Dialling,
		"jammed" => jammed,
		"irisclosed" => Tbl.TryGetValue( "irisclosed", out var ic ) ? ic : null,
		"Target" => Target,
		_ => null,
	};
	public bool DummyClose, DummyOpen, DummyEmergencyShutdown, DummyDeactivateStargate, DummyActivateStargate;
	/// <summary>StarGate.JamRemoteGate: localGate.ActivateStargate = function(inbound, fast) un-jams the remote gate, then calls localGate:ActivateStargate(inbound, fast) (see ActivateStargate).</summary>
	public bool JamUnjamsOnActivate;
	/// <summary>self.auto_close (never read by stargate_base; stargate_orlin JammingGates saves and clears it)</summary>
	public object? auto_close;
	/// <summary>gate.backups of JammingGates / StarGate.JamRemoteGate (only auto_close is a value; the functions are the Dummy* flags)</summary>
	public GateBackups? backups;
	/// <summary>self.LockedMDHD (a mobile DHD that is locked to this gate)</summary>
	public Entity? LockedMDHD;
	/// <summary>self.SparkEnt</summary>
	public Entity? SparkEnt;
	/// <summary>self.NextTransfer / self.NextResTransfer</summary>
	public double? NextTransfer, NextResTransfer;
	/// <summary>self.sendpos (ConvarsThink)</summary>
	Vec3? sendpos;
	public bool OnButtLock;

	/// <summary>GetConVar("stargate_group_system"):GetBool()</summary>
	protected static bool GroupSystem => GetConVar( "stargate_group_system" ).GetBool();

	//################# SENT CODE #################
	//################# Initialize
	public override void Initialize()
	{
		//################# Config
		DHDRange = StarGateCfg.Get( "dhd", "range", 1000.0 ); // Maximum range a DHD can be in before the gate says "Hey, you do not belong to me, get the fuck out"
		DialBlocked = StarGateCfg.Get( "stargate", "dial_blocked", false );
		DialBlockedWorld = StarGateCfg.Get( "stargate", "world_blocked", false );
		WormHoleJumpNDMG = StarGateCfg.Get( "stargate", "wormholejump", 3000.0 );
		EnergyTransInterval = StarGateCfg.Get( "stargate", "en_trans_interval", 0.1 );
		MaxEnergyTransfer = StarGateCfg.Get( "stargate", "max_energy_transfer", 80000.0 );
		EnergyTransfer = StarGateCfg.Get( "stargate", "energy_transfer", true );
		ResTransInterval = StarGateCfg.Get( "stargate", "res_trans_interval", 0.1 );
		MaxResTransfer = StarGateCfg.Get( "stargate", "max_res_transfer", 5000.0 );
		ResTransfer = StarGateCfg.Get( "stargate", "resource_transfer", true );

		ResTransferClasses = new();
		var classes = StarGateCfg.Get( "stargate", "res_classes", "" );
		if ( classes != "" )
			foreach ( var v in StarGateCfg.TrimExplode( classes, "," ) )
				ResTransferClasses[v.ToLowerInvariant()] = true;

		WormHoleJumpDMG = 0;
		SetNetworkedInt( "DHDRange", (int)DHDRange );
		//################# General defines and inits
		RegisterSequenceTable(); // Register a "Copy" of the self.Sequence table, so out sequence won't be mixed between Atlantis/SG1 gates
		// self.GatePrivat = self.GatePrivat or false; (GateLocal, GateGalaxy, GateName, GateAddress, GateGroup, GateBlocked likewise: the fields keep their value)
		DialledAddress = new(); // Still used for compatibility reasons
		IsOpen = false; // Still used for compatibility reasons
		Dialling = false; // Still used for compatibility reasons
		Virus = false;
		WireDialledAddress = new();
		WireManualDial = false;
		WireBlock = false;
		WireEncodeSymbol = "";
		WireLockSymbol = "";
		InboundDelay = 29.5;
		DialType = new();
		Jumped = false; // FixJumping issues
		Jumping = false; // don't allow close while jumping
		NoxDialingType = false;
		NoxIrisReactivated = false;
		Shutingdown = false;
		SetUseType( SIMPLE_USE );
		//################# Wire!
		ChangeSystemType( GroupSystem );
		WireChevrons = new int[10];
		SetChevrons( 0, 0 );
		//################# Fix for Duplicator, or the ring and chevron will look strange when loading a saved gate
		var ang = GetAngles();
		if ( ang != new Ang( 0, 0, 0 ) )
		{
			SetAngles( new Ang( 0, 0, 0 ) );
			var e = this;
			timer.Simple( 0, () =>
			{
				if ( IsValid( e ) ) e.SetAngles( ang );
			} );
		}
		//################# Set physic and entity properties
		var phys = GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.EnableMotion( false );
			phys.SetMass( 32000 ); // A stargate weights 32 tons!
		}

		// Energy support
		if ( HasRD )
		{
			AddResource( "energy", 1 );
			SetNetworkedBool( "HAS_RD", true );
		}
		EnergyConsume = 10;
		ConnectionSGU = false;
		ConnectionGalaxy = false;
		LastDistance = 0;
		LastEnergy = 0;

		// for jumper, probably temporarily, fast-code: self.SetWire is wrapped so a "Dialing Address" of an outbound gate is networked too
		SetWireHook = ( k, v ) =>
		{
			if ( k == "Dialing Address" && Outbound ) SetNetworkedString( "DialledAddress", v?.ToString() ?? "" );
		};

		EventHorizonType = EventHorizonData.Type;
		DefEventHorizonType = EventHorizonType;
		EventHorizonKawoosh = EventHorizonData.Kawoosh;
		SetNWString( "EventHorizonType", EventHorizonType );

		// I dont like it, but llapp is using think for rotation stuff, so had to do Low Proity think
		timer.Create( "LowPriorityThink" + EntIndex(), 0.5, 0, () => { if ( IsValid( this ) ) LowPriorityThink(); } );

		chev_health = Enumerable.Repeat( 5000.0, 9 ).ToArray();
		chev_destroyed = new bool[9];
		ChevDestroyed = false;

		if ( GetClass() != "stargate_supergate" )
		{
			Spark();
			StarGate.UpdateGateTemperatures( this );
		}

		SetNetworkedBool( "SG_GROUP_SYSTEM", GroupSystem );
		timer.Create( "ConvarsThink" + EntIndex(), 5.0, 0, () => { if ( IsValid( this ) ) ConvarsThink(); } );
		ConvarsThink();
		DisAutoClose = false;
		DisMenu = false;

		// if (pewpew and pewpew.NeverEverList and not table.HasValue(pewpew.NeverEverList,self.Entity:GetClass())) then table.insert(pewpew.NeverEverList,self.Entity:GetClass()); end -- pewpew support
		// (GAP: pewpew is a GMod addon S&box does not have)
	}

	/// <summary>Hook of the wrapped self.SetWire of ENT:Initialize.</summary>
	Action<string, object?>? SetWireHook;
	/// <summary>self:SetWire(k, v): the wrapper ENT:Initialize puts around it, then the SetWire of the entity.</summary>
	public new void SetWire( string k, object? v )
	{
		if ( v is int iv ) v = (double)iv; // a Lua number
		SetWireHook?.Invoke( k, v );
		base.SetWire( k, v );
	}

	/// <summary>function ENT:DeriveOnSetColor(color)</summary>
	public override void DeriveOnSetColor( WireColor color )
	{
		OrigColor = color;
	}

	//#################  Called when stargate_group_system changed
	public virtual void ChangeSystemType( bool groupsystem, bool reload = false )
	{
		GateWireInputs( groupsystem );
		GateWireOutputs( groupsystem );
		if ( groupsystem )
		{
			SetWire( "Dialing Mode", -1.0 );
			SetChevrons( 0, 0 );
			WireCharters = "A-Z0-9@#";
		}
		else
		{
			SetWire( "Dialing Mode", -1.0 );
			SetChevrons( 0, 0 );
			WireCharters = "A-Z1-9@#!";
			if ( GetGateAddress().Contains( '0' ) ) SetGateAddress( "" );
			else if ( GetGateAddress() != "" )
			{
				foreach ( var v in ents.FindByClass( "stargate_*" ) )
				{
					if ( v is StargateBase sv && this != sv && sv.IsStargate && sv.GetClass() != "stargate_supergate" && sv.GetGateAddress() != "" )
					{
						var address = GetGateAddress();
						var a = sv.GetGateAddress().Select( c => c.ToString() ).ToArray(); // string.Explode("",v:GetGateAddress())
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

	public virtual void GateWireInputs( bool groupsystem )
	{
		CreateWireInputs( "Dial Address", "Dial String [STRING]", "Dial Mode", "Start String Dial", "Close", "Disable Autoclose", "Disable Menu", "Transmit [STRING]" );
	}

	public virtual void GateWireOutputs( bool groupsystem )
	{
		CreateWireOutputs( "Active", "Open", "Inbound", "Chevron", "Chevron Locked", "Chevrons [STRING]", "Dialing Address [STRING]", "Dialing Mode", "Dialing Symbol [STRING]", "Dialed Symbol [STRING]", "Received [STRING]" );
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
		StarGate.WireRD.OnRemove( this );
		RemoveGateFromList();
	}

	public virtual void LowPriorityThink()
	{
		// have energy check for energy and eat it at same time, shorter code
		if ( Outbound )
		{
			if ( HasRD && IsOpen && IsValid( EventHorizon as Entity ) && EventHorizon!.IsOpen() )
			{
				if ( !HaveEnergy() ) Disconnect();
			}
		}
		if ( !IsOpen && Jumped ) Jumped = false;
		if ( !IsOpen && WormHoleJumpDMG > 0 ) WormHoleJumpDMG = 0;
		if ( HasRD )
		{
			var energy = GetResource( "energy" );
			if ( GetNetworkedInt( "RD_ENERGY", 0 ) != energy )
			{
				SetNetworkedInt( "RD_ENERGY", (int)energy );
			}
		}
	}

	//################# Server convars to client by AlexALX
	/// <summary>ENT:OnEventHorizonType(eh, reset, type, Data): called by event_horizon EHType when the gate class defines it.</summary>
	public virtual void OnEventHorizonType( IGateEventHorizon eh, bool reset, string type, EventHorizonType? Data ) { }

	public virtual void ConvarsThink( bool send = false )
	{
		if ( !IsValid( this ) ) return;

		var convar = GetConVar( "stargate_candial_groups_dhd" ).GetInt();
		if ( send || convar != GetNetworkedInt( "CANDIAL_GROUP_DHD" ) )
		{
			if ( send ) SetNetworkedInt( "CANDIAL_GROUP_DHD", 0 );
			SetNetworkedInt( "CANDIAL_GROUP_DHD", convar );
		}
		convar = GetConVar( "stargate_candial_groups_menu" ).GetInt();
		if ( send || convar != GetNetworkedInt( "CANDIAL_GROUP_MENU" ) )
		{
			if ( send ) SetNetworkedInt( "CANDIAL_GROUP_MENU", 0 );
			SetNetworkedInt( "CANDIAL_GROUP_MENU", convar );
		}
		convar = GetConVar( "stargate_sgu_find_range" ).GetInt();
		if ( send || convar != GetNetworkedInt( "SGU_FIND_RANDE" ) )
		{
			if ( send ) SetNetworkedInt( "SGU_FIND_RANDE", 0 );
			SetNetworkedInt( "SGU_FIND_RANDE", convar );
		}
		var convarb = GetConVar( "stargate_group_system" ).GetBool();
		if ( send || convarb != GetNetworkedBool( "SG_GROUP_SYSTEM" ) )
		{
			if ( send ) SetNetworkedInt( "SG_GROUP_SYSTEM", 0 );
			SetNetworkedBool( "SG_GROUP_SYSTEM", convarb );
			if ( !send ) ChangeSystemType( convarb, true ); // reload
		}
		convar = GetConVar( "stargate_block_address" ).GetInt();
		if ( send || convar != GetNetworkedInt( "SG_BLOCK_ADDRESS" ) )
		{
			if ( send ) SetNetworkedInt( "SG_BLOCK_ADDRESS", 0 );
			SetNetworkedInt( "SG_BLOCK_ADDRESS", convar );
		}
		convar = GetConVar( "stargate_energy_dial" ).GetInt();
		if ( send || convar != GetNetworkedInt( "SG_ENERGY" ) )
		{
			if ( send ) SetNetworkedInt( "SG_ENERGY", 0 );
			SetNetworkedInt( "SG_ENERGY", convar );
		}
		convar = GetConVar( "stargate_energy_dial_spawner" ).GetInt();
		if ( send || convar != GetNetworkedInt( "SG_ENERGY_SP" ) )
		{
			if ( send ) SetNetworkedInt( "SG_ENERGY_SP", 0 );
			SetNetworkedInt( "SG_ENERGY_SP", convar );
		}
		convar = GetConVar( "stargate_dhd_destroyed_energy" ).GetInt();
		if ( send || convar != GetNetworkedInt( "SG_ENERGY_DHD_K" ) )
		{
			if ( send ) SetNetworkedInt( "SG_ENERGY_DHD_K", 0 );
			SetNetworkedInt( "SG_ENERGY_DHD_K", convar );
		}
		convar = GetConVar( "stargate_vgui_glyphs" ).GetInt();
		if ( send || convar != GetNetworkedInt( "SG_VGUI_GLYPHS" ) )
		{
			if ( send ) SetNetworkedInt( "SG_VGUI_GLYPHS", 0 );
			SetNetworkedInt( "SG_VGUI_GLYPHS", convar );
		}
		convar = GetConVar( "stargate_atlantis_override" ).GetInt();
		if ( send || convar != GetNetworkedInt( "SG_ATL_OVERRIDE" ) )
		{
			if ( send ) SetNetworkedInt( "SG_ATL_OVERRIDE", 0 );
			SetNetworkedInt( "SG_ATL_OVERRIDE", convar );
		}
		if ( send || sendpos == null || sendpos != GetPos() )
		{
			sendpos = GetPos();
			RefreshGateList( "pos", sendpos, "vector" );
		}
	}

	//################# @Llapp
	public Entity Spark()
	{
		var spawnflags = 512;
		var maxdelay = math.Round( math.Clamp( 60, .12, 120 ) );
		var magnitude = math.Round( math.Clamp( 0.38, .5, 15 ) );
		var traillength = math.Round( math.Clamp( 0.45, .12, 15 ) );
		if ( math.Round( math.Clamp( 1, 0, 1 ) ) == 1 )
		{
			spawnflags = spawnflags + 128;
		}
		if ( math.Round( math.Clamp( 1, 0, 1 ) ) == 0 )
		{
			spawnflags = spawnflags + 256;
		}
		var e = ents.Create( "env_spark" );
		e.SetPos( GetPos() );
		e.SetAngles( GetAngles() );
		e.SetParent( this );
		e.SetKeyValue( "MaxDelay", maxdelay.ToString( System.Globalization.CultureInfo.InvariantCulture ) );
		e.SetKeyValue( "Magnitude", magnitude.ToString( System.Globalization.CultureInfo.InvariantCulture ) );
		e.SetKeyValue( "TrailLength", traillength.ToString( System.Globalization.CultureInfo.InvariantCulture ) );
		e.SetKeyValue( "spawnflags", spawnflags.ToString() );
		e.Spawn();
		e.Activate();
		SparkEnt = e;
		return e;
	}

	//################# @Llapp
	public void Sparks( int chev )
	{
		var pos = chevron_poss[chev - 1];
		var rang = math.random( -45, 45 );
		SparkEnt!.SetPos( LocalToWorld( pos ) );
		SparkEnt.SetAngles( GetAngles() + new Ang( rang, rang, 0 ) );
		SparkEnt.Fire( "SparkOnce", "", 0 );
		SparkEnt.Fire( "StartSpark", "", 0 );
	}

	//################# When it get's hurt, make it flicker etc
	public override void OnTakeDamage( Wire.Gmod.DamageInfo dmg )
	{
		if ( !IsValid( dmg.GetAttacker() ) || dmg.GetAttacker()!.GetClass() == "point_hurt" || dmg.GetAttacker()!.GetClass() == "kawoosh_hurt" || GetClass() == "stargate_orlin" ) return;
		var damage = dmg.GetDamage();

		if ( dmg.GetDamageType() == DMG_BLAST && ( !GateSpawnerSpawned && !util.tobool( GetConVar( "stargate_protect" ).GetInt() ) || GateSpawnerSpawned && !util.tobool( GetConVar( "stargate_protect_spawner" ).GetInt() ) ) )
		{
			var @class = GetClass();
			if ( @class != "stargate_supergate" && @class != "stargate_universe" && @class != "stargate_orlin" )
			{
				for ( var i = 1; i <= 9; i++ )
				{
					if ( ( LocalToWorld( chevron_posd[i - 1] ) - dmg.GetDamagePosition() ).Length < 30 )
					{
						if ( chev_health[i - 1] < 0 && !chev_destroyed[i - 1] )
						{
							chev_destroyed[i - 1] = true;
							if ( !( i == 8 || i == 9 ) )
							{
								ChevDestroyed = true;
							}
							Chevron[i]!.Remove();
							SetNWBool( "chevron" + i, false );
							if ( Active )
							{
								AbortDialling();
								if ( IsValid( EventHorizon as Entity ) )
								{
									if ( !EventHorizon!.IsOpen() )
									{
										timer.Simple( 3, () =>
										{
											if ( IsValid( this ) && IsOpen ) AbortDialling();
										} );
									}
								}
							}
							var effectdata = new EffectData();
							effectdata.Start = LocalToWorld( chevron_posd[i - 1] ); // not sure if we need a start and origin (endpoint) for this effect, but whatever
							effectdata.Origin = LocalToWorld( chevron_posd[i - 1] );
							effectdata.Scale = 2;
							util.Effect( "HelicopterMegaBomb", effectdata );
						}
						else
						{
							chev_health[i - 1] = chev_health[i - 1] - damage;
						}
					}
				}
			}
		}

		if ( dmg.GetDamageType() == DMG_BLAST )
		{
			if ( WormHoleJumpNDMG > 0 && IsValid( EventHorizon as Entity ) && EventHorizon!.IsOpen() && Outbound && !Jumped )
			{
				if ( WormHoleJumpDMG > WormHoleJumpNDMG )
				{
					if ( math.random( 1, 4 ) == 4 )
					{
						AbortDialling();
					}
					else
					{
						WormHoleJump();
					}
					WormHoleJumpDMG = 0;
					return;
				}
				else
				{
					WormHoleJumpDMG = WormHoleJumpDMG + damage * math.Rand( 0.5, 1.1 ); // bit randomise
				}
			}

			if ( damage <= 30 )
			{
				Flicker( 1 );
			}
			else if ( damage > 30 && damage <= 60 )
			{
				Flicker( 2 );
			}
			else if ( damage > 60 )
			{
				Flicker( 3 );
			}
		}

		// WormholeJump call is in gate_nuke
	}

	public void SubFlicker( bool target = false, bool jump = false, bool super = false, double? dly = null )
	{
		if ( !IsValid( this ) ) return;
		double delay = 0.5;
		if ( jump )
		{
			if ( EventHorizon!.Unstable ) return;
			delay = 4.0;
			if ( super ) delay = 6.0;
		}
		if ( dly != null ) delay = dly.Value;
		if ( Jumping && !jump ) return;
		EventHorizon!.Flicker();
		if ( target )
		{
			Target!.EventHorizon!.Flicker();
		}
		timer.Simple( delay, () =>
		{
			if ( Jumping ) return;
			if ( IsValid( EventHorizon as Entity ) && EventHorizon!.IsOpen() )
			{
				EventHorizon.Flicker( true );
				if ( IsValid( Target ) && !Target!.IsSupergate && IsValid( Target.EventHorizon as Entity ) && Target.EventHorizon!.IsOpen() )
				{
					Target.EventHorizon.Flicker( true );
				}
			}
		} );
	}

	public void Flicker( int? magnitude )
	{
		if ( !IsValid( this ) ) return;
		if ( magnitude == null ) return;
		if ( IsOpen )
		{
			if ( !IsValid( EventHorizon as Entity ) || IsValid( EventHorizon as Entity ) && !EventHorizon!.IsOpen() ) return;
			var target = false;
			if ( IsValid( Target ) && !Target!.IsSupergate && IsValid( Target.EventHorizon as Entity ) && Target.EventHorizon!.IsOpen() ) target = true;
			for ( var i = 1; i <= magnitude; i++ )
			{
				SubFlicker( target );
			}
		}
	}

	// util.AddNetworkString("StarGate.VGUI.Menu");  (file level: StargateBase.RegisterNetworkStrings, once per world)
	public static void RegisterNetworkStrings()
	{
		util.AddNetworkString( "StarGate.VGUI.Menu" );
	}

	//#################  Use - Open the Dial Menu @aVoN
	public override void Use( Entity? p )
	{
		if ( Cooldown || jammed ) return;
		if ( IsValid( p ) && p!.IsPlayer() )
		{
			if ( hook.Call( "StarGate.Player.CanDialGate", p, this ) is false ) return; // Not allowed to dial!
			if ( DisMenu ) return;
			var groupmenus = GetConVar( "stargate_group_system" ).GetBool();
			var alternatemenu = GetConVar( "stargate_different_dial_menu" ).GetBool();
			var candialg = GetConVar( "stargate_candial_groups_menu" ).GetBool();

			var allowed = true;
			if ( hook.Call( "StarGate.Player.CanModifyGate", p, this ) is false )
			{
				// He is not allowed to modify stuff!
				if ( alternatemenu )
				{
					return; // no menu
				}
				else
				{
					allowed = false;
				}
			}
			else if ( GateSpawnerProtected ) // It's a protected gate. Can this user change it?
			{
				var a = hook.Call( "StarGate.Player.CanModifyProtectedGate", p, this );
				if ( a == null ) allowed = p.IsAdmin() || game.SinglePlayer();
				else allowed = a is not false;
				if ( !allowed && alternatemenu )
				{
					return; // no menu
				}
			}

			net.Start( "StarGate.VGUI.Menu" );
			net.WriteEntity( this );
			if ( allowed )
			{
				if ( alternatemenu )
				{
					net.WriteInt( -1, 8 );
				}
				else
				{
					net.WriteInt( 0, 8 );
				}
			}
			else
			{
				net.WriteInt( 2, 8 );
				net.WriteBit( candialg );
			}
			net.Send( p );
		}
	}

	public bool CAP_CanModify( Entity? ply )
	{
		if ( !IsValid( ply ) ) return false;
		var allowed = true;
		if ( hook.Call( "StarGate.Player.CanModifyGate", ply, this ) is false )
		{
			allowed = false;
		}
		else if ( GateSpawnerProtected )
		{
			var a = hook.Call( "StarGate.Player.CanModifyProtectedGate", ply, this );
			if ( a == null ) allowed = ply!.IsAdmin() || game.SinglePlayer();
			else allowed = a is not false;
		}
		return allowed;
	}

	//##################################
	//#### Wire Inputs
	//##################################

	public virtual void TriggerInput( string k, object? v, bool mobile, Entity? mdhd, bool ignore = false )
	{
		TriggerInputDefault( k, v, mobile, mdhd );
	}

	public override void TriggerInput( string k, object? v ) => TriggerInput( k, v, false, null );

	static double Num( object? v ) => v switch { double d => d, int i => i, bool b => b ? 1 : 0, _ => 0 };

	/// <summary>string:TrimExplode("") of the Lua (StarGate.String.TrimExplode with an empty separator): the characters, each one trimmed.</summary>
	protected static List<string> TrimExplodeChars( string s )
	{
		s = Regex.Replace( s, "^\\s+", "" );
		return s.Select( c => c.ToString().Trim() ).ToList();
	}

	//################# Wire input @aVoN
	public void TriggerInputDefault( string k, object? v, bool mobile, Entity? mdhd )
	{
		if ( k == "Disable Autoclose" )
		{
			DisAutoClose = util.tobool( v );
			SetNWBool( "DisAutoClose", util.tobool( v ) );
		}
		else if ( k == "Disable Menu" )
		{
			DisMenu = util.tobool( v );
			SetNWBool( "DisMenu", util.tobool( v ) );
		}
		else if ( k == "Dial Address" )
		{
			if ( ( GetWire( "Dial Address", 0 ) >= 1 || mobile && IsValid( mdhd ) && mdhd!.GetWire( "Dial Address", 0 ) >= 1 ) && !Active && CheckEnergy( true, true ) )
			{
				var candialg = GetConVar( "stargate_candial_groups_wire" ).GetInt();
				if ( GetLocale() == true || GetClass() == "stargate_supergate" ) candialg = 0;
				var @char = ( (char)(int)Num( v ) ).ToString().ToUpperInvariant();
				var a = DialledAddress;
				if ( Num( v ) == StarGate.KeysConst[KEY_ENTER] && ( a.Count >= 6 && a.Count <= 9 && candialg == 1 || a.Count == 6 || a.Count == 7 && a[6] == "#" ) ) // Enter Key
				{
					if ( a.Count == 6 || a.Count == 7 && a[6] != "#" )
					{
						DialledAddress.Add( "#" );
					}
					if ( DialledAddress.Count >= 7 && DialledAddress.Count <= 9 )
					{
						DialledAddress.Add( "DIAL" );
						var fast = GetWire( "Dial Mode", 0 ) == 1;
						var nox = GetWire( "Dial Mode", 0 ) >= 2;
						if ( mobile && IsValid( mdhd ) ) { fast = mdhd!.GetWire( "Dial Mode", 0 ) >= 1; nox = mdhd.GetWire( "Dial Mode", 0 ) >= 2; }
						if ( GetClass() == "stargate_orlin" ) fast = true; // orlin is ALWAYS dialling fast!
						if ( GetClass() == "stargate_supergate" && nox ) { nox = false /* Lua: nox = fasle (an undefined global, nil) */; fast = true; }
						if ( nox )
						{
							SetDialMode( false, true, true ); // If DialMode is 0, we dial slowly, if Dial Mode is greater we dial fast
							NoxDialingType = true;
							NoxStartDialling();
						}
						else
						{
							SetDialMode( false, fast ); // If DialMode is 0, we dial slowly, if Dial Mode is greater we dial fast
							StartDialling();
						}
					}
				}
				else if ( Num( v ) == 127 ) // Backspace key
				{
					if ( DialledAddress.Count > 0 ) DialledAddress.RemoveAt( DialledAddress.Count - 1 );
				}
				else if ( Regex.IsMatch( @char, "[" + WireCharters + "]" ) ) // Only alphanumerical and the @, #
				{
					if ( DialledAddress.Count < 9 && !DialledAddress.Contains( @char ) )
					{
						DialledAddress.Add( @char );
					}
				}
				else if ( ( Num( v ) == StarGate.KeysConst[KEY_ENTER] || Num( v ) == StarGate.KeysConst[KEY_BACKSPACE] ) && Active && !IsShutdown() )
				{
					AbortDialling();
				}
			}
		}
		else if ( k == "Start String Dial" )
		{
			if ( ( GetWire( "Start String Dial", 0 ) >= 1 || mobile && IsValid( mdhd ) && mdhd!.GetWire( "Start String Dial", 0 ) >= 1 ) && !Active && CheckEnergy( true, true ) )
			{
				var candialg = GetConVar( "stargate_candial_groups_wire" ).GetInt();
				if ( GetLocale() == true || GetClass() == "stargate_supergate" ) candialg = 0;
				var a = TrimExplodeChars( GetWireString( "Dial String", "" ).ToUpperInvariant() );
				if ( mobile && IsValid( mdhd ) ) a = TrimExplodeChars( mdhd!.GetWireString( "Dial String", "" ).ToUpperInvariant() );
				if ( a.Count >= 6 && a.Count <= 9 && candialg == 1 || a.Count == 6 || a.Count == 7 && a[6] == "#" )
				{
					var abort = false;
					DialledAddress = new();
					foreach ( var v2 in a )
					{
						if ( !abort && !DialledAddress.Contains( v2 ) && Regex.IsMatch( v2, "[" + WireCharters + "]" ) )
						{
							DialledAddress.Add( v2 );
						}
						else
						{
							abort = true;
						}
					}
					if ( !abort )
					{
						if ( a.Count == 6 || a.Count == 7 && a[6] != "#" )
						{
							DialledAddress.Add( "#" );
						}
						if ( DialledAddress.Count >= 7 && DialledAddress.Count <= 9 )
						{
							DialledAddress.Add( "DIAL" );
							var fast = GetWire( "Dial Mode", 0 ) == 1;
							var nox = GetWire( "Dial Mode", 0 ) >= 2;
							if ( mobile && IsValid( mdhd ) ) { fast = mdhd!.GetWire( "Dial Mode", 0 ) >= 1; nox = mdhd.GetWire( "Dial Mode", 0 ) >= 2; }
							if ( GetClass() == "stargate_orlin" ) fast = true; // orlin is ALWAYS dialling fast!
							if ( GetClass() == "stargate_supergate" && nox ) { nox = false /* Lua: nox = fasle (an undefined global, nil) */; fast = true; }
							if ( nox )
							{
								SetDialMode( false, true, true ); // If DialMode is 0, we dial slowly, if Dial Mode is greater we dial fast
								NoxDialingType = true;
								NoxStartDialling();
							}
							else
							{
								SetDialMode( false, fast ); // If DialMode is 0, we dial slowly, if Dial Mode is greater we dial fast
								StartDialling();
							}
						}
					}
				}
			}
		}
		else if ( k == "Close" )
		{
			if ( Num( v ) >= 1 )
			{
				if ( WireManualDial )
				{
					var n = WireDialledAddress.Count;
					var action = Sequence.New();
					action = Sequence.OnButtonDialFail( n, true );
					action = action + Sequence.DialFail( false, true );
					RunActions( action );
				}
				else
				{
					AbortDialling();
				}
			}
		}
		else if ( k == "Set Point of Origin" )
		{
			if ( Num( v ) == 1 )
			{
				SetNetworkedInt( "Point_of_Origin", 1 );
			}
			else if ( Num( v ) >= 2 )
			{
				SetNetworkedInt( "Point_of_Origin", 2 );
			}
			else
			{
				SetNetworkedInt( "Point_of_Origin", 0 );
			}
		}
		else if ( k == "Transmit" )
		{
			if ( IsOpen && IsValid( Target ) && Target!.IsStargate && Target.IsOpen )
			{
				Target.SetWire( "Received", v );
			}
		}
		else if ( k == "Event Horizon Type" )
		{
			if ( v is string vs && StarGate.EventHorizonTypes.ContainsKey( vs ) && !IsSuperGate )
			{
				EventHorizonType = vs;
				SetNWString( "EventHorizonType", EventHorizonType );
				if ( IsValid( EventHorizon as Entity ) )
				{
					EventHorizon!.EHType( true );
				}
				if ( vs == DefEventHorizonType )
				{
					CustomEHType = false;
				}
				else
				{
					CustomEHType = true;
				}
			}
		}
		else if ( k == "Event Horizon Color" )
		{
			CustomEHColor = true;
			var vv = (Vec3)v!;
			if ( vv.X == 0 && vv.Y == 0 && vv.Z == 0 )
			{
				var type = EventHorizonType;
				StarGate.EventHorizonTypes.TryGetValue( type, out var Data );
				if ( Data != null && Data.Color != default )
				{
					vv = Vector( Data.Color.R, Data.Color.G, Data.Color.B );
					CustomEHColor = false;
				}
			}
			EHColor = Color( vv.X, vv.Y, vv.Z );
			SetNWVector( "EHColor", vv );
			if ( IsValid( EventHorizon as Entity ) )
			{
				EventHorizon!.SetEHColor( EHColor );
			}
		}
	}

	/// <summary>self.IsSuperGate: the Lua tests this spelling in "Event Horizon Type", but stargate_supergate sets ENT.IsSupergate; so it is always nil there (kept as it is).</summary>
	public bool IsSuperGate;

	//################# Wire ouput - Relay to a mobile DHD @aVoN
	public void WireOutput( string k, object? v )
	{
		if ( DHDRange == 0 || !IsValid( this ) ) return;
		if ( IsValid( LockedMDHD ) )
		{
			LockedMDHD!.SetWire( k, v );
		}
		else
		{
			var pos = GetPos();
			foreach ( var e in ents.FindByClass( "mobile_dhd" ) )
			{
				if ( IsValid( e ) && !IsValid( e["LockedGate"] as Entity ) )
				{
					var e_pos = e.GetPos();
					var dist = ( e_pos - pos ).Length;
					if ( dist <= DHDRange )
					{
						var add = true;
						foreach ( var gate in GetAllGates() )
						{
							if ( gate != this && ( gate.GetPos() - e_pos ).Length < dist && !IsValid( ( (StargateBase)gate ).LockedMDHD ) )
							{
								add = false;
								break;
							}
						}
						if ( add )
						{
							e.SetWire( k, v );
						}
					}
				}
			}
		}
	}

	//################# If DHD is concept added by AlexALX
	public bool IsConceptDHD()
	{
		if ( GetClass() == "stargate_atlantis" || GetClass() == "stargate_universe" ) return true;
		if ( GetNetworkedInt( "Point_of_Origin", 0 ) == 1 )
		{
			return true;
		}
		else if ( GetNetworkedInt( "Point_of_Origin", 0 ) >= 2 )
		{
			return false;
		}
		foreach ( var v in FindDHD() )
		{
			if ( v.IsValid() && v.GetClass() == "dhd_concept" )
			{
				return true;
			}
		}
		if ( FindDHD().Count == 0 ) return true;
		return false;
	}

	//######################## @Alex, aVoN -- snap gates to cap ramps
	public virtual Entity? CartersRamps( TraceRes t )
	{
		var e = t.Entity;
		if ( !IsValid( e ) ) return null;
		var RampOffset = StarGate.RampOffsetGates;
		var mdl = e!.GetModel();
		if ( RampOffset.TryGetValue( mdl, out var off ) )
		{
			var i = 1;
			// Check, if there is already a gate snapped to it...
			foreach ( var v in StarGate.GetConstrainedEnts( e, 2 ) ?? new List<Entity>() )
			{
				if ( IsValid( v ) && v.GetClass().Contains( "stargate_" ) )
				{
					if ( off.Length >= 3 && i == 1 ) i = 3; else return null;
				}
			}
			// Freeze ramp
			var phys = e.GetPhysicsObject();
			if ( phys != null && phys.IsValid() )
			{
				phys.EnableMotion( false );
			}
			if ( off.Length > i && off[i] is Ang ang ) // RampOffset[mdl][i+1]
			{
				SetAngles( e.GetAngles() + ang );
			}
			else
			{
				SetAngles( e.GetAngles() );
			}
			SetPos( e.LocalToWorld( (Vec3)off[i - 1] ) );
			constraint.Weld( this, e, 0, 0, 0, true );
			e.CDSIgnore = true; // Fixes Combat Damage System destroying Ramps - http://mantis.39051.vs.webtropia.com/view.php?id=45
			return e;
		}
		return null;
	}

	//######################## Check if gate in ramp (for gatespawner) by AlexALX
	public bool CheckRamp()
	{
		if ( GetClass() == "stargate_orlin" || GetClass() == "stargate_supergate" ) return false;
		foreach ( var e in ents.FindInSphere( GetPos(), 100 ) )
		{
			if ( e["IsRamp"] is true )
			{
				constraint.Weld( this, e, 0, 0, 0, true );
				break;
			}
		}
		return true;
	}

	// simple energy transfer function @AlexALX
	public double TransferResource( string? resname, double? value_ )
	{
		if ( resname == null ) return -1;
		resname = resname.ToLowerInvariant();
		var value = value_;
		var is_energy = ( resname == "energy" );
		var Transfer = EnergyTransfer;
		var NextTransfer_ = NextTransfer;
		var MaxTransfer = MaxEnergyTransfer;
		if ( !is_energy )
		{
			Transfer = ResTransfer;
			NextTransfer_ = NextResTransfer;
			MaxTransfer = MaxResTransfer;
		}
		if ( !HasRD || value == null || !Transfer ) return -1;
		if ( !is_energy && ResTransferClasses.Count > 0 && !ResTransferClasses.ContainsKey( resname ) ) return -1;
		if ( NextTransfer_ != null && NextTransfer_ > CurTime() ) return 0;
		if ( IsOpen && IsValid( Target ) && Target!.IsOpen )
		{
			var origin = this;
			var target = Target;
			var val = value.Value;
			if ( val < 0 )
			{
				val = val * -1;
				origin = Target;
				target = this;
			}
			if ( MaxTransfer > 0 && val > MaxTransfer ) val = MaxTransfer;
			if ( StarGate.WireRD.Connected( target ) && origin.GetResource( resname ) > 0 )
			{
				// we can only transport energy at both ends due to stargate rules, also if there is iris then block tranfser
				if ( !is_energy && !origin.Outbound || origin.IsBlocked( true ) || target.IsBlocked( true ) ) return 0;
				var energy = origin.GetResource( resname );
				var capacity = target.GetNetworkCapacity( resname );
				var tenergy = target.GetResource( resname );
				if ( val > capacity ) val = capacity;
				if ( energy < val ) val = energy;
				if ( tenergy + val > capacity ) val = capacity - tenergy;
				if ( val > 0 )
				{
					origin.ConsumeResource( resname, val );
					target.SupplyResource( resname, val );
					if ( is_energy )
					{
						NextTransfer = CurTime() + EnergyTransInterval;
					}
					else
					{
						NextResTransfer = CurTime() + ResTransInterval;
					}
					return val;
				}
			}
		}
		return 0;
	}

	/// <summary>function ENT:FakeDelay() return true end;</summary>
	public bool FakeDelay() => true;

	/// <summary>self[variable]: the field of the gate class of that name (RingInbound, ChevLight, Classic, AtlType, Chev9Special), else the table of the entity. The gate classes that have such fields override these (no reflection in S&amp;box).</summary>
	protected virtual bool TryGetSaveVar( string name, out object? value ) { value = null; return false; }
	protected virtual bool TrySetSaveVar( string name, object? value ) => false;
	object? SaveVar( string name )
	{
		if ( TryGetSaveVar( name, out var v ) ) return v;
		return this[name];
	}
	void SaveVar( string name, object? value )
	{
		if ( !TrySetSaveVar( name, value ) ) this[name] = value;
	}

	static readonly string[] SaveVars = { "RingInbound", "ChevLight", "Classic", "AtlType", "Chev9Special" };

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();

		if ( IsGroupStargate )
		{
			if ( ChevDestroyed )
			{
				dupeInfo["ChevDestroyed"] = ChevDestroyed;
			}

			for ( var key = 1; key <= chev_destroyed.Length; key++ )
			{
				var value = chev_destroyed[key - 1];
				if ( value )
				{
					if ( !dupeInfo.ContainsKey( "chev_destroyed" ) ) dupeInfo["chev_destroyed"] = new Dictionary<int, bool>();
					( (Dictionary<int, bool>)dupeInfo["chev_destroyed"]! )[key] = value;
				}
			}
		}

		foreach ( var variable in SaveVars )
		{
			if ( SaveVar( variable ) is { } sv && !( sv is false ) )
			{
				dupeInfo[variable] = sv;
			}
		}

		if ( CustomEHColor )
		{
			dupeInfo["CustomEHColor"] = EHColor;
		}
		if ( CustomEHType )
		{
			dupeInfo["CustomEHType"] = EventHorizonType;
		}

		duplicator.StoreEntityModifier( this, "StarGateExtraDupeInfo", dupeInfo );
		StarGate.WireRD.PreEntityCopy( this );
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }

		if ( Ent.EntityMods.TryGetValue( "StarGateExtraDupeInfo", out var di ) && di is Dictionary<string, object?> dupeInfo )
		{
			if ( IsGroupStargate )
			{
				if ( dupeInfo.TryGetValue( "ChevDestroyed", out var cd ) && cd is true )
				{
					ChevDestroyed = true;
				}

				if ( dupeInfo.TryGetValue( "chev_destroyed", out var cds ) && cds is Dictionary<int, bool> d )
				{
					foreach ( var (key, value) in d )
					{
						chev_destroyed[key - 1] = value;
					}
				}
			}

			foreach ( var variable in SaveVars )
			{
				if ( dupeInfo.TryGetValue( variable, out var val ) && val != null && !( val is false ) )
				{
					SaveVar( variable, val );
				}
			}

			if ( dupeInfo.TryGetValue( "CustomEHColor", out var ehc ) && ehc is WireColor c )
			{
				var col = Vector( c.R, c.G, c.B );
				TriggerInput( "Event Horizon Color", col );
			}
			if ( dupeInfo.TryGetValue( "CustomEHType", out var eht ) && eht != null )
			{
				TriggerInput( "Event Horizon Type", eht );
			}
		}

		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}
}

/// <summary>gate.backups = {} of JammingGates.</summary>
public sealed class GateBackups
{
	public object? auto_close;
}
