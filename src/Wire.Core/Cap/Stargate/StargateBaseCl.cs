using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Stargate;

// ======================================================================================================================================
// lua/entities/stargate_base/cl_init.lua, Copyright (C) 2007 aVoN
// ======================================================================================================================================

/// <summary>
/// The client half of stargate_base ("stargate_base#cl"). It includes shared.lua, so the shared members (IsStargate, EventHorizonData, ...)
/// are repeated here as they are on the client table. The gate classes' cl_init.lua derive from it ("stargate_universe#cl" ...).
/// </summary>
public abstract class StargateBaseCl : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	//################# HEADER #################
	// include("shared.lua");
	public string Author = "aVoN, AlexALX";
	public string PrintName = "stargate_base_entity";
	public string Category = "Stargate Carter Addon Pack: Gates and Rings";
	public string WireDebugName = "Stargate";
	// ENT.IsStargate = true: the field of Entity, set by the constructor
	protected StargateBaseCl() { IsStargate = true; }
	public bool IsGroupStargate = true;

	/// <summary>self.IsOpen / self.Dialling: server side fields, never sent to the client (nil there).</summary>
	public bool IsOpen, Dialling;

	/// <summary>ENT.EventHorizonData = {OpeningDelay, OpenTime, Type, NNFix, Kawoosh} (shared.lua); BaseClass is the table the derive system sets (table.Inherit).</summary>
	public EventHorizonData EventHorizonData = DefaultEventHorizonData();
	public static EventHorizonData DefaultEventHorizonData() => new()
	{
		OpeningDelay = 0.9,
		OpenTime = 2.2,
		Type = "sg1",
		Kawoosh = "sg1",
		NNFix = 0,
	};

	public double DialSlowDelay = 1.0;
	public double DialFastTime = 7.0;

	public double GalaxyConsumption = 4;
	public double GalaxyAdd = 50000;
	public double SGUConsumption = 40;
	public double SGUAdd = 800000;
	public double ChevConsumption = 10;
	public double ChevAdd = 2000;

	public int RenderGroup = RENDERGROUP_OPAQUE; // This FUCKING THING avoids the clipping bug I have had for ages since stargate BETA 1.0. DAMN!

	public Vec3[] LightPositions =
	{
		Vector( 8, 88.2829, 104.5427 ),
		Vector( 8, 134.7614, 23.2695 ),
		Vector( 8, 118.6142, -68.3697 ),
		Vector( 8, -118.5464, -68.4004 ),
		Vector( 8, -134.9181, 22.6665 ),
		Vector( 8, -86.8867, 105.0110 ),
		Vector( 8, 0.0461, 136.2538 ),
		Vector( 8, 47.0651, -128.8588 ),
		Vector( 8, -46.6631, -128.9825 ),
	};
	public Vec3[] SpritePositions =
	{
		Vector( 8, 84.7845, 100.6584 ),
		Vector( 8, 128.5390, 23.2034 ),
		Vector( 8, 114.1802, -65.6066 ),
		Vector( 8, -113.6151, -65.8050 ),
		Vector( 8, -130.3172, 22.9665 ),
		Vector( 8, -84.0521, 100.6424 ),
		Vector( 8, 0.1143, 131.3542 ),
		Vector( 8, 44.9670, -123.5822 ),
		Vector( 8, -45.0003, -123.5938 ),
	};

	public MaterialRef ChevronSprite = Material( "effects/multi_purpose_noz" );

	/// <summary>self.ChevronColor: set by the gate classes (nil until then).</summary>
	public WireColor? ChevronColor;
	/// <summary>self.EventHorizonLightColor</summary>
	public EventHorizonLightColor? EventHorizonLightColor;
	public double NextLight;
	/// <summary>self.EnergyConsume / ConnectionGalaxy / ConnectionSGU of ENT:CheckConnection</summary>
	public double EnergyConsume;
	public bool ConnectionGalaxy, ConnectionSGU;

	//################# SENT CODE ###############

	/// <summary>The file level hook.Add("HUDPaint", ...) of cl_init.lua, made once per world.</summary>
	public static void RegisterCl()
	{
		//################# Show the addresse of a gate when set @aVoN
		hook.Add( "HUDPaint", "StarGate.Hook.HUDPaint.ShowAddressAndGroupAndName", a => { HUDPaintShowAddressAndGroupAndName(); return null; } );
	}

	//##################################
	//#### Name/Address/Private Handling
	//##################################

	//################# Get the address of this gate @aVoN
	// ATTENTION: Make sure, this will be ALWAYS uppercased!
	public string GetGateAddress()
	{
		return GetNetworkedString( "Address", "" ).ToUpperInvariant();
	}

	//################# Set a gate address @aVoN
	public void SetGateAddress( string? s )
	{
		if ( s != null && ( s.Length == 6 || s == "" ) )
		{
			LocalPlayer().ConCommand( "_StarGate.SetValue " + EntIndex() + " Address \"" + s + "\"" );
		}
	}

	//################# Get the group of this gate by AlexALX
	// ATTENTION: Make sure, this will be ALWAYS uppercased!
	public string GetGateGroup()
	{
		return GetNWString( "Group", "" ).ToUpperInvariant();
	}

	//################# Set a gate group by AlexALX
	public void SetGateGroup( string? s )
	{
		if ( s != null && ( s.Length == 2 || s.Length == 3 && GetClass() == "stargate_universe" ) )
		{
			LocalPlayer().ConCommand( "_StarGate.SetValue " + EntIndex() + " Group \"" + s + "\"" );
		}
	}

	//################# Get the name of this gate @aVoN
	public string GetGateName()
	{
		return GetNWString( "Name", "" );
	}

	//################# Set the gate's name @aVoN
	public void SetGateName( string? s )
	{
		if ( s != null )
		{
			LocalPlayer().ConCommand( "_StarGate.SetValue " + EntIndex() + " Name \"" + s + "\"" );
		}
	}

	//################# Is the stargate private? @aVoN
	public bool GetPrivate()
	{
		return GetNWBool( "Private", false );
	}

	//################# Set Private state @aVoN
	public void SetPrivate( bool b )
	{
		LocalPlayer().ConCommand( "_StarGate.SetValue " + EntIndex() + " Private " + ( b ? "true" : "false" ) );
	}

	//################# Is the stargate local? by AlexALX
	public bool GetLocale()
	{
		if ( !GetNWBool( "SG_GROUP_SYSTEM" ) ) return false;
		return GetNWBool( "Locale", false );
	}

	//################# Set local state by AlexALX
	public void SetLocale( bool b )
	{
		LocalPlayer().ConCommand( "_StarGate.SetValue " + EntIndex() + " Locale " + ( b ? "true" : "false" ) );
	}

	public bool GetGalaxy()
	{
		return GetNWBool( "Galaxy", false );
	}

	public void SetGalaxy( bool b )
	{
		LocalPlayer().ConCommand( "_StarGate.SetValue " + EntIndex() + " Galaxy " + ( b ? "true" : "false" ) );
	}

	//################# Is the stargate blocked? by AlexALX
	public bool GetBlocked()
	{
		if ( GetNetworkedInt( "SG_BLOCK_ADDRESS" ) <= 0 || GetNetworkedInt( "SG_BLOCK_ADDRESS" ) == 1 && GetClass() != "stargate_universe" ) return false;
		return GetNWBool( "Blocked", false );
	}

	//################# Set Blocked state by AlexALX
	public void SetBlocked( bool b )
	{
		LocalPlayer().ConCommand( "_StarGate.SetValue " + EntIndex() + " Blocked " + ( b ? "true" : "false" ) );
	}

	//################# Dials a gate @aVoN
	public void DialGate( string address, bool mode = false, bool nox = false )
	{
		// if(not mode) then mode = false end; -- Nil seems to be "true'ed" with util.tobool!
		if ( nox )
		{
			LocalPlayer().ConCommand( "_StarGate.SetValue " + EntIndex() + " NoxDial " + address );
		}
		else
		{
			LocalPlayer().ConCommand( "_StarGate.SetValue " + EntIndex() + " Dial " + ( mode ? "true" : "false" ) + " " + address );
		}
	}

	public string GetDialledAddress()
	{
		return GetNetworkedString( "DialledAddress", "" ).ToUpperInvariant();
	}

	//################# Stops Dialling a Gate or closes it  @aVoN
	public void AbortDialling()
	{
		LocalPlayer().ConCommand( "_StarGate.SetValue " + EntIndex() + " AbortDialling true" );
	}

	//##################################
	//#### Color and Lights
	//##################################

	//################# Draws tiny sprites on the gate - Makes it look cooler! @aVoN
	// Does not work with ENT.RenderGroup = RENDERGROUP_OPAQUE
	// It only works with RENDERGROUP_BOTH or RENDERGROUP_TRANLUSCENT
	// But sadly then the ring sometimes clips (Strange behaviour).

	public override void Draw()
	{
		if ( !IsValid( this ) ) return;
		DrawModel();
		if ( ChevronColor == null ) return;
		render.SetMaterial( ChevronSprite );
		var col = Color( ChevronColor.Value.R, ChevronColor.Value.G, ChevronColor.Value.B, 100 ); // Decent please -> Less alpha
		for ( var i = 1; i <= 9; i++ )
		{
			if ( GetNWBool( "chevron" + i, false ) )
			{
				var endpos = LocalToWorld( SpritePositions[i - 1] );
				if ( StarGate.LOSVector( Gmod.Gmod.EyePos(), endpos, LocalPlayer(), 10 ) )
				{
					render.DrawSprite( endpos, 24, 24, col );
				}
			}
		}
	}

	// And for some obvious reasons, the hooks "Pre/PostDrawOpaque/Translucent" do not work anymore.
	// SO: FUCK OFF SPRITES - We have to life without them

	// local stargates = {}: a file local of the client's Lua state, so one per world (a static List was written by every world's thread)
	static List<Entity> stargates
	{
		get
		{
			var g = GmodWorld.Current.Wire.Globals;
			if ( !g.TryGetValue( "stargate_base#cl.stargates", out var l ) ) g["stargate_base#cl.stargates"] = l = new List<Entity>();
			return (List<Entity>)l;
		}
	}
	public override void Initialize()
	{
		stargates.Add( this );
		// self.EventHorizonData.LightColor or self.EventHorizonData.BaseClass.LightColor (a nil BaseClass is a Lua error)
		EventHorizonLightColor = EventHorizonData.LightColor ?? ( EventHorizonData.BaseClass ?? throw new InvalidOperationException( "attempt to index field 'BaseClass' (a nil value)" ) ).LightColor;
	}

	//################# Think function, to set the gates address @aVoN
	public override bool Think()
	{
		//######### Dynamic Lights, toggleable by the client!
		if ( !StarGate.VisualsMisc( "cl_stargate_dynlights" ) ) return false;
		if ( ChevronColor != null && NextLight < CurTime() )
		{
			NextLight = CurTime() + 0.001;
			for ( var i = 1; i <= 9; i++ )
			{
				if ( GetNWBool( "chevron" + i, false ) )
				{
					// Clientside lights, yeah! Can be toggled by clients this causes much less lag when deactivated. Method below is from Catdaemon's harvester
					var dlight = DynamicLight( int.Parse( EntIndex().ToString() + i ) ); // self:EntIndex()..i
					if ( dlight != null )
					{
						dlight.Pos = LocalToWorld( LightPositions[i - 1] );
						dlight.R = ChevronColor.Value.R;
						dlight.G = ChevronColor.Value.G;
						dlight.B = ChevronColor.Value.B;
						dlight.Brightness = 0.5;
						dlight.Decay = 150;
						dlight.Size = 150;
						dlight.DieTime = CurTime() + 1;
					}
				}
			}
		}
		return false;
	}

	//##################################
	//#### VGUI/Dial Menu
	//##################################

	/// <summary>The gate members HUDPaint reads off the traced entity: the client table of a gate, or the server entity of the one process.</summary>
	static bool GateInfo( Entity e, out bool isGroup, out string address, out string group, out string name, out bool blocked, out bool galaxy )
	{
		isGroup = false; address = group = name = ""; blocked = galaxy = false;
		if ( e is StargateBaseCl c )
		{
			isGroup = c.IsGroupStargate; address = c.GetGateAddress(); group = c.GetGateGroup(); name = c.GetGateName(); blocked = c.GetBlocked(); galaxy = c.GetGalaxy();
			return c.IsStargate;
		}
		if ( e is StargateBase s )
		{
			isGroup = s.IsGroupStargate; address = s.GetGateAddress(); group = s.GetGateGroup(); name = s.GetGateName(); blocked = s.GetBlocked(); galaxy = s.GetGalaxy();
			return s.IsStargate;
		}
		return false;
	}

	static void HUDPaintShowAddressAndGroupAndName()
	{
		var xy = gui.MousePos();
		if ( xy.X == 0 && xy.Y == 0 ) // Avoids this popping up, if the dial dialogue is opened
		{
			var p = LocalPlayer();
			if ( IsValid( p ) )
			{
				var trace = LocalPlayer().GetEyeTrace();
				if ( trace.Hit && IsValid( trace.Entity ) )
				{
					var e = trace.Entity!;
					var color = Color( 255, 255, 255, 255 );
					var isStargate = GateInfo( e, out var isGroup, out var address, out var group, out var name, out var blocked, out var galaxy );
					if ( isStargate && blocked ) color = Color( 255, 0, 0, 255 );
					var message = AddressMessage( isStargate, isGroup, e.GetNetworkedBool( "SG_GROUP_SYSTEM" ), e.GetClass(), address, group, name, galaxy );
					if ( message != null )
					{
						draw.WordBox( 8, 40, ScrH() / 2, message, "Default", Color( 50, 50, 75, 100 ), color );
					}
				}
			}
		}
	}

	/// <summary>
	/// The text of the draw.WordBox calls of HUDPaint ShowAddressAndGroupAndName (the three branches of the hook), null when none draws. The S&amp;box HUD panel draws
	/// the same box from the gate members the host synced, so the text is built here once and with the language of the machine that draws it.
	/// </summary>
	public static string? AddressMessage( bool isStargate, bool isGroup, bool groupSystem, string cls, string address, string group, string name, bool galaxy )
	{
		if ( isStargate && isGroup && groupSystem )
		{
			if ( address != "" && group != "" )
			{
				if ( name == "" ) name = "N/A";
				var message = SGLanguage.GetMessage( "stargate_address" ) + ": " + address + " - " + SGLanguage.GetMessage( "stargate_group" ) + ": " + group + " - " + SGLanguage.GetMessage( "stargate_name" ) + ": " + name;
				if ( cls == "stargate_universe" )
				{
					message = SGLanguage.GetMessage( "stargate_address" ) + ": " + address + " - " + SGLanguage.GetMessage( "stargate_type" ) + ": " + group + " - " + SGLanguage.GetMessage( "stargate_name" ) + ": " + name;
				}
				return message;
			}
		}
		else if ( isStargate && isGroup && cls != "stargate_universe" )
		{
			if ( address != "" )
			{
				if ( name == "" ) name = "N/A";
				var galaxyText = galaxy ? SGLanguage.GetMessage( "stargate_galaxy_y" ) : SGLanguage.GetMessage( "stargate_galaxy_n" );
				return SGLanguage.GetMessage( "stargate_address" ) + ": " + address + " - " + SGLanguage.GetMessage( "stargate_name" ) + ": " + name + " - " + SGLanguage.GetMessage( "stargate_galaxy" ) + ": " + galaxyText;
			}
		}
		else if ( isStargate )
		{
			if ( address != "" )
			{
				if ( name == "" ) name = "N/A";
				return SGLanguage.GetMessage( "stargate_address" ) + ": " + address + " - " + SGLanguage.GetMessage( "stargate_name" ) + ": " + name;
			}
		}
		return null;
	}

	//##################################
	//#### DHD helper functions
	//##################################

	/// <summary>v.IsGroupDHD / v.IsStargate / v.IsOpen / v.Dialling of an entity found by class: the client tables of the DHDs and gates (their cl classes) or the server entities.</summary>
	internal static bool IsGroupDHD( Entity v ) => v is Wire.Cap.Dhd.DhdBaseCommon d ? d.IsGroupDHD : v["IsGroupDHD"] is true; // ENT.IsGroupDHD of the dhd classes is a field of DhdBaseCommon

	//################# Find's all DHD's which may call this gate @aVoN
	public virtual List<Entity> FindDHD()
	{
		if ( IsValid( GetNWEntity( "LockedDHD" ) ) ) return new List<Entity> { GetNWEntity( "LockedDHD" )! };
		var pos = GetPos();
		var dhd = new List<Entity>();
		foreach ( var v in ents.FindByClass( "dhd_*" ) )
		{
			if ( IsGroupDHD( v ) && ( !IsValid( v.GetNWEntity( "LockedGate" ) ) || v.GetNWEntity( "LockedGate" ) == this ) )
			{
				var e_pos = v.GetPos();
				var dist = ( e_pos - pos ).Length; // Distance from DHD to this stargate
				if ( dist <= GetNetworkedInt( "DHDRange", 1000 ) )
				{
					// Check, if this DHD really belongs to this gate
					var add = true;
					foreach ( var gate in GetAllGates() )
					{
						if ( gate != this && ( !IsValid( gate.GetNWEntity( "LockedDHD" ) ) || gate.GetNWEntity( "LockedDHD" ) == v ) && ( gate.GetPos() - e_pos ).Length < dist )
						{
							add = false;
							break;
						}
					}
					if ( add )
					{
						dhd.Add( v );
					}
				}
			}
		}
		return dhd;
	}

	//################# Find's special DHD's which may power this gate @Mad
	public List<Entity> FindPowerDHD()
	{
		if ( IsValid( GetNWEntity( "LockedDHD" ) ) && ( !GetNWEntity( "LockedDHD" )!.GetNWBool( "Destroyed", false ) || util.tobool( GetNetworkedInt( "SG_ENERGY_DHD_K" ) ) ) ) return new List<Entity> { GetNWEntity( "LockedDHD" )! };
		if ( IsValid( GetNWEntity( "LockedMDHD" ) ) ) return new List<Entity> { GetNWEntity( "LockedMDHD" )! };
		if ( IsValid( GetNWEntity( "LockedDestC" ) ) ) return new List<Entity> { GetNWEntity( "LockedDestC" )! };
		var pos = GetPos();
		var dhd = new List<Entity>();
		var posibble_dhd = new List<Entity>();

		posibble_dhd.AddRange( ents.FindByClass( "mobile_dhd" ) );
		posibble_dhd.AddRange( ents.FindByClass( "goauld_dhd_prop" ) );
		posibble_dhd.AddRange( ents.FindByClass( "gravitycontroller" ) );
		posibble_dhd.AddRange( ents.FindByClass( "destiny_console" ) );
		posibble_dhd.AddRange( FindDHD() );

		// ramp energy for sgu
		if ( GetClass() == "stargate_universe" )
		{
			foreach ( var v in ents.FindInSphere( GetPos(), 100 ) )
			{
				if ( IsValid( v ) && !v.GetClass().Contains( "stargate_" ) )
				{
					if ( StarGate.RampOffsetGates.ContainsKey( v.GetModel() ) )
					{
						var add = true;
						var e_pos = v.GetPos();
						var dist = ( e_pos - pos ).Length; // Distance from ramp to this stargate
						foreach ( var gate in GetAllGates() )
						{
							if ( gate != this && ( gate.GetPos() - e_pos ).Length < dist )
							{
								add = false;
								break;
							}
						}
						if ( add )
						{
							dhd.Add( v );
							return dhd;
						}
					}
				}
			}
		}

		foreach ( var v in posibble_dhd )
		{
			if ( v.GetClass() == "dhd_city" || IsValid( v.GetNWEntity( "LockedGate" ) ) && v.GetNWEntity( "LockedGate" ) != this ) continue;
			var e_pos = v.GetPos();
			var dist = ( e_pos - pos ).Length; // Distance from DHD to this stargate
			if ( dist <= GetNetworkedInt( "DHDRange", 1000 ) )
			{
				// Check, if this DHD really belongs to this gate
				var add = true;
				foreach ( var gate in GetAllGates() )
				{
					if ( gate != this && ( !IsValid( gate.GetNWEntity( "LockedMDHD" ) ) || gate.GetNWEntity( "LockedMDHD" ) == v )
					&& ( !IsValid( gate.GetNWEntity( "LockedDestC" ) ) || gate.GetNWEntity( "LockedDestC" ) == v ) && ( gate.GetPos() - e_pos ).Length < dist )
					{
						add = false;
						break;
					}
				}
				if ( v.GetClass().Contains( "dhd_" ) && v.GetNWBool( "Destroyed", false ) && !util.tobool( GetNetworkedInt( "SG_ENERGY_DHD_K" ) ) )
				{
					add = false;
				}
				if ( add )
				{
					dhd.Add( v );
				}
			}
		}

		return dhd;
	}

	//################# Find's Black holes
	public bool FindBlackHole()
	{
		var pos = GetPos();
		var hole = false;

		foreach ( var v in ents.FindByClass( "black_hole_power" ) )
		{
			var e_pos = v.GetPos();
			var dist = ( e_pos - pos ).Length; // Distance from hole to this stargate
			if ( dist <= GetNetworkedInt( "DHDRange", 1000 ) * 4 )
			{
				if ( !hole ) hole = true;
			}
		}

		return hole;
	}

	//################# Check connection type and prepare basic energy calculation
	public bool CheckConnection( int chevs )
	{
		if ( !GetNWBool( "HAS_RD", false ) ) return true; // without RD always have energy

		var Sclass = GetClass();

		var isgalaxy = 0;
		var issgu = 0;

		// calculate power consumption, notusual gates take much more energy
		// make global variables, used in next function
		if ( chevs == 8 ) ConnectionGalaxy = true;
		else ConnectionGalaxy = false;
		if ( ConnectionGalaxy ) isgalaxy = 1;

		if ( chevs == 9 || Sclass == "stargate_supergate" ) ConnectionSGU = true;
		else ConnectionSGU = false;
		if ( ConnectionSGU ) issgu = 1;
		if ( Sclass == "stargate_supergate" ) issgu = 2;

		// our consumption, used in next funciton
		EnergyConsume = ( GalaxyConsumption * isgalaxy + SGUConsumption * issgu + 1 );
		return false; // the Lua function returns nothing past the RD guard (nil)
	}

	//################# Check if gate are powered somehow and if source is capable of handling gate consumption
	/// <param name="target">target.pos of the Lua table (nil when the target is not a table with pos)</param>
	public bool CheckEnergy( Vec3? targetPos, int chevs )
	{
		if ( !GetNWBool( "HAS_RD", false ) ) return true; // without RD always have energy
		if ( !util.tobool( GetNetworkedInt( "SG_ENERGY" ) ) ) return true;
		if ( GetNWBool( "GateSpawnerSpawned", false ) && !util.tobool( GetNetworkedInt( "SG_ENERGY_SP" ) ) ) return true;
		CheckConnection( chevs );
		var energy = false;
		var en = GetNetworkedInt( "RD_ENERGY", 0 );
		double distance = 100;
		//if(IsValid(target)) then distance = (self:GetPos() - target:GetPos()):Length(); end;
		if ( targetPos != null ) distance = ( GetPos() - targetPos.Value ).Length;
		var consume = distance * EnergyConsume;
		if ( ConnectionSGU ) consume = consume + SGUAdd; else if ( ConnectionGalaxy ) consume = consume + GalaxyAdd; else consume = consume + ChevAdd;
		if ( !ConnectionSGU && !ConnectionGalaxy ) consume = consume / ChevConsumption;
		if ( ConnectionSGU )
		{
			consume = consume * 2;
		}
		else
		{
			consume = consume * 5;
		}
		//  energy :)
		if ( en >= consume ) energy = true; else energy = false;
		if ( !ConnectionSGU && !ConnectionGalaxy && !energy )
		{
			foreach ( var v in FindPowerDHD() ) // look for other power sources -- look for dhd :)
			{
				if ( IsValid( v ) ) energy = true;
			}
		}
		if ( FindBlackHole() ) energy = true; // black hole can power everything
		return energy;
	}

	//################# Gets all (valid) gates @aVoN
	public List<Entity> GetAllGates( bool closed = false )
	{
		var sg = new List<Entity>();
		var super = "stargate_supergate";
		var @class = GetClass();
		foreach ( var v in ents.FindByClass( "stargate_*" ) )
		{
			if ( GateInfo( v, out _, out _, out _, out _, out _, out _ ) && !( closed && ( v is StargateBase sb ? sb.IsOpen || sb.Dialling : v is StargateBaseCl cl && ( cl.IsOpen || cl.Dialling ) ) ) )
			{
				if ( ( @class == super && v.GetClass() == super ) || ( @class != super && v.GetClass() != super ) )
				{
					sg.Add( v );
				}
			}
		}
		return sg;
	}
}
