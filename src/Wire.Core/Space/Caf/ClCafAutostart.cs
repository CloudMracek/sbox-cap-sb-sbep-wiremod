using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Space.Caf;

/// <summary>A popup of the client CAF (the `obj` table of AddPopup).</summary>
public sealed class CafPopup
{
	public string message = "", location = "top";
	public double time;
	public WireColor color = new( 255, 255, 255, 255 );
}

/// <summary>
/// lua/autorun/client/cl_caf_autostart.lua. The client `CAF` table of a world (<see cref="OfClient"/>): its fields are those of the same
/// class as the server table (sv_caf_autostart.lua, SvCafAutostart.cs), with <see cref="IsClient"/> set. The two realms of the Lua are two
/// instances here (one process holds both); the names the server file already has (OnAddonDestruct, OnAddonConstruct,
/// OnAddonExtraOptionChange) carry the suffix Cl in this file.
/// </summary>
public sealed partial class CAF2
{
	/// <summary>The client CAF of a world: made on first use (the file is run when the client joins).</summary>
	public static CAF2 OfClient( WireWorld w )
	{
		if ( w.Globals.TryGetValue( ClientKey, out var o ) ) return (CAF2)o;
		var g = GmodWorld.For( w );
		VguiControls.Register(); // the files of lua/vgui
		var c = new CAF2 { IsClient = true };
		w.Globals[ClientKey] = c;
		g.Enter();
		c.cl_caf_autostart();
		return c;
	}

	/// <summary>The files of caf/core/client and caf/addons/client (the client file.Find + include loops), by Lua path.</summary>
	public static readonly SortedDictionary<string, Action<CAF2>> ClientIncludes = new( new IncludeOrder() )
	{
		["caf/core/client/cl_tab.lua"] = ClTab.Include,
		["caf/core/client/module_loader.lua"] = ClModuleLoader.Include,
		["caf/languagevars/defaults.lua"] = LanguageVarsDefaults.Include,
		["caf/addons/client/lifesupport.lua"] = LifeSupportClient.Include,
		["caf/addons/client/lifesupport1.lua"] = LifeSupport1Client.Include,
		["caf/addons/client/lifesupport2.lua"] = LifeSupport2Client.Include,
		["caf/addons/client/lsents.lua"] = LsEntsClient.Include,
		["caf/addons/client/resdistrib1.lua"] = ResDistrib1Client.Include,
		["caf/addons/client/resdistrib2.lua"] = ResDistrib2Client.Include,
		["caf/addons/client/resourcedistribution.lua"] = RdClient.Include,
		["caf/addons/client/spacebuild.lua"] = SbClient.Include,
	};

	// local gmod_version_required = 145; (the const of SvCafAutostart.cs, shared by the two realms of the class)
	/// <summary>if ( VERSION < gmod_version_required ) then error(...) end: runs when the file loads (cl_caf_autostart)</summary>
	static void cl_CheckGmodVersion()
	{
		if ( VERSION < gmod_version_required )
		{
			error( "SB CORE: Your gmod is out of date: found version " ); // error("SB CORE: Your gmod is out of date: found version ", VERSION, "required ", gmod_version_required)
		}
	}

	// CAF2.StartingUp = false;
	public bool HasInternet = false;
	public bool InternetEnabled = true; //Change this to false if you crash when CAF2 loads clientside

	//Derma stuff
	Dictionary<string, Dictionary<string, Dictionary<string, object?>>>? MainInfoMenuData = null;

	readonly Dictionary<string, CafPopup?> displaypopups = new();
	readonly Dictionary<string, List<CafPopup>> popups = new();
	readonly List<CafPopup> MessageLog = new();

	//PopupSettings
	const string Font = "GModCAFNotify";
	//End popupsettings

	void cl_caf_autostart()
	{
		cl_CheckGmodVersion();
		surface.CreateFont( "GModCAFNotify", new() { ["font"] = "verdana", ["size"] = 15.0, ["weight"] = 600.0 } );

		//nederlands, english

		// (the Lua includes sh_general_caf.lua with CAF2.CAF3 set: the fields of this class)
		InitCustomStatusSaving();
		ShGeneralCaf_Load();

		// Synchronize language with gmod interface
		SaveVar( "CAF_LANGUAGE", GetConVar( "gmod_language" ).GetString() );

		net.Receive( "CAF_Addon_Construct", len => ConstructAddon( len, null ) );
		net.Receive( "CAF_Addon_Destruct", len => DestructAddon( len, null ) );
		net.Receive( "CAF_Start_true", len => Start( len, null ) );
		net.Receive( "CAF_Start_false", len => endStart( len, null ) );

		hook.Add( "HUDPaint", "CAF_Core_POPUPS", args => { DrawPopups(); return null; } );

		hook.Add( "PopulateToolMenu", "Caf_OpenMenu_AddMenu", args => { CreateMenu(); return null; } );
		concommand.Add( "Main_CAF_Menu", ( ply, cmd, a ) => OpenMainMenu() );

		net.Receive( "CAF_Addon_POPUP", len => ProccessMessage( len, null ) );

		//CAF = CAF2

		//Include clientside files

		//Core / languagevars / Addons: file.Find + include (translated files registered in ClientIncludes, in file name order)
		foreach ( var (path, include) in ClientIncludes.ToArray() )
		{
			Msg( GetLangVar( "Loading" ) + ": " + path + "..." );
			try { include( this ); Msg( "Loaded: Successfully\n" ); }
			catch ( Exception PCallError ) { ErrorOffStuff( PCallError.Message ); }
		}
	}

	void OnAddonDestructCl( string? name )
	{
		if ( name == null ) return;
		if ( GetAddonStatus( name ) == true )
		{
			bool ok = true; bool err = false;
			try { err = Addons[name].__Destruct().Ok; } catch ( Exception ) { ok = false; }
			if ( !ok )
			{
				WriteToDebugFile( "CAF_Destruct", "Couldn't call destructor for " + name + " error: " + "\n" );
				AddPopup( GetLangVar( "Error unloading Addon" ) + ": " + GetLangVar( name ), "top", colors.red );
			}
			else
			{
				if ( err )
				{
					AddPopup( GetLangVar( "Addon" ) + ": " + GetLangVar( name ) + " " + GetLangVar( "got disabled" ), "top", colors.green );
				}
				else
				{
					AddPopup( GetLangVar( "An error occured when trying to disable Addon" ) + ": " + GetLangVar( name ), "top", colors.red );
				}
			}
		}
		if ( !StartingUp )
		{
			foreach ( var v in hooks["OnAddonDestruct"].ToArray() )
			{
				try { v( name ); }
				catch ( Exception err ) { WriteToDebugFile( "CAF_Hooks", "OnAddonDestruct Error " + err.Message + "\n" ); }
			}
			RefreshMainMenu();
		}
	}

	void OnAddonConstructCl( string? name )
	{
		if ( name == null ) return;
		if ( GetAddonStatus( name ) != true )
		{
			if ( Addons.TryGetValue( name, out var addon ) )
			{
				bool test = true; bool err = false;
				try { err = addon.__Construct().Ok; } catch ( Exception ) { test = false; }
				if ( !test )
				{
					WriteToDebugFile( "CAF_Construct", "Couldn't call constructor for " + name + " error: " + "\n" );
					AddPopup( GetLangVar( "Error loading Addon" ) + ": " + GetLangVar( name ), "top", colors.red );
				}
				else
				{
					if ( err )
					{
						AddPopup( GetLangVar( "Addon" ) + ": " + GetLangVar( name ) + " " + GetLangVar( "got enabled" ), "top", colors.green );
					}
					else
					{
						AddPopup( GetLangVar( "An error occured when trying to enable Addon" ) + ": " + GetLangVar( name ), "top", colors.red );
					}
				}
			}
		}
		if ( !StartingUp )
		{
			foreach ( var v in hooks["OnAddonConstruct"].ToArray() )
			{
				try { v( name ); }
				catch ( Exception err ) { WriteToDebugFile( "CAF_Hooks", "OnAddonConstruct Error " + err.Message + "\n" ); }
			}
			RefreshMainMenu();
		}
	}

	object? OnAddonExtraOptionChangeCl( string? AddonName, string? OptionName, object? NewStatus )
	{
		if ( AddonName == null || OptionName == null ) return null; // nil, CAF.GetLangVar("Missing Argument")
		foreach ( var v in hooks["OnAddonExtraOptionChange"].ToArray() )
		{
			try { v( AddonName, OptionName, NewStatus ); }
			catch ( Exception err ) { WriteToDebugFile( "CAF_Hooks", "OnAddonExtraOptionChange Error " + err.Message + "\n" ); }
		}
		return null;
	}

	//Server-Client Synchronisation
	public void ConstructAddon( int len, Entity? client )
	{
		var name = net.ReadString();
		OnAddonConstructCl( name );
		//RunConsoleCommand("Main_CAF_Menu");
	}

	public void DestructAddon( int len, Entity? client )
	{
		var name = net.ReadString();
		OnAddonDestructCl( name );
		//RunConsoleCommand("Main_CAF_Menu");
	}

	public void Start( int len, Entity? client )
	{
		StartingUp = true;
	}

	public void endStart( int len, Entity? client )
	{
		StartingUp = false;
	}

	void DrawPopups()
	{
		if ( GetConVarString( "cl_hudversion" ) == "" )
		{
			if ( displaypopups.GetValueOrDefault( "top" ) is { } top_ )
			{
				var obj = top_;
				surface.SetFont( Font );
				var (width, height) = surface.GetTextSize( obj.message );
				width = width + 16;
				height = height + 16;
				var left = (ScrW() / 2) - (width / 2);
				var top = 0.0;
				draw.RoundedBox( 4, left - 1, top, width + 2, height + 2, obj.color );
				draw.RoundedBox( 4, left, top + 1, width, height, Color( 0, 0, 0, 150 ) );
				draw.DrawText( obj.message, Font, left + 8, top + 9, obj.color, 0 );
			}
			if ( displaypopups.GetValueOrDefault( "left" ) is { } left_ )
			{
				var obj = left_;
				surface.SetFont( Font );
				var (width, height) = surface.GetTextSize( obj.message );
				width = width + 16;
				height = height + 16;
				var left = 0.0;
				var top = ScrH() * 2 / 3;
				draw.RoundedBox( 4, left, top - 1, width + 2, height + 2, obj.color );
				draw.RoundedBox( 4, left + 1, top, width, height, Color( 0, 0, 0, 150 ) );
				draw.DrawText( obj.message, Font, left + 9, top + 8, obj.color, 0 );
			}
			if ( displaypopups.GetValueOrDefault( "right" ) is { } right_ )
			{
				var obj = right_;
				surface.SetFont( Font );
				var (width, height) = surface.GetTextSize( obj.message );
				width = width + 16;
				height = height + 16;
				var left = ScrW() - width;
				var top = ScrH() * 2 / 3;
				draw.RoundedBox( 4, left - 1, top - 1, width + 2, height + 2, obj.color );
				draw.RoundedBox( 4, left, top, width, height, Color( 0, 0, 0, 150 ) );
				draw.DrawText( obj.message, Font, left + 8, top + 8, obj.color, 0 );
			}
			if ( displaypopups.GetValueOrDefault( "bottom" ) is { } bottom_ )
			{
				var obj = bottom_;
				surface.SetFont( Font );
				var (width, height) = surface.GetTextSize( obj.message );
				width = width + 16;
				height = height + 16;
				var left = (ScrW() / 2) - (width / 2);
				var top = ScrH() - height;
				draw.RoundedBox( 4, left - 1, top - 2, width + 2, height + 2, obj.color );
				draw.RoundedBox( 4, left, top - 1, width, height, Color( 0, 0, 0, 150 ) );
				draw.DrawText( obj.message, Font, left + 8, top + 7, obj.color, 0 );
			}
		}
	}

	string MessageOfTheDay()
	{
		return "Welcome to CAF\nYou are using version " + Lua.Num( version );
	}

	//local function ShowNextTopMessage()
	void ShowNextPopupMessage()
	{
		var ply = LocalPlayer();
		var locations = new[] { "top", "left", "right", "bottom" };
		foreach ( var v in locations )
		{
			if ( displaypopups.GetValueOrDefault( v ) == null && popups.TryGetValue( v, out var list ) && list.Count > 0 )
			{
				var obj = list[0];
				list.RemoveAt( 0 );
				if ( ply != null )
				{
					ply.ChatPrint( obj.message + "\n" );
				}
				else
				{
					Msg( obj.message + "\n" );
				}
				displaypopups[v] = obj;
				timer.Simple( obj.time, () => ClearPopup( obj ) );
			}
		}
	}

	//function ClearTopTextMessage(obj)
	public void ClearPopup( CafPopup? obj )
	{
		if ( obj != null )
		{
			displaypopups[obj.location] = null;
		}
		if ( popups[obj!.location].Count > 0 )
		{
			ShowNextPopupMessage();
		}
	}

	//function AddTopInfoMessage(message)
	public void AddPopup( string? message, string? location = null, WireColor? color = null, double? displaytime = null )
	{
		var obj = new CafPopup();
		var allowedlocations = new List<string> { "top", "left", "right", "bottom" };
		location = location ?? "top";
		if ( !allowedlocations.Contains( location ) )
		{
			location = "top";
		}
		obj.message = message ?? "Corrupt Message";
		obj.location = location ?? "top";
		obj.time = displaytime ?? 1;
		obj.color = color ?? colors.white;
		if ( !popups.ContainsKey( location ) )
		{
			popups[location] = new();
		}
		popups[location].Add( obj );
		MessageLog.Add( obj );
		ShowNextPopupMessage();
	}

	Panel GetHelpPanel( Panel frame )
	{
		var panel = vgui.Create( "DPanel", frame );
		panel.StretchToParent( 6, 80, 6, 6 );

		var LeftTree = vgui.Create( "DTree", panel );
		LeftTree.SetSize( 200, panel.GetTall() - 2 );
		LeftTree.SetPos( 15, 1 );

		var RightPanel = vgui.Create( "DPanel", panel );
		RightPanel.SetSize( panel.GetWide() - 230, panel.GetTall() - 2 );
		RightPanel.SetPos( 220, 1 );

		if ( MainInfoMenuData == null )
		{
			MainInfoMenuData = new();
			if ( Addons.Count > 0 )
			{
				foreach ( var (k, v) in Addons )
				{
					// local ok, err = pcall(v.GetMenu): an addon without GetMenu raises "attempt to call a nil value" (pcall: ok is false)
					if ( !v.HasGetMenu ) continue;
					Dictionary<string, Dictionary<string, object?>>? err;
					try { err = v.GetMenu(); } catch ( Exception ) { continue; }
					if ( err != null )
					{
						MainInfoMenuData[k] = err;
					}
				}
			}
		}
		LeftTree.Clear();
		//Fill the Tree
		if ( MainInfoMenuData.Count > 0 )
		{
			foreach ( var (k, v) in MainInfoMenuData )
			{
				//Addon Info
				var title = k;
				var node = LeftTree.AddNode( title );
				//node.Icon:SetImage(devlist.icon)
				foreach ( var (l, w) in v )
				{
					//Sub Menu's
					var Node = node.AddNode( l );
					Node.DoClick = btn =>
					{
						if ( w.GetValueOrDefault( "hasmenu" ) is { } hasmenu && !(hasmenu is bool hb && !hb) )
						{
							//To Implement
						}
						else if ( HasInternet && w.GetValueOrDefault( "interneturl" ) is string interneturl )
						{
							var HTMLTest = vgui.Create( "HTML", RightPanel );
							HTMLTest.StretchToParent( 10, 10, 10, 10 );
							HTMLTest.OpenURL( interneturl );
						}
						else if ( w.GetValueOrDefault( "localurl" ) is string localurl )
						{
							var HTMLTest = vgui.Create( "HTML", RightPanel );
							HTMLTest.StretchToParent( 10, 10, 10, 10 );
							HTMLTest.SetHTML( gmfile.Read( localurl ) ?? "" );
						}
					};
					Node.DoRightClick = btn =>
					{
						// To Implement
					};
					foreach ( var (m, x_) in w )
					{
						//Links in submenu
						var cnode = Node.AddNode( m );
						var x = x_ as Dictionary<string, object?> ?? new();
						cnode.DoClick = btn =>
						{
							if ( x.GetValueOrDefault( "hasmenu" ) is { } hasmenu && !(hasmenu is bool hb && !hb) )
							{
								//To Implement
							}
							else if ( HasInternet && x.GetValueOrDefault( "interneturl" ) is string interneturl )
							{
								RightPanel.Clear();
								var HTMLTest = vgui.Create( "HTML", RightPanel );
								HTMLTest.StretchToParent( 10, 10, 10, 10 );
								HTMLTest.OpenURL( interneturl );
							}
							else if ( x.GetValueOrDefault( "localurl" ) is string localurl )
							{
								RightPanel.Clear();
								var HTMLTest = vgui.Create( "HTML", RightPanel );
								HTMLTest.StretchToParent( 10, 10, 10, 10 );
								HTMLTest.SetHTML( gmfile.Read( localurl ) ?? "" );
							}
						};
						cnode.DoRightClick = btn =>
						{
							// To Implement
						};
					}
				}
			}
		}
		return panel;
	}

	public bool Notice( string? message, string? title = null )
	{
		if ( message == null ) return false;
		if ( title == null ) title = "Notice";
		var dfpopup = vgui.Create( "DFrame" );
		dfpopup.SetDeleteOnClose();
		dfpopup.SetDraggable( false );
		dfpopup.SetTitle( title );

		var lbl = vgui.Create( "DLabel", dfpopup );
		lbl.SetPos( 10, 25 );
		lbl.SetText( message );
		lbl.SizeToContents();

		dfpopup.SetSize( lbl.GetWide() + 19, lbl.GetTall() + 35 );
		dfpopup.Center();
		dfpopup.MakePopup();
		return true;
	}

	Panel GetClientMenu( Panel contentpanel )
	{
		//Create clientside menu here => Language settings, ...
		var panel = vgui.Create( "DPanel", contentpanel );
		double x = 10;
		double y = 0;

		//Title
		var lblTitle = vgui.Create( "DLabel", panel );
		lblTitle.SetText( GetLangVar( "Clientside CAF Options" ) );
		lblTitle.SizeToContents();
		lblTitle.SetPos( x, y );

		y = y + 20;
		// Language Selection
		var lbl = vgui.Create( "DLabel", panel );
		lbl.SetText( GetLangVar( "Language" ) + ":" );
		lbl.SizeToContents();
		lbl.SetPos( x, y );

		x = x + lbl.GetWide() + 2;

		var selection = (DComboBox)vgui.Create( "DComboBox", panel );
		selection.SetPos( x, y );
		foreach ( var k in LANGUAGE!.Keys )
		{
			selection.AddChoice( k );
		}
		selection.OnSelect = ( self, index, value ) =>
		{
			currentlanguage = value;
			SaveVar( "CAF_LANGUAGE", value );
			Notice( GetLangVar( "Some Language Changes will only Show after a map reload!" ) );
		};
		selection.SetWide( 150 );

		y = y + 15;
		x = x - lbl.GetWide() - 5;
		//Other options here

		panel.SetSize( contentpanel.GetWide(), y + 10 );
		return panel;
	}

	/// <summary>The `v` table of AddCAFInfoToStatus: the core pretends to be an addon for the category header.</summary>
	sealed class CafCoreInfo : CafAddon
	{
		readonly CAF2 caf;
		public CafCoreInfo( CAF2 c ) { caf = c; }
		public override (double Version, string Str) GetVersion() => (caf.version, "Core");
		public override bool GetStatus() => true;
		public override bool? CanChangeStatus() => false;
		public override string? GetDisplayImage() => "icon16/application.png"; //Change to something else later on?
		public override (bool Ok, string? Msg) __Construct() => (true, null);
		public override (bool Ok, string? Msg) __Destruct() => (true, null);
	}

	void AddCAFInfoToStatus( Panel List )
	{
		List<string>? descriptiontxt = null;
		// if GetDescription then descriptiontxt = GetDescription() end   (GetDescription is no global: nil)

		var v = new CafCoreInfo( this );

		var cat = (DCAFCollapsibleCategory)vgui.Create( "DCAFCollapsibleCategory" );
		cat.Setup( "Custom Addon Framework", v );
		//cat:SetExtraButtonAction(function() frame:Close()  end)

		var contentpanel = vgui.Create( "DPanelList", cat );
		contentpanel.SetWide( List.GetWide() );
		Panel? clientMenu = null;
		// if GetClientMenu then clientMenu = GetClientMenu(contentpanel) end   (the local function above, which is not the global: nil)
		Panel? serverMenu = null;
		// if GetServerMenu then ... end   (no global: nil)

		//Start Add Custom Stuff
		double x = 0;
		double y = 0;
		var ply = LocalPlayer();
		//Version Check
		var versionupdatetext = vgui.Create( "DLabel", contentpanel );
		versionupdatetext.SetPos( x + 10, y );
		versionupdatetext.SetText( GetLangVar( "No Update Information Available" ) );
		versionupdatetext.SetTextColor( Color( 200, 200, 0, 200 ) );
		versionupdatetext.SizeToContents();

		y = y + 30;

		//ServerMenu
		if ( serverMenu != null )
		{
			serverMenu.SetPos( x, y );
			y = y + serverMenu.GetTall() + 15;
		}
		//Clientside menu
		if ( clientMenu != null )
		{
			clientMenu.SetPos( x, y );
			y = y + clientMenu.GetTall() + 15;
		}

		//Description
		if ( descriptiontxt != null )
		{
			y = AddDescription( contentpanel, List, descriptiontxt, x, y );
		}
		contentpanel.SetTall( y );
		//End Add Custom Stuff
		cat.SetContents( contentpanel );
		cat.SizeToContents();
		cat.InvalidateLayout();
		cat.SetExpanded( true );
		List.AddItem( cat );
	}

	/// <summary>The "Description" block both AddCAFInfoToStatus and GetStatusPanel have (the Lua writes it out twice); returns the new y.</summary>
	double AddDescription( Panel contentpanel, Panel List, List<string> descriptiontxt, double x, double y )
	{
		var list = vgui.Create( "DPanelList", contentpanel );
		list.SetPos( x, y );
		double size = 1;
		list.SetPadding( 10 );
		//Description Blank Line
		var lab = vgui.Create( "DLabel", list );
		lab.SetText( GetLangVar( "Description" ) + ":" );
		lab.SizeToContents();
		list.AddItem( lab );
		size = size + 1;
		//Description
		foreach ( var v in descriptiontxt )
		{
			lab = vgui.Create( "DLabel", list );
			lab.SetText( v );
			lab.SizeToContents();
			list.AddItem( lab );
			size = size + 1;
		}
		list.SetSize( List.GetWide() - 10, 15 * size );
		contentpanel.SizeToContents();
		y = y + (15 * size) + 15;
		return y;
	}

	Panel GetStatusPanel( Panel frame )
	{
		var panel = vgui.Create( "DPanel", frame );
		panel.PaintFunc = ( pnl, w, h ) =>
		{
			draw.RoundedBox( 8, 0, 0, w, h, Color( 0, 0, 0, 0 ) );
		};
		panel.StretchToParent( 6, 36, 6, 6 );
		var List = vgui.Create( "DPanelList", panel );
		List.EnableHorizontal( false );
		List.EnableVerticalScrollbar( true );
		List.SetPadding( 5 );
		List.SetSpacing( 5 );
		List.StretchToParent( 2, 2, 2, 2 );
		List.SetPos( 2, 2 );

		var iteration = 0;
		AddCAFInfoToStatus( List );

		iteration = iteration + 1;

		if ( Addons.Count > 0 )
		{
			foreach ( var (k, v) in Addons.ToArray() )
			{
				if ( v.IsVisible() ?? true )
				{
					iteration = iteration + 1;

					var descriptiontxt = v.GetDescription();
					//else
					//	descriptiontxt = {CAF.GetLangVar("No Description")};

					var cat = (DCAFCollapsibleCategory)vgui.Create( "DCAFCollapsibleCategory" );
					cat.Setup( k, v );
					//cat:SetExtraButtonAction(function() frame:Close()  end)

					var contentpanel = vgui.Create( "DPanelList", cat );
					contentpanel.SetWide( List.GetWide() );
					var clientMenu = v.GetClientMenu( contentpanel );
					var serverMenu = v.GetServerMenu( contentpanel );

					//Start Add Custom Stuff
					double x = 0;
					double y = 0;
					var ply = LocalPlayer();
					//Version Check
					var versionupdatetext = vgui.Create( "DLabel", contentpanel );
					versionupdatetext.SetPos( x + 10, y );
					versionupdatetext.SetText( GetLangVar( "No Update Information Available" ) );
					versionupdatetext.SetTextColor( Color( 200, 200, 0, 200 ) );
					versionupdatetext.SizeToContents();

					y = y + 30;

					//ServerMenu
					if ( serverMenu != null )
					{
						serverMenu.SetPos( x, y );
						y = y + serverMenu.GetTall() + 15;
					}
					//Clientside menu
					if ( clientMenu != null )
					{
						clientMenu.SetPos( x, y );
						y = y + clientMenu.GetTall() + 15;
					}

					//Description
					if ( descriptiontxt != null )
					{
						y = AddDescription( contentpanel, List, descriptiontxt, x, y );
					}
					contentpanel.SetTall( y );
					//End Add Custom Stuff
					cat.SetContents( contentpanel );
					cat.SizeToContents();
					cat.InvalidateLayout();
					/*if iteration == 1 then
						cat:SetExpanded(true)
					else*/
					cat.SetExpanded( false );
					//end
					List.AddItem( cat );
				}
			}
		}
		return panel;
	}

	public Panel GetMessageLogPanel( Panel frame )
	{
		//TODO Create it
		var panel = vgui.Create( "DPanel", frame );
		panel.StretchToParent( 6, 36, 6, 6 );
		var mylist = (DListView)vgui.Create( "DListView", panel );
		mylist.SetMultiSelect( false );
		mylist.SetPos( 1, 1 );
		mylist.StretchToParent( 2, 2, 2, 2 ); //SetSize(panel:GetWide()- 2, panel:GetTall()-2)
		var colum = mylist.AddColumn( "Time" );
		colum.SetFixedWidth( Math.Round( mylist.GetWide() * (0.5 / 5), MidpointRounding.AwayFromZero ) );
		colum = mylist.AddColumn( "Location" );
		colum.SetFixedWidth( Math.Round( mylist.GetWide() * (0.5 / 5), MidpointRounding.AwayFromZero ) );
		colum = mylist.AddColumn( "Message" );
		colum.SetFixedWidth( Math.Round( mylist.GetWide() * (4.0 / 5), MidpointRounding.AwayFromZero ) );
		foreach ( var v in MessageLog )
		{
			var line = mylist.AddLine( CurTime(), v.location, v.message );
			line.Columns[3].SetTextColor( v.color );
		}
		return panel;
	}

	Panel GetServerSettingsPanel( Panel frame )
	{
		var panel = vgui.Create( "DPanel", frame );
		panel.StretchToParent( 6, 36, 6, 6 );
		return panel;
	}

	Panel GetAboutPanel( Panel frame )
	{
		var panel = vgui.Create( "DPanel", frame );
		panel.StretchToParent( 6, 36, 6, 6 );
		//
		var mylist = (DListView)vgui.Create( "DListView", panel );
		mylist.SetMultiSelect( false );
		mylist.SetPos( 1, 1 );
		mylist.SetSize( panel.GetWide() - 2, panel.GetTall() - 2 );
		//local colum =  mylist:AddColumn( "")
		//colum:SetFixedWidth(5)
		var colum1 = mylist.AddColumn( "About" );
		colum1.SetFixedWidth( mylist.GetWide() - 5 );
		mylist.SortByColumnFn = ( _, _, _ ) =>
		{
		};
		////////////
		//Text//
		////////////
		mylist.AddLine( "Custom Addon Framework" );
		mylist.AddLine( "More info to be added" );
		mylist.AddLine( "" );
		mylist.AddLine( "Made by the Spacebuild Development Team" );
		mylist.AddLine( "Official website: https://github.com/spacebuild" );
		mylist.AddLine( "" );
		mylist.AddLine( "Spacebuild Enhancement Pack:" );
		mylist.AddLine( "https://github.com/spacebuild/sbep" );
		mylist.AddLine( "" );
		mylist.AddLine( "All Contributors:" );
		mylist.AddLine( "https://github.com/thrimbor/sbep/issues/1" );
		mylist.AddLine( "" );
		mylist.AddLine( "Menu fixed by Aperture Development" );
		mylist.AddLine( "Aperture Development Website: https://www.Aperture-Development.de" );
		//
		return panel;
	}

	public Panel? MainFrame = null;

	public void CloseMainMenu()
	{
		if ( MainFrame != null ) MainFrame.Close();
	}

	public void RefreshMainMenu()
	{
		if ( MainFrame != null )
		{
			OpenMainMenu();
		}
	}

	public void OpenMainMenu()
	{
		CloseMainMenu();
		MainFrame = vgui.Create( "DFrame" );
		MainFrame.SetDeleteOnClose();
		MainFrame.SetDraggable( false );
		MainFrame.SetTitle( "Custom Addon Framework Main Menu" );
		MainFrame.SetSize( ScrW() * 0.8, ScrH() * 0.9 );
		MainFrame.Center();
		var ContentPanel = vgui.Create( "DPropertySheet", MainFrame );
		ContentPanel.Dock( GmodConst.FILL );
		/*
			Comment: We need this function for "panel:StretchToParent" to work. Otherwise the panels wont be visible as they have the wrong size.

			https://wiki.garrysmod.com/page/Panel/Dock
		*/
		ContentPanel.InvalidateParent( true );

		ContentPanel.AddSheet( GetLangVar( "Installed Addons" ), GetStatusPanel( ContentPanel ), "icon16/application.png", true, true );
		ContentPanel.AddSheet( GetLangVar( "Info and Help" ), GetHelpPanel( ContentPanel ), "icon16/box.png", true, true );
		if ( LocalPlayer().IsAdmin() )
		{
			ContentPanel.AddSheet( GetLangVar( "Server Settings" ), GetServerSettingsPanel( ContentPanel ), "icon16/wrench.png", true, true );
		}
		ContentPanel.AddSheet( GetLangVar( "Message Log" ), GetMessageLogPanel( ContentPanel ), "icon16/wrench.png", true, true );
		ContentPanel.AddSheet( GetLangVar( "About" ), GetAboutPanel( ContentPanel ), "icon16/group.png", true, true );
		MainFrame.MakePopup();
	}

	//Panel
	static void BuildMenu( Panel panel ) // BuildMenu( Panel ): the parameter is called Panel in the Lua
	{
		panel.ClearControls();
		panel.AddControl( "Header", new() { ["Text"] = "Custom Addon Framework", ["Description"] = "Custom Addon Framework" } );
		panel.AddControl( "Button", new()
		{
			["Label"] = "Open Menu",
			["Text"] = "Custom Addon Framework",
			["Command"] = "Main_CAF_Menu",
		} );
	}

	static void CreateMenu()
	{
		spawnmenu.AddToolMenuOption( "Custom Addon Framework", "Custom Addon Framework", "MainInfoMenu", "Main Info Menu", "", "", BuildMenu, new() );
	}

	/// <summary>CAF2.POPUP(msg, location, color, displaytime) of the client file (the server's takes the player first).</summary>
	public void POPUP( string? msg, string? location = null, WireColor? color = null, double? displaytime = null )
	{
		if ( msg != null )
		{
			AddPopup( msg, location, color, displaytime );
		}
	}

	void ProccessMessage( int len, Entity? client )
	{
		var msg = net.ReadString();
		var location = net.ReadString();
		var r = net.ReadUInt( 8 );
		var g = net.ReadUInt( 8 );
		var b = net.ReadUInt( 8 );
		var a = net.ReadUInt( 8 );
		var displaytime = net.ReadUInt( 16 );
		var color = Color( r, g, b, a );
		POPUP( msg, location, color, displaytime );
	}
}
