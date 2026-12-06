using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Stargate;

// ======================================================================================================================================
// lua/stargate/vgui/init.lua
// ======================================================================================================================================
// SKeyboardKey is in Cap/Vgui/SKeyboardKey.cs, DProperty_CapNumber in Cap/Vgui/DPropertyCapNumber.cs; SHelpButton and SHTMLHelp are below.

/*
	Stargate for GarrysMod10
	Copyright (C) 2007  aVoN

	This program is free software: you can redistribute it and/or modify
	it under the terms of the GNU General Public License as published by
	the Free Software Foundation, either version 3 of the License, or
	(at your option) any later version.

	This program is distributed in the hope that it will be useful,
	but WITHOUT ANY WARRANTY; without even the implied warranty of
	MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
	GNU General Public License for more details.

	You should have received a copy of the GNU General Public License
	along with this program.  If not, see <http://www.gnu.org/licenses/>.
*/

/// <summary>The client globals and handlers of lua/stargate/vgui/init.lua.</summary>
public static class StargateVguiInit
{
	// -- Stargate Custom Groups sync with client @AlexALX
	/// <summary>SG_CUSTOM_GROUPS / SG_CUSTOM_TYPES: group -> {name} or {name, true} (the second value is "shared" of a type).</summary>
	public static Dictionary<string, object?[]>? SG_CUSTOM_GROUPS = new();
	public static Dictionary<string, object?[]>? SG_CUSTOM_TYPES = new();

	public static void Load()
	{
		net.Receive( "_SGCUSTOM_GROUPS", len =>
		{
			SG_CUSTOM_GROUPS = AsGroups( net.ReadTable() );
			SG_CUSTOM_TYPES = AsGroups( net.ReadTable() );
		} );
		vgui.Register( "SHelpButton", () => new SHelpButton(), "Panel" );
		Wire.Cap.Vgui.SKeyboardKey.Register(); // vgui.Register("SKeyboardKey",PANEL,"Panel") and hook.Add("Initialize","SKeyboardKey.Initialize",OnInitialize)
		// PANEL.Data of shtmlhelp.lua is built when the file loads (Width=ScrW()-100, Heigth=ScrH()-100)
		SHTMLHelp.Data = new SHTMLHelpData { Width = ScrW() - 100, Heigth = ScrH() - 100 };
		vgui.Register( "SHTMLHelp", () => new SHTMLHelp(), "DFrame" );
	}

	/// <summary>The table net.ReadTable gives, as group -> {values} (a table whose values are Lua arrays, 1 based).</summary>
	static Dictionary<string, object?[]>? AsGroups( object? t ) => t switch
	{
		null => null,
		Dictionary<string, object?[]> d => d,
		System.Collections.IDictionary d => d.Keys.Cast<object>().ToDictionary( k => k.ToString()!, k => d[k] switch
		{
			object?[] a => a,
			System.Collections.IDictionary v => v.Keys.Cast<object>().OrderBy( x => System.Convert.ToDouble( x ) ).Select( x => v[x] ).ToArray(),
			System.Collections.IEnumerable e and not string => e.Cast<object?>().ToArray(),
			var o => new[] { o },
		} ),
		_ => null,
	};
}

//#################
// shelpbutton.lua
// Help Button
//#################

/// <summary>SHelpButton (Panel): a "?" row that opens the help (SHTMLHelp) or the URL.</summary>
public sealed class SHelpButton : Panel
{
	public string? Topic, Help, URL;
	public bool? Steam;
	/// <summary>self.VGUI: HelpImage, HelpLabel.</summary>
	public (Panel HelpImage, Panel HelpLabel) VGUI;
	/// <summary>The file local VGUI of shelpbutton.lua: the help frame that is open.</summary>
	static Panel? OpenHelp;

	public SHelpButton() { Base = "Panel"; }

	//################# Inits @aVoN
	public override void Init()
	{
		SetSize( GetParent()?.GetWide() ?? 0, 25 ); // GAP: a ToolPanel (the DForm of the tool menu) is no vgui Panel; the parent is nil there and the width 0 until AddPanel lays it out
		SetToolTip( "Click here to get additional Information" );
		SetCursor( "hand" );
		Topic = "Help";
		// VGUI Elements
		VGUI = (
			vgui.Create( "DImage", this ),
			vgui.Create( "DLabel", this )
		);
		// Help image
		VGUI.HelpImage.SetPos( 5, 4 );
		VGUI.HelpImage.SetSize( 16, 16 );
		VGUI.HelpImage.SetImage( "gui/info" );

		// Help Label
		VGUI.HelpLabel.SetPos( 25, 3 );
		VGUI.HelpLabel.SetWide( 500 );
		VGUI.HelpLabel.SetText( SGLanguage.GetMessage( "stool_help" ) );
		VGUI.HelpLabel.SetTextColor( new WireColor( 0, 0, 0, 255 ) );
	}

	//################# Open the HELP @aVoN
	public override void OnMousePressed( int mcode )
	{
		if ( Steam == true && URL != null )
		{
			gui.OpenURL( URL ); return;
		}
		if ( OpenHelp != null ) { OpenHelp.Remove(); }
		var help = (SHTMLHelp)vgui.Create( "SHTMLHelp" );
		OpenHelp = help;
		if ( URL != null )
		{
			help.SetURL( URL );
		}
		else
		{
			help.SetHelp( Help );
		}
		help.SetText( Topic );
		help.SetVisible( true );
	}

	//################# Adds the Topic of the HTML Frame @aVoN
	public void SetTopic( string text )
	{
		Topic = text;
	}

	//################# Set's the label's Text @aVoN
	public override void SetText( string text )
	{
		VGUI.HelpLabel.SetText( text );
	}

	//################# Set's the label's Text @aVoN
	public override void SetImage( string? image )
	{
		VGUI.HelpImage.SetImage( image );
	}

	//################# HELP Category @aVoN
	public void SetHelp( string help )
	{
		Help = help;
	}

	//################# Sets the URL - If set, "SetHelp" won't be used! OVERRIDE! @aVoN
	public void SetURL( string url, bool? steam = null )
	{
		URL = url;
		Steam = steam;
	}

	//################# Paint @aVoN
	public override bool PaintPanel( double w, double h )
	{
		draw.RoundedBox( 10, 0, 0, GetWide(), GetTall(), new WireColor( 16, 16, 16, 100 ) );
		return true;
	}
}

//#################
// shtmlhelp.lua
// This HTMl Based Frame will show HTML HELP
//#################

/// <summary>PANEL.Data of SHTMLHelp: shared by every help frame (the last size and position).</summary>
public sealed class SHTMLHelpData
{
	public string URL = "https://github.com/RafaelDeJongh/cap/wiki/"; // Base URL
	public double? Width, Heigth;
	public bool HasBeenOpened;
	public double? X, Y;
}

/// <summary>SHTMLHelp (DFrame): the frame with the HTML help.</summary>
public sealed class SHTMLHelp : DFrame
{
	public static SHTMLHelpData Data = new();
	public Panel? Logo;
	/// <summary>self.VGUI: HTML, TitleLabel.</summary>
	public (Panel HTML, Panel TitleLabel) VGUI;
	public double? AlphaTime;
	public bool? FadeOut;
	public Func<Panel, bool, object?> _SetVisible = ( p, b ) => { p.RawSetVisible( b ); return null; };
	public Action<Panel> _Think = p => p.OnThink();
	public Action<Panel, double, double> _PerformLayout = ( p, w, h ) => p.PerformLayout();

	public SHTMLHelp() { Base = "DFrame"; }

	//################# Inits @aVoN
	public override void Init()
	{
		base.Init();
		SetMinimumSize( 100, 40 );
		Logo = vgui.Create( "DImage", this );
		Logo.SetPos( 8, 10 );
		Logo.SetImage( "gui/cap_logo" );
		Logo.SetSize( 16, 16 );
		SetSize( Data.Width ?? 0, Data.Heigth ?? 0 );
		SetKeyBoardInputEnabled( true );
		SetMouseInputEnabled( true );
		if ( !Data.HasBeenOpened )
		{
			Center();
			Data.HasBeenOpened = true;
		}
		else
		{
			SetPos( Data.X ?? 0, Data.Y ?? 0 );
		}
		VGUI = (
			vgui.Create( "DHTML", this ),
			vgui.Create( "DLabel", this )
		);
		VGUI.TitleLabel.SetPos( 30, 7 );
		VGUI.TitleLabel.SetText( "Help" );
		VGUI.TitleLabel.SetWide( 300 );
		VGUI.HTML.SetPos( 10, 30 );
		RegisterHooks();
	}

	//################# Set the required URL @aVoN
	public void SetURL( string url )
	{
		VGUI.HTML.OpenURL( url );
	}

	//################# Set the required HTML @AlexALX
	public new void SetHTML( string html )
	{
		VGUI.HTML.SetHTML( html );
	}

	//################# Topic! @aVoN
	public override void SetText( string? text )
	{
		VGUI.TitleLabel.SetText( ( text ?? "" ).Replace( "#", "" ) );
	}

	//################# HELP Category @aVoN
	public void SetHelp( string? help )
	{
		SetURL( Data.URL + help ); // .. on nil errors in Lua; SHelpButton only calls it with self.Help set
	}

	//################# Paint @aVoN
	public override bool PaintPanel( double w, double h )
	{
		// Fade in!
		var alpha = Math.Clamp( CurTime() - ( AlphaTime ?? 0 ), 0, 0.20 ) * 5;
		if ( FadeOut == true )
		{
			alpha = 1 - alpha;
			if ( alpha == 0 )
			{
				// --self:_SetVisible(false);
				// --self.FadeOut = nil;
				Remove();
			}
		}
		draw.RoundedBox( 10, 0, 0, w, h, new WireColor( 16, 16, 16, 160 * alpha ) );
		var hw = VGUI.HTML.GetWide(); var hh = VGUI.HTML.GetTall();
		draw.RoundedBox( 10, 10, 30, hw, hh, new WireColor( 255, 255, 255, 255 * alpha ) );
		SetAlpha( alpha * 255 );
		return true;
	}

	//################# Register Hooks @aVoN, AlexALX
	public void RegisterHooks()
	{
		// This is necessary: Everytime we set this window visible, we will update the address panel and any other necessary object
		_SetVisible = SetVisibleFn ?? _SetVisible;
		SetVisibleFn = ( self, b ) =>
		{
			var s = (SHTMLHelp)self;
			if ( b )
			{
				var ret = s.OnOpen();
				if ( ret != null ) return ret;
			}
			else
			{
				var ret = s.OnClose();
				if ( ret != null ) return ret;
			}
			return s._SetVisible( s, b );
		};
		if ( Think != null ) _Think = Think;
		Think = self =>
		{
			var (x, y) = GetPos();
			(Data.X, Data.Y) = (x, y);
			_Think( self );
		};
		if ( PerformLayoutFn != null ) _PerformLayout = PerformLayoutFn;
		PerformLayoutFn = ( self, pw, ph ) =>
		{
			var w = GetWide(); var h = GetTall();
			VGUI.HTML.SetSize( w - 20, h - 40 );
			(Data.Width, Data.Heigth) = (w, h);
			_PerformLayout( self, pw, ph );
		};
		// for new gmod
		MakePopup();
		SetSizable( true );
		SetDeleteOnClose( false );
		SetTitle( "" );
		Logo = vgui.Create( "DImage", this );
		Logo.SetPos( 8, 10 );
		Logo.SetImage( "gui/cap_logo" );
		Logo.SetSize( 16, 16 );
	}

	//################# Open Hook @aVoN
	public override object? OnOpen()
	{
		SetKeyBoardInputEnabled( true );
		SetMouseInputEnabled( true );
		AlphaTime = CurTime(); // For the FadeIn/Out
		FadeOut = null;
		SetAlpha( 1 ); // We will fade in!
		if ( Data.Width != null && Data.Heigth != null )
		{
			SetSize( Data.Width.Value, Data.Heigth.Value );
		}
		if ( Data.X != null && Data.Y != null )
		{
			SetPos( Data.X.Value, Data.Y.Value );
		}
		return null;
	}

	//################# Close Hook @aVoN
	public override object? OnClose()
	{
		SetKeyBoardInputEnabled( false );
		SetMouseInputEnabled( false );
		AlphaTime = CurTime(); // For the FadeIn/Out
		FadeOut = true;
		return false; // Override default fadeout
	}
}
