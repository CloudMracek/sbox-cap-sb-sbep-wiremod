using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Dhd;

/*
	DHD SENT for GarrysMod10
	Copyright (C) 2007  aVoN

	GNU General Public License v3 or later, see the Lua original (lua/entities/dhd_base/init.lua).
*/

/*
	DHD Base
	Copyright (C) 2011 Madman07
*/

/// <summary>lua/entities/dhd_base/init.lua (server part of ENT.Base = "dhd_base"). It is what <see cref="IGateDhd"/> stands for in stargate_base.</summary>
public abstract class DhdBase : DhdBaseCommon, IGateDhd
{
	/// <summary>tonumber(v) or 0 for wire values and concommand arguments</summary>
	static double ToNum( object? v ) => v switch { double d => d, int n => n, bool b => b ? 1 : 0, string str => Lua.ToNumber( str ) ?? 0, _ => 0 };

	//################# HEADER #################
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("base")) then return end

	//################# Include
	// AddCSLuaFile("cl_init.lua"); AddCSLuaFile("shared.lua"); include("shared.lua");
	// Defines
	public bool CDSIgnore = true; // Make it undestroyable by Combad Damage System
	public void gcbt_breakactions() { }
	public bool hasdamagecase = true; // GCombat invulnarability!

	//################# SENT CODE #################
	public string Model = "models/MarkJaw/dhd_new/dhd_base.mdl";
	public string ModelBroken = "models/MarkJaw/dhd_new/dhd_open.mdl";
	public string PlorkSound = "stargate/dhd_sg1.mp3"; // The old sound
	/// <summary>ENT.LockSound: a path, or nil / false (the Universe DHD sets false) for none.</summary>
	public string? LockSound = "stargate/stargate/dhd/dhd_usual_dial.wav";
	public int SkinNumber = 0;
	/// <summary>ENT.SkinBase (nil in the base)</summary>
	public int? SkinBase;
	public double Healthh = 500;
	/// <summary>ENT.ChevSounds (nil in the base)</summary>
	public string[]? ChevSounds;

	public string[] ChevronModel = { // Oh Mark, why u didnt named buttons in same order, like for concept DHD?
		"models/MarkJaw/dhd_new/buttons/b33.mdl",
		"models/MarkJaw/dhd_new/buttons/b34.mdl",
		"models/MarkJaw/dhd_new/buttons/b35.mdl",
		"models/MarkJaw/dhd_new/buttons/b36.mdl",
		"models/MarkJaw/dhd_new/buttons/b37.mdl",
		"models/MarkJaw/dhd_new/buttons/b38.mdl",
		"models/MarkJaw/dhd_new/buttons/b20.mdl",
		"models/MarkJaw/dhd_new/buttons/b21.mdl",
		"models/MarkJaw/dhd_new/buttons/b22.mdl",
		"models/MarkJaw/dhd_new/buttons/b23.mdl",
		"models/MarkJaw/dhd_new/buttons/b24.mdl",
		"models/MarkJaw/dhd_new/buttons/b25.mdl",
		"models/MarkJaw/dhd_new/buttons/b26.mdl",
		"models/MarkJaw/dhd_new/buttons/b27.mdl",
		"models/MarkJaw/dhd_new/buttons/b28.mdl",
		"models/MarkJaw/dhd_new/buttons/b29.mdl",
		"models/MarkJaw/dhd_new/buttons/b30.mdl",
		"models/MarkJaw/dhd_new/buttons/b31.mdl",
		"models/MarkJaw/dhd_new/buttons/b32.mdl",
		"models/MarkJaw/dhd_new/buttons/b14.mdl",
		"models/MarkJaw/dhd_new/buttons/b15.mdl",
		"models/MarkJaw/dhd_new/buttons/b16.mdl",
		"models/MarkJaw/dhd_new/buttons/b17.mdl",
		"models/MarkJaw/dhd_new/buttons/b18.mdl",
		"models/MarkJaw/dhd_new/buttons/b19.mdl",
		"models/MarkJaw/dhd_new/buttons/b1.mdl",
		"models/MarkJaw/dhd_new/buttons/b2.mdl",
		"models/MarkJaw/dhd_new/buttons/b3.mdl",
		"models/MarkJaw/dhd_new/buttons/b4.mdl",
		"models/MarkJaw/dhd_new/buttons/b5.mdl",
		"models/MarkJaw/dhd_new/buttons/b6.mdl",
		"models/MarkJaw/dhd_new/buttons/b7.mdl",
		"models/MarkJaw/dhd_new/buttons/b8.mdl",
		"models/MarkJaw/dhd_new/buttons/b9.mdl",
		"models/MarkJaw/dhd_new/buttons/b10.mdl",
		"models/MarkJaw/dhd_new/buttons/b11.mdl",
		"models/MarkJaw/dhd_new/buttons/b12.mdl",
		"models/MarkJaw/dhd_new/buttons/b13.mdl",
		"models/MarkJaw/dhd_new/buttons/dialorb.mdl"
	};

	/// <summary>ENT.ChevronNumber: the Lua has the keys 0 and "0" (1 and "1" ...) for the same number, a string key here.</summary>
	public Dictionary<string, int> ChevronNumber = new()
	{
		["!"] = 1,
		["0"] = 1,
		["1"] = 2,
		["2"] = 3,
		["3"] = 4,
		["4"] = 5,
		["5"] = 6,
		["6"] = 7,
		["7"] = 8,
		["8"] = 9,
		["9"] = 10,
		["A"] = 11,
		["B"] = 12,
		["C"] = 13,
		["D"] = 14,
		["E"] = 15,
		["F"] = 16,
		["G"] = 17,
		["H"] = 18,
		["I"] = 19,
		["J"] = 20,
		["K"] = 21,
		["L"] = 22,
		["M"] = 23,
		["N"] = 24,
		["O"] = 25,
		["#"] = 26,
		["P"] = 27,
		["Q"] = 28,
		["R"] = 29,
		["S"] = 30,
		["T"] = 31,
		["U"] = 32,
		["V"] = 33,
		["W"] = 34,
		["X"] = 35,
		["Y"] = 36,
		["Z"] = 37,
		["@"] = 38,
		["DIAL"] = 39
	};

	// The fields the Lua sets on self
	public List<string> DialledAddress = new(); // The address, the DHD shall dial
	public bool busy;
	public bool WireNoSound;
	public double? Range;
	public bool Destroyed;
	public bool DisRingRotate;
	public bool DisMenu;
	public bool Disabled { get; set; }
	public bool ButtonsMode;
	public bool DisableBtns, DisableMainBut;
	public bool WireNoIris;
	public bool Light;
	public bool GateSpawnerSpawned;
	public bool Outbound, Dialling;
	public StargateBase? Target { get; set; }
	public StargateBase? LockedGate { get; set; }
	public Entity? LastPlayer;
	/// <summary>self.Chevron[i] (1 based, index 0 is the nil of the Lua)</summary>
	public Entity?[] Chevron = Array.Empty<Entity?>();
	public List<Entity> SpawnedChevs = new();

	// IGateDhd (the members the gate reads off a DHD)
	bool IGateDhd.IsGroupDHD => IsGroupDHD;
	bool IGateDhd.Destroyed => Destroyed;
	bool IGateDhd.Disabled => Disabled;

	/// <summary>self.Chevron[self.ChevronNumber[btn]]: nil without such a button.</summary>
	Entity? ChevronOf( string? btn )
	{
		if ( btn == null || !ChevronNumber.TryGetValue( btn, out var n ) ) return null;
		return n >= 0 && n < Chevron.Length ? Chevron[n] : null;
	}

	//################# Initialize @aVoN
	public override void Initialize()
	{
		DialledAddress = new List<string>(); // The address, the DHD shall dial
		busy = false;
		//util.PrecacheModel(self.Model);
		util.PrecacheSound( PlorkSound );
		if ( ChevSounds != null )
		{
			for ( var i = 1; i <= ChevSounds.Length; i++ )
			{
				util.PrecacheSound( ChevSounds[i - 1] );
			}
		}
		SetModel( Model );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );
		WireNoSound = false;
		if ( IsDHDSg1 )
		{
			CreateWireInputs( "Press Button", "Disable Menu", "Hide Letters", "Disable Ring Rotation", "Wire Disable DHD Sound", "Buttons Mode", "Lock Buttons", "Lock Main Button", "Lock to Gate [ENTITY]", "Disable DHD" );
		}
		else if ( IsDHDAtl && !IsCityDHD )
		{
			CreateWireInputs( "Press Button", "Disable Menu", "Hide Letters", "Slow Mode", "Wire Disable DHD Sound", "Buttons Mode", "Lock Buttons", "Lock Main Button", "Lock to Gate [ENTITY]", "Disable DHD" );
		}
		else if ( IsCityDHD )
		{
			CreateWireInputs( "Press Button", "Disable Menu", "Hide Letters", "Slow Mode", "Wire Disable DHD Sound", "Disable Iris Toggle", "Buttons Mode", "Lock Buttons", "Lock Main Button", "Lock to Gate [ENTITY]", "Disable DHD" );
		}
		else
		{
			CreateWireInputs( "Press Button", "Disable Menu", "Hide Letters", "Wire Disable DHD Sound", "Buttons Mode", "Lock Buttons", "Lock Main Button", "Lock to Gate [ENTITY]", "Disable DHD" );
		}
		CreateWireOutputs( "Pressed Buttons [STRING]" );
		if ( SkinBase != null )
		{
			Fire( "skin", SkinBase.Value );
		}
		Range = StarGateCfg.Get( "dhd", "range", 1000.0 );
		var phys = GetPhysicsObject();
		if ( phys.IsValid() )
		{
			phys.EnableMotion( false );
		}
		if ( IsCityDHD )
		{
			Fire( "SetBodyGroup", 1 );
			Light = false;
			WireNoIris = false;
			timer.Create( "LightThink" + EntIndex(), 0.5, 0, () => { if ( IsValid( this ) ) LightThink(); } );
			timer.Create( "EnergyThink" + EntIndex(), 3.0, 0, () => { if ( IsValid( this ) ) EnergyThink(); } );
			EnergyThink();
		}
		Destroyed = false;
		SetNetworkedBool( "SG_GROUP_SYSTEM", GetConVar( "stargate_group_system" ).GetBool() );
		SpawnChevron();
		InitButtons();
		util.PrecacheModel( ModelBroken ); // fix for delay on first broke
		DisRingRotate = false;
		LockedGate = null; // NULL
		// if (pewpew and pewpew.NeverEverList and not table.HasValue(pewpew.NeverEverList,self.Entity:GetClass())) then table.insert(pewpew.NeverEverList,self.Entity:GetClass()); end -- pewpew support
		// GAP: PewPew is not part of this port.
		Disabled = false;
		ButtonsMode = false;
	}

	/// <summary>ENT:LightThink() of dhd_city.lua (the timer of Initialize calls it on the city DHD only).</summary>
	public virtual void LightThink() { }
	/// <summary>ENT:EnergyThink() of dhd_city.lua</summary>
	public virtual void EnergyThink() { }

	public void ResetButtons()
	{
		SetNetworkedString( "ADDRESS", "" );
		SetWire( "Pressed Buttons", "" );
		DialledAddress = new List<string>();
		if ( Chevron != null )
		{
			for ( var i = 1; i < Chevron.Length; i++ )
			{
				var f = Chevron[i];
				if ( IsValid( f ) ) f!.Fire( "skin", SkinNumber );
			}
		}
	}

	public void InitButtons( bool reset = false )
	{
		if ( reset ) ResetButtons();
		// Now, check for near active gates and light up this DHD with the recently called address on this gate
		var e = FindGate();
		if ( IsValid( e ) && ( e!.IsOpen || e.Dialling || e.WireManualDial ) && ( e.DialledAddress != null || e.WireDialledAddress != null ) )
		{
			for ( var i = 1; i <= 11; i++ )
			{
				string? chev;
				if ( e.WireManualDial )
				{
					chev = i <= e.WireDialledAddress.Count ? e.WireDialledAddress[i - 1] : null;
				}
				else
				{
					chev = i <= e.DialledAddress.Count ? e.DialledAddress[i - 1] : null;
				}
				if ( !e.GetNetworkedBool( "chevron" + i ) && !e.WireManualDial && chev != "DIAL" ) break;
				AddChevron( chev, true, true );
			}
		}
	}

	public Entity? SpawnChevron()
	{
		Chevron = new Entity?[ChevronModel.Length + 1];
		var pos = GetPos();
		var ang = GetAngles();
		Entity? e = null;
		for ( var i = 1; i <= ChevronModel.Length; i++ )
		{
			if ( ChevronModel[i - 1] == "" ) return e;
			e = ents.Create( "prop_dynamic" );
			//util.PrecacheModel(self.ChevronModel[i]);
			e.SetModel( ChevronModel[i - 1] );
			e.SetSolid( SOLID_VPHYSICS ); // fix zat chevron destroy
			e.SetParent( this );
			e.SetDerive( this ); // Derive Material/Color from "Parent"
			e.DrawShadow( false );
			e.SetPos( pos );
			e.SetAngles( ang );
			e.Spawn();
			e.Activate();
			e["CAP_EH_NoTouch"] = true;
			Chevron[i] = e;
			//e.Symbol = table.KeyFromValue( self.ChevronNumber, i )
			//e:SetDerive(self.Entity); -- Derive Material/Color from "Parent"
			e.Fire( "skin", SkinNumber );
		}
		return e;
	}

	//################# Stop lights @aVoN
	public void Shutdown( double delay )
	{
		var e = this;
		timer.Simple( delay,
			() =>
			{
				if ( IsValid( e ) )
				{
					e.SetNetworkedString( "ADDRESS", "" );
					e.SetWire( "Pressed Buttons", "" );
					e.DialledAddress = new List<string>();
					e.Target = null;
					timer.Remove( "_StarGate.DeactivateDHDTimer" + e.EntIndex() );
					if ( IsValid( e ) && e.Chevron != null )
					{
						for ( var i = 1; i < e.Chevron.Length; i++ )
						{
							var f = e.Chevron[i];
							if ( IsValid( f ) ) f!.Fire( "skin", e.SkinNumber );
						}
					}
				}
			}
		);
	}

	public override void OnRemove()
	{
		if ( timer.Exists( "Flicker1" + EntIndex() ) ) timer.Destroy( "Flicker1" + EntIndex() );
		if ( timer.Exists( "Flicker2" + EntIndex() ) ) timer.Destroy( "Flicker2" + EntIndex() );
		if ( timer.Exists( "RandomClose" + EntIndex() ) ) timer.Destroy( "RandomClose" + EntIndex() );
		if ( timer.Exists( "LightThink" + EntIndex() ) ) timer.Remove( "LightThink" + EntIndex() );
		if ( timer.Exists( "EnergyThink" + EntIndex() ) ) timer.Remove( "EnergyThink" + EntIndex() );
		if ( !Destroyed && Chevron != null ) { foreach ( var v in Chevron ) v?.Remove(); }
		if ( IsValid( LockedGate ) )
		{
			LockedGate!.LockedDHD = null;
			LockedGate.SetNWEntity( "LockedDHD", null ); // NULL
		}
		Remove();
	}

	//################# Wire input by AlexALX
	public override void TriggerInput( string k, object? value )
	{
		// WireLockDHD gets the entity of "Lock to Gate [ENTITY]", the other inputs are numbers
		if ( k == "Lock to Gate" ) { WireLockDHD( value as Entity ); return; }
		var v = value is Entity ? 0 : ToNum( value );
		if ( k == "Press Button" )
		{
			if ( v >= 1 )
			{
				var symbols = "A-Z1-9@#!*";
				if ( GetConVar( "stargate_group_system" ).GetBool() )
				{
					symbols = "A-Z0-9@#*";
				}
				var ch = ( (char)(int)v ).ToString().ToUpperInvariant();
				if ( v >= 128 && v <= 137 ) ch = ( (char)(int)( v - 80 ) ).ToString().ToUpperInvariant(); // numpad 0-9
				else if ( v == 139 ) ch = ( (char)42 ).ToString().ToUpperInvariant(); // numpad *
				if ( v == StarGate.KeysConst[KEY_ENTER] ) // Enter Key
				{
					PressButton( "DIAL", false, true );
				}
				else if ( v == StarGate.KeysConst[KEY_BACKSPACE] ) // Backspace key
				{
					var e = FindGate();
					if ( !IsValid( e ) ) return;
					if ( GetConVar( "stargate_dhd_close_incoming" ).GetInt() == 0 && e!.IsOpen && !e.Outbound ) return; // if incoming, then we can do nothign
					if ( e!.IsOpen )
					{
						e.AbortDialling();
					}
					else if ( e.NewActive && DialledAddress.Count > 0 )
					{
						PressButton( DialledAddress[DialledAddress.Count - 1], false, true );
					}
				}
				else if ( System.Text.RegularExpressions.Regex.IsMatch( ch, "[" + symbols + "]" ) ) // Only alphanumerical and the @, #
				{
					PressButton( ch, false, true );
				}
			}
		}
		else if ( k == "Disable Ring Rotation" || k == "Slow Mode" )
		{
			if ( v >= 1 )
			{
				DisRingRotate = true;
				SetNWBool( "DisRingRotate", true );
			}
			else
			{
				DisRingRotate = false;
				SetNWBool( "DisRingRotate", false );
			}
		}
		else if ( k == "Hide Letters" )
		{
			if ( v >= 1 )
			{
				SetNWBool( "DisGlyphs", true );
			}
			else
			{
				SetNWBool( "DisGlyphs", false );
			}
		}
		else if ( k == "Disable DHD" )
		{
			if ( v >= 1 )
			{
				if ( !Disabled ) ResetButtons();
				Disabled = true;
				SetNWBool( "Disabled", true );
				if ( IsCityDHD ) SetSkin( 0 );
			}
			else
			{
				if ( Disabled ) InitButtons( true );
				Disabled = false;
				SetNWBool( "Disabled", false );
				ButtonsMode = false;
				SetNWBool( "ButtonsMode", false );
			}
		}
		else if ( k == "Buttons Mode" )
		{
			if ( v >= 1 )
			{
				Disabled = true;
				SetNWBool( "Disabled", false );
				if ( !ButtonsMode ) ResetButtons();
				ButtonsMode = true;
				SetNWBool( "ButtonsMode", true );
			}
			else
			{
				if ( ButtonsMode ) ResetButtons();
				ButtonsMode = false;
				SetNWBool( "ButtonsMode", false );
				if ( GetWire( "Disable DHD", 0 ) < 1 )
				{
					Disabled = false;
				}
				else
				{
					SetNWBool( "Disabled", true );
				}
			}
		}
		else if ( k == "Lock Buttons" && ButtonsMode )
		{
			if ( v >= 1 )
			{
				DisableBtns = true;
				SetNWBool( "DisableBtns", true );
			}
			else
			{
				DisableBtns = false;
				SetNWBool( "DisableBtns", false );
			}
		}
		else if ( k == "Lock Main Button" && ButtonsMode )
		{
			if ( v >= 1 )
			{
				DisableMainBut = true;
			}
			else
			{
				DisableMainBut = false;
			}
		}
		else if ( k == "Wire Disable DHD Sound" )
		{
			if ( v > 0 )
			{
				WireNoSound = true;
			}
			else
			{
				WireNoSound = false;
			}
		}
		else if ( k == "Disable Iris Toggle" && GetClass() == "dhd_city" )
		{
			if ( v > 0 )
			{
				WireNoIris = true;
			}
			else
			{
				WireNoIris = false;
			}
		}
	}

	//################# Busy? Don't allow manuall input now @aVoN
	public void SetBusy( double d ) => SetBusy( d, false );

	public void SetBusy( double d, bool no_nw )
	{
		var e = this;
		var id = "DHD.UnsetBusy." + e.EntIndex();
		busy = true;
		if ( d > 1 && !no_nw ) // Delay > 1 means, only set this "Client-Side-Busy" if the gate (which already has been dialled) is telling this DHD to activate a chevron (no user shall be able to press this now for about 10 secs mostly)
		{
			// Tells clientside, that we do not want the overlay do be drawn now
			e.SetNetworkedBool( "Busy", true );
		}
		e.SetNWBool( "BusyGUI", true );
		timer.Remove( id );
		timer.Create( id, d, 1,
			() =>
			{
				if ( IsValid( e ) )
				{
					e.busy = false;
					e.SetNWBool( "Busy", false );
					e.SetNWBool( "BusyGUI", false );
				}
			}
		);
	}

	public void DestroyEffect( bool noeffect = false )
	{
		if ( Destroyed ) return;
		if ( !noeffect )
		{
			var effectdata = new EffectData();
			effectdata.SetStart( GetPos() ); // not sure if we need a start and origin (endpoint) for this effect, but whatever
			effectdata.SetOrigin( GetPos() );
			effectdata.SetScale( 2 );
			util.Effect( "HelicopterMegaBomb", effectdata );
		}

		foreach ( var v in Chevron ) { if ( IsValid( v ) ) v!.Remove(); }
		SpawnedChevs = new List<Entity>();
		busy = true;
		Destroyed = true;
		SetNWBool( "Busy", true );
		SetNWBool( "Destroyed", true );

		SetModel( ModelBroken );
		Fire( "skin", SkinNumber / 2.0 ); // CHECK THIS CODE

		var gate = FindGate();
		if ( IsValid( gate ) )
		{
			gate!.Flicker( 3 );
			gate.Flicker( 3 );
		}

		timer.Create( "Flicker1" + EntIndex(), 1, 0, () =>
		{
			if ( IsValid( this ) )
			{
				var gate = FindGate();
				if ( IsValid( gate ) )
				{
					var workingdhd = false;
					foreach ( var v in gate!.FindDHD() )
					{
						if ( v != (IGateDhd)this && !v.Destroyed ) workingdhd = true;
					}
					if ( gate.CheckEnergyDHD() ) workingdhd = true;
					if ( !workingdhd ) gate.Flicker( 1 );
				}
			}
		} );
		timer.Create( "Flicker2" + EntIndex(), 2.2, 0, () =>
		{
			if ( IsValid( this ) )
			{
				var gate = FindGate();
				if ( IsValid( gate ) )
				{
					var workingdhd = false;
					foreach ( var v in gate!.FindDHD() )
					{
						if ( v != (IGateDhd)this && !v.Destroyed ) workingdhd = true;
					}
					if ( gate.CheckEnergyDHD() ) workingdhd = true;
					if ( !workingdhd ) gate.Flicker( 1 );
				}
			}
		} );
		timer.Create( "RandomClose" + EntIndex(), 40, 0, () =>
		{
			if ( IsValid( this ) )
			{
				var gate = FindGate();
				if ( IsValid( gate ) )
				{
					var workingdhd = false;
					foreach ( var v in gate!.FindDHD() )
					{
						if ( v != (IGateDhd)this && !v.Destroyed ) workingdhd = true;
					}
					if ( gate.CheckEnergyDHD() ) workingdhd = true;
					if ( !workingdhd ) gate.AbortDialling();
				}
			}
		} );
	}

	//################# When it get's hurt, make it flicker etc
	public override void OnTakeDamage( Wire.Gmod.DamageInfo dmg )
	{
		var gate = FindGate();
		var damage = dmg.GetDamage();
		var cls = GetClass();

		if ( dmg.GetDamageType() != DMG_BLAST ) return;

		if ( !GateSpawnerSpawned && !util.tobool( GetConVar( "stargate_dhd_protect" ).GetInt() ) || GateSpawnerSpawned && !util.tobool( GetConVar( "stargate_dhd_protect_spawner" ).GetInt() ) )
		{
			Healthh = Healthh - damage / 4;
			if ( Healthh < 1 && cls != "dhd_concept" && cls != "dhd_city" ) DestroyEffect();
		}

		if ( !IsValid( gate ) ) return;

		if ( Destroyed )
		{
			if ( damage <= 30 )
			{
				gate!.Flicker( 1 );
			}
			else if ( damage > 30 && damage <= 60 )
			{
				gate!.Flicker( 2 );
			}
			else if ( damage > 60 )
			{
				gate!.Flicker( 3 );
			}
			if ( damage > 100 )
			{
				gate!.AbortDialling();
			}
			return;
		}
		else
		{
			if ( damage <= 30 )
			{
				gate!.Flicker( 1 );
			}
			else if ( damage > 30 && damage <= 60 )
			{
				gate!.Flicker( 2 );
			}
			else if ( damage > 60 )
			{
				gate!.Flicker( 3 );
			}
		}
	}

	public override void Touch( Entity ent )
	{
		if ( !IsValid( LockedGate ) )
		{
			if ( ent.GetClass().Contains( "stargate" ) )
			{
				var gate = FindGate();
				if ( IsValid( gate ) && gate == ent && !IsValid( gate!.LockedDHD as Entity ) )
				{
					LockedGate = gate;
					SetNWEntity( "LockedGate", gate );
					gate.LockedDHD = this;
					gate.SetNWEntity( "LockedDHD", this );
					var ed = new EffectData();
					ed.SetEntity( this );
					util.Effect( "propspawn", ed, true, true );
				}
			}
		}
	}

	// wiremod manual dhd assigning
	public void WireLockDHD( Entity? gate )
	{
		var g = gate as StargateBase;
		if ( IsValid( gate ) && ( g == null || !g.IsStargate || g.IsSupergate || LockedGate == gate ) ) return;
		if ( IsValid( LockedGate ) )
		{
			LockedGate!.LockedDHD = null;
			LockedGate.SetNWEntity( "LockedDHD", null ); // NULL
		}
		if ( IsValid( gate ) )
		{
			if ( IsValid( g!.LockedDHD as Entity ) )
			{
				( (DhdBase)g.LockedDHD! ).LockedGate = null;
				( (Entity)g.LockedDHD ).SetNWEntity( "LockedGate", null ); // NULL
			}
			LockedGate = g;
			SetNWEntity( "LockedGate", gate );
			g.LockedDHD = this;
			g.SetNWEntity( "LockedDHD", this );
		}
		else
		{
			LockedGate = null;
			SetNWEntity( "LockedGate", null ); // NULL
		}
	}

	//################# Finds a gate @aVoN
	public StargateBase? FindGate()
	{
		if ( Disabled ) return null;
		if ( IsValid( LockedGate ) ) return LockedGate;
		StargateBase? gate = null;
		var dist = Range;
		if ( dist == null ) return null; // NULL
		var pos = GetPos();
		foreach ( var ev in ents.FindByClass( "stargate_*" ) )
		{
			if ( ev is StargateBase v && v.IsStargate && !v.IsSupergate && ( !IsValid( v.LockedDHD as Entity ) || v.LockedDHD == (IGateDhd)this ) )
			{
				var sg_dist = ( pos - v.GetPos() ).Length;
				if ( dist >= sg_dist )
				{
					dist = sg_dist;
					gate = v;
				}
			}
		}
		return gate;
	}

	//################# Call address @aVoN
	public override void Use( Entity? p )
	{
		//Player is calling the gate and it is not busy
		if ( IsValid( p ) && p!.IsPlayer() && !busy && !Destroyed && ( !Disabled || ButtonsMode ) )
		{
			if ( !ButtonsMode )
			{
				var e = FindGate();
				if ( !IsValid( e ) || e!.jammed ) return; // Just necessary to make the hook below not being called if no gate is here to get dialled
				if ( GetConVar( "stargate_group_system" ).GetBool() && e.GetGateGroup() == "" ) return;
				if ( hook.Call( "StarGate.Player.CanDialGate", p, e ) is false ) return;
				LastPlayer = p;
				var btn = GetCurrentButton( p );
				if ( btn != null && btn != "IRIS" ) { PressButton( btn ); }
			}
			else
			{
				var btn = GetCurrentButton( p );
				if ( btn != null && ( btn == "DIAL" && !DisableMainBut || !DisableBtns && btn != "DIAL" ) ) { ButtonMode( btn ); }
				return; // return false
			}
		}
		if ( IsCityDHD && IsValid( p ) && p!.IsPlayer() && !Disabled ) // small override for IRIS, to let it press even, if gate are activated
		{
			var btn = GetCurrentButton( p );
			if ( btn != null && btn == "IRIS" && !WireNoIris )
			{
				var iris = StarGate.FindIris( FindGate() );
				if ( IsValid( iris ) ) { iris!.Toggle(); }
			}
		}
		// return false;
	}

	//################# Calling to client server convar by AlexALX
	public override bool Think()
	{
		if ( !IsValid( this ) ) return false;
		var candialg = GetConVar( "stargate_candial_groups_dhd" ).GetInt();
		if ( GetClass() == "dhd_city" ) { candialg = 1; }
		if ( candialg != GetNetworkedInt( "CANDIAL_GROUP_DHD" ) )
		{
			SetNetworkedInt( "CANDIAL_GROUP_DHD", candialg );
		}
		candialg = GetConVar( "stargate_candial_groups_menu" ).GetInt();
		if ( candialg != GetNetworkedInt( "CANDIAL_GROUP_MENU" ) )
		{
			SetNetworkedInt( "CANDIAL_GROUP_MENU", candialg );
		}
		candialg = GetConVar( "stargate_sgu_find_range" ).GetInt();
		if ( candialg != GetNetworkedInt( "SGU_FIND_RANDE" ) )
		{
			SetNetworkedInt( "SGU_FIND_RANDE", candialg );
		}
		var groupsystem = GetConVar( "stargate_group_system" ).GetBool();
		if ( groupsystem != GetNetworkedBool( "SG_GROUP_SYSTEM" ) )
		{
			SetNetworkedBool( "SG_GROUP_SYSTEM", groupsystem );
		}
		var gate = FindGate();
		if ( IsValid( gate ) )
		{
			var locale = gate!.GetLocale();
			if ( locale != GetNetworkedBool( "Locale" ) )
			{
				SetNetworkedBool( "Locale", locale );
			}
		}
		candialg = GetConVar( "stargate_dhd_letters" ).GetInt();
		if ( candialg != GetNetworkedInt( "DHD_LETTERS" ) )
		{
			SetNetworkedInt( "DHD_LETTERS", candialg );
		}

		NextThink( CurTime() + 5.0 );
		return true;
	}

	//################# Adding address @aVoN
	public void AddChevron( string? btn, bool nosound, bool lightup ) => AddChevron( btn, nosound, lightup, null, false, false );

	public void AddChevron( string? btn, bool nosound, bool lightup, StargateBase? gate, bool city, bool fail )
	{
		//if(table.getn(self.DialledAddress) < 10) then
		if ( btn == null || !DialledAddress.Contains( btn ) )
		{
			timer.Remove( "_StarGate.DeactivateDHDTimer" + EntIndex() );
			timer.Create( "_StarGate.DeactivateDHDTimer" + EntIndex(), 20, 1,
				() =>
				{
					if ( IsValid( gate ) && !gate!.IsOpen && !Outbound && !Dialling )
					{
						gate.AbortDialling();
					}
				}
			);
			if ( !city ) { DialledAddress.Add( btn! ); }
			if ( GetClass() == "dhd_city" && btn == "#" )
			{
				Chevron[ChevronNumber["DIAL"]]!.Fire( "skin", 1 );
				SetNetworkedBool( "CITYBUSY", true );
			}
			SetNetworkedString( "ADDRESS", string.Join( ",", DialledAddress ) );
			SetWire( "Pressed Buttons", GetNWString( "ADDRESS" ) );
			if ( Chevron != null && IsValid( ChevronOf( btn ) ) && lightup )
			{
				ChevronOf( btn )!.Fire( "skin", SkinNumber + 1 );
			}
			if ( IsValid( gate ) && btn != "DIAL" && lightup )
			{
				var n = DialledAddress.Count;
				var action = gate!.Sequence.New();
				action = gate.Sequence.OnButtonChevron( true, n, DialledAddress, btn!, fail, false, DisRingRotate );
				gate.RunActions( action );
			}
			if ( ( !fail || btn == "#" || DialledAddress.Count == 9 && !DialledAddress.Contains( "DIAL" ) ) && !nosound )
			{
				if ( btn == "DIAL" )
				{
					if ( LockSound != null && !fail ) { EmitSound( Sound( LockSound ), 90, math.random( 97, 103 ) ); }
				}
				else if ( GetClass() == "dhd_atlantis" || GetClass() == "dhd_city" )
				{
					if ( !DisRingRotate )
					{
						EmitSound( Sound( PlorkSound ), 130, math.random( 97, 103 ) );
					}
				}
				else
				{
					if ( ChevSounds != null )
					{
						EmitSound( ChevSounds[math.random( 1, ChevSounds.Length ) - 1], 70, math.random( 97, 103 ) );
					}
					else
					{
						EmitSound( Sound( PlorkSound ), 70, math.random( 97, 103 ) );
					}
				}
			}
		}
		//end
	}

	//################# Removing one button from address @aVoN
	public void RemoveChevron( string btn, bool lightup, StargateBase? gate )
	{
		//if(table.getn(self.DialledAddress) < 10) then
		var new_t = new List<string>();
		foreach ( var v in DialledAddress )
		{
			if ( v != btn ) // If remove any button, the Chevron 7 will be unlocked automatically!
			{
				new_t.Add( v );
			}
		}
		timer.Remove( "_StarGate.DeactivateDHDTimer" + EntIndex() );
		if ( new_t.Count > 0 )
		{
			timer.Create( "_StarGate.DeactivateDHDTimer" + EntIndex(), 20, 1,
				() =>
				{
					if ( IsValid( this ) && IsValid( gate ) && !gate!.Active && !gate.IsOpen )
					{
						gate.AbortDialling();
					}
				}
			);
		}
		if ( IsValid( gate ) && IsValid( gate!.Target ) && gate.Target!.OnButtLock )
		{
			var t = gate.Target;
			var action = t.Sequence.New();
			action = action + t.Sequence.DialFail( false, true );
			action.Add( Act.Of( t.ResetVars, 0 ) );
			t.RunActions( action );
		}
		if ( Chevron != null && IsValid( ChevronOf( btn ) ) )
		{
			ChevronOf( btn )!.Fire( "skin", SkinNumber );
		}
		if ( GetClass() == "dhd_city" && btn == "#" )
		{
			Chevron[ChevronNumber["DIAL"]]!.Fire( "skin", 0 );
			SetNetworkedBool( "CITYBUSY", false );
		}
		DialledAddress = new_t;
		SetNetworkedString( "ADDRESS", string.Join( ",", DialledAddress ) );
		SetWire( "Pressed Buttons", GetNWString( "ADDRESS" ) );
		if ( IsValid( gate ) && lightup && btn != "DIAL" )
		{
			var n = DialledAddress.Count;
			var action = gate!.Sequence.New();
			action = gate.Sequence.OnButtonChevron( false, n, DialledAddress, btn, false, false, DisRingRotate );
			gate.RunActions( action );
		}
		//self.Entity:EmitSound(Sound(self.PlorkSound),70,math.random(97,103));
		//end
	}

	// buttons mode @AlexALX
	public void ButtonMode( string btn )
	{
		if ( busy || Destroyed || !ButtonsMode ) return;
		if ( GetClass() == "dhd_city" && !GetNetworkedBool( "HasEnergy", false ) ) return;
		var nosound = WireNoSound;
		if ( DialledAddress.Contains( btn ) )
		{
			RemoveChevron( btn, false, null );
		}
		else
		{
			AddChevron( btn, nosound, true );
		}
	}

	/// <summary>e.Ring.WireMoving / e.Gate.Moving ...: the members the gate classes (stargate_sg1, infinity, movie, atlantis) define on themselves.</summary>
	static object? Member( Entity e, string key ) => e[key];

	//################# Press Button @aVoN
	// This function is also used by the USE function and the ConCommand which is getting triggered by the GUI click
	public void PressButton( string? btn, bool nolightup = false, bool no_menu = false )
	{
		if ( busy || Destroyed || Disabled ) return;
		if ( GetClass() == "dhd_city" && !GetNetworkedBool( "HasEnergy", false ) ) return;
		var e = FindGate();
		if ( !IsValid( e ) ) return;
		if ( GetConVar( "stargate_dhd_close_incoming" ).GetInt() == 0 && e!.IsOpen && !e.Outbound ) return; // if incoming, then we can do nothign
		if ( e!.Dialling && e.Active && !e.IsOpen || Member( e, "Jamming" ) != null && Member( e, "Jamming" ) is true || e.IsShutdown() ) return;
		if ( IsValid( e.EventHorizon as Entity ) && !e.EventHorizon!.IsOpen() ) return;
		if ( e.Dialling && ( Member( e, "Stop" ) != null && Member( e, "Stop" ) is true || Member( e, "Gate" ) is Entity eg && eg["Moving"] != null && eg["Moving"] is true ) || Member( e, "WireManualDial" ) != null && e.WireManualDial == true ) return;
		var num = DialledAddress.Count;
		if ( ( num == 0 || btn != "DIAL" ) && e.IsOpen ) return;
		var nosound = ( WireNoSound && no_menu );
		// #################  Random gate dialing for concept
		if ( btn != null && btn == "*" && num == 0 )
		{
			if ( e.GetClass() == "stargate_universe" ) return;
			AddChevron( btn, nosound, false, e, false, false );
			// Prepare gate
			var gates = new List<StargateBase>();
			foreach ( var ev in ents.FindByClass( "stargate_*" ) )
			{
				if ( ev is StargateBase v && v.IsStargate && e != v && !v.GatePrivat && v.GetClass() != "stargate_supegate" && v.GetClass() != "stargate_orlin" )
				{
					if ( v.GetGateGroup() == e.GetGateGroup() || v.GetLocale() == false && e.GetLocale() == false )
					{
						gates.Add( v );
					}
				}
			}
			// Select and dial gate
			var RandGate = gates.Count > 0 ? gates[math.random( 1, gates.Count ) - 1] : null; // table.Random(gates)
			string? dialaddress = null;
			if ( RandGate == null ) throw new InvalidOperationException( "attempt to index local 'RandGate' (a nil value)" );
			RandGate.AbortDialling();
			// timer.Create("DialRand"..self.EntIndex(), 1, 1, ...): self.EntIndex is the method, not its result; the Lua raises "attempt to concatenate field 'EntIndex' (a function value)" here
			// (the original bug is kept: the timer is never created and SetBusy(7) never runs)
			throw new InvalidOperationException( "attempt to concatenate field 'EntIndex' (a function value)" );
#pragma warning disable CS0162
			timer.Create( "DialRand" + EntIndex(), 1, 1, () =>
			{
				if ( RandGate.GateAddress == "" )
				{
					RandGate.GateAddress = "5GW7M2"; // hope nobody will make such adress
				}
				else
				{
					dialaddress = RandGate.GateAddress;
					if ( RandGate.GateGroup != e.GateGroup )
					{
						if ( RandGate.GateGroup.Length == 3 )
						{
							dialaddress = dialaddress + RandGate.GateGroup;
						}
						else
						{
							dialaddress = dialaddress + RandGate.GateGroup[0];
						}
					}
				}
				RemoveChevron( btn, false, null );
				e.DialGate( dialaddress!, true );
			} );
			SetBusy( 7 );
			return;
#pragma warning restore CS0162
		}
		else if ( btn != null && btn == "*" ) { return; }
		// #################  DIAL button features
		if ( btn != null && btn == "DIAL" )
		{
			if ( e.GetClass() == "stargate_orlin" && e.IsOpen || IsValid( e.Target ) && e.Target!.GetClass() == "stargate_orlin" && e.Target.IsOpen ) return;
			// Old gate still opened. Close it
			if ( IsValid( Target ) && Target!.IsOpen )
			{
				Target.AbortDialling();
				Target = null;
				SetBusy( 3.0 );
				Shutdown( 3.0 );
				return;
			}
			if ( e.IsOpen )
			{
				e.AbortDialling();
				Target = null;
				SetBusy( 3.0 );
				Shutdown( 3.0 );
				return;
			}
			if ( num == 0 )
			{
				// Open the dialling menu!
				if ( !no_menu && !DisMenu && GetConVar( "stargate_dhd_menu" ).GetInt() >= 1 )
				{
					var candialg0 = GetConVar( "stargate_candial_groups_dhd" ).GetBool();
					if ( GetClass() == "dhd_city" ) { candialg0 = true; }
					net.Start( "StarGate.VGUI.Menu" );
					net.WriteEntity( e );
					net.WriteInt( 2, 8 );
					net.WriteBit( candialg0 );
					net.Send( LastPlayer );
					SetBusy( 0.2 );
				}
				return;
			}
		}
		// #################  Usual button features
		var cls = GetClass();
		var candialg = GetConVar( "stargate_candial_groups_dhd" ).GetInt();
		if ( GetClass() == "dhd_city" ) { candialg = 1; }
		var allowed_symbols = 9;
		if ( candialg == 0 || e.GetLocale() == true )
		{
			allowed_symbols = 6;
		}
		var lightup = true;
		var fail = false;
		var remove = false;
		if ( nolightup ) { lightup = false; }
		if ( btn != null && num == 0 ) { e.Outbound = true; }
		if ( btn != null && ( ( num < allowed_symbols || allowed_symbols == 6 && num == 6 && btn == "#" ) && ( !DialledAddress.Contains( "#" ) || btn == "#" ) && ( btn != "#" || btn == "#" && ( num >= 6 && num <= 8 ) ) || btn == "DIAL" ) || btn != null && DialledAddress.Contains( btn ) && ( !DialledAddress.Contains( "#" ) || btn == "#" ) )
		{
			var atlantis = false;
			if ( IsValid( e ) && e.GetClass() == "stargate_atlantis" && DisRingRotate ) { atlantis = true; }
			if ( !DialledAddress.Contains( "DIAL" ) )
			{
				var city = false;
				if ( btn == "DIAL" && cls == "dhd_city" ) { city = true; }
				if ( DialledAddress.Contains( btn! ) )
				{
					RemoveChevron( btn!, lightup, e );
					remove = true;
				}
				else
				{
					var busy = false;
					if ( btn == "#" || num == 8 || btn == "DIAL" )
					{
						DialledAddress.Add( btn );
						if ( btn != "DIAL" )
						{
							DialledAddress.Add( "DIAL" );
						}
						e.DialledAddress = DialledAddress;
						var oldtarget = e.Target;
						if ( !e.OnButtCheckStargate() )
						{
							fail = true;
							if ( btn == "DIAL" ) { lightup = false; }
							if ( IsValid( e ) && e.CheckEnergy( false, true ) && IsValid( e.Target ) && e.Target!.IsStargate && ( e.Target.IsOpen || e.Target.Dialling == true || e.Target.IsBlocked( false, false, true ) ) || IsValid( e ) && e.IsSelfDial() )
							{
								if ( IsValid( e ) && e.CheckEnergy( false, true ) )
								{
									lightup = true;
									fail = false;
								}
								else
								{
									lightup = false;
									fail = true;
								}
							}
						}
						var dly = 0.8;
						if ( atlantis )
						{
							dly = 2.0;
						}
						if ( e.GetClass() == "stargate_atlantis" )
						{
							timer.Create( EntIndex() + "DelayDialLock2", dly, 1, () =>
							{
								if ( !IsValid( this ) || !IsValid( e ) ) return;
								if ( lightup == true && fail == false && IsValid( e.Target ) && !( e.Target!.IsOpen || e.Target.Dialling == true || e.Target.IsBlocked( false, false, true ) ) )
								{
									e.OnButtLockStargate( oldtarget );
								}
							} );
						}
						else
						{
							if ( lightup == true && fail == false && IsValid( e.Target ) && !( e.Target!.IsOpen || e.Target.Dialling == true || e.Target.IsBlocked( false, false, true ) ) )
							{
								e.OnButtLockStargate( oldtarget );
							}
						}
						e.DialledAddress = new List<string>();
						DialledAddress.RemoveAt( DialledAddress.Count - 1 );
						if ( btn != "DIAL" )
						{
							DialledAddress.RemoveAt( DialledAddress.Count - 1 );
						}
					}
					AddChevron( btn, nosound, lightup, e, city, fail );
				}
			}
			if ( !remove && IsValid( e ) && ( e.GetClass() == "stargate_sg1" || e.GetClass() == "stargate_infinity" || e.GetClass() == "stargate_movie" || atlantis ) && ( btn == "#" || num == 8 || atlantis ) && ( !DisRingRotate && GetConVar( "stargate_dhd_ring" ).GetBool() || atlantis && DisRingRotate || Member( e, "Ring" ) is Entity ring && ring["WireMoving"] is true ) )
			{
				if ( atlantis )
				{
					SetBusy( 2.0, true );
				}
				else
				{
					SetBusy( 1.5 );
				}
			}
			else
			{
				if ( btn == "#" || num == 9 )
				{
					SetBusy( 1.5 );
				}
				else
				{
					SetBusy( 0.55 );
				}
			}
			// Dial? Ok, lets dial!
			if ( IsValid( e ) )
			{
				if ( btn == "DIAL" )
				{
					timer.Remove( "_StarGate.DeactivateDHDTimer" + EntIndex() );
					if ( e.Dialling && e.Outbound && !e.IsOpen ) // Only allow outbound gates to get disabled by DHD during a call
					{
						e.AbortDialling();
						Target = null;
						SetBusy( 1.5 );
						Shutdown( 1.5 );
					}
					else
					{
						//##### We got exact 7 chevrons, C7 as chevron7 and dialbutton activated - Lets dial out, holy crap
						if ( DialledAddress.Count >= 8 && DialledAddress.Count <= 10 && cls != "dhd_city" )
						{
							e.DialledAddress = DialledAddress;
							// Set address, dialling type and start dialling
							e.OnButtDialGate();
							// Send Close UMSG for the dial menu
							if ( !no_menu && IsValid( LastPlayer ) )
							{
								umsg.Start( "StarGate.DialMenuDHDClose", LastPlayer );
								umsg.End();
							}
							Target = e; // Needs to be set, so the gate does not "relightupt" this DHD on dial
							SetBusy( 2.5 );
						}
						else if ( DialledAddress.Count >= 6 && DialledAddress.Count <= 9 && cls == "dhd_city" )
						{
							if ( DialledAddress.Count < 9 && !DialledAddress.Contains( "#" ) )
							{
								DialledAddress.Add( "#" );
								DialledAddress.Add( "DIAL" );
								e.DialledAddress = DialledAddress;
								var lightup2 = true;
								var fail2 = false;
								var snd = true;
								if ( !e.OnButtCheckStargate() )
								{
									fail2 = true;
									snd = false;
									if ( IsValid( e ) && e.CheckEnergy( false, true ) && IsValid( e.Target ) && e.Target!.IsStargate && ( e.Target.IsOpen || e.Target.Dialling == true || e.Target.IsBlocked( false, false, true ) ) || IsValid( e ) && e.IsSelfDial() )
									{
										if ( IsValid( e ) && e.CheckEnergy( false, true ) )
										{
											lightup2 = true;
											fail2 = false;
											snd = true;
										}
										else
										{
											lightup2 = false;
											fail2 = true;
										}
									}
								}
								e.DialledAddress = new List<string>();
								DialledAddress.RemoveAt( DialledAddress.Count - 1 );
								DialledAddress.RemoveAt( DialledAddress.Count - 1 );
								AddChevron( "#", nosound, lightup2, e, false, fail2 );
								double dly = 1.2, dly2 = 1.0;
								if ( atlantis )
								{
									dly = 2.5; dly2 = 2.0;
									SetBusy( 2.7 );
								}
								else
								{
									SetBusy( 1.5 );
								}
								if ( !no_menu && IsValid( LastPlayer ) )
								{
									umsg.Start( "StarGate.DialMenuDHDClose", LastPlayer );
									umsg.End();
								}
								timer.Create( EntIndex() + "DelayDialLock", dly2, 1, () =>
								{
									if ( !IsValid( this ) || !IsValid( e ) ) return;
									if ( lightup2 == true && fail2 == false && IsValid( e.Target ) && !( e.Target!.IsOpen || e.Target.Dialling == true || e.Target.IsBlocked( false, false, true ) ) )
									{
										e.OnButtLockStargate( null );
									}
								} );
								timer.Create( EntIndex() + "DelayDialSnd", dly, 1, () =>
								{
									if ( !IsValid( this ) ) return;
									if ( snd && LockSound != null && !nosound ) { EmitSound( Sound( LockSound ), 90, math.random( 97, 103 ) ); }
								} );
								timer.Create( EntIndex() + "DelayDial", dly + 0.4, 1, () =>
								{
									if ( !IsValid( this ) ) return;
									DialledAddress.Add( "DIAL" );
									SetNetworkedString( "ADDRESS", string.Join( ",", DialledAddress ) );
									SetWire( "Pressed Buttons", GetNWString( "ADDRESS" ) );
									SetNetworkedBool( "CITYBUSY", true );
									e.DialledAddress = DialledAddress;
									e.OnButtDialGate();
									Target = e; // Needs to be set, so the gate does not "relightupt" this DHD on dial
									//self:SetBusy(3.0);
								} );
							}
							else if ( DialledAddress.Count == 9 || DialledAddress.Contains( "#" ) )
							{
								DialledAddress.Add( "DIAL" );
								SetNetworkedString( "ADDRESS", string.Join( ",", DialledAddress ) );
								SetWire( "Pressed Buttons", GetNWString( "ADDRESS" ) );
								SetNetworkedBool( "CITYBUSY", true );
								e.DialledAddress = DialledAddress;
								// Set address, dialling type and start dialling
								e.OnButtDialGate();
								// Send Close UMSG for the dial menu
								if ( !no_menu && IsValid( LastPlayer ) )
								{
									umsg.Start( "StarGate.DialMenuDHDClose", LastPlayer );
									umsg.End();
								}
								Target = e; // Needs to be set, so the gate does not "relightupt" this DHD on dial
							}
						}
						else
						{
							var action = e.Sequence.New();
							action = e.Sequence.OnButtonDialFail( DialledAddress.Count - 1, true );
							action = action + e.Sequence.DialFail( false, true );
							e.RunActions( action );
							SetBusy( 1.5 );
							Shutdown( 1.5 );
						}
					}
				}
			}
			else
			{
				var action = e.Sequence.New();
				action = e.Sequence.OnButtonDialFail( DialledAddress.Count - 1, true );
				action = action + e.Sequence.DialFail( false, true );
				e.RunActions( action );
				SetBusy( 1.5 );
				Shutdown( 1.5 );
			}
		}
	}

	//################# Called by the OnScreen click function @aVoN
	/// <summary>concommand.Add("_StarGate.DHD.AddSymbol_Group", ...): made once per world by <see cref="DhdClasses.Register"/>.</summary>
	internal static void RegisterConCommands()
	{
		// concommand.Remove("_StarGate.DHD.AddSymbol_Group"); -- In case of a lua_reloadents
		concommand.Add( "_StarGate.DHD.AddSymbol_Group",
			( _, _, arg ) =>
			{
				var e = ents.GetByIndex( (int)ToNum( arg.Length > 0 ? arg[0] : null ) ) as DhdBase; // Entity
				if ( IsValid( e ) && arg.Length > 1 && arg[1] != "" )
				{
					var a2 = arg[1];
					// local num = tonumber(arg[2]); if(num) then arg[2] = num end; -- If it is a number, we make this string to a number again (a string key here: see ChevronNumber)
					if ( !e!.busy ) { e.PressButton( a2, false ); }
				}
			}
		);
	}

	//######################## @Alex, aVoN -- snap gates to cap ramps
	public virtual Entity? CartersRampsDHD( TraceRes t )
	{
		var e = t.Entity;
		if ( !IsValid( e ) ) return null;
		var RampOffset = StarGate.RampOffsetDHD;
		if ( GetClass() == "dhd_concept" )
		{
			RampOffset = StarGate.RampOffsetDHDC;
		}
		var mdl = e!.GetModel();
		if ( RampOffset.TryGetValue( mdl, out var off ) )
		{
			// Check, if there is already a gate snapped to it...
			foreach ( var v in StarGate.GetConstrainedEnts( e, 2 ) ?? new List<Entity>() )
			{
				if ( IsValid( v ) && v.GetClass().Contains( "dhd_" ) ) return null;
			}
			// Freeze ramp
			var phys = e.GetPhysicsObject();
			if ( phys.IsValid() )
			{
				phys.EnableMotion( false );
			}
			SetPos( e.LocalToWorld( (Vec3)off[0] ) );
			if ( off.Length > 1 && off[1] is Ang ang )
			{
				SetAngles( e.GetAngles() + ang );
			}
			else
			{
				SetAngles( e.GetAngles() );
			}
			constraint.Weld( this, e, 0, 0, 0, true );
			e["CDSIgnore"] = true; // Fixes Combat Damage System destroying Ramps - http://mantis.39051.vs.webtropia.com/view.php?id=45
			return e;
		}
		return null;
	}

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();

		if ( IsValid( LockedGate ) )
		{
			dupeInfo["LockedGate"] = LockedGate!.EntIndex();
		}

		duplicator.StoreEntityModifier( this, "StarGateDHDInfo", dupeInfo );
		StarGate.WireRD.PreEntityCopy( this );
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }

		var dupeInfo = Ent.EntityMods.TryGetValue( "StarGateDHDInfo", out var di ) ? di as Dictionary<string, object?> : null;
		if ( dupeInfo != null && dupeInfo.TryGetValue( "LockedGate", out var lg ) && lg is int idx && CreatedEntities is IDictionary<int, Entity> created && created.TryGetValue( idx, out var ce ) && ce is StargateBase cg )
		{
			LockedGate = cg;
			SetNWEntity( "LockedGate", LockedGate );
			cg.LockedDHD = this;
			cg.SetNWEntity( "LockedDHD", this );
		}

		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}
}
