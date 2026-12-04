using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Shield;

/// <summary>
/// lua/entities/shield_core/cl_init.lua (Shield Core, Copyright (C) 2011 Madman07): the client ENT table and the ShieldCoreEntry panel.
/// GAP: DrawModel / HUDPaint / Derma are client engine features; the calls stay under their Lua names (Gmod ShimShieldCoreClient.cs).
/// </summary>
public partial class ShieldCoreCl : Entity
{
	// include('shared.lua');  -- ShieldCoreShared.cs
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
	// ENT.Category = SGLanguage.GetMessage("entity_main_cat"); ENT.PrintName = SGLanguage.GetMessage("entity_shield_core");
	// end  -- the language strings are the engine layer's

	public const int RenderGroup = GmodConstShieldCore.RENDERGROUP_BOTH;
	public int SC_hud = surface.GetTextureID( "VGUI/resources_hud/MCD" );
	static readonly MaterialRef matBlurScreen = Material( "pp/blurscreen" );

	/// <summary>The client class is registered under its own name; the engine layer makes one per networked shield_core.</summary>
	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "shield_core#cl", () => new ShieldCoreCl() );
		vgui.Register( "ShieldCoreEntry", ShieldCoreEntry.Init );
		usermessage.Hook( "ShieldCorePanel", ShieldCoreEntry.ShieldCorePanel );
	}

	/// <summary>ENT:Draw().</summary>
	public override void Draw()
	{
		if ( GetNetworkedBool( "ShouldClip", false ) ) UpdateClipping();
		else SetRenderClipPlaneEnabled( false );
		DrawModel();

		hook.Remove( "HUDPaint", ToString() + "SC" );
		if ( LocalPlayer().GetEyeTrace().Entity == this && Gmod.Gmod.EyePos().Distance( GetPos() ) < 1024 )
		{
			hook.Add( "HUDPaint", ToString() + "SC", args =>
			{
				surface.SetTexture( SC_hud );
				surface.SetDrawColor( Color( 255, 255, 255, 155 ) );
				surface.DrawTexturedRect( ScrW() / 2 - 24, ScrH() / 2 - 112, 126, 90 );

				draw.DrawText( "Shield Core", "header", ScrW() / 2 + 16, ScrH() / 2 - 103, Color( 0, 255, 255, 255 ), 0 );

				var enabled = 0;
				if ( GmodLib.IsValid( this ) ) enabled = GetNWInt( "HUD_Enable", 0 );
				var text = "Off";
				if ( enabled == 1 ) text = "On";
				else if ( enabled == 2 ) text = "Depleted";
				draw.DrawText( "Shield: (" + text + ")", "center", ScrW() / 2 + 9, ScrH() / 2 - 77, Color( 209, 238, 238, 255 ), 0 );

				double percent = 0;
				if ( GmodLib.IsValid( this ) ) percent = GetNWInt( "HUD_Percent", 0 );
				var percentText = percent.ToString( "G", System.Globalization.CultureInfo.InvariantCulture ); // string.format("%G",percent)
				draw.SimpleText( percentText + "%", "center", ScrW() / 2 + 9, ScrH() / 2 - 62, Color( 209, 238, 238, 255 ), 0 );
				return null;
			} );
		}
	}

	/// <summary>Entity:DrawModel(): GAP, drawn by the engine layer (the clip plane set below applies to it).</summary>
	public void DrawModel() { }

	public void UpdateClipping()
	{
		var normal = GetUp();
		var distance = normal.Dot( GetPos() - normal );

		SetRenderClipPlaneEnabled( true );
		SetRenderClipPlane( normal, distance );
	}

	public override void OnRemove()
	{
		hook.Remove( "HUDPaint", ToString() + "SC" );
	}
}

/// <summary>The VGUI table "ShieldCoreEntry" of cl_init.lua and the usermessage handler ShieldCorePanel.</summary>
public static class ShieldCoreEntry
{
	// local VGUI = {}  -- the fields VGUI.Size_x ... are the statics below
	static Panel col_r = null!, col_g = null!, col_b = null!;
	static Panel Size_x = null!, Size_y = null!, Size_z = null!;
	static Panel Angle_x = null!, Angle_y = null!, Angle_z = null!;
	static Panel Pos_x = null!, Pos_y = null!, Pos_z = null!;

	/// <summary>The global e of the Lua (set by ShieldCorePanel).</summary>
	static Entity e = null!;
	static readonly MaterialRef matBlurScreen = Material( "pp/blurscreen" );

	static string V( Panel p ) => Lua.Num( p.GetValue() );

	// function VGUI:Init()
	public static void Init( Panel self )
	{
		// SHIELD CORE MENU

		var DermaPanel = vgui.Create( "DFrame" );
		DermaPanel.SetPos( ScrW() / 10, ScrH() / 10 );
		DermaPanel.SetSize( 370, 350 );
		DermaPanel.SetTitle( "Shield Core Control Panel" );
		DermaPanel.SetVisible( true );
		DermaPanel.SetDraggable( false );
		DermaPanel.ShowCloseButton( false );
		DermaPanel.MakePopup();
		DermaPanel.Paint = () =>
		{
			// Thanks Overv, http://www.facepunch.com/threads/1041686-What-are-you-working-on-V4-John-Lua-Edition

			var (x, y) = self.ScreenToLocal( 0, 0 );
			// Background
			surface.SetMaterial( matBlurScreen );
			surface.SetDrawColor( 255, 255, 255, 255 );

			matBlurScreen.SetFloat( "$blur", 5 );
			render.UpdateScreenEffectTexture();

			surface.DrawTexturedRect( -ScrH() / 10, -ScrH() / 10, ScrW(), ScrH() );

			surface.SetDrawColor( 100, 100, 100, 150 );
			surface.DrawRect( 0, 0, ScrW(), ScrH() );

			// Border
			surface.SetDrawColor( 50, 50, 50, 255 );
			surface.DrawOutlinedRect( 0, 0, DermaPanel.GetWide(), DermaPanel.GetTall() );
		};

		var image = vgui.Create( "TGAImage", DermaPanel );
		image.SetSize( 10, 10 );
		image.SetPos( 10, 10 );
		image.LoadTGAImage( "materials/gui/cap_logo.tga", "MOD" );

		var Button_color = vgui.Create( "DPanel", DermaPanel );
		Button_color.SetPos( 150, 260 );
		Button_color.SetSize( 195, 75 );
		Button_color.Paint = () => { draw.RoundedBox( 6, 0, 0, 195, 75, Color( 170, 170, 170, 255 ) ); };

		/////// TABS

		var Sheet = vgui.Create( "DPropertySheet", DermaPanel );
		Sheet.SetPos( 25, 40 );
		Sheet.SetSize( 320, 250 );

		var sheet_col = Color( 100, 100, 100, 255 );
		double sheet_x = 310;
		double sheet_y = 220;

		var Sheet_Size = vgui.Create( "DPanel", Sheet );
		Sheet_Size.SetPos( 0, 0 );
		Sheet_Size.SetSize( Sheet.GetWide(), Sheet.GetTall() );
		Sheet_Size.Paint = () => { draw.RoundedBox( 6, 0, 0, sheet_x, sheet_y, sheet_col ); };

		var Sheet_Ang = vgui.Create( "DPanel", Sheet );
		Sheet_Ang.SetPos( 0, 0 );
		Sheet_Ang.SetSize( Sheet.GetWide(), Sheet.GetTall() );
		Sheet_Ang.Paint = () => { draw.RoundedBox( 6, 0, 0, sheet_x, sheet_y, sheet_col ); };

		var Sheet_Pos = vgui.Create( "DPanel", Sheet );
		Sheet_Pos.SetPos( 0, 0 );
		Sheet_Pos.SetSize( Sheet.GetWide(), Sheet.GetTall() );
		Sheet_Pos.Paint = () => { draw.RoundedBox( 6, 0, 0, sheet_x, sheet_y, sheet_col ); };

		var Sheet_Visual = vgui.Create( "DPanel", Sheet );
		Sheet_Visual.SetPos( 0, 0 );
		Sheet_Visual.SetSize( Sheet.GetWide(), Sheet.GetTall() );
		Sheet_Visual.Paint = () => { draw.RoundedBox( 6, 0, 0, sheet_x, sheet_y, sheet_col ); };

		var Sheet_Other = vgui.Create( "DPanel", Sheet );
		Sheet_Other.SetPos( 0, 0 );
		Sheet_Other.SetSize( Sheet.GetWide(), Sheet.GetTall() );
		Sheet_Other.Paint = () => { draw.RoundedBox( 6, 0, 0, sheet_x, sheet_y, sheet_col ); };

		Sheet.AddSheet( "Size", Sheet_Size, "icon16/user.png", false, false, "Size of the buble." );
		Sheet.AddSheet( "Angle", Sheet_Ang, "icon16/user.png", false, false, "Angles of the buble." );
		Sheet.AddSheet( "Position", Sheet_Pos, "icon16/user.png", false, false, "Position of the buble." );
		Sheet.AddSheet( "Visual", Sheet_Visual, "icon16/user.png", false, false, "Model and color of the buble." );
		Sheet.AddSheet( "Other", Sheet_Other, "icon16/user.png", false, false, "Other settings." );

		//////// Const

		double Slider_pos_x = 25;
		double Slider_pos_y1 = 20;
		double Slider_pos_y2 = 60;
		double Slider_pos_y3 = 100;
		double Slider_size_x = 250;
		double Slider_size_y = 50;

		double Button_size_x = 75;
		double Button_size_y = 25;

		void ConSize() => LocalPlayer().ConCommand( "SC_Size" + e.EntIndex() + " " + V( Size_x ) + " " + V( Size_y ) + " " + V( Size_z ) );
		void ConAngle() => LocalPlayer().ConCommand( "SC_Angle" + e.EntIndex() + " " + V( Angle_x ) + " " + V( Angle_y ) + " " + V( Angle_z ) );
		void ConPos() => LocalPlayer().ConCommand( "SC_Pos" + e.EntIndex() + " " + V( Pos_x ) + " " + V( Pos_y ) + " " + V( Pos_z ) );

		Panel Slider( Panel parent, double y, string text, double min, double max, double value, int decimals, Action<Panel, double> changed )
		{
			var s = vgui.Create( "DNumSlider", parent );
			s.SetPos( Slider_pos_x, y );
			s.SetSize( Slider_size_x, Slider_size_y );
			s.SetText( text );
			s.SetMin( min );
			s.SetMax( max );
			s.SetValue( value );
			s.SetDecimals( decimals );
			s.OnValueChanged = changed;
			return s;
		}

		//////// SIZE

		var sz = e.GetNWVector( "Size", Vector( 100, 100, 100 ) );
		Size_x = Slider( Sheet_Size, Slider_pos_y1, "Size x:", 100, 4096, sz.X, 0, ( p, fValue ) => ConSize() );
		Size_y = Slider( Sheet_Size, Slider_pos_y2, "Size y:", 100, 4096, e.GetNWVector( "Size", Vector( 100, 100, 100 ) ).Y, 0, ( p, fValue ) => ConSize() );
		Size_z = Slider( Sheet_Size, Slider_pos_y3, "Size z:", 100, 4096, e.GetNWVector( "Size", Vector( 100, 100, 100 ) ).Z, 0, ( p, fValue ) => ConSize() );

		var Reset_Size = vgui.Create( "DButton" );
		Reset_Size.SetParent( Sheet_Size );
		Reset_Size.SetText( "Reset" );
		Reset_Size.SetPos( 200, 160 );
		Reset_Size.SetSize( Button_size_x, Button_size_y );
		Reset_Size.DoClick = btn0 =>
		{
			Size_x.SetValue( 100 );
			Size_y.SetValue( 100 );
			Size_z.SetValue( 100 );
			ConSize();
		};

		//////// ANGLE

		var an = e.GetNWAngle( "Ang", new Ang( 100, 100, 100 ) );
		Angle_x = Slider( Sheet_Ang, Slider_pos_y1, "Pitch:", -180, 180, an.P, 0, ( p, fValue ) => ConAngle() );
		Angle_y = Slider( Sheet_Ang, Slider_pos_y2, "Yaw:", -180, 180, e.GetNWAngle( "Ang", new Ang( 100, 100, 100 ) ).Y, 0, ( p, fValue ) => ConAngle() );
		Angle_z = Slider( Sheet_Ang, Slider_pos_y3, "Roll:", -180, 180, e.GetNWAngle( "Ang", new Ang( 100, 100, 100 ) ).R, 0, ( p, fValue ) => ConAngle() );

		var Reset_Ang = vgui.Create( "DButton" );
		Reset_Ang.SetParent( Sheet_Ang );
		Reset_Ang.SetText( "Reset" );
		Reset_Ang.SetPos( 200, 160 );
		Reset_Ang.SetSize( Button_size_x, Button_size_y );
		Reset_Ang.DoClick = btn1 =>
		{
			Angle_x.SetValue( 0 );
			Angle_y.SetValue( 0 );
			Angle_z.SetValue( 0 );
			ConAngle();
		};

		//////// POSITION

		var po = e.GetNWVector( "Pos", Vector( 100, 100, 100 ) );
		Pos_x = Slider( Sheet_Pos, Slider_pos_y1, "Position x:", -512, 512, po.X, 0, ( p, fValue ) => ConPos() );
		Pos_y = Slider( Sheet_Pos, Slider_pos_y2, "Position y:", -512, 512, e.GetNWVector( "Pos", Vector( 100, 100, 100 ) ).Y, 0, ( p, fValue ) => ConPos() );
		Pos_z = Slider( Sheet_Pos, Slider_pos_y3, "Position z:", -512, 512, e.GetNWVector( "Pos", Vector( 100, 100, 100 ) ).Z, 0, ( p, fValue ) => ConPos() );

		var Reset_Pos = vgui.Create( "DButton" );
		Reset_Pos.SetParent( Sheet_Pos );
		Reset_Pos.SetText( "Reset" );
		Reset_Pos.SetPos( 200, 160 );
		Reset_Pos.SetSize( Button_size_x, Button_size_y );
		Reset_Pos.DoClick = btn2 =>
		{
			Pos_x.SetValue( 0 );
			Pos_y.SetValue( 0 );
			Pos_z.SetValue( 0 );
			ConPos();
		};

		//////// COLOR

		var Col = vgui.Create( "DColorMixer", Sheet_Visual );
		Col.SetSize( 160, 160 );
		Col.SetPos( 25, 20 );

		var r_get = e.GetNWVector( "Col", Vector( 170, 189, 255 ) ).X;
		var g_get = e.GetNWVector( "Col", Vector( 170, 189, 255 ) ).Y;
		var b_get = e.GetNWVector( "Col", Vector( 170, 189, 255 ) ).Z;

		Col.SetColor( Color( r_get, g_get, b_get, 255 ) );
		Col.Think = aa =>
		{
			Col.ConVarThink();

			var r = Col.GetColor().R;
			var g = Col.GetColor().G;
			var b = Col.GetColor().B;

			/*VGUI.col_r:SetText("R: "..tostring(r));
			VGUI.col_r:SizeToContents();

			VGUI.col_g:SetText("G: "..tostring(g));
			VGUI.col_g:SizeToContents();

			VGUI.col_b:SetText("B: "..tostring(b));
			VGUI.col_b:SizeToContents();   */

			LocalPlayer().ConCommand( "SC_Visual_Col" + e.EntIndex() + " " + Lua.Num( r ) + " " + Lua.Num( g ) + " " + Lua.Num( b ) );
		};
		/*
		local col_r = vgui.Create("DLabel", Sheet_Visual);
		col_r:SetPos( 25, 130);
		col_r:SetText("R: "..tostring(Col:GetColor().r));
		col_r:SizeToContents();

		local col_g = vgui.Create("DLabel", Sheet_Visual);
		col_g:SetPos( 25, 150);
		col_g:SetText("G: "..tostring(Col:GetColor().g));
		col_g:SizeToContents();

		local col_b = vgui.Create("DLabel", Sheet_Visual);
		col_b:SetPos( 25, 170);
		col_b:SetText("B: "..tostring(Col:GetColor().b));
		col_b:SizeToContents();  */

		/////// MODEL

		var Model_box = (DComboBox)vgui.Create( "DComboBox", Sheet_Visual );
		Model_box.SetPos( 200, 20 );
		Model_box.SetSize( 80, 30 );
		//Model_box:SetMultiple( false )
		Model_box.Paint = () =>
		{
			surface.SetDrawColor( 155, 155, 155, 125 );
			surface.SetFont( "default" );
			surface.SetTextColor( 255, 255, 255, 255 );
			surface.DrawRect( 0, 0, Model_box.GetWide(), Model_box.GetTall() );
		};

		var sph = Model_box.AddChoice( "Sphere" );
		var box = Model_box.AddChoice( "Box" );
		var atla = Model_box.AddChoice( "Atlantis" );
		Model_box.SetToolTip( "Select your shield model." );

		var mod_get = e.GetNWString( "Mod", "models/Madman07/shields/sphere.mdl" );
		if ( mod_get == "models/Madman07/shields/sphere.mdl" ) Model_box.ChooseOption( "Sphere", 1 );
		else if ( mod_get == "models/Madman07/shields/box.mdl" ) Model_box.ChooseOption( "Box", 2 );
		else if ( mod_get == "models/Madman07/shields/atlantis.mdl" ) Model_box.ChooseOption( "Atlantis", 3 );

		Model_box.OnSelect = ( panel, index, value ) =>
		{
			LocalPlayer().ConCommand( "SC_Visual_Model" + e.EntIndex() + " " + index );
		};

		///// Variables

		// VGUI.col_r=col_r ... (col_r, col_g, col_b are nil: the labels above are commented out)
		// VGUI.Size_x=Size_x ... (the statics of this class)

		/////// OTHER

		var menudata = e.GetNWString( "MenuData", "0 0 0 0 5" ).Split( ' ' );

		var Power = vgui.Create( "DNumSlider", Sheet_Other );
		Power.SetPos( 25, 40 );
		Power.SetSize( 250, 50 );
		Power.SetText( "Faster - Stronger:" );
		Power.SetMin( -5 );
		Power.SetMax( 5 );
		Power.SetValue( tonumber( menudata[0] )!.Value );
		Power.SetDecimals( 2 );
		Power.SetToolTip( "Increasing the Strength will result into slower Regeneration and more Energy Usage." );
		Power.OnValueChanged = ( p, fValue ) => { };

		var Immunity = vgui.Create( "DCheckBoxLabel", Sheet_Other );
		Immunity.SetPos( 25, 100 );
		Immunity.SetText( "Immunity" );
		Immunity.SetValue( tobool( menudata[1] ) );
		Immunity.SizeToContents();
		Immunity.SetToolTip( "When this is enabled, the owner of the shield can always go or shoot through\nno matter if he was inside the shield when it was turned on or not." );

		var Draw_B = vgui.Create( "DCheckBoxLabel", Sheet_Other );
		Draw_B.SetPos( 25, 120 );
		Draw_B.SetText( "Always show Bubble" );
		Draw_B.SetValue( tobool( menudata[2] ) );
		Draw_B.SizeToContents();
		Draw_B.SetToolTip( "Different bubble effect (looks like Atlantis shield)." );

		var Atlantis = vgui.Create( "DCheckBoxLabel", Sheet_Other );
		Atlantis.SetPos( 25, 140 );
		Atlantis.SetText( "Atlantis Type" );
		Atlantis.SetValue( tobool( menudata[3] ) );
		Atlantis.SizeToContents();
		Atlantis.SetToolTip( "When this is enabled, shield is active as long, as it have enought power. Be carefull, it drains power really fast." );

		var NumPad = vgui.Create( "CtrlNumPad", Sheet_Other );
		NumPad.SetPos( 200, 100 );
		NumPad.NumPad1!.SetValue( menudata[4] );
		//NumPad:SetConVar1( "shield_core_activate" )
		NumPad.SetLabel1( "Activate shield" );
		NumPad.SetSize( 100, 50 );

		////////// BUTTONS

		var MenuButtonClose = vgui.Create( "DButton" );
		MenuButtonClose.SetParent( DermaPanel );
		MenuButtonClose.SetText( "Close" );
		MenuButtonClose.SetPos( 260, 300 );
		MenuButtonClose.SetSize( Button_size_x, Button_size_y );
		MenuButtonClose.DoClick = btn =>
		{
			LocalPlayer().ConCommand( "SC_Close" + e.EntIndex() );
			DermaPanel.Remove();
		};

		var MenuButtonCreate = vgui.Create( "DButton" );
		MenuButtonCreate.SetParent( DermaPanel );
		MenuButtonCreate.SetText( "OK" );
		MenuButtonCreate.SetPos( 160, 300 );
		MenuButtonCreate.SetSize( Button_size_x, Button_size_y );
		MenuButtonCreate.DoClick = btn =>
		{
			var Imm = 0;
			var Draw = 0;
			var Atl = 0;

			if ( Immunity.GetChecked() ) Imm = 1;
			if ( Draw_B.GetChecked() ) Draw = 1;
			if ( Atlantis.GetChecked() ) Atl = 1;

			ConSize();
			ConAngle();
			ConPos();
			LocalPlayer().ConCommand( "SC_Visual_Model" + e.EntIndex() + " " + "models/Madman07/shield/sphere.mdl" );
			LocalPlayer().ConCommand( "SC_Visual_Col" + e.EntIndex() + " " + Lua.Num( Col.GetColor().R ) + " " + Lua.Num( Col.GetColor().G ) + " " + Lua.Num( Col.GetColor().B ) );

			LocalPlayer().ConCommand( "SC_Apply" + e.EntIndex() + " " + Lua.Num( Power.GetValue() ) + " " + Imm + " " + Draw + " " + Atl + " " + Lua.Num( NumPad.NumPad1!.GetValue() ) );
			DermaPanel.Remove();
		};
	}
	// vgui.Register( "ShieldCoreEntry", VGUI )  -- ShieldCoreCl.Register

	public static void ShieldCorePanel( UserMessage um )
	{
		var ent = um.ReadEntity();
		if ( !GmodLib.IsValid( ent ) ) return;
		e = ent!;

		var Window = vgui.Create( "ShieldCoreEntry" );
		Window.SetMouseInputEnabled( true );
		Window.SetVisible( true );
	}
	// usermessage.Hook("ShieldCorePanel", ShieldCorePanel)  -- ShieldCoreCl.Register
}
