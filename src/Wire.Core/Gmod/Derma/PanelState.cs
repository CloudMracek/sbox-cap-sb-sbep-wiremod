using System.Collections.Generic;

namespace Wire.Gmod;

// The state of a Derma panel the skin (skins/default.lua) reads: the C++ Panel members (Hovered, Depressed, IsEnabled, HasFocus ...) and the
// AccessorFunc fields of the controls (m_bSelected, m_bToggle, m_colPlaceholder ...). The engine layer sets Hovered / Depressed from the mouse.

public partial class Panel
{
	/// <summary>panel.Hovered / panel.Depressed: the cursor is over the panel / a mouse button went down on it (the engine layer sets them).</summary>
	public bool Hovered, Depressed;

	/// <summary>Panel:SetEnabled(b) / IsEnabled(): DButton:SetDisabled(b) is SetEnabled(!b).</summary>
	public virtual void SetEnabled( bool b ) => SetDisabled( !b );
	public bool IsEnabled() => !Disabled;

	/// <summary>panel.m_bBackground (SetPaintBackground / SetDrawBackground).</summary>
	public bool m_bBackground { get => DrawBackground; set => DrawBackground = value; }
	public void SetPaintBackground( bool b ) => DrawBackground = b;
	public bool GetPaintBackground() => DrawBackground;
	/// <summary>DPanel m_bgColor (SetBackgroundColor): nil unless set.</summary>
	public WireColor? m_bgColor;
	public void SetBackgroundColor( WireColor c ) => m_bgColor = c;
	public WireColor? GetBackgroundColor() => m_bgColor;
	/// <summary>DFrame m_bPaintShadow (SetPaintShadow).</summary>
	public bool m_bPaintShadow;
	public void SetPaintShadow( bool b ) => m_bPaintShadow = b;
	public bool GetPaintShadow() => m_bPaintShadow;

	/// <summary>m_bSelected / m_bSelectable (selections.lua) and DButton m_bToggle (SetToggle / GetToggle).</summary>
	public bool m_bSelected, m_bSelectable, m_bToggle;
	public void SetSelectable( bool bSet ) => m_bSelectable = bSet;
	public bool IsSelectable() => m_bSelectable == true;
	public virtual void SetSelected( bool bSet )
	{
		if ( m_bSelected == bSet ) return;

		m_bSelected = bSet;

		ApplySchemeSettings(); // if ( self.ApplySchemeSettings ) then -- the base Panel's is empty
	}
	public bool IsSelected()
	{
		if ( !IsSelectable() ) return false;
		return m_bSelected == true;
	}
	public void SetToggle( bool b ) => m_bToggle = b;
	public bool GetToggle() => m_bToggle;

	/// <summary>Panel:HasFocus(): the panel holds the keyboard focus.</summary>
	public bool HasFocus() => vgui.KeyboardFocus == this;
	/// <summary>Panel:HasHierarchicalFocus(): the panel or one of its children holds the focus.</summary>
	public bool HasHierarchicalFocus()
	{
		for ( var p = vgui.KeyboardFocus; p != null; p = p.Parent ) if ( p == this ) return true;
		return false;
	}

	/// <summary>DMenuOption Highlight / m_bRadio (GetRadio); DMenu m_bDrawColumn (GetDrawColumn).</summary>
	public bool Highlight, m_bRadio, m_bDrawColumn;
	public void SetRadio( bool b ) => m_bRadio = b;
	public bool GetRadio() => m_bRadio;
	public void SetDrawColumn( bool b ) => m_bDrawColumn = b;
	public bool GetDrawColumn() => m_bDrawColumn;

	/// <summary>DExpandButton / DCollapsibleCategory m_bExpanded (GetExpanded).</summary>
	public bool GetExpanded() => Expanded;
	/// <summary>DPropertySheet m_pActiveTab (GetActiveTab).</summary>
	public Panel? m_pActiveTab;
	public Panel? GetActiveTab() => m_pActiveTab;
	/// <summary>DComboBox's DropButton.ComboBox: the combo box the arrow belongs to.</summary>
	public Panel? ComboBox;
	/// <summary>DComboBox:IsMenuOpen().</summary>
	public virtual bool IsMenuOpen() => false;
	/// <summary>DTree_Node m_bDrawLines / m_bLastChild.</summary>
	public bool m_bDrawLines, m_bLastChild;
	/// <summary>DCategoryList's button AltLine.</summary>
	public bool AltLine;
	/// <summary>DCollapsibleCategory:GetHeaderHeight(): self.Header:GetTall().</summary>
	public Panel? Header;
	public double GetHeaderHeight() => Header?.GetTall() ?? 0;
	/// <summary>DNumSlider m_cNotchColor (GetNotchColor: the skin's colNumSliderNotch when not set) / m_iNotches.</summary>
	public WireColor? m_cNotchColor;
	public double? m_iNotches;
	public WireColor GetNotchColor() => m_cNotchColor ?? GetSkin().colNumSliderNotch;
	public double? GetNotches() => m_iNotches;
	/// <summary>DProgress m_fFraction.</summary>
	public double m_fFraction;
	public void SetFraction( double f ) => m_fFraction = f;
	public double GetFraction() => m_fFraction;

	/// <summary>DLabel / DTextEntry:GetText().</summary>
	public virtual string GetText() => Text;
	/// <summary>DLabel:GetTextSize(): the size of the text in the label's font (GAP: the shim's text metrics, surface.GetTextSize).</summary>
	public (double W, double H) GetTextSize() => surface.GetTextSize( Text );

	/// <summary>DTextEntry m_txtPlaceholder / m_colPlaceholder / m_colHighlight / m_colCursor; the getters answer the skin's colour when nil.</summary>
	public string? m_txtPlaceholder;
	public WireColor? m_colPlaceholder, m_colHighlight, m_colCursor;
	public void SetPlaceholderText( string t ) => m_txtPlaceholder = t;
	public string? GetPlaceholderText() => m_txtPlaceholder;
	public void SetPlaceholderColor( WireColor c ) => m_colPlaceholder = c;
	public WireColor GetPlaceholderColor() => m_colPlaceholder ?? GetSkin().colTextEntryTextPlaceholder;
	public void SetHighlightColor( WireColor c ) => m_colHighlight = c;
	public WireColor GetHighlightColor() => m_colHighlight ?? GetSkin().colTextEntryTextHighlight;
	public void SetCursorColor( WireColor c ) => m_colCursor = c;
	public WireColor GetCursorColor() => m_colCursor ?? GetSkin().colTextEntryTextCursor;
	/// <summary>DTextEntry:GetTextColor(): self.m_colText || self:GetSkin().colTextEntryText (TextColor at its default value is nil).</summary>
	public WireColor GetTextColor() => !TextColor.Equals( default( WireColor ) ) ? TextColor : GetSkin().colTextEntryText;

	/// <summary>
	/// TextEntry:DrawTextEntryText(text, highlight, cursor): the engine draws the text of the entry, its selection and its caret.
	/// Recorded for the engine layer: Text, Color = the text colour, Color2 = the highlight, Color3 = the caret.
	/// </summary>
	public void DrawTextEntryText( WireColor text, WireColor highlight, WireColor cursor )
		=> vgui.PaintCalls?.Add( new RenderCall( "TextEntryText", null, null, new Vec3( 0, 0, 0 ), new Vec3( 0, 0, 0 ), W, H, 0, 0, text, null, Text, Font, highlight, cursor ) );

	/// <summary>Panel:SetSkin(name) (m_ForceSkin) / GetSkin(): the forced skin, else the parent's, else derma.GetDefaultSkin().</summary>
	public string? m_ForceSkin;
	public void SetSkin( string name ) => m_ForceSkin = name;
	public SkinDefault GetSkin()
	{
		if ( m_ForceSkin != null && derma.GetNamedSkin( m_ForceSkin ) is { } forced ) return forced;
		if ( Parent != null ) return Parent.GetSkin();
		return derma.GetDefaultSkin();
	}
}

public static partial class derma
{
	static readonly Dictionary<string, SkinDefault> SkinList = new();

	/// <summary>derma.DefineSkin(name, description, skin).</summary>
	public static SkinDefault DefineSkin( string name, string descripton, SkinDefault skin )
	{
		lock ( SkinList )
		{
			skin.Name = name;
			skin.Description = descripton;
			skin.Base = skin.Base != "" ? skin.Base : "Default";
			SkinList[name] = skin;
		}
		return skin;
	}

	/// <summary>derma.GetNamedSkin(name).</summary>
	public static SkinDefault? GetNamedSkin( string name ) { lock ( SkinList ) return SkinList.TryGetValue( name, out var s ) ? s : null; }

	/// <summary>
	/// derma.GetDefaultSkin(): gamemode.Call("ForceDermaSkin") (sandbox has none), else DefaultSkin. GMod includes skins/default.lua at start; here the skin is made the
	/// first time it is asked for (its GWEN.TextureColor reads need the engine's MaterialRef.ImageProvider).
	/// </summary>
	public static SkinDefault GetDefaultSkin() => GetNamedSkin( "Default" ) ?? SkinDefault.Define();

	/// <summary>Drops the defined skins (tests; the next GetDefaultSkin reads the skin texture again).</summary>
	public static void ResetSkins() { lock ( SkinList ) SkinList.Clear(); }
}
