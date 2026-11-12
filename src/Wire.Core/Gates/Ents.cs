using System;
using System.Collections.Generic;

namespace Wire.Gates;

/// <summary>Helpers for gates that talk to the game (entity.lua, find.lua, rangerdata.lua, serverinfo.lua).</summary>
static class Ents
{
	/// <summary>The game world, or the empty one without an engine.</summary>
	public static IGameWorld Game( WireGate gate ) => gate.World.GameOrEmpty;

	/// <summary>
	/// An ENTITY value as the engine entity, or null for NULL. A reference to a wire node is resolved
	/// through the game world; one without an engine entity counts as NULL.
	/// </summary>
	public static IGameEntity? E( WireGate gate, object? v )
	{
		var target = v switch
		{
			WireEntityRef r => r.Target,
			IWireEntity e => e,
			_ => null,
		};
		return target switch
		{
			IGameEntity g => g,
			WireNode n => gate.World.Game?.EntityOf( n ),
			_ => null,
		};
	}

	/// <summary>Ent:IsValid() / IsValid(Ent) on an entity value.</summary>
	public static bool Valid( IGameEntity? e ) => e != null && e.IsValid;

	/// <summary>An entity as a wire value (NULL for null).</summary>
	public static WireEntityRef Ref( IWireEntity? e ) => WireEntityRef.Of( e );

	/// <summary>
	/// GMod's IsValid(v) on an array element: nil, false and values without an IsValid method are not
	/// valid, entities ask themselves, numbers and true error (IsValid indexes them).
	/// </summary>
	public static bool IsValidAny( object? v ) => v switch
	{
		null or false => false,
		WireEntityRef r => r.IsValid,
		IWireEntity e => e.IsValid,
		double or bool => throw new WireException( $"attempt to index local 'object' (a {G.LuaType( v )} value)" ),
		_ => false,
	};

	/// <summary>The entity an array element refers to (for identity lookups).</summary>
	public static IWireEntity? Target( object? v ) => v switch
	{
		WireEntityRef r => r.Target,
		IWireEntity e => e,
		_ => null,
	};

	/// <summary>The valid entities of an ARRAY, in ipairs order (stops at the first nil).</summary>
	public static List<IWireEntity> ValidEntities( object? array )
	{
		var list = new List<IWireEntity>();
		if ( array is not List<object> l ) return list;
		foreach ( var v in l )
		{
			if ( v == null ) break;
			if ( IsValidAny( v ) ) list.Add( Target( v )! );
		}
		return list;
	}

	/// <summary>
	/// WireLib.clampForce: each component through math.Clamp to +-100000 * MaxVelocity (so NaN becomes
	/// the lower limit, as LuaJIT's max/min pick the second operand).
	/// </summary>
	public static Vec3 ClampForce( WireGate gate, Vec3 v )
	{
		double max = 100000 * Game( gate ).GetMaxVelocity(), min = -max;
		return new Vec3( G.Clamp( v.X, min, max ), G.Clamp( v.Y, min, max ), G.Clamp( v.Z, min, max ) );
	}
}
