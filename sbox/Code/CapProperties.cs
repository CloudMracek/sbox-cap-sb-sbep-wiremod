using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;
using Sandbox.UI;
using Wire.Cap.Stargate;
using Wire.Gmod;

namespace Wire.Sbox;

/// <summary>
/// The CLIENT block of properties.lua for the CAP entities: hook.Add( "GUIMousePressed", "PropertiesClick", ... ) calls
/// properties.OnScreenClick( MainEyePos(), vector ) on a right click over the world clicker of the context menu (C), and
/// OpenEntityMenu builds a DermaMenu of every property whose Filter passes and pops it up with menu:Open().
/// GAP: in S&amp;box the context menu of the Sandbox game owns the world clicker. Its Inspector picks the hovered object and asks every
/// IContextMenuEvent listener for options, so this system is the PropertiesClick hook: the picked object is the hovered entity
/// (GetHovered), OpenEntityMenu runs unchanged in the client world, and properties.OpenOverride (the menu:Open() of the shim) hands
/// the built DermaMenu here, where its options are presented as the rows of the S&amp;box menu. A click on a row is the
/// DLabel:OnMouseReleased of the option: self:DoClickInternal() self:DoClick().
/// </summary>
public sealed class CapProperties : GameObjectSystem<CapProperties>, IContextMenuEvent
{
	/// <summary>The icon string of a row whose IconPanel takes the gmod png (IconPanel draws only material glyphs and https images).</summary>
	const string IconTag = "gmodicon:";

	public CapProperties( Scene scene ) : base( scene ) { Listen( Stage.FinishUpdate, 50, FixIcons, "CapPropertiesIcons" ); }

	void IContextMenuEvent.PopulateContextMenu( IContextMenuEvent.Event e )
	{
		if ( !e.Target.IsValid() ) return;
		var client = Scene.GetSystem<GateClientSystem>()?.Existing;
		var visual = e.Target.Components.Get<CapVisual>( FindMode.EverythingInSelfAndDescendants );
		if ( client == null || visual == null || visual.RootId == 0 ) return;
		var ent = client.Get( visual.RootId );
		if ( ent == null ) return;

		DMenu menu = null;
		var previous = client.World.EnterFrom();
		properties.OpenOverride = m => menu = m;
		try { properties.OpenEntityMenu( ent, null ); }
		catch ( Exception ex ) { Log.Warning( $"properties.OpenEntityMenu: {ex.Message}" ); }
		finally { properties.OpenOverride = null; GmodWorld.Restore( previous ); }
		if ( menu == null ) return;

		// SortedPairsByMemberValue( List, "Order" ) put the options in the menu in Order; the CAP Orders are negative, above GMod's own
		// properties, as they are above the S&box ones (drive 50 .. break 300) here. Spacers (menu:AddSpacer) have no row in the S&box menu.
		var i = 0;
		foreach ( var option in Options( menu ) )
		{
			var order = -1000 + i++;
			if ( option.SubMenu is { } sub )
				e.AddSubmenu( Icon( option ), option.GetText(), m => Fill( client, sub, m ), order );
			else
				e.AddOption( Icon( option ), option.GetText(), () => Click( client, option ), order );
		}
	}

	/// <summary>The DMenuOptions of a menu in the order its layout shows them (ZPos, then the order they were added).</summary>
	static IEnumerable<DMenuOption> Options( DMenu menu ) =>
		menu.GetCanvas().GetChildren().OfType<DMenuOption>().Select( ( o, n ) => (o, n) ).OrderBy( t => t.o.ZPos ).ThenBy( t => t.n ).Select( t => t.o );

	/// <summary>The submenu the MenuOpen of a property built (option:AddSubMenu()): its options, with SetChecked as the check of the row.</summary>
	void Fill( GateClient client, DMenu sub, Sandbox.UI.Menu m )
	{
		foreach ( var option in Options( sub ) )
		{
			var row = m.AddOption( option.GetText(), Icon( option ), () => Click( client, option ) );
			row.Checked = option.GetChecked(); // the check mark only: a Checkable row would toggle instead of running the click
		}
	}

	static void Click( GateClient client, DMenuOption option )
	{
		// DLabel:OnMouseReleased: self:DoClickInternal() self:DoClick()
		var previous = client.World.EnterFrom();
		try { option.DoClickInternal(); option.CallDoClick(); }
		catch ( Exception ex ) { Log.Warning( $"properties option {option.GetText()}: {ex.Message}" ); }
		finally { GmodWorld.Restore( previous ); }
	}

	/// <summary>option:SetImage( data.MenuIcon ): the DImage of the option keeps the material path (icon16/*.png).</summary>
	static string Icon( DMenuOption option ) => option.m_Image is DImage img && img.GetImage().Length > 0 ? IconTag + img.GetImage() : "";

	readonly Dictionary<string, Texture> textures = new();

	Texture TextureOf( string name )
	{
		if ( textures.TryGetValue( name, out var tex ) ) return tex;
		var path = "gmod/materials/" + name.Replace( '\\', '/' ).ToLowerInvariant();
		try { tex = Texture.Load( FileSystem.Mounted, path, false ); } catch ( Exception ) { }
		return textures[name] = tex != null && tex.IsValid() && tex.Width > 0 ? tex : null;
	}

	/// <summary>The rows of an open menu that carry a gmod icon: their IconPanel shows the png as its background instead of a glyph.</summary>
	void FixIcons()
	{
		var roots = Scene.GetAll<ScreenPanel>().Select( p => p.GetPanel() ).Concat( Scene.GetAll<PanelComponent>().Select( p => p.Panel?.FindRootPanel() ) );
		foreach ( var root in roots.Where( p => p != null ).Distinct() )
		{
			foreach ( var row in root.Descendants.OfType<Sandbox.UI.Menu>() )
			{
				if ( row.Icon is not { } icon || !icon.StartsWith( IconTag ) ) continue;
				var panel = row.Descendants.OfType<IconPanel>().FirstOrDefault( p => p.HasClass( "icon" ) );
				if ( panel == null || panel.HasClass( "gmodicon" ) ) continue;
				panel.AddClass( "gmodicon" );
				panel.Text = "";
				if ( TextureOf( icon[IconTag.Length..] ) is not { } tex ) continue;
				// the DImage of option:SetImage is the 16x16 png; the glyph IconPanel has no size of its own without text
				panel.Style.Width = 16;
				panel.Style.Height = 16;
				panel.Style.BackgroundImage = tex;
				panel.Style.Set( "background-size", "contain" );
				panel.Style.Set( "background-repeat", "no-repeat" );
				panel.Style.Set( "background-position", "center" );
			}
		}
	}
}
