using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Dhd;
using Wire.Cap.Vgui;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Stargate;

// ======================================================================================================================================
// lua/stargate/vgui/stargatemenus.lua
// ======================================================================================================================================

/*
	New stargate vgui menus
	-----------------------
	For Garry's Mod 13
	(c) 2014 by AlexALX
	-----------------------
	Based on old avon menus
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

/// <summary>The file level of stargatemenus.lua (client): the gate list, the net / usermessage / hook / concommand handlers and the four panels.</summary>
public static class StargateMenus
{
	// Lua string helpers the file uses (string methods of GMod).
	/// <summary>s:find(p) (a pattern; the callers pass one address symbol).</summary>
	internal static bool find( string s, string? p ) => p != null && LuaPattern.Find( s, p ) != null;
	/// <summary>s:gsub(p, "").</summary>
	internal static string gsub( string s, string p ) => LuaPattern.Gsub( s, p, "" ).Result;
	/// <summary>s:TrimExplode(""): string.Explode("", s) is the table of the characters.</summary>
	internal static string[] TrimExplodeChars( string s ) => s.Select( c => c.ToString() ).ToArray();
	/// <summary>s:sub(1, n).</summary>
	internal static string sub( string s, int n ) => s.Length > n ? s[..n] : s;
	/// <summary>letters[i] (1 based, nil past the end).</summary>
	internal static string? at( string[] t, int i ) => i >= 1 && i <= t.Length ? t[i - 1] : null;

	// -- local table with all gates
	public static Dictionary<int, Dictionary<string, object?>> StarGate_GetAll = new();

	static void StarGateRefreshList( int len )
	{
		var ent = net.ReadInt( 16 );
		// if (not ent) then return end: a number is never false
		var @class = net.ReadString();
		var gg = net.ReadBit() ? 1 : 0; // net.ReadBit() is the number 0 or 1 (both true in Lua)
		if ( !StarGate_GetAll.ContainsKey( ent ) )
		{
			var info = new Dictionary<string, object?>();
			info["ent"] = ent;
			info["groupgate"] = gg;
			info["address"] = "";
			info["group"] = "";
			info["name"] = "";
			info["private"] = false;
			info["blocked"] = false;
			info["locale"] = false;
			info["galaxy"] = false;
			info["class"] = @class;
			info["pos"] = new Vec3( 0, 0, 0 );
			StarGate_GetAll[ent] = info;
		}
		var type = net.ReadString().ToLowerInvariant();
		var typ = net.ReadString();
		if ( typ == "bool" )
		{
			StarGate_GetAll[ent][type] = util.tobool( net.ReadBit() );
		}
		else if ( typ == "vector" )
		{
			StarGate_GetAll[ent][type] = net.ReadVector();
		}
		else
		{
			StarGate_GetAll[ent][type] = net.ReadString();
		}
	}

	static void StarGateRemoveFromList( int len )
	{
		var ent = net.ReadInt( 16 );
		// if (not ent) then return end
		StarGate_GetAll.Remove( ent );
	}

	static void StarGateRemoveList( int len )
	{
		StarGate_GetAll = new();
	}

	//##################################
	//###### msghooks.lua
	//###### VGUI/Dial Menu
	//##################################

	// -- Must be here now, and reloading with stargate_reload command, or we have bugs with new address list transfer client-side.

	public static Panel? VGUI;

	/// <summary>The file level of the client: net.Receive / concommand.Add / usermessage.Hook / hook.Add and the vgui.Register of the panels.</summary>
	public static void Load()
	{
		DMultiChoice.Register(); // lua/vgui/dmultichoice.lua, loaded by GMod's vgui folder
		DOldNumSlider.Register(); // lua/vgui/doldnumslider.lua
		Wire.Cap.Vgui.DProperty_CapNumber.Register(); // DProperty_CapNumber of lua/stargate/vgui/init.lua
		StargateVguiInit.Load();

		net.Receive( "RefreshGateList", StarGateRefreshList );
		net.Receive( "RemoveGateFromList", StarGateRemoveFromList );
		net.Receive( "RemoveGateList", StarGateRemoveList );

		net.Receive( "StarGate.VGUI.Menu", len =>
		{
			var gate = net.ReadEntity();
			if ( !IsValid( gate ) ) return;
			if ( VGUI != null && VGUI.IsValid() )
			{
				VGUI.SetVisible( false );
			}
			var type = net.ReadInt( 8 );
			var groupsystem = gate!.GetNetworkedBool( "SG_GROUP_SYSTEM" );
			if ( type <= 0 ) // 0 is normal menu, -1 is alternative (without dial)
			{
				var candialg = util.tobool( gate.GetNetworkedInt( "CANDIAL_GROUP_MENU" ) );
				var alternatemenu = type < 0;
				var v = (SControlePanel)vgui.Create( "SControlePanel" );
				VGUI = v;
				v.SetSettings( gate, groupsystem, alternatemenu, candialg );
				v.SetVisible( true );
			}
			else if ( type == 1 ) // 1 is normal dial menu (used in ships/mobile dhd etc)
			{
				var candialg = util.tobool( gate.GetNetworkedInt( "CANDIAL_GROUP_DHD" ) );
				var v = (SControlePanelDHD)vgui.Create( "SControlePanelDHD" );
				VGUI = v;
				v.SetSettings( gate, groupsystem, candialg );
				v.SetVisible( true );
			}
			else if ( type == 2 ) // 2 is for dial menu with feature to override candialg option (for dhds/destiny console etc).
			{
				var candialg = util.tobool( net.ReadBit() );
				var v = (SControlePanelDHD)vgui.Create( "SControlePanelDHD" );
				VGUI = v;
				v.SetSettings( gate, groupsystem, candialg );
				v.SetVisible( true );
			}
			else if ( type == 3 ) // 3 is for nox dial
			{
				var candialg = util.tobool( gate.GetNetworkedInt( "CANDIAL_GROUP_DHD" ) );
				var v = (SControlePanelDHD)vgui.Create( "SControlePanelDHD" );
				VGUI = v;
				v.SetSettings( gate, groupsystem, candialg, true );
				v.SetVisible( true );
			}
			else if ( type == 4 ) // 4 is for orlin gate
			{
				var candialg = util.tobool( gate.GetNetworkedInt( "CANDIAL_GROUP_MENU" ) );
				var v = (SControlePanelDHD)vgui.Create( "SControlePanelDHD" );
				VGUI = v;
				v.SetSettings( gate, groupsystem, candialg, false, true );
				v.SetVisible( true );
			}
		} );

		// ################# Reset vgui settings @ AlexALX
		concommand.Add( "stargate_reset_menu", ( ply, cmd, args ) =>
		{
			var RVGUI = vgui.Create( "Panel" );
			RVGUI.SetCookieName( "StarGate.SControlePanel" );
			RVGUI.SetCookie( "SG.Size.W", null );
			RVGUI.SetCookie( "SG.Size.H", null );
			RVGUI.SetCookie( "SG.Pos.X", null );
			RVGUI.SetCookie( "SG.Pos.Y", null );
			RVGUI.SetCookieName( "StarGate.SControlePanel_Alt" );
			RVGUI.SetCookie( "SG.Pos.X", null );
			RVGUI.SetCookie( "SG.Pos.Y", null );
			RVGUI.SetCookieName( "StarGate.SControlePanelDHD" );
			RVGUI.SetCookie( "SG.Size.W", null );
			RVGUI.SetCookie( "SG.Size.H", null );
			RVGUI.SetCookie( "SG.Pos.X", null );
			RVGUI.SetCookie( "SG.Pos.Y", null );
			RVGUI.SetCookieName( "StarGate.SAddressSelect" );
			RVGUI.SetCookie( "ColumnSort", null );
			RVGUI.SetCookie( "ColumnSortDesc", null );
			RVGUI.SetCookie( "DHDDial", null );
			RVGUI.Remove();
		} );

		// ################# Closes the dialling Dialoge @aVoN
		usermessage.Hook( "StarGate.DialMenuDHDClose",
			data =>
			{
				if ( VGUI != null && VGUI.IsValid() )
				{
					VGUI.SetVisible( false );
				}
			}
		);

		// ################# Screen clicking code @aVoN
		hook.Add( "GUIMousePressed", "StarGate.DHD.GUIMousePressed_Group",
			a =>
			{
				var dir = a.Length > 1 && a[1] is Vec3 d ? d : Vec3.Zero;
				// --if(IsValid(DHD)) then
				var p = LocalPlayer();
				if ( input.IsButtonDown( MOUSE_RIGHT ) || !IsValid( p ) ) return null;
				var trace = util.QuickTrace( p.GetShootPos(), dir * 1024, new[] { p } );
				if ( IsValid( trace.Entity ) && trace.Entity!.IsDHD && !trace.Entity.GetNetworkedBool( "BusyGUI", false ) )
				{
					var DHD = (DhdBaseCl)trace.Entity;
					if ( DHD.GetPos().Distance( p.GetPos() ) > 110 ) return null;
					var btn = DHD.GetCurrentButton( p );
					if ( btn != null && btn != "IRIS" )
					{
						p.ConCommand( "_StarGate.DHD.AddSymbol_Group " + DHD.EntIndex() + " " + btn );
						// -- ######### Add/Remove symbols
						if ( btn != "DIAL" )
						{
							// chevrons is a Lua table whose holes stay until table.ClearKeys: null marks a removed slot
							var chevrons = StarGateCfg.TrimExplode( DHD.GetNWString( "ADDRESS", "" ).ToUpperInvariant(), "," ).Select( s => (string?)s ).ToList();
							btn = btn.ToUpperInvariant();
							var add = true;
							for ( var k = 0; k < chevrons.Count; k++ )
							{
								var v = chevrons[k];
								if ( v == null ) continue;
								if ( v == btn )
								{
									chevrons[k] = null;
									add = false;
								}
								// Should never be addedto the VGUI
								if ( v == "DIAL" )
								{
									chevrons[k] = null;
								}
							}
							// #chevrons: the border of the Lua table, the last non-nil index of the array part
							var border = chevrons.FindLastIndex( c => c != null ) + 1;
							if ( add && border < 9 )
							{
								chevrons.Insert( border, btn ); // table.insert(chevrons,btn) appends after the border
							}
							if ( VGUI != null && VGUI.IsValid() ) VGUI.SetText( string.Concat( chevrons.Where( c => c != null ) ) );
						}
					}
				}
				// --end
				return null;
			}
		);

		vgui.Register( "SControlePanel", () => new SControlePanel(), "DFrame" );
		vgui.Register( "SControlePanelDHD", () => new SControlePanelDHD(), "DFrame" );
		vgui.Register( "SAddressPanel", () => new SAddressPanel(), "Panel" );
		SAddressSelect.CreateFonts(); // the surface.CreateFont calls at the top of saddressselect.lua
		vgui.Register( "SAddressSelect", () => new SAddressSelect(), "Panel" );
	}
}

/// <summary>PANEL.Data: the table on the PANEL (shared by every panel of the class, kept across the menus: "To store the mousepos accross sessions").</summary>
public sealed class SControlePanelData
{
	public double? SizeW, SizeH, PosX, PosY, MouseX, MouseY;
	public object? DialType;
}

/// <summary>
/// What SControlePanelDHD takes from SControlePanel with local PANEL = table.Copy(PANEL): Images, Sounds and the functions it does not
/// define again (OnOpen, OnClose, Paint). Both classes derive from it; each has its own PANEL.Data.
/// </summary>
public abstract class SControlePanelTable : DFrame
{
	// Gmod.IsValid(ent): Panel.IsValid() hides the global of the same name
	protected static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public abstract SControlePanelData Data { get; }
	public static readonly Dictionary<string, string> Images = new()
	{
		["Valid"] = "icon16/accept.png",
		["Invalid"] = "icon16/cancel.png",
		["Editing"] = "icon16/table_edit.png",
		["Warning"] = "icon16/error.png",
		["Info"] = "icon16/information.png",
		["Shield"] = "icon16/shield.png",
	};
	public static readonly Dictionary<string, string> Sounds = new()
	{
		["Warning"] = Sound( "buttons/button2.wav" ),
		["Info"] = Sound( "buttons/button9.wav" ),
	};

	/// <summary>self.Entity: the gate the menu belongs to.</summary>
	public new StargateBaseCl Entity = null!;
	public bool GroupSystem, CanDialGroups;
	/// <summary>self.Alternative (nil on SControlePanelDHD).</summary>
	public bool Alternative;
	public double? AlphaTime;
	public bool? FadeOut;
	/// <summary>self.VGUI.AddressSelect (nil in the alternative menu).</summary>
	public SAddressSelect? AddressSelect;
	public Func<Panel, bool, object?> _SetVisible = ( p, b ) => { p.RawSetVisible( b ); return null; };
	public Action<Panel> _Think = p => p.OnThink();
	public Action<Panel, double, double> _PerformLayout = ( p, w, h ) => p.PerformLayout();
	public Panel? Logo;

	protected SControlePanelTable() { Base = "DFrame"; }

	//################# Open Hook @aVoN
	public override object? OnOpen()
	{
		SetKeyBoardInputEnabled( true );
		SetMouseInputEnabled( true );
		AlphaTime = CurTime(); // For the FadeIn/Out
		FadeOut = null;
		SetAlpha( 1 ); // We will fade in!
		// --self.VGUI.AddressSelect:RefreshList(true);
		if ( Data.MouseX != null && Data.MouseY != null )
		{
			gui.SetMousePos( Data.MouseX.Value, Data.MouseY.Value );
		}
		if ( !Alternative && Data.SizeH != null && Data.SizeW != null )
		{
			SetSize( Data.SizeW.Value, Data.SizeH.Value );
		}
		if ( Data.PosX != null && Data.PosY != null )
		{
			SetPos( Data.PosX.Value, Data.PosY.Value );
		}
		if ( Data.DialType != null && AddressSelect != null )
		{
			AddressSelect.SetDialType( Data.DialType );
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
		// save all data @ AlexALX
		if ( !Alternative )
		{
			SetCookie( "SG.Size.W", Data.SizeW );
			SetCookie( "SG.Size.H", Data.SizeH );
		}
		SetCookie( "SG.Pos.X", Data.PosX );
		SetCookie( "SG.Pos.Y", Data.PosY );
		return false; // Override default fadeout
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
				FadeOut = null;
				Remove();
			}
		}
		draw.RoundedBox( 10, 0, 0, w, h, new WireColor( 16, 16, 16, 160 * alpha ) );
		SetAlpha( alpha * 255 );
		return true;
	}
}

//##################################
//###### scontrolepanel.lua
//##################################

/// <summary>SControlePanel (DFrame): the gate menu (address, name, private / local / galaxy / blocked, and the address book unless alternative).</summary>
public class SControlePanel : SControlePanelTable
{
	static readonly SControlePanelData data = new();
	public override SControlePanelData Data => data;

	/// <summary>self.Class: the class of the gate (the Lua field; Panel.Class is the Derma class).</summary>
	public string GateClass = "";
	public bool blocked_allowed;

	/// <summary>self.VGUI.</summary>
	public sealed class Elements
	{
		public Panel TitleLabel = null!;
		public SAddressPanel AddressPanel = null!;
		public Panel[] AddressLabel = null!;
		public Panel NameTextEntry = null!, NameLabel = null!, PrivateImage = null!;
		public Panel PrivateCheckbox = null!;
		public Panel? BlockedCheckbox, LocaleCheckbox, GalaxyCheckbox;
		public SAddressSelect? AddressSelect;
		public Panel[]? AddressSelectLabel;
	}
	public Elements? VGUI;

	public override void Init()
	{
		base.Init(); // vgui.Create of a "DFrame" based panel: DFrame's Init ran first
		SetPos( 10, 10 );
	}

	//################# Set settings aka init panel @ AlexALX
	public void SetSettings( Entity entity, bool groupsystem, bool alternatemenu, bool candialg )
	{
		if ( !IsValid( entity ) || !entity.IsStargate ) Remove();
		Entity = (StargateBaseCl)entity;
		GroupSystem = groupsystem;
		Alternative = alternatemenu;
		CanDialGroups = candialg;
		GateClass = entity.GetClass();

		AlphaTime = CurTime(); // For the FadeIn/Out

		if ( Alternative )
		{
			SetCookieName( "StarGate.SControlePanel_Alt" );
			SetSize( 225, 210 );
			// --self:SetMinimumSize(225,210);
		}
		else
		{
			SetCookieName( "StarGate.SControlePanel" );
			SetSize( 700, 210 );
			SetMinimumSize( 700, 210 );

			Data.SizeW = GetCookie( "SG.Size.W", 700 );
			Data.SizeH = GetCookie( "SG.Size.H", 210 );
		}
		Data.PosX = GetCookie( "SG.Pos.X", 10 );
		Data.PosY = GetCookie( "SG.Pos.Y", 10 );

		VGUI = new Elements
		{
			TitleLabel = vgui.Create( "DLabel", this ),
			AddressPanel = (SAddressPanel)vgui.Create( "SAddressPanel", this ),
			AddressLabel = new[]
			{
				vgui.Create( "DLabel", this ),
				vgui.Create( "DLabel", this ), // Black background/Shadow
			},
			NameTextEntry = vgui.Create( "DTextEntry", this ),
			NameLabel = vgui.Create( "DLabel", this ),
			PrivateImage = vgui.Create( "DImage", this ),
			PrivateCheckbox = vgui.Create( "DCheckBoxLabel", this ),
		};

		blocked_allowed = true;
		if ( entity.GetNetworkedInt( "SG_BLOCK_ADDRESS" ) <= 0 || entity.GetNetworkedInt( "SG_BLOCK_ADDRESS" ) == 1 && GateClass != "stargate_universe" || GateClass == "stargate_supergate" )
		{
			blocked_allowed = false;
		}

		if ( blocked_allowed )
		{
			VGUI.BlockedCheckbox = vgui.Create( "DCheckBoxLabel", this );
		}

		var pos = new double[] { 133, 172, 160, 190 };
		if ( !blocked_allowed )
		{
			pos[1] = 165;
		}
		if ( GateClass == "stargate_supergate" )
		{
			pos = new double[] { 103, 129, 130 };
		}
		else if ( GroupSystem )
		{
			VGUI.LocaleCheckbox = vgui.Create( "DCheckBoxLabel", this );
		}
		else if ( GateClass != "stargate_universe" )
		{
			pos = new double[] { 103, 142, 130, 160 };
			if ( !blocked_allowed )
			{
				pos[1] = 136;
			}
			VGUI.GalaxyCheckbox = vgui.Create( "DCheckBoxLabel", this );
		}
		else if ( GateClass == "stargate_universe" )
		{
			pos = new double[] { 103, 136, 130, 145 };
			if ( !blocked_allowed )
			{
				pos = new double[] { 103, 129, 130 };
			}
		}

		if ( !Alternative )
		{
			VGUI.AddressSelect = (SAddressSelect)vgui.Create( "SAddressSelect", this );
			AddressSelect = VGUI.AddressSelect;
			VGUI.AddressSelectLabel = new[]
			{
				vgui.Create( "DLabel", this ),
				vgui.Create( "DLabel", this ), // Black background/Shadow
			};
		}

		// The topic of the whole frame
		VGUI.TitleLabel.SetText( SGLanguage.GetMessage( "stargate_vgui" ) );
		VGUI.TitleLabel.SetPos( 30, 7 );
		VGUI.TitleLabel.SetWide( 200 );

		//###### Set Address
		// The Topic of this section
		for ( var i = 1; i <= 2; i++ )
		{
			var mul = i - 1;
			VGUI.AddressLabel[i - 1].SetText( SGLanguage.GetMessage( "stargate_vgui_settings" ) );
			VGUI.AddressLabel[i - 1].SetWide( 150 );
			VGUI.AddressLabel[i - 1].SetPos( 30 - mul * 2, 35 - mul * 2 );
			VGUI.AddressLabel[i - 1].SetTextColor( new WireColor( 255 * mul, 255 * mul, 255 * mul, 255 ) );
		}

		// Our AddressPanel (Where we set Addresses with)
		VGUI.AddressPanel.SetPos( 30, 60 );
		VGUI.AddressPanel.OnAddressSet = ( e, address, group ) =>
		{
			if ( ( AlphaTime ?? 0 ) + 0.3 < CurTime() ) // Avoids the VGUI sending "SetGateAddress" everytime we open it!
			{
				if ( IsValid( e ) )
				{
					e.SetGateAddress( address );
					if ( group != null ) e.SetGateGroup( group );
				}
				if ( VGUI.AddressSelect != null )
				{
					timer.Remove( "_StarGate.RefreshAddressList" );
					timer.Create( "_StarGate.RefreshAddressList", 0.25, 1,
						() =>
						{
							if ( VGUI != null )
							{
								VGUI.AddressSelect.RefreshList( true );
							}
						}
					);
				}
			}
		};

		// Name Label
		VGUI.NameLabel.SetPos( 30, pos[0] );
		VGUI.NameLabel.SetText( SGLanguage.GetMessage( "stargate_vgui_name" ) );

		// Name TextEntry
		VGUI.NameTextEntry.SetPos( 75, pos[0] );
		VGUI.NameTextEntry.SetWide( 110 );
		VGUI.NameTextEntry.SetTooltip( SGLanguage.GetMessage( "stargate_vgui_nametip" ) );
		VGUI.NameTextEntry.SetAllowNonAsciiCharacters( true );
		VGUI.NameTextEntry.OnTextChanged = TextEntry =>
		{
			var s = TextEntry.GetValueString();
			var e = Entity;
			var search = VGUI.AddressSelect;
			// Do this within a timer to avoid constant calling of the concommand as soon as someont types in something
			timer.Remove( "_StarGate.SetNameTime" );
			timer.Create( "_StarGate.SetNameTime", 1, 1,
				() =>
				{
					if ( IsValid( e ) )
					{
						e.SetGateName( s );
					}
				}
			);
		};

		//###### Private
		// The Private Image
		VGUI.PrivateImage.SetPos( 30, pos[1] ); // 159, 165
		VGUI.PrivateImage.SetSize( 16, 16 );
		VGUI.PrivateImage.SetImage( Images["Shield"] );

		// The Private Checkbox
		VGUI.PrivateCheckbox.SetPos( 75, pos[2] );
		VGUI.PrivateCheckbox.SetText( SGLanguage.GetMessage( "stargate_vgui_private" ) );
		VGUI.PrivateCheckbox.SetWide( 110 );
		var tip = SGLanguage.GetMessage( "stargate_vgui_privatetip" );
		VGUI.PrivateCheckbox.SetTooltip( tip );
		VGUI.PrivateCheckbox.Label!.SetTooltip( tip ); // Workaround/Fix
		VGUI.PrivateCheckbox.Button!.ConVarChanged = CheckBox =>
		{
			var b = util.tobool( CheckBox.GetChecked() );
			if ( IsValid( Entity ) )
			{
				Entity.SetPrivate( b );
			}
		};

		if ( GateClass != "stargate_supergate" )
		{
			if ( GroupSystem )
			{
				// The Local Checkbox
				VGUI.LocaleCheckbox!.SetPos( 75, 175 );
				VGUI.LocaleCheckbox.SetWide( 110 );
				VGUI.LocaleCheckbox.SetText( SGLanguage.GetMessage( "stargate_vgui_locale" ) );
				var tip2 = SGLanguage.GetMessage( "stargate_vgui_localetip" );
				VGUI.LocaleCheckbox.SetTooltip( tip2 );
				VGUI.LocaleCheckbox.Label!.SetTooltip( tip2 ); // Workaround/Fix
				VGUI.LocaleCheckbox.Button!.ConVarChanged = CheckBox =>
				{
					if ( ( AlphaTime ?? 0 ) + 0.3 >= CurTime() ) return; // Avoids the VGUI sending "SetGateAddress" everytime we open it!
					var b = util.tobool( CheckBox.GetChecked() );
					if ( IsValid( Entity ) )
					{
						Entity.SetLocale( b );
						if ( VGUI.AddressSelect != null )
						{
							timer.Remove( "_StarGate.RefreshAddressList" );
							timer.Create( "_StarGate.RefreshAddressList", 0.25, 1,
								() =>
								{
									if ( VGUI != null )
									{
										VGUI.AddressSelect.UpdateLocalStage( b );
										VGUI.AddressSelect.RefreshList( true );
									}
								}
							);
						}
					}
				};
			}
			else if ( GateClass != "stargate_universe" )
			{
				VGUI.GalaxyCheckbox!.SetPos( 75, 145 );
				VGUI.GalaxyCheckbox.SetText( SGLanguage.GetMessage( "stargate_galaxy_vgui" ) );
				var tip2 = SGLanguage.GetMessage( "stargate_galaxy_vgui_tip" );
				VGUI.GalaxyCheckbox.SetTooltip( tip2 );
				VGUI.GalaxyCheckbox.SetWide( 110 );
				VGUI.GalaxyCheckbox.Label!.SetTooltip( tip2 ); // Workaround/Fix
				VGUI.GalaxyCheckbox.Button!.ConVarChanged = CheckBox =>
				{
					if ( ( AlphaTime ?? 0 ) + 0.3 >= CurTime() ) return; // Avoids the VGUI sending "SetGateAddress" everytime we open it!
					var b = util.tobool( CheckBox.GetChecked() );
					if ( IsValid( Entity ) )
					{
						Entity.SetGalaxy( b );
						if ( VGUI.AddressSelect != null )
						{
							timer.Remove( "_StarGate.RefreshAddressList" );
							timer.Create( "_StarGate.RefreshAddressList", 0.25, 1,
								() =>
								{
									if ( VGUI != null )
									{
										VGUI.AddressSelect.RefreshList( true );
									}
								}
							);
						}
					}
				};
			}
		}

		if ( blocked_allowed )
		{
			// The Blocked Checkbox
			VGUI.BlockedCheckbox!.SetPos( 75, pos[3] );
			VGUI.BlockedCheckbox.SetWide( 150 );
			VGUI.BlockedCheckbox.SetText( SGLanguage.GetMessage( "stargate_vgui_blocked" ) );
			var tip2 = SGLanguage.GetMessage( "stargate_vgui_blockedtip" );
			VGUI.BlockedCheckbox.SetTooltip( tip2 );
			VGUI.BlockedCheckbox.Label!.SetTooltip( tip2 ); // Workaround/Fix
			VGUI.BlockedCheckbox.Button!.ConVarChanged = CheckBox =>
			{
				var b = util.tobool( CheckBox.GetChecked() );
				if ( IsValid( Entity ) )
				{
					Entity.SetBlocked( b );
				}
			};
		}

		if ( !Alternative )
		{
			//###### Select Address
			// The topic
			for ( var i = 1; i <= 2; i++ )
			{
				var mul = i - 1;
				VGUI.AddressSelectLabel![i - 1].SetText( SGLanguage.GetMessage( "stargate_vgui_dial" ) );
				VGUI.AddressSelectLabel[i - 1].SetWide( 200 );
				VGUI.AddressSelectLabel[i - 1].SetPos( 250 - mul * 2, 35 - mul * 2 );
				VGUI.AddressSelectLabel[i - 1].SetTextColor( new WireColor( 255 * mul, 255 * mul, 255 * mul, 255 ) );
			}

			// Our AddressSelect Panel (Where we dial Addresses from)
			VGUI.AddressSelect!.SetPos( 250, 60 );
			VGUI.AddressSelect.OnDial = ( e, address, mode ) =>
			{
				if ( IsValid( e ) )
				{
					e!.DialGate( address, mode );
				}
				SetVisible( false );
			};
			VGUI.AddressSelect.OnAbort = e =>
			{
				if ( IsValid( e ) )
				{
					e!.AbortDialling();
				}
				SetVisible( false );
			};
		}

		RegisterHooks();
		LoadSettings();
	}

	//################# Load settings @ AlexALX
	public void LoadSettings()
	{
		if ( VGUI!.AddressSelect != null )
		{
			VGUI.AddressSelect.SetSettings( Entity, GroupSystem, CanDialGroups );
			VGUI.AddressSelect.LoadSettings();
		}
		VGUI.AddressPanel.SetSettings( Entity, GroupSystem );
		VGUI.AddressPanel.LoadSettings();
		VGUI.NameTextEntry.SetText( Entity.GetGateName() );
		VGUI.PrivateCheckbox.SetValue( Entity.GetPrivate() );
		if ( GateClass != "stargate_supergate" )
		{
			if ( GroupSystem )
			{
				VGUI.LocaleCheckbox!.SetValue( Entity.GetLocale() );
			}
			else if ( GateClass != "stargate_universe" )
			{
				VGUI.GalaxyCheckbox!.SetValue( Entity.GetGalaxy() );
			}
		}
		if ( blocked_allowed )
		{
			VGUI.BlockedCheckbox!.SetValue( Entity.GetBlocked() );
		}
	}

	//################# Register Hooks @aVoN, AlexALX
	public void RegisterHooks()
	{
		// This is necessary: Everytime we set this window visible, we will update the address panel and any other necessary object
		_SetVisible = SetVisibleFn ?? _SetVisible;
		SetVisibleFn = ( self, b ) =>
		{
			var s = (SControlePanelTable)self;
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
			var (x, y) = gui.MousePos();
			if ( x != ScrW() / 2 && y != ScrH() && x > 1 && y > 1 ) // Prevents some resnapping bugs
			{
				(Data.MouseX, Data.MouseY) = (x, y);
			}
			if ( VGUI!.AddressSelect != null ) Data.DialType = VGUI.AddressSelect.GetDialType();
			var (px, py) = GetPos();
			(Data.PosX, Data.PosY) = (px, py);
			_Think( self );
		};
		if ( PerformLayoutFn != null ) _PerformLayout = PerformLayoutFn;
		PerformLayoutFn = ( self, w, h ) =>
		{
			//####### Save Width/Heigth
			if ( VGUI!.AddressSelect != null ) VGUI.AddressSelect.SetSize( w - ( 250 + 10 ), h - ( 60 + 10 ) );
			(Data.SizeW, Data.SizeH) = (w, h);
			_PerformLayout( self, w, h );
		};
		// for new gmod
		MakePopup();
		if ( Alternative )
		{
			SetSizable( false );
		}
		else
		{
			SetSizable( true );
		}
		SetDeleteOnClose( false );
		SetTitle( "" );
		Logo = vgui.Create( "DImage", this );
		Logo.SetPos( 8, 10 );
		Logo.SetImage( "gui/cap_logo" );
		Logo.SetSize( 16, 16 );
	}

	/// <summary>VGUI:SetText(...) of the GUIMousePressed hook on an SControlePanel: the DFrame's own SetText (the title text of the frame).</summary>
	public override void SetText( string t ) => Text = t;
}

/// <summary>SControlePanelDHD (DFrame, a table.Copy of SControlePanel): the dial menu of DHDs, ships, the nox and the orlin gate.</summary>
public class SControlePanelDHD : SControlePanelTable
{
	//--local data = PANEL.Data; -- To store the mousepos accross sessions (And sync it with the main Panel)
	// local PANEL = table.Copy(PANEL);
	// PANEL.Data = {};
	static readonly SControlePanelData data = new();
	public override SControlePanelData Data => data;

	public Entity? LastEntity;
	public bool Orlin, Nox;
	public string? LastGroup;

	/// <summary>self.VGUI.</summary>
	public sealed class Elements
	{
		public Panel TitleLabel = null!;
		public SAddressSelect AddressSelect = null!;
		public Panel[] AddressSelectLabel = null!;
		public Panel? GroupLabel, GroupStatus, StatusImage;
		public DMultiChoice? GroupTextEntry;
	}
	public Elements? VGUI;
	/// <summary>self.OnAddressSet(e, group) of the orlin gate.</summary>
	public Action<StargateBaseCl, string>? OnAddressSet;
	/// <summary>self.OnTextChanged(TextEntry): nil unless someone sets it (the address text entry is passed on).</summary>
	public new Action<Panel>? OnTextChanged;

	//################# Init @aVoN
	public override void Init()
	{
		base.Init(); // vgui.Create of a "DFrame" based panel: DFrame's Init ran first
		SetPos( 10, 10 ); // No Center because I'm planing making it able to dial a DHD by just clicking with the mouse on it
		// --self:Center();
	}

	//################# Set settings aka init panel @ AlexALX
	public void SetSettings( Entity entity, bool groupsystem, bool candialg, bool nox = false, bool orlin = false )
	{
		SetSize( 440, 160 );
		SetMinimumSize( 440, 160 );

		SetCookieName( "StarGate.SControlePanelDHD" );

		Data.SizeW = GetCookie( "SG.Size.W", 440 );
		Data.SizeH = GetCookie( "SG.Size.H", 160 );
		Data.PosX = GetCookie( "SG.Pos.X", 10 );
		Data.PosY = GetCookie( "SG.Pos.Y", 10 );

		AlphaTime = CurTime();
		LastEntity = null;
		// Keyboard/Mouse behaviour
		Entity = (StargateBaseCl)entity;
		GroupSystem = groupsystem;
		CanDialGroups = candialg;
		Orlin = orlin;
		Nox = nox;
		// VGUI Elements
		VGUI = new Elements
		{
			TitleLabel = vgui.Create( "DLabel", this ),
			AddressSelect = (SAddressSelect)vgui.Create( "SAddressSelect", this ),
			AddressSelectLabel = new[]
			{
				vgui.Create( "DLabel", this ),
				vgui.Create( "DLabel", this ), // Black background/Shadow
			},
		};
		AddressSelect = VGUI.AddressSelect;

		if ( Orlin )
		{
			VGUI.GroupLabel = vgui.Create( "DLabel", this );
			VGUI.GroupTextEntry = (DMultiChoice)vgui.Create( "DMultiChoice", this );
			VGUI.GroupStatus = vgui.Create( "DLabel", this );
			VGUI.StatusImage = vgui.Create( "DImage", this );

			// Group
			VGUI.GroupLabel.SetText( SGLanguage.GetMessage( "stargate_vgui_group" ) );
			VGUI.GroupStatus.SetText( "" );

			var grouppos = 145;
			// The Description above the TextEntry
			VGUI.GroupLabel.SetPos( grouppos, 35 );

			// The Group TextEntry
			VGUI.GroupTextEntry.SetPos( grouppos + 45, 35 );
			VGUI.GroupTextEntry.SetSize( 35, VGUI.GroupTextEntry.GetTall() );
			VGUI.GroupTextEntry.SetTooltip( SGLanguage.GetMessage( "stargate_vgui_grptip" ) );
			//This function restricts the letters you can enter to a valid address
			VGUI.GroupTextEntry.TextEntry.OnTextChanged = TextEntry =>
			{
				var text = TextEntry.GetValueString();
				if ( text != LastGroup )
				{
					var pos = TextEntry.GetCaretPos();
					var len = text.Length;
					var letters = StargateMenus.TrimExplodeChars( StargateMenus.gsub( text.ToUpperInvariant(), "[^0-9A-Z@]" ) ); // Upper, remove invalid chars and split!
					text = ""; // Wipe
					foreach ( var v in letters )
					{
						if ( !StargateMenus.find( text, v ) )
						{
							text = text + v;
						}
					}
					text = StargateMenus.sub( text, 2 );
					LastGroup = text;
					TextEntry.SetText( text );
					TextEntry.SetCaretPos( (int)Math.Clamp( pos - ( len - letters.Length ), 0, text.Length ) ); // Reset the caretpos!
					SetStatus( text );
				}
			};

			VGUI.GroupTextEntry.OnSelect = ( panel, index, value, data ) =>
			{
				var text = data ?? "";
				if ( text != LastGroup )
				{
					var pos = panel.TextEntry.GetCaretPos();
					var len = text.Length;
					var letters = StargateMenus.TrimExplodeChars( StargateMenus.gsub( text.ToUpperInvariant(), "[^0-9A-Z@]" ) ); // Upper, remove invalid chars and split!
					text = StargateMenus.sub( text, 2 );
					LastGroup = text;
					panel.TextEntry.SetText( text );
					panel.TextEntry.SetCaretPos( (int)Math.Clamp( pos - ( len - letters.Length ), 0, text.Length ) ); // Reset the caretpos!
					SetStatus( text );
				}
				else
				{
					panel.TextEntry.SetText( text );
				}
			};

			VGUI.GroupTextEntry.AddChoice( SGLanguage.GetMessage( "stargate_vgui_grp1" ), "M@" );
			VGUI.GroupTextEntry.AddChoice( SGLanguage.GetMessage( "stargate_vgui_grp2" ), "P@" );
			VGUI.GroupTextEntry.AddChoice( SGLanguage.GetMessage( "stargate_vgui_grp3" ), "I@" );
			VGUI.GroupTextEntry.AddChoice( SGLanguage.GetMessage( "stargate_vgui_grp8" ), "OT" );
			VGUI.GroupTextEntry.AddChoice( SGLanguage.GetMessage( "stargate_vgui_grp4" ), "O@" );
			if ( StargateVguiInit.SG_CUSTOM_GROUPS != null )
			{
				foreach ( var (g, d) in StargateVguiInit.SG_CUSTOM_GROUPS )
				{
					VGUI.GroupTextEntry.AddChoice( (string)d[0]!, g );
				}
			}

			// Status Label
			VGUI.StatusImage.SetPos( grouppos + 85, 35 );
			VGUI.StatusImage.SetSize( 16, 16 );
			VGUI.GroupStatus.SetPos( grouppos + 105, 35 );
			VGUI.GroupStatus.SetWide( 200 );

			// Our AddressPanel (Where we set Addresses with)
			OnAddressSet = ( e, group ) =>
			{
				if ( ( AlphaTime ?? 0 ) + 0.3 < CurTime() ) // Avoids the VGUI sending "SetGateAddress" everytime we open it!
				{
					e.SetGateGroup( group );
					timer.Remove( "_StarGate.RefreshAddressList" );
					timer.Create( "_StarGate.RefreshAddressList", 0.25, 1,
						() =>
						{
							if ( VGUI != null )
							{
								VGUI.AddressSelect.RefreshList( true );
							}
						}
					);
				}
			};
		}

		// The topic of the whole frame
		VGUI.TitleLabel.SetText( SGLanguage.GetMessage( "stargate_vgui" ) );
		VGUI.TitleLabel.SetPos( 30, 7 );
		VGUI.TitleLabel.SetWide( 200 );
		//###### Select Address
		// The topic
		for ( var i = 1; i <= 2; i++ )
		{
			var mul = i - 1;
			VGUI.AddressSelectLabel[i - 1].SetText( SGLanguage.GetMessage( "stargate_vgui_dial" ) );
			VGUI.AddressSelectLabel[i - 1].SetWide( 200 );
			VGUI.AddressSelectLabel[i - 1].SetPos( 10 - mul * 2, 35 - mul * 2 );
			VGUI.AddressSelectLabel[i - 1].SetTextColor( new WireColor( 255 * mul, 255 * mul, 255 * mul, 255 ) );
		}
		// Our AddressSelect Panel (Where we dial Addresses from)
		VGUI.AddressSelect.SetPos( 10, 60 );
		VGUI.AddressSelect.OnDial = ( e, address, mode ) =>
		{
			if ( IsValid( e ) )
			{
				e!.DialGate( address, mode, Nox );
			}
			SetVisible( false );
		};
		VGUI.AddressSelect.OnAbort = e =>
		{
			if ( IsValid( e ) )
			{
				e!.AbortDialling();
			}
			SetVisible( false );
		};
		VGUI.AddressSelect.OnTextChanged = AddressSelect =>
		{
			if ( OnTextChanged != null ) OnTextChanged( AddressSelect );
		};
		// This is necessary: Everytime we set this window visible, we will update the address panel and any other necessary object
		RegisterHooks();
		LoadSettings();
	}

	public void RegisterHooks()
	{
		// This is necessary: Everytime we set this window visible, we will update the address panel and any other necessary object
		_SetVisible = SetVisibleFn ?? _SetVisible;
		SetVisibleFn = ( self, b ) =>
		{
			var s = (SControlePanelTable)self;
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
			var (x, y) = gui.MousePos();
			if ( x != ScrW() / 2 && y != ScrH() && x > 1 && y > 1 ) // Prevents some resnapping bugs
			{
				(Data.MouseX, Data.MouseY) = (x, y);
			}
			if ( VGUI!.AddressSelect != null ) Data.DialType = VGUI.AddressSelect.GetDialType();
			var (px, py) = GetPos();
			(Data.PosX, Data.PosY) = (px, py);
			_Think( self );
		};
		if ( PerformLayoutFn != null ) _PerformLayout = PerformLayoutFn;
		PerformLayoutFn = ( self, w, h ) =>
		{
			//####### Save Width/Heigth
			VGUI!.AddressSelect.SetSize( w - 20, h - ( 60 + 10 ) );
			(Data.SizeW, Data.SizeH) = (w, h);
			_PerformLayout( self, w, h ); // self._PerformLayout(self): w and h are nil, DFrame:PerformLayout takes none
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

	//################# Sets a value to the address field @aVoN
	public override void SetText( string text )
	{
		VGUI!.AddressSelect.SetText( text );
	}

	public void SetTextOrlin( string? text )
	{
		var g = ( text ?? "" ).ToUpperInvariant();
		VGUI!.GroupTextEntry!.TextEntry.SetText( g );
		LastGroup = g;
		SetStatus( g, true );
	}

	//################# Gets an address @aVoN
	public string GetValueText()
	{
		return VGUI!.AddressSelect.GetValueText();
	}

	//################# To what Entity to we belong to? @aVoN
	public void LoadSettings()
	{
		if ( Orlin )
		{
			SetTextOrlin( Entity.GetGateGroup() );
		}
		VGUI!.AddressSelect.SetSettings( Entity, GroupSystem, CanDialGroups, Nox || Entity.GetClass() == "stargate_orlin" );
		VGUI.AddressSelect.LoadSettings();
	}

	//################# Sets the status (Valid/Invalid/Already Exists) @aVoN
	public void SetStatus( string? g, bool no_message = false )
	{
		g = ( g ?? "" ).ToUpperInvariant();
		if ( g.Length == 2 )
		{
			VGUI!.StatusImage!.SetImage( Images["Valid"] );
			if ( !no_message ) surface.PlaySound( Sounds["Info"] );
			if ( OnAddressSet != null ) OnAddressSet( Entity, g.ToUpperInvariant() ); // SET THE GROUP!
			if ( g == "M@" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp1" ) );
			}
			else if ( g == "P@" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp2" ) );
			}
			else if ( g == "I@" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp3" ) );
			}
			else if ( g == "OT" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp8" ) );
			}
			else if ( g == "O@" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp4" ) );
			}
			else if ( StargateVguiInit.SG_CUSTOM_GROUPS != null && StargateVguiInit.SG_CUSTOM_GROUPS.TryGetValue( g, out var cg ) )
			{
				VGUI.GroupStatus!.SetText( (string)cg[0]! );
			}
			else
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grpc" ) );
			}
		}
		else
		{
			// Typing address!
			VGUI!.StatusImage!.SetImage( Images["Editing"] );
			if ( g == "M@" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp1" ) );
			}
			else if ( g == "P@" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp2" ) );
			}
			else if ( g == "I@" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp3" ) );
			}
			else if ( g == "OT" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp8" ) );
			}
			else if ( g == "O@" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp4" ) );
			}
			else if ( StargateVguiInit.SG_CUSTOM_GROUPS != null && StargateVguiInit.SG_CUSTOM_GROUPS.TryGetValue( g, out var cg ) )
			{
				VGUI.GroupStatus!.SetText( (string)cg[0]! );
			}
			else if ( g.Length == 2 )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grpc" ) );
			}
			else
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_edit" ) );
			}
		}
	}
}

//##################################
//###### saddresspanel.lua
//##################################

/// <summary>SAddressPanel (Panel): the address (and group / type) of the gate, with the status and the fading message.</summary>
public class SAddressPanel : Panel
{
	// Gmod.IsValid(ent): Panel.IsValid() hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );
	static Dictionary<string, object?[]>? SG_CUSTOM_GROUPS => StargateVguiInit.SG_CUSTOM_GROUPS;
	static Dictionary<string, object?[]>? SG_CUSTOM_TYPES => StargateVguiInit.SG_CUSTOM_TYPES;
	static bool find( string s, string? p ) => StargateMenus.find( s, p );
	static string gsub( string s, string p ) => StargateMenus.gsub( s, p );
	static string[] TrimExplode( string s ) => StargateMenus.TrimExplodeChars( s );
	static string sub( string s, int n ) => StargateMenus.sub( s, n );
	static string? at( string[] t, int i ) => StargateMenus.at( t, i );

	public static readonly Dictionary<string, string> Images = new()
	{
		["Valid"] = "icon16/accept.png",
		["Invalid"] = "icon16/cancel.png",
		["Editing"] = "icon16/table_edit.png",
		["Warning"] = "icon16/error.png",
		["Info"] = "icon16/information.png",
	};
	public static readonly Dictionary<string, string> Sounds = new()
	{
		["Warning"] = Sound( "buttons/button2.wav" ),
		["Info"] = Sound( "buttons/button9.wav" ),
	};

	/// <summary>self.VGUI.</summary>
	public sealed class Elements
	{
		public Panel AddressLabel = null!, AddressTextEntry = null!, StatusLabel = null!, StatusImage = null!, MessageImage = null!, MessageLabel = null!;
		public Panel? GroupLabel, GroupStatus;
		public DMultiChoice? GroupTextEntry;
	}
	public Elements VGUI = null!;
	public new StargateBaseCl Entity = null!;
	/// <summary>self.Class: the class of the gate (Panel.Class is the Derma class).</summary>
	public string GateClass = "";
	public bool GroupSystem, IsSuper, IsSGU, GroupAllowed;
	public double PaintPos;
	public string Symbols = "";
	public string? LastAddress, LastGroup;
	public string? Message;
	public bool MessageShow;
	public double MessageCreated;
	/// <summary>self.OnAddressSet(entity, address, group): group is nil for the gates without the group system.</summary>
	public Action<StargateBaseCl, string, string?>? OnAddressSet;

	public override void Init()
	{
		SetSize( 200, 80 );
	}

	public void SetSettings( StargateBaseCl entity, bool groupsystem )
	{
		// Create the Address Field
		VGUI = new Elements
		{
			AddressLabel = vgui.Create( "DLabel", this ),
			AddressTextEntry = vgui.Create( "DTextEntry", this ),
			StatusLabel = vgui.Create( "DLabel", this ),
			StatusImage = vgui.Create( "DImage", this ),
			MessageImage = vgui.Create( "DImage", this ),
			MessageLabel = vgui.Create( "DLabel", this ),
		};

		VGUI.AddressLabel.SetText( SGLanguage.GetMessage( "stargate_vgui_address" ) );
		VGUI.StatusLabel.SetText( "" );
		VGUI.MessageLabel.SetText( "" );
		Entity = entity;
		GateClass = entity.GetClass();
		GroupSystem = groupsystem;
		IsSuper = GateClass == "stargate_supergate";
		IsSGU = GateClass == "stargate_universe";
		GroupAllowed = !IsSuper && GroupSystem;
		PaintPos = 21;

		if ( GroupAllowed )
		{
			PaintPos = 51;
			VGUI.GroupLabel = vgui.Create( "DLabel", this );
			VGUI.GroupTextEntry = (DMultiChoice)vgui.Create( "DMultiChoice", this );
			VGUI.GroupStatus = vgui.Create( "DLabel", this );

			if ( IsSGU )
			{
				VGUI.GroupLabel.SetText( SGLanguage.GetMessage( "stargate_vgui_type" ) );
			}
			else
			{
				VGUI.GroupLabel.SetText( SGLanguage.GetMessage( "stargate_vgui_group" ) );
			}
			VGUI.GroupStatus.SetText( "" );
		}

		Symbols = "[^0-9A-Z@]";
		if ( !IsSuper && !GroupSystem )
		{
			Symbols = "[^1-9A-Z]";
		}

		//####### Apply Sizes...
		// The Description above the TextEntry
		VGUI.AddressLabel.SetPos( 0, 0 );

		// The Address TextEntry
		VGUI.AddressTextEntry.SetPos( 45, 0 );
		VGUI.AddressTextEntry.SetSize( 60, VGUI.AddressTextEntry.GetTall() );
		if ( GroupSystem || IsSuper )
		{
			VGUI.AddressTextEntry.SetTooltip( SGLanguage.GetMessage( "stargate_vgui_adrtip" ) );
		}
		else
		{
			VGUI.AddressTextEntry.SetTooltip( SGLanguage.GetMessage( "stargate_galaxy_vgui_adrtip" ) );
		}
		//This function restricts the letters you can enter to a valid address
		if ( GroupAllowed )
		{
			if ( IsSGU )
			{
				VGUI.AddressTextEntry.OnTextChanged = TextEntry =>
				{
					var text = TextEntry.GetValueString();
					var group = VGUI.GroupTextEntry!.TextEntry.GetValueString();
					if ( text != LastAddress )
					{
						var pos = TextEntry.GetCaretPos();
						var len = text.Length;
						var letters = TrimExplode( gsub( text.ToUpperInvariant(), "[^0-9A-Z@]" ) ); // Upper, remove invalid chars and split!
						var lettersg = TrimExplode( gsub( group.ToUpperInvariant(), "[^0-9A-Z@#]" ) ); // Upper, remove invalid chars and split!
						text = ""; // Wipe
						var add = true;
						foreach ( var v in letters )
						{
							if ( lettersg.Length >= 1 && find( v, at( lettersg, 1 ) ) || lettersg.Length >= 2 && find( v, at( lettersg, 2 ) ) || lettersg.Length == 3 && find( v, at( lettersg, 3 ) ) )
							{
								add = false;
							}
							if ( !find( text, v ) && ( lettersg.Length == 0 || add ) )
							{
								text = text + v;
							}
						}
						text = sub( text, 6 );
						LastAddress = text;
						TextEntry.SetText( text );
						TextEntry.SetCaretPos( (int)Math.Clamp( pos - ( len - letters.Length ), 0, text.Length ) ); // Reset the caretpos!
						SetStatusSGU( text, group );
					}
				};
			}
			else
			{
				VGUI.AddressTextEntry.OnTextChanged = TextEntry =>
				{
					var text = TextEntry.GetValueString();
					var group = VGUI.GroupTextEntry!.TextEntry.GetValueString();
					if ( text != LastAddress )
					{
						var pos = TextEntry.GetCaretPos();
						var len = text.Length;
						var letters = TrimExplode( gsub( text.ToUpperInvariant(), "[^0-9A-Z@]" ) ); // Upper, remove invalid chars and split!
						var lettersg = TrimExplode( gsub( group.ToUpperInvariant(), "[^0-9A-Z@]" ) ); // Upper, remove invalid chars and split!
						text = ""; // Wipe
						var add = true;
						foreach ( var v in letters )
						{
							if ( lettersg.Length >= 1 && find( v, at( lettersg, 1 ) ) || lettersg.Length >= 2 && find( v, at( lettersg, 2 ) ) )
							{
								add = false;
							}
							if ( !find( text, v ) && ( lettersg.Length == 0 || add ) )
							{
								text = text + v;
							}
						}
						text = sub( text, 6 );
						LastAddress = text;
						TextEntry.SetText( text );
						TextEntry.SetCaretPos( (int)Math.Clamp( pos - ( len - letters.Length ), 0, text.Length ) ); // Reset the caretpos!
						SetStatusGroup( text, group );
					}
				};
			}
		}
		else
		{
			VGUI.AddressTextEntry.OnTextChanged = TextEntry =>
			{
				var text = TextEntry.GetValueString();
				if ( text != LastAddress )
				{
					var pos = TextEntry.GetCaretPos();
					var len = text.Length;
					var letters = TrimExplode( gsub( text.ToUpperInvariant(), Symbols ) ); // Upper, remove invalid chars and split!
					text = ""; // Wipe
					foreach ( var v in letters )
					{
						if ( !find( text, v ) )
						{
							text = text + v;
						}
					}
					text = sub( text, 6 );
					LastAddress = text;
					TextEntry.SetText( text );
					TextEntry.SetCaretPos( (int)Math.Clamp( pos - ( len - letters.Length ), 0, text.Length ) ); // Reset the caretpos!
					SetStatus( text );
				}
			};
		}

		if ( GroupAllowed )
		{
			// The Description above the TextEntry
			VGUI.GroupLabel!.SetPos( 0, 30 );
			if ( IsSGU )
			{
				// The Group TextEntry
				VGUI.GroupTextEntry!.SetPos( 45, 30 );
				VGUI.GroupTextEntry.SetSize( 42, VGUI.GroupTextEntry.GetTall() );
				VGUI.GroupTextEntry.TextEntry.SetTooltip( SGLanguage.GetMessage( "stargate_vgui_typetip" ) );
				//This function restricts the letters you can enter to a valid address
				VGUI.GroupTextEntry.TextEntry.OnTextChanged = TextEntry =>
				{
					var text = TextEntry.GetValueString();
					var address = VGUI.AddressTextEntry.GetValueString();
					if ( text != LastGroup )
					{
						var pos = TextEntry.GetCaretPos();
						var len = text.Length;
						var lettersa = TrimExplode( gsub( address.ToUpperInvariant(), "[^0-9A-Z@]" ) ); // Upper, remove invalid chars and split!
						var letters = TrimExplode( gsub( text.ToUpperInvariant(), "[^0-9A-Z@#]" ) ); // Upper, remove invalid chars and split!
						text = ""; // Wipe
						var add1 = true;
						var add2 = true;
						var add3 = true;
						foreach ( var v in lettersa )
						{
							if ( letters.Length >= 1 && find( v, at( letters, 1 ) ) )
							{
								add1 = false;
							}
							if ( letters.Length >= 2 && find( v, at( letters, 2 ) ) )
							{
								add2 = false;
							}
							if ( letters.Length == 3 && find( v, at( letters, 3 ) ) )
							{
								add3 = false;
							}
						}
						if ( at( letters, 1 ) == "#" ) add1 = false;
						if ( at( letters, 2 ) == "#" ) add2 = false;
						var i = 1;
						foreach ( var v in letters )
						{
							if ( ( add1 && i == 1 || add2 && i == 2 || add3 && i == 3 ) && !find( text, v ) )
							{
								text = text + v;
							}
							i = i + 1;
						}
						text = sub( text, 3 );
						LastGroup = text;
						TextEntry.SetText( text );
						TextEntry.SetCaretPos( (int)Math.Clamp( pos - ( len - letters.Length ), 0, text.Length ) ); // Reset the caretpos!
						SetStatusSGU( address, text, false, "", true );
					}
				};

				VGUI.GroupTextEntry.OnSelect = ( panel, index, value, data ) =>
				{
					var text = data!;
					var address = VGUI.AddressTextEntry.GetValueString();
					if ( text != LastGroup )
					{
						var pos = panel.TextEntry.GetCaretPos();
						var len = text.Length;
						var lettersa = TrimExplode( gsub( address.ToUpperInvariant(), "[^0-9A-Z@]" ) ); // Upper, remove invalid chars and split!
						var letters = TrimExplode( gsub( text.ToUpperInvariant(), "[^0-9A-Z@#]" ) ); // Upper, remove invalid chars and split!
						var add1 = true;
						var add2 = true;
						var add3 = true;
						foreach ( var v in lettersa )
						{
							if ( letters.Length >= 1 && find( v, at( letters, 1 ) ) )
							{
								add1 = false;
							}
							if ( letters.Length >= 2 && find( v, at( letters, 2 ) ) )
							{
								add2 = false;
							}
							if ( letters.Length == 3 && find( v, at( letters, 3 ) ) )
							{
								add3 = false;
							}
						}
						text = sub( text, 3 );
						LastGroup = text;
						panel.TextEntry.SetText( text );
						panel.TextEntry.SetCaretPos( (int)Math.Clamp( pos - ( len - letters.Length ), 0, text.Length ) ); // Reset the caretpos!
						if ( !add1 && !add2 && !add3 )
						{
							SetStatusSGU( address, text, false, text );
						}
						else if ( !add1 && !add2 )
						{
							SetStatusSGU( address, text, false, at( letters, 1 ) + at( letters, 2 ) );
						}
						else if ( !add1 && !add3 )
						{
							SetStatusSGU( address, text, false, at( letters, 1 ) + at( letters, 3 ) );
						}
						else if ( !add2 && !add3 )
						{
							SetStatusSGU( address, text, false, at( letters, 2 ) + at( letters, 3 ) );
						}
						else if ( !add1 )
						{
							SetStatusSGU( address, text, false, at( letters, 1 ) );
						}
						else if ( !add2 )
						{
							SetStatusSGU( address, text, false, at( letters, 2 ) );
						}
						else if ( !add3 )
						{
							SetStatusSGU( address, text, false, at( letters, 3 ) );
						}
						else
						{
							SetStatusSGU( address, text, false, "", true );
						}
					}
					else
					{
						panel.TextEntry.SetText( text );
					}
				};

				VGUI.GroupTextEntry.AddChoice( SGLanguage.GetMessage( "stargate_vgui_grp5" ), "U@#" );
				VGUI.GroupTextEntry.AddChoice( SGLanguage.GetMessage( "stargate_vgui_grp6" ), "SGI" );
				VGUI.GroupTextEntry.AddChoice( SGLanguage.GetMessage( "stargate_vgui_grp7" ), "DST" );
				if ( SG_CUSTOM_TYPES != null )
				{
					foreach ( var (g, d) in SG_CUSTOM_TYPES )
					{
						VGUI.GroupTextEntry.AddChoice( (string)d[0]!, g );
					}
				}

				VGUI.GroupStatus!.SetPos( 92, 30 );
				VGUI.GroupStatus.SetWide( 200 );
			}
			else
			{
				// The Group TextEntry
				VGUI.GroupTextEntry!.SetPos( 45, 30 );
				VGUI.GroupTextEntry.SetSize( 35, VGUI.GroupTextEntry.GetTall() );
				VGUI.GroupTextEntry.TextEntry.SetTooltip( SGLanguage.GetMessage( "stargate_vgui_grptip" ) );
				//This function restricts the letters you can enter to a valid address
				VGUI.GroupTextEntry.TextEntry.OnTextChanged = TextEntry =>
				{
					var text = TextEntry.GetValueString();
					var address = VGUI.AddressTextEntry.GetValueString();
					if ( text != LastGroup )
					{
						var pos = TextEntry.GetCaretPos();
						var len = text.Length;
						var lettersa = TrimExplode( gsub( address.ToUpperInvariant(), "[^0-9A-Z@]" ) ); // Upper, remove invalid chars and split!
						var letters = TrimExplode( gsub( text.ToUpperInvariant(), "[^0-9A-Z@]" ) ); // Upper, remove invalid chars and split!
						text = ""; // Wipe
						var add1 = true;
						var add2 = true;
						foreach ( var v in lettersa )
						{
							if ( letters.Length >= 1 && find( v, at( letters, 1 ) ) )
							{
								add1 = false;
							}
							if ( letters.Length >= 2 && find( v, at( letters, 2 ) ) )
							{
								add2 = false;
							}
						}
						var i = 1;
						foreach ( var v in letters )
						{
							if ( ( add1 && i == 1 || add2 && i == 2 ) && !find( text, v ) )
							{
								text = text + v;
							}
							i = i + 1;
						}
						text = sub( text, 2 );
						LastGroup = text;
						TextEntry.SetText( text );
						TextEntry.SetCaretPos( (int)Math.Clamp( pos - ( len - letters.Length ), 0, text.Length ) ); // Reset the caretpos!
						SetStatusGroup( address, text, false, "", true );
					}
				};

				VGUI.GroupTextEntry.OnSelect = ( panel, index, value, data ) =>
				{
					var text = data!;
					var address = VGUI.AddressTextEntry.GetValueString();
					if ( text != LastGroup )
					{
						var pos = panel.TextEntry.GetCaretPos();
						var len = text.Length;
						var lettersa = TrimExplode( gsub( address.ToUpperInvariant(), "[^0-9A-Z@]" ) ); // Upper, remove invalid chars and split!
						var letters = TrimExplode( gsub( text.ToUpperInvariant(), "[^0-9A-Z@]" ) ); // Upper, remove invalid chars and split!
						var add1 = true;
						var add2 = true;
						foreach ( var v in lettersa )
						{
							if ( letters.Length >= 1 && find( v, at( letters, 1 ) ) )
							{
								add1 = false;
							}
							if ( letters.Length >= 2 && find( v, at( letters, 2 ) ) )
							{
								add2 = false;
							}
						}
						text = sub( text, 2 );
						LastGroup = text;
						panel.TextEntry.SetText( text );
						panel.TextEntry.SetCaretPos( (int)Math.Clamp( pos - ( len - letters.Length ), 0, text.Length ) ); // Reset the caretpos!
						if ( !add1 && !add2 )
						{
							SetStatusGroup( address, text, false, text );
						}
						else if ( !add1 )
						{
							SetStatusGroup( address, text, false, at( letters, 1 ) );
						}
						else if ( !add2 )
						{
							SetStatusGroup( address, text, false, at( letters, 2 ) );
						}
						else
						{
							SetStatusGroup( address, text, false, "", true );
						}
					}
					else
					{
						panel.TextEntry.SetText( text );
					}
				};

				VGUI.GroupTextEntry.AddChoice( SGLanguage.GetMessage( "stargate_vgui_grp1" ), "M@" );
				VGUI.GroupTextEntry.AddChoice( SGLanguage.GetMessage( "stargate_vgui_grp2" ), "P@" );
				VGUI.GroupTextEntry.AddChoice( SGLanguage.GetMessage( "stargate_vgui_grp3" ), "I@" );
				VGUI.GroupTextEntry.AddChoice( SGLanguage.GetMessage( "stargate_vgui_grp8" ), "OT" );
				VGUI.GroupTextEntry.AddChoice( SGLanguage.GetMessage( "stargate_vgui_grp4" ), "O@" );
				if ( SG_CUSTOM_GROUPS != null )
				{
					foreach ( var (g, d) in SG_CUSTOM_GROUPS )
					{
						VGUI.GroupTextEntry.AddChoice( (string)d[0]!, g );
					}
				}

				VGUI.GroupStatus!.SetPos( 85, 30 );
				VGUI.GroupStatus.SetWide( 200 );
			}
		}

		// Status Label
		VGUI.StatusImage.SetPos( 110, 3 );
		VGUI.StatusImage.SetSize( 16, 16 );
		VGUI.StatusLabel.SetPos( 130, 0 );
		VGUI.StatusLabel.SetWide( 200 );

		// Message (What went wrong?)
		if ( GroupAllowed )
		{
			VGUI.MessageImage.SetPos( 2, 52 );
			VGUI.MessageImage.SetSize( 16, 16 );
			VGUI.MessageLabel.SetPos( 22, 50 );
			VGUI.MessageLabel.SetWide( 200 );
		}
		else
		{
			VGUI.MessageImage.SetPos( 2, 23 );
			VGUI.MessageImage.SetSize( 16, 16 );
			VGUI.MessageLabel.SetPos( 22, 21 );
			VGUI.MessageLabel.SetWide( 200 );
		}
		//PANEL_RegisterHooks(self);
	}

	//################# Draw the fading info box @aVoN
	public override bool PaintPanel( double pw, double ph )
	{
		// The box around our notify message
		if ( Message != null )
		{
			// Fade in/out
			var alpha = Math.Clamp( MessageCreated + 1 - CurTime(), 0, 1 );
			if ( MessageShow ) alpha = 1 - alpha;
			if ( alpha > 0 )
			{
				surface.SetFont( "Default" );
				var (w, h) = surface.GetTextSize( Message ?? "" );
				draw.RoundedBox( 8, 0, PaintPos, w + 25, 20, new WireColor( 16, 16, 16, 160 * alpha ) );
				VGUI.MessageLabel.SetAlpha( 255 * alpha );
				VGUI.MessageImage.SetAlpha( 255 * alpha );
			}
		}
		return true;
	}

	//################# Get every valid gates by AlexALX
	public List<Dictionary<string, object?>> GetGates()
	{
		var gates = new List<Dictionary<string, object?>>();
		foreach ( var v in StargateMenus.StarGate_GetAll.Values )
		{
			// v.groupgate is the number of net.ReadBit: 0 is true in Lua as well
			if ( IsSuper && (string?)v["class"] == "stargate_supergate" || !IsSuper && v["groupgate"] != null )
			{
				gates.Add( v );
			}
		}
		return gates;
	}

	//################# Setting text on this panel will set the text on the TextEntry instead @aVoN
	public void SetText( string? s, string? g )
	{
		s = ( s ?? "" ).ToUpperInvariant();
		VGUI.AddressTextEntry.SetText( s );
		LastAddress = s;
		if ( GroupAllowed )
		{
			g = ( g ?? "" ).ToUpperInvariant();
			VGUI.GroupTextEntry!.TextEntry.SetText( g );
			LastGroup = g;
			if ( IsSGU )
			{
				SetStatusSGU( s, g, true );
			}
			else
			{
				SetStatusGroup( s, g, true );
			}
		}
		else
		{
			SetStatus( s, true );
		}
	}


	//################# Sets the status (Valid/Invalid/Already Exists) @aVoN
	public void SetStatus( string? s, bool no_message = false )
	{
		s = ( s ?? "" ).ToUpperInvariant();
		var len = s.Length;
		if ( len == 6 )
		{
			var letters = TrimExplode( s );
			var valid = true;
			var set = true;
			foreach ( var v in GetGates() )
			{
				var address = (string)v["address"]!;
				if ( find( address, at( letters, 1 ) ) &&
					find( address, at( letters, 2 ) ) &&
					find( address, at( letters, 3 ) ) &&
					find( address, at( letters, 4 ) ) &&
					find( address, at( letters, 5 ) ) &&
					find( address, at( letters, 6 ) ) )
				{
					if ( Convert.ToInt32( v["ent"] ) == Entity.EntIndex() ) // We have entered the same/similar address we had before - So we haven't changed anything
					{
						set = false;
						break;
					}
					else
					{
						valid = false;
						break;
					}
				}
			}
			// Valid address?
			if ( valid )
			{
				VGUI.StatusImage.SetImage( Images["Valid"] );
				VGUI.StatusLabel.SetText( SGLanguage.GetMessage( "stargate_vgui_valid" ) );
				if ( !no_message )
				{
					// Have we set the address or is it the old from before?
					if ( set )
					{
						ShowMessage( SGLanguage.GetMessage( "stargate_vgui_valid2" ), "Info" );
					}
					else
					{
						ShowMessage( SGLanguage.GetMessage( "stargate_vgui_valid3", s ), "Info", true );
					}
				}
				if ( OnAddressSet != null ) OnAddressSet( Entity, s.ToUpperInvariant(), null ); // SET THE ADDRESS!
			}
			else
			{
				// INVALID!
				VGUI.StatusImage.SetImage( Images["Invalid"] );
				VGUI.StatusLabel.SetText( SGLanguage.GetMessage( "stargate_vgui_invalid" ) );
				ShowMessage( SGLanguage.GetMessage( "stargate_vgui_adrexs" ), "Warning" );
			}
		}
		else if ( len == 0 )
		{
			// Cleared this gate's address
			VGUI.StatusImage.SetImage( "null" );
			VGUI.StatusLabel.SetText( "" );
			if ( !no_message ) ShowMessage( SGLanguage.GetMessage( "stargate_vgui_adrclr" ), "Info" );
			if ( OnAddressSet != null ) OnAddressSet( Entity, "", null ); // CLEAR ADDRESS
		}
		else
		{
			// Typing address!
			VGUI.StatusImage.SetImage( Images["Editing"] );
			VGUI.StatusLabel.SetText( SGLanguage.GetMessage( "stargate_vgui_edit" ) );
			ShowMessage();
		}
		// Clear any previous message
		if ( no_message )
		{
			// Instant clear! (Some hacky way w/e)
			Message = null;
			MessageShow = false;
			VGUI.MessageLabel.SetAlpha( 0 );
			VGUI.MessageImage.SetAlpha( 0 );
		}
	}


	public void SetStatusGroup( string? s, string? g, bool no_message = false, string? letters_ = null, bool gs = false )
	{
		s = ( s ?? "" ).ToUpperInvariant();
		g = ( g ?? "" ).ToUpperInvariant();
		var l = ( letters_ ?? "" ).ToUpperInvariant();
		var len = s.Length;
		if ( len == 6 && g.Length == 2 )
		{
			var letters = TrimExplode( s );
			var valid = true;
			var set = true;
			if ( l != "" )
			{
				valid = false;
			}
			if ( valid )
			{
				foreach ( var v in GetGates() )
				{
					var address = (string)v["address"]!;
					var group = (string)v["group"]!;
					if ( find( address, at( letters, 1 ) ) &&
						find( address, at( letters, 2 ) ) &&
						find( address, at( letters, 3 ) ) &&
						find( address, at( letters, 4 ) ) &&
						find( address, at( letters, 5 ) ) &&
						find( address, at( letters, 6 ) ) &&
						( g == group || sub( g, 1 ) == sub( group, 1 ) )
					)
					{
						if ( Entity.GetNetworkedInt( "SG_ATL_OVERRIDE" ) <= 0 || ( (string?)v["class"] == "stargate_atlantis" && Entity.GetClass() == "stargate_atlantis" || (string?)v["class"] != "stargate_atlantis" && Entity.GetClass() != "stargate_atlantis" ) || sub( g, 1 ) == sub( group, 1 ) && Sub2( g ) != Sub2( group ) )
						{
							if ( Convert.ToInt32( v["ent"] ) == Entity.EntIndex() ) // We have entered the same/similar address we had before - So we haven't changed anything
							{
								if ( find( group, g ) )
								{
									set = false;
								}
								valid = true;
								break;
							}
							else
							{
								valid = false;
								break;
							}
						}
					}
				}
			}
			// Valid address?
			if ( valid )
			{
				VGUI.StatusImage.SetImage( Images["Valid"] );
				VGUI.StatusLabel.SetText( SGLanguage.GetMessage( "stargate_vgui_valid" ) );
				if ( !no_message )
				{
					// Have we set the address or is it the old from before?
					if ( set )
					{
						if ( IsValid( Entity ) && g != Entity.GetGateGroup() ) // self.Entity.GetGateGroup: the gate class has it
						{
							ShowMessage( SGLanguage.GetMessage( "stargate_vgui_valid4" ), "Info" );
						}
						else
						{
							ShowMessage( SGLanguage.GetMessage( "stargate_vgui_valid2" ), "Info" );
						}
					}
					else
					{
						if ( gs )
						{
							ShowMessage( SGLanguage.GetMessage( "stargate_vgui_valid4b", g ), "Info" );
						}
						else
						{
							ShowMessage( SGLanguage.GetMessage( "stargate_vgui_valid3", s ), "Info", true );
						}
					}
				}
				if ( OnAddressSet != null ) OnAddressSet( Entity, s.ToUpperInvariant(), g.ToUpperInvariant() ); // SET THE ADDRESS!
				if ( g == "M@" )
				{
					VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp1" ) );
				}
				else if ( g == "P@" )
				{
					VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp2" ) );
				}
				else if ( g == "I@" )
				{
					VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp3" ) );
				}
				else if ( g == "OT" )
				{
					VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp8" ) );
				}
				else if ( g == "O@" )
				{
					VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp4" ) );
				}
				else if ( SG_CUSTOM_GROUPS != null && SG_CUSTOM_GROUPS.ContainsKey( g ) )
				{
					VGUI.GroupStatus!.SetText( (string)SG_CUSTOM_GROUPS[g][0]! );
				}
				else
				{
					VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grpc" ) );
				}
			}
			else
			{
				// INVALID!
				VGUI.StatusImage.SetImage( Images["Invalid"] );
				VGUI.StatusLabel.SetText( SGLanguage.GetMessage( "stargate_vgui_invalid" ) );
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_invalid" ) );
				if ( l != "" && l.Length == 1 )
				{
					ShowMessage( SGLanguage.GetMessage( "stargate_vgui_symused", l ), "Warning" );
				}
				else if ( l != "" && l.Length == 2 )
				{
					ShowMessage( SGLanguage.GetMessage( "stargate_vgui_symsused", l ), "Warning" );
				}
				else
				{
					ShowMessage( SGLanguage.GetMessage( "stargate_vgui_adrexs" ), "Warning" );
				}
			}
		}
		else if ( len == 0 && g.Length == 2 && g == Entity.GetGateGroup() )
		{
			// Cleared this gate's address
			VGUI.StatusImage.SetImage( "null" );
			VGUI.StatusLabel.SetText( "" );
			if ( !no_message ) ShowMessage( SGLanguage.GetMessage( "stargate_vgui_adrclr" ), "Info" );
			if ( OnAddressSet != null ) OnAddressSet( Entity, "", g.ToUpperInvariant() ); // CLEAR ADDRESS
			if ( g == "M@" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp1" ) );
			}
			else if ( g == "P@" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp2" ) );
			}
			else if ( g == "I@" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp3" ) );
			}
			else if ( g == "OT" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp8" ) );
			}
			else if ( g == "O@" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp4" ) );
			}
			else if ( SG_CUSTOM_GROUPS != null && SG_CUSTOM_GROUPS.ContainsKey( g ) )
			{
				VGUI.GroupStatus!.SetText( (string)SG_CUSTOM_GROUPS[g][0]! );
			}
			else
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grpc" ) );
			}
		}
		else if ( len == 0 && g.Length == 2 && g != Entity.GetGateGroup() )
		{
			// Cleared this gate's address
			VGUI.StatusImage.SetImage( "null" );
			VGUI.StatusLabel.SetText( "" );
			if ( !no_message ) ShowMessage( SGLanguage.GetMessage( "stargate_vgui_valid4" ), "Info" );
			if ( OnAddressSet != null ) OnAddressSet( Entity, "", g.ToUpperInvariant() ); // CLEAR ADDRESS
			if ( g == "M@" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp1" ) );
			}
			else if ( g == "P@" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp2" ) );
			}
			else if ( g == "I@" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp3" ) );
			}
			else if ( g == "OT" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp8" ) );
			}
			else if ( g == "O@" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp4" ) );
			}
			else if ( SG_CUSTOM_GROUPS != null && SG_CUSTOM_GROUPS.ContainsKey( g ) )
			{
				VGUI.GroupStatus!.SetText( (string)SG_CUSTOM_GROUPS[g][0]! );
			}
			else
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grpc" ) );
			}
		}
		else
		{
			// Typing address!
			VGUI.StatusImage.SetImage( Images["Editing"] );
			VGUI.StatusLabel.SetText( SGLanguage.GetMessage( "stargate_vgui_edit" ) );
			if ( g == "M@" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp1" ) );
			}
			else if ( g == "P@" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp2" ) );
			}
			else if ( g == "I@" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp3" ) );
			}
			else if ( g == "OT" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp8" ) );
			}
			else if ( g == "O@" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp4" ) );
			}
			else if ( SG_CUSTOM_GROUPS != null && SG_CUSTOM_GROUPS.ContainsKey( g ) )
			{
				VGUI.GroupStatus!.SetText( (string)SG_CUSTOM_GROUPS[g][0]! );
			}
			else if ( g.Length == 2 )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grpc" ) );
			}
			else
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_edit" ) );
			}
			ShowMessage();
		}
		// Clear any previous message
		if ( no_message )
		{
			// Instant clear! (Some hacky way w/e)
			Message = null;
			MessageShow = false;
			VGUI.MessageLabel.SetAlpha( 0 );
			VGUI.MessageImage.SetAlpha( 0 );
		}
	}

	/// <summary>s:sub(2,2).</summary>
	static string Sub2( string s ) => s.Length >= 2 ? s.Substring( 1, 1 ) : "";

	public bool IsSharedGroup( string group )
	{
		if ( group == "U@#" || group == "SGI" || SG_CUSTOM_TYPES != null && SG_CUSTOM_TYPES.ContainsKey( group ) && SG_CUSTOM_TYPES[group].Length > 1 && SG_CUSTOM_TYPES[group][1] is not (null or false) ) return true;
		return false;
	}


	public void SetStatusSGU( string? s, string? g, bool no_message = false, string? letters_ = null, bool gs = false )
	{
		s = ( s ?? "" ).ToUpperInvariant();
		g = ( g ?? "" ).ToUpperInvariant();
		var l = ( letters_ ?? "" ).ToUpperInvariant();
		var len = s.Length;
		if ( len == 6 && g.Length == 3 )
		{
			var letters = TrimExplode( s );
			var valid = true;
			var valid_type = true;
			var set = true;
			if ( l != "" )
			{
				valid = false;
			}
			if ( valid )
			{
				foreach ( var v in GetGates() )
				{
					var address = (string)v["address"]!;
					var group = (string)v["group"]!;
					// (all six letters and group:len()==3) or (not shared and g == group): "and" binds before "or" in Lua
					if ( find( address, at( letters, 1 ) ) &&
						find( address, at( letters, 2 ) ) &&
						find( address, at( letters, 3 ) ) &&
						find( address, at( letters, 4 ) ) &&
						find( address, at( letters, 5 ) ) &&
						find( address, at( letters, 6 ) ) &&
						group.Length == 3 ||
						!IsSharedGroup( group ) && g == group
					)
					{
						if ( Convert.ToInt32( v["ent"] ) == Entity.EntIndex() ) // We have entered the same/similar address we had before - So we haven't changed anything
						{
							if ( find( group, g ) )
							{
								set = false;
							}
							if ( Entity.GetGateGroup() == g )
							{
								break;
							}
						}
						else
						{
							valid = false;
							if ( !IsSharedGroup( group ) && g == group )
							{
								valid_type = false;
							}
							break;
						}
					}
				}
			}
			// Valid address?
			if ( valid )
			{
				VGUI.StatusImage.SetImage( Images["Valid"] );
				VGUI.StatusLabel.SetText( SGLanguage.GetMessage( "stargate_vgui_valid" ) );
				if ( !no_message )
				{
					// Have we set the address or is it the old from before?
					if ( set )
					{
						if ( IsValid( Entity ) && g != Entity.GetGateGroup() ) // self.Entity.GetGateGroup: the gate class has it
						{
							ShowMessage( SGLanguage.GetMessage( "stargate_vgui_valid5" ), "Info" );
						}
						else
						{
							ShowMessage( SGLanguage.GetMessage( "stargate_vgui_valid2" ), "Info" );
						}
					}
					else
					{
						if ( gs )
						{
							ShowMessage( SGLanguage.GetMessage( "stargate_vgui_valid5b", g ), "Info" );
						}
						else
						{
							ShowMessage( SGLanguage.GetMessage( "stargate_vgui_valid3", s ), "Info", true );
						}
					}
				}
				if ( OnAddressSet != null ) OnAddressSet( Entity, s.ToUpperInvariant(), g.ToUpperInvariant() ); // SET THE ADDRESS!
				if ( g == "U@#" )
				{
					VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp5" ) );
				}
				else if ( g == "SGI" )
				{
					VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp6" ) );
				}
				else if ( g == "DST" )
				{
					VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp7" ) );
				}
				else if ( SG_CUSTOM_TYPES != null && SG_CUSTOM_TYPES.ContainsKey( g ) )
				{
					VGUI.GroupStatus!.SetText( (string)SG_CUSTOM_TYPES[g][0]! );
				}
				else
				{
					VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grpc2" ) );
				}
			}
			else
			{
				// INVALID!
				VGUI.StatusImage.SetImage( Images["Invalid"] );
				VGUI.StatusLabel.SetText( SGLanguage.GetMessage( "stargate_vgui_invalid" ) );
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_invalid" ) );
				if ( l != "" && l.Length == 1 )
				{
					ShowMessage( SGLanguage.GetMessage( "stargate_vgui_symused", l ), "Warning" );
				}
				else if ( l != "" && l.Length >= 2 )
				{
					ShowMessage( SGLanguage.GetMessage( "stargate_vgui_symsused", l ), "Warning" );
				}
				else
				{
					if ( valid_type )
					{
						ShowMessage( SGLanguage.GetMessage( "stargate_vgui_adrexs" ), "Warning" );
					}
					else
					{
						ShowMessage( SGLanguage.GetMessage( "stargate_vgui_typexs" ), "Warning" );
					}
				}
			}
		}
		else if ( len == 0 && g.Length == 3 && g == Entity.GetGateGroup() )
		{
			// Cleared this gate's address
			VGUI.StatusImage.SetImage( "null" );
			VGUI.StatusLabel.SetText( "" );
			if ( !no_message ) ShowMessage( SGLanguage.GetMessage( "stargate_vgui_adrclr" ), "Info" );
			if ( OnAddressSet != null ) OnAddressSet( Entity, "", g.ToUpperInvariant() ); // CLEAR ADDRESS
			if ( g == "U@#" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp5" ) );
			}
			else if ( g == "SGI" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp6" ) );
			}
			else if ( g == "DST" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp7" ) );
			}
			else if ( SG_CUSTOM_TYPES != null && SG_CUSTOM_TYPES.ContainsKey( g ) )
			{
				VGUI.GroupStatus!.SetText( (string)SG_CUSTOM_TYPES[g][0]! );
			}
			else
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grpc2" ) );
			}
		}
		else if ( len == 0 && g.Length == 3 && g != Entity.GetGateGroup() )
		{
			var valid = true;
			foreach ( var v in GetGates() )
			{
				var group = (string)v["group"]!;
				if ( !IsSharedGroup( group ) && g == group )
				{
					valid = false;
					break;
				}
			}
			// Valid address?
			if ( valid )
			{
				// Cleared this gate's address
				VGUI.StatusImage.SetImage( "null" );
				VGUI.StatusLabel.SetText( "" );
				if ( !no_message ) ShowMessage( SGLanguage.GetMessage( "stargate_vgui_valid5" ), "Info" );
				if ( OnAddressSet != null ) OnAddressSet( Entity, "", g.ToUpperInvariant() ); // CLEAR ADDRESS
				if ( g == "U@#" )
				{
					VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp5" ) );
				}
				else if ( g == "SGI" )
				{
					VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp6" ) );
				}
				else if ( g == "DST" )
				{
					VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp7" ) );
				}
				else if ( SG_CUSTOM_TYPES != null && SG_CUSTOM_TYPES.ContainsKey( g ) )
				{
					VGUI.GroupStatus!.SetText( (string)SG_CUSTOM_TYPES[g][0]! );
				}
				else
				{
					VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grpc2" ) );
				}
			}
			else
			{
				// INVALID!
				VGUI.StatusImage.SetImage( Images["Invalid"] );
				VGUI.StatusLabel.SetText( SGLanguage.GetMessage( "stargate_vgui_invalid" ) );
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_invalid" ) );
				ShowMessage( SGLanguage.GetMessage( "stargate_vgui_typexs" ), "Warning" );
			}
		}
		else
		{
			// Typing address!
			VGUI.StatusImage.SetImage( Images["Editing"] );
			VGUI.StatusLabel.SetText( SGLanguage.GetMessage( "stargate_vgui_edit" ) );
			ShowMessage();
			if ( g == "U@#" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp5" ) );
			}
			else if ( g == "SGI" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp6" ) );
			}
			else if ( g == "DST" )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grp7" ) );
			}
			else if ( SG_CUSTOM_TYPES != null && SG_CUSTOM_TYPES.ContainsKey( g ) )
			{
				VGUI.GroupStatus!.SetText( (string)SG_CUSTOM_TYPES[g][0]! );
			}
			else if ( g.Length == 3 )
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_grpc2" ) );
			}
			else
			{
				VGUI.GroupStatus!.SetText( SGLanguage.GetMessage( "stargate_vgui_edit" ) );
			}
		}
		// Clear any previous message
		if ( no_message )
		{
			// Instant clear! (Some hacky way w/e)
			Message = null;
			MessageShow = false;
			VGUI.MessageLabel.SetAlpha( 0 );
			VGUI.MessageImage.SetAlpha( 0 );
		}
	}

	//################# Shows a message, what we did now @aVoN
	public void ShowMessage( string? s = null, string? img = null, bool nosound = false )
	{
		if ( s == null ) // Stop the Message
		{
			if ( MessageShow )
			{
				MessageShow = false;
				MessageCreated = CurTime();
			}
			return;
		}
		VGUI.MessageImage.SetImage( img != null && Images.TryGetValue( img, out var i ) ? i : "null" );
		if ( !nosound )
		{
			surface.PlaySound( Sounds[img!] );
		}
		VGUI.MessageLabel.SetText( s );
		Message = s;
		if ( !MessageShow )
		{
			MessageShow = true;
			MessageCreated = CurTime();
		}
	}

	public void LoadSettings()
	{
		SetText( Entity.GetGateAddress(), Entity.GetGateGroup() );
	}
}

//##################################
//###### saddressselect.lua
//##################################

/// <summary>SAddressSelect (Panel): the list of the gates to dial, the search, the address field with the last dialled addresses, the DHD mode box and the dial / abort buttons.</summary>
public class SAddressSelect : Panel
{
	// Gmod.IsValid(ent): Panel.IsValid() hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );
	static Dictionary<string, object?[]>? SG_CUSTOM_GROUPS => StargateVguiInit.SG_CUSTOM_GROUPS;
	static Dictionary<string, object?[]>? SG_CUSTOM_TYPES => StargateVguiInit.SG_CUSTOM_TYPES;
	static string gsub( string s, string p ) => StargateMenus.gsub( s, p );
	static string[] TrimExplode( string s ) => StargateMenus.TrimExplodeChars( s );
	/// <summary>s:sub(i, j) (1 based, inclusive).</summary>
	static string sub( string s, int i, int j )
	{
		if ( j > s.Length ) j = s.Length;
		if ( i < 1 ) i = 1;
		return i > j ? "" : s.Substring( i - 1, j - i + 1 );
	}
	/// <summary>h:find(n) with a pattern (the Lua passes the search words / letters as patterns).</summary>
	static bool hfind( string h, string n ) => LuaPattern.Find( h, n ) != null;

	public static readonly Dictionary<string, string> Images = new()
	{
		["Search"] = "icon16/application_form_magnify.png",
		["Refresh"] = "icon16/arrow_refresh.png",
		["Dial"] = "icon16/folder_go.png",
		["Abort"] = "icon16/cancel.png",
	};
	public static readonly Dictionary<string, string> Sounds = new()
	{
		["Info"] = Sound( "buttons/button9.wav" ),
		["Click"] = Sound( "npc/turret_floor/click1.wav" ),
		["Warning"] = Sound( "buttons/button2.wav" ),
	};
	/// <summary>PANEL.Data: one table shared by every SAddressSelect (it lives on the PANEL table).</summary>
	public sealed class SelectData
	{
		/// <summary>Last Dialled Addresses (nil holes where DialGate removed one, as the Lua table).</summary>
		public List<string?> Addresses = new();
		/// <summary>Last Dialled Addresses</summary>
		public List<string?> AddressesSuper = new();
		/// <summary>Last Address in the multichoice</summary>
		public string Address = "";
		/// <summary>Last Address in the multichoice</summary>
		public string AddressSuper = "";
		/// <summary>The last search text a person entered</summary>
		public string LastSearchText = "";
		public double? LastSearchTyped;
	}
	public static readonly SelectData Data = new();

	static readonly bool additive = false;
	static readonly double size = 500;

	/// <summary>The four surface.CreateFont calls of the file (run when the file loads: StargateMenus.Load).</summary>
	public static void CreateFonts()
	{
		var sg1 = new Dictionary<string, object?>
		{
			["font"] = "Stargate Address Glyphs SG1",
			["size"] = 16.0,
			["weight"] = size,
			["antialias"] = true,
			["additive"] = additive,
		};
		surface.CreateFont( "stargate_address_glyphs_sg1", sg1 );

		var sgc = new Dictionary<string, object?>
		{
			["font"] = "Stargate Address Glyphs Concept",
			["size"] = 16.0,
			["weight"] = size,
			["antialias"] = true,
			["additive"] = additive,
		};
		surface.CreateFont( "stargate_address_glyphs_concept", sgc );

		var sgu = new Dictionary<string, object?>
		{
			["font"] = "Stargate Address Glyphs U",
			["size"] = 38.0,
			["weight"] = 100.0,
			["antialias"] = true,
			["additive"] = additive,
		};
		surface.CreateFont( "stargate_address_glyphs_u", sgu );

		var sga = new Dictionary<string, object?>
		{
			["font"] = "Stargate Address Glyphs Atl",
			["size"] = 15.0,
			["weight"] = 100.0,
			["antialias"] = true,
			["additive"] = additive,
		};
		surface.CreateFont( "stargate_address_glyphs_a", sga );

		textsizes = new[] { 17.8, 20, 11, 8 }; // {sg1, atlantis, universe, normal text}, for windows
		if ( !system.IsWindows() )
		{
			textsizes = new[] { 18.9, 17.5, 11.5, 9 }; // for linux/osx, hope it works
		}
	}

	static double[] textsizes = { 17.8, 20, 11, 8 };

	static double TextSize( string text, int type )
	{
		var len = text.Length;
		var siz = len * textsizes[type];
		return Math.Ceiling( siz );
	}

	// Apply glyphs
	static void ApplyGlyphs( SAddressSelect self, bool galaxy, bool small = false )
	{
#pragma warning disable CS0219 // w, wa, wu are unused in the Lua as well
		double w = 160, wa = 172, wu = 98, h = 18, ha = 18, hu = 23;
#pragma warning restore CS0219
		if ( small ) { w = 128; wa = 137; wu = 78; h = 18; ha = 18; hu = 23; }
		var offset = 5;
		if ( galaxy ) offset = 4;

		var ent = self.Entity;
		var isconpt = self.IsConcept( self.Entity );
		var mlist = self.VGUI.AddressListView.GetLines();
		bool universe = false, atlantis = false;
		var block_address = 2;
		double sizeg = 80, sizea = self.VGUI.Width;
		if ( IsValid( ent ) ) block_address = ent.GetNetworkedInt( "SG_BLOCK_ADDRESS" );
		if ( IsValid( ent ) && ent.GetClass() == "stargate_universe" )
		{
			self.VGUI.AddressListView.SetDataHeight( hu );
			universe = true;
		}
		else if ( IsValid( ent ) && ent.GetClass() == "stargate_atlantis" )
		{
			self.VGUI.AddressListView.SetDataHeight( ha );
			atlantis = true;
		}
		else
		{
			self.VGUI.AddressListView.SetDataHeight( h );
		}

		var glyphs = ent.GetNetworkedInt( "SG_VGUI_GLYPHS" );

		for ( var i = 1; i <= mlist.Count; i++ ) // #mlist: the IDs run 1..n after Clear and AddLine
		{
			var ss = self.VGUI.AddressListView.GetLine( i )!;
			if ( glyphs <= 0 )
			{
				ss.SetValue( 2, " " + Lua.ToStr( ss.GetValue( 2 ) ) );
			}
			object? blocked = ss.Columns[offset].GetValueString();
			if ( !universe && block_address == 1 ) blocked = false;
			var energy = ss.Columns[offset + 1].GetValueString();
			if ( universe )
			{
				ss.Columns[1].SetFont( "stargate_address_glyphs_u" );
			}
			else if ( atlantis )
			{
				ss.Columns[1].SetFont( "stargate_address_glyphs_a" );
			}
			else
			{
				if ( isconpt )
				{
					ss.Columns[1].SetFont( "stargate_address_glyphs_concept" );
				}
				else
				{
					ss.Columns[1].SetFont( "stargate_address_glyphs_sg1" );
				}
			}
			var col = new WireColor( 0, 0, 0, 255 );
			if ( blocked is "true" )
			{
				col = new WireColor( 255, 0, 0, 255 );
				ss["Blocked"] = true;
			}
			else if ( energy == "false" )
			{
				col = new WireColor( 192, 192, 192, 255 );
				ss["LowEnergy"] = true;
			}
			else
			{
				ss["Blocked"] = false;
				ss["LowEnergy"] = false;
			}
			var type = 0;
			if ( atlantis ) type = 1; else if ( universe ) type = 2;
			var siz = TextSize( (string)ss.GetValue( 1 )!, type );
			if ( siz > sizeg )
			{
				sizeg = siz;
			}
			siz = TextSize( (string)ss.GetValue( 2 )!, 3 );
			if ( siz > sizea )
			{
				sizea = siz;
			}
			for ( var c = 1; c <= ss.Columns.Count - 1; c++ )
			{
				ss.Columns[c].SetColor( col );
			}
		}

		if ( glyphs == 2 )
		{
			self.VGUI.AddressListView.Columns[0].SetFixedWidth( sizeg );
			self.VGUI.AddressListView.Columns[1].SetFixedWidth( sizea );
		}
		else if ( glyphs == 1 )
		{
			self.VGUI.AddressListView.Columns[0].SetFixedWidth( sizeg );
			self.VGUI.AddressListView.Columns[1].SetFixedWidth( 0 );
		}
		else if ( glyphs <= 0 )
		{
			self.VGUI.AddressListView.Columns[0].SetFixedWidth( 0 );
			self.VGUI.AddressListView.Columns[1].SetFixedWidth( sizea );
		}
	}

	// for supergate
	static void ApplyColor( SAddressSelect self )
	{
		var mlist = self.VGUI.AddressListView.GetLines();
		var ent = self.Entity;
		for ( var i = 1; i <= mlist.Count; i++ ) // #mlist
		{
			var ss = self.VGUI.AddressListView.GetLine( i )!;
			var energy = ss.Columns[3].GetValueString();
			var col = new WireColor( 0, 0, 0, 255 );
			if ( energy == "false" )
			{
				col = new WireColor( 192, 192, 192, 255 );
				ss["LowEnergy"] = true;
			}
			else
			{
				ss["LowEnergy"] = false;
			}
			for ( var c = 1; c <= ss.Columns.Count - 1; c++ )
			{
				ss.Columns[c].SetColor( col );
			}
		}
	}

	/// <summary>self.VGUI.</summary>
	public sealed class Elements
	{
		public DListView AddressListView = null!;
		public Panel AddressLabel = null!;
		public DMultiChoice AddressMultiChoice = null!;
		public Panel DialTypeCheckbox = null!, DialImageButton = null!, AbortDialImageButton = null!, SearchLabel = null!, SearchTextEntry = null!, SearchImageButton = null!, RefreshImageButton = null!;
		public double Width;
	}
	public Elements VGUI = null!;
	public new StargateBaseCl Entity = null!;
	/// <summary>self.Class: the class of the gate (Panel.Class is the Derma class).</summary>
	public string GateClass = "";
	public bool GroupSystem, IsSuper, IsSGU, GroupAllowed, CanDialGroups, LocalGate;
	public int AddressColumn;
	public double ChoiceSize;
	public string AllowedSymbols = "", AllowedSymbolsTxt = "";
	public int MaxSymbols;
	/// <summary>self.VguiPos (1 based in the Lua: VguiPos[1] is [0]).</summary>
	public double[]? VguiPos;
	public double Correct_pos;
	public int? LastSelected;
	public List<Dictionary<string, object?>> Gates = new();
	/// <summary>self.OnDial(entity, address, dhdmode) / self.OnAbort(entity).</summary>
	public Action<StargateBaseCl, string, bool>? OnDial;
	public Action<StargateBaseCl>? OnAbort;

	public override void Init()
	{
		SetSize( 400, 100 );
	}

	public void SetSettings( StargateBaseCl entity, bool groupsystem, bool candialg, bool hidedialmode = false )
	{
		if ( !IsValid( entity ) || !entity.IsStargate ) Remove();
		VGUI = new Elements
		{
			AddressListView = (DListView)vgui.Create( "DListView", this ),
			AddressLabel = vgui.Create( "DLabel", this ),
			AddressMultiChoice = (DMultiChoice)vgui.Create( "DMultiChoice", this ),
			DialTypeCheckbox = vgui.Create( "DCheckBox", this ),
			DialImageButton = vgui.Create( "DImageButton", this ),
			AbortDialImageButton = vgui.Create( "DImageButton", this ),
			SearchLabel = vgui.Create( "DLabel", this ),
			SearchTextEntry = vgui.Create( "DTextEntry", this ),
			SearchImageButton = vgui.Create( "DImageButton", this ),
			RefreshImageButton = vgui.Create( "DImageButton", this ),
		};
		Entity = entity;

		GateClass = entity.GetClass();
		GroupSystem = groupsystem;
		IsSuper = GateClass == "stargate_supergate";
		IsSGU = GateClass == "stargate_universe";
		GroupAllowed = !IsSuper && GroupSystem;
		CanDialGroups = candialg;
		LocalGate = entity.GetLocale() || !CanDialGroups;

		SetCookieName( "StarGate.SAddressSelect" ); // Just for the checkbox to save the value (it always annoyed me, it losses it after a restart)
		//####### Apply Sizes: Search Fields
		// The Address List
		VGUI.AddressListView.SetPos( 0, 25 );
		AddressColumn = 1;
		ChoiceSize = 70;
		AllowedSymbols = "[^0-9A-Z@]";
		AllowedSymbolsTxt = "stargate_vgui_dialadr2";
		MaxSymbols = 6;
		VguiPos = new double[] { 15, 132, 127 };
		if ( GroupAllowed )
		{
			if ( LocalGate )
			{
				AddressColumn = 2;
				ChoiceSize = 70;
				AllowedSymbols = "[^0-9A-Z@]";
				AllowedSymbolsTxt = "stargate_vgui_dialadr2";
				MaxSymbols = 6;
				VguiPos = new double[] { 15, 132, 127 };
				VGUI.AddressListView.AddColumn( SGLanguage.GetMessage( "stargate_vgui_glyphs" ) ).SetFixedWidth( 128 );
				VGUI.AddressListView.AddColumn( SGLanguage.GetMessage( "stargate_vgui_address2" ) ).SetFixedWidth( 60 );
				VGUI.Width = 60;
				VGUI.AddressListView.AddColumn( SGLanguage.GetMessage( "stargate_vgui_grouptype" ) ).SetFixedWidth( 100 );
				VGUI.AddressListView.AddColumn( SGLanguage.GetMessage( "stargate_vgui_name2" ) );
			}
			else
			{
				AddressColumn = 2;
				ChoiceSize = 80;
				AllowedSymbols = "[^0-9A-Z@#]";
				AllowedSymbolsTxt = "stargate_vgui_dialadr";
				MaxSymbols = 9;
				VguiPos = new double[] { 30, 142, 137 };
				VGUI.AddressListView.AddColumn( SGLanguage.GetMessage( "stargate_vgui_glyphs" ) ).SetFixedWidth( 150 );
				VGUI.AddressListView.AddColumn( SGLanguage.GetMessage( "stargate_vgui_address2" ) ).SetFixedWidth( 80 );
				VGUI.Width = 80;
				VGUI.AddressListView.AddColumn( SGLanguage.GetMessage( "stargate_vgui_grouptype" ) ).SetFixedWidth( 100 );
				VGUI.AddressListView.AddColumn( SGLanguage.GetMessage( "stargate_vgui_name2" ) );
			}
		}
		else if ( IsSuper )
		{
			VGUI.AddressListView.AddColumn( SGLanguage.GetMessage( "stargate_vgui_address2" ) ).SetFixedWidth( 60 );
			VGUI.AddressListView.AddColumn( SGLanguage.GetMessage( "stargate_vgui_name2" ) );
		}
		else
		{
			AddressColumn = 2;
			ChoiceSize = 70;
			if ( !CanDialGroups )
			{
				AllowedSymbolsTxt = "stargate_galaxy_vgui_dialadr2";
				MaxSymbols = 6;
			}
			else
			{
				AllowedSymbolsTxt = "stargate_galaxy_vgui_dialadr";
				MaxSymbols = 9;
			}
			VguiPos = new double[] { 15, 172, 127 };
			VGUI.AddressListView.AddColumn( SGLanguage.GetMessage( "stargate_vgui_glyphs" ) ).SetFixedWidth( 150 );
			VGUI.AddressListView.AddColumn( SGLanguage.GetMessage( "stargate_vgui_address2" ) ).SetFixedWidth( 80 );
			VGUI.Width = 80;
			VGUI.AddressListView.AddColumn( SGLanguage.GetMessage( "stargate_vgui_name2" ) );
		}
		//self.VGUI.AddressListView:SortByColumn(1,true);
		//self:SortColumns()
		VGUI.AddressListView.OnRowSelected = ( ListView, Row, _ ) =>
		{
			var selected = ListView.GetSelectedLine()!.Value.K;
			if ( ListView.GetLine( selected )!["Blocked"] is true ) { ListView.GetLine( selected )!.SetSelected( false ); LastSelected = 0; return; }
			var address = ( (string)ListView.GetLine( selected )!.GetColumnText( AddressColumn )! ).ToUpperInvariant().Replace( " ", "" );
			VGUI.AddressMultiChoice.TextEntry.SetText( address );
			if ( IsSuper )
			{
				Data.AddressSuper = address;
			}
			else
			{
				Data.Address = address;
			}
			// Avoids confusing soundspam on double click
			if ( selected != LastSelected )
			{
				LastSelected = selected;
				surface.PlaySound( Sounds["Click"] );
			}
		};
		VGUI.AddressListView.DoDoubleClick = ( ListView, id, List ) =>
		{
			DialGate( (string?)List.GetColumnText( AddressColumn ) );
		};
		for ( var i = 0; i < VGUI.AddressListView.Columns.Count; i++ )
		{
			var k = i + 1;
			var v = VGUI.AddressListView.Columns[i];
			var _DoClick = v.DoClick ?? ( _ => v.PanelDoClick() ); // v.DoClick: the instance's, else PANEL:DoClick of the column
			v.DoClick = _ =>
			{
				_DoClick( v );
				SetCookie( "ColumnSort", (double)k );
				SetCookie( "ColumnSortDesc", v.GetDescending() ? 0.0 : 1.0 );
			};
		}

		//local w = 40
		//if (SGLanguage.ValidMessage("stargate_vgui_search_width")) then w = SGLanguage.GetMessage("stargate_vgui_search_width") end

		// The Search Label
		VGUI.SearchLabel.SetPos( 0, 0 );
		VGUI.SearchLabel.SetSize( 40, VGUI.SearchLabel.GetTall() );
		VGUI.SearchLabel.SetText( SGLanguage.GetMessage( "stargate_vgui_search" ) );
		VGUI.SearchLabel.SizeToContentsX();
		var (w, h) = VGUI.SearchLabel.GetSize();
		w = w + 5;

		// The Search Field
		VGUI.SearchTextEntry.SetPos( w, 0 );
		VGUI.SearchTextEntry.SetSize( 140, VGUI.SearchTextEntry.GetTall() );
		VGUI.SearchTextEntry.SetTooltip( SGLanguage.GetMessage( "stargate_vgui_srchtip" ) );
		VGUI.SearchTextEntry.SetAllowNonAsciiCharacters( true );
		VGUI.SearchTextEntry.SetText( Data.LastSearchText );
		// Starts the Search delayed
		VGUI.SearchTextEntry.OnTextChanged = TextEntry =>
		{
			// Do the search, but delayed. It's handled in the Think
			Data.LastSearchText = TextEntry.GetValueString();
			Data.LastSearchTyped = CurTime();
		};

		// The Search Button - It may seem to be obsolete (due to the autosearch), but an address can just be changed
		VGUI.SearchImageButton.SetPos( w + 142, 2 );
		VGUI.SearchImageButton.SetSize( 16, 16 );
		VGUI.SearchImageButton.SetImage( Images["Search"] );
		VGUI.SearchImageButton.SetTooltip( SGLanguage.GetMessage( "stargate_vgui_search2" ) );
		VGUI.SearchImageButton.DoClick = ImageButton =>
		{
			// Immediately do a search (Maybe a stargate has recently changed it's addresse or name?)
			RefreshList();
		};

		// The Refresh Button (Refreshs the list of stargates we have) - Similar to a search, but it will find just recently added stargates
		VGUI.RefreshImageButton.SetPos( w + 161, 2 );
		VGUI.RefreshImageButton.SetSize( 16, 16 );
		VGUI.RefreshImageButton.SetImage( Images["Refresh"] );
		VGUI.RefreshImageButton.SetTooltip( SGLanguage.GetMessage( "stargate_vgui_refresh" ) );
		VGUI.RefreshImageButton.DoClick = ImageButton =>
		{
			// Immediately do a search (Maybe a stargate has recently changed it's addresse or name?)
			RefreshList( true );
		};

		//####### Apply Sizes: Address/Dial Fields - Positions set in PerformLayout
		// The Address Label
		VGUI.AddressLabel.SetText( SGLanguage.GetMessage( "stargate_vgui_address" ) );
		VGUI.AddressLabel.SizeToContentsX();

		// The Address TextEntry
		// DMultiChoice instead of TextEntry and make it save the recent gate addresses being dialled!
		VGUI.AddressMultiChoice.SetSize( ChoiceSize, VGUI.AddressMultiChoice.GetTall() );
		VGUI.AddressMultiChoice.TextEntry.SetTooltip( SGLanguage.GetMessage( AllowedSymbolsTxt ) );
		// This function restricts the letters you can enter to a valid address
		if ( GroupSystem || IsSuper )
		{
			VGUI.AddressMultiChoice.TextEntry.OnTextChanged = TextEntry =>
			{
				var addr = Data.Address;
				if ( IsSuper ) addr = Data.AddressSuper;
				var text = TextEntry.GetValueString();
				if ( text != addr )
				{
					var pos = TextEntry.GetCaretPos();
					var len = text.Length;
					var letters = TrimExplode( gsub( text.ToUpperInvariant(), AllowedSymbols ) ); // Upper, remove invalid chars and split!
					text = ""; // Wipe
					foreach ( var v in letters )
					{
						if ( !hfind( text, v ) )
						{
							text = text + v;
						}
					}
					text = sub( text, 1, MaxSymbols );
					TextEntry.SetText( text );
					TextEntry.SetCaretPos( (int)Math.Clamp( pos - ( len - letters.Length ), 0, text.Length ) ); // Reset the caretpos!
					if ( addr != text && OnTextChanged != null )
					{
						OnTextChanged( TextEntry );
					}
					if ( IsSuper )
					{
						Data.AddressSuper = text;
					}
					else
					{
						Data.Address = text;
					}
				}
			};
		}
		else
		{
			VGUI.AddressMultiChoice.TextEntry.OnTextChanged = TextEntry =>
			{
				var text = TextEntry.GetValueString();
				if ( text != Data.Address )
				{
					var pos = TextEntry.GetCaretPos();
					var len = text.Length;
					var letters = TrimExplode( gsub( text.ToUpperInvariant(), "[^1-9A-Z@!]" ) ); // Upper, remove invalid chars and split!
					text = ""; // Wipe
					foreach ( var v in letters )
					{
						if ( !hfind( text, v ) )
						{
							text = text + v;
						}
					}
					// set address field to 6 char, for @ 7. char and ! for 8.char @Llapp
					for ( var i = 1; i <= 6; i++ )
					{
						if ( sub( text, i, i ) == "@" || sub( text, i, i ) == "!" )
						{
							text = sub( text, 1, i - 1 );
						}
					}
					if ( sub( text, 8, 8 ) == "!" ) { text = sub( text, 1, 8 ); }
					else if ( sub( text, 7, 7 ) == "@" ) { text = sub( text, 1, 7 ); }
					else { text = sub( text, 1, 6 ); }
					if ( MaxSymbols == 6 ) { text = sub( text, 1, 6 ); } // if can't dial 8-9 chevrons by convars
					//
					TextEntry.SetText( text );
					TextEntry.SetCaretPos( (int)Math.Clamp( pos - ( len - letters.Length ), 0, text.Length ) ); // Reset the caretpos!
					if ( Data.Address != text && OnTextChanged != null )
					{
						OnTextChanged( TextEntry );
					}
					Data.Address = text;
				}
			};
		}

		// Add choices (Last 15 dialled addresses)
		if ( IsSuper )
		{
			foreach ( var v in Data.AddressesSuper )
			{
				if ( v == null ) continue; // pairs skips the nil holes
				if ( LocalGate && v.Length > 6 ) continue;
				VGUI.AddressMultiChoice.AddChoice( v );
			}
		}
		else
		{
			foreach ( var v in Data.Addresses )
			{
				if ( v == null ) continue; // pairs skips the nil holes
				if ( LocalGate && v.Length > 6 ) continue;
				VGUI.AddressMultiChoice.AddChoice( v );
			}
		}

		// The DHD/SGC Dialmode Checkbox
		VGUI.DialTypeCheckbox.SetToolTip( SGLanguage.GetMessage( "stargate_vgui_dialtip" ) );
		// DCheckBox:SetValue(val) is tobool(val): the cookie is the string "true" / "false" once it was set
		VGUI.DialTypeCheckbox.SetValue( tobool( GetCookie( "DHDDial", (object)false ) ) );
		VGUI.DialTypeCheckbox.ConVarChanged = CheckBox =>
		{
			SetCookie( "DHDDial", CheckBox.GetChecked() );
		};

		Correct_pos = 0;

		if ( hidedialmode )
		{
			Correct_pos = 12;
			VGUI.DialTypeCheckbox.SetVisible( false );
		}

		// The Dial Button
		VGUI.DialImageButton.SetSize( 16, 16 );
		VGUI.DialImageButton.SetImage( Images["Dial"] );
		VGUI.DialImageButton.SetToolTip( SGLanguage.GetMessage( "stargate_vgui_dialgt" ) );
		VGUI.DialImageButton.DoClick = ImageButton =>
		{
			DialGate( VGUI.AddressMultiChoice.TextEntry.GetValueString() );
		};

		// The AbortDial Button
		VGUI.AbortDialImageButton.SetSize( 16, 16 );
		VGUI.AbortDialImageButton.SetImage( Images["Abort"] );
		VGUI.AbortDialImageButton.SetToolTip( SGLanguage.GetMessage( "stargate_vgui_dialab" ) );
		VGUI.AbortDialImageButton.DoClick = ImageButton =>
		{
			if ( OnAbort != null ) OnAbort( Entity );
		};

		// Add the gates to the list
		Gates = GetGates();
		AddGatesToList( Data.LastSearchText );
		LoadSettings();
	}

	//################# Sets the Address, entered in the dialbox @aVoN
	public override void SetText( string? text )
	{
		VGUI.AddressMultiChoice.TextEntry.SetText( text ?? "" );
	}

	//################# Gets the value of the addressfield @aVoN
	/// <summary>PANEL:GetValue() (C# cannot overload Panel.GetValue on the return type).</summary>
	public string GetValueText()
	{
		return VGUI.AddressMultiChoice.TextEntry.GetValueString() ?? "";
	}

	public void UpdateLocalStage( bool locale )
	{
		LocalGate = locale || !CanDialGroups;
		if ( LocalGate )
		{
			AddressColumn = 2;
			ChoiceSize = 70;
			AllowedSymbols = "[^0-9A-Z@#]";
			AllowedSymbolsTxt = "stargate_vgui_dialadr2";
			MaxSymbols = 6;
			VguiPos = new double[] { 15, 132, 127 };
			VGUI.Width = 60;
		}
		else
		{
			AddressColumn = 2;
			ChoiceSize = 80;
			AllowedSymbols = "[^0-9A-Z@#]";
			AllowedSymbolsTxt = "stargate_vgui_dialadr";
			MaxSymbols = 9;
			VguiPos = new double[] { 30, 142, 137 };
			VGUI.Width = 80;
		}
		VGUI.AddressMultiChoice.TextEntry.SetTooltip( SGLanguage.GetMessage( AllowedSymbolsTxt ) );
		VGUI.AddressMultiChoice.SetSize( ChoiceSize, VGUI.AddressMultiChoice.GetTall() );
		var txt = GetValueText();
		if ( txt.Length > 6 && locale )
		{
			SetText( sub( txt, 1, 6 ) );
		}
		VGUI.AddressMultiChoice.Choices = new();
		// Add choices (Last 15 dialled addresses)
		foreach ( var v in Data.Addresses )
		{
			if ( v == null ) continue; // pairs skips the nil holes
			if ( LocalGate && v.Length > 6 ) continue;
			VGUI.AddressMultiChoice.AddChoice( v );
		}
	}

	//################# Adds the address we selected to the "LastDialled" list and plays a sound. Also calls the Dial function @aVoN
	public void DialGate( string? address )
	{
		address = ( address ?? "" ).ToUpperInvariant().Replace( " ", "" );
		if ( address.Length >= 6 )
		{
			surface.PlaySound( Sounds["Info"] );
			// Shall we add this address to the "already dialled" list?
			if ( IsSuper )
			{
				for ( var k = 0; k < Data.AddressesSuper.Count; k++ )
				{
					var v = Data.AddressesSuper[k];
					if ( v != null && Find( v, address, true ) )
					{
						Data.AddressesSuper[k] = null;
					}
				}
			}
			else
			{
				for ( var k = 0; k < Data.Addresses.Count; k++ )
				{
					var v = Data.Addresses[k];
					if ( v != null && Find( v, address, true ) )
					{
						Data.Addresses[k] = null;
					}
				}
			}
			var addresses = new List<string?> { address };
			// Keep the last 15 dialled addresses in cache...
			if ( IsSuper )
			{
				var k = 1;
				foreach ( var v in Data.AddressesSuper.Where( a => a != null ) ) // table.ClearKeys
				{
					if ( k < 15 ) addresses.Add( v );
					k++;
				}
				Data.AddressSuper = address;
				Data.AddressesSuper = addresses;
			}
			else
			{
				var k = 1;
				foreach ( var v in Data.Addresses.Where( a => a != null ) ) // table.ClearKeys
				{
					if ( k < 15 ) addresses.Add( v );
					k++;
				}
				Data.Address = address;
				Data.Addresses = addresses;
			}
			// Clear old choices first!
			VGUI.AddressMultiChoice.Choices = new();
			// Now, add the choices!
			if ( IsSuper )
			{
				foreach ( var v in Data.AddressesSuper )
				{
					VGUI.AddressMultiChoice.AddChoice( v! );
				}
			}
			else
			{
				foreach ( var v in Data.Addresses )
				{
					VGUI.AddressMultiChoice.AddChoice( v! );
				}
			}
			if ( OnDial != null ) OnDial( Entity, address, VGUI.DialTypeCheckbox.GetChecked() );
		}
		else
		{
			surface.PlaySound( Sounds["Warning"] );
		}
	}

	//################# Perform the layout @aVoN
	public override void PerformLayout() => PerformLayout( W, H );

	public void PerformLayout( double w, double h )
	{
		if ( VGUI == null || VguiPos == null ) return;
		// The Address List
		VGUI.AddressListView.SetSize( w, h - VguiPos[0] );
		// Fix a bug in the DListView: We will redraw it's Lines to fit to the altered size!
		VGUI.AddressListView.DataLayout();
		// The Address Label
		var (lw, lh) = VGUI.AddressLabel.GetSize();
		VGUI.AddressLabel.SetPos( w - VguiPos[1] + Correct_pos - lw, 0 );
		// The Address TextEntry
		VGUI.AddressMultiChoice.SetPos( w - VguiPos[2] + Correct_pos, 0 );
		VGUI.DialTypeCheckbox.SetPos( w - 55, 3 );
		// The Dial Button
		VGUI.DialImageButton.SetPos( w - 40, 2 );
		// The Abort Button
		VGUI.AbortDialImageButton.SetPos( w - 20, 2 );
	}

	//################# The necessary Entity, this panel comes along with (the gate) @aVoN
	public void LoadSettings()
	{
		//##### Search text
		VGUI.SearchTextEntry.SetText( Data.LastSearchText ?? "" );
		var caret_pos = Math.Clamp( VGUI.AddressMultiChoice.TextEntry.GetCaretPos(), 0, Data.Address.Length );
		if ( IsSuper )
		{
			caret_pos = Math.Clamp( VGUI.AddressMultiChoice.TextEntry.GetCaretPos(), 0, Data.AddressSuper.Length );
			VGUI.AddressMultiChoice.TextEntry.SetText( Data.AddressSuper );
		}
		else
		{
			var txt = Data.Address;
			if ( txt.Length > 6 && LocalGate )
			{
				txt = sub( txt, 1, 6 );
			}
			VGUI.AddressMultiChoice.TextEntry.SetText( txt );
		}
		VGUI.AddressMultiChoice.TextEntry.SetCaretPos( caret_pos );
		//##### The searchfield has been reset - Update the list
		//self:RefreshList(true);
		// "SetEntity" normally also means, we are getting "opened". So use this as an event and make the TextEntry focussed (for diallign a gate)
		VGUI.AddressMultiChoice.TextEntry.RequestFocus();
	}

	//################# Get group/type name by AlexALX
	public string GetGroupName( string g )
	{
		var name = SGLanguage.GetMessage( "stargate_vgui_grpc" );
		if ( g == "M@" )
		{
			name = SGLanguage.GetMessage( "stargate_vgui_grp1" );
		}
		else if ( g == "P@" )
		{
			name = SGLanguage.GetMessage( "stargate_vgui_grp2" );
		}
		else if ( g == "I@" )
		{
			name = SGLanguage.GetMessage( "stargate_vgui_grp3" );
		}
		else if ( g == "OT" )
		{
			name = SGLanguage.GetMessage( "stargate_vgui_grp8" );
		}
		else if ( g == "O@" )
		{
			name = SGLanguage.GetMessage( "stargate_vgui_grp4" );
		}
		else if ( g == "U@#" )
		{
			name = SGLanguage.GetMessage( "stargate_vgui_grp5" );
		}
		else if ( g == "SGI" )
		{
			name = SGLanguage.GetMessage( "stargate_vgui_grp6" );
		}
		else if ( g == "DST" )
		{
			name = SGLanguage.GetMessage( "stargate_vgui_grp7" );
		}
		else if ( SG_CUSTOM_GROUPS != null && SG_CUSTOM_GROUPS.ContainsKey( g ) )
		{
			name = (string)SG_CUSTOM_GROUPS[g][0]!;
		}
		else if ( SG_CUSTOM_TYPES != null && SG_CUSTOM_TYPES.ContainsKey( g ) )
		{
			name = (string)SG_CUSTOM_TYPES[g][0]!;
		}
		else if ( g.Length == 3 )
		{
			name = SGLanguage.GetMessage( "stargate_vgui_grpc2" );
		}
		return name;
	}

	//################# Adds the gates to the AddressList @aVoN
	public void AddGatesToList( string? s )
	{
		if ( s == "" ) s = null;
		// Get the last selected gate:
		var line = VGUI.AddressListView.GetSelectedLine()?.K;
		object? last_address = null;
		if ( line != null )
		{
			last_address = VGUI.AddressListView.GetLine( line.Value )!.GetColumnText( 1 );
		}
		// Clear old view
		VGUI.AddressListView.Clear();
		if ( GroupAllowed )
		{
			var gates = new List<object?>();
			foreach ( var v in Gates )
			{
				// Never add the gate we are dialling from to this panel
				if ( Convert.ToInt32( v["ent"] ) != Entity.EntIndex() && v["private"] is not true )
				{
					var address = (string)v["address"]!;
					var group = (string)v["group"]!;
					var locale = v["locale"] is true;
					Entity ent0 = Entity;
					if ( Entity.IsStargate == true )
					{
						ent0 = Entity;
					}
					else if ( Entity.IsDHD == true )
					{
						ent0 = Entity.GetParent()!;
					}
					var ent = ent0 as StargateBaseCl;
					if ( address != "" && group != "" && IsValid( ent ) && ( !locale && !ent!.GetLocale() && !LocalGate || ( ent!.GetGateGroup() == group || (string?)v["class"] == "stargate_universe" && ent.GetClass() == "stargate_universe" ) ) && ( address != ent.GetGateAddress() || group != ent.GetGateGroup() ) )
					{
						var range = ( ent.GetPos() - (Vec3)v["pos"]! ).Length;
						var c_range = ent.GetNetworkedInt( "SGU_FIND_RANDE" ); // GetConVar("stargate_sgu_find_range"):GetInt();
						if ( ent.GetGateGroup() != group && ( (string?)v["class"] != "stargate_universe" || ent.GetClass() != "stargate_universe" ) || c_range > 0 && range > c_range && ent.GetGateGroup().Length == 3 )
						{
							if ( locale || ent.GetLocale() ) continue;
							if ( ent.GetGateGroup().Length == 3 && group.Length == 3 || ent.GetGateGroup().Length == 2 && group.Length == 2 )
							{
								address = address + sub( group, 1, 1 );
							}
							else
							{
								address = address + group;
							}
							if ( group.Length == 2 && ent.GetGateGroup().Length == 3 )
							{
								address = address + "#";
							}
						}
						var address2 = sub( address.Replace( "#", "" ) + "#", 1, 9 );
						var name = (string)v["name"]!;
						if ( !table.HasValue( gates, address ) && ( !ent.GetNWBool( "Chev9Special" ) || address2.Length == 9 ) && ( s == null || ( Find( address, s ) || ( name != "" && Find( name, s ) ) ) ) )
						{
							if ( name == "" ) name = "N/A";
							string blocked = "false", energy = "true";
							if ( v["blocked"] is true ) blocked = "true";
							if ( !ent.CheckEnergy( (Vec3?)v["pos"], address2.Length ) ) energy = "false";
							VGUI.AddressListView.AddLine( address2, address, GetGroupName( group ), name, blocked, energy );
							gates.Add( address );
						}
					}
				}
			}
		}
		else if ( IsSuper )
		{
			foreach ( var v in Gates )
			{
				// Never add the gate we are dialling from to this panel
				if ( Convert.ToInt32( v["ent"] ) != Entity.EntIndex() && v["private"] is not true )
				{
					var address = (string)v["address"]!;
					Entity ent0 = Entity;
					if ( Entity.IsStargate == true )
					{
						ent0 = Entity;
					}
					else if ( Entity.IsDHD == true )
					{
						ent0 = Entity.GetParent()!;
					}
					var ent = ent0 as StargateBaseCl;
					if ( address != "" && IsValid( ent ) )
					{
						var name = (string)v["name"]!;
						if ( s == null || ( Find( address, s ) || ( name != "" && Find( name, s ) ) ) )
						{
							if ( name == "" ) name = "N/A";
							var energy = "true";
							if ( !ent!.CheckEnergy( (Vec3?)v["pos"], address.Length + 1 ) ) energy = "false";
							VGUI.AddressListView.AddLine( address, name, energy );
						}
					}
				}
			}
		}
		else
		{
			var g = Entity;
			foreach ( var v in Gates )
			{
				// Never add the gate we are dialling from to this panel
				if ( Convert.ToInt32( v["ent"] ) != Entity.EntIndex() && v["private"] is not true )
				{
					var address = (string)v["address"]!;
					if ( address != "" )
					{
						if ( IsValid( g ) )
						{
							var range = ( g.GetPos() - (Vec3)v["pos"]! ).Length;
							var c_range = g.GetNetworkedInt( "SGU_FIND_RANDE" ); // GetConVar("stargate_sgu_find_range"):GetInt();
							if ( v["galaxy"] is true || g.GetGalaxy() ||
							   (string?)v["class"] == "stargate_universe" && g.GetClass() == "stargate_universe" &&
							   c_range > 0 && range > c_range )
							{
								address = address + "@";
							}
							if ( (string?)v["class"] == "stargate_atlantis" && g.GetClass() == "stargate_atlantis" && address.Length == 7 && g.GetGalaxy() && v["galaxy"] is true )
							{
								address = (string)string_Explode( "@", address )[0]!;
							}
							if ( address.Length == 7 && g.GetGalaxy() && v["galaxy"] is true && ( ( (string?)v["class"] != "stargate_atlantis" && g.GetClass() != "stargate_atlantis" ) &&
							   ( (string?)v["class"] != "stargate_universe" && g.GetClass() != "stargate_universe" ) ) )
							{
								address = (string)string_Explode( "@", address )[0]!;
							}
							if ( ( (string?)v["class"] == "stargate_universe" && g.GetClass() != "stargate_universe" ) || //#address == 7 and
							   ( (string?)v["class"] != "stargate_universe" && g.GetClass() == "stargate_universe" ) )
							{
								address = (string)string_Explode( "@", address )[0]! + "@!";
							}
						}
						var name = (string)v["name"]!;
						Entity ent0 = Entity;
						if ( IsValid( Entity ) && Entity.IsDHD == true )
						{
							ent0 = Entity.GetParent()!;
						}
						var ent = ent0 as StargateBaseCl;
						if ( IsValid( ent ) && ( s == null || ( Find( address, s ) || ( name != "" && Find( name, s ) ) ) ) )
						{
							if ( name == "" ) name = "N/A";
							var address2 = sub( address.Replace( "#", "" ) + "#", 1, 9 );
							if ( CanDialGroups || address.Length == 6 )
							{
								string blocked = "false", energy = "true";
								if ( IsValid( g ) && v["blocked"] is true ) blocked = "true";
								if ( !ent!.CheckEnergy( (Vec3?)v["pos"], address2.Length ) ) energy = "false";
								VGUI.AddressListView.AddLine( address2, address, name, blocked, energy );
							}
						}
					}
				}
			}
		}
		if ( IsSuper )
		{
			ApplyColor( this );
		}
		else
		{
			ApplyGlyphs( this, !GroupSystem );
		}
		if ( last_address != null )
		{
			foreach ( var v in VGUI.AddressListView.Lines.Values ) // pairs( self.VGUI.AddressListView.Lines )
			{
				if ( Lua.RawEq( v.GetColumnText( 1 ), last_address ) )
				{
					v.SetSelected( true );
					break;
				}
			}
		}

		SortColumns();
	}

	/// <summary>string.Explode(separator, str): the parts (1 based in the Lua: [0] is address[1]).</summary>
	static string[] string_Explode( string separator, string str ) => str.Split( separator );

	public void SortColumns()
	{
		// GetCookie returns the stored string once the cookie exists: "1" == 1 is false in Lua
		var desc = Lua.RawEq( GetCookie( "ColumnSortDesc", (object)1.0 ), 1.0 ) ? true : false;
		var cs = GetCookie( "ColumnSort", (object)1.0 );
		var col = (int)( cs is double cd ? cd : tonumber( cs as string ?? "" ) ?? 0 );
		VGUI.AddressListView.CallSortByColumn( col, desc );
		// fix for column click
		for ( var i = 0; i < VGUI.AddressListView.Columns.Count; i++ )
		{
			var k = i + 1;
			var v = VGUI.AddressListView.Columns[i];
			if ( k == col )
			{
				v.SetDescending( !desc );
				break;
			}
		}
	}

	//################# If DHD is concept added by AlexALX
	public bool IsConcept( Entity? ent )
	{
		if ( !IsValid( Entity ) ) return false;
		if ( Entity.GetNetworkedInt( "Point_of_Origin", 0 ) == 1 )
		{
			return true;
		}
		else if ( Entity.GetNetworkedInt( "Point_of_Origin", 0 ) >= 2 )
		{
			return false;
		}
		foreach ( var v in FindDHD()! )
		{
			if ( v.IsValid() && v.GetClass() == "dhd_concept" )
			{
				return true;
			}
		}
		if ( FindDHD()!.Count == 0 ) return true;
		return false;
	}

	//################# Find's all DHD's which may call this gate @aVoN
	public List<Entity>? FindDHD()
	{
		if ( !IsValid( Entity ) ) return null;
		var pos = Entity.GetPos();
		var dhd = new List<Entity>();
		var DHDRange = StarGateCfg.Get( "dhd", "range", 1000.0 );
		foreach ( var v in ents.FindByClass( "dhd_*" ) )
		{
			if ( StargateBaseCl.IsGroupDHD( v ) )
			{
				var e_pos = v.GetPos();
				var dist = ( e_pos - pos ).Length; // Distance from DHD to this stargate
				if ( dist <= DHDRange )
				{
					// Check, if this DHD really belongs to this gate
					var add = true;
					foreach ( var gate in GetGates() )
					{
						if ( Convert.ToInt32( gate["ent"] ) != Entity.EntIndex() && ( (Vec3)gate["pos"]! - e_pos ).Length < dist )
						{
							add = false;
							break;
						}
					}
					if ( add )
					{
						dhd.Add( v );
					}
				}
			}
		}
		return dhd;
	}

	//################# Refreshs the list of the panel
	public void RefreshList( bool update = false )
	{
		if ( update )
		{
			Gates = GetGates();
		}
		AddGatesToList( VGUI.SearchTextEntry.GetValueString() );
	}

	//################# Finds needle (n) in haystack (h). Setting letters to true will search for the occurance of all letters (no matter in what order they are) @aVoN
	public bool Find( string h, string n, bool letters_ = false )
	{
		h = h.ToUpperInvariant();
		n = n.ToUpperInvariant();
		if ( letters_ )
		{
			var letters = TrimExplode( gsub( n, "[^0-9A-Z@]" ) ); // Removes illegal chars, because "letters" is only used for addresses in here
			foreach ( var v in letters )
			{
				if ( !hfind( h, v ) ) return false;
			}
			return true;
		}
		else
		{
			var words = StarGateCfg.TrimExplode( LuaPattern.Gsub( n, "[%s]+", " " ).Result, " " ); // Remove any space character (maybe multiple) with only one
			foreach ( var v in words )
			{
				if ( !hfind( h, v ) ) return false;
			}
			return true;
		}
	}

	//################# Get every valid gates by AlexALX
	public List<Dictionary<string, object?>> GetGates()
	{
		var gates = new List<Dictionary<string, object?>>();
		foreach ( var v in StargateMenus.StarGate_GetAll.Values )
		{
			// v.groupgate is the number of net.ReadBit: 0 is true in Lua as well
			if ( IsSuper && (string?)v["class"] == "stargate_supergate" || !IsSuper && v["groupgate"] != null )
			{
				gates.Add( v );
			}
		}
		return gates;
	}

	//################# Think @aVoN
	public override void OnThink()
	{
		// Do the search, but delayed
		if ( Data.LastSearchTyped != null && CurTime() - Data.LastSearchTyped > 0.5 )
		{
			Gates = GetGates(); // First, refresh stargates!
			AddGatesToList( Data.LastSearchText );
			Data.LastSearchTyped = null;
			LastSelected = null;
		}
	}

	//################# Get DialType checkbox status by AlexALX
	public bool GetDialType()
	{
		return VGUI.DialTypeCheckbox.GetChecked();
	}

	//################# Get DialType checkbox status by AlexALX
	public void SetDialType( object? set )
	{
		var b = set is not (null or false);
		VGUI.DialTypeCheckbox.SetChecked( b );
		if ( b )
		{
			VGUI.DialTypeCheckbox.SetValue( 1.0 );
		}
		else
		{
			VGUI.DialTypeCheckbox.SetValue( 0.0 );
		}
	}
}
