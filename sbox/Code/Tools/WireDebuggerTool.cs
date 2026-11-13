using Sandbox;

namespace Wire.Sbox;

/// <summary>gmod_tool_wire_debugger: adds wire components to a HUD list that shows their ports and values; shows the ports of what you aim at. The logic is <see cref="WireDebuggerDriver"/>.</summary>
[Title( "Wire Debugger" )]
[Icon( "🔍" )]
[ClassName( "wiremod_debugger" )]
[Group( "Wire" )]
public sealed class WireDebuggerTool : ToolMode, IWireTool
{
	/// <summary>The stool's client convars as "name=value" lines: showports, orientvertical.</summary>
	[Property, Title( "Settings" )]
	public string Settings { get; set; } = "";

	WireDebuggerDriver driver;
	WireDebuggerDriver Driver => driver ??= new WireDebuggerDriver( this, () => Settings );

	public override string Description => "Shows selected components info on the HUD.";

	protected override void OnStart()
	{
		base.OnStart();
		RegisterAction( ToolInput.Primary, () => WireDebuggerDriver.LeftHelp, () => Driver.OnPrimary() );
		RegisterAction( ToolInput.Secondary, () => WireDebuggerDriver.RightHelp, () => Driver.OnSecondary() );
		RegisterAction( ToolInput.Reload, () => WireDebuggerDriver.ReloadHelp, () => Driver.OnReload() );
	}

	public override void OnControl()
	{
		IsValidState = Driver.Update();
		base.OnControl();
	}
}
