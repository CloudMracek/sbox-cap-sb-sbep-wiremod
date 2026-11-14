using System;
using System.Collections;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/wireshared.lua, translated so far: the player table clean-up (Generic clean-up system for tables with players as
// keys), WireLib.GetComputeIfEntityTransformDirty and the Notify builder (lines 1313-1396). The rest of the file (1626 lines) is not translated yet
// (docs/wiremod-parity.md).

/// <summary>WireLib.GetComputeIfEntityTransformDirty(compute): the table the Lua returns (indexed by entity, callable); data is { pos, ang, result }.</summary>
public sealed class ComputeIfEntityTransformDirty<T>
{
	readonly Func<Entity, T> compute;
	readonly Dictionary<Entity, object?[]> t = new();
	public ComputeIfEntityTransformDirty( Func<Entity, T> compute ) { this.compute = compute; }

	/// <summary>__index=function(t,ent) local r={Vector(math.huge), Angle()} t[ent]=r return r end</summary>
	object?[] Index( Entity ent )
	{
		if ( !t.TryGetValue( ent, out var r ) ) { r = new object?[] { new Vec3( double.PositiveInfinity, double.PositiveInfinity, double.PositiveInfinity ), new Ang( 0, 0, 0 ), default( T ) }; t[ent] = r; }
		return r;
	}

	/// <summary>__call=function(t,ent)</summary>
	public T Call( Entity ent )
	{
		var data = Index( ent );
		var pos = ent.GetPos(); var ang = ent.GetAngles();
		if ( !pos.Equals( data[0] ) || !ang.Equals( data[1] ) )
		{
			data[0] = pos;
			data[1] = ang;
			data[2] = compute( ent );
		}
		return (T)data[2]!;
	}

	/// <summary>t[ent] = nil</summary>
	public void Remove( Entity ent ) => t.Remove( ent );
}

public static partial class WireLib
{
	// Generic clean-up system for tables with players as keys
	// WireLib.PlayerTables = setmetatable({}, {__mode = "kv"}): per world, GmodWorld.WireLibPlayerTables

	public static T RegisterPlayerTable<T>( T? tbl = null ) where T : class, IDictionary, new()
	{
		tbl ??= new T();
		GmodWorld.Current.WireLibPlayerTables.Add( tbl );
		return tbl;
	}

	/// <summary>The file level of wireshared.lua (the part translated).</summary>
	public static void LoadShared()
	{
		hook.Add( "PlayerDisconnected", "WireLib_PlayerDisconnect", args =>
		{
			var ply = (Entity?)args[0];
			foreach ( var tbl in GmodWorld.Current.WireLibPlayerTables.ToArray() )
			{
				if ( ply != null ) tbl.Remove( ply );
			}
			return null;
		} );
	}

	public static ComputeIfEntityTransformDirty<T> GetComputeIfEntityTransformDirty<T>( Func<Entity, T> compute ) => new( compute );

	// Notify --

	// ---@alias WireLib.NotifySeverity
	// ---| 0 # None
	// ---| 1 # Info
	// ---| 2 # Warning
	// ---| 3 # Error

	static readonly WireColor[] severity2color =
	{
		color_white,
		color_white,
		new WireColor( 255, 88, 1 ),
		new WireColor( 255, 32, 0 ),
	};

	static readonly WireColor WIREMOD_COLOR = new( 1, 168, 255 );

	static readonly object[][] severity2title =
	{
		new object[] { "" },
		new object[] { WIREMOD_COLOR, "[Wiremod]: " },
		new object[] { WIREMOD_COLOR, "[Wiremod ", severity2color[2], "WARNING", WIREMOD_COLOR, "]: " },
		new object[] { WIREMOD_COLOR, "[Wiremod ", severity2color[3], "ERROR", WIREMOD_COLOR, "]: " },
	};

	/// <summary>Internal. Creates a table for MsgC/chat.AddText.</summary>
	public static object?[] NotifyBuilder( string msg, int severity, WireColor? color = null )
	{
		var ret = new List<object?>();
		foreach ( var v in severity2title[severity] )
		{
			ret.Add( v );
		}
		ret.Add( color ?? severity2color[severity] );
		ret.Add( msg );
		return ret.ToArray();
	}

	/// <summary>
	/// WireLib.Notify(ply, msg, severity, chatprint, color): the client file (cl_wirelib.lua) and the server file (wirelib.lua) each assign it
	/// (Sends a colored message to the player's chat).
	/// </summary>
	public static Action<object?, string, int?, bool?, WireColor?>? Notify;

	/// <summary>WireLib.__old_renderhalos (cl_wirelib.lua).</summary>
	public static Func<object?[], object?>? __old_renderhalos;
}
