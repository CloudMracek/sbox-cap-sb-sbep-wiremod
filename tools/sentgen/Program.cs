// Generates the Sandbox spawn menu assets (.sent + .prefab) for every ported entity from the Wire.Core registries.
// usage: dotnet run --project tools/sentgen -- <out Assets dir> [assets-out Assets dir for collider data]
// Outputs <out>/gmod/ents/<group>/<name>.sent and .prefab. Deterministic (guids from the class name) so reruns do not churn.
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Numerics;
using Wire;
using Wire.Entities;
using Wire.Gates;
using Wire.Menu;

var outDir = args.Length > 0 ? args[0] : Path.Combine(AppContext.BaseDirectory, "../../../../../sbox/Assets");
var converted = args.Length > 1 ? args[1] : "/home/kompatiq/work/assets-out/Assets";
var repo = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../.."));
var root = Path.Combine(outDir, "gmod", "ents");
if (Directory.Exists(root)) Directory.Delete(root, true);

var jopt = new JsonSerializerOptions { WriteIndented = true, IndentSize = 2, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
int made = 0, shapes = 0, boxed = 0;
var seen = new HashSet<string>();

string Guid_(string s) { var h = MD5.HashData(Encoding.UTF8.GetBytes(s)); return new Guid(h).ToString(); }
string Safe(string s) { var sb = new StringBuilder(); foreach (var c in s.ToLowerInvariant()) sb.Append(char.IsAsciiLetterOrDigit(c) || c == '_' ? c : $"-{(int)c:x}"); return sb.ToString(); }
string Dir(string cat) => string.Join("/", cat.Split('/').Select(p => Regex.Replace(p.ToLowerInvariant(), "[^a-z0-9]+", "_").Trim('_')));

// Dev shape bounds (models/dev/*.vmdl) when the original has no converted model.
(float x, float y, float z) DevBounds(string path) => path.EndsWith("plane.vmdl") ? (100, 100, 2) : (50, 50, 50);

// Bounds of a converted model's render mesh when its vmdl carries no physics hull (the original falls back to a box too).
(Vector3?, Vector3?) ObjBounds(string vmdlRel)
{
	var vm = Path.Combine(converted, vmdlRel);
	if (!File.Exists(vm)) return (null, null);
	var m = Regex.Match(File.ReadAllText(vm), "RenderMeshFile\"[^}]*?filename = \"([^\"]+)\"", RegexOptions.Singleline);
	var obj = m.Success ? Path.Combine(converted, m.Groups[1].Value) : "";
	if (!File.Exists(obj)) return (null, null);
	float x0 = 1e9f, y0 = 1e9f, z0 = 1e9f, x1 = -1e9f, y1 = -1e9f, z1 = -1e9f;
	foreach (var l in File.ReadLines(obj))
	{
		if (!l.StartsWith("v ")) continue;
		var p = l.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		float x = float.Parse(p[1], CultureInfo.InvariantCulture), y = float.Parse(p[2], CultureInfo.InvariantCulture), z = float.Parse(p[3], CultureInfo.InvariantCulture);
		x0 = Math.Min(x0, x); y0 = Math.Min(y0, y); z0 = Math.Min(z0, z); x1 = Math.Max(x1, x); y1 = Math.Max(y1, y); z1 = Math.Max(z1, z);
	}
	return (new Vector3(x1 - x0, y1 - y0, z1 - z0), new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2));
}

string V(float x, float y, float z) => string.Join(",", new[] { x, y, z }.Select(f => f.ToString("0.###", CultureInfo.InvariantCulture)));

// model: the original Source path ("" -> dev box). capKind scales the stand-in like WireSpawn.CapScale.
void Emit(string cls, string title, string desc, string category, string model, CapKind? capKind, Func<string, List<object>> components, bool cap = false)
{
	if (!seen.Add(category + "|" + cls)) return;
	var m = string.IsNullOrEmpty(model) ? new SboxModel(ModelMap.Box, 0.2f) : ModelMap.Resolve(model);
	float scale = m.Scale;
	bool isDev = m.Path.StartsWith("models/dev/");
	if (isDev) { shapes++; scale = m.Scale * CapScale(capKind); }
	var guid = Guid_("prefab:" + category + cls);
	var comps = new List<object>();
	comps.Add(new Dictionary<string, object> { ["__type"] = "Wire.Sbox.SentScale", ["__guid"] = Guid_("scale:" + cls + category), ["__enabled"] = true, ["Flags"] = 0, ["Scale"] = scale, ["Face"] = !cap });
	comps.Add(new Dictionary<string, object> { ["__type"] = "Sandbox.ModelRenderer", ["__guid"] = Guid_("mr:" + cls + category), ["__enabled"] = true, ["Flags"] = 0, ["Model"] = m.Path });
	// collider: the model's own hull when it has one, else a box from its bounds (dev shapes, hull-less conversions)
	bool hull = !isDev && File.Exists(Path.Combine(converted, m.Path)) && File.ReadAllText(Path.Combine(converted, m.Path)).Contains("PhysicsHullFile");
	if (!isDev && !File.Exists(Path.Combine(converted, m.Path))) hull = true; // converted tree not here: trust the manifest
	if (hull) comps.Add(new Dictionary<string, object> { ["__type"] = "Sandbox.ModelCollider", ["__guid"] = Guid_("mc:" + cls + category), ["__enabled"] = true, ["Flags"] = 0, ["IsTrigger"] = false, ["Model"] = m.Path });
	else
	{
		string size, center = "0,0,0";
		if (isDev) { var (a, b, c) = DevBounds(m.Path); size = V(a, b, c); }
		else { var (s, c) = ObjBounds(m.Path); var sz = s ?? new Vector3(16, 16, 16); sz = new Vector3(Math.Max(sz.X, 2), Math.Max(sz.Y, 2), Math.Max(sz.Z, 2)); size = V(sz.X, sz.Y, sz.Z); if (c != null) center = V(c.Value.X, c.Value.Y, c.Value.Z); boxed++; }
		comps.Add(new Dictionary<string, object> { ["__type"] = "Sandbox.BoxCollider", ["__guid"] = Guid_("bc:" + cls + category), ["__enabled"] = true, ["Flags"] = 0, ["Center"] = center, ["IsTrigger"] = false, ["Scale"] = size });
	}
	comps.Add(new Dictionary<string, object> { ["__type"] = "Sandbox.Rigidbody", ["__guid"] = Guid_("rb:" + cls + category), ["__enabled"] = true, ["Flags"] = 0 });
	foreach (var c in components(cls)) comps.Add(c);
	if (cap) comps.Add(new Dictionary<string, object> { ["__type"] = "Wire.Sbox.CapVisual", ["__guid"] = Guid_("cv:" + cls + category), ["__enabled"] = true, ["Flags"] = 0 });

	var prefab = new Dictionary<string, object>
	{
		["RootObject"] = new Dictionary<string, object>
		{
			["__guid"] = guid, ["__version"] = 2, ["Flags"] = 0, ["Name"] = cls, ["Position"] = "0,0,0", ["Rotation"] = "0,0,0,1",
			["Scale"] = V(scale, scale, scale), ["Tags"] = "removable", ["Enabled"] = true, ["NetworkMode"] = 1, ["NetworkFlags"] = 0,
			["NetworkOrphaned"] = 1, ["NetworkTransmit"] = true, ["OwnerTransfer"] = 1, ["Components"] = comps,
		},
		["ShowInMenu"] = false, ["MenuPath"] = null!, ["MenuIcon"] = null!, ["DontBreakAsTemplate"] = false, ["ResourceVersion"] = 1, ["__references"] = new object[0], ["__version"] = 1,
	};
	var dir = Path.Combine(root, Dir(category));
	Directory.CreateDirectory(dir);
	var name = Safe(cls);
	File.WriteAllText(Path.Combine(dir, name + ".prefab"), JsonSerializer.Serialize(prefab, jopt) + "\n");
	var sent = new Dictionary<string, object?>
	{
		["Prefab"] = "gmod/ents/" + Dir(category) + "/" + name + ".prefab", ["Title"] = title, ["Description"] = desc, ["Category"] = category,
		["IncludeCode"] = false, ["Developer"] = false, ["__references"] = new object[0], ["__version"] = 0,
	};
	File.WriteAllText(Path.Combine(dir, name + ".sent"), JsonSerializer.Serialize(sent, jopt) + "\n");
	made++;
}

float CapScale(CapKind? k) => k switch
{
	CapKind.Gate => 6f, CapKind.Dhd => 2.5f, CapKind.Rings or CapKind.AtlTransporter => 3f, CapKind.Shield or CapKind.Iris => 3f,
	CapKind.Turret or CapKind.Ramp or CapKind.Door => 2f, null => 1f, _ => 1.5f,
};

List<object> Device(string cls) => new() { new Dictionary<string, object> { ["__type"] = "Wire.Sbox.DeviceEntity", ["__guid"] = Guid_("de:" + cls), ["__enabled"] = true, ["Flags"] = 0, ["ClassKey"] = cls } };

// ---- Lua lookups ----
var luaRoots = Directory.GetDirectories(Path.Combine(repo, "sources")).Select(d => Path.Combine(d, "lua", "entities")).Where(Directory.Exists).ToList();
string? LuaText(string cls)
{
	foreach (var r in luaRoots)
	{
		var f = Path.Combine(r, cls + ".lua");
		if (File.Exists(f)) return File.ReadAllText(f);
		var d = Path.Combine(r, cls);
		if (Directory.Exists(d)) return string.Concat(new[] { "shared.lua", "init.lua", "cl_init.lua" }.Select(n => File.Exists(Path.Combine(d, n)) ? File.ReadAllText(Path.Combine(d, n)) : ""));
	}
	return null;
}
string LuaModel(string cls) { var t = LuaText(cls); var m = t == null ? null : Regex.Match(t, "(?:SetModel\\s*\\(|ENT\\.Model\\s*=)\\s*[\"']([^\"']+\\.mdl)[\"']", RegexOptions.IgnoreCase); return m is { Success: true } ? m.Groups[1].Value : ""; }
string LuaPurpose(string cls) { var t = LuaText(cls); var m = t == null ? null : Regex.Match(t, "ENT\\.Purpose\\s*=\\s*\"([^\"]+)\""); return m is { Success: true } ? m.Groups[1].Value : ""; }

// ---- Wire gates ----
var gateModelSrc = ToolMenuData.Tools.FirstOrDefault(t => t.Mode == "wire_gates")?.Defaults.FirstOrDefault(d => d.Name == "model").Value ?? "models/jaanus/wiretool/wiretool_gate.mdl";
foreach (var g in GateActions.All.Values.Where(g => !g.IsBanned).OrderBy(g => g.Key, StringComparer.Ordinal))
{
	var grp = string.IsNullOrWhiteSpace(g.Group) || g.Group == "DEFAULT" ? "Other" : g.Group;
	var ins = g.Inputs.Length > 0 ? " Inputs: " + string.Join(", ", g.Inputs) + "." : "";
	Emit("gate_" + g.Key, g.Name, (g.Description ?? ("Wire gate " + g.Name)) + ins, "Wire/Gates/" + grp, gateModelSrc, null,
		_ => new() { new Dictionary<string, object> { ["__type"] = "Wire.Sbox.GateEntity", ["__guid"] = Guid_("ge:" + g.Key), ["__enabled"] = true, ["Flags"] = 0, ["Action"] = g.Key } });
}

// ---- E2 chip ----
Emit("gmod_wire_expression2", "Expression 2", "A chip that runs an Expression 2 script. Upload code from the Expression 2 editor.", "Wire/Chips", "models/beer/wiremod/gate_e2.mdl", null,
	c => new() { new Dictionary<string, object> { ["__type"] = "Wire.Sbox.E2ChipEntity", ["__guid"] = Guid_("e2:" + c), ["__enabled"] = true, ["Flags"] = 0 } });

// ---- CAP ----
string CapGroup(CapKind k) => k switch
{
	CapKind.Gate or CapKind.Dhd or CapKind.Iris => "Gates and Rings",
	CapKind.Rings or CapKind.RingPanel => "Gates and Rings",
	CapKind.AtlTransporter or CapKind.Jammer => "Transporters",
	CapKind.Shield => "Shields",
	CapKind.Energy => "Energy",
	CapKind.Turret or CapKind.Bomb => "Weapons",
	CapKind.Vehicle => "Ships",
	CapKind.Door or CapKind.Ramp => "Doors and Ramps",
	_ => "Others",
};
var capClasses = new HashSet<string>();
foreach (var e in CapCatalog.Entries)
{
	capClasses.Add(e.Class);
	Emit(e.Class, e.PrintName, Describe(e.Class, e.PrintName), "Stargate/" + CapGroup(e.Kind), e.Model, e.Kind, Device, cap: true);
}
string Describe(string cls, string print) { var p = LuaPurpose(cls); return p.Length > 0 ? p : print + " (" + cls + ")"; }

// ---- Wire devices, Spacebuild, SBEP ----
foreach (var cls in EntityRegistry.Names)
{
	if (capClasses.Contains(cls)) continue;
	var dev = EntityRegistry.Create(new WireWorld(), cls);
	if (dev == null) continue;
	var print = dev.PrintName;
	if (cls.StartsWith("gmod_wire_", StringComparison.Ordinal))
	{
		var tool = ToolMenuData.Tools.FirstOrDefault(t => t.Mode == "wire_" + cls.Substring(10)) ?? ToolMenuData.Tools.FirstOrDefault(t => cls.EndsWith("_" + t.Short));
		var cat = tool != null ? tool.Category : "Other";
		var model = tool?.Defaults.FirstOrDefault(d => d.Name == "model").Value ?? "";
		if (model.Length == 0) model = LuaModel(cls);
		var d = tool?.Description is { Length: > 0 } td ? td : print;
		Emit(cls, print.StartsWith("Wire ") ? print : print, d, "Wire/" + cat, model, null, Device);
	}
	else if (cls.StartsWith("sbep_", StringComparison.Ordinal) || cls == "livable_module" || cls.StartsWith("gyropod") || cls == "wireless_gyropod")
		Emit(cls, print, Describe(cls, print), "SBEP", LuaModel(cls), null, Device);
	else
	{
		string sub = cls switch
		{
			_ when cls.StartsWith("generator_") => "Generators",
			_ when cls.StartsWith("storage_") => "Storage",
			_ when cls.StartsWith("rd_") || cls.StartsWith("resource_") => "Resource Distribution",
			_ when cls.StartsWith("nature_") => "Nature",
			_ when cls.StartsWith("other_") => "Other",
			_ when cls.StartsWith("base_air") || cls.StartsWith("base_temperature") || cls.StartsWith("base_climate") || cls.StartsWith("base_gravity") => "Life Support",
			_ when cls.StartsWith("base_") => "Environment",
			_ => "Other",
		};
		Emit(cls, print, Describe(cls, print), "Spacebuild/" + sub, LuaModel(cls), null, Device);
	}
}
Console.WriteLine($"{made} entities ({shapes} on dev shapes, {boxed} with a box collider) -> {root}");
