using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

public partial class Entity
{
	// the extra arguments of CallOnRemove(name, fn, ...) belong to the callback they were given with: keyed by that callback, so a later
	// registration of the same name without arguments, or its removal, drops them
	readonly Dictionary<Action<Entity>, object?[]> onDieArgs = new();

	/// <summary>Entity:CallOnRemove(name, fn, ...) with the extra arguments kept as OnDieFunctions[name].Args (e2lib.lua getOwner reads Args of GetCountUpdate and undo1).</summary>
	public void CallOnRemove( string name, Action<Entity> fn, params object?[] args ) { CallOnRemove( name, fn ); onDieArgs[fn] = args; }

	/// <summary>entity.OnDieFunctions[name].Args, nil (null) when there is none.</summary>
	public object?[]? OnDieFunctionArgs( string name )
	{
		foreach ( var c in onRemove )
			if ( c.Name == name ) return onDieArgs.TryGetValue( c.Fn, out var a ) ? a : null;
		return null;
	}
}
