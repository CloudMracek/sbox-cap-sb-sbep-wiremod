using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

// What dhd_base and its variants need on top of the shim: StarGate.FindPlayer / FindIris (lua/stargate/server/cap.lua), StarGate.RampOffset.DHD /
// DHDC (lua/stargate/shared/init.lua), ents.GetByIndex, util.GetPlayerTrace and gui.ScreenToVector.

public static partial class StarGate
{
	/// <summary>StarGate.RampOffset.DHD (lua/stargate/shared/init.lua): ramp model -> {Vector, Angle}; the offsets of a DHD on the ramp.</summary>
	public static readonly Dictionary<string, object[]> RampOffsetDHD = new()
	{
		["models/iziraider/ramp1/ramp1.mdl"] = new object[] { new Vec3( 300, 0, 5 ), new Ang( 15, 0, 0 ) },
		["models/iziraider/ramp2/ramp2.mdl"] = new object[] { new Vec3( 318, 0, 30 ), new Ang( 15, 180, 0 ) },
		["models/iziraider/ramp3/ramp3.mdl"] = new object[] { new Vec3( 0, 165, 13 ), new Ang( 0, 90, 0 ) }, //,Angle(15,90,0)},
		["models/iziraider/ramp4/ramp4.mdl"] = new object[] { new Vec3( 95, 5, 11 ), new Ang( 15, 0, 0 ) },
		["models/iziraider/sga_ramp/sga_ramp.mdl"] = new object[] { new Vec3( -160, -163, -7 ), new Ang( 15, 35, 0 ) },
		["models/madman07/ori_ramp/ori_ramp.mdl"] = new object[] { new Vec3( 100, 0, 39 ), new Ang( 15, 0, 0 ) },
		["models/boba_fett/ramps/ramp10.mdl"] = new object[] { new Vec3( -10, -110, 56 ), new Ang( 15, 35, 0 ) },
		["models/boba_fett/catwalk_build/hover_ramp.mdl"] = new object[] { new Vec3( -290, -140, 97 ), new Ang( 15, 35, 0 ) },
	};

	/// <summary>StarGate.RampOffset.DHDC (the concept DHD).</summary>
	public static readonly Dictionary<string, object[]> RampOffsetDHDC = new()
	{
		["models/boba_fett/ramps/ramp9.mdl"] = new object[] { new Vec3( 20, 0, 20 ) },
	};

	/// <summary>function StarGate.FindPlayer(pos, range): true when a player is within the range.</summary>
	public static bool FindPlayer( Vec3 pos, double range )
	{
		var ply = false;
		var dist = range;
		foreach ( var v in player.GetAll() )
		{
			var p_dist = ( pos - v.GetPos() ).Length;
			if ( dist >= p_dist )
			{
				dist = p_dist;
				ply = true;
			}
		}
		return ply;
	}

	/// <summary>function StarGate.FindIris(gate): the iris within 10 units of the gate (the last one found), nil without one.</summary>
	public static Entity? FindIris( Entity? gate )
	{
		Entity? iris = null;
		if ( Gmod.IsValid( gate ) && gate!.Stargate is { IsStargate: true } )
		{
			foreach ( var v in ents.FindInSphere( gate.GetPos(), 10 ) )
			{
				if ( v.IsIris )
				{
					iris = v;
				}
			}
		}
		return iris;
	}
}

public static partial class ents
{
	/// <summary>ents.GetByIndex(index): the entity with this EntIndex, NULL (null here) without one.</summary>
	public static Entity? GetByIndex( int index )
	{
		var w = GmodWorld.Current;
		foreach ( var e in w.All ) if ( e.IsValid() && e.EntIndex() == index ) return e;
		foreach ( var g in w.Game.FindByClass( "*" ) ) { var e = w.Wrap( g ); if ( e.IsValid() && e.EntIndex() == index ) return e; }
		return null;
	}
}

public static partial class util
{
	/// <summary>util.GetPlayerTrace(ply, dir): the tracedata from the eyes of the player along dir (the aim without one), 32768 units long.</summary>
	public static Trace GetPlayerTrace( Entity ply, Vec3? dir = null )
	{
		var d = dir ?? ply.GetAimVector();
		var start = ply.GetShootPos();
		return new Trace { start = start, endpos = start + d * ( 4096 * 8 ), filter = new List<Entity> { ply } };
	}
}
