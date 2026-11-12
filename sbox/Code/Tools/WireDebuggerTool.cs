using System.Linq;
using Sandbox;

namespace Wire.Sbox;

/// <summary>gmod_tool_wire_debugger: shows the ports, links and overlay of the device you look at.</summary>
[Title( "Wire Debugger" )]
[Icon( "🔍" )]
[ClassName( "wiremod_debugger" )]
[Group( "Wire" )]
public sealed class WireDebuggerTool : ToolMode, IWireTool
{
	public override string Description => "Look at a wire device";

	public override void OnControl()
	{
		base.OnControl();
		var select = TraceSelect();
		if ( !select.IsValid() || select.GameObject.GetComponentInParent<WireEntity>() is not { } ent ) return;

		var links = ent.Links().ToDictionary( l => l.Input, l => $"{l.Source.Name}.{l.Output}" );
		var lines = ent.InputPorts.Select( p => $"in  {p.Name} [{p.Type}]" + (links.TryGetValue( p.Name, out var s ) ? $" <- {s}" : "") )
			.Concat( ent.OutputPorts.Select( p => $"out {p.Name} [{p.Type}]" ) );
		DebugOverlay.ScreenText( new Vector2( 40, 200 ), ent.Overlay + "\n\n" + string.Join( "\n", lines ), 14, TextFlag.LeftTop, Color.White, 0 );
	}
}
