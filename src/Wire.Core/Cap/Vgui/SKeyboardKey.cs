using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Vgui;

// ======================================================================================================================================
// SKeyboardKey of lua/stargate/vgui/init.lua (line 253 to 423; the skeyboardkey.lua section)
// ======================================================================================================================================

//#################
// skeyboardkey.lua
// Creates the keyboard-layout "button", where you can change the current bound key to another
//#################

/// <summary>vgui.Register("SKeyboardKey",PANEL,"Panel"): the row of the keybinder where a key of a layout is rebound.</summary>
public sealed class SKeyboardKey : Panel
{
	/// <summary>PANEL.KeyboardPanels = {}; -- Stores all related KeyBoard-Key buttons, so if one overrides the bind of another, the other one get's "empty"</summary>
	public static readonly Dictionary<StarGateKeyBoard, List<SKeyboardKey>> KeyboardPanels = new();

	public StarGateKeyBoard? Layout;
	public DLabel Label = null!, Key = null!;
	public string? __Key;
	public bool Highlight, Edit, KeyIsVisible;
	public double? LastClick;

	// local CURRENT; -- Used for the current active keysettings binder to highlight
	static SKeyboardKey? CURRENT;

	// local HIGHLIGHT = Color(0,211,255);  EDIT = Color(255,166,0);  BLACK = Color(255,255,255,255);  WHITE = Color(0,0,0,255);
	static readonly WireColor HIGHLIGHT = new( 0, 211, 255, 255 );
	static readonly WireColor EDIT = new( 255, 166, 0, 255 );
	static readonly WireColor BLACK = new( 255, 255, 255, 255 );
	static readonly WireColor WHITE = new( 0, 0, 0, 255 );

	public SKeyboardKey() { Base = "Panel"; }

	/// <summary>vgui.Register("SKeyboardKey",PANEL,"Panel") and hook.Add("Initialize","SKeyboardKey.Initialize",OnInitialize).</summary>
	public static void Register()
	{
		vgui.Register( "SKeyboardKey", () => new SKeyboardKey(), "Panel" );
		hook.Add( "Initialize", "SKeyboardKey.Initialize", _ => { OnInitialize(); return null; } );
	}

	//################# Inits @aVoN
	public override void Init()
	{
		var w = GetParent()?.GetWide() ?? 0;
		var h = 20;
		SetSize( w, h );
		// name of this key
		Label = (DLabel)vgui.Create( "DLabel", this );
		Label.SetFont( "Default" );
		Label.SetText( "" );
		// Key it is bound to
		Key = (DLabel)vgui.Create( "DLabel", this );
		Key.SetFont( "Default" );
		Key.SetText( "" );
		KeyIsVisible = true; // self.Key.__IsVisible = true;
	}

	//################# Name of this button @aVoN
	// This e.g. says "Forward Key"
	public override void SetText( string s )
	{
		Label.SetText( s );
	}

	//################# Sets all data at once @aVoN
	public void SetData( string layout, string name, string key )
	{
		SetLayout( layout );
		SetKey( key );
		SetText( name );
	}

	//################# Update current key @aVoN
	public void Update()
	{
		if ( Layout != null )
		{
			Key.SetText( ( Layout.GetKey( __Key! ) ?? "" ).ToUpperInvariant() ); // if it's KBD_Layout:SetDefaultKey("FWD","KP_INS"), it will set to a given "FWD" the text to "KP_INS"
		}
	}

	//################# Set's a keystring, we want to rebind @aVoN
	// Which key-string is it referred to? This is NOT the key like KP_INS or other stuff. It is that string, you defined in KBD_Layout:SetDefaultKey(key_string,key). E.g. KBD_Layout:SetDefaultKey("FWD","KP_INS"). -> Then, it'S "FWD" you need to use here
	// Make sure, you call this AFTER you set a Layout
	public void SetKey( string key )
	{
		__Key = key;
		Update();
	}

	//################# Sets a layout @aVoN
	public void SetLayout( string name )
	{
		Layout = StarGate.KeyBoard.Get( name );
		if ( !KeyboardPanels.TryGetValue( Layout, out var l ) ) KeyboardPanels[Layout] = l = new();
		l.Add( this ); // table.insert(self.KeyboardPanels[self.Layout],self);
	}

	//################# Get clicks and double-clicks @aVoN
	public override void OnMousePressed( int mc )
	{
		if ( Edit ) return; // Must be disabled on edit. Otherwise, OnMousePressed overides our StarGate.KeyBoard:GetPressedKey() function so we dont get "he pressed MOUSE1" etc
		if ( mc == MOUSE_LEFT )
		{
			var time = CurTime();
			if ( CURRENT == this && ( LastClick ?? 0 ) + 0.3 > time ) // Double-clicked!
			{
				// Do double click stuff!
				OnDoubleClick();
			}
			else // Single clicked
			{
				OnClick();
				CURRENT = this;
			}
			LastClick = time;
		}
	}

	//################# He clicked once@aVoN
	public void OnClick()
	{
		if ( CURRENT != null && !CURRENT.Removed ) // IsValid(CURRENT)
		{
			CURRENT.Highlight = false;
			CURRENT.Edit = false;
		}
		Highlight = true;
	}

	//################# He clicked once@aVoN
	public void OnDoubleClick()
	{
		//StarGate.KeyBoard:GetPressedKey(); -- Most likely, you are holding down the spawnmenu or contextmenu key. This key is ignored once, except you press it again, if we run this once here
		Edit = true;
		input.StartKeyTrapping();
		Highlight = false;
	}

	//################# Highlight and Edit colors in Paint@aVoN
	public override bool PaintPanel( double w, double h )
	{
		if ( Highlight )
		{
			draw.RoundedBox( 1, 0, 0, W, H, HIGHLIGHT );
			Label.SetTextColor( BLACK );
			Key.SetTextColor( BLACK );
		}
		else
		{
			Label.SetTextColor( WHITE );
			Key.SetTextColor( WHITE );
		}
		if ( Edit )
		{
			draw.RoundedBox( 1, W * 0.6, 0, W * 0.4, H, EDIT );
			// Because we are in a Paint hook, calling SetVisible all the time causes lag. So we just call it, if necessary
			if ( KeyIsVisible )
			{
				KeyIsVisible = false;
				Key.SetVisible( false );
			}
		}
		else
		{
			if ( !KeyIsVisible )
			{
				KeyIsVisible = true;
				Key.SetVisible( true );
			}
		}
		return false;
	}

	//################# Perform layout@aVoN
	public override void PerformLayout()
	{
		var w = W;
		var h = H;
		Label.SetPos( 2, 0 );
		Label.SetSize( w * 0.6 - 4, h );
		Key.SetPos( w * 0.6 + 2, 0 );
		Key.SetSize( w * 0.4 - 4, h );
	}

	//################# Binds a new key @aVoN
	public void SetNewBind( int key )
	{
		Edit = false;
		Layout!.SetKey( __Key!, key );
		// Update all other VGUIs
		foreach ( var v in KeyboardPanels[Layout] )
		{
			v.Update();
		}
	}

	//################# Think - Here, we retrieve the current pressed button @aVoN
	public override void OnThink()
	{
		if ( !Edit || !input.IsKeyTrapping() ) return;
		if ( Layout == null ) return;
		var key = input.CheckKeyTrapping(); //StarGate.KeyBoard:GetPressedKey(); -- Currently pressed key
		if ( key == KEY_ESCAPE ) { Edit = false; return; }
		if ( key != null ) SetNewBind( key.Value );
	}

	// Must be called after the gamemode loaded or we get an error
	static void OnInitialize()
	{
		//################# Disallows closing the spawn- or contextmenu if we are in "EDIT" mode @aVoN
		GAMEMODE.__OnContextMenuClose ??= GAMEMODE.OnContextMenuClose;
		GAMEMODE.__OnSpawnMenuClose ??= GAMEMODE.OnSpawnMenuClose;
		GAMEMODE.OnContextMenuClose = self => // function GAMEMODE:OnContextMenuClose()
		{
			if ( CURRENT != null && !CURRENT.Removed && CURRENT.Edit ) return;
			if ( self.__OnContextMenuClose != null ) self.__OnContextMenuClose( self );
		};
		GAMEMODE.OnSpawnMenuClose = self => // function GAMEMODE:OnSpawnMenuClose()
		{
			if ( CURRENT != null && !CURRENT.Removed && CURRENT.Edit ) return;
			if ( self.__OnSpawnMenuClose != null ) self.__OnSpawnMenuClose( self );
		};
	}
}
