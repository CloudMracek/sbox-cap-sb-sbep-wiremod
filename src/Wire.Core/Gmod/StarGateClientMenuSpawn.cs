using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Stargate;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Gmod;

// ======================================================================================================================================
// lua/stargate/client/menu.lua: the spawnmenu half (the cap_npc / cap_entity / cap_weapon content types, StargateAddTab, the "StargateTab"
// populate hook, info_page and StarGate.Hook.AddToolTab). The credits / settings panels and HasLatestVersion are in StarGateClientMenu.cs.
// ======================================================================================================================================
// GAP (data): the lists "CAP.Entity" / "CAP.Weapon" / "CAP.NPC" hold the ENT / SWEP / NPC tables in the Lua. Here "CAP.Entity" holds the class
// name (the ENT is a C# class), "CAP.Weapon" the Swep, "CAP.NPC" a table. MenuTable() reads those into the table the Lua code indexes
// (PrintName, Category, Author, Instructions, ClassName, Weapons, Name); the Lua then sets __ClassName / __enttype on it as it does on the ENT.
// GAP (UI): ContentIcon / ContentContainer / DTree are the recording panels of the shim; the engine layer draws them.

public static partial class StarGate
{
	/// <summary>The table the Lua indexes of an entry of a CAP list: a table as it is, a class name as the ENT of that class, a Swep as its SWEP table.</summary>
	static Dictionary<string, object?> MenuTable( string key, object? v )
	{
		switch ( v )
		{
			case Dictionary<string, object?> t:
				return t;
			case Swep w:
				return new Dictionary<string, object?>
				{
					["PrintName"] = w.PrintName, ["Category"] = w.Category, ["Author"] = w.Author, ["Instructions"] = w.Instructions,
					["ClassName"] = w.ClassName, // GAP: SWEP.ClassName is set by weapons.Register in GMod; the Swep of the list knows its class name only once it is made through the world
				};
			case string cls:
			{
				var ent = GmodWorld.Current.Instantiate( cls );
				var t = new Dictionary<string, object?> { ["ClassName"] = cls };
				foreach ( var f in new[] { "PrintName", "Category", "Author", "Instructions" } )
				{
					var val = ent?[f] ?? ( f == "PrintName" ? ( scripted_ents.GetStored( cls )?.t.GetValueOrDefault( f ) ?? GmodWorld.Current.PrintNameProvider?.Invoke( cls ) ) : null );
					if ( val != null ) t[f] = val;
				}
				return t;
			}
		}
		return new Dictionary<string, object?>();
	}

	static string? Str( Dictionary<string, object?> t, string k ) => t.TryGetValue( k, out var v ) && v != null ? Lua.ToStr( v ) : null;

	/// <summary>The ContentIcon every content type makes (the lines they have in common are written out in each Lua block; this is the SetAdminOnly function).</summary>
	static void SetAdminOnlyFn( ContentIcon self, bool admin )
	{
		if ( admin )
		{
			self.imgAdmin = vgui.Create( "DImage", self );
			self.imgAdmin.SetImage( "icon16/shield.png" );
			self.imgAdmin.SetSize( 16, 16 );
			self.imgAdmin.SetPos( self.GetWide() - 22, 5 );
			self.imgAdmin.SetTooltip( "Admin Only" );
		}
	}


	/// <summary>The three spawnmenu.AddContentType calls of the file.</summary>
	static void AddContentTypes()
	{
		spawnmenu.AddContentType( "cap_npc", ( container, obj ) =>
		{
			if ( !Truthy( obj.GetValueOrDefault( "material" ) ) ) return null;
			if ( !Truthy( obj.GetValueOrDefault( "nicename" ) ) ) return null;
			if ( !Truthy( obj.GetValueOrDefault( "spawnname" ) ) ) return null;

			var gmod_npcweapon = GetConVar( "gmod_npcweapon" ) ?? CreateConVar( "gmod_npcweapon", "" ); // { FCVAR_ARCHIVE }

			if ( !Truthy( obj.GetValueOrDefault( "weapon" ) ) ) obj["weapon"] = gmod_npcweapon.GetString();

			var icon = (ContentIcon)vgui.Create( "ContentIcon", container );
			icon.SetContentType( "npc" );
			icon.SetSpawnName( (string)obj["spawnname"]! );
			icon.SetName( (string)obj["nicename"]! );
			icon.SetMaterial( (string)obj["material"]! );
			icon.SetAdminOnly = SetAdminOnlyFn; // icon.SetAdminOnly = function(self,admin) ... end
			icon.SetAdminOnly( icon, Truthy( obj.GetValueOrDefault( "admin" ) ) );
			icon.SetNPCWeapon( (string)obj["weapon"]! );
			icon.SetColor( new WireColor( 244, 164, 96, 255 ) );
			var Tooltip = string.Format( "{0}", obj["nicename"] );
			if ( Truthy( obj.GetValueOrDefault( "author" ) ) ) Tooltip = string.Format( "{0}\n" + SGLanguage.GetMessage( "cap_menu_author" ) + ": {1}", Tooltip, obj["author"] );
			icon.SetTooltip( Tooltip );

			icon.DoClick = _ =>
			{
				var weapon = (string)obj["weapon"]!;
				if ( gmod_npcweapon.GetString() != "" ) { weapon = gmod_npcweapon.GetString(); }

				RunConsoleCommand( "cap_spawnnpc", (string)obj["spawnname"]!, weapon );
				surface.PlaySound( "ui/buttonclickrelease.wav" );
			};

			icon.OpenMenu = icon_ =>
			{
				var menu = DermaMenu();

				var weapon = (string)obj["weapon"]!;
				if ( gmod_npcweapon.GetString() != "" ) { weapon = gmod_npcweapon.GetString(); }

				menu.AddOption( "Copy to Clipboard", _ => SetClipboardText( (string)obj["spawnname"]! ) );
				menu.AddOption( "Spawn Using Toolgun", _ => { RunConsoleCommand( "gmod_tool", "cap_creator" ); RunConsoleCommand( "cap_creator_type", "2" ); RunConsoleCommand( "cap_creator_name", (string)obj["spawnname"]! ); RunConsoleCommand( "cap_creator_arg", weapon ); } );
				menu.Open();
			};

			if ( PanelValid( container ) )
			{
				container!.Add( icon );
			}

			return icon;
		} );

		spawnmenu.AddContentType( "cap_entity", ( container, obj ) =>
		{
			if ( !Truthy( obj.GetValueOrDefault( "material" ) ) ) return null;
			if ( !Truthy( obj.GetValueOrDefault( "nicename" ) ) ) return null;
			if ( !Truthy( obj.GetValueOrDefault( "spawnname" ) ) ) return null;

			var icon = (ContentIcon)vgui.Create( "ContentIcon", container );
			icon.SetContentType( "entity" );
			icon.SetSpawnName( (string)obj["spawnname"]! );
			icon.SetName( (string)obj["nicename"]! );
			icon.SetMaterial( (string)obj["material"]! );
			icon.SetAdminOnly = SetAdminOnlyFn; // icon.SetAdminOnly = function(self,admin) ... end
			icon.SetAdminOnly( icon, Truthy( obj.GetValueOrDefault( "admin" ) ) );
			var Tooltip = string.Format( "{0}", obj["nicename"] );
			if ( Truthy( obj.GetValueOrDefault( "author" ) ) ) Tooltip = string.Format( "{0}\n" + SGLanguage.GetMessage( "cap_menu_author" ) + ": {1}", Tooltip, obj["author"] );
			if ( Truthy( obj.GetValueOrDefault( "info" ) ) && (string)obj["info"]! != "" ) Tooltip = string.Format( "{0}\n\n{1}", Tooltip, obj["info"] );
			icon.SetTooltip( Tooltip );
			icon.SetColor( new WireColor( 205, 92, 92, 255 ) );
			icon.DoClick = _ =>
			{
				RunConsoleCommand( "cap_spawnsent", (string)obj["spawnname"]! );
				surface.PlaySound( "ui/buttonclickrelease.wav" );
			};
			icon.OpenMenu = icon_ =>
			{
				var menu = DermaMenu();
				menu.AddOption( "Copy to Clipboard", _ => SetClipboardText( (string)obj["spawnname"]! ) );
				menu.AddOption( "Spawn Using Toolgun", _ => { RunConsoleCommand( "gmod_tool", "cap_creator" ); RunConsoleCommand( "cap_creator_type", "0" ); RunConsoleCommand( "cap_creator_name", (string)obj["spawnname"]! ); } );
				menu.Open();
			};

			if ( PanelValid( container ) )
			{
				container!.Add( icon );
			}

			return icon;
		} );

		spawnmenu.AddContentType( "cap_weapon", ( container, obj ) =>
		{
			if ( !Truthy( obj.GetValueOrDefault( "material" ) ) ) return null;
			if ( !Truthy( obj.GetValueOrDefault( "nicename" ) ) ) return null;
			if ( !Truthy( obj.GetValueOrDefault( "spawnname" ) ) ) return null;

			var icon = (ContentIcon)vgui.Create( "ContentIcon", container );
			icon.SetContentType( "weapon" );
			icon.SetSpawnName( (string)obj["spawnname"]! );
			icon.SetName( (string)obj["nicename"]! );
			icon.SetMaterial( (string)obj["material"]! );
			icon.SetAdminOnly = SetAdminOnlyFn; // icon.SetAdminOnly = function(self,admin) ... end
			icon.SetAdminOnly( icon, Truthy( obj.GetValueOrDefault( "admin" ) ) );
			var Tooltip = string.Format( "{0}", obj["nicename"] );
			if ( Truthy( obj.GetValueOrDefault( "author" ) ) ) Tooltip = string.Format( "{0}\n" + SGLanguage.GetMessage( "cap_menu_author" ) + ": {1}", Tooltip, obj["author"] );
			if ( Truthy( obj.GetValueOrDefault( "info" ) ) && (string)obj["info"]! != "" ) Tooltip = string.Format( "{0}\n\n{1}", Tooltip, obj["info"] );
			icon.SetTooltip( Tooltip );
			icon.SetColor( new WireColor( 135, 206, 250, 255 ) );
			icon.DoClick = _ =>
			{
				RunConsoleCommand( "cap_giveswep", (string)obj["spawnname"]! );
				surface.PlaySound( "ui/buttonclickrelease.wav" );
			};

			icon.DoMiddleClick = () =>
			{
				RunConsoleCommand( "cap_spawnswep", (string)obj["spawnname"]! );
				surface.PlaySound( "ui/buttonclickrelease.wav" );
			};

			icon.OpenMenu = icon_ =>
			{
				var menu = DermaMenu();
				menu.AddOption( "Copy to Clipboard", _ => SetClipboardText( (string)obj["spawnname"]! ) );
				menu.AddOption( "Spawn Using Toolgun", _ => { RunConsoleCommand( "gmod_tool", "cap_creator" ); RunConsoleCommand( "cap_creator_type", "3" ); RunConsoleCommand( "cap_creator_name", (string)obj["spawnname"]! ); } );
				menu.Open();
			};

			if ( PanelValid( container ) )
			{
				container!.Add( icon );
			}

			return icon;
		} );
	}

	static void StargateAddTab( Dictionary<string, List<Dictionary<string, object?>>> Categorised, Panel pnlContent, Panel tree, Panel node_ )
	{
		//
		// Add a tree node for each category
		//
		foreach ( var (CategoryName, v) in table.SortedPairs( Categorised ) )
		{
			// Add a node to the tree
			var icon = "icon16/bricks.png";
			var enttype = (string)v[0]["__enttype"]!;
			var (adminonly, disabled) = ("ent_groups_only", "cap_disabled_ent");
			if ( enttype == "cap_weapon" ) { icon = "icon16/gun.png"; (adminonly, disabled) = ("swep_groups_only", "cap_disabled_swep"); }
			if ( enttype == "cap_npc" ) { icon = "icon16/monkey.png"; (adminonly, disabled) = ("npc_groups_only", "cap_disabled_npc"); }
			if ( enttype == "cap_npc" )
			{
				// Add a node to the tree
				var node = tree.AddNode( CategoryName, icon );

				// When we click on the node - populate it using this function
				node.DoPopulate = self =>
				{
					// If we've already populated it - forget it.
					if ( self.PropPanel != null ) return;

					// Create the container panel
					self.PropPanel = vgui.Create( "ContentContainer", pnlContent );
					self.PropPanel.SetVisible( false );
					self.PropPanel.SetTriggerSpawnlistChange( false );

					foreach ( var (name, ent) in table.SortedPairsByMemberValue( v.Select( ( e, i ) => KeyValuePair.Create( i + 1, e ) ), e => e.GetValueOrDefault( "Name" ) ) )
					{
						if ( StarGateCfg.Get<bool>( disabled, (string)ent["__ClassName"]!, false ) ) continue;
						var adm_only = false;
						var tbl = StarGateCfg.TrimExplode( StarGateCfg.Get<string>( adminonly, (string)ent["__ClassName"]!, "" ), "," );
						if ( tbl.Contains( "add_shield" ) ) { adm_only = true; }

						var weapon = "";
						if ( ent.GetValueOrDefault( "Weapons" ) is List<string> Weapons )
						{
							weapon = Weapons[0];
						}

						spawnmenu.CreateContentIcon( "cap_npc", self.PropPanel, new Dictionary<string, object?>
						{
							["nicename"] = ent.GetValueOrDefault( "Name" ),
							["spawnname"] = ent["__ClassName"],
							["material"] = "entities/" + ent["__ClassName"] + ".png",
							["weapon"] = weapon,
							["admin"] = false, // admin = adm_only, then admin = false: the later key of the Lua table wins
							["author"] = ent.GetValueOrDefault( "Author" ),
						} );
					}
				};

				// If we click on the node populate it and switch to it.
				node.DoClick = self =>
				{
					self.DoPopulate!( self );
					pnlContent.SwitchPanel( self.PropPanel! );
				};
			}
			else
			{
				var node = tree.AddNode( CategoryName, icon );

				// When we click on the node - populate it using this function
				node.DoPopulate = self =>
				{
					// If we've already populated it - forget it.
					if ( self.PropPanel != null ) return;

					// Create the container panel
					self.PropPanel = vgui.Create( "ContentContainer", pnlContent );
					self.PropPanel.SetVisible( false );
					self.PropPanel.SetTriggerSpawnlistChange( false );

					foreach ( var (k, ent) in table.SortedPairsByMemberValue( v.Select( ( e, i ) => KeyValuePair.Create( i + 1, e ) ), e => e.GetValueOrDefault( "PrintName" ) ) )
					{
						if ( StarGateCfg.Get<bool>( disabled, (string)ent["ClassName"]!, false ) ) continue;
						var adm_only = false;
						var tbl = StarGateCfg.TrimExplode( StarGateCfg.Get<string>( adminonly, (string)ent["ClassName"]!, "" ), "," );
						if ( tbl.Contains( "add_shield" ) ) { adm_only = true; }
						spawnmenu.CreateContentIcon( enttype, self.PropPanel, new Dictionary<string, object?>
						{
							["nicename"] = ent.GetValueOrDefault( "PrintName" ) ?? ent["__ClassName"],
							["spawnname"] = ent["ClassName"],
							["material"] = "entities/" + ent["ClassName"] + ".png",
							["admin"] = adm_only,
							["author"] = ent.GetValueOrDefault( "Author" ),
							["info"] = ent.GetValueOrDefault( "Instructions" ),
						} );
					}
				};

				// If we click on the node populate it and switch to it.
				node.DoClick = self =>
				{
					self.DoPopulate!( self );
					pnlContent.SwitchPanel( self.PropPanel! );
				};
			}
		}
	}

	static void StargateTabHook( Panel pnlContent, Panel tree, Panel node_ )
	{
		var Categorised = new Dictionary<string, List<Dictionary<string, object?>>>();

		// Add this list into the tormoil
		var SpawnableEntities = list.Get( "CAP.Entity" );
		if ( SpawnableEntities != null )
		{
			foreach ( var (k, val) in SpawnableEntities )
			{
				var v = MenuTable( k, val );
				if ( !Truthy( v.GetValueOrDefault( "Category" ) ) ) v["Category"] = "Other";
				v["__ClassName"] = k;
				v["__enttype"] = "cap_entity";
				var cat = (string)v["Category"]!;
				if ( !Categorised.ContainsKey( cat ) ) Categorised[cat] = new();
				Categorised[cat].Add( v );
			}
		}

		StargateAddTab( Categorised, pnlContent, tree, node_ );
		Categorised = new();

		// Loop through the weapons and add them to the menu
		var Weapons = list.Get( "CAP.Weapon" );

		// Build into categories
		foreach ( var (k, val) in Weapons )
		{
			var weapon = MenuTable( k, val );
			weapon["__ClassName"] = k;
			weapon["__enttype"] = "cap_weapon";
			var cat = (string?)weapon.GetValueOrDefault( "Category" ) ?? "";
			if ( !Categorised.ContainsKey( cat ) ) Categorised[cat] = new();
			Categorised[cat].Add( weapon );
		}

		StargateAddTab( Categorised, pnlContent, tree, node_ );
		Categorised = new();

		// Get a list of available NPCs
		var NPCList = list.Get( "CAP.NPC" );

		// Categorize them
		foreach ( var (k, val) in NPCList )
		{
			var v = MenuTable( k, val );
			var Category = (string?)v.GetValueOrDefault( "Category" ) ?? "Other";
			if ( !Categorised.TryGetValue( Category, out var Tab ) ) Tab = new();
			//Tab[ k ] = v
			v["__enttype"] = "cap_npc";
			v["__ClassName"] = k;
			Categorised[Category] = Tab;
			Categorised[Category].Add( v );
		}

		StargateAddTab( Categorised, pnlContent, tree, node_ );

		if ( CheckModule( "misc" ) )
		{
			var node = tree.AddNode( SGLanguage.GetMessage( "cap_prop_cat" ), "icon16/folder.png" ); // , true

			//node.DoPopulate = function(self)
			var self = node;
			// If we've already populated it - forget it.
			if ( self.PropPanel != null ) return;

			self.PropPanel = vgui.Create( "ContentContainer", pnlContent );
			self.PropPanel.SetVisible( false );
			//self.PropPanel:SetTriggerSpawnlistChange( false )

			var spl = new[] { "Misc", "CapBuild", "CatWalkBuild" }; // for order

			for ( var i = 1; i <= 3; i++ )
			{
				var ii = i;
				if ( SpawnList.TryGetValue( spl[ii - 1], out var spawnlist ) )
				{
					var models = node.AddNode( SGLanguage.GetMessage( "cap_prop_cat" + ii ), "icon16/page.png" );
					models.DoPopulate = self_ =>
					{
						// If we've already populated it - forget it.
						if ( self_.PropPanel != null ) return;

						self_.PropPanel = vgui.Create( "ContentContainer", pnlContent );
						self_.PropPanel.SetVisible( false );
						//self.PropPanel:SetTriggerSpawnlistChange( false )

						var lines = SpawnList[spl[ii - 1]];
						foreach ( var l in lines )
						{
							if ( string.IsNullOrEmpty( l ) ) continue;
							var cp = spawnmenu.GetContentType( "model" );
							if ( cp != null )
							{
								cp( self_.PropPanel, new Dictionary<string, object?> { ["model"] = l } );
							}
						}
					};
					models.DoClick = self_ =>
					{
						self_.DoPopulate!( self_ );
						pnlContent.SwitchPanel( self_.PropPanel! );
					};
				}
			}
			/*
			-- If we click on the node populate it and switch to it.
			node.DoClick = function( self )

				self:DoPopulate()
				--pnlContent:SwitchPanel( self.PropPanel );
				local FirstNode = node:GetChildNode( 0 )
				if ( PanelValid( FirstNode ) ) then
					FirstNode:InternalDoClick()
				end

			end */
		}

		{
			var node = tree.AddNode( SGLanguage.GetMessage( "spawninfo_title" ), "icon16/information.png" ); // , true
			/*
			local multi_url = SGLanguage.GetMessage("spawninfo_multi_url");
			if (not SGLanguage.ValidMessage("spawninfo_multi_url")) then
				multi_url = StarGate.HTTP.MULTI;
			end*/
			var cats = new[]
			{
				(SGLanguage.GetMessage( "spawninfo_news" ), HTTP.NEWS, "icon16/newspaper.png"),
				(SGLanguage.GetMessage( "spawninfo_wiki" ), HTTP.WIKI, "icon16/page_white_text.png"),
				(SGLanguage.GetMessage( "spawninfo_forum" ), HTTP.FORUM, "icon16/group.png"),
				//{SGLanguage.GetMessage("spawninfo_multi"),multi_url,"icon16/user_go.png"},
				(SGLanguage.GetMessage( "spawninfo_fp" ), HTTP.FACEPUNCH, "icon16/transmit_blue.png"),
				(SGLanguage.GetMessage( "spawninfo_donate" ), HTTP.DONATE, "icon16/money_add.png"),
			};

			foreach ( var v in cats )
			{
				var panel = node.AddNode( v.Item1, v.Item3 );
				// this code is buggy, can't understand why i can't enter data into textbox, so using steam browser instead.
				// panel.DoPopulate = function(self) ... (a DHTML in an EditablePanel, commented out in the Lua)
				panel.DoClick = self =>
				{
					//self:DoPopulate()
					//self.HTML:OpenURL(v[2]);
					//pnlContent:SwitchPanel( self.PropPanel );
					gui.OpenURL( v.Item2 );
				};
			}
		}

		// Select the first node
		var FirstNode = tree.Root().GetChildNode( 0 );
		if ( PanelValid( FirstNode ) )
		{
			FirstNode!.InternalDoClick();
		}
	}

	static bool PanelValid( Panel? p ) => p != null && !p.Removed;

	/// <summary>local info_page: the page of the "Stargate" creation tab when CAP is not installed (an HTML string; the Lua is [[...]]).</summary>
	public const string info_page = @"<html>
	<head>
		<style type='text/css'>
			* {margin: 0; padding: 0;}
			body {background-color: #1a1a1a; font-family: Verdana, Geneva, sans-serif; color: #e5e5e5;}
			a:link {text-decoration: underline; color: #fff;}
			a:visited {text-decoration: underline; color: #e5e5e5;}
			a:active {text-decoration: underline;}
			a:hover {text-decoration: underline; color: #fff;}
			#nav {padding: 8px 0; margin: 0; text-align: center; width: auto; border-top: 2px #fff solid; border-bottom: 2px #fff solid;}
			#nav li {display: inline-block; ist-style-type: none;}
			#nav a {text-decoration: none;}
			#article { margin: 0 auto; margin: 20px;}
			#article h2 {text-align: left; margin: 20px 0 20px 10px;}
			#article p {margin: 10px 10px 20px 20px;}
		</style>
		</head>
		<body>
            <ul id=""nav"">
				<li><a href=""https://github.com/RafaelDeJongh/cap"">Home</a> |</li>
				<li><a href=""https://github.com/RafaelDeJongh/cap/wiki/Download-&-Installation"">Download</a> |</li>
				<li><a href=""https://github.com/RafaelDeJongh/cap/commits/master"">News</a> |</li>
				<li><a href=""https://github.com/RafaelDeJongh/cap/wiki"">Wiki</a> |</li>
				<li><a href=""http://steamcommunity.com/sharedfiles/filedetails/discussions/180077636"">Support</a></li>
            </ul>
        <div id=""article"">
         <h2>Missing Addon: The Stargate Carter Addon Pack</h2>
    <p>
    You're currently playing on a server that makes use of the Carter Addon Pack that you currently do not have installed.<br>
    To play on this server with all the functions made possible by the Carter Addons Pack please continue reading for more information.
    </p>
    	<h2>Download Instructions</h2>
    <p>
    You can download The Stargate Carter Addon Pack directly from the workshop by subscribing to this collection: <a href=""http://steamcommunity.com/sharedfiles/filedetails/?id=180077636"">http://steamcommunity.com/sharedfiles/filedetails/?id=180077636</a>
    </p>
    <p>
    After subscribing and downloading all the items you should be able to make use of all the functions included in the Carter Addon Pack.
    </p>
    <p>
    For a full explenation on how to install this addon and its requirements please visit the <a href=""https://github.com/RafaelDeJongh/cap/wiki/Download-&-Installation"">Download page on sg-carterpack.com</a>. This page will provide all the information required to download CAP completely through the Steam Workshop or Github.
    </p>
    	<h2>What is The Stargate Carter Addon Pack?</h2>
    <p>
    Stargate Carter Pack more commonly known as Carter's Addon Pack or CAP is an addon for Garry's mod that adds new content elements to the game, all based off the Stargate franchise from the 1995 film to the late Stargate Universe. Carter's Addon Pack gives the most impressive array of Stargate elements for Garry's Mod, allowing much more diversity &amp; variations for Stargate gameplay in Garry's Mod.
    </p>
    <p>
    CAP (Carter's Addon Pack) covers many themes found in Stargate, such as Lantean technology, Asgard technology and many others, without forgetting the devices and weapons found and seen in the Stargate shows, which often became deadly threats or powerful assets to the people of Stargate Command, Atlantis and Destiny.
    </p>
    <p>
    From piloting a starship to building bases, the Stargate Carter Pack provides players with great replayability, creativity, &amp; even devices for machines.
    </p>
    <p>
    Updates and news can be found on the CAP Homepage located here:<br><a href=""https://github.com/RafaelDeJongh/cap/commits/master"">GitHub</a> <br>
    The Download page can be found with a full installation instruction here:<br><a href=""https://github.com/RafaelDeJongh/cap/wiki/Download-&-Installation"">Download & Installation</a><br>
    More information can be found on the CAP WIKI located here:<br><a href=""https://github.com/RafaelDeJongh/cap/wiki"">CAP Wiki</a><br>
    Having troubles then visit our Forum:<br><a href=""http://steamcommunity.com/sharedfiles/filedetails/discussions/180077636"">steam forum</a><br>
	If want to report a bug visit GitHub issues tracker:<br><a href=""https://github.com/RafaelDeJongh/cap/issues"">CAP Issues</a>
    </p>
        </div>
	</body>
</html>";

	/// <summary>
	/// GAP: toolgun.Tool (weapons.Get("gmod_tool").Tool): the tool objects of the toolgun with Tab, AddToMenu, Category, Name, Command, ConfigName
	/// and BuildCPanel. The tools of the port are classes of the tool host (Wire.Tools); the engine layer sets this to list them.
	/// </summary>
	public static Func<IEnumerable<KeyValuePair<string, MenuToolInfo>>>? ToolgunTools;

	//################# Adds the tab to the spawnmenu @aVoN
	public static void Hook_AddToolTab()
	{
		if ( !Installed || !InstalledOnClient() )
		{
			var cat_name_ = "Stargate";
			spawnmenu.AddCreationTab( cat_name_, () =>
			{
				var Frame = vgui.Create( "EditablePanel" );
				//Frame.Paint = function() end

				var HTML = vgui.Create( "DHTML", Frame );
				var HTMLControls = vgui.Create( "EditablePanel", Frame );
				HTMLControls.Dock( TOP );
				HTMLControls.SetHeight( 36 );

				var HomeButton = vgui.Create( "DImageButton", HTMLControls );
				HomeButton.HTML = HTML;
				HomeButton.SetSize( 32, 32 );
				HomeButton.SetMaterial( "gui/HTML/home" );
				HomeButton.Dock( LEFT );
				HomeButton.DockMargin( 0, 2, 0, 2 );
				HomeButton.DoClick = self => { if ( self.HTML != null ) { self.HTML.SetHTML( info_page ); } };

				HTML.SetKeyBoardInputEnabled( true );
				HTML.SetMouseInputEnabled( true );
				HTML.SetHTML( info_page );
				HTML.Dock( FILL );
				return Frame;
			}, "icon16/cog_delete.png", 60 );

			return;
		}
		// Add Tab
		// local logo;
		// if(file.Exists("materials/gui/cap_logo","GAME")) then logo = "gui/cap_logo" end;
		var cat_name = SGLanguage.GetMessage( "stool_cat" );
		spawnmenu.AddCreationTab( cat_name, () =>
		{
			var ctrl = vgui.Create( "SpawnmenuContentPanel" );
			ctrl.CallPopulateHook( "StargateTab" );
			return ctrl;
		}, "gui/cap_logo", 60 );
		spawnmenu.AddToolTab( cat_name, cat_name, "gui/cap_logo" );

		var global_prefix = global_menu_prefix;

		// Add Config Category
		var config_name = SGLanguage.GetMessage( "stool_cat_config" );
		var keys_name = SGLanguage.GetMessage( "stool_cat_keys" );
		if ( CheckModule( "base" ) ) { spawnmenu.AddToolCategory( cat_name, global_prefix + config_name, " " + config_name ); }
		if ( CheckModule( "base" ) ) { spawnmenu.AddToolCategory( cat_name, global_prefix + SGLanguage.GetMessage( "stool_cat_tech" ), SGLanguage.GetMessage( "stool_cat_tech" ) ); }
		if ( CheckModule( "energy" ) ) { spawnmenu.AddToolCategory( cat_name, global_prefix + SGLanguage.GetMessage( "stool_cat_energy" ), SGLanguage.GetMessage( "stool_cat_energy" ) ); }
		if ( CheckModule( "entweapon" ) ) { spawnmenu.AddToolCategory( cat_name, global_prefix + SGLanguage.GetMessage( "stool_cat_weapons" ), SGLanguage.GetMessage( "stool_cat_weapons" ) ); }
		if ( CheckModule( "extra" ) ) { spawnmenu.AddToolCategory( cat_name, global_prefix + SGLanguage.GetMessage( "stool_cat_ramps" ), SGLanguage.GetMessage( "stool_cat_ramps" ) ); }
		if ( CheckModule( "base" ) || CheckModule( "ships" ) ) { spawnmenu.AddToolCategory( cat_name, global_prefix + keys_name, keys_name ); }

		// Add the entry for config
		spawnmenu.AddToolMenuOption( cat_name, global_prefix + config_name, global_prefix + SGLanguage.GetMessage( "stool_credits" ), " " + SGLanguage.GetMessage( "stool_credits" ), "", "", p => Update_Check( p ) );
		spawnmenu.AddToolMenuOption( cat_name, global_prefix + config_name, global_prefix + SGLanguage.GetMessage( "stool_settings" ), " " + SGLanguage.GetMessage( "stool_settings" ), "", "", p => StarGate_Settings( p ) );
		if ( CheckModule( "entweapons" ) || CheckModule( "weapons" ) ) { spawnmenu.AddToolMenuOption( cat_name, global_prefix + config_name, global_prefix + SGLanguage.GetMessage( "stool_weapvis" ), " " + SGLanguage.GetMessage( "stool_weapvis" ), "", "", p => WeaponVisualSettings( p ), new Dictionary<string, object?> { ["SwitchConVar"] = "cl_stargate_visualsweapon" } ); }
		spawnmenu.AddToolMenuOption( cat_name, global_prefix + config_name, global_prefix + SGLanguage.GetMessage( "stool_miscvis" ), " " + SGLanguage.GetMessage( "stool_miscvis" ), "", "", p => MiscVisualSettings( p ), new Dictionary<string, object?> { ["SwitchConVar"] = "cl_stargate_visualsmisc" } );
		if ( CheckModule( "ship" ) ) { spawnmenu.AddToolMenuOption( cat_name, global_prefix + config_name, SGLanguage.GetMessage( "stool_shipvis" ), " " + SGLanguage.GetMessage( "stool_shipvis" ), "", "", p => ShipVisualSettings( p ), new Dictionary<string, object?> { ["SwitchConVar"] = "cl_stargate_visualsship" } ); }
		spawnmenu.AddToolMenuOption( cat_name, global_prefix + config_name, global_prefix + SGLanguage.GetMessage( "cl_sets_title" ), " " + SGLanguage.GetMessage( "cl_sets_title" ), "", "", p => ClientSettings( p ) );

		// Keybinders
		if ( CheckModule( "ships" ) )
		{
			spawnmenu.AddToolMenuOption( cat_name, global_prefix + keys_name, global_prefix + "Daedalus", " " + SGLanguage.GetMessage( "stool_key_daedalus" ), "", "", p => Wire.Cap.Settings.ShipSettings.DaedalusSettings( p ) );
			spawnmenu.AddToolMenuOption( cat_name, global_prefix + keys_name, global_prefix + "Dart", " " + SGLanguage.GetMessage( "stool_key_dart" ), "", "", p => Wire.Cap.Settings.ShipSettings.DartSettings( p ) );
			spawnmenu.AddToolMenuOption( cat_name, global_prefix + keys_name, global_prefix + "GateGlider", " " + SGLanguage.GetMessage( "stool_key_glider" ), "", "", p => Wire.Cap.Settings.ShipSettings.GateGliderSettings( p ) );
			spawnmenu.AddToolMenuOption( cat_name, global_prefix + keys_name, global_prefix + "Death Glider", " " + SGLanguage.GetMessage( "stool_key_dglider" ), "", "", p => Wire.Cap.Settings.ShipSettings.DeathGliderSettings( p ) );
			spawnmenu.AddToolMenuOption( cat_name, global_prefix + keys_name, global_prefix + "F302", " " + SGLanguage.GetMessage( "stool_key_f302" ), "", "", p => Wire.Cap.Settings.ShipSettings.F302Settings( p ) );
			spawnmenu.AddToolMenuOption( cat_name, global_prefix + keys_name, global_prefix + "Jumper", " " + SGLanguage.GetMessage( "stool_key_jumper" ), "", "", p => Wire.Cap.Settings.ShipSettings.JumperSettings( p ) );
		}
		if ( CheckModule( "base" ) )
		{
			spawnmenu.AddToolMenuOption( cat_name, global_prefix + keys_name, global_prefix + "MALP", " " + SGLanguage.GetMessage( "stool_key_malp" ), "", "", p => Wire.Cap.Settings.ShipSettings.MALPSettings( p ) );
		}
		if ( CheckModule( "ships" ) )
		{
			spawnmenu.AddToolMenuOption( cat_name, global_prefix + keys_name, global_prefix + "Shuttle", " " + SGLanguage.GetMessage( "stool_key_dest" ), "", "", p => Wire.Cap.Settings.ShipSettings.ShuttleSettings( p ) );
			spawnmenu.AddToolMenuOption( cat_name, global_prefix + keys_name, global_prefix + "Teltak", " " + SGLanguage.GetMessage( "stool_key_teltak" ), "", "", p => Wire.Cap.Settings.ShipSettings.TeltakSettings( p ) );
		}

		// Add our stargate tools to the tab
		var toolgun = ToolgunTools?.Invoke(); // local toolgun = weapons.Get("gmod_tool"); if(toolgun and toolgun.Tool) then
		if ( toolgun != null )
		{
			foreach ( var (k, v) in toolgun )
			{
				if ( !v.AddToMenu && v.Tab == "Stargate" )
				{
					if ( v.Category == "Tech" ) v.Category = SGLanguage.GetMessage( "stool_cat_tech" );
					else if ( v.Category == "Energy" ) v.Category = SGLanguage.GetMessage( "stool_cat_energy" );
					else if ( v.Category == "Weapons" ) v.Category = SGLanguage.GetMessage( "stool_cat_weapons" );
					else if ( v.Category == "Ramps" ) v.Category = SGLanguage.GetMessage( "stool_cat_ramps" );
					spawnmenu.AddToolMenuOption(
						cat_name,
						global_prefix + ( v.Category ?? "" ),
						global_prefix + k,
						v.Name ?? "#" + k,
						v.Command ?? "gmod_tool " + k,
						v.ConfigName ?? k,
						v.BuildCPanel ?? ( _ => { } )
					);
				}
			}
		}
	}

	/// <summary>The top level of the spawnmenu half of menu.lua: the content types, hook.Add("StargateTab") and hook.Add("AddToolMenuTabs").</summary>
	public static void LoadClientMenuSpawn()
	{
		AddContentTypes();
		hook.Add( "StargateTab", "AddEntityContent", a => { StargateTabHook( (Panel)a[0]!, (Panel)a[1]!, (Panel)a[2]! ); return null; } );
		hook.Add( "AddToolMenuTabs", "StarGate.Hook.AddToolTab", _ => { Hook_AddToolTab(); return null; } );
	}
}

/// <summary>One entry of toolgun.Tool (a TOOL table): the fields StarGate.Hook.AddToolTab reads.</summary>
public sealed class MenuToolInfo
{
	public bool AddToMenu;
	public string? Tab, Category, Name, Command, ConfigName;
	public Action<Panel>? BuildCPanel;
}
