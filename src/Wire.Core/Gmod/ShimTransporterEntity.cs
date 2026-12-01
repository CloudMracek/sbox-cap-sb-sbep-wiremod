using System;
using System.Collections.Generic;

namespace Wire.Gmod;

/// <summary>Entity members the transporter files need on top of the shim: the wire input values and the fields of a jamming device read off an engine entity.</summary>
public partial class Entity
{
	/// <summary>The engine layer sets a wire input (the shield name of it is <see cref="TriggerInputFromWire"/>).</summary>
	public void ReceiveWireInput( string name, object? value ) => TriggerInputFromWire( name, value );

	/// <summary>
	/// ent.CapJammingDevice / ent.IsEnabled / ent.Size / ent.Immunity of an engine jammer (the Carter Addon Pack jamming device has no
	/// scripted class here: the engine layer answers through ICapDevice). Everything else a script reads off such an entity is nil.
	/// </summary>
	object? TblFallback( string key )
	{
		// A script reads the fields of an entity table (gate.IsOpen, gate.Outbound, gate.jammed ...); a translated class answers for its own.
		if ( TblMember( key ) is { } m ) return m;
		if ( Backing == null || World.Game.CapDeviceOf( Backing ) is not { IsJammer: true } d ) return null;
		return key switch { "CapJammingDevice" => true, "IsEnabled" => d.JamEnabled, "Size" => d.JamSize, "Immunity" => d.JamImmunity, _ => null };
	}

	/// <summary>
	/// The fields of the entity table a translated class keeps as C# members (gate.IsOpen ...): the class answers for the names a script reads off it.
	/// (S&box forbids reflection, so each class lists them.)
	/// </summary>
	protected virtual object? TblMember( string key ) => null;

	/// <summary>ent.Owner of an engine entity: the player the engine layer says owns it (the jamming device's owner).</summary>
	public Entity? OwnerOrDevice()
	{
		if ( Owner != null ) return Owner;
		if ( Backing != null && World.Game.CapDeviceOf( Backing ) is { } d && d.JamOwner is IGameEntity o ) return World.Wrap( o );
		return null;
	}
}
