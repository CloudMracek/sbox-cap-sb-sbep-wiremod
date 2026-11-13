using System.Collections.Generic;
using System.Linq;
using Wire.Menu;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Tools;

public class WireMenuTests
{
	[Fact]
	public void RootsFollowTheWiremenusOrder()
	{
		var roots = WireMenu.Build( WireMenu.AllEntries ).Select( r => r.Title ).ToList();
		Assert.Equal( new[] { "Chips, Gates", "Visuals", "Detection", "Input, Output", "Vehicle Control", "Physics", "Other", "Memory", "Advanced", "Tools", "Options" }, roots );
	}

	[Fact]
	public void SubCategoriesComeFirstAndToolsAreSortedByName()
	{
		var visuals = WireMenu.Build( WireMenu.AllEntries ).Single( r => r.Title == "Visuals" );
		Assert.Equal( new[] { "Holographic", "Indicators", "Lights", "Screens" }, visuals.Children.Select( c => c.Title ) );
		Assert.Equal( "Visuals/Screens", visuals.Children.Last().Path );
		var names = visuals.Tools.Select( t => t.Name ).ToList();
		Assert.Equal( names.OrderBy( n => n, System.StringComparer.OrdinalIgnoreCase ), names );
	}

	[Fact]
	public void ExtraCategoriesAreCopiesUnlessDuplicatesAreHidden()
	{
		var multi = WireMenu.AllEntries.Where( e => e.MultiCategories.Length > 0 ).ToList();
		Assert.NotEmpty( multi );
		int with = WireMenu.Build( multi ).Sum( r => r.ToolCount ), without = WireMenu.Build( multi, hideDuplicates: true ).Sum( r => r.ToolCount );
		Assert.Equal( multi.Count, without );
		Assert.Equal( multi.Count + multi.Sum( e => e.MultiCategories.Length ), with );
	}

	[Fact]
	public void FavouritesGoFirstAndFilterMatchesNames()
	{
		var fav = new HashSet<string> { "wire_button" };
		var tree = WireMenu.Build( WireMenu.AllEntries, fav );
		Assert.Equal( "Favourites", tree[0].Title );
		Assert.Equal( "Button", tree[0].Tools.Single().Name );
		var found = WireMenu.Build( WireMenu.AllEntries, null, false, "butt" );
		Assert.All( found.SelectMany( r => r.Tools ), t => Assert.Contains( "butt", t.Name, System.StringComparison.OrdinalIgnoreCase ) );
	}

	[Fact]
	public void EveryMenuToolIsAWireStoolAndKnowsItsConVars()
	{
		Assert.True( ToolMenuData.Tools.Length >= 105 );
		foreach ( var e in ToolMenuData.Tools )
		{
			Assert.True( ToolRegistry.Has( e.Short ), "no stool " + e.Short );
			var tool = ToolRegistry.Create( e.Short )!;
			Assert.Equal( e.Name, tool.DisplayName );
			Assert.Equal( e.Mode, tool.Mode );
			// the Lua ClientConVar defaults the menu starts from are the ones the tool has
			foreach ( var kv in tool.ClientConVar.Where( k => !WireMenu.DefaultOf( e, k.Key ).StartsWith( "KEY_" ) ) ) Assert.True( kv.Value == WireMenu.DefaultOf( e, kv.Key ), $"{e.Mode}.{kv.Key}: core {kv.Value} menu {WireMenu.DefaultOf( e, kv.Key )}" );
		}
	}

	[Fact]
	public void ButtonPanelMatchesTheLuaCPanel()
	{
		var b = ToolMenuData.Tools.Single( t => t.Mode == "wire_button" );
		Assert.Equal( new[] { ControlKind.Preset, ControlKind.Model, ControlKind.Check, ControlKind.Check, ControlKind.Slider, ControlKind.Slider }, b.Controls.Select( c => c.Kind ) );
		var s = b.Controls.Last();
		Assert.Equal( ("Value Off:", "value_off", -10.0, 10.0, 1), (s.Label, s.ConVar, s.Min, s.Max, s.Decimals) );
	}

	[Fact]
	public void SettingsStringListsOnlyChangedConVars()
	{
		var b = ToolMenuData.Tools.Single( t => t.Mode == "wire_button" );
		var v = new Dictionary<string, string> { ["toggle"] = "1", ["value_on"] = "1", ["value_off"] = "0", ["bogus"] = "x" };
		Assert.Equal( "toggle=1", WireMenu.SettingsString( b, v ) );
	}

	[Fact]
	public void ComboSelectionFollowsTheConVars()
	{
		var vt = ToolMenuData.Tools.Single( t => t.Mode == "wire_vthruster" );
		var mode = vt.Controls.Single( c => c.Kind == ControlKind.Combo );
		Assert.Equal( 1, WireMenu.SelectedOption( mode, _ => "1" ) );
		Assert.Equal( -1, WireMenu.SelectedOption( mode, _ => "9" ) );
	}

	[Fact]
	public void ToolOptionsReachEveryStoolSettings()
	{
		var b = ToolMenuData.Tools.Single( t => t.Mode == "wire_button" );
		var v = new Dictionary<string, string> { [WireMenu.WeldWorldConVar] = "1", [WireMenu.NoCollideConVar] = "1" };
		Assert.Equal( "wire_tool_weldworld=1", WireMenu.SettingsString( b, v ) );
	}
}
