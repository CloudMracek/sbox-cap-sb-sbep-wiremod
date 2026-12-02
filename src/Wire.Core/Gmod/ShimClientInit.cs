using System;
using System.Collections.Generic;

namespace Wire.Gmod;

// What lua/stargate/client/init.lua calls that no other port needed: http.Fetch, GetAddonList / GetAddonInfo, StarGate.CAP_WS_ADDONS and
// StarGate_Group.ErrorMSG / ErrorMSG_HTML (both of lua/stargate/shared/capcheck.lua).

public sealed partial class GmodWorld
{
	/// <summary>
	/// GAP: http.Fetch(url, onSuccess) is the engine layer's (S&amp;box allows HTTP only to listed hosts). It calls back with (body, size); unset,
	/// no answer ever comes, as in GMod without internet.
	/// </summary>
	public Action<string, Action<string, int>>? HttpFetch;
}

/// <summary>http.* of GMod.</summary>
public static partial class http
{
	/// <summary>http.Fetch(url, onSuccess): the body arrives later through the engine layer (<see cref="GmodWorld.HttpFetch"/>).</summary>
	public static void Fetch( string url, Action<string, int> onSuccess ) => GmodWorld.Current.HttpFetch?.Invoke( url, onSuccess );
}

public static partial class Gmod
{
	/// <summary>GetAddonList(bool): nil since GMod 13 (the old addons folder list); the Lua checks `GetAddonList!=nil`.</summary>
	public static Func<bool, IEnumerable<string>>? GetAddonList = null;
	/// <summary>GetAddonInfo(name): nil since GMod 13, with GetAddonList.</summary>
	public static Func<string, IEnumerable<KeyValuePair<string, object?>>>? GetAddonInfo = null;
}

public static partial class StarGate
{
	/// <summary>
	/// StarGate.CAP_WS_ADDONS of lua/stargate/shared/capcheck.lua (wsid to title). GAP: capcheck.lua is not ported, so the table is nil and
	/// InstalledOnClient uses its `or {}`.
	/// </summary>
	public static Dictionary<double, string>? CAP_WS_ADDONS = null;
}

public static partial class StarGate_Group
{
	/// <summary>StarGate_Group.ErrorMSG / ErrorMSG_HTML of capcheck.lua: the install errors (none, see <see cref="Error"/>).</summary>
	public static readonly List<object?> ErrorMSG = new(), ErrorMSG_HTML = new();
}
