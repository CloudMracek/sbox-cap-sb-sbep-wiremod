using System.Collections.Generic;

namespace Wire.Gmod;

/// <summary>Entity members the transporter files need on top of the shim: the wire input values and the fields of a jamming device read off an engine entity.</summary>
public partial class Entity
{
	readonly Dictionary<string, object?> wireIn = new();

	/// <summary>The wire input value of a scripted entity without an engine device (the engine layer stores it, then calls TriggerInput).</summary>
	public void ReceiveWireInput( string name, object? value ) { wireIn[name] = value; TriggerInput( name, value ); }

	/// <summary>
	/// StarGate.LifeSupportAndWire ENT:GetWire(key, default, out): the value of a wire input (of the output when <paramref name="output"/>), default when it was never set.
	/// </summary>
	public double GetWire( string name, double def, bool output = false )
	{
		object? v = null;
		if ( Backing != null && World.Game.CapDeviceOf( Backing ) is { HasWire: true } d ) v = d.GetWire( name, def, output );
		else if ( output ) wireOut.TryGetValue( name, out v );
		else wireIn.TryGetValue( name, out v );
		return v switch { double x => x, int i => i, bool b => b ? 1 : 0, _ => def };
	}

	/// <summary>
	/// ent.CapJammingDevice / ent.IsEnabled / ent.Size / ent.Immunity of an engine jammer (the Carter Addon Pack jamming device has no
	/// scripted class here: the engine layer answers through ICapDevice). Everything else a script reads off such an entity is nil.
	/// </summary>
	object? TblFallback( string key )
	{
		if ( Backing == null || World.Game.CapDeviceOf( Backing ) is not { IsJammer: true } d ) return null;
		return key switch { "CapJammingDevice" => true, "IsEnabled" => d.JamEnabled, "Size" => d.JamSize, "Immunity" => d.JamImmunity, _ => null };
	}

	/// <summary>ent.Owner of an engine entity: the player the engine layer says owns it (the jamming device's owner).</summary>
	public Entity? OwnerOrDevice()
	{
		if ( Owner != null ) return Owner;
		if ( Backing != null && World.Game.CapDeviceOf( Backing ) is { } d && d.JamOwner is IGameEntity o ) return World.Wrap( o );
		return null;
	}
}
