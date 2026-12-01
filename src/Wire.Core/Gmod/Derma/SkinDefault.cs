using System;
using System.Collections.Generic;
using static Wire.Gmod.Gmod;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/skins/default.lua (GMod): the Default Derma Skin. The textures are pieces of gwenskin/GModDefault.png (GWEN), the
// colours are pixels of it (GWEN.TextureColor). derma.DefineSkin("Default", ...) at the end makes it the default skin.
// ======================================================================================================================================

/// <summary>The skin table (SKIN = {} ... derma.DefineSkin). One instance per derma.DefineSkin; its Paint* functions are what derma.SkinHook calls.</summary>
public sealed class SkinDefault
{
	public string PrintName = "Default Derma Skin";
	public string Author = "Garry Newman";
	public int DermaVersion = 1;
	public MaterialRef GwenTexture;

	public WireColor bg_color = new( 101, 100, 105, 255 );
	public WireColor bg_color_sleep = new( 70, 70, 70, 255 );
	public WireColor bg_color_dark = new( 55, 57, 61, 255 );
	public WireColor bg_color_bright = new( 220, 220, 220, 255 );
	public WireColor frame_border = new( 50, 50, 50, 255 );

	public string fontFrame = "DermaDefault";

	public WireColor control_color = new( 120, 120, 120, 255 );
	public WireColor control_color_highlight = new( 150, 150, 150, 255 );
	public WireColor control_color_active = new( 110, 150, 250, 255 );
	public WireColor control_color_bright = new( 255, 200, 100, 255 );
	public WireColor control_color_dark = new( 100, 100, 100, 255 );

	public WireColor bg_alt1 = new( 50, 50, 50, 255 );
	public WireColor bg_alt2 = new( 55, 55, 55, 255 );

	public WireColor listview_hover = new( 70, 70, 70, 255 );
	public WireColor listview_selected = new( 100, 170, 220, 255 );

	public WireColor text_bright = new( 255, 255, 255, 255 );
	public WireColor text_normal = new( 180, 180, 180, 255 );
	public WireColor text_dark = new( 20, 20, 20, 255 );
	public WireColor text_highlight = new( 255, 20, 20, 255 );

	public MaterialRef texGradientUp = Material( "gui/gradient_up" );
	public MaterialRef texGradientDown = Material( "gui/gradient_down" );

	public WireColor combobox_selected;

	public WireColor panel_transback = new( 255, 255, 255, 50 );
	public WireColor tooltip = new( 255, 245, 175, 255 );

	public WireColor colPropertySheet = new( 170, 170, 170, 255 );
	public WireColor colTab;
	public WireColor colTabInactive = new( 140, 140, 140, 255 );
	public WireColor colTabShadow = new( 0, 0, 0, 170 );
	public WireColor colTabText = new( 255, 255, 255, 255 );
	public WireColor colTabTextInactive = new( 0, 0, 0, 200 );
	public string fontTab = "DermaDefault";

	public WireColor colCollapsibleCategory = new( 255, 255, 255, 20 );

	public WireColor colCategoryText = new( 255, 255, 255, 255 );
	public WireColor colCategoryTextInactive = new( 200, 200, 200, 255 );
	public string fontCategoryHeader = "TabLarge";

	public WireColor colNumberWangBG = new( 255, 240, 150, 255 );
	public WireColor colTextEntryBG = new( 240, 240, 240, 255 );
	public WireColor colTextEntryBorder = new( 20, 20, 20, 255 );
	public WireColor colTextEntryText = new( 20, 20, 20, 255 );
	public WireColor colTextEntryTextHighlight = new( 20, 200, 250, 255 );
	public WireColor colTextEntryTextCursor = new( 0, 0, 100, 255 );
	public WireColor colTextEntryTextPlaceholder = new( 128, 128, 128, 255 );

	public WireColor colNumSliderNotch = new( 0, 0, 0, 100 );

	public WireColor colMenuBG = new( 255, 255, 255, 200 );
	public WireColor colMenuBorder = new( 0, 0, 0, 200 );

	public WireColor colButtonText = new( 255, 255, 255, 255 );
	public WireColor colButtonTextDisabled = new( 255, 255, 255, 55 );
	public WireColor colButtonBorder = new( 20, 20, 20, 255 );
	public WireColor colButtonBorderHighlight = new( 255, 255, 255, 50 );
	public WireColor colButtonBorderShadow = new( 0, 0, 0, 100 );

	/// <summary>derma.DefineSkin: Name, Description, Base.</summary>
	public string Name = "", Description = "", Base = "";

	/// <summary>SKIN.tex</summary>
	public readonly SkinTex tex = new();
	public sealed class SkinTex
	{
		public GwenTexture Selection = null!;
		public readonly Tex_Panels Panels = new();
		public sealed class Tex_Panels
		{
			public GwenTexture Normal = null!;
			public GwenTexture Bright = null!;
			public GwenTexture Dark = null!;
			public GwenTexture Highlight = null!;
		}
		public GwenTexture Button = null!;
		public GwenTexture Button_Hovered = null!;
		public GwenTexture Button_Dead = null!;
		public GwenTexture Button_Down = null!;
		public GwenTexture Shadow = null!;
		public GwenTexture Tree = null!;
		public GwenTexture Checkbox_Checked = null!;
		public GwenTexture Checkbox = null!;
		public GwenTexture CheckboxD_Checked = null!;
		public GwenTexture CheckboxD = null!;
		public GwenTexture RadioButton_Checked = null!;
		public GwenTexture RadioButton = null!;
		public GwenTexture RadioButtonD_Checked = null!;
		public GwenTexture RadioButtonD = null!;
		public GwenTexture TreePlus = null!;
		public GwenTexture TreeMinus = null!;
		public GwenTexture TextBox = null!;
		public GwenTexture TextBox_Focus = null!;
		public GwenTexture TextBox_Disabled = null!;
		public GwenTexture MenuBG_Column = null!;
		public GwenTexture MenuBG = null!;
		public GwenTexture MenuBG_Hover = null!;
		public GwenTexture MenuBG_Spacer = null!;
		public GwenTexture Menu_Strip = null!;
		public GwenTexture Menu_Check = null!;
		public GwenTexture Tab_Control = null!;
		public GwenTexture TabB_Active = null!;
		public GwenTexture TabB_Inactive = null!;
		public GwenTexture TabT_Active = null!;
		public GwenTexture TabT_Inactive = null!;
		public GwenTexture TabL_Active = null!;
		public GwenTexture TabL_Inactive = null!;
		public GwenTexture TabR_Active = null!;
		public GwenTexture TabR_Inactive = null!;
		public GwenTexture Tab_Bar = null!;
		public readonly Tex_Window Window = new();
		public sealed class Tex_Window
		{
			public GwenTexture Normal = null!;
			public GwenTexture Inactive = null!;
			public GwenTexture Close = null!;
			public GwenTexture Close_Hover = null!;
			public GwenTexture Close_Down = null!;
			public GwenTexture Maxi = null!;
			public GwenTexture Maxi_Hover = null!;
			public GwenTexture Maxi_Down = null!;
			public GwenTexture Restore = null!;
			public GwenTexture Restore_Hover = null!;
			public GwenTexture Restore_Down = null!;
			public GwenTexture Mini = null!;
			public GwenTexture Mini_Hover = null!;
			public GwenTexture Mini_Down = null!;
		}
		public readonly Tex_Scroller Scroller = new();
		public sealed class Tex_Scroller
		{
			public GwenTexture TrackV = null!;
			public GwenTexture ButtonV_Normal = null!;
			public GwenTexture ButtonV_Hover = null!;
			public GwenTexture ButtonV_Down = null!;
			public GwenTexture ButtonV_Disabled = null!;
			public GwenTexture TrackH = null!;
			public GwenTexture ButtonH_Normal = null!;
			public GwenTexture ButtonH_Hover = null!;
			public GwenTexture ButtonH_Down = null!;
			public GwenTexture ButtonH_Disabled = null!;
			public GwenTexture LeftButton_Normal = null!;
			public GwenTexture LeftButton_Hover = null!;
			public GwenTexture LeftButton_Down = null!;
			public GwenTexture LeftButton_Disabled = null!;
			public GwenTexture UpButton_Normal = null!;
			public GwenTexture UpButton_Hover = null!;
			public GwenTexture UpButton_Down = null!;
			public GwenTexture UpButton_Disabled = null!;
			public GwenTexture RightButton_Normal = null!;
			public GwenTexture RightButton_Hover = null!;
			public GwenTexture RightButton_Down = null!;
			public GwenTexture RightButton_Disabled = null!;
			public GwenTexture DownButton_Normal = null!;
			public GwenTexture DownButton_Hover = null!;
			public GwenTexture DownButton_Down = null!;
			public GwenTexture DownButton_Disabled = null!;
			/// <summary>Up/Down/Left/RightButton_Dead: SKIN:PaintButtonDown etc. call them but the skin never sets them (nil: the Lua call errors).</summary>
			public GwenTexture? UpButton_Dead, DownButton_Dead, LeftButton_Dead, RightButton_Dead;
		}
		public readonly Tex_Menu Menu = new();
		public sealed class Tex_Menu
		{
			public GwenTexture RightArrow = null!;
		}
		public readonly Tex_Input Input = new();
		public sealed class Tex_Input
		{
			public readonly Tex_Input_ComboBox ComboBox = new();
			public sealed class Tex_Input_ComboBox
			{
				public GwenTexture Normal = null!;
				public GwenTexture Hover = null!;
				public GwenTexture Down = null!;
				public GwenTexture Disabled = null!;
				public readonly Tex_Input_ComboBox_Button Button = new();
				public sealed class Tex_Input_ComboBox_Button
				{
					public GwenTexture Normal = null!;
					public GwenTexture Hover = null!;
					public GwenTexture Down = null!;
					public GwenTexture Disabled = null!;
				}
			}
			public readonly Tex_Input_UpDown UpDown = new();
			public sealed class Tex_Input_UpDown
			{
				public readonly Tex_Input_UpDown_Up Up = new();
				public sealed class Tex_Input_UpDown_Up
				{
					public GwenTexture Normal = null!;
					public GwenTexture Hover = null!;
					public GwenTexture Down = null!;
					public GwenTexture Disabled = null!;
				}
				public readonly Tex_Input_UpDown_Down Down = new();
				public sealed class Tex_Input_UpDown_Down
				{
					public GwenTexture Normal = null!;
					public GwenTexture Hover = null!;
					public GwenTexture Down = null!;
					public GwenTexture Disabled = null!;
				}
			}
			public readonly Tex_Input_Slider Slider = new();
			public sealed class Tex_Input_Slider
			{
				public readonly Tex_Input_Slider_H H = new();
				public sealed class Tex_Input_Slider_H
				{
					public GwenTexture Normal = null!;
					public GwenTexture Hover = null!;
					public GwenTexture Down = null!;
					public GwenTexture Disabled = null!;
				}
				public readonly Tex_Input_Slider_V V = new();
				public sealed class Tex_Input_Slider_V
				{
					public GwenTexture Normal = null!;
					public GwenTexture Hover = null!;
					public GwenTexture Down = null!;
					public GwenTexture Disabled = null!;
				}
			}
			public readonly Tex_Input_ListBox ListBox = new();
			public sealed class Tex_Input_ListBox
			{
				public GwenTexture Background = null!;
				public GwenTexture Hovered = null!;
				public GwenTexture EvenLine = null!;
				public GwenTexture OddLine = null!;
				public GwenTexture EvenLineSelected = null!;
				public GwenTexture OddLineSelected = null!;
			}
		}
		public readonly Tex_ProgressBar ProgressBar = new();
		public sealed class Tex_ProgressBar
		{
			public GwenTexture Back = null!;
			public GwenTexture Front = null!;
		}
		public readonly Tex_CategoryList CategoryList = new();
		public sealed class Tex_CategoryList
		{
			public GwenTexture Outer = null!;
			public GwenTexture InnerH = null!;
			public GwenTexture Inner = null!;
			public GwenTexture Header = null!;
		}
		public GwenTexture Tooltip = null!;
	}
	/// <summary>SKIN.Colours</summary>
	public readonly SkinColours Colours = new();
	public sealed class SkinColours
	{
		public readonly Colours_Window Window = new();
		public sealed class Colours_Window
		{
			public WireColor TitleActive;
			public WireColor TitleInactive;
		}
		public readonly Colours_Button Button = new();
		public sealed class Colours_Button
		{
			public WireColor Normal;
			public WireColor Hover;
			public WireColor Down;
			public WireColor Disabled;
		}
		public readonly Colours_Tab Tab = new();
		public sealed class Colours_Tab
		{
			public readonly Colours_Tab_Active Active = new();
			public sealed class Colours_Tab_Active
			{
				public WireColor Normal;
				public WireColor Hover;
				public WireColor Down;
				public WireColor Disabled;
			}
			public readonly Colours_Tab_Inactive Inactive = new();
			public sealed class Colours_Tab_Inactive
			{
				public WireColor Normal;
				public WireColor Hover;
				public WireColor Down;
				public WireColor Disabled;
			}
		}
		public readonly Colours_Label Label = new();
		public sealed class Colours_Label
		{
			public WireColor Default;
			public WireColor Bright;
			public WireColor Dark;
			public WireColor Highlight;
		}
		public readonly Colours_Tree Tree = new();
		public sealed class Colours_Tree
		{
			public WireColor Lines;
			public WireColor Normal;
			public WireColor Hover;
			public WireColor Selected;
		}
		public readonly Colours_Properties Properties = new();
		public sealed class Colours_Properties
		{
			public WireColor Line_Normal;
			public WireColor Line_Selected;
			public WireColor Line_Hover;
			public WireColor Title;
			public WireColor Column_Normal;
			public WireColor Column_Selected;
			public WireColor Column_Hover;
			public WireColor Column_Disabled;
			public WireColor Border;
			public WireColor Label_Normal;
			public WireColor Label_Selected;
			public WireColor Label_Hover;
			public WireColor Label_Disabled;
		}
		public readonly Colours_Category Category = new();
		public sealed class Colours_Category
		{
			public WireColor Header;
			public WireColor Header_Closed;
			public readonly Colours_Category_Line Line = new();
			public sealed class Colours_Category_Line
			{
				public WireColor Text;
				public WireColor Text_Hover;
				public WireColor Text_Selected;
				public WireColor Text_Disabled;
				public WireColor Button;
				public WireColor Button_Hover;
				public WireColor Button_Selected;
				public WireColor Button_Disabled;
			}
			public readonly Colours_Category_LineAlt LineAlt = new();
			public sealed class Colours_Category_LineAlt
			{
				public WireColor Text;
				public WireColor Text_Hover;
				public WireColor Text_Selected;
				public WireColor Text_Disabled;
				public WireColor Button;
				public WireColor Button_Hover;
				public WireColor Button_Selected;
				public WireColor Button_Disabled;
			}
		}
		public WireColor TooltipText;
	}

	public SkinDefault()
	{
		// SKIN.GwenTexture = Material( "gwenskin/GModDefault.png" ): the GWEN.Create* calls below read the SKIN global
		GwenTexture = Material( "gwenskin/GModDefault.png" );
		SKIN.GwenTexture = GwenTexture;
		combobox_selected = listview_selected;
		colTab = colPropertySheet;

		tex.Selection = GWEN.CreateTextureBorder( 384, 32, 31, 31, 4, 4, 4, 4 );
		// SKIN.tex.Panels = {}
		tex.Panels.Normal = GWEN.CreateTextureBorder( 256,	0, 63, 63, 16, 16, 16, 16 );
		tex.Panels.Bright = GWEN.CreateTextureBorder( 256+64, 0, 63, 63, 16, 16, 16, 16 );
		tex.Panels.Dark = GWEN.CreateTextureBorder( 256,	64, 63, 63, 16, 16, 16, 16 );
		tex.Panels.Highlight = GWEN.CreateTextureBorder( 256+64, 64, 63, 63, 16, 16, 16, 16 );
		tex.Button = GWEN.CreateTextureBorder( 480, 0, 31, 31, 8, 8, 8, 8 );
		tex.Button_Hovered = GWEN.CreateTextureBorder( 480, 32, 31, 31, 8, 8, 8, 8 );
		tex.Button_Dead = GWEN.CreateTextureBorder( 480, 64, 31, 31, 8, 8, 8, 8 );
		tex.Button_Down = GWEN.CreateTextureBorder( 480, 96, 31, 31, 8, 8, 8, 8 );
		tex.Shadow = GWEN.CreateTextureBorder( 448, 0, 31, 31, 8, 8, 8, 8 );
		tex.Tree = GWEN.CreateTextureBorder( 256, 128, 127, 127, 16, 16, 16, 16 );
		tex.Checkbox_Checked = GWEN.CreateTextureNormal( 448, 32, 15, 15 );
		tex.Checkbox = GWEN.CreateTextureNormal( 464, 32, 15, 15 );
		tex.CheckboxD_Checked = GWEN.CreateTextureNormal( 448, 48, 15, 15 );
		tex.CheckboxD = GWEN.CreateTextureNormal( 464, 48, 15, 15 );
		tex.RadioButton_Checked = GWEN.CreateTextureNormal( 448, 64, 15, 15 );
		tex.RadioButton = GWEN.CreateTextureNormal( 464, 64, 15, 15 );
		tex.RadioButtonD_Checked = GWEN.CreateTextureNormal( 448, 80, 15, 15 );
		tex.RadioButtonD = GWEN.CreateTextureNormal( 464, 80, 15, 15 );
		tex.TreePlus = GWEN.CreateTextureNormal( 448, 96, 15, 15 );
		tex.TreeMinus = GWEN.CreateTextureNormal( 464, 96, 15, 15 );
		tex.TextBox = GWEN.CreateTextureBorder( 0, 150, 127, 21, 4, 4, 4, 4 );
		tex.TextBox_Focus = GWEN.CreateTextureBorder( 0, 172, 127, 21, 4, 4, 4, 4 );
		tex.TextBox_Disabled = GWEN.CreateTextureBorder( 0, 194, 127, 21, 4, 4, 4, 4 );
		tex.MenuBG_Column = GWEN.CreateTextureBorder( 128, 128, 127, 63, 24, 8, 8, 8 );
		tex.MenuBG = GWEN.CreateTextureBorder( 128, 192, 127, 63, 8, 8, 8, 8 );
		tex.MenuBG_Hover = GWEN.CreateTextureBorder( 128, 256, 127, 31, 8, 8, 8, 8 );
		tex.MenuBG_Spacer = GWEN.CreateTextureNormal( 128, 288, 127, 3 );
		tex.Menu_Strip = GWEN.CreateTextureBorder( 0, 128, 127, 21, 8, 8, 8, 8 );
		tex.Menu_Check = GWEN.CreateTextureNormal( 448, 112, 15, 15 );
		tex.Tab_Control = GWEN.CreateTextureBorder( 0, 256, 127, 127, 8, 8, 8, 8 );
		tex.TabB_Active = GWEN.CreateTextureBorder( 0,		416, 63, 31, 8, 8, 8, 8 );
		tex.TabB_Inactive = GWEN.CreateTextureBorder( 128,	416, 63, 31, 8, 8, 8, 8 );
		tex.TabT_Active = GWEN.CreateTextureBorder( 0,		384, 63, 31, 8, 8, 8, 8 );
		tex.TabT_Inactive = GWEN.CreateTextureBorder( 128,	384, 63, 31, 8, 8, 8, 8 );
		tex.TabL_Active = GWEN.CreateTextureBorder( 64,		384, 31, 63, 8, 8, 8, 8 );
		tex.TabL_Inactive = GWEN.CreateTextureBorder( 64+128, 384, 31, 63, 8, 8, 8, 8 );
		tex.TabR_Active = GWEN.CreateTextureBorder( 96,		384, 31, 63, 8, 8, 8, 8 );
		tex.TabR_Inactive = GWEN.CreateTextureBorder( 96+128, 384, 31, 63, 8, 8, 8, 8 );
		tex.Tab_Bar = GWEN.CreateTextureBorder( 128, 352, 127, 31, 4, 4, 4, 4 );
		// SKIN.tex.Window = {}
		tex.Window.Normal = GWEN.CreateTextureBorder( 0, 0, 127, 127, 8, 24, 8, 8 );
		tex.Window.Inactive = GWEN.CreateTextureBorder( 128, 0, 127, 127, 8, 24, 8, 8 );
		tex.Window.Close = GWEN.CreateTextureNormal( 32, 448, 31, 24 );
		tex.Window.Close_Hover = GWEN.CreateTextureNormal( 64, 448, 31, 24 );
		tex.Window.Close_Down = GWEN.CreateTextureNormal( 96, 448, 31, 24 );
		tex.Window.Maxi = GWEN.CreateTextureNormal( 32 + 96 * 2, 448, 31, 24 );
		tex.Window.Maxi_Hover = GWEN.CreateTextureNormal( 64 + 96 * 2, 448, 31, 24 );
		tex.Window.Maxi_Down = GWEN.CreateTextureNormal( 96 + 96 * 2, 448, 31, 24 );
		tex.Window.Restore = GWEN.CreateTextureNormal( 32 + 96 * 2, 448 + 32, 31, 24 );
		tex.Window.Restore_Hover = GWEN.CreateTextureNormal( 64 + 96 * 2, 448 + 32, 31, 24 );
		tex.Window.Restore_Down = GWEN.CreateTextureNormal( 96 + 96 * 2, 448 + 32, 31, 24 );
		tex.Window.Mini = GWEN.CreateTextureNormal( 32 + 96, 448, 31, 24 );
		tex.Window.Mini_Hover = GWEN.CreateTextureNormal( 64 + 96, 448, 31, 24 );
		tex.Window.Mini_Down = GWEN.CreateTextureNormal( 96 + 96, 448, 31, 24 );
		// SKIN.tex.Scroller = {}
		tex.Scroller.TrackV = GWEN.CreateTextureBorder( 384,		208, 15, 127, 4, 4, 4, 4 );
		tex.Scroller.ButtonV_Normal = GWEN.CreateTextureBorder( 384 + 16,	208, 15, 127, 4, 4, 4, 4 );
		tex.Scroller.ButtonV_Hover = GWEN.CreateTextureBorder( 384 + 32,	208, 15, 127, 4, 4, 4, 4 );
		tex.Scroller.ButtonV_Down = GWEN.CreateTextureBorder( 384 + 48,	208, 15, 127, 4, 4, 4, 4 );
		tex.Scroller.ButtonV_Disabled = GWEN.CreateTextureBorder( 384 + 64,	208, 15, 127, 4, 4, 4, 4 );
		tex.Scroller.TrackH = GWEN.CreateTextureBorder( 384, 128,		127, 15, 4, 4, 4, 4 );
		tex.Scroller.ButtonH_Normal = GWEN.CreateTextureBorder( 384, 128 + 16,	127, 15, 4, 4, 4, 4 );
		tex.Scroller.ButtonH_Hover = GWEN.CreateTextureBorder( 384, 128 + 32,	127, 15, 4, 4, 4, 4 );
		tex.Scroller.ButtonH_Down = GWEN.CreateTextureBorder( 384, 128 + 48,	127, 15, 4, 4, 4, 4 );
		tex.Scroller.ButtonH_Disabled = GWEN.CreateTextureBorder( 384, 128 + 64,	127, 15, 4, 4, 4, 4 );
		tex.Scroller.LeftButton_Normal = GWEN.CreateTextureBorder( 464,		208, 15, 15, 2, 2, 2, 2 );
		tex.Scroller.LeftButton_Hover = GWEN.CreateTextureBorder( 480,		208, 15, 15, 2, 2, 2, 2 );
		tex.Scroller.LeftButton_Down = GWEN.CreateTextureBorder( 464,		272, 15, 15, 2, 2, 2, 2 );
		tex.Scroller.LeftButton_Disabled = GWEN.CreateTextureBorder( 480 + 48,	272, 15, 15, 2, 2, 2, 2 );
		tex.Scroller.UpButton_Normal = GWEN.CreateTextureBorder( 464,		208 + 16, 15, 15, 2, 2, 2, 2 );
		tex.Scroller.UpButton_Hover = GWEN.CreateTextureBorder( 480,		208 + 16, 15, 15, 2, 2, 2, 2 );
		tex.Scroller.UpButton_Down = GWEN.CreateTextureBorder( 464,		272 + 16, 15, 15, 2, 2, 2, 2 );
		tex.Scroller.UpButton_Disabled = GWEN.CreateTextureBorder( 480 + 48,	272 + 16, 15, 15, 2, 2, 2, 2 );
		tex.Scroller.RightButton_Normal = GWEN.CreateTextureBorder( 464,		208 + 32, 15, 15, 2, 2, 2, 2 );
		tex.Scroller.RightButton_Hover = GWEN.CreateTextureBorder( 480,		208 + 32, 15, 15, 2, 2, 2, 2 );
		tex.Scroller.RightButton_Down = GWEN.CreateTextureBorder( 464,		272 + 32, 15, 15, 2, 2, 2, 2 );
		tex.Scroller.RightButton_Disabled = GWEN.CreateTextureBorder( 480 + 48,	272 + 32, 15, 15, 2, 2, 2, 2 );
		tex.Scroller.DownButton_Normal = GWEN.CreateTextureBorder( 464,		208 + 48, 15, 15, 2, 2, 2, 2 );
		tex.Scroller.DownButton_Hover = GWEN.CreateTextureBorder( 480,		208 + 48, 15, 15, 2, 2, 2, 2 );
		tex.Scroller.DownButton_Down = GWEN.CreateTextureBorder( 464,		272 + 48, 15, 15, 2, 2, 2, 2 );
		tex.Scroller.DownButton_Disabled = GWEN.CreateTextureBorder( 480 + 48,	272 + 48, 15, 15, 2, 2, 2, 2 );
		// SKIN.tex.Menu = {}
		tex.Menu.RightArrow = GWEN.CreateTextureNormal( 464, 112, 15, 15 );
		// SKIN.tex.Input = {}
		// SKIN.tex.Input.ComboBox = {}
		tex.Input.ComboBox.Normal = GWEN.CreateTextureBorder( 384, 336,	127, 31, 8, 8, 32, 8 );
		tex.Input.ComboBox.Hover = GWEN.CreateTextureBorder( 384, 336+32, 127, 31, 8, 8, 32, 8 );
		tex.Input.ComboBox.Down = GWEN.CreateTextureBorder( 384, 336+64, 127, 31, 8, 8, 32, 8 );
		tex.Input.ComboBox.Disabled = GWEN.CreateTextureBorder( 384, 336+96, 127, 31, 8, 8, 32, 8 );
		// SKIN.tex.Input.ComboBox.Button = {}
		tex.Input.ComboBox.Button.Normal = GWEN.CreateTextureNormal( 496, 272, 15, 15 );
		tex.Input.ComboBox.Button.Hover = GWEN.CreateTextureNormal( 496, 272+16, 15, 15 );
		tex.Input.ComboBox.Button.Down = GWEN.CreateTextureNormal( 496, 272+32, 15, 15 );
		tex.Input.ComboBox.Button.Disabled = GWEN.CreateTextureNormal( 496, 272+48, 15, 15 );
		// SKIN.tex.Input.UpDown = {}
		// SKIN.tex.Input.UpDown.Up = {}
		tex.Input.UpDown.Up.Normal = GWEN.CreateTextureCentered( 384,		112, 7, 7 );
		tex.Input.UpDown.Up.Hover = GWEN.CreateTextureCentered( 384+8,	112, 7, 7 );
		tex.Input.UpDown.Up.Down = GWEN.CreateTextureCentered( 384+16,	112, 7, 7 );
		tex.Input.UpDown.Up.Disabled = GWEN.CreateTextureCentered( 384+24,	112, 7, 7 );
		// SKIN.tex.Input.UpDown.Down = {}
		tex.Input.UpDown.Down.Normal = GWEN.CreateTextureCentered( 384,		120, 7, 7 );
		tex.Input.UpDown.Down.Hover = GWEN.CreateTextureCentered( 384+8,	120, 7, 7 );
		tex.Input.UpDown.Down.Down = GWEN.CreateTextureCentered( 384+16,	120, 7, 7 );
		tex.Input.UpDown.Down.Disabled = GWEN.CreateTextureCentered( 384+24,	120, 7, 7 );
		// SKIN.tex.Input.Slider = {}
		// SKIN.tex.Input.Slider.H = {}
		tex.Input.Slider.H.Normal = GWEN.CreateTextureNormal( 416, 32,	15, 15 );
		tex.Input.Slider.H.Hover = GWEN.CreateTextureNormal( 416, 32+16, 15, 15 );
		tex.Input.Slider.H.Down = GWEN.CreateTextureNormal( 416, 32+32, 15, 15 );
		tex.Input.Slider.H.Disabled = GWEN.CreateTextureNormal( 416, 32+48, 15, 15 );
		// SKIN.tex.Input.Slider.V = {}
		tex.Input.Slider.V.Normal = GWEN.CreateTextureNormal( 416+16, 32, 15, 15 );
		tex.Input.Slider.V.Hover = GWEN.CreateTextureNormal( 416+16, 32+16, 15, 15 );
		tex.Input.Slider.V.Down = GWEN.CreateTextureNormal( 416+16, 32+32, 15, 15 );
		tex.Input.Slider.V.Disabled = GWEN.CreateTextureNormal( 416+16, 32+48, 15, 15 );
		// SKIN.tex.Input.ListBox = {}
		tex.Input.ListBox.Background = GWEN.CreateTextureBorder( 256, 256, 63, 127, 8, 8, 8, 8 );
		tex.Input.ListBox.Hovered = GWEN.CreateTextureBorder( 320, 320, 31, 31, 8, 8, 8, 8 );
		tex.Input.ListBox.EvenLine = GWEN.CreateTextureBorder( 352, 256, 31, 31, 8, 8, 8, 8 );
		tex.Input.ListBox.OddLine = GWEN.CreateTextureBorder( 352, 288, 31, 31, 8, 8, 8, 8 );
		tex.Input.ListBox.EvenLineSelected = GWEN.CreateTextureBorder( 320, 256, 31, 31, 8, 8, 8, 8 );
		tex.Input.ListBox.OddLineSelected = GWEN.CreateTextureBorder( 320, 288, 31, 31, 8, 8, 8, 8 );
		// SKIN.tex.ProgressBar = {}
		tex.ProgressBar.Back = GWEN.CreateTextureBorder( 384,	0, 31, 31, 8, 8, 8, 8 );
		tex.ProgressBar.Front = GWEN.CreateTextureBorder( 384+32, 0, 31, 31, 8, 8, 8, 8 );
		// SKIN.tex.CategoryList = {}
		tex.CategoryList.Outer = GWEN.CreateTextureBorder( 256, 384, 63, 63, 8, 8, 8, 8 );
		tex.CategoryList.InnerH = GWEN.CreateTextureBorder( 320, 384, 63, 20, 8, 8, 8, 8 );
		tex.CategoryList.Inner = GWEN.CreateTextureBorder( 320, 384 + 21, 63, 63 - 21, 8, 0, 8, 8 );
		tex.CategoryList.Header = GWEN.CreateTextureBorder( 320, 352, 63, 31, 8, 8, 8, 8 );
		tex.Tooltip = GWEN.CreateTextureBorder( 384, 64, 31, 31, 8, 8, 8, 8 );
		// SKIN.Colours.Window = {}
		Colours.Window.TitleActive = GWEN.TextureColor( 4 + 8 * 0, 508 );
		Colours.Window.TitleInactive = GWEN.TextureColor( 4 + 8 * 1, 508 );
		// SKIN.Colours.Button = {}
		Colours.Button.Normal = GWEN.TextureColor( 4 + 8 * 2, 508 );
		Colours.Button.Hover = GWEN.TextureColor( 4 + 8 * 3, 508 );
		Colours.Button.Down = GWEN.TextureColor( 4 + 8 * 2, 500 );
		Colours.Button.Disabled = GWEN.TextureColor( 4 + 8 * 3, 500 );
		// SKIN.Colours.Tab = {}
		// SKIN.Colours.Tab.Active = {}
		Colours.Tab.Active.Normal = GWEN.TextureColor( 4 + 8 * 4, 508 );
		Colours.Tab.Active.Hover = GWEN.TextureColor( 4 + 8 * 5, 508 );
		Colours.Tab.Active.Down = GWEN.TextureColor( 4 + 8 * 4, 500 );
		Colours.Tab.Active.Disabled = GWEN.TextureColor( 4 + 8 * 5, 500 );
		// SKIN.Colours.Tab.Inactive = {}
		Colours.Tab.Inactive.Normal = GWEN.TextureColor( 4 + 8 * 6, 508 );
		Colours.Tab.Inactive.Hover = GWEN.TextureColor( 4 + 8 * 7, 508 );
		Colours.Tab.Inactive.Down = GWEN.TextureColor( 4 + 8 * 6, 500 );
		Colours.Tab.Inactive.Disabled = GWEN.TextureColor( 4 + 8 * 7, 500 );
		// SKIN.Colours.Label = {}
		Colours.Label.Default = GWEN.TextureColor( 4 + 8 * 8, 508 );
		Colours.Label.Bright = GWEN.TextureColor( 4 + 8 * 9, 508 );
		Colours.Label.Dark = GWEN.TextureColor( 4 + 8 * 8, 500 );
		Colours.Label.Highlight = GWEN.TextureColor( 4 + 8 * 9, 500 );
		// SKIN.Colours.Tree = {}
		Colours.Tree.Lines = GWEN.TextureColor( 4 + 8 * 10, 508 ); //-- !!!
		Colours.Tree.Normal = GWEN.TextureColor( 4 + 8 * 11, 508 );
		Colours.Tree.Hover = GWEN.TextureColor( 4 + 8 * 10, 500 );
		Colours.Tree.Selected = GWEN.TextureColor( 4 + 8 * 11, 500 );
		// SKIN.Colours.Properties = {}
		Colours.Properties.Line_Normal = GWEN.TextureColor( 4 + 8 * 12, 508 );
		Colours.Properties.Line_Selected = GWEN.TextureColor( 4 + 8 * 13, 508 );
		Colours.Properties.Line_Hover = GWEN.TextureColor( 4 + 8 * 12, 500 );
		Colours.Properties.Title = GWEN.TextureColor( 4 + 8 * 13, 500 );
		Colours.Properties.Column_Normal = GWEN.TextureColor( 4 + 8 * 14, 508 );
		Colours.Properties.Column_Selected = GWEN.TextureColor( 4 + 8 * 15, 508 );
		Colours.Properties.Column_Hover = GWEN.TextureColor( 4 + 8 * 14, 500 );
		Colours.Properties.Column_Disabled = new WireColor( 240, 240, 240 );
		Colours.Properties.Border = GWEN.TextureColor( 4 + 8 * 15, 500 );
		Colours.Properties.Label_Normal = GWEN.TextureColor( 4 + 8 * 16, 508 );
		Colours.Properties.Label_Selected = GWEN.TextureColor( 4 + 8 * 17, 508 );
		Colours.Properties.Label_Hover = GWEN.TextureColor( 4 + 8 * 16, 500 );
		Colours.Properties.Label_Disabled = GWEN.TextureColor( 4 + 8 * 16, 508 );
		// SKIN.Colours.Category = {}
		Colours.Category.Header = GWEN.TextureColor( 4 + 8 * 18, 500 );
		Colours.Category.Header_Closed = GWEN.TextureColor( 4 + 8 * 19, 500 );
		// SKIN.Colours.Category.Line = {}
		Colours.Category.Line.Text = GWEN.TextureColor( 4 + 8 * 20, 508 );
		Colours.Category.Line.Text_Hover = GWEN.TextureColor( 4 + 8 * 21, 508 );
		Colours.Category.Line.Text_Selected = GWEN.TextureColor( 4 + 8 * 20, 500 );
		Colours.Category.Line.Text_Disabled = GWEN.TextureColor( 4 + 8 * 16, 508 );
		Colours.Category.Line.Button = GWEN.TextureColor( 4 + 8 * 21, 500 );
		Colours.Category.Line.Button_Hover = GWEN.TextureColor( 4 + 8 * 22, 508 );
		Colours.Category.Line.Button_Selected = GWEN.TextureColor( 4 + 8 * 23, 508 );
		Colours.Category.Line.Button_Disabled = new WireColor( 210, 210, 210 );
		// SKIN.Colours.Category.LineAlt = {}
		Colours.Category.LineAlt.Text = GWEN.TextureColor( 4 + 8 * 22, 500 );
		Colours.Category.LineAlt.Text_Hover = GWEN.TextureColor( 4 + 8 * 23, 500 );
		Colours.Category.LineAlt.Text_Selected = GWEN.TextureColor( 4 + 8 * 24, 508 );
		Colours.Category.LineAlt.Text_Disabled = GWEN.TextureColor( 4 + 8 * 16, 508 );
		Colours.Category.LineAlt.Button = GWEN.TextureColor( 4 + 8 * 25, 508 );
		Colours.Category.LineAlt.Button_Hover = GWEN.TextureColor( 4 + 8 * 24, 500 );
		Colours.Category.LineAlt.Button_Selected = GWEN.TextureColor( 4 + 8 * 25, 500 );
		Colours.Category.LineAlt.Button_Disabled = new WireColor( 200, 200, 200 );
		Colours.TooltipText = GWEN.TextureColor( 4 + 8 * 26, 500 );
	}
	// --[[---------------------------------------------------------
	// 	Panel
	// -----------------------------------------------------------]]
	public void PaintPanel( Panel panel, double w, double h )
	{
		if ( !panel.m_bBackground ) return;
		tex.Panels.Normal( 0, 0, w, h, panel.m_bgColor );
	}

	// --[[---------------------------------------------------------
	// 	Panel
	// -----------------------------------------------------------]]
	public void PaintShadow( Panel panel, double w, double h )
	{
		tex.Shadow( 0, 0, w, h );
	}

	// --[[---------------------------------------------------------
	// 	Frame
	// -----------------------------------------------------------]]
	public void PaintFrame( Panel panel, double w, double h )
	{
		if ( panel.m_bPaintShadow )
		{
			var wasEnabled = DisableClipping( true );
			tex.Shadow( -4, -4, w + 10, h + 10 );
			DisableClipping( wasEnabled );
		}

		if ( panel.HasHierarchicalFocus() )
		{
			tex.Window.Normal( 0, 0, w, h );
		}
		else
		{
			tex.Window.Inactive( 0, 0, w, h );
		}
	}

	// --[[---------------------------------------------------------
	// 	Button
	// -----------------------------------------------------------]]
	public void PaintButton( Panel panel, double w, double h )
	{
		if ( !panel.m_bBackground ) return;

		if ( panel.Depressed || panel.IsSelected() || panel.GetToggle() )
		{
			tex.Button_Down( 0, 0, w, h ); return;
		}

		if ( !panel.IsEnabled() )
		{
			tex.Button_Dead( 0, 0, w, h ); return;
		}

		if ( panel.Hovered )
		{
			tex.Button_Hovered( 0, 0, w, h ); return;
		}

		tex.Button( 0, 0, w, h );
	}

	// --[[---------------------------------------------------------
	// 	Tree
	// -----------------------------------------------------------]]
	public void PaintTree( Panel panel, double w, double h )
	{
		if ( !panel.m_bBackground ) return;
		tex.Tree( 0, 0, w, h, panel.m_bgColor );
	}

	// --[[---------------------------------------------------------
	// 	CheckBox
	// -----------------------------------------------------------]]
	public void PaintCheckBox( Panel panel, double w, double h )
	{
		if ( panel.GetChecked() )
		{
			if ( !panel.IsEnabled() )
			{
				tex.CheckboxD_Checked( 0, 0, w, h );
			}
			else
			{
				tex.Checkbox_Checked( 0, 0, w, h );
			}
		}
		else
		{
			if ( !panel.IsEnabled() )
			{
				tex.CheckboxD( 0, 0, w, h );
			}
			else
			{
				tex.Checkbox( 0, 0, w, h );
			}
		}
	}

	// --[[---------------------------------------------------------
	// 	RadioButton
	// -----------------------------------------------------------]]
	public void PaintRadioButton( Panel panel, double w, double h )
	{
		if ( panel.GetChecked() )
		{
			if ( !panel.IsEnabled() )
			{
				tex.RadioButtonD_Checked( 0, 0, w, h );
			}
			else
			{
				tex.RadioButton_Checked( 0, 0, w, h );
			}
		}
		else
		{
			if ( !panel.IsEnabled() )
			{
				tex.RadioButtonD( 0, 0, w, h );
			}
			else
			{
				tex.RadioButton( 0, 0, w, h );
			}
		}
	}

	// --[[---------------------------------------------------------
	// 	ExpandButton
	// -----------------------------------------------------------]]
	public void PaintExpandButton( Panel panel, double w, double h )
	{
		if ( !panel.GetExpanded() )
		{
			tex.TreePlus( 0, 0, w, h );
		}
		else
		{
			tex.TreeMinus( 0, 0, w, h );
		}
	}

	// --[[---------------------------------------------------------
	// 	TextEntry
	// -----------------------------------------------------------]]
	public void PaintTextEntry( Panel panel, double w, double h )
	{
		if ( panel.m_bBackground )
		{
			if ( !panel.IsEnabled() )
			{
				tex.TextBox_Disabled( 0, 0, w, h );
			}
			else if ( panel.HasFocus() )
			{
				tex.TextBox_Focus( 0, 0, w, h );
			}
			else
			{
				tex.TextBox( 0, 0, w, h );
			}
		}

		// -- Hack on a hack, but this produces the most close appearance to what it will actually look if text was actually there
		if ( panel.GetPlaceholderText() is { } ph && ph.Trim() != "" && ( panel.GetText() == null || panel.GetText() == "" ) ) // GetPlaceholderColor() always answers (the skin colour)
		{
			var oldText = panel.GetText();

			var str = ph;
			if ( str.StartsWith( "#" ) ) str = str.Substring( 1 );
			str = language.GetPhrase( str );

			panel.SetText( str );
			panel.DrawTextEntryText( panel.GetPlaceholderColor(), panel.GetHighlightColor(), panel.GetCursorColor() );
			panel.SetText( oldText ?? "" );

			return;
		}

		panel.DrawTextEntryText( panel.GetTextColor(), panel.GetHighlightColor(), panel.GetCursorColor() );
	}

	// --[[---------------------------------------------------------
	// 	Menu
	// -----------------------------------------------------------]]
	public void PaintMenu( Panel panel, double w, double h )
	{
		if ( panel.GetDrawColumn() )
		{
			tex.MenuBG_Column( 0, 0, w, h );
		}
		else
		{
			tex.MenuBG( 0, 0, w, h );
		}
	}

	// --[[---------------------------------------------------------
	// 	Menu
	// -----------------------------------------------------------]]
	public void PaintMenuSpacer( Panel panel, double w, double h )
	{
		surface.SetDrawColor( 0, 0, 0, 100 );
		surface.DrawRect( 0, 0, w, h );
	}

	// --[[---------------------------------------------------------
	// 	MenuOption
	// -----------------------------------------------------------]]
	public void PaintMenuOption( Panel panel, double w, double h )
	{
		if ( panel.m_bBackground && !panel.IsEnabled() )
		{
			surface.SetDrawColor( 0, 0, 0, 50 );
			surface.DrawRect( 0, 0, w, h );
		}

		if ( panel.m_bBackground && panel.IsEnabled() && ( panel.Hovered || panel.Highlight ) )
		{
			tex.MenuBG_Hover( 0, 0, w, h );
		}

		if ( panel.GetRadio() )
		{
			if ( panel.GetChecked() )
			{
				if ( !panel.IsEnabled() )
				{
					tex.RadioButtonD_Checked( 5, h / 2 - 7, 15, 15 );
				}
				else
				{
					tex.RadioButton_Checked( 5, h / 2 - 7, 15, 15 );
				}
			}
			else
			{
				if ( !panel.IsEnabled() )
				{
					tex.RadioButtonD( 5, h / 2 - 7, 15, 15 );
				}
				else
				{
					tex.RadioButton( 5, h / 2 - 7, 15, 15 );
				}
			}
		}
		else
		{
			if ( panel.GetChecked() )
			{
				tex.Menu_Check( 5, h / 2 - 7, 15, 15 );
			}
		}
	}

	// --[[---------------------------------------------------------
	// 	MenuRightArrow
	// -----------------------------------------------------------]]
	public void PaintMenuRightArrow( Panel panel, double w, double h )
	{
		tex.Menu.RightArrow( 0, 0, w, h );
	}

	// --[[---------------------------------------------------------
	// 	PropertySheet
	// -----------------------------------------------------------]]
	public void PaintPropertySheet( Panel panel, double w, double h )
	{
		var ActiveTab = panel.GetActiveTab();
		double Offset = 0;

		if ( ActiveTab != null ) Offset = ActiveTab.GetTall() - 8;

		tex.Tab_Control( 0, Offset, w, h - Offset );
	}

	// --[[---------------------------------------------------------
	// 	Tab
	// -----------------------------------------------------------]]
	public void PaintTab( Panel panel, double w, double h )
	{
		if ( panel.IsActive() )
		{
			PaintActiveTab( panel, w, h ); return;
		}

		tex.TabT_Inactive( 0, 0, w, h );
	}

	public void PaintActiveTab( Panel panel, double w, double h )
	{
		tex.TabT_Active( 0, 0, w, h );
	}

	// --[[---------------------------------------------------------
	// 	Button
	// -----------------------------------------------------------]]
	public void PaintWindowCloseButton( Panel panel, double w, double h )
	{
		if ( !panel.m_bBackground ) return;

		if ( !panel.IsEnabled() )
		{
			tex.Window.Close( 0, 0, w, h, new WireColor( 255, 255, 255, 50 ) ); return;
		}

		if ( panel.Depressed || panel.IsSelected() )
		{
			tex.Window.Close_Down( 0, 0, w, h ); return;
		}

		if ( panel.Hovered )
		{
			tex.Window.Close_Hover( 0, 0, w, h ); return;
		}

		tex.Window.Close( 0, 0, w, h );
	}

	public void PaintWindowMinimizeButton( Panel panel, double w, double h )
	{
		if ( !panel.m_bBackground ) return;

		if ( !panel.IsEnabled() )
		{
			tex.Window.Mini( 0, 0, w, h, new WireColor( 255, 255, 255, 50 ) ); return;
		}

		if ( panel.Depressed || panel.IsSelected() )
		{
			tex.Window.Mini_Down( 0, 0, w, h ); return;
		}

		if ( panel.Hovered )
		{
			tex.Window.Mini_Hover( 0, 0, w, h ); return;
		}

		tex.Window.Mini( 0, 0, w, h );
	}

	public void PaintWindowMaximizeButton( Panel panel, double w, double h )
	{
		if ( !panel.m_bBackground ) return;

		if ( !panel.IsEnabled() )
		{
			tex.Window.Maxi( 0, 0, w, h, new WireColor( 255, 255, 255, 50 ) ); return;
		}

		if ( panel.Depressed || panel.IsSelected() )
		{
			tex.Window.Maxi_Down( 0, 0, w, h ); return;
		}

		if ( panel.Hovered )
		{
			tex.Window.Maxi_Hover( 0, 0, w, h ); return;
		}

		tex.Window.Maxi( 0, 0, w, h );
	}

	// --[[---------------------------------------------------------
	// 	VScrollBar
	// -----------------------------------------------------------]]
	public void PaintVScrollBar( Panel panel, double w, double h )
	{
		tex.Scroller.TrackV( 0, 0, w, h );
	}

	// --[[---------------------------------------------------------
	// 	HScrollBar
	// -----------------------------------------------------------]]
	public void PaintHScrollBar( Panel panel, double w, double h )
	{
		tex.Scroller.TrackH( 0, 0, w, h );
	}

	// --[[---------------------------------------------------------
	// 	ScrollBarGrip
	// -----------------------------------------------------------]]
	public void PaintScrollBarGrip( Panel panel, double w, double h )
	{
		if ( !panel.IsEnabled() )
		{
			tex.Scroller.ButtonV_Disabled( 0, 0, w, h ); return;
		}

		if ( panel.Depressed )
		{
			tex.Scroller.ButtonV_Down( 0, 0, w, h ); return;
		}

		if ( panel.Hovered )
		{
			tex.Scroller.ButtonV_Hover( 0, 0, w, h ); return;
		}

		tex.Scroller.ButtonV_Normal( 0, 0, w, h );
	}

	// --[[---------------------------------------------------------
	// 	ButtonDown
	// -----------------------------------------------------------]]
	public void PaintButtonDown( Panel panel, double w, double h )
	{
		if ( !panel.m_bBackground ) return;

		if ( panel.Depressed || panel.IsSelected() )
		{
			tex.Scroller.DownButton_Down( 0, 0, w, h ); return;
		}

		if ( !panel.IsEnabled() )
		{
			tex.Scroller.DownButton_Dead!( 0, 0, w, h ); return; // nil in the skin: the Lua errors here
		}

		if ( panel.Hovered )
		{
			tex.Scroller.DownButton_Hover( 0, 0, w, h ); return;
		}

		tex.Scroller.DownButton_Normal( 0, 0, w, h );
	}

	// --[[---------------------------------------------------------
	// 	ButtonUp
	// -----------------------------------------------------------]]
	public void PaintButtonUp( Panel panel, double w, double h )
	{
		if ( !panel.m_bBackground ) return;

		if ( panel.Depressed || panel.IsSelected() )
		{
			tex.Scroller.UpButton_Down( 0, 0, w, h ); return;
		}

		if ( !panel.IsEnabled() )
		{
			tex.Scroller.UpButton_Dead!( 0, 0, w, h ); return; // nil in the skin: the Lua errors here
		}

		if ( panel.Hovered )
		{
			tex.Scroller.UpButton_Hover( 0, 0, w, h ); return;
		}

		tex.Scroller.UpButton_Normal( 0, 0, w, h );
	}

	// --[[---------------------------------------------------------
	// 	ButtonLeft
	// -----------------------------------------------------------]]
	public void PaintButtonLeft( Panel panel, double w, double h )
	{
		if ( !panel.m_bBackground ) return;

		if ( panel.Depressed || panel.IsSelected() )
		{
			tex.Scroller.LeftButton_Down( 0, 0, w, h ); return;
		}

		if ( !panel.IsEnabled() )
		{
			tex.Scroller.LeftButton_Dead!( 0, 0, w, h ); return; // nil in the skin: the Lua errors here
		}

		if ( panel.Hovered )
		{
			tex.Scroller.LeftButton_Hover( 0, 0, w, h ); return;
		}

		tex.Scroller.LeftButton_Normal( 0, 0, w, h );
	}

	// --[[---------------------------------------------------------
	// 	ButtonRight
	// -----------------------------------------------------------]]
	public void PaintButtonRight( Panel panel, double w, double h )
	{
		if ( !panel.m_bBackground ) return;

		if ( panel.Depressed || panel.IsSelected() )
		{
			tex.Scroller.RightButton_Down( 0, 0, w, h ); return;
		}

		if ( !panel.IsEnabled() )
		{
			tex.Scroller.RightButton_Dead!( 0, 0, w, h ); return; // nil in the skin: the Lua errors here
		}

		if ( panel.Hovered )
		{
			tex.Scroller.RightButton_Hover( 0, 0, w, h ); return;
		}

		tex.Scroller.RightButton_Normal( 0, 0, w, h );
	}

	// --[[---------------------------------------------------------
	// 	ComboDownArrow
	// -----------------------------------------------------------]]
	public void PaintComboDownArrow( Panel panel, double w, double h )
	{
		var ComboBox = panel.ComboBox!;

		if ( !ComboBox.IsEnabled() )
		{
			tex.Input.ComboBox.Button.Disabled( 0, 0, w, h ); return;
		}

		if ( ComboBox.Depressed || ComboBox.IsMenuOpen() )
		{
			tex.Input.ComboBox.Button.Down( 0, 0, w, h ); return;
		}

		if ( ComboBox.Hovered )
		{
			tex.Input.ComboBox.Button.Hover( 0, 0, w, h ); return;
		}

		tex.Input.ComboBox.Button.Normal( 0, 0, w, h );
	}

	// --[[---------------------------------------------------------
	// 	ComboBox
	// -----------------------------------------------------------]]
	public void PaintComboBox( Panel panel, double w, double h )
	{
		if ( !panel.IsEnabled() )
		{
			tex.Input.ComboBox.Disabled( 0, 0, w, h ); return;
		}

		if ( panel.Depressed || panel.IsMenuOpen() )
		{
			tex.Input.ComboBox.Down( 0, 0, w, h ); return;
		}

		if ( panel.Hovered )
		{
			tex.Input.ComboBox.Hover( 0, 0, w, h ); return;
		}

		tex.Input.ComboBox.Normal( 0, 0, w, h );
	}

	// --[[---------------------------------------------------------
	// 	ComboBox
	// -----------------------------------------------------------]]
	public void PaintListBox( Panel panel, double w, double h )
	{
		tex.Input.ListBox.Background( 0, 0, w, h );
	}

	// --[[---------------------------------------------------------
	// 	NumberUp
	// -----------------------------------------------------------]]
	public void PaintNumberUp( Panel panel, double w, double h )
	{
		if ( !panel.IsEnabled() )
		{
			tex.Input.UpDown.Up.Disabled( 0, 0, w, h ); return;
		}

		if ( panel.Depressed )
		{
			tex.Input.UpDown.Up.Down( 0, 0, w, h ); return;
		}

		if ( panel.Hovered )
		{
			tex.Input.UpDown.Up.Hover( 0, 0, w, h ); return;
		}

		tex.Input.UpDown.Up.Normal( 0, 0, w, h );
	}

	// --[[---------------------------------------------------------
	// 	NumberDown
	// -----------------------------------------------------------]]
	public void PaintNumberDown( Panel panel, double w, double h )
	{
		if ( !panel.IsEnabled() )
		{
			tex.Input.UpDown.Down.Disabled( 0, 0, w, h ); return;
		}

		if ( panel.Depressed )
		{
			tex.Input.UpDown.Down.Down( 0, 0, w, h ); return;
		}

		if ( panel.Hovered )
		{
			tex.Input.UpDown.Down.Hover( 0, 0, w, h ); return;
		}

		tex.Input.UpDown.Down.Normal( 0, 0, w, h );
	}

	public void PaintTreeNode( Panel panel, double w, double h )
	{
		if ( !panel.m_bDrawLines ) return;

		var skinColor = Colours.Tree.Lines;
		surface.SetDrawColor( skinColor.R, skinColor.G, skinColor.B, skinColor.A );

		if ( panel.m_bLastChild )
		{
			surface.DrawRect( 9, 0, 1, 7 );
			surface.DrawRect( 9, 7, 9, 1 );
		}
		else
		{
			surface.DrawRect( 9, 0, 1, h );
			surface.DrawRect( 9, 7, 9, 1 );
		}
	}

	public void PaintTreeNodeButton( Panel panel, double w, double h )
	{
		if ( !panel.m_bSelected ) return;

		// -- Don't worry this isn't working out the size every render
		// -- it just gets the cached value from inside the Label
		var (tw, _) = panel.GetTextSize();

		tex.Selection( 38, 0, tw + 6, h );
	}

	public void PaintSelection( Panel panel, double w, double h )
	{
		tex.Selection( 0, 0, w, h );
	}

	public void PaintSliderKnob( Panel panel, double w, double h )
	{
		if ( !panel.IsEnabled() ) { tex.Input.Slider.H.Disabled( 0, 0, w, h ); return; }

		if ( panel.Depressed )
		{
			tex.Input.Slider.H.Down( 0, 0, w, h ); return;
		}

		if ( panel.Hovered )
		{
			tex.Input.Slider.H.Hover( 0, 0, w, h ); return;
		}

		tex.Input.Slider.H.Normal( 0, 0, w, h );
	}

	static void PaintNotches( double x, double y, double w, double h, double? num )
	{
		if ( num == null ) return;

		var space = w / num.Value;

		// -- Ensure at least 1 px between each notch
		if ( space < 2 )
		{
			space = 2;
			num = w / space;
		}

		for ( var i = 0; i <= Math.Ceiling( num.Value ); i++ )
		{
			surface.DrawRect( x + i * space, y + 4, 1, 5 );
		}
	}

	public void PaintNumSlider( Panel panel, double w, double h )
	{
		// -- GetNotchColor() returns SKIN.colNumSliderNotch if custom override is not set
		var notchColor = panel.GetNotchColor();

		surface.SetDrawColor( notchColor.R, notchColor.G, notchColor.B, notchColor.A );
		surface.DrawRect( 8, h / 2 - 1, w - 15, 1 );

		PaintNotches( 8, h / 2 - 1, w - 16, 1, panel.GetNotches() );
	}

	public void PaintProgress( Panel panel, double w, double h )
	{
		tex.ProgressBar.Back( 0, 0, w, h );
		tex.ProgressBar.Front( 0, 0, w * panel.GetFraction(), h );
	}

	public void PaintCollapsibleCategory( Panel panel, double w, double h )
	{
		if ( h <= panel.GetHeaderHeight() )
		{
			tex.CategoryList.Header( 0, 0, w, h );

			// -- Little hack, draw the ComboBox's dropdown arrow to tell the player the category is collapsed and not empty
			if ( !panel.GetExpanded() ) tex.Input.ComboBox.Button.Down( w - 18, h / 2 - 8, 15, 15 );
			return;
		}

		tex.CategoryList.InnerH( 0, 0, w, panel.GetHeaderHeight() );
		tex.CategoryList.Inner( 0, panel.GetHeaderHeight(), w, h - panel.GetHeaderHeight() );
	}

	public void PaintCategoryList( Panel panel, double w, double h )
	{
		tex.CategoryList.Outer( 0, 0, w, h, panel.GetBackgroundColor() );
	}

	public void PaintCategoryButton( Panel panel, double w, double h )
	{
		if ( panel.AltLine )
		{
			WireColor skinColor;
			if ( !panel.IsEnabled() ) skinColor = Colours.Category.LineAlt.Button_Disabled;
			else if ( panel.Depressed || panel.m_bSelected ) skinColor = Colours.Category.LineAlt.Button_Selected;
			else if ( panel.Hovered ) skinColor = Colours.Category.LineAlt.Button_Hover;
			else skinColor = Colours.Category.LineAlt.Button;

			surface.SetDrawColor( skinColor.R, skinColor.G, skinColor.B, skinColor.A );
		}
		else
		{
			WireColor skinColor;
			if ( !panel.IsEnabled() ) skinColor = Colours.Category.Line.Button_Disabled;
			else if ( panel.Depressed || panel.m_bSelected ) skinColor = Colours.Category.Line.Button_Selected;
			else if ( panel.Hovered ) skinColor = Colours.Category.Line.Button_Hover;
			else skinColor = Colours.Category.Line.Button;

			surface.SetDrawColor( skinColor.R, skinColor.G, skinColor.B, skinColor.A );
		}

		surface.DrawRect( 0, 0, w, h );
	}

	public void PaintListViewLine( Panel panel, double w, double h )
	{
		if ( panel.IsSelected() )
		{
			tex.Input.ListBox.EvenLineSelected( 0, 0, w, h );
		}
		else if ( panel.Hovered )
		{
			tex.Input.ListBox.Hovered( 0, 0, w, h );
		}
		else if ( panel is DListView_Line { m_bAlt: true } )
		{
			tex.Input.ListBox.EvenLine( 0, 0, w, h );
		}
	}

	public void PaintListView( Panel panel, double w, double h )
	{
		if ( !panel.m_bBackground ) return;

		tex.Input.ListBox.Background( 0, 0, w, h );
	}

	public void PaintTooltip( Panel panel, double w, double h )
	{
		tex.Tooltip( 0, 0, w, h );
	}

	public void PaintMenuBar( Panel panel, double w, double h )
	{
		tex.Menu_Strip( 0, 0, w, h );
	}

	/// <summary>Skin[strType .. strName] (derma.SkinHook): the Paint* function of that name, null when the skin has none.</summary>
	public Action<Panel, double, double>? Function( string name ) => name switch
	{
		"PaintPanel" => PaintPanel, "PaintShadow" => PaintShadow, "PaintFrame" => PaintFrame, "PaintButton" => PaintButton,
		"PaintTree" => PaintTree, "PaintCheckBox" => PaintCheckBox, "PaintRadioButton" => PaintRadioButton, "PaintExpandButton" => PaintExpandButton,
		"PaintTextEntry" => PaintTextEntry, "PaintMenu" => PaintMenu, "PaintMenuSpacer" => PaintMenuSpacer, "PaintMenuOption" => PaintMenuOption,
		"PaintMenuRightArrow" => PaintMenuRightArrow, "PaintPropertySheet" => PaintPropertySheet, "PaintTab" => PaintTab, "PaintActiveTab" => PaintActiveTab,
		"PaintWindowCloseButton" => PaintWindowCloseButton, "PaintWindowMinimizeButton" => PaintWindowMinimizeButton, "PaintWindowMaximizeButton" => PaintWindowMaximizeButton,
		"PaintVScrollBar" => PaintVScrollBar, "PaintHScrollBar" => PaintHScrollBar, "PaintScrollBarGrip" => PaintScrollBarGrip,
		"PaintButtonDown" => PaintButtonDown, "PaintButtonUp" => PaintButtonUp, "PaintButtonLeft" => PaintButtonLeft, "PaintButtonRight" => PaintButtonRight,
		"PaintComboDownArrow" => PaintComboDownArrow, "PaintComboBox" => PaintComboBox, "PaintListBox" => PaintListBox, "PaintNumberUp" => PaintNumberUp,
		"PaintNumberDown" => PaintNumberDown, "PaintTreeNode" => PaintTreeNode, "PaintTreeNodeButton" => PaintTreeNodeButton, "PaintSelection" => PaintSelection,
		"PaintSliderKnob" => PaintSliderKnob, "PaintNumSlider" => PaintNumSlider, "PaintProgress" => PaintProgress, "PaintCollapsibleCategory" => PaintCollapsibleCategory,
		"PaintCategoryList" => PaintCategoryList, "PaintCategoryButton" => PaintCategoryButton, "PaintListView" => PaintListView, "PaintTooltip" => PaintTooltip,
		"PaintMenuBar" => PaintMenuBar, "PaintListViewLine" => PaintListViewLine,
		_ => null,
	};

	// derma.DefineSkin( "Default", "Made to look like regular VGUI", SKIN )
	public static SkinDefault Define() => derma.DefineSkin( "Default", "Made to look like regular VGUI", new SkinDefault() );

}
