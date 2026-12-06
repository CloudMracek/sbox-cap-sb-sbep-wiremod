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

	/// <summary>gate.LatchStore (the memory gates' table of cells, which data rate meters and the memory callers read off the gate entity).</summary>
	protected override object? TblMember( string key ) => key == "LatchStore" && Node is Wire.Gates.WireGate g ? g["LatchStore"] as Dictionary<double, object> : null;

	public override bool Has( string name )
		=> (name == "ReadCell" && Dev?.HasReadCell == true) || (name == "WriteCell" && Dev?.HasWriteCell == true) || (name is "GetBeaconPos" or "GetBeaconVelocity" && Node is IBeacon) || base.Has( name );

	public override object? Call( string name, params object?[] args )
	{
		if ( name == "ReadCell" && Dev?.HasReadCell == true ) return Dev.ReadCell( System.Convert.ToDouble( args[0] ) );
		if ( name == "WriteCell" && Dev?.HasWriteCell == true ) return Dev.WriteCell( System.Convert.ToDouble( args[0] ), System.Convert.ToDouble( args[1] ) );
		// ENT:GetBeaconPos(sensor) / GetBeaconVelocity(sensor) of the beacons not translated yet (pod, laser receiver, target finder)
		if ( name == "GetBeaconPos" && Node is IBeacon b ) return b.GetBeaconPos( args.Length > 0 ? args[0] as Entity : null );
		if ( name == "GetBeaconVelocity" && Node is IBeacon bv ) return bv.GetBeaconVelocity( args.Length > 0 ? args[0] as Entity : null );
		return base.Call( name, args );
	}
}
