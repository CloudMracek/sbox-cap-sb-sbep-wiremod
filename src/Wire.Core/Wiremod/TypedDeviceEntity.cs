using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;

namespace Wire;

/// <summary>
/// A typed wire device (a WireNode not yet translated onto the shim) as the Lua entity an input's `Src` names. The translated entities read
/// `self.Inputs[name].Src` and call `Src:ReadCell` / `Src:WriteCell` on it; the proxy answers those for the device. GAP (bridge, goes away
/// with the last typed device): Wire_Link of the typed layer does not write the Lua-shaped Inputs table, so <see cref="WireEntHost"/> copies
/// the Src of the typed input over before each TriggerInput.
/// </summary>
public sealed class TypedDeviceEntity : Entity
{
	public readonly WireNode Node;
	public TypedDeviceEntity( WireNode node ) { Node = node; }

	WireDevice? Dev => Node as WireDevice;

	public override bool Has( string name )
		=> (name == "ReadCell" && Dev?.HasReadCell == true) || (name == "WriteCell" && Dev?.HasWriteCell == true) || base.Has( name );

	public override object? Call( string name, params object?[] args )
	{
		if ( name == "ReadCell" && Dev?.HasReadCell == true ) return Dev.ReadCell( System.Convert.ToDouble( args[0] ) );
		if ( name == "WriteCell" && Dev?.HasWriteCell == true ) return Dev.WriteCell( System.Convert.ToDouble( args[0] ), System.Convert.ToDouble( args[1] ) );
		return base.Call( name, args );
	}
}
