using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Tools;

/// <summary>TOOL.BuildCPanel of the SBEP stool files (vgui controls of the shim) and their language strings.</summary>
[Collection( "space" )]
public class SbepStoolPanelTests
{
	static (FakeToolEnv Env, Panel Panel) Build( string tool )
	{
		var env = new FakeToolEnv( ToolRegistry.Create( tool )! );
		var gw = GmodWorld.For( env.World ).Enter();
		((SbepTool)env.Tool).CreateConVars( gw );
		Wire.Space.Sbep.SbepModelLists.Load();
		var tool2 = (SbepTool)ToolRegistry.Create( tool )!;
		tool2.Env = env;
		var panel = new Panel();
		tool2.BuildCPanel( panel );
		return (env, panel);
	}

	/// <summary>The panels under p at any depth.</summary>
	static IEnumerable<Panel> Descendants( Panel p ) => p.Children.SelectMany( c => Descendants( c ).Prepend( c ) );

	[Fact]
	public void DoorPanelHasTheTwoCheckBoxesAndOneCategoryPerGroup()
	{
		var (_, p) = Build( "sbep_door" );
		Assert.Equal( "SBEP Door", p.Name );
		Assert.Equal( 10, p.Spacing );
		var boxes = p.Children.Where( c => c.Class == "DCheckBoxLabel" ).ToList();
		Assert.Equal( new[] { "Create Wire Inputs:", "Enable Use Key:" }, boxes.Select( b => b.GetText() ) );
		Assert.Equal( "sbep_door_wire", boxes[0].Button!.ConVarName );
		Assert.True( boxes[0].GetChecked() );
		Assert.True( boxes[1].GetChecked() );
		var cats = p.Children.Where( c => c.Class == "DCollapsibleCategory" ).ToList();
		Assert.NotEmpty( cats );
		var icons = Descendants( p ).Where( c => c.Class == "SpawnIcon" ).ToList(); // grid:AddItem( icon ): item:SetParent( grid )
		Assert.NotEmpty( icons );
		Assert.All( icons, i => Assert.Equal( "DGrid", i.Parent!.Class ) );
		Assert.All( icons, i => Assert.Equal( i.IconModel, i.ToolTip ) );
		Assert.All( cats, c => Assert.Equal( GmodConst.TOP, c.DockMode ) );
	}

	[Fact]
	public void ClampPanelHasTheUseCheckBox()
	{
		var (_, p) = Build( "sbep_docking_clamp" );
		Assert.Equal( "SBEP Docking Clamp", p.Name );
		var box = Assert.Single( p.Children, c => c.Class == "DCheckBoxLabel" );
		Assert.Equal( "sbep_docking_clamp_allowuse", box.Button!.ConVarName );
		Assert.Contains( Descendants( p ), c => c.Class == "SpawnIcon" && c.Parent!.Class == "DGrid" ); // grid:AddItem( icon ) moved it from the panel
	}

	[Fact]
	public void SkinSelectorListsClickSkinAndGlass()
	{
		var (_, p) = Build( "sbep_smb_skin_selector" );
		Assert.Equal( "SBEP SmallBridge Skin Selector", p.Name );
		var model = p.Items[0];
		Assert.Equal( "models/smallbridge/hulls_sw/sbhulle1.mdl", model.IconModel );
		var skins = p.Items[1];
		var glass = p.Items[2];
		var skinList = (DListView)skins;
		var glassList = (DListView)glass;
		Assert.Equal( 5, skinList.Lines.Count );
		Assert.Equal( 2, glassList.Lines.Count );
		skinList.CallOnClickLine( skinList.Lines[3] );
		Assert.True( skinList.Lines[3].IsLineSelected() );
		Assert.Equal( 4, model.Entity!.Skin );
		Assert.Equal( "2", GmodWorld.Current.ClientConVarDefaults["sbep_smb_skin_selector_skin"] );
		glassList.CallOnClickLine( glassList.Lines[2] );
		Assert.Equal( "1", GmodWorld.Current.ClientConVarDefaults["sbep_smb_skin_selector_glass"] );
	}

	[Fact]
	public void PartSpawnerPanelHasSkinComboAndThreeCheckBoxes()
	{
		var (_, p) = Build( "sbep_part_spawner" );
		Assert.Equal( "SBEP Part Spawner", p.Name );
		var combo = (DComboBox)Assert.Single( p.Children, c => c.Class == "DComboBox" );
		Assert.Equal( new[] { "Advanced", "SlyBridge", "MedBridge2", "Jaanus", "Scrappers" }, combo.Choices );
		Assert.Equal( "Advanced", combo.Text );
		combo.OnSelect!( combo, 3, "MedBridge2" );
		Assert.Equal( "3", GmodWorld.Current.ClientConVarDefaults["sbep_part_spawner_skin"] );
		Assert.Equal( new[] { "Glass:", "Habitable Module:", "Weld:" }, p.Children.Where( c => c.Class == "DCheckBoxLabel" ).Select( c => c.GetText() ) );
		// the SpawnIcons come from list SBEP_SmallBridgeModels (sbep_smallbridge_lists.lua)
	}

	[Fact]
	public void LanguageStringsOfTheStoolFiles()
	{
		var t = (SbepTool)ToolRegistry.Create( "sbep_door" )!;
		Assert.Equal( "SBEP Door Tool", t.DisplayName );
		Assert.Equal( "Left click to spawn a door. Right-click a door to cycle through any alternative models.", t.LeftHelp );
	}

	[Fact]
	public void DoorErrorUserMessageReachesTheClientNotification()
	{
		var env = new FakeToolEnv( ToolRegistry.Create( "sbep_door" )! );
		env.ConVars.Set( "wire", "0" );
		env.ConVars.Set( "enableuse", "0" );
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, new Vec3( 0, 0, 1 ) ) ) );
		Assert.Contains( "Cannot be both unusable and unwireable.", env.Notes );
	}

	[Theory]
	[InlineData( "gyropod_advanced", "SBEP Gyro-Pod (Advanced)", "BASIC INSTRUCTIONS\n\n1:   Left Click to create a Gyro-Pod." )]
	[InlineData( "wireless_gyropod", "Wireless Gyropod", "BASIC INSTRUCTIONS\n\n1:  Press Left-Click to create a gyropod." )]
	public void GyropodPanelsHoldTheThreeInstructionLabels( string tool, string name, string start )
	{
		var (_, p) = Build( tool );
		Assert.Equal( name, p.Name );
		Assert.Equal( 10, p.Spacing );
		Assert.Equal( 3, p.Controls.Count );
		Assert.All( p.Controls, c => Assert.Equal( "Label", c.Type ) );
		Assert.StartsWith( start, (string)p.Controls[0].Data["Text"]! );
		Assert.Equal( "Basic Instructions3", p.Controls[2].Data["Description"] );
		Assert.Contains( "Credit goes to", (string)p.Controls[2].Data["Text"]! );
	}

	[Fact]
	public void LiftDesignerPanelHasTheThreeListsTheCheckBoxAndTheResetButton()
	{
		var (env, p) = Build( "sbep_lift_designer" );
		Assert.Equal( "SBEP Lift System Designer", p.Name );
		Assert.Equal( 10, p.Spacing );
		var lists = p.Items.OfType<DListView>().ToList();
		Assert.Equal( new[] { 5, 3, 2 }, lists.Select( l => l.Lines.Count ) );
		Assert.All( lists, l => Assert.True( l.Lines[1].IsLineSelected() ) );
		Assert.Equal( "1", GmodWorld.Current.ClientConVarDefaults["sbep_lift_designer_size"] );
		lists[0].CallOnClickLine( lists[0].Lines[4] );
		Assert.Equal( "3", GmodWorld.Current.ClientConVarDefaults["sbep_lift_designer_skin"] );
		lists[1].CallOnClickLine( lists[1].Lines[3] );
		Assert.Equal( "3", GmodWorld.Current.ClientConVarDefaults["sbep_lift_designer_doors"] );
		var box = Assert.Single( p.Items, c => c.Class == "DCheckBoxLabel" );
		Assert.Equal( "sbep_lift_designer_enableuse", box.Button!.ConVarName );
		var reset = Assert.Single( p.Items, c => c.Class == "DButton" );
		reset.DoClick!( reset );
		Assert.Equal( "0", GmodWorld.Current.ClientConVarDefaults["sbep_lift_designer_editing"] );
	}
}
