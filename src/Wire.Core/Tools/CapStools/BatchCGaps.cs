using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Wire.Entities;

namespace Wire.Tools.CapStools;

/// <summary>
/// The thin shim the stools of batch C (gravitycontroller, janus_door, naq_gen_mks, sgc_screen, shield_door, staff_weapon,
/// stargate_cloaking, wraith_harvester) call by the GMod names. Everything here stands for a Lua call the engine layer (IGameEntity,
/// IToolEnv) does not offer yet; each member says which Lua call it is. A host fills the hooks in; without a hook a call does nothing
/// (and a read answers nil), exactly what the stool would see on an entity that lacks the field.
/// </summary>
public static class BatchC
{
	/// <summary>util.tobool(number).</summary>
	public static bool tobool( double v ) => v != 0;
	/// <summary>Lua truthiness of a field value (nil and false are false).</summary>
	public static bool Truthy( object? v ) => v switch { null => false, bool b => b, _ => true };

	/// <summary>ent.TriggerInput of a fading door: function(self, name, value, ...), answering what the Lua function returns.</summary>
	public delegate object? TriggerInputFn( IGameEntity self, string name, object? value, object?[] rest );
	/// <summary>ent.PostEntityPaste of a fading door: function(self, ply, ent, ents), ents[id] being the lookup.</summary>
	public delegate void PostEntityPasteFn( IGameEntity self, IGamePlayer? ply, IGameEntity ent, Func<object?, IGameEntity?> ents );

	/// <summary>A number of a table (stuff.key); null for nil.</summary>
	public static double? DictNum( IReadOnlyDictionary<string, object> t, string key )
		=> t.TryGetValue( key, out var v ) ? v switch { double d => d, int i => i, float f => f, _ => null } : null;

	/// <summary>The n-th vararg (...) of a spawner call as a number; null is nil (missing or not given).</summary>
	public static double? ArgNum( object?[] args, int i ) => i < args.Length ? args[i] switch { double d => d, int n => n, float f => f, bool b => b ? 1 : 0, _ => null } : null;
	/// <summary>The n-th vararg as a string, null for nil.</summary>
	public static string? ArgStr( object?[] args, int i ) => i < args.Length ? args[i] as string : null;
	/// <summary>The n-th vararg as a boolean value (null for nil).</summary>
	public static bool? ArgBool( object?[] args, int i ) => i < args.Length ? args[i] switch { bool b => b, double d => d != 0, int n => n != 0, _ => null } : null;

	// KEY_* enum of GMod (the values the stools' ClientConVars hold).
	public const int KEY_PAD_0 = 37, KEY_PAD_1 = 38, KEY_PAD_2 = 39, KEY_PAD_3 = 40, KEY_PAD_4 = 41, KEY_PAD_5 = 42, KEY_PAD_6 = 43;
	public const int KEY_LCONTROL = 83, KEY_F1 = 92;
	public const int NOTIFY_GENERIC = 0, NOTIFY_ERROR = 1;
	public const int RENDERMODE_NORMAL = 0, RENDERMODE_NONE = 10;

	/// <summary>file.Exists(path, "GAME"): GAP, the answer comes from the host; without one nothing exists (the owner's content addon list is not known here).</summary>
	public static Func<string, bool> FileExists { get; set; } = _ => false;

	/// <summary>
	/// StarGate_Group.Error check of every spawn function (<c>if (StarGate_Group and StarGate_Group.Error == true) then StarGate_Group.ShowError(p); return end</c>)
	/// plus <c>StarGate.NotSpawnable(mode, p, "tool")</c>: GAP, the group error state and the server's disabled-tool list are not modelled; true means "go on".
	/// </summary>
	public static Func<string, IGamePlayer, bool> CanSpawn { get; set; } = ( _, _ ) => true;

	/// <summary>
	/// p:GetTool("wire_keyboard"):LeftClick_Make(trace, p): GAP, the toolgun of the player is the host's; the answer is the keyboard entity,
	/// null for the boolean the Lua call answers on failure.
	/// </summary>
	public static Func<IGamePlayer, TraceResult, IGameEntity?>? WireKeyboardLeftClickMake { get; set; }

	/// <summary>StarGate.CFG:Get(section, key, default): GAP, answers the default unless the host has the value.</summary>
	public static Func<string, string, double, double> CfgGet { get; set; } = ( _, _, def ) => def;

	/// <summary>SGLanguage.GetMessage(key): the strings of lua/data/language/en that the stools read; an unknown key answers the key, as the Lua does for a missing string.</summary>
	public static string Msg( string key )
	{
		var s = Wire.Gmod.SGLanguage.GetMessage( key );
		if ( s != key ) return s;
		return English.TryGetValue( key, out var e ) ? e : key;
	}
	static readonly Dictionary<string, string> English = new()
	{
		// lua/data/language/en/stargate_cap.lua
		["stool_gravc"] = "Gravity Controller",
		["stool_cloak"] = "Cloaking",
		["stool_harvester"] = "Harvester",
		["stool_sgcscreen"] = "SGC Screens",
		["stool_sgcscreen_srv"] = "SGC Servers",
		["stool_naq_gen"] = "Naquada Generator MK1/MK2",
		["stool_staff"] = "Staff Weapon",
		["stool_autoweld"] = "Autoweld",
		["stool_autolink"] = "Autolink",
		["stool_autolink_desc"] = "Autolink this to resouce node using Entities?",
		["stool_disabled_tool"] = "This tool are disabled on server!",
		["stool_model"] = "Model:",
		["stool_size"] = "Size:",
		["stool_toggle"] = "Toggle:",
		["stool_activate"] = "Activate: ",
	};

	/// <summary>CurTime() of the tool's world.</summary>
	public static double CurTime( IToolEnv env ) => env.World.CurTime;

	/// <summary>
	/// The fields of an entity's Lua table (ent.LastRefill, ent.fadeActive, ent.ConTable ...). The engine entity has no table, so the stools
	/// keep theirs here; a host that runs the translated entity classes answers <see cref="Resolver"/> / stores through <see cref="Writer"/>
	/// for the fields the entity itself owns (ent.Energy, ent.MaxEnergy, ent.IsStargate ...).
	/// </summary>
	public static class Fields
	{
		static readonly ConditionalWeakTable<IGameEntity, Dictionary<string, object?>> table = new();
		/// <summary>Reads of fields the entity class owns (consulted when the stool's own table has no value).</summary>
		public static Func<IGameEntity, string, object?>? Resolver { get; set; }
		/// <summary>Writes of fields the entity class owns (called as well as the stool's table is written).</summary>
		public static Action<IGameEntity, string, object?>? Writer { get; set; }

		public static object? Get( IGameEntity e, string name )
		{
			if ( table.TryGetValue( e, out var d ) && d.TryGetValue( name, out var v ) ) return v;
			return Resolver?.Invoke( e, name );
		}
		public static void Set( IGameEntity e, string name, object? value )
		{
			table.GetOrCreateValue( e )[name] = value;
			Writer?.Invoke( e, name, value );
		}
		/// <summary>ent.name as a number, null for nil.</summary>
		public static double? Number( IGameEntity e, string name ) => Get( e, name ) switch { double d => d, int i => i, float f => f, _ => null };
		public static bool Truthy( IGameEntity e, string name ) => BatchC.Truthy( Get( e, name ) );
	}

	/// <summary>Methods of the entity classes the stools call (ent:UpdateKeys(...), ent:SetSize(n), ent:Status(b), ent:Spit() ...).</summary>
	public static class EntityGap
	{
		/// <summary>The host's dispatch: (entity, method name, arguments) to the method's result. Unset: the call does nothing and answers nil.</summary>
		public static Func<IGameEntity, string, object?[], object?>? Dispatch { get; set; }
		public static object? Call( IGameEntity e, string method, params object?[] args ) => Dispatch?.Invoke( e, method, args );
		public static bool CallBool( IGameEntity e, string method, params object?[] args ) => Truthy( Call( e, method, args ) );

		/// <summary>ent:CallOnRemove(name, fn): the host runs the callbacks when the entity goes (the engine entity has no such list).</summary>
		public static Action<IGameEntity, string, Action<IGameEntity>>? CallOnRemoveHook { get; set; }
		public static void CallOnRemove( IGameEntity e, string name, Action<IGameEntity> fn ) => CallOnRemoveHook?.Invoke( e, name, fn );

		/// <summary>ent:SetNetworkedBool / SetNWBool(key, value).</summary>
		public static void SetNWBool( IGameEntity e, string key, bool value ) => Call( e, "SetNWBool", key, value );
		/// <summary>ent:SetNWString(key, value).</summary>
		public static void SetNWString( IGameEntity e, string key, string value ) => Call( e, "SetNWString", key, value );
		/// <summary>ent:SetNWVector(key, value).</summary>
		public static void SetNWVector( IGameEntity e, string key, Vec3 value ) => Call( e, "SetNWVector", key, value );
		/// <summary>ent:SetNetworkedVector(key, value).</summary>
		public static void SetNetworkedVector( IGameEntity e, string key, Vec3 value ) => Call( e, "SetNetworkedVector", key, value );
	}

	/// <summary>The wire calls the fading doors make on any prop (Wire_CreateInputs, WireLib.AdjustSpecialInputs ...); GAP, a plain prop has no wire ports in this engine layer.</summary>
	public static class WireGap
	{
		/// <summary>ent.Inputs / ent.Outputs entry: Num, Name, Type, Desc.</summary>
		public sealed record Port( int Num, string Name, string Type, string Desc );
		public static Func<IGameEntity, IReadOnlyList<Port>?>? Inputs { get; set; }
		public static Func<IGameEntity, IReadOnlyList<Port>?>? Outputs { get; set; }
		/// <summary>Wire_CreateInputs(ent, names).</summary>
		public static Action<IGameEntity, string[]>? CreateInputs { get; set; }
		/// <summary>Wire_CreateOutputs(ent, names).</summary>
		public static Action<IGameEntity, string[]>? CreateOutputs { get; set; }
		/// <summary>WireLib.AdjustSpecialInputs(ent, names, types, descs).</summary>
		public static Action<IGameEntity, IReadOnlyDictionary<int, string>, IReadOnlyDictionary<int, string>, IReadOnlyDictionary<int, string>>? AdjustSpecialInputs { get; set; }
		/// <summary>WireLib.AdjustSpecialOutputs(ent, names, types, descs).</summary>
		public static Action<IGameEntity, IReadOnlyDictionary<int, string>, IReadOnlyDictionary<int, string>, IReadOnlyDictionary<int, string>>? AdjustSpecialOutputs { get; set; }
		/// <summary>Wire_TriggerOutput(ent, name, value).</summary>
		public static Action<IGameEntity, string, double>? TriggerOutput { get; set; }
		/// <summary>Wire_Link_Clear(ent, inputName).</summary>
		public static Action<IGameEntity, string>? LinkClear { get; set; }
		/// <summary>ent.Inputs[name] = nil; WireLib._SetInputs(ent).</summary>
		public static Action<IGameEntity, string>? RemoveInput { get; set; }
		/// <summary>The port's connected inputs (port.Connected: entity and input name), then ent.Outputs[name] = nil; WireLib._SetOutputs(ent).</summary>
		public static Func<IGameEntity, string, IReadOnlyList<(IGameEntity Entity, string Name)>>? ConnectedOf { get; set; }
		public static Action<IGameEntity, string>? RemoveOutput { get; set; }
		/// <summary>WireLib.BuildDupeInfo(ent).</summary>
		public static Func<IGameEntity, IReadOnlyDictionary<string, object>?>? BuildDupeInfo { get; set; }
		/// <summary>WireLib.ApplyDupeInfo(ply, ent, info, idLookup).</summary>
		public static Action<IGamePlayer?, IGameEntity, IReadOnlyDictionary<string, object>, Func<object?, IGameEntity?>>? ApplyDupeInfo { get; set; }
		/// <summary>WireLib != nil.</summary>
		public static bool WireLibPresent { get; set; } = true;
	}

	/// <summary>
	/// numpad.Register(name, fn) / numpad.OnDown / numpad.OnUp(ply, key, name, ent...) / numpad.Remove(id): the named functions live here, the impulses
	/// are the world's (WireWorld.Numpad), so a key press reaches them as it does for the wire devices.
	/// </summary>
	public static class Numpad
	{
		public static readonly Dictionary<string, Func<IGamePlayer, IGameEntity, bool>> Registered = new();
		/// <summary>numpad.Register(name, fn).</summary>
		public static void Register( string name, Func<IGamePlayer, IGameEntity, bool> fn ) => Registered[name] = fn;
		/// <summary>numpad.OnDown(ply, key, name, ent).</summary>
		public static int OnDown( IToolEnv env, IGamePlayer ply, double key, string name, IGameEntity ent )
			=> env.World.Numpad.OnDown( ply, (int)key, () => Registered.TryGetValue( name, out var fn ) && fn( ply, ent ) );
		/// <summary>numpad.OnUp(ply, key, name, ent).</summary>
		public static int OnUp( IToolEnv env, IGamePlayer ply, double key, string name, IGameEntity ent )
			=> env.World.Numpad.OnUp( ply, (int)key, () => Registered.TryGetValue( name, out var fn ) && fn( ply, ent ) );
		/// <summary>numpad.Remove(id) (nil does nothing).</summary>
		public static void Remove( IToolEnv env, int? id ) { if ( id is { } i ) env.World.Numpad.Remove( i ); }
	}

	/// <summary>
	/// duplicator.RegisterEntityModifier(name, fn(ply, ent, data)): the registry the host's duplicator reads (the engine layer has only StoreEntityModifier);
	/// the function gets the tool environment it numpads and notifies through.
	/// </summary>
	public static class DuplicatorGap
	{
		public static readonly Dictionary<string, Func<IToolEnv, IGamePlayer, IGameEntity, IReadOnlyDictionary<string, object>, bool>> EntityModifiers = new();
		public static void RegisterEntityModifier( string name, Func<IToolEnv, IGamePlayer, IGameEntity, IReadOnlyDictionary<string, object>, bool> fn ) => EntityModifiers[name] = fn;
	}

	/// <summary>util.Effect(name, fx, true, true) with fx = EffectData(); fx:SetEntity(ent): GAP, the effect needs the Lua Entity wrapper of a running GmodWorld; the host answers.</summary>
	public static Action<string, IGameEntity>? UtilEffectOnEntity { get; set; }

	/// <summary>undo.AddFunction(fn, ent): Env.Undo has no function entries, so the function travels as this object; the host runs <see cref="Fn"/> when the undo happens.</summary>
	public sealed record UndoFunction( Action<object?, IGameEntity> Fn, IGameEntity Ent );
}
