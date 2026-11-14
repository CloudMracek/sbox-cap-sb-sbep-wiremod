using System.Collections.Generic;
using Wire.Entities;

namespace Wire.Space;

/// <summary>
/// The engine entity of one Spacebuild scripted entity (base_rd3_entity and its children, the resource nodes, pumps, valves, environments):
/// the wire device the engine spawns through <see cref="EntityRegistry"/>. <see cref="SpaceHost"/> stands the translated entity
/// (src/Wire.Core/Space/Ent, 1:1 of lua/entities/*) on it. It contains no Spacebuild logic.
/// </summary>
public sealed class SpaceDevice : WireDevice
{
	readonly string className;
	string printName = "";
	public SpaceDevice( WireWorld w, string className ) : base( w )
	{
		this.className = className;
		SpaceHost.For( w ).Track( this );
	}

	public override string ClassName => className;
	public override string PrintName => printName.Length > 0 ? printName : className;
	internal void SetPrintName( string n ) => printName = n;

	/// <summary>The scripted entity standing on the device (null until the host made it).</summary>
	public Gmod.Entity? Scripted => SpaceHost.For( World ).EntityOf( this );

	public override void TriggerInput( string name, object value, OutputIterator? iter ) => SpaceHost.For( World ).WireInput( this, name, value );
	public override void Use( IGamePlayer? activator, IGameEntity? caller ) => SpaceHost.For( World ).Use( this, activator );
	protected override void OnRemove() => SpaceHost.For( World ).Untrack( this );
}
