using System.Collections.Generic;
using Sandbox;
using Sandbox.UI;
using Wire.Menu;

namespace Wire.Sbox;

/// <summary>The "Spacebuild" tool tab of the Q menu (TOOL.Tab = "Spacebuild" of the SBEP stools): the Wire tab's panel over those stools.</summary>
[Icon( "🚀" )]
[Title( "Spacebuild" )]
[Order( -88 )]
[StyleSheet( "/UI/WireMenuTab.razor.scss" )]
public class SpacebuildMenuTab : WireMenuTab
{
	protected override string TabName => SpaceMenu.SpacebuildTab;
	protected override bool ShowEditorEntry => false;
	protected override IEnumerable<ToolMenuEntry> TabEntries => SpaceMenu.Entries( SpaceMenu.SpacebuildTab );
}

/// <summary>The "Custom Addon Framework" tool tab of the Q menu (cl_tab.lua spawnmenu.AddToolTab( "Custom Addon Framework", "CAF" )): the CAF, RD and LS stools.</summary>
[Icon( "🌍" )]
[Title( "CAF" )]
[Order( -87 )]
[StyleSheet( "/UI/WireMenuTab.razor.scss" )]
public class CafMenuTab : WireMenuTab
{
	protected override string TabName => SpaceMenu.CafTab;
	protected override bool ShowEditorEntry => false;
	protected override IEnumerable<ToolMenuEntry> TabEntries => SpaceMenu.Entries( SpaceMenu.CafTab );
}
