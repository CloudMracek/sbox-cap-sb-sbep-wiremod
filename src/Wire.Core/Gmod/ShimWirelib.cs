using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

// Shim calls of the wiremod core files (lua/wire/wire_paths.lua, wirenet.lua, wireshared.lua, client/cl_wirelib.lua) that the earlier shims did
// not have: cvars.AddChangeCallback, player.Iterator, net.WriteColor / ReadColor / WriteData / ReadData /
// WriteStream / ReadStream / BytesLeft, util.Compress / Decompress, scripted_ents.GetList, chat, notification, MsgC, Derma_StringRequest / Derma_Query,
// hook.GetTable, gameevent.Listen.
// GAP: S&box has no beam renderer, no chat box and no Derma; the call keeps its Lua name and arguments and is recorded for the engine layer.

/// <summary>The state wirelib keeps per world (the Lua file locals and the WireLib table fields that are not functions).</summary>
public sealed partial class GmodWorld
{
	/// <summary>WireLib.PlayerTables (wireshared.lua): the tables keyed by player the PlayerDisconnected hook cleans (a weak table in Lua).</summary>
	internal readonly List<System.Collections.IDictionary> WireLibPlayerTables = new();
	/// <summary>The file locals wirenet.lua keeps.</summary>
	internal WireNetState? WireNetState, WireNetClientState;
	/// <summary>local CurLink = {} of wirelib.lua: the links being made, by idx (the UniqueID of the player).</summary>
	internal readonly Dictionary<object, Dictionary<string, object?>> WireLibCurLink = new();
	/// <summary>local version, version_string of wirelib.lua (WireLib.GetVersion).</summary>
	internal (double Version, string VersionString)? WireLibVersion;
	/// <summary>uniqueSoundsTbl / uniqueFontsTbl of wirelib.lua: per SteamID the unique paths ([1] is the count).</summary>
	internal readonly Dictionary<string, Dictionary<object, object?>> WireLibUniqueSounds = new(), WireLibUniqueFonts = new();
	/// <summary>WireLib.WireMapInterfaceLookup (wire/server/wire_map_interface.lua): nil until that file is loaded.</summary>
	internal WireLib.WireMapInterfaceLookupTable? WireMapInterfaceLookup;
	/// <summary>The global ENT of the entity file being loaded (nil outside of one).</summary>
	public Dictionary<string, object?>? ENT;
	/// <summary>The ENT tables scripted_ents.GetStored answers, by class.</summary>
	internal readonly Dictionary<string, ScriptedEntClass> StoredEnts = new();
	/// <summary>WireLib.Paths.Add (wire_paths.lua, server).</summary>
	internal Action<Dictionary<string, object?>, Entity?>? WirePathsAdd;
	/// <summary>ENT.PrintName of a class (scripted_ents.GetList); set by the engine layer.</summary>
	public Func<string, string?>? PrintNameProvider;
	/// <summary>The class names scripted_ents.Register knows.</summary>
	public IEnumerable<string> RegisteredClasses => classes.Keys;
	/// <summary>A new instance of a registered class that is not an entity of the world (scripted_ents.GetList reads its fields).</summary>
	internal Entity? Instantiate( string className ) => classes.TryGetValue( className, out var make ) ? make() : null;
	/// <summary>The messages MsgC / chat.AddText were given (the newest last; the engine layer drains them).</summary>
	public readonly List<object?[]> ColoredMessages = new();
}

/// <summary>cvars.* of GMod.</summary>
public static class cvars
{
	/// <summary>cvars.AddChangeCallback(name, callback): callback(convarName, oldValue, newValue) when the convar changes.</summary>
	public static void AddChangeCallback( string name, Action<string, string, string> callback, string identifier = "" )
	{
		var w = GmodWorld.Current;
		if ( !w.ConVars.TryGetValue( name, out var c ) ) return;
		c.ChangeCallbacks.Add( ( cv, o, n ) => callback( name, o, n ) );
	}
	/// <summary>cvars.GetConVarCallbacks(name): the callbacks of the convar, nil (null) when it does not exist.</summary>
	public static List<Action<ConVar, string, string>>? GetConVarCallbacks( string name ) => GmodWorld.Current.ConVars.TryGetValue( name, out var c ) ? c.ChangeCallbacks : null;
}

public static partial class player
{
	/// <summary>player.Iterator(): the players in pairs() order (a table of the shim, the Lua iterator function is the foreach over it).</summary>
	public static List<Entity> Iterator() => GetAll();
}

public static partial class net
{
	/// <summary>net.WriteColor(color, writeAlpha).</summary>
	public static void WriteColor( WireColor c, bool writeAlpha = true ) => written?.Add( c );
	/// <summary>net.ReadColor(readAlpha).</summary>
	public static WireColor ReadColor( bool readAlpha = true ) => Next() is WireColor c ? c : new WireColor( 0, 0, 0, 255 );
	/// <summary>net.WriteData(data, length): the string is kept as it is.</summary>
	public static void WriteData( string data, double? length = null ) => written?.Add( data );
	/// <summary>net.ReadData(length).</summary>
	public static string ReadData( double length ) => Next() as string ?? "";
	/// <summary>net.WriteStream(data, callback, compression, targets): GAP, the shim sends a message whole; the stream is one value and the receiver gets it at once.</summary>
	public static void WriteStream( string data, object? callback = null, bool compression = false, IEnumerable<Entity>? targets = null ) => written?.Add( data );
	/// <summary>net.ReadStream(ply, callback): GAP, see <see cref="WriteStream"/>; the callback gets the data of the message at once.</summary>
	public static void ReadStream( Entity? ply, Action<string> callback ) => callback( Next() as string ?? "" );
	/// <summary>net.BytesLeft(): the values of the message not read yet.</summary>
	public static double BytesLeft() => reading == null ? 0 : reading.Length - pos;
	/// <summary>net.Send(players): the message goes to each of them.</summary>
	public static void Send( IEnumerable<Entity> players )
	{
		var n = name; var w = written; name = null; written = null;
		if ( n == null ) return;
		foreach ( var p in players ) GmodWorld.Current.RaiseNet( n, p, new List<object?>( w ?? new() ) );
	}
}

public static partial class util
{
	/// <summary>util.Compress(data): GAP, the shim has no LZMA encoder; the data is returned as it is and util.Decompress hands it back.</summary>
	public static string? Compress( string data ) => data;
	/// <summary>
	/// util.Decompress(data): the LZMA stream util.Compress of GMod makes (5 property bytes, the 8 byte size) is decoded (<see cref="Wire.Lzma.DecompressAlone"/>, one
	/// byte per char). GAP: data that is no LZMA stream is returned as it is, because <see cref="Compress"/> has no encoder and hands its input back.
	/// </summary>
	public static string? Decompress( string data )
	{
		var bytes = new byte[data.Length];
		for ( var i = 0; i < data.Length; i++ ) { if ( data[i] > 0xFF ) return data; bytes[i] = (byte)data[i]; }
		var o = Wire.Lzma.DecompressAlone( bytes );
		if ( o == null ) return data;
		return System.Text.Encoding.Latin1.GetString( o );
	}
}

public sealed class ScriptedEntClass
{
	/// <summary>The ENT table of the class (the fields the files read: PrintName).</summary>
	public readonly Dictionary<string, object?> t = new();
	/// <summary>ENT:SpawnFunction(ply, tr) of the class (sent.t:SpawnFunction in CAP_Spawn_SENT); null when the ENT defines none.</summary>
	public Func<Entity, TraceRes, Entity?>? SpawnFunction;
}

/// <summary>scripted_ents.* of GMod.</summary>
public static partial class scripted_ents
{
	/// <summary>scripted_ents.GetStored(class): the ENT table of a registered class (the fields the Lua keeps in it, like InputAliases); nil for an unknown class.</summary>
	public static ScriptedEntClass? GetStored( string cls )
	{
		var w = GmodWorld.Current;
		if ( !w.RegisteredClasses.Contains( cls ) && cls != "stargate_base" ) return null; // the base ENT of the gates is a scripted entity in GMod; here the gates are classes of their own
		if ( !w.StoredEnts.TryGetValue( cls, out var t ) )
		{
			w.StoredEnts[cls] = t = new ScriptedEntClass();
			if ( cls == "stargate_base" ) t.t["ScrAddress"] = "H5C?W#3E*"; // ENT.ScrAddress of lib.lua (StargateBase.ScrAddress)
		}
		return t;
	}

	/// <summary>scripted_ents.GetList(): the registered classes with their ENT.PrintName (the field or property of the entity class, when it has one).</summary>
	public static Dictionary<string, ScriptedEntClass> GetList()
	{
		var w = GmodWorld.Current;
		var ret = new Dictionary<string, ScriptedEntClass>();
		foreach ( var cls in w.RegisteredClasses )
		{
			var tbl = new ScriptedEntClass();
			// GAP: ENT.PrintName is a field of each C# class; the addon may not use reflection, so the name comes from the table of an instance,
			// then from the provider the engine layer sets.
			var name = w.Instantiate( cls )?["PrintName"] ?? w.PrintNameProvider?.Invoke( cls );
			if ( name != null ) tbl.t["PrintName"] = name;
			ret[cls] = tbl;
		}
		return ret;
	}
}

/// <summary>The error a Lua error(msg) raises.</summary>
public sealed class LuaError : Exception
{
	public LuaError( string message ) : base( message ) { }
}

public static partial class Gmod
{
	/// <summary>error(msg).</summary>
	public static void error( string msg ) => throw new LuaError( msg );
	/// <summary>Player(userid): the player with that user id (the shim has no separate user ids, the entity index stands for it).</summary>
	public static Entity? Player( int userid ) => player.GetAll().FirstOrDefault( p => p.UserID() == userid );
	/// <summary>MsgC(color, text, ...): GAP, the console of the engine layer prints it coloured; the shim keeps the arguments.</summary>
	public static void MsgC( params object?[] args )
	{
		GmodWorld.Current.ColoredMessages.Add( args );
		Msg( string.Concat( args.Where( a => a is string ).Select( a => (string)a! ) ) );
	}

	/// <summary>WIRE_CLIENT_INSTALLED (global set by cl_wirelib.lua).</summary>
	public static double WIRE_CLIENT_INSTALLED;
	/// <summary>MASK_ALL.</summary>
	public const int MASK_ALL = -1;
	/// <summary>color_white.</summary>
	public static readonly WireColor color_white = new( 255, 255, 255, 255 );
}

/// <summary>chat.* of GMod.</summary>
public static class chat
{
	/// <summary>chat.AddText(...): GAP, the chat box of the engine layer shows the coloured pieces; the shim keeps them.</summary>
	public static void AddText( params object?[] args ) => GmodWorld.Current.ColoredMessages.Add( args );
	/// <summary>chat.PlaySound(): GAP, the engine layer plays the chat sound.</summary>
	public static void PlaySound() => ClientDraw.Log( "chat.PlaySound()" );
}

/// <summary>notification.* of GMod.</summary>
public static class notification
{
	/// <summary>The legacy notifications asked for (text, type, length), the newest last.</summary>
	public static readonly List<(string Text, int Type, double Length)> Legacy = new();
	/// <summary>notification.AddLegacy(text, type, length): GAP, the engine layer shows the notice.</summary>
	public static void AddLegacy( string text, int type, double length ) => Legacy.Add( (text, type, length) );
}

public static partial class Gmod
{
	/// <summary>Derma_StringRequest(title, text, default, confirm, cancel): GAP, no Derma; the panel is the frame the engine layer fills.</summary>
	public static Panel Derma_StringRequest( params object?[] args ) => new Panel { Class = "DFrame" };
	/// <summary>Derma_Query(text, title, ...): GAP, see Derma_StringRequest.</summary>
	public static Panel Derma_Query( params object?[] args ) => new Panel { Class = "DFrame" };
}

public static partial class hook
{
	/// <summary>hook.GetTable(): the hook names with their identifiers and functions.</summary>
	public static Dictionary<string, Dictionary<string, Func<object?[], object?>>> GetTable()
	{
		var ret = new Dictionary<string, Dictionary<string, Func<object?[], object?>>>();
		foreach ( var kv in GmodWorld.Current.Hooks )
		{
			var d = new Dictionary<string, Func<object?[], object?>>();
			foreach ( var h in kv.Value ) d[h.Id] = h.Fn;
			ret[kv.Key] = d;
		}
		return ret;
	}
	/// <summary>hook.Run(name, ...): hook.Call, and the result of the gamemode hook when none answers is nil.</summary>
	public static object? Run( string name, params object?[] args ) => Call( name, args );
}

public static class gameevent
{
	/// <summary>gameevent.Listen(name): GAP, the engine layer raises the game event as a hook.</summary>
	public static void Listen( string name ) { }
}

public static class ShimWirelibExt
{
	/// <summary>Player:SteamID().</summary>
	public static string SteamID( this Entity ply ) => (ply.Backing as Wire.IGamePlayer)?.SteamID() ?? "NULL";
	/// <summary>Player:UserID(): GAP, the shim has no user ids apart from the entity index.</summary>
	public static int UserID( this Entity ply ) => ply.EntIndex();
	/// <summary>Player:UniqueID(): util.CRC("gm_" .. SteamID() .. "_gm") as GMod computes it (CRC32 of the string, as a decimal string).</summary>
	public static string UniqueID( this Entity ply )
	{
		uint crc = 0xFFFFFFFF;
		foreach ( var b in System.Text.Encoding.UTF8.GetBytes( "gm_" + ply.SteamID() + "_gm" ) )
		{
			crc ^= b;
			for ( var k = 0; k < 8; k++ ) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
		}
		return (~crc).ToString();
	}
	/// <summary>Panel:SetBackgroundBlur(blur): GAP, no Derma.</summary>
	public static void SetBackgroundBlur( this Panel p, bool blur ) => ClientDraw.Log( $"Panel:SetBackgroundBlur({blur})" );
}

// The shim calls of the tail of wirelib.lua (NumModelSkins, CanModel, MakeWireEnt, the duplicator patch).
public sealed partial class GmodWorld
{
	/// <summary>util.IsValidModel(model) of the engine layer. GAP: the shim has no model list; null answers true for a non-empty path.</summary>
	public Func<string, bool>? IsValidModelEngine;
	/// <summary>util.GetModelInfo(model).SkinCount of the engine layer; null (or a null answer) is the nil info.</summary>
	public Func<string, int?>? ModelSkinCountEngine;
	/// <summary>duplicator.Paste(player, entityList, constraintList) of the engine layer: { createdEntities, createdConstraints }. GAP: S&amp;box has no GMod duplicator; null until the engine layer has one.</summary>
	public Func<Entity?, object?, object?, object?[], object?[]>? DuplicatorPaste;
	/// <summary>duplicator.SetLocalPos(pos) of the engine layer.</summary>
	public Action<object?, object?[]>? DuplicatorSetLocalPos;
	/// <summary>The global NumModelSkins (a module function some servers have); nil in GMod by default.</summary>
	public Func<string, int?>? NumModelSkins;
	/// <summary>WireLib.PatchedDuplicator of wirelib.lua.</summary>
	public bool WireLibPatchedDuplicator;
}

public sealed class ModelInfo
{
	/// <summary>info.SkinCount</summary>
	public int SkinCount;
}

public static partial class util
{
	/// <summary>util.IsValidModel(model).</summary>
	public static bool IsValidModel( string? model ) => model is { Length: > 0 } && (GmodWorld.Current.IsValidModelEngine?.Invoke( model ) ?? true);
	/// <summary>util.GetModelInfo(model): the fields the Lua reads (SkinCount); nil when the engine layer has none.</summary>
	public static ModelInfo? GetModelInfo( string model ) => GmodWorld.Current.ModelSkinCountEngine?.Invoke( model ) is int n ? new ModelInfo { SkinCount = n } : null;
}

public static partial class duplicator
{
	/// <summary>duplicator.Paste(player, entityList, constraintList, ...): the function a script may replace (wirelib.lua does).</summary>
	public static object?[] Paste( Entity? player, object? entityList, object? constraintList, params object?[] rest )
		=> GmodWorld.Current.DuplicatorPaste?.Invoke( player, entityList, constraintList, rest ) ?? new object?[] { null, null };
	/// <summary>duplicator.SetLocalPos(pos, ...).</summary>
	public static void SetLocalPos( object? pos, params object?[] rest ) => GmodWorld.Current.DuplicatorSetLocalPos?.Invoke( pos, rest );
	/// <summary>duplicator.DoGeneric(ent, Data). GAP: the generic position/model/skin of the dupe is applied by the engine layer; the shim sets what it holds.</summary>
	public static void DoGeneric( Entity ent, IDictionary<string, object?> Data )
	{
		if ( Data.TryGetValue( "Pos", out var p ) && p is Vec3 pos ) ent.SetPos( pos );
		if ( Data.TryGetValue( "Angle", out var a ) && a is Ang ang ) ent.SetAngles( ang );
		if ( Data.TryGetValue( "Model", out var m ) && m is string model ) ent.SetModel( model );
		if ( Data.TryGetValue( "Skin", out var s ) && s is double skin ) ent.SetSkin( (int)skin );
	}
	/// <summary>duplicator.DoGenericPhysics(ent, ply, Data). GAP: duplicator.EntityPhysics.Load is the engine layer's.</summary>
	public static void DoGenericPhysics( Entity ent, Entity? ply, IDictionary<string, object?> Data ) { }
}

public static partial class scripted_ents
{
	/// <summary>scripted_ents.Get(class): a copy of the ENT table of a registered class with ClassName set; nil for an unknown class.</summary>
	public static Dictionary<string, object?>? Get( string cls )
	{
		var stored = GetStored( cls );
		if ( stored == null ) return null;
		var t = new Dictionary<string, object?>( stored.t ) { ["ClassName"] = cls };
		return t;
	}
}

public static partial class Gmod
{
	// Backwards compatibility (wire/server/wirelib.lua): the Wire_* globals are the WireLib functions.
	public static Dictionary<string, object?> Wire_CreateInputs( Entity ent, IEnumerable<string> names, IList<string?>? descs = null ) => WireLib.CreateInputs( ent, names, descs );
	public static Dictionary<string, object?> Wire_CreateOutputs( Entity ent, IEnumerable<string> names, IList<string?>? descs = null ) => WireLib.CreateOutputs( ent, names, descs );
	public static Dictionary<string, object?> Wire_AdjustInputs( Entity ent, IEnumerable<string> names, IList<string?>? descs = null ) => WireLib.AdjustInputs( ent, names, descs );
	public static Dictionary<string, object?> Wire_AdjustOutputs( Entity ent, IEnumerable<string> names, IList<string?>? descs = null ) => WireLib.AdjustOutputs( ent, names, descs );
	public static void Wire_Restored( Entity ent, string[]? force_outputs = null ) => WireLib.Restored( ent, force_outputs );
	public static void Wire_Remove( Entity ent, bool DontUnList = false ) => WireLib.Remove( ent, DontUnList );
	public static void Wire_TriggerOutput( Entity ent, string oname, object? value, WireLib.LuaOutputIterator? iter = null, bool force = false ) => WireLib.TriggerOutput( ent, oname, value, iter, force );
	public static bool Wire_Link_Start( object idx, Entity ent, Vec3 pos, string iname, string material, WireColor color, double width ) => WireLib.Link_Start( idx, ent, pos, iname, material, color, width );
	public static void Wire_Link_Node( object idx, Entity ent, Vec3 pos ) => WireLib.Link_Node( idx, ent, pos );
	public static void Wire_Link_End( object idx, Entity ent, Vec3 pos, string oname, Entity? pl = null ) => WireLib.Link_End( idx, ent, pos, oname, pl );
	public static void Wire_Link_Cancel( object idx ) => WireLib.Link_Cancel( idx );
	public static void Wire_Link_Clear( Entity ent, string iname, bool DontSendToCL = false, bool Removing = false ) => WireLib.Link_Clear( ent, iname, DontSendToCL, Removing );
	public static WireLib.LuaOutputIterator Wire_CreateOutputIterator() => WireLib.CreateOutputIterator();
	public static Dictionary<string, object?> Wire_BuildDupeInfo( Entity Ent ) => WireLib.BuildDupeInfo( Ent );
	public static void Wire_ApplyDupeInfo( Entity? ply, Entity inputEnt, Dictionary<string, object?> info, Func<object?, Entity?> GetEntByID ) => WireLib.ApplyDupeInfo( ply, inputEnt, info, GetEntByID );
}
