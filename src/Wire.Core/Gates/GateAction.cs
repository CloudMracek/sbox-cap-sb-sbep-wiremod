using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gates;

/// <summary>One entry of GateActions (lua/wire/gates/*.lua).</summary>
public sealed class GateAction
{
	public required string Key { get; init; }
	public required string Name { get; init; }
	public string Group { get; set; } = "DEFAULT";
	public string? Description { get; init; }
	public string[] Inputs { get; init; } = Array.Empty<string>();
	public string[]? InputTypes { get; init; }
	/// <summary>Null means a single output called "Out".</summary>
	public string[]? Outputs { get; init; }
	public string[]? OutputTypes { get; init; }
	/// <summary>Single-output body: (gate, args) -> value or null (null becomes the output type's zero).</summary>
	public Func<WireGate, object[], object?>? Output { get; init; }
	/// <summary>Multi-output body: returns one value per entry in <see cref="Outputs"/> (missing or null -> zero).</summary>
	public Func<WireGate, object[], object?[]>? OutputMulti { get; init; }
	public Action<WireGate>? Reset { get; init; }
	/// <summary>Timed gates recompute in Think every 0.02 s instead of on input.</summary>
	public bool Timed { get; init; }
	/// <summary>Unconnected inputs are dropped and the rest packed to the front, padded to this count.</summary>
	public int CompactInputs { get; init; }
	/// <summary>(outputs, inputs) -> overlay text. outputs is the "Out" value or a name->value map.</summary>
	public Func<object, object[], string>? Label { get; init; }
	/// <summary>gate.ReadCell(address); null is nil (hi-speed readers treat it as a failed read).</summary>
	public Func<WireGate, double, double?>? ReadCell { get; init; }
	public Func<WireGate, double, double, bool>? WriteCell { get; init; }
	public Action<WireGate, string, string, WireNode, string, string>? OnInputWireLink { get; init; }
	public Action<WireGate, string, string, WireNode, string, string>? OnOutputWireLink { get; init; }
	public bool IsBanned { get; set; }
}

/// <summary>
/// GateActions: gates register per source file. Files load in alphabetical order and a later
/// definition of the same key replaces the earlier one, as in LoadWireGates.
/// </summary>
public static class GateActions
{
	static readonly Dictionary<string, GateAction> all = new();
	static volatile bool loaded;

	public static IReadOnlyDictionary<string, GateAction> All { get { EnsureLoaded(); return all; } }

	public static GateAction? Get( string key ) { EnsureLoaded(); return all.TryGetValue( key, out var g ) ? g : null; }

	/// <summary>Gate files, sorted by their Lua file name. Each registers its gates with <see cref="Group"/>.</summary>
	static readonly (string File, Action<GateGroup> Register)[] files =
	{
		("angle.lua", AngleGates.Register),
		("arithmetic.lua", ArithmeticGates.Register),
		("array.lua", ArrayGates.Register),
		("bitwise.lua", BitwiseGates.Register),
		("comparison.lua", ComparisonGates.Register),
		("entity.lua", EntityGates.Register),
		("find.lua", FindGates.Register),
		("highspeed.lua", HighspeedGates.Register),
		("logic.lua", LogicGates.Register),
		("memory.lua", MemoryGates.Register),
		("rangerdata.lua", RangerGates.Register),
		("selection.lua", SelectionGates.Register),
		("serverinfo.lua", ServerInfoGates.Register),
		("stargate.lua", StargateGates.Register),
		("string.lua", StringGates.Register),
		("time.lua", TimeGates.Register),
		("trig.lua", TrigGates.Register),
		("unitconv.lua", UnitConvGates.Register),
		("vector.lua", VectorGates.Register),
	};

	static readonly object loadLock = new();

	static void EnsureLoaded()
	{
		if ( loaded ) return;
		lock ( loadLock )
		{
			if ( loaded ) return;
			// One group object for all files: the current category carries over between files, as in Lua.
			var group = new GateGroup();
			foreach ( var (_, reg) in files.OrderBy( f => f.File, StringComparer.Ordinal ) )
				reg( group );
			loaded = true;
		}
	}

	internal static void Set( GateAction g ) => all[g.Key] = g;

	/// <summary>Bans every gate in the given categories (wire_banned_gate_categories).</summary>
	public static void SetBannedCategories( IEnumerable<string> groups )
	{
		var set = new HashSet<string>( groups );
		foreach ( var g in All.Values ) g.IsBanned = set.Contains( g.Group );
	}
}

/// <summary>Registration helper mirroring `GateActions("Category")` followed by `GateActions["key"] = {...}`.</summary>
public sealed class GateGroup
{
	string current = "DEFAULT";

	/// <summary>GateActions("Category"): sets the default group for following gates.</summary>
	public void Category( string? name = null ) => current = name ?? "DEFAULT";

	public void Add( GateAction g )
	{
		if ( g.Group == "DEFAULT" ) g.Group = current;
		GateActions.Set( g );
	}
}
