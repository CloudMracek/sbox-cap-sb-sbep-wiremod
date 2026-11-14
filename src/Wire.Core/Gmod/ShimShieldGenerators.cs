using System;
using System.Collections.Generic;

namespace Wire.Gmod;

// Shim additions of the shield generator port (shield_generator, ship_shield_generator, shield_identifier, shield_core_button,
// tokra_emmiter, tokra_key): the members these scripts read off the entities they spawn (Lua duck typing), the net library
// pieces shield_identifier needs, math.* and a few Entity calls.

/// <summary>ENT.Sounds of a generator (<c>self.Sounds.Engage</c>, <c>self.Parent.Sounds.Disengage</c>, <c>self.Sounds.Fail[1]</c>).</summary>
public sealed class ShieldSounds
{
	public string Engage = "", Disengage = "";
	/// <summary>Fail = {Sound(...), Sound(...)}: Lua index 1 and 2 are [0] and [1] here.</summary>
	public string[] Fail = Array.Empty<string>();
}

/// <summary>
/// What the generators read and call on the entity they make with <c>ents.Create("shield")</c> / <c>ents.Create("ship_shield")</c>
/// (lua/entities/shield, lua/entities/ship_shield): the classes registered under those names implement it.
/// </summary>
public interface IShieldEntity
{
	/// <summary>e.Size.</summary>
	double Size { get; set; }
	/// <summary>e.Disable (a shield that found another shield on its spot sets it).</summary>
	bool Disable { get; }
	/// <summary>e.nocollide[ent] (shield) -- the table of entities that pass the shield.</summary>
	Dictionary<Entity, bool> nocollide { get; }
	/// <summary>e:IsContainment().</summary>
	bool IsContainment();
	/// <summary>e:DrawBubbleEffect().</summary>
	void DrawBubbleEffect();
	/// <summary>e:AddAthmosphere().</summary>
	void AddAthmosphere();
}

/// <summary>ents.Create("tokra_shield") as tokra_key calls it: ent:Immunity(Gen1, Gen2), ent:CreateCollision(Gen1, Gen2).</summary>
public interface ITokraShield
{
	void Immunity( Entity gen1, Entity gen2 );
	void CreateCollision( Entity gen1, Entity gen2 );
}

/// <summary>self.Parent:TrueUse(activator) of shield_core_button: the entity (shield_core) that owns the button implements it.</summary>
public interface IShieldCoreTrueUse
{
	void TrueUse( Entity? ply );
}

/// <summary>math.* of Lua (names kept).</summary>
public static partial class math
{
	public const double pi = Math.PI;
	/// <summary>math.Clamp(v, min, max) of GMod: math.min(math.max(v, min), max), so max wins when min is above it.</summary>
	public static double Clamp( double v, double min, double max ) => Math.Min( Math.Max( v, min ), max );
	public static double ceil( double v ) => Math.Ceiling( v );
	public static double floor( double v ) => Math.Floor( v );
	public static double exp( double v ) => Math.Exp( v );
	public static double sin( double v ) => Math.Sin( v );
	public static double cos( double v ) => Math.Cos( v );
	/// <summary>math.rad(deg)</summary>
	public static double rad( double deg ) => deg * Math.PI / 180.0;
	public static double Round( double v ) => Math.Floor( v + 0.5 );
	/// <summary>math.random(m, n): an integer in [m, n].</summary>
	public static int random( int m, int n ) => (int)random( (double)m, (double)n );
	/// <summary>The number a wire input holds (v >= 1 on nil is an error in Lua, so null throws here too).</summary>
	public static double tonumber( object? v ) => v switch { double d => d, int i => i, bool b => b ? 1 : 0, _ => Convert.ToDouble( v ) };
}

public static partial class Gmod
{
	/// <summary>The global WireAddon (shield_identifier: <c>if (WireAddon) then</c>); the S&amp;box wire is always there.</summary>
	public static bool WireAddon = true;
}

public sealed partial class GmodWorld
{
	/// <summary>net.Send(ply) / net.Broadcast(): (name, target player or null for everyone, the values written in order).</summary>
	public event Action<string, Entity?, IReadOnlyList<object?>>? OnNet;
	/// <summary>net.Receive(name, fn(len, ply)) handlers.</summary>
	internal readonly Dictionary<string, Action<int, Entity?>> NetReceivers = new();
	internal void RaiseNet( string name, Entity? target, IReadOnlyList<object?> args ) => OnNet?.Invoke( name, target, args );
	/// <summary>net.Receive(name, fn) of a CLIENT block: the messages the server sends with net.Send / net.Broadcast.</summary>
	internal readonly Dictionary<string, Action<int>> ClientNetReceivers = new();
	/// <summary>A net message of the server reaches the client: the values in the order they were written, then the client net.Receive handler runs.</summary>
	public void ReceiveNetClient( string name, params object?[] args )
	{
		Enter();
		if ( !ClientNetReceivers.TryGetValue( name, out var fn ) ) return;
		net.BeginRead( args );
		try { fn( args.Length ); } finally { net.EndRead(); }
	}

	/// <summary>
	/// A net message of a client reaches the server (net.SendToServer on the client): the values in the order they were written,
	/// then the net.Receive handler runs with the sender.
	/// </summary>
	public void ReceiveNet( string name, Entity? ply, params object?[] args )
	{
		Enter();
		if ( !NetReceivers.TryGetValue( name, out var fn ) ) return;
		net.BeginRead( args );
		try { fn( args.Length, ply ); } finally { net.EndRead(); }
	}
}

/// <summary>net.* of GMod: writes go out as one message through <see cref="GmodWorld.OnNet"/>, reads come from the values of <see cref="GmodWorld.ReceiveNet"/>.</summary>
public static partial class net
{
	[ThreadStatic] static string? name;
	[ThreadStatic] static List<object?>? written;
	[ThreadStatic] static object?[]? reading;
	[ThreadStatic] static int pos;

	public static void Start( string n ) { name = n; written = new(); }
	/// <summary>net.Start(name, unreliable): the second argument is the unreliable flag, the shim sends every message alike.</summary>
	public static void Start( string n, object? unreliable ) => Start( n );
	public static void WriteEntity( Entity? e ) => written?.Add( e );
	public static void WriteUInt( double v, int bits ) => written?.Add( (int)v );
	public static void WriteInt( int v, int bits ) => written?.Add( v );
	public static void WriteBool( bool b ) => written?.Add( b );
	public static void WriteVector( Vec3 v ) => written?.Add( v );
	/// <summary>net.WriteAngle(a).</summary>
	public static void WriteAngle( Ang a ) => written?.Add( a );
	public static void WriteBit( bool b ) => written?.Add( b );
	public static void WriteString( string s ) => written?.Add( s );
	/// <summary>net.WriteFloat(f).</summary>
	public static void WriteFloat( double f ) => written?.Add( f );
	public static void WriteTable( object? t ) => written?.Add( t );
	public static void Send( Entity? ply ) => Out( ply );
	public static void Broadcast() => Out( null );
	/// <summary>net.SendToServer() on the client: the engine layer (or a test) calls <see cref="GmodWorld.ReceiveNet"/> with the values.</summary>
	public static void SendToServer() { var n = name; var w = written; name = null; written = null; if ( n != null ) GmodWorld.Current.RaiseNet( n, null, w ?? new() ); }
	static void Out( Entity? ply ) { var n = name; var w = written; name = null; written = null; if ( n != null ) GmodWorld.Current.RaiseNet( n, ply, w ?? new() ); }

	public static void Receive( string n, Action<int, Entity?> fn ) => GmodWorld.Current.NetReceivers[n] = fn;
	/// <summary>net.Receive(name, fn(len)) in a CLIENT block: the client has its own receivers (one process holds both realms here).</summary>
	public static void Receive( string n, Action<int> fn ) => GmodWorld.Current.ClientNetReceivers[n] = fn;

	internal static void BeginRead( object?[] values ) { reading = values; pos = 0; }
	internal static void EndRead() { reading = null; pos = 0; }
	static object? Next() => reading != null && pos < reading.Length ? reading[pos++] : null;
	public static Entity? ReadEntity() => Next() as Entity;
	public static int ReadUInt( int bits ) => Next() is int i ? i : 0;
	public static int ReadInt( int bits ) => Next() is int i ? i : 0;
	public static Vec3 ReadVector() => Next() is Vec3 v ? v : Vec3.Zero;
	/// <summary>net.ReadAngle().</summary>
	public static Ang ReadAngle() => Next() is Ang a ? a : default;
	public static bool ReadBool() => Next() is true;
	public static bool ReadBit() => Next() is true;
	public static string ReadString() => Next() as string ?? "";
	public static object? ReadTable() => Next();
}

public static partial class util
{
	/// <summary>util.AddNetworkString(name): the shim needs no pooling of message names.</summary>
	public static void AddNetworkString( string name ) { }
}

public static class ShimShieldGeneratorsExt
{
	/// <summary>Player:AddCount(limit, ent): GAP, the sandbox prop limits are the engine layer's; nothing is counted.</summary>
	public static void AddCount( this Entity ply, string limit, Entity ent ) { }
}
