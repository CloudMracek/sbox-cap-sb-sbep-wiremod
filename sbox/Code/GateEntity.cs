using Sandbox;
using Wire.Gates;

namespace Wire.Sbox;

/// <summary>gmod_wire_gate: a prop carrying one gate action.</summary>
public sealed class GateEntity : WireEntity
{
	[Property, Sync] public string Action { get; set; } = "and";

	protected override WireNode CreateNode( WireWorld world ) => new WireGate( world, Action );
}
