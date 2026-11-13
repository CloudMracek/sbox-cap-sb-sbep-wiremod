using System.Collections.Generic;
using Sandbox;
using Sandbox.UI;
using Wire.Menu;

namespace Wire.Sbox;

/// <summary>The CAP (Stargate Carter Addon Pack) tab of the Q menu: the Wire tab's panel over the CAP entity list and stools.</summary>
[Icon( "🌀" )]
[Title( "CAP" )]
[Order( -89 )]
[StyleSheet( "/UI/WireMenuTab.razor.scss" )]
public class CapMenuTab : WireMenuTab
{
	protected override string TabName => "CAP";
	protected override bool ShowEditorEntry => false;
	protected override IEnumerable<ToolMenuEntry> TabEntries => CapMenu.Entries;

	/// <summary>A CAP entity entry spawns its class through cap_creator: the class travels as the "name" convar.</summary>
	protected override void OnValuesLoaded( ToolMenuEntry e )
	{
		if ( CapMenu.ClassOf( e ) is { } cls ) SetValue( "name", cls );
	}
}
