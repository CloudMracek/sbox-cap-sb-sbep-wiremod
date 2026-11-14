using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Space.Caf;

/// <summary>lua/vgui/caf_gui_button.lua: vgui.Register("CAFButton", PANEL, "Panel").</summary>
public sealed class CAFButton : Panel
{
	public Panel SpawnButton = null!;
	public string? toolname, name, num;

	/*---------------------------------------------------------
	   Name: Init
	---------------------------------------------------------*/
	public override void Init()
	{
		SpawnButton = vgui.Create( "Button", this );
	}

	/*---------------------------------------------------------
	   Name: ApplySchemeSettings
	---------------------------------------------------------*/
	public override void ApplySchemeSettings()
	{
	}

	/*---------------------------------------------------------
	   Name: Setup
	---------------------------------------------------------*/
	public void Setup( object? in_table )
	{
	}

	/*---------------------------------------------------------
	   Name: PerformLayout
	---------------------------------------------------------*/
	public override void PerformLayout()
	{
		var Border = 3;

		SpawnButton.SizeToContents();
		SpawnButton.SetSize( GetWide() - Border * 2, SpawnButton.GetTall() - Border + 6 );
		//self.SpawnButton:SetSize( self:GetWide() - Border * 2, 24 - Border )
		SpawnButton.SetPos( Border, Border );

		SetSize( GetWide(), SpawnButton.GetTall() + Border * 2 );
	}

	/*---------------------------------------------------------
	   Name: SetID
	---------------------------------------------------------*/
	public void SetCommands( string toolname, string name, string model, string type, double num )
	{
		this.toolname = toolname;
		this.name = name;
		this.num = Lua.Num( num );
		SpawnButton.SetText( name );
		SpawnButton.DoClick = _ => LocalPlayer().ConCommand( toolname + "_name " + Lua.Num( num ) + "\n" + toolname + "_model " + model + "\n" + toolname + "_type " + type + "\n" );

		InvalidateLayout();
	}

	/*---------------------------------------------------------
	   Name: Paint
	---------------------------------------------------------*/
	public override void DoPaint( double w, double h )
	{
		if ( LocalPlayer().GetInfo( toolname + "_name" ) == num )
		{
			var bgColor = Color( 50, 50, 255, 250 );
			draw.RoundedBox( 4, 0, 0, GetWide(), GetTall(), bgColor );
		}

		// return false
	}
}
