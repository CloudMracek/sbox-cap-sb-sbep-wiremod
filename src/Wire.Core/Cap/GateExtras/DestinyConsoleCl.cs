#pragma warning disable CS0162 // the CLIENT / SERVER consts of the shim keep the "if CLIENT" blocks of the Lua; the engine layer runs the client ones
using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.GateExtras;

/// <summary>
/// lua/entities/destiny_console/cl_init.lua: the client side of the Destiny console (the wire name / value screen, the aiming button box and the
/// "DestConsoleEntry" settings window). GAP: the client's entity is this mirror class ("destiny_console#cl"), the server's is
/// <see cref="DestinyConsoleEntity"/>; the HUDPaint hook reads the aiming button from the server class (shared.lua), so the mirror holds the same table.
/// </summary>
public class DestinyConsoleCl : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public static string PrintName = "Destiny Console";
	public static string Category = "Stargate Carter Addon Pack";

	// ENT.RenderGroup = RENDERGROUP_BOTH;   (GAP: RenderGroup is not modelled)
	public static int HoloText;

	public Entity? Screen;
	public int WireMode; // self.Wire (renamed: Wire is the namespace)
	public string NameA = "", NameB = "", NameC = "", NameD = "", NameE = "", NameF = "", NameG = "", NameH = "";
	public int ValueA, ValueB, ValueC, ValueD, ValueE, ValueF, ValueG, ValueH;

	/// <summary>The file level part of the Lua, run once per world.</summary>
	public static void Load( GmodWorld w )
	{
		w.Enter();
		HoloText = surface.GetTextureID( "VGUI/resources_hud/sgu_screen" );
		var font = new Dictionary<string, object?>
		{
			["font"] = "coolvetica",
			["size"] = 50.0,
			["weight"] = 400.0,
			["antialias"] = true,
			["additive"] = false,
		};
		surface.CreateFont( "DestConsole", font );

		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		Category = SGLanguage.GetMessage( "entity_main_cat" ) ?? Category;
		PrintName = SGLanguage.GetMessage( "entity_dest_console" ) ?? PrintName;
		// end

		w.Register( "destiny_console#cl", () => new DestinyConsoleCl() );

		hook.Add( "HUDPaint", "Console.Hook.HUDPaint.ShowButtons", a => { HUDPaintShowButtons(); return null; } );

		vgui.Register( "DestConsoleEntry", () => new DestConsoleEntry(), "Panel" );
		usermessage.Hook( "DestConsole", DestConsole );
	}

	/// <summary>ENT:GetAimingButton(p) (shared.lua).</summary>
	public int? GetAimingButton( Entity p ) => DestinyConsoleEntity.AimingButton( this, p );

	public override void Initialize()
	{
		WireMode = 0;

		NameA = "";
		NameB = "";
		NameC = "";
		NameD = "";
		NameE = "";
		NameF = "";
		NameG = "";
		NameH = "";

		ValueA = 0;
		ValueB = 0;
		ValueC = 0;
		ValueD = 0;
		ValueE = 0;
		ValueF = 0;
		ValueG = 0;
		ValueH = 0;
	}

	public override bool Think()
	{
		if ( !IsValid( Screen ) ) { Screen = GetNetworkedEntity( "Screen" ); }

		WireMode = GetNWInt( "Wire", 0 );

		if ( WireMode == 1 )
		{
			NameA = GetNWString( "NameA", "" );
			NameB = GetNWString( "NameB", "" );
			NameC = GetNWString( "NameC", "" );
			NameD = GetNWString( "NameD", "" );

			ValueA = GetNWInt( "ValueA", 0 );
			ValueB = GetNWInt( "ValueB", 0 );
			ValueC = GetNWInt( "ValueC", 0 );
			ValueD = GetNWInt( "ValueD", 0 );
		}
		else if ( WireMode == 2 )
		{
			NameE = GetNWString( "NameE", "" );
			NameF = GetNWString( "NameF", "" );
			NameG = GetNWString( "NameG", "" );
			NameH = GetNWString( "NameH", "" );

			ValueE = GetNWInt( "ValueE", 0 );
			ValueF = GetNWInt( "ValueF", 0 );
			ValueG = GetNWInt( "ValueG", 0 );
			ValueH = GetNWInt( "ValueH", 0 );
		}
		return false;
	}

	public override void Draw()
	{
		DrawModel();

		if ( IsValid( Screen ) )
		{
			if ( WireMode > 0 && WireMode < 3 )
			{
				var nameA = "";
				var nameB = "";
				var nameC = "";
				var nameD = "";

				double valueA = 0;
				double valueB = 0;
				double valueC = 0;
				double valueD = 0;

				if ( WireMode == 1 )
				{
					nameA = NameA;
					nameB = NameB;
					nameC = NameC;
					nameD = NameD;

					valueA = ValueA;
					valueB = ValueB;
					valueC = ValueC;
					valueD = ValueD;
				}
				else
				{
					nameA = NameE;
					nameB = NameF;
					nameC = NameG;
					nameD = NameH;

					valueA = ValueE;
					valueB = ValueF;
					valueC = ValueG;
					valueD = ValueH;
				}

				var col = Color( 255, 255, 255 );

				var factor = 5;

				var data = Screen!.GetAttachment( Screen.LookupAttachment( "ScreenCenter" ) );
				if ( !(data != null && data.Pos != null && data.Ang != null) ) return;
				var ang = data.Ang;
				ang = ang.RotateAroundAxis( ang.Right(), -90 ); // the Lua rotates data.Ang itself, so the second axis is the Up of the rotated angle
				ang = ang.RotateAroundAxis( ang.Up(), 90 );
				cam.Start3D2D( data.Pos, ang, 0.05 );
				draw.SimpleText( nameA, "DestConsole", -10 * factor, -20 * factor, col, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
				draw.SimpleText( Lua.Num( valueA ), "DestConsole", 25 * factor, -20 * factor, col, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
				draw.SimpleText( nameB, "DestConsole", -10 * factor, -7 * factor, col, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
				draw.SimpleText( Lua.Num( valueB ), "DestConsole", 25 * factor, -7 * factor, col, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );

				draw.SimpleText( nameC, "DestConsole", -10 * factor, 7 * factor, col, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
				draw.SimpleText( Lua.Num( valueC ), "DestConsole", 25 * factor, 7 * factor, col, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
				draw.SimpleText( nameD, "DestConsole", -10 * factor, 20 * factor, col, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
				draw.SimpleText( Lua.Num( valueD ), "DestConsole", 25 * factor, 20 * factor, col, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
				cam.End3D2D();
			}
		}
	}

	// hook.Add("HUDPaint","Console.Hook.HUDPaint.ShowButtons", function() ... end)
	static void HUDPaintShowButtons()
	{
		var (x, y) = gui.MousePos();
		if ( x == 0 && y == 0 ) // Avoids this popping up, if the dial dialogue is opened
		{
			var p = LocalPlayer();
			if ( IsValid( p ) )
			{
				var trace = LocalPlayer().GetEyeTrace();
				if ( trace.Hit && IsValid( trace.Entity ) )
				{
					var e = trace.Entity;
					if ( e.GetClass() == "destiny_console" )
					{
						// i = e:GetAimingButton(LocalPlayer())   (a global in the Lua)
						var i = ((DestinyConsoleCl)e).GetAimingButton( LocalPlayer() );
						string? txt = null;
						if ( i == 1 ) txt = "1";
						else if ( i == 2 ) txt = "2";
						else if ( i == 3 ) txt = "3";
						else if ( i == 4 ) txt = "4";
						else if ( i == 5 ) txt = "5";
						else if ( i == 6 ) txt = "6";
						else if ( i == 7 ) txt = "7";
						else if ( i == 8 ) txt = "8";
						else if ( i == 9 ) txt = "A";
						else if ( i == 10 ) txt = "B";
						else if ( i == 11 ) txt = "Screen1";
						else if ( i == 12 ) txt = "Screen2";
						else if ( i == 13 ) txt = "Kino1";
						else if ( i == 14 ) txt = "Kino2";
						else if ( i == 15 ) txt = "Kino3";
						else if ( i == 16 ) txt = "Kino4";
						else if ( i == 17 )
						{
							if ( e.GetNWBool( "Core", false ) )
							{
								txt = "Shield Core";
							}
							else
							{
								txt = "DHD";
							}
						}

						if ( txt != null )
						{
							draw.WordBox( 8, ScrW() / 2 - 10, ScrH() / 2 - 60, txt, "Default", Color( 50, 50, 75, 100 ), Color( 255, 255, 255, 255 ) );
						}

					}
				}
			}
		}
	}

	// function DestConsole(um)
	static void DestConsole( UserMessage um )
	{
		var e = um.ReadEntity();
		if ( !IsValid( e ) ) return;
		var Window = (DestConsoleEntry)vgui.Create( "DestConsoleEntry" );
		Window.SetEntity( e );
		Window.SetMouseInputEnabled( true );
		Window.SetVisible( true );
		var vars = new[] { "A", "B", "C", "D", "E", "F", "G", "H" };
		foreach ( var v in vars )
		{
			Window.SetValText( v, um.ReadString() );
		}
		// VGUI.TextB = um:ReadString();
		// VGUI.TextC = um:ReadString();
		// VGUI.TextD = um:ReadString();
	}
}

/// <summary>local VGUI = {} ... vgui.Register( "DestConsoleEntry", VGUI ): the settings window of the console.</summary>
public sealed class DestConsoleEntry : Panel
{
	public Entity? Entity;
	public Panel? textA, textB, textC, textD, textE, textF, textG, textH;

	public override void Init()
	{
		var DermaPanel = vgui.Create( "DFrame" );
		DermaPanel.SetPos( ScrW() / 2 - 235, ScrH() / 2 - 115 );
		DermaPanel.SetSize( 470, 230 );
		DermaPanel.SetTitle( "Destiny Console Setings" );
		DermaPanel.SetVisible( true );
		DermaPanel.SetDraggable( false );
		DermaPanel.ShowCloseButton( false );
		DermaPanel.MakePopup();
		DermaPanel.Paint = () =>
		{
			surface.SetDrawColor( 80, 80, 80, 185 );
			surface.DrawRect( 0, 0, DermaPanel.GetWide(), DermaPanel.GetTall() );
		};

		var image = vgui.Create( "TGAImage", DermaPanel );
		image.SetSize( 10, 10 );
		image.SetPos( 10, 10 );
		image.LoadTGAImage( "materials/gui/cap_logo.tga", "MOD" );

		var label1 = vgui.Create( "DLabel", DermaPanel );
		label1.SetParent( DermaPanel );
		label1.SetPos( 20, 45 );
		label1.SetText( "ValueA Description:" );
		label1.SizeToContents();

		var label2 = vgui.Create( "DLabel", DermaPanel );
		label2.SetParent( DermaPanel );
		label2.SetPos( 20, 75 );
		label2.SetText( "ValueB Description:" );
		label2.SizeToContents();

		var label3 = vgui.Create( "DLabel", DermaPanel );
		label3.SetParent( DermaPanel );
		label3.SetPos( 20, 105 );
		label3.SetText( "ValueC Description:" );
		label3.SizeToContents();

		var label4 = vgui.Create( "DLabel", DermaPanel );
		label4.SetParent( DermaPanel );
		label4.SetPos( 20, 135 );
		label4.SetText( "ValueD Description:" );
		label4.SizeToContents();

		var label5 = vgui.Create( "DLabel", DermaPanel );
		label5.SetParent( DermaPanel );
		label5.SetPos( 250, 45 );
		label5.SetText( "ValueE Description:" );
		label5.SizeToContents();

		var label6 = vgui.Create( "DLabel", DermaPanel );
		label6.SetParent( DermaPanel );
		label6.SetPos( 250, 75 );
		label6.SetText( "ValueF Description:" );
		label6.SizeToContents();

		var label7 = vgui.Create( "DLabel", DermaPanel );
		label7.SetParent( DermaPanel );
		label7.SetPos( 250, 105 );
		label7.SetText( "ValueG Description:" );
		label7.SizeToContents();

		var label8 = vgui.Create( "DLabel", DermaPanel );
		label8.SetParent( DermaPanel );
		label8.SetPos( 250, 135 );
		label8.SetText( "ValueH Description:" );
		label8.SizeToContents();

		var textA = vgui.Create( "DTextEntry", DermaPanel );
		textA.SetParent( DermaPanel );
		textA.SetSize( 80, 20 );
		textA.SetPos( 140, 40 );
		textA.SetText( "" );
		textA.SetAllowNonAsciiCharacters( true );
		this.textA = textA;

		var textB = vgui.Create( "DTextEntry", DermaPanel );
		textB.SetParent( DermaPanel );
		textB.SetSize( 80, 20 );
		textB.SetPos( 140, 70 );
		textB.SetText( "" );
		textB.SetAllowNonAsciiCharacters( true );
		this.textB = textB;

		var textC = vgui.Create( "DTextEntry", DermaPanel );
		textC.SetParent( DermaPanel );
		textC.SetSize( 80, 20 );
		textC.SetPos( 140, 100 );
		textC.SetText( "" );
		textC.SetAllowNonAsciiCharacters( true );
		this.textC = textC;

		var textD = vgui.Create( "DTextEntry", DermaPanel );
		textD.SetParent( DermaPanel );
		textD.SetSize( 80, 20 );
		textD.SetPos( 140, 130 );
		textD.SetText( "" );
		textD.SetAllowNonAsciiCharacters( true );
		this.textD = textD;

		var textE = vgui.Create( "DTextEntry", DermaPanel );
		textE.SetParent( DermaPanel );
		textE.SetSize( 80, 20 );
		textE.SetPos( 370, 40 );
		textE.SetText( "" );
		textE.SetAllowNonAsciiCharacters( true );
		this.textE = textE;

		var textF = vgui.Create( "DTextEntry", DermaPanel );
		textF.SetParent( DermaPanel );
		textF.SetSize( 80, 20 );
		textF.SetPos( 370, 70 );
		textF.SetText( "" );
		textF.SetAllowNonAsciiCharacters( true );
		this.textF = textF;

		var textG = vgui.Create( "DTextEntry", DermaPanel );
		textG.SetParent( DermaPanel );
		textG.SetSize( 80, 20 );
		textG.SetPos( 370, 100 );
		textG.SetText( "" );
		textG.SetAllowNonAsciiCharacters( true );
		this.textG = textG;

		var textH = vgui.Create( "DTextEntry", DermaPanel );
		textH.SetParent( DermaPanel );
		textH.SetSize( 80, 20 );
		textH.SetPos( 370, 130 );
		textH.SetText( "" );
		textH.SetAllowNonAsciiCharacters( true );
		this.textH = textH;

		var cancel = vgui.Create( "DButton", DermaPanel );
		cancel.SetParent( DermaPanel );
		cancel.SetSize( 70, 25 );
		cancel.SetPos( 290, 190 );
		cancel.SetText( "Cancel" );
		cancel.DoClick = _ =>
		{
			net.Start( "destiny_console" );
			net.WriteEntity( Entity );
			net.WriteBit( false );
			net.SendToServer();
			DermaPanel.Remove();
		};

		var OK = vgui.Create( "DButton", DermaPanel );
		OK.SetParent( DermaPanel );
		OK.SetSize( 70, 25 );
		OK.SetPos( 380, 190 );
		OK.SetText( "OK" );
		OK.DoClick = _ =>
		{
			net.Start( "destiny_console" );
			net.WriteEntity( Entity );
			net.WriteBit( true );
			net.WriteString( textA.GetValueString() );
			net.WriteString( textB.GetValueString() );
			net.WriteString( textC.GetValueString() );
			net.WriteString( textD.GetValueString() );
			net.WriteString( textE.GetValueString() );
			net.WriteString( textF.GetValueString() );
			net.WriteString( textG.GetValueString() );
			net.WriteString( textH.GetValueString() );
			net.SendToServer();
			DermaPanel.Remove();
		};

	}

	public void SetEntity( Entity? ent )
	{
		Entity = ent;
	}

	public void SetValText( string val, string text )
	{
		// self["text"..val]:SetText(text)
		var t = val switch { "A" => textA, "B" => textB, "C" => textC, "D" => textD, "E" => textE, "F" => textF, "G" => textG, _ => textH };
		t!.SetText( text );
	}
}
