using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

// Shim additions the transporters (transporter.lua, atlantis_transporter/*, atlantis_transporter_doors.lua) need:
// the net library, sound.Play, util.IsInWorld, ents.FindInBox, MMatrix.RotationMatrix, a few Entity / PhysObj methods,
// the resource calls of StarGate.WireRD and constraint.NoCollide / Weld over the engine layer's constraints.

/// <summary>The net message the translated code wrote (<see cref="net.Start"/> ... <see cref="net.Send"/>), as the engine layer gets it.</summary>
public sealed record NetMessage( string Name, IReadOnlyList<object?> Args );

public sealed partial class GmodWorld
{
	/// <summary>net.Send(ply) / net.Broadcast(): (name, target player or null for everyone, the values written in order).</summary>
	public event Action<string, Entity?, IReadOnlyList<object?>>? OnNet;
	/// <summary>sound.Play(path, pos, level, pitch).</summary>
	public event Action<string, Vec3, double, double>? OnSoundPlay;
	/// <summary>net.Receive(name, fn(len, ply)) handlers.</summary>
	internal readonly Dictionary<string, Action<int, Entity?>> NetReceivers = new();

	internal void RaiseNet( string name, Entity? target, IReadOnlyList<object?> args ) => OnNet?.Invoke( name, target, args );
	internal void RaiseSoundPlay( string path, Vec3 pos, double level, double pitch ) => OnSoundPlay?.Invoke( path, pos, level, pitch );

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

/// <summary>net.* of GMod: writes go out as one <see cref="NetMessage"/>, reads come from the values of <see cref="GmodWorld.ReceiveNet"/>.</summary>
public static class net
{
	[ThreadStatic] static string? name;
	[ThreadStatic] static List<object?>? written;
	[ThreadStatic] static object?[]? reading;
	[ThreadStatic] static int pos;

	public static void Start( string n ) { name = n; written = new(); }
	public static void WriteEntity( Entity? e ) => written?.Add( e );
	public static void WriteInt( int v, int bits ) => written?.Add( v );
	public static void WriteBit( bool b ) => written?.Add( b );
	public static void WriteString( string s ) => written?.Add( s );
	public static void WriteTable( object? t ) => written?.Add( t );
	public static void Send( Entity? ply ) => Out( ply );
	public static void Broadcast() => Out( null );
	/// <summary>net.SendToServer() on the client: the engine layer (or a test) calls <see cref="GmodWorld.ReceiveNet"/> with the values.</summary>
	public static void SendToServer() { var n = name; var w = written; name = null; written = null; if ( n != null ) GmodWorld.Current.RaiseNet( n, null, w ?? new() ); }
	static void Out( Entity? ply ) { var n = name; var w = written; name = null; written = null; if ( n != null ) GmodWorld.Current.RaiseNet( n, ply, w ?? new() ); }

	public static void Receive( string n, Action<int, Entity?> fn ) => GmodWorld.Current.NetReceivers[n] = fn;

	internal static void BeginRead( object?[] values ) { reading = values; pos = 0; }
	internal static void EndRead() { reading = null; pos = 0; }
	static object? Next() => reading != null && pos < reading.Length ? reading[pos++] : null;
	public static Entity? ReadEntity() => Next() as Entity;
	public static int ReadInt( int bits ) => Next() is int i ? i : 0;
	public static bool ReadBit() => Next() is true;
	public static string ReadString() => Next() as string ?? "";
	public static object? ReadTable() => Next();
}

/// <summary>sound.Play(path, pos, level, pitch).</summary>
public static class sound
{
	public static void Play( string path, Vec3 pos, double level = 75, double pitch = 100 ) => GmodWorld.Current.RaiseSoundPlay( path, pos, level, pitch );
}

public static partial class util
{
	/// <summary>util.IsInWorld(pos).</summary>
	public static bool IsInWorld( Vec3 pos ) => GmodWorld.Current.Game.IsInWorld( pos );
	/// <summary>util.AddNetworkString(name): the shim needs no pooling of message names.</summary>
	public static void AddNetworkString( string name ) { }
	/// <summary>util.tobool(v).</summary>
	public static bool tobool( object? v ) => Gmod.tobool( v );
}

public static partial class ents
{
	/// <summary>ents.FindInBox(mins, maxs): the scripted entities and the engine's whose position (or bounds) lie in the box.</summary>
	public static List<Entity> FindInBox( Vec3 a, Vec3 b )
	{
		var w = GmodWorld.Current;
		var mn = new Vec3( Math.Min( a.X, b.X ), Math.Min( a.Y, b.Y ), Math.Min( a.Z, b.Z ) );
		var mx = new Vec3( Math.Max( a.X, b.X ), Math.Max( a.Y, b.Y ), Math.Max( a.Z, b.Z ) );
		var ret = new List<Entity>();
		foreach ( var e in w.All )
		{
			if ( e.Backing != null || !e.IsValid() ) continue;
			var p = e.GetPos();
			if ( p.X >= mn.X && p.X <= mx.X && p.Y >= mn.Y && p.Y <= mx.Y && p.Z >= mn.Z && p.Z <= mx.Z ) ret.Add( e );
		}
		foreach ( var g in w.Game.FindInBox( mn, mx ) ) { var e = w.Wrap( g ); if ( e.IsValid() && !ret.Contains( e ) ) ret.Add( e ); }
		return ret;
	}
}

public static partial class StarGate
{
	/// <summary>
	/// StarGate.GetConstrainedEnts(ent) without a pass limit: {} when the entity has no constraints (the Lua returns an empty table,
	/// never nil), else every constrained entity.
	/// </summary>
	public static List<Entity> GetConstrainedEnts( Entity e ) => constraint.HasConstraints( e ) ? constraint.GetAllConstrainedEntities( e ) : new List<Entity>();
}

public static partial class constraint
{
	/// <summary>constraint.NoCollide(e1, e2, bone1, bone2): through the engine layer's constraints; entities that are only scripted (no engine body) have none.</summary>
	public static IGameConstraint? NoCollide( Entity a, Entity b, int bone1, int bone2 )
		=> a.Backing != null && b.Backing != null ? a.World.Game.CreateNoCollide( a.Backing, b.Backing, bone1, bone2 ) : null;
	/// <summary>constraint.Weld(e1, e2, bone1, bone2, forcelimit, nocollide).</summary>
	public static IGameConstraint? Weld( Entity a, Entity b, int bone1, int bone2, double forcelimit, bool nocollide )
		=> a.Backing != null && b.Backing != null ? a.World.Game.CreateWeldEx( a.Backing, b.Backing, bone1, bone2, forcelimit, nocollide ) : null;
	/// <summary>constraint.NoCollide(e1, e2, bone1, bone2, 0, true) as the doors call it (extra arguments are ignored by GMod).</summary>
	public static IGameConstraint? NoCollide( Entity a, Entity b, int bone1, int bone2, double a5, bool a6 ) => NoCollide( a, b, bone1, bone2 );
}

/// <summary>MMatrix of lua/stargate/shared/matrix.lua: only what the translated code calls.</summary>
public sealed class MMatrix
{
	readonly double[,] m;
	MMatrix( double[,] v ) { m = v; }

	/// <summary>MMatrix.RotationMatrix(vector, angle): the 3x3 rotation about the axis by the angle (degrees).</summary>
	public static MMatrix RotationMatrix( Vec3 vector, double angle )
	{
		double[] a = { vector.X, vector.Y, vector.Z };
		var rad = angle * Math.PI / 180;
		var c = Math.Cos( rad );
		var s = Math.Sin( rad );
		return new MMatrix( new[,]
		{
			{ c + (1 - c) * Math.Pow( a[0], 2 ), (1 - c) * a[0] * a[1] - s * a[2], (1 - c) * a[0] * a[2] + s * a[1] },
			{ (1 - c) * a[1] * a[0] + s * a[2], c + (1 - c) * Math.Pow( a[1], 2 ), (1 - c) * a[1] * a[2] - s * a[0] },
			{ (1 - c) * a[0] * a[2] - s * a[1], (1 - c) * a[2] * a[1] + s * a[0], c + (1 - c) * Math.Pow( a[2], 2 ) },
		} );
	}

	/// <summary>matrix * vector (MMatrix.Multiply with a Vector): a Vector.</summary>
	public static Vec3 operator *( MMatrix r, Vec3 v ) => new(
		r.m[0, 0] * v.X + r.m[0, 1] * v.Y + r.m[0, 2] * v.Z,
		r.m[1, 0] * v.X + r.m[1, 1] * v.Y + r.m[1, 2] * v.Z,
		r.m[2, 0] * v.X + r.m[2, 1] * v.Y + r.m[2, 2] * v.Z );
}

public partial class Entity
{
	/// <summary>Entity:SetNotSolid(bool).</summary>
	public void SetNotSolid( bool b ) => Backing?.SetNotSolid( b );
	/// <summary>Entity:SetPlaybackRate(rate).</summary>
	public void SetPlaybackRate( double rate ) => Backing?.SetPlaybackRate( rate );
	/// <summary>Entity:DrawShadow(bool).</summary>
	public void DrawShadow( bool b ) => Backing?.DrawShadow( b );
	string entName = "";
	/// <summary>Entity:SetName(name) / GetName().</summary>
	public void SetName( string n ) => entName = n;
	public string GetName() => Backing != null ? Backing.GetName() : entName;
	/// <summary>Entity:OBBCenter(): scripted entities without a body have their origin.</summary>
	public Vec3 OBBCenter() => Backing?.OBBCenter() ?? Vec3.Zero;
	/// <summary>Entity:IsWeapon().</summary>
	public bool IsWeapon() => Backing?.IsWeapon() ?? false;
	/// <summary>Entity:GetRenderMode().</summary>
	public int GetRenderMode() => Backing?.GetRenderMode() ?? 0;
	/// <summary>Entity:CPPISetOwner(ply): GAP, the prop protection of the engine layer; the shim records the owner.</summary>
	public void CPPISetOwner( Entity? ply ) => Owner = ply;
	/// <summary>Player:SetEyeAngles(ang).</summary>
	public void SetEyeAngles( Ang a ) => AsPlayer?.SetEyeAngles( a );
	/// <summary>Player:EyeAngles().</summary>
	public Ang EyeAngles() => AsPlayer?.EyeAngles() ?? GetAngles();
	/// <summary>Player:IsConnected().</summary>
	public bool IsConnected() => Backing != null && Backing.IsValid;
	/// <summary>Player:Name().</summary>
	public string Name() => AsPlayer?.Nick() ?? "";
	/// <summary>Player:SetAngles for an NPC and Entity:SetAngles are the same call; Player:GetAimVector():Angle().</summary>
	public static Ang Angle( Vec3 v ) => SourceMath.VectorAngles( v );

	// ---- StarGate.WireRD: AddResource / GetResource / ConsumeResource / SupplyResource ----
	// GAP: Resource Distribution is not part of the addon. With no RD installed (self.HasRD false) the Lua answers exactly like this:
	// AddResource does nothing, GetResource answers the default of the call, nothing is consumed.
	/// <summary>self:AddResource(resource, maximum, default).</summary>
	public void AddResource( string resource, double maximum, double def = 0 ) { }
	/// <summary>self:GetResource(resource, default).</summary>
	public double GetResource( string resource, double def = 0 ) => def;
	/// <summary>self:ConsumeResource(resource, amount).</summary>
	public double ConsumeResource( string resource, double amount ) => 0;
}

public sealed partial class PhysObj
{
	double mass = 1;
	/// <summary>PhysObj:SetMass(mass).</summary>
	public void SetMass( double m ) { mass = m; backing?.SetMass( m ); }
	public double GetMass() => backing?.GetMass() ?? mass;
	/// <summary>PhysObj:IsMoveable().</summary>
	public bool IsMoveable() => IsMotionEnabled();
	public Ang GetAngles() => backing?.GetAngles() ?? ent.GetAngles();
	public void SetAngles( Ang a ) { if ( backing != null ) backing.SetAngles( a ); else ent.SetAngles( a ); }
}
