using System.Collections.Generic;
using Sandbox;
using Wire.Gates;

namespace Wire.Sbox;

/// <summary>gmod_tool_wire_gate: primary places a gate welded to the surface, secondary places it unwelded,
/// reload changes the action of the gate you look at.</summary>
[Title( "Wire Gate" )]
[Icon( "🔀" )]
[ClassName( "wiremod_gate" )]
[Group( "Wire" )]
public sealed class WireGateTool : ToolMode, IWireTool
{
	[Property, Title( "Gate" )]
	public string Gate { get; set; } = "and";

	public override string Description => GateActions.Get( Gate ) is { } g ? $"{g.Group}: {g.Name}" : $"Unknown gate '{Gate}'";
	public override IEnumerable<string> TraceIgnoreTags => ["constraint", "collision"];

	protected override void OnStart()
	{
		base.OnStart();
		RegisterAction( ToolInput.Primary, () => "Place gate", () => Place( false ) );
		RegisterAction( ToolInput.Secondary, () => "Place without weld", () => Place( true ) );
		RegisterAction( ToolInput.Reload, () => "Change gate", ChangeTarget );
	}

	void Place( bool noWeld )
	{
		var select = TraceSelect();
		if ( !select.IsValid() ) return;
		var surface = select.WorldTransform();
		Spawn( select, Gate, new Transform( surface.Position, surface.Rotation ), noWeld );
	}

	void ChangeTarget()
	{
		var select = TraceSelect();
		if ( select.IsValid() ) SetAction( select.GameObject, Gate );
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	public void Spawn( SelectionPoint point, string gate, Transform transform, bool noWeld )
	{
		var input = noWeld ? ToolInput.Secondary : ToolInput.Primary;
		if ( GateActions.Get( gate ) is not { IsBanned: false } ) return;
		if ( !FireToolAction( input ) ) return;

		var go = WireSpawn.Device( "wire_gate", transform, point, noWeld );
		go.AddComponent<GateEntity>().Action = gate;
		ApplyPhysicsProperties( go );
		// The gate's owner (gate:GetPlayer() in GMod), as the gamemode's own tools record it.
		Ownable.Set( go, Rpc.Caller );
		go.NetworkSpawn( true, null );
		Track( go );
		CheckContraptionStats( point.GameObject );
		FirePostToolAction( input );
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	public void SetAction( GameObject target, string gate )
	{
		if ( target.GetComponentInParent<GateEntity>() is not { } ent ) return;
		if ( GateActions.Get( gate ) is not { IsBanned: false } ) return;
		if ( !FireToolAction( ToolInput.Reload ) ) return;
		ent.Action = gate;
		ent.Rebuild();
		FirePostToolAction( ToolInput.Reload );
	}
}
