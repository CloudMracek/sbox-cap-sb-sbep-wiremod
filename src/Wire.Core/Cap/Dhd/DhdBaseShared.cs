using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Dhd;

/*
	DHD SENT for GarrysMod10
	Copyright (C) 2007  aVoN

	GNU General Public License v3 or later, see the Lua original (lua/entities/dhd_base/shared.lua).
*/

/// <summary>A button the cursor is near (the {button=k,angle=da} tables of ENT:GetCurrentButton(p,multi)).</summary>
public readonly record struct DhdButton( string button, double angle );

/// <summary>
/// lua/entities/dhd_base/shared.lua: the part both realms run. <see cref="DhdBase"/> (init.lua) is the server class, <see cref="DhdBaseCl"/>
/// (cl_init.lua) the client class.
/// </summary>
public abstract class DhdBaseCommon : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	protected static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end   (the wire and life support members are the shim's Entity)
	// ENT.Type = "anim";
	public string PrintName = "DHD_base";
	public string Author = "aVoN, RononDex, AlexALX";
	public string Category = "Stargate Carter Addon Pack: Gates and Rings";
	/// <summary>ENT.WireDebugName (set by dhd_city.lua only)</summary>
	public string? WireDebugName;
	public bool Spawnable = false;
	public bool AdminSpawnable = false;
	// ENT.IsDHD = true: the field of Entity, set by the constructor (a field of the same name here hid it from code that holds an Entity)
	protected DhdBaseCommon() { IsDHD = true; }
	public bool IsGroupDHD = true;

	// The variant flags of the dhd_* files (nil in the base)
	public bool IsDHDSg1, IsDHDAtl, IsCityDHD, IsConceptDHD, IsDHDUni;
	/// <summary>ENT.Color = {chevron="r g b"} of the variants</summary>
	public Dictionary<string, string> Color = new();

	/// <summary>True in <see cref="DhdBaseCl"/>: the global CLIENT of the Lua.</summary>
	protected virtual bool CLIENT => false;

	// The directionvectors, relativly from the EntPos to to the chevrons pos - The numbers and chars behind it will aquire a human readable adress like 1B3D5F-Chevron7 - Chevron7 will always be "?", because the gmod10 servers are on earth :D
	public Dictionary<string, Vec3> ChevronPositionsGroup = new()
	{
		// Inner Ring
		["0"] = new Vec3( -5.9916, -1.4400, 52.5765 ),
		["1"] = new Vec3( -6.4918, -4.1860, 52.6422 ),
		["2"] = new Vec3( -7.6213, -6.9628, 53.0274 ),
		["3"] = new Vec3( -9.6784, -8.9852, 53.4759 ),
		["4"] = new Vec3( -12.1340, -10.2172, 53.9685 ),
		["5"] = new Vec3( -15.1579, -10.5651, 54.4846 ),
		["6"] = new Vec3( -17.9682, -9.5000, 55.0545 ),
		["7"] = new Vec3( -19.8674, -7.9478, 55.6510 ),
		["8"] = new Vec3( -21.7267, -5.5587, 55.9205 ),
		["9"] = new Vec3( -22.7824, -2.8374, 55.7549 ),
		["A"] = new Vec3( -23.0255, -0.2087, 55.6288 ),
		["B"] = new Vec3( -22.2049, 2.4517, 55.3056 ),
		["C"] = new Vec3( -20.6056, 4.6577, 54.9203 ),
		["D"] = new Vec3( -18.2240, 6.5121, 54.5925 ),
		["E"] = new Vec3( -15.2521, 7.2384, 54.4391 ),
		["F"] = new Vec3( -12.3034, 6.8182, 54.0971 ),
		["G"] = new Vec3( -9.6883, 5.9373, 53.4027 ),
		["H"] = new Vec3( -7.4578, 3.9120, 52.9060 ),
		["I"] = new Vec3( -6.1105, 1.3894, 52.6246 ),
		// Outer Ring
		["J"] = new Vec3( -0.3310, -1.5342, 49.6508 ),
		["K"] = new Vec3( -0.9333, -6.2703, 49.6297 ),
		["L"] = new Vec3( -3.1289, -10.9383, 50.3840 ),
		["M"] = new Vec3( -6.8106, -13.9513, 51.2794 ),
		["N"] = new Vec3( -10.9387, -15.9653, 52.1221 ),
		["O"] = new Vec3( -15.4151, -15.9868, 53.1347 ),
		["#"] = new Vec3( -20.3015, -15.0339, 53.8717 ),
		["P"] = new Vec3( -24.1817, -11.9662, 54.8636 ),
		["Q"] = new Vec3( -26.1737, -7.9137, 55.6503 ),
		["R"] = new Vec3( -28.2183, -3.7876, 55.5180 ),
		["S"] = new Vec3( -28.2080, 0.8877, 55.3551 ),
		["T"] = new Vec3( -27.1768, 5.2839, 54.8367 ),
		["U"] = new Vec3( -24.7437, 9.5472, 54.0941 ),
		["V"] = new Vec3( -20.3043, 11.6017, 53.7054 ),
		["W"] = new Vec3( -15.2821, 12.6006, 53.2243 ),
		["X"] = new Vec3( -10.7024, 12.3530, 52.2391 ),
		["Y"] = new Vec3( -6.5012, 10.6867, 51.2069 ),
		["Z"] = new Vec3( -3.0627, 7.6676, 50.3809 ),
		["@"] = new Vec3( -0.8726, 3.1943, 49.9209 ),
		// Engage
		["DIAL"] = new Vec3( -15.0280, -1.5217, 55.1249 ), // The middle "enter" button ;)

	};

	public Dictionary<string, Vec3> ChevronPositionsGalaxy = new()
	{
		// Inner Ring
		["!"] = new Vec3( -5.9916, -1.4400, 52.5765 ),
		["1"] = new Vec3( -6.4918, -4.1860, 52.6422 ),
		["2"] = new Vec3( -7.6213, -6.9628, 53.0274 ),
		["3"] = new Vec3( -9.6784, -8.9852, 53.4759 ),
		["4"] = new Vec3( -12.1340, -10.2172, 53.9685 ),
		["5"] = new Vec3( -15.1579, -10.5651, 54.4846 ),
		["6"] = new Vec3( -17.9682, -9.5000, 55.0545 ),
		["7"] = new Vec3( -19.8674, -7.9478, 55.6510 ),
		["8"] = new Vec3( -21.7267, -5.5587, 55.9205 ),
		["9"] = new Vec3( -22.7824, -2.8374, 55.7549 ),
		["A"] = new Vec3( -23.0255, -0.2087, 55.6288 ),
		["B"] = new Vec3( -22.2049, 2.4517, 55.3056 ),
		["C"] = new Vec3( -20.6056, 4.6577, 54.9203 ),
		["D"] = new Vec3( -18.2240, 6.5121, 54.5925 ),
		["E"] = new Vec3( -15.2521, 7.2384, 54.4391 ),
		["F"] = new Vec3( -12.3034, 6.8182, 54.0971 ),
		["G"] = new Vec3( -9.6883, 5.9373, 53.4027 ),
		["H"] = new Vec3( -7.4578, 3.9120, 52.9060 ),
		["I"] = new Vec3( -6.1105, 1.3894, 52.6246 ),
		// Outer Ring
		["J"] = new Vec3( -0.3310, -1.5342, 49.6508 ),
		["K"] = new Vec3( -0.9333, -6.2703, 49.6297 ),
		["L"] = new Vec3( -3.1289, -10.9383, 50.3840 ),
		["M"] = new Vec3( -6.8106, -13.9513, 51.2794 ),
		["N"] = new Vec3( -10.9387, -15.9653, 52.1221 ),
		["O"] = new Vec3( -15.4151, -15.9868, 53.1347 ),
		["#"] = new Vec3( -20.3015, -15.0339, 53.8717 ),
		["P"] = new Vec3( -24.1817, -11.9662, 54.8636 ),
		["Q"] = new Vec3( -26.1737, -7.9137, 55.6503 ),
		["R"] = new Vec3( -28.2183, -3.7876, 55.5180 ),
		["S"] = new Vec3( -28.2080, 0.8877, 55.3551 ),
		["T"] = new Vec3( -27.1768, 5.2839, 54.8367 ),
		["U"] = new Vec3( -24.7437, 9.5472, 54.0941 ),
		["V"] = new Vec3( -20.3043, 11.6017, 53.7054 ),
		["W"] = new Vec3( -15.2821, 12.6006, 53.2243 ),
		["X"] = new Vec3( -10.7024, 12.3530, 52.2391 ),
		["Y"] = new Vec3( -6.5012, 10.6867, 51.2069 ),
		["Z"] = new Vec3( -3.0627, 7.6676, 50.3809 ),
		["@"] = new Vec3( -0.8726, 3.1943, 49.9209 ),
		// Engage
		["DIAL"] = new Vec3( -15.0280, -1.5217, 55.1249 ), // The middle "enter" button ;)

	};

	/// <summary>ENT.ChevronPositions2 of the city DHD (Draw picks it like <see cref="DhdBaseCommon.ChevronPositions"/>).</summary>
	public Dictionary<string, Vec3>? ChevronPositions2;
	/// <summary>ENT.ChevronPositionsGroup2 / ChevronPositionsGalaxy2 (dhd_city.lua)</summary>
	public Dictionary<string, Vec3>? ChevronPositionsGroup2, ChevronPositionsGalaxy2;
	/// <summary>self.ChevronPositions: the table GetCurrentButton picked last.</summary>
	public Dictionary<string, Vec3>? ChevronPositions;

	/// <summary>ENT:GetCurrentButton(p) of the Lua without multi: the button name or nil.</summary>
	public virtual string? GetCurrentButton( Entity p )
	{
		var r = GetCurrentButtonImpl( p, null );
		return r.btn;
	}

	/// <summary>ENT:GetCurrentButton(p,multi): the buttons within multi degrees.</summary>
	public virtual List<DhdButton> GetCurrentButton( Entity p, double multi )
	{
		var r = GetCurrentButtonImpl( p, multi );
		return r.btns!;
	}

	/// <summary>The body of ENT:GetCurrentButton(p,multi) of shared.lua: btn is the button without multi, btns the table with it.</summary>
	(string? btn, List<DhdButton>? btns) GetCurrentButtonImpl( Entity p, double? multi )
	{
		var e = this;
		if ( GetNetworkedBool( "SG_GROUP_SYSTEM" ) )
		{
			ChevronPositions = ChevronPositionsGroup;
		}
		else
		{
			ChevronPositions = ChevronPositionsGalaxy;
		}
		var c = ChevronPositions;
		var t = p.GetEyeTrace();
		// damn you garry... GetEyeTrace in gmod13 return always same value when some menu is open
		if ( CLIENT && gui.MousePos().X != 0 )
		{
			var mp = gui.MousePos();
			t = util.TraceLine( util.GetPlayerTrace( p, gui.ScreenToVector( mp.X, mp.Y ) ) );
		}
		var cv = e.WorldToLocal( t.HitPos );
		cv = SourceMath.Normalized( cv );
		string? btn = null; // Possible chevron;
		List<DhdButton>? btns = null;
		if ( multi != null )
		{
			btns = new List<DhdButton>();
		}
		double lastd = 1337; // Last distance
		foreach ( var (k, v) in c )
		{
			if ( k == "BaseClass" ) continue; // wtf?
			var da = Math.Acos( v.Dot( cv ) / v.Length ) * ( 180 / Math.PI ); // The differangle
			if ( k == "DIAL" && multi == null )
			{
				if ( da < 5 )
				{
					btn = k;
					break;
				}
			}
			else
			{
				if ( multi != null )
				{
					if ( da < multi )
					{
						btns!.Add( new DhdButton( k, da ) );
					}
				}
				else
				{
					if ( da < 3.1 )
					{
						if ( da < lastd )
						{
							lastd = da;
							btn = k;
						}
					}
				}
			}
		}
		return (btn, btns);
	}

	/// <summary>The Receive functions of the properties.Add calls of shared.lua (the menu label and icon belong to the client, see the comments).</summary>
	public static class Properties
	{
		/// <summary>gamemode.Call("CanProperty", ply, "dhdmodify", ent): the sandbox answer is true when no hook says otherwise.</summary>
		static bool CanProperty( Entity ply, Entity ent ) => hook.Call( "CanProperty", ply, "dhdmodify", ent ) is not false;

		static bool Base( Entity? ent, Entity? ply ) => IsValid( ent ) && IsValid( ply ) && ent is DhdBaseCommon { IsDHD: true } && !ent.GetNWBool( "GateSpawnerProtected", false );

		// properties.Add( "Stargate.DHD.SG1.On", MenuLabel stargate_c_tool_01d, Order -100, MenuIcon icon16/plugin_delete.png
		public static bool SG1OnFilter( Entity? ent, Entity? ply )
		{
			if ( !Base( ent, ply ) || !( (DhdBaseCommon)ent! ).IsDHDSg1 || ent!.GetNWBool( "DisRingRotate", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		public static bool SG1OnReceive( Entity? ent, Entity player )
		{
			if ( !SG1OnFilter( ent, player ) ) return false;
			( (DhdBase)ent! ).DisRingRotate = true;
			ent.SetNWBool( "DisRingRotate", true );
			return true;
		}

		// properties.Add( "Stargate.DHD.SG1.Off", MenuLabel stargate_c_tool_01, Order -100, MenuIcon icon16/plugin_add.png
		public static bool SG1OffFilter( Entity? ent, Entity? ply )
		{
			if ( !Base( ent, ply ) || !( (DhdBaseCommon)ent! ).IsDHDSg1 || !ent!.GetNWBool( "DisRingRotate", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		public static bool SG1OffReceive( Entity? ent, Entity player )
		{
			if ( !SG1OffFilter( ent, player ) ) return false;
			( (DhdBase)ent! ).DisRingRotate = false;
			ent.SetNWBool( "DisRingRotate", false );
			return true;
		}

		// properties.Add( "Stargate.DHD.Atl.On", MenuLabel stargate_c_tool_02, Order -100, MenuIcon icon16/plugin_add.png
		public static bool AtlOnFilter( Entity? ent, Entity? ply )
		{
			if ( !Base( ent, ply ) || !( (DhdBaseCommon)ent! ).IsDHDAtl || ent!.GetNWBool( "DisRingRotate", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		public static bool AtlOnReceive( Entity? ent, Entity player )
		{
			if ( !AtlOnFilter( ent, player ) ) return false;
			( (DhdBase)ent! ).DisRingRotate = true;
			ent.SetNWBool( "DisRingRotate", true );
			return true;
		}

		// properties.Add( "Stargate.DHD.Atl.Off", MenuLabel stargate_c_tool_02d, Order -100, MenuIcon icon16/plugin_delete.png
		public static bool AtlOffFilter( Entity? ent, Entity? ply )
		{
			if ( !Base( ent, ply ) || !( (DhdBaseCommon)ent! ).IsDHDAtl || !ent!.GetNWBool( "DisRingRotate", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		public static bool AtlOffReceive( Entity? ent, Entity player )
		{
			if ( !AtlOffFilter( ent, player ) ) return false;
			( (DhdBase)ent! ).DisRingRotate = false;
			ent.SetNWBool( "DisRingRotate", false );
			return true;
		}

		// properties.Add( "Stargate.DHD.Glyphs.On", MenuLabel stargate_c_tool_18, Order -102, MenuIcon icon16/plugin_add.png
		public static bool GlyphsOnFilter( Entity? ent, Entity? ply )
		{
			if ( !Base( ent, ply ) || !ent!.GetNWBool( "DisGlyphs", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		public static bool GlyphsOnReceive( Entity? ent, Entity player )
		{
			if ( !GlyphsOnFilter( ent, player ) ) return false;
			ent!.SetNWBool( "DisGlyphs", false );
			return true;
		}

		// properties.Add( "Stargate.DHD.Glyphs.Off", MenuLabel stargate_c_tool_18d, Order -102, MenuIcon icon16/plugin_delete.png
		public static bool GlyphsOffFilter( Entity? ent, Entity? ply )
		{
			if ( !Base( ent, ply ) || ent!.GetNWBool( "DisGlyphs", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		public static bool GlyphsOffReceive( Entity? ent, Entity player )
		{
			if ( !GlyphsOffFilter( ent, player ) ) return false;
			ent!.SetNWBool( "DisGlyphs", true );
			return true;
		}

		// properties.Add( "Stargate.DHD.On", MenuLabel stargate_c_tool_20, Order -98, MenuIcon icon16/plugin_add.png
		public static bool OnFilter( Entity? ent, Entity? ply )
		{
			if ( !Base( ent, ply ) || !ent!.GetNWBool( "Disabled", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		public static bool OnReceive( Entity? ent, Entity player )
		{
			if ( !OnFilter( ent, player ) ) return false;
			ent!.TriggerInput( "Disable DHD", 0.0 );
			return true;
		}

		// properties.Add( "Stargate.DHD.Off", MenuLabel stargate_c_tool_20d, Order -98, MenuIcon icon16/plugin_delete.png
		public static bool OffFilter( Entity? ent, Entity? ply )
		{
			if ( !Base( ent, ply ) || ent!.GetNWBool( "Disabled", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		public static bool OffReceive( Entity? ent, Entity player )
		{
			if ( !OffFilter( ent, player ) ) return false;
			ent!.TriggerInput( "Disable DHD", 1.0 );
			return true;
		}
	}
}
