using System;
using System.Collections.Generic;

namespace Wire.Cap.Stargate;

/// <summary>The gate classes of the Carter Addon Pack (stargate_sg1, stargate_atlantis, ...).</summary>
public enum GateKind { Base, Sg1, Atlantis, Infinity, Movie, Orlin, Tollan, Universe, Supergate }

/// <summary>ENT.EventHorizonData and the per class dial constants of lua/entities/stargate_*/shared.lua.</summary>
public sealed record GateData( string Class, double OpeningDelay, double OpenTime, string Kawoosh, double DialFastTime, double DialSlowDelay, bool NewSlowDial, string WireChars )
{
	static readonly Dictionary<GateKind, GateData> table = new()
	{
		[GateKind.Base] = new( "stargate_base", 0.9, 2.2, "sg1", 7.0, 1.0, false, "A-Z0-9@#" ),
		[GateKind.Sg1] = new( "stargate_sg1", 1.5, 2.2, "sg1", 7.0, 2.0, true, "A-Z0-9@#" ),
		[GateKind.Atlantis] = new( "stargate_atlantis", 0.9, 2.2, "sg1", 7.0, 1.0, false, "A-Z0-9@#" ),
		[GateKind.Infinity] = new( "stargate_infinity", 1.5, 2.2, "sg1", 7.0, 2.0, true, "A-Z0-9@#" ),
		[GateKind.Movie] = new( "stargate_movie", 0.8, 2.5, "movie", 7.0, 2.0, true, "A-Z0-9@#" ),
		[GateKind.Orlin] = new( "stargate_orlin", 0.8, 2.2, "orlin", 7.0, 1.0, false, "A-Z0-9@#" ),
		[GateKind.Tollan] = new( "stargate_tollan", 1.5, 2.2, "sg1", 7.0, 1.0, false, "A-Z0-9@#" ),
		[GateKind.Universe] = new( "stargate_universe", 0.8, 2.2, "sg1", 7.4, 1.0, true, "A-Z0-9@#" ),
		[GateKind.Supergate] = new( "stargate_supergate", 0.8, 5.3, "supergate", 7.0, 1.0, false, "A-Z0-9@#!" ),
	};
	public static GateData For( GateKind k ) => table[k];
	public static GateKind KindOf( string cls )
	{
		foreach ( var (k, d) in table ) if ( d.Class == cls ) return k;
		return GateKind.Base;
	}

	/// <summary>ENT.KawooshTypes[...].KawooshDmg = {radius_mul, hurt_times, hurt_destroy_time}.</summary>
	public static (double RadiusMul, int HurtTimes, double DestroyTime) KawooshDamage( string kawoosh ) => kawoosh switch
	{
		"movie" => (1.0 / 3, 16, 2.0),
		"supergate" => (0.6, 36, 4.4),
		"orlin" => (1.0 / 6, 12, 1.5),
		_ => (1.0 / 3, 12, 1.5),
	};
}

/// <summary>The console variables and CFG values the stargate code reads, with the defaults of the addon.</summary>
public sealed class SgConfig
{
	public bool GroupSystem = true;           // stargate_group_system
	public double AutocloseMinutes = 38;      // CFG stargate/autoclose_time
	public double DhdRange = 1000;            // CFG dhd/range
	public double SguFindRange = 16000;       // stargate_sgu_find_range
	public int ShowInboundAddress = 2;        // stargate_show_inbound_address
	public bool AtlantisOverride = true;      // stargate_atlantis_override
	public bool DhdCloseIncoming = true;      // stargate_dhd_close_incoming
	public bool CanDialGroupsWire = true;     // stargate_candial_groups_wire
	public bool CanDialGroupsDhd = true;      // stargate_candial_groups_dhd
	public bool DhdMenu = true;               // stargate_dhd_menu
	public bool DhdRing = true;               // stargate_dhd_ring
	public bool DialBlocked = false;          // CFG stargate/dial_blocked
	public bool DialBlockedWorld = false;     // CFG stargate/world_blocked
	public bool Disintegrate = true;          // CFG stargate/disintegrate
}

/// <summary>Something that can be pulled through an event horizon: a prop, a player, a missile.</summary>
public sealed class SgBody
{
	public string Name = "";
	public Vec3 Pos, Vel;
	public Ang Angles;
	public bool IsPlayer, IsNpc, GodMode, Alive = true, Dissolved;
	/// <summary>NotTeleportable / NoDissolve / GateSpawnerSpawned on the entity.</summary>
	public bool NotTeleportable, NoDissolve;
	/// <summary>Welded to the gate: never teleported or dissolved.</summary>
	public bool AttachedToGate;
	/// <summary>e.__StargateTeleport: the horizon it went through last and when.</summary>
	public EventHorizon? LastTarget;
	public double LastTeleport = -100;
	public int Teleports;
	/// <summary>Counts entries into a horizon (EnterEffectEntity): where, which horizons, and whether an iris blocked it.</summary>
	public int Enters;
	public Vec3 EnterPos;
	public EventHorizon? EnterSrc, EnterDst;
	public bool EnterBlocked;
	public double Health = 100;
	public SgBody( string name, Vec3 pos, Vec3 vel ) { Name = name; Pos = pos; Vel = vel; }
}

public enum TouchResult { None, Teleported, Killed, IrisProtected, Ignored }

/// <summary>A closed or open iris / shield next to a gate (stargate_iris).</summary>
public sealed class SgIris
{
	public Vec3 Pos;
	public bool Shield;
	public bool Activated;
	public double NextAction;
	public double Radius = 120;
	public int Hits;
	public Vec3 LastHitPos;
	public SgIris( Vec3 pos, bool shield = false ) { Pos = pos; Shield = shield; }
}
