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

	[Fact]
	public void DoorPanelHasTheTwoCheckBoxesAndOneCategoryPerGroup()
	{
		var (_, p) = Build( "sbep_door" );
		Assert.Equal( "SBEP Door", p.Name );
		Assert.Equal( 10, p.Spacing );
		var boxes = p.Children.Where( c => c.Class == "DCheckBoxLabel" ).ToList();
		Assert.Equal( new[] { "Create Wire Inputs:", "Enable Use Key:" }, boxes.Select( b => b.Text ) );
		Assert.Equal( "sbep_door_wire", boxes[0].ConVarName );
		Assert.True( boxes[0].Checked );
		Assert.True( boxes[1].Checked );
		var cats = p.Children.Where( c => c.Class == "DCollapsibleCategory" ).ToList();
		Assert.NotEmpty( cats );
		var icons = p.Children.Where( c => c.Class == "SpawnIcon" ).ToList();
		Assert.NotEmpty( icons );
		Assert.All( icons, i => Assert.Equal( i.IconModel, i.ToolTip ) );
		Assert.All( cats, c => Assert.Equal( GmodConst.TOP, c.DockMode ) );
	}

	[Fact]
	public void ClampPanelHasTheUseCheckBox()
	{
		var (_, p) = Build( "sbep_docking_clamp" );
		Assert.Equal( "SBEP Docking Clamp", p.Name );
		var box = Assert.Single( p.Children, c => c.Class == "DCheckBoxLabel" );
		Assert.Equal( "sbep_docking_clamp_allowuse", box.ConVarName );
		Assert.NotEmpty( p.Children.Where( c => c.Class == "SpawnIcon" ) );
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
		Assert.Equal( 5, skins.Lines.Count );
		Assert.Equal( 2, glass.Lines.Count );
		skins.OnClickLine!( skins, skins.Lines[2], false );
		Assert.True( skins.Lines[2].Selected );
		Assert.Equal( 4, model.Entity!.Skin );
		Assert.Equal( "2", GmodWorld.Current.ClientConVarDefaults["sbep_smb_skin_selector_skin"] );
		glass.OnClickLine!( glass, glass.Lines[1], false );
		Assert.Equal( "1", GmodWorld.Current.ClientConVarDefaults["sbep_smb_skin_selector_glass"] );
	}

	[Fact]
	public void PartSpawnerPanelHasSkinComboAndThreeCheckBoxes()
	{
		var (_, p) = Build( "sbep_part_spawner" );
		Assert.Equal( "SBEP Part Spawner", p.Name );
		var combo = Assert.Single( p.Children, c => c.Class == "DComboBox" );
		Assert.Equal( new[] { "Advanced", "SlyBridge", "MedBridge2", "Jaanus", "Scrappers" }, combo.Choices );
		Assert.Equal( "Advanced", combo.Text );
		combo.OnSelect!( combo, 3, "MedBridge2" );
		Assert.Equal( "3", GmodWorld.Current.ClientConVarDefaults["sbep_part_spawner_skin"] );
		Assert.Equal( new[] { "Glass:", "Habitable Module:", "Weld:" }, p.Children.Where( c => c.Class == "DCheckBoxLabel" ).Select( c => c.Text ) );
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
}
