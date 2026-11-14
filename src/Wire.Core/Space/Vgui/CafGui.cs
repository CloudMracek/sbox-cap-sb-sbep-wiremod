using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Space.Caf;

/// <summary>lua/vgui/caf_gui.lua: vgui.Register("CAFControl", PANEL, "Panel").</summary>
public sealed class CAFControl : Panel
{
	public Panel List = null!;
	public List<object?> EntList = new();
	public string? ToolName, ListName;

	/*---------------------------------------------------------
	   Name: 
	---------------------------------------------------------*/
	public override void Init()
	{
		List = vgui.Create( "DPanelList", this );
		List.SetSpacing( 1 );
		List.EnableVerticalScrollbar( true );

		EntList = new();

		ApplySchemeSettings();
	}

	/*---------------------------------------------------------
	   Name: PerformLayout
	---------------------------------------------------------*/
	public override void ApplySchemeSettings()
	{
	}

	/*---------------------------------------------------------
	   Name: PerformLayout
	---------------------------------------------------------*/
	public override void PerformLayout()
	{
		var Border = 10;
		var Tall = 402;
		var iTop = Tall - Border;

		List.SetPos( Border, Border );
		List.SetSize( GetWide() - Border * 2, iTop - Border * 2 );
		List.InvalidateLayout( true );

		SetSize( GetWide(), Tall );
	}

	/*---------------------------------------------------------
	   Name: Paint
	---------------------------------------------------------*/
	public override void DoPaint( double w, double h )
	{
		var bgColor = Color( 130, 130, 130, 255 );
		draw.RoundedBox( 4, 0, 0, GetWide(), GetTall(), bgColor );

		// return true
	}

	/*---------------------------------------------------------
	   Name: Clear
	---------------------------------------------------------*/
	public new void Clear()
	{
		foreach ( var panel in List.Items.ToArray() )
		{
			panel.Remove();
		}

		List.Items.Clear();
	}

	/*---------------------------------------------------------
	   Name: SortByName
	---------------------------------------------------------*/
	public void SortByName()
	{
		// table.sort(self.List.Items, function(a, b) ... end): the comparator is "a before b"
		bool lt( Panel a, Panel b )
		{
			var an = (a as CAFButton)?.name;
			var bn = (b as CAFButton)?.name;
			if ( bn == null ) return false;
			if ( an == null ) return true;
			return string.CompareOrdinal( bn, an ) > 0;
		}
		var items = List.Items;
		for ( var i = 1; i < items.Count; i++ ) // insertion sort: stable, the Lua sort is not but the keys are the button names
		{
			var x = items[i];
			var j = i - 1;
			while ( j >= 0 && lt( x, items[j] ) ) { items[j + 1] = items[j]; j--; }
			items[j + 1] = x;
		}
	}

	/*---------------------------------------------------------
	   Name: Populate
	---------------------------------------------------------*/
	public void Populate()
	{
		Clear();

		double n = 0;
		foreach ( var (k, v_) in list.Get( ListName! ) )
		{
			var v = (Dictionary<string, object?>)v_!;
			var Button = (CAFButton)vgui.Create( "CAFButton", this );
			n = n + 1;
			Button.SetCommands( ToolName!, (string)v["name"]!, (string)v["model"]!, (string)v["type"]!, n );
			List.AddItem( Button );
		}

		SortByName();
	}

	/*---------------------------------------------------------
	   Name: SetList
	---------------------------------------------------------*/
	public void SetList( string ToolName, string ListName )
	{
		this.ToolName = ToolName;
		this.ListName = ListName;

		Populate();
	}
}
