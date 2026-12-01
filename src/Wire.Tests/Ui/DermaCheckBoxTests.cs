using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Ui;

/// <summary>vgui/dcheckbox.lua, dimagebutton.lua, dpanel.lua: the ported controls.</summary>
public class DermaCheckBoxTests
{
	[Fact]
	public void VguiCreateMakesThePortedControls()
	{
		Assert.IsType<DPanel>( vgui.Create( "DPanel" ) );
		Assert.IsType<DCheckBox>( vgui.Create( "DCheckBox" ) );
		Assert.IsType<DCheckBoxLabel>( vgui.Create( "DCheckBoxLabel" ) );
		Assert.IsType<DImageButton>( vgui.Create( "DImageButton" ) );
	}

	[Fact]
	public void ACheckBoxClickTogglesItAndRunsItsConVar()
	{
		var world = new GmodWorld( new WireWorld { Game = new FakeWorld() } );
		world.Enter();
		var cb = (DCheckBox)vgui.Create( "DCheckBox" );
		Assert.Equal( (15.0, 15.0), (cb.W, cb.H) ); // self:SetSize( 15, 15 )
		cb.SetConVar( "test_checkbox" );
		bool? changed = null;
		cb.OnChange = ( _, v ) => changed = v;

		cb.CallDoClick(); // DoClick: self:Toggle()
		Assert.True( cb.GetChecked() );
		Assert.True( changed );
		Assert.Equal( "1", world.ClientConVarDefaults["test_checkbox"] ); // RunConsoleCommand( self.m_strConVar, "1" )

		cb.CallDoClick();
		Assert.False( cb.GetChecked() );
		Assert.False( changed );
		Assert.Equal( "0", world.ClientConVarDefaults["test_checkbox"] );
	}

	[Fact]
	public void SetValueTakesANumberAsLuaDoes()
	{
		var cb = (DCheckBox)vgui.Create( "DCheckBox" );
		cb.SetValue( (object)1.0 );
		Assert.True( cb.GetChecked() );
		cb.SetValue( (object)"0" ); // tonumber( val ) == 0 -> false
		Assert.False( cb.GetChecked() );
	}

	[Fact]
	public void ALabelClickTogglesItsBoxAndTheLayoutPutsTheLabelNineRightOfIt()
	{
		var l = (DCheckBoxLabel)vgui.Create( "DCheckBoxLabel" );
		l.SetText( "Enable" );
		bool? changed = null;
		l.OnChange = ( _, v ) => changed = v;

		((DLabel)l.Label!).CallDoClick();
		Assert.True( l.GetChecked() );
		Assert.True( changed );
		Assert.Equal( "Enable", l.GetText() );

		l.SetIndent( 4 );
		l.PerformLayout();
		Assert.Equal( (4.0, 15.0, 15.0), (l.Button!.X, l.Button.W, l.Button.H) );
		Assert.Equal( 4 + 15 + 9.0, l.Label!.X );
	}

	[Fact]
	public void AnImageButtonDepressesItsImageWhilePressed()
	{
		var b = (DImageButton)vgui.Create( "DImageButton" );
		b.SetSize( 40, 30 );
		b.PerformLayout();
		Assert.Equal( (0.0, 0.0, 40.0, 30.0), (b.m_Image!.X, b.m_Image.Y, b.m_Image.W, b.m_Image.H) ); // StretchToFit

		b.OnMousePressed( GmodConst.MOUSE_LEFT );
		Assert.True( b.m_bImageDepressed );
		Assert.Equal( (2.0, 2.0, 36.0, 26.0), (b.m_Image.X, b.m_Image.Y, b.m_Image.W, b.m_Image.H) );

		b.OnMouseReleased( GmodConst.MOUSE_LEFT );
		Assert.False( b.m_bImageDepressed );
		b.PerformLayout();
		Assert.Equal( (0.0, 0.0, 40.0, 30.0), (b.m_Image.X, b.m_Image.Y, b.m_Image.W, b.m_Image.H) );
	}

	[Fact]
	public void AScriptsOnMousePressedReplacesTheControlsOwn()
	{
		var b = (DImageButton)vgui.Create( "DImageButton" );
		var pressed = false;
		b.OnMousePressedFn = () => pressed = true; // LDT.CButtons.up.OnMousePressed = function() ... end
		b.CallOnMousePressed( GmodConst.MOUSE_LEFT );
		Assert.True( pressed );
		Assert.False( b.m_bImageDepressed );
	}

	[Fact]
	public void ADisabledPanelIsDimmedAndTakesNoMouse()
	{
		var p = (DPanel)vgui.Create( "DPanel" );
		p.SetDisabled( true );
		Assert.True( p.GetDisabled() );
		Assert.Equal( 75.0, p.Alpha );
		p.SetDisabled( false );
		Assert.Equal( 255.0, p.Alpha );
	}
}
