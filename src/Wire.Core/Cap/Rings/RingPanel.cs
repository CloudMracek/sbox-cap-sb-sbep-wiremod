using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Cap.Rings;

public enum RingPanelUse { None, Pressed, Menu }

/// <summary>
/// One ring_panel_* entity (lua/entities/ring_panel.lua, ring_panel_goauld / ancient / ori): the button table, GetAimingButton,
/// Use / PressButton with its timers (skin 0.5 s, address reset 3 s while typing and 2 s after DIAL, extended while the ring is busy)
/// and DoCallback with the laser code easter egg.
/// </summary>
public sealed class RingPanel
{
	public readonly RingNetwork Net;
	public string Class;
	public Vec3 Pos;
	/// <summary>self.RingBase: the ring found by the last Use (null while it still is the panel itself).</summary>
	public RingNode? RingBase;
	public double Range = 500;
	public readonly List<int> DialAddress = new();
	public bool CantDial;
	/// <summary>The model skin the Lua fires ("skin"), 0 before the first press.</summary>
	public int Skin;
	public bool Removed;

	double skinAt = -1, dialAt = -1, countingAt = -1, nextThink;

	public RingPanel( RingNetwork net, string cls, Vec3 pos ) { Net = net; Class = cls; Pos = pos; nextThink = net.Now + 1; }

	/// <summary>The networked "ADDRESS" string: the entered buttons, comma separated.</summary>
	public string AddressText => string.Join( ",", DialAddress );

	// ---- the button tables (ENT.ButtonPos), local to the panel ----

	static readonly Dictionary<string, Vec3> Goauld = new()
	{
		["1"] = new( 2.55, -3.3, 12.1 ), ["2"] = new( 2.55, 3.3, 12.1 ), ["3"] = new( 2.55, -3.3, 9.1 ), ["4"] = new( 2.55, 3.3, 9.1 ),
		["5"] = new( 2.55, -3.3, 6.1 ), ["DIAL"] = new( 2.55, 3.3, 6.1 ),
	};
	static readonly Dictionary<string, Vec3> Ancient = new()
	{
		["1"] = new( 1.53, -1.5, 19.38 ), ["2"] = new( 1.53, 1.5, 19.38 ), ["3"] = new( 1.53, 0, 15.68 ), ["4"] = new( 1.53, -1.5, 11.98 ),
		["5"] = new( 1.53, 1.5, 11.98 ), ["6"] = new( 1.53, -2.5, 4.57 ), ["7"] = new( 1.53, 0, 4.57 ), ["8"] = new( 1.53, 2.5, 4.57 ),
		["DIAL"] = new( 1.53, 0, 8.28 ),
	};
	static readonly Dictionary<string, Vec3> Ori = new()
	{
		["1"] = new( 1.40, -9.97, 3.31 ), ["2"] = new( 1.36, -8.98, 5.82 ), ["3"] = new( 1.38, -7.46, 7.76 ), ["4"] = new( 1.42, -5.17, 9.24 ),
		["5"] = new( 1.46, -2.95, 10.12 ), ["DIAL"] = new( 2.15, 0.09, 2.25 ),
	};

	/// <summary>The buttons of a panel class (the plain ring_panel has none).</summary>
	public static IReadOnlyDictionary<string, Vec3> ButtonPos( string cls ) => cls switch
	{
		"ring_panel_ancient" => Ancient,
		"ring_panel_ori" => Ori,
		_ => Goauld,
	};

	/// <summary>The client side ENT.ButtCount: the DIAL button is the last label.</summary>
	public static int ButtCount( string cls ) => cls switch { "ring_panel_ancient" => 9, _ => 6 };

	/// <summary>The client side ENT.Middle: the labels show when the aim is within 20 units of it.</summary>
	public static Vec3 Middle( string cls ) => cls switch
	{
		"ring_panel_ancient" => new( 1.53, 0, 11.98 ),
		"ring_panel_ori" => new( 2.15, 0.09, 2.25 ),
		_ => new( 2.55, 0, 12.1 ),
	};

	/// <summary>The skin that shows no button lit (the Skin timer's target).</summary>
	public static int IdleSkin( string cls ) => cls switch { "ring_panel_ancient" => 10, "ring_panel_ori" => 8, _ => 7 };

	/// <summary>ENT:GetAimingButton: the button within 1.5 units of the local hit position, the nearest one; null for none.</summary>
	public static string? Aiming( string cls, Vec3 local )
	{
		string? btn = null;
		double last = 5;
		foreach ( var (k, v) in ButtonPos( cls ) )
		{
			var da = (local - v).Length;
			if ( da < 1.5 && da < last ) { last = da; btn = k; }
		}
		return btn;
	}

	// ---- use ----

	/// <summary>ENT:FindRing: the nearest ring_base* within the range.</summary>
	public RingNode? FindRing()
	{
		RingNode? ring = null;
		var dist = Range;
		foreach ( var n in Net.Rings )
		{
			var d = (Pos - n.Pos).Length;
			if ( dist >= d ) { dist = d; ring = n; }
		}
		return ring;
	}

	/// <summary>ENT:Use: the aimed button is pressed, no button opens the dial window (when the "ring_panel" "menu" setting allows it).</summary>
	public RingPanelUse Use( string? button )
	{
		var e = FindRing();
		if ( e == null ) return RingPanelUse.None;
		RingBase = e;
		if ( CantDial || e.Busy ) return RingPanelUse.None;
		if ( button != null ) { PressButton( button ); return RingPanelUse.Pressed; }
		return Net.AllowMenu ? RingPanelUse.Menu : RingPanelUse.None;
	}

	void Reset()
	{
		DialAddress.Clear();
		CantDial = false;
	}

	void Snd( int which ) => Net.RaisePanel( this, "panel_snd", which );

	/// <summary>ENT:PressButton of the three classes.</summary>
	public void PressButton( string button )
	{
		var now = Net.Now;
		CantDial = true;
		var ancient = Class == "ring_panel_ancient";
		var ori = Class == "ring_panel_ori";
		if ( button == "DIAL" )
		{
			if ( DialAddress.Count == 0 ) { DoCallback( "" ); if ( ori ) Skin = 6; }
			else { DoCallback( string.Concat( DialAddress ) ); if ( ori ) Skin = 7; }
			DialAddress.Add( ancient || ori ? 9 : 6 );
			if ( !ori ) Skin = 6;
			skinAt = now + 0.5; skinFrees = false;
			Snd( 1 );
			dialAt = now + 2;
			countingAt = -1;
			return;
		}
		if ( !int.TryParse( button, out var n ) ) return;
		if ( DialAddress.Contains( n ) ) return;
		countingAt = now + 3;
		DialAddress.Add( n );
		Skin = ancient && n > 5 ? n + 1 : n;
		skinAt = now + 0.5; skinFrees = true;
		Snd( 2 );
	}

	/// <summary>ENT:DoCallback: the laser code starts the O'Neill beam of the nearest ring of an allowed class, anything else dials.</summary>
	public bool DoCallback( string address )
	{
		if ( RingBase == null ) return false;
		if ( RingBase.Busy ) return false;
		if ( double.TryParse( Net.LaserCode, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var code ) && code > 0 && Net.LaserCode == address )
		{
			foreach ( var raw in Net.LaserClasses.Split( ',' ) )
			{
				var current = raw.Trim();
				if ( current == "ori" ) continue;
				var cls = "ring_base_" + current;
				if ( cls != RingBase.Class ) continue;
				var nearest = Net.FindNearest( RingBase, "" );
				if ( nearest == null ) return false;
				if ( nearest.Class == cls )
				{
					nearest.StartLaser();
					dialAt = -1;
				}
				return true;
			}
			return false;
		}
		RingBase.Dial( address );
		return true;
	}

	internal void Update( double now )
	{
		if ( Removed ) return;
		// timers
		if ( skinAt >= 0 && now >= skinAt )
		{
			skinAt = -1;
			Skin = IdleSkin( Class );
			if ( skinFrees ) CantDial = false;
		}
		if ( countingAt >= 0 && now >= countingAt ) { countingAt = -1; Reset(); }
		if ( dialAt >= 0 && now >= dialAt ) { dialAt = -1; Reset(); }
		// ENT:Think, once a second: while the ring is busy the address stays shown
		if ( now >= nextThink )
		{
			nextThink = now + 1;
			if ( RingBase != null && RingBase.Net == Net && dialAt >= 0 && RingBase.Busy ) dialAt = now + 2;
		}
	}

	// the digit buttons free the panel when the skin timer fires, the DIAL button keeps CantDial until the 2 s reset
	bool skinFrees;
}
