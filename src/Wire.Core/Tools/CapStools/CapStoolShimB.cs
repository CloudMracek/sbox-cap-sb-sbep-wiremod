using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;

namespace Wire.Tools.CapStools;

/// <summary>
/// The GMod calls of the stool files of batch B (capdoors, capdoors_contr, drones, goauld_iris, jamming, naqbomb, stargate_iris,
/// supergate_dhd, stargate_dhd, tollan_disabler, wraith_bomb) that the shared types (IToolEnv, StargateBaseTool, IGameEntity) do not offer.
/// Every gap is isolated here under the Lua name, so a stool body reads like the Lua. Nothing here is a look-alike of the original: a hook
/// that nobody has plugged in does nothing, exactly where the Lua would have called into an entity the port has not translated yet.
/// </summary>
public static class CapStoolShimB
{
	// ---- key constants (KEY_*) ----
	public const int KEY_B = 12, KEY_C = 13;
	public const int KEY_PAD_0 = 37, KEY_PAD_1 = 38, KEY_PAD_2 = 39, KEY_PAD_3 = 40, KEY_PAD_6 = 43, KEY_PAD_8 = 45, KEY_PAD_MINUS = 49;
	public const int NOTIFY_GENERIC = 0, NOTIFY_ERROR = 1;

	// ---- util.tobool ----
	public static bool tobool( object? v ) => Wire.Gmod.Gmod.tobool( v );

	// ---- arguments of the spawner (the "..." the Lua functions get) ----
	public static object? Arg( object?[] a, int i ) => i < a.Length ? a[i] : null;
	/// <summary>The Lua number as a double; null (nil) for anything else.</summary>
	public static double? ArgNum( object?[] a, int i ) => Arg( a, i ) switch { double d => d, int n => n, float f => f, _ => null };
	public static string? ArgStr( object?[] a, int i ) => Arg( a, i ) as string;
	public static bool ArgTrue( object?[] a, int i ) => Arg( a, i ) switch { null => false, bool b => b, _ => true };

	// ---- SGLanguage.GetMessage ----
	/// <summary>
	/// SGLanguage.GetMessage(key). GAP: the shim's SGLanguage (Wire.Gmod.ShimLanguage) only holds the strings other ported files ask for; the
	/// English strings of lua/data/language/en/stargate_*.lua these stools use are answered from <see cref="English"/> until it does. A key
	/// the English files do not have answers the key, as the Lua does (SGLanguage_Messages[message] or message).
	/// </summary>
	public static string GetMessage( string key )
	{
		var s = SGLanguage.GetMessage( key );
		if ( s != key ) return s;
		return English.TryGetValue( key, out var en ) ? en : key;
	}

	static readonly Dictionary<string, string> English = new()
	{
		["iris_gatespawner"] = "You can't override the gatespawner's iris! Spawn an iris computer to control it.",
		["iris_protection"] = "Iris has been successfully added to the gatespawner's stargate, spawn an iris computer to control it.",
		["naq_bomb_menu_02"] = "Detonation Code:",
		["naq_bomb_menu_02a"] = "Abort Code:",
		["naq_stool_menu_abort"] = "Enter the code you wish to use to abort the detonation.",
		["naq_stool_menu_a_d"] = "Autoweld bomb to stuff. If it's spawned with cart, then bomb won't be welded (except cart).",
		["naq_stool_menu_c"] = "Cart",
		["naq_stool_menu_c_d"] = "Spawn with cart. (Only works with Tauri bomb)",
		["naq_stool_menu_code"] = "Enter the code you wish to use to detonate the bomb.",
		["naq_stool_menu_d"] = "Charge Duration:",
		["naq_stool_menu_h"] = "HUD",
		["naq_stool_menu_h_d"] = "Display or hide HUD on bomb. (Does not show on Lucian Bomb)",
		["naq_stool_menu_y"] = "Yield:",
		["stool_activate"] = "Activate:",
		["stool_autolink"] = "Autolink",
		["stool_autolink_desc"] = "Autolink this to resouce node using Entities?",
		["stool_autoweld"] = "Autoweld",
		["stool_deactivate"] = "Deactivate:",
		["stool_door"] = "Doors",
		["stool_door_c"] = "Door Controller",
		["stool_drones"] = "Drones",
		["stool_giris"] = "Goauld Iris",
		["stool_immunity"] = "Immunity",
		["stool_iris"] = "Iris",
		["stool_jamming"] = "Jamming Device",
		["stool_mdhd"] = "Mobile DHD",
		["stool_model"] = "Model:",
		["stool_naq_bomb"] = "Naquadah Bomb",
		["stool_sdhd"] = "Supergate DHD",
		["stool_size"] = "Size:",
		["stool_toggle"] = "Toggle:",
		["stool_tolland"] = "Tollan Weapon Disabler",
		["stool_wh_bomb"] = "Wraith Stun Bomb",
	};

	// ---- file.Exists(path, "GAME") ----
	/// <summary>file.Exists(path, "GAME"). GAP: the game's file system is the engine layer's; the model is listed as if it were mounted.</summary>
	public static bool FileExists( string path ) => true;

	// ---- StarGate.HasWire / StarGate.HasResourceDistribution / StarGate.CFG ----
	/// <summary>StarGate.HasWire (stargate/shared/init.lua: WireAddon): Wiremod is part of this port.</summary>
	public static bool HasWire = true;
	/// <summary>StarGate.HasResourceDistribution: the resource layer (RD link tools) is part of this port.</summary>
	public static bool HasResourceDistribution = true;
	/// <summary>StarGate.CFG:Get(section, key, default).</summary>
	public static T CFGGet<T>( string section, string key, T def ) => GmodWorld.CurrentOrNull == null ? def : StarGateCfg.Get( section, key, def );

	// ---- the methods and fields of the entities the stools call (ent:Toggle(), ent.IsActivated, ent:Setup(...) ...) ----
	/// <summary>
	/// ent:Method(args...) of a scripted entity. GAP: IGameEntity has no such methods; the engine layer plugs the translated entity in here
	/// (Wire.Gmod.Entity of the entity class). Unplugged, the call does nothing and answers nil.
	/// </summary>
	public static Func<IGameEntity, string, object?[], object?>? EntityCall;
	/// <summary>ent.Field of a scripted entity. GAP: see <see cref="EntityCall"/>.</summary>
	public static Func<IGameEntity, string, object?>? EntityGet;
	/// <summary>ent.Field = value of a scripted entity. GAP: see <see cref="EntityCall"/>.</summary>
	public static Action<IGameEntity, string, object?>? EntitySet;

	public static object? EntCall( IGameEntity e, string method, params object?[] args ) => EntityCall?.Invoke( e, method, args );
	public static object? EntGet( IGameEntity e, string field ) => EntityGet?.Invoke( e, field );
	public static void EntSet( IGameEntity e, string field, object? value ) => EntitySet?.Invoke( e, field, value );
	/// <summary>The Lua truthiness of ent.Field.</summary>
	public static bool EntTrue( IGameEntity e, string field ) => tobool( EntGet( e, field ) );

	// ---- the class flags other code reads off an entity (ent.IsStargate, ent.IsIris, ent.IsSupergate) ----
	/// <summary>ent.IsStargate: the plugged-in field, else the device layer's (ICapDevice.IsStargate).</summary>
	public static bool IsStargate( IToolEnv env, IGameEntity e ) => EntTrue( e, "IsStargate" ) || env.World.GameOrEmpty.CapDeviceOf( e )?.IsStargate == true;
	/// <summary>ent.IsIris: ENT.IsIris = true in goauld_iris and stargate_iris (the plugged-in field answers first).</summary>
	public static bool IsIris( IGameEntity e ) => EntTrue( e, "IsIris" ) || e.ClassName is "goauld_iris" or "stargate_iris";
	/// <summary>ent.IsSupergate: ENT.IsSupergate = true in stargate_supergate (the plugged-in field answers first).</summary>
	public static bool IsSupergate( IGameEntity e ) => EntTrue( e, "IsSupergate" ) || e.ClassName == "stargate_supergate";

	// ---- player:SendLua("GAMEMODE:AddNotify(SGLanguage.GetMessage(key), type, duration); surface.PlaySound(sound)") ----
	/// <summary>
	/// p:SendLua("GAMEMODE:AddNotify(SGLanguage.GetMessage(\"key\"), type, duration); surface.PlaySound(\"sound\")"). The notification is
	/// IToolEnv.Notify (WireLib.AddNotify, the same GAMEMODE:AddNotify on the client). GAP: surface.PlaySound is the client's and the
	/// environment has no call for it; the sound is not played.
	/// </summary>
	public static void SendLuaAddNotify( IToolEnv env, string key, int type, double duration, string sound )
	{
		env.Notify( GetMessage( key ), type, duration );
		// surface.PlaySound( sound );  -- GAP: client sound
	}

	// ---- ents.FindInSphere / ents.FindByClass over the engine's entities ----
	public static IReadOnlyList<IGameEntity> FindInSphere( IToolEnv env, Vec3 center, double radius ) => env.World.GameOrEmpty.FindInSphere( center, radius );
	public static IReadOnlyList<IGameEntity> FindByClass( IToolEnv env, string pattern ) => env.World.GameOrEmpty.FindByClass( pattern );

	/// <summary>The numpad library: numpad.Register(name, fn) and numpad.OnDown / OnUp(ply, key, name, ...).</summary>
	public static class numpad
	{
		static readonly Dictionary<string, Func<IGamePlayer, IGameEntity, bool?>> registered = new();

		/// <summary>numpad.Register(name, fn(p, e)): the function returns false to be removed (nil keeps it).</summary>
		public static void Register( string name, Func<IGamePlayer, IGameEntity, bool?> fn ) => registered[name] = fn;

		/// <summary>numpad.OnDown(ply, key, name, ent): the impulse runs the registered function with (ply, ent).</summary>
		public static void OnDown( IToolEnv env, IGamePlayer p, double key, string name, IGameEntity e )
			=> env.World.Numpad.OnDown( p, (int)key, () => Run( name, p, e ) );

		/// <summary>numpad.OnUp(ply, key, name, ent).</summary>
		public static void OnUp( IToolEnv env, IGamePlayer p, double key, string name, IGameEntity e )
			=> env.World.Numpad.OnUp( p, (int)key, () => Run( name, p, e ) );

		static bool Run( string name, IGamePlayer p, IGameEntity e )
			=> !registered.TryGetValue( name, out var fn ) || fn( p, e ) != false;
	}
}
