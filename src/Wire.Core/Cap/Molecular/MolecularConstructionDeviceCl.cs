using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Molecular;

/// <summary>
/// lua/entities/molecular_construction_device/cl_init.lua (Copyright (C) 2010 Llapp, AlexALX): the client ENT table, the MCDEntry panel and net.Receive("MCD").
/// GAP: DrawModel / HUDPaint / Derma / particles / dynamic lights are client engine features; the calls stay under their Lua names.
/// DNumSlider, DColorMixer and CtrlNumPad are the plain shim Panel (CtrlNumPad has NumPad1); the "Advance" value is a float here (SetNWFloat on the server).
/// </summary>
public sealed class MolecularConstructionDeviceCl : Entity
{
	/*
		molecular construction device for GarrysMod10
		Copyright (C) 2010  Llapp, AlexALX
	*/

	// include("shared.lua");
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then ENT.Category = ...; ENT.PrintName = ...; language.Add("molecular_construction_device", ...) end  -- the language strings are the engine layer's

	public const int RenderGroup = GmodConstShieldCore.RENDERGROUP_BOTH;

	public int MCD_hud = surface.GetTextureID( "VGUI/resources_hud/MCD" );

	public Dictionary<string, string> Sounds = new()
	{
		["Idle"] = Sound( "tech/mcd_idle.wav" ),
	};

	public Wire.Gmod.ParticleEmitter Emitter = null!, Emitter2 = null!;
	public CSoundPatch? IdleSound;
	public double KillTime, RefractSize, Aplha, Timer;
	public bool AlTr;
	public string ProgressMsg = "";
	public Entity? Ent;

	public override void Initialize()
	{
		Emitter = new Wire.Gmod.ParticleEmitter( new Vec3( 0, 0, 0 ) );
		Emitter2 = new Wire.Gmod.ParticleEmitter( new Vec3( 0, 0, 0 ) );
		IdleSound ??= CreateSound( this, Sounds["Idle"] );
		SetNetworkedInt( "Advance", 0 );
		KillTime = 0;
		RefractSize = 80;
		KillTime = CurTime() + 1.35;
		Aplha = 0;
		AlTr = true;
		ProgressMsg = SGLanguage.GetMessage( "mcd_progress" );
	}

	public override void Draw()
	{
		DrawModel();
		hook.Remove( "HUDPaint", ToString() + "MCD" );
		if ( LocalPlayer().GetEyeTrace().Entity == this && GmodLib.EyePos().Distance( GetPos() ) < 1024 )
		{
			hook.Add( "HUDPaint", ToString() + "MCD", args =>
			{
				var w = -30;
				var h = 72;
				surface.SetTexture( MCD_hud );
				surface.SetDrawColor( Color( 255, 255, 255, 155 ) );
				surface.DrawTexturedRect( ScrW() / 2 + 6 + w + 21, ScrH() / 2 - 40 - h, 104, 100 );

				surface.SetFont( "center2" );
				surface.SetFont( "header" );

				draw.DrawText( "MCD", "header", ScrW() / 2 + 70 + w, ScrH() / 2 + 43 - h - 74, Color( 0, 255, 255, 255 ), 0 );
				draw.DrawText( ProgressMsg, "center2", ScrW() / 2 + 40 + w, ScrH() / 2 + 65 - h - 70, Color( 209, 238, 238, 255 ), 0 );

				surface.SetFont( "center" );
				double percent = 0;
				if ( GmodLib.IsValid( this ) )
				{
					percent = GetNWFloat( "Advance", 0 );
				}
				var percentText = percent.ToString( "G", System.Globalization.CultureInfo.InvariantCulture ); // string.format("%G",percent) when percent>0, else the number 0
				draw.SimpleText( percentText + "%", "center", ScrW() / 2 + 40 + w, ScrH() / 2 + 85 - h - 70, Color( 209, 238, 238, 255 ), 0 );
				return null;
			} );
		}
	}

	/// <summary>Entity:DrawModel(): GAP, drawn by the engine layer.</summary>
	public void DrawModel() { }

	public override void OnRemove()
	{
		hook.Remove( "HUDPaint", ToString() + "MCD" );
		IdleSound!.Stop();
	}

	public override bool Think()
	{
		MolecularParticle();
		if ( GetNWBool( "IdleSound" ) )
		{
			IdleSound!.ChangePitch( 130, 140 ); // ChangePitch(130,140,100): the shim takes (pitch, delta)
			IdleSound.SetSoundLevel( 60 );
			IdleSound.PlayEx( 0.8, 97 );
		}
		else
		{
			IdleSound!.Stop();
		}
		if ( CurTime() > KillTime ) return false;
		if ( !IsValid() ) return false;
		NextThink( CurTime() + 0.0001 );
		return true;
	}

	public void MolecularParticle()
	{
		if ( GetNWBool( "StartEffects" ) )
		{
			// self.Timer = self.Timer or 0
			if ( Timer > CurTime() ) return;
			Timer = CurTime() + 0.00002;
			var mathe1 = math.random( -60, 60 );
			var mathe2 = math.random( -60, 60 );
			var mathe3 = math.random( -60, 60 );
			Ent = GetNWEntity( "CreatingEntity" );
			if ( GmodLib.IsValid( Ent ) )
			{
				var pos = Ent!.GetPos() + Ent.GetUp() * mathe1 + Ent.GetRight() * mathe2 + Ent.GetForward() * mathe3;
				var angle = ( Ent.GetPos() - pos ).GetNormalized() * ( Math.Abs( mathe1 ) + Math.Abs( mathe2 ) + Math.Abs( mathe3 ) * 5 );
				var pt = Emitter.Add( "sprites/gmdm_pickups/light", pos );
				pt.SetVelocity( angle );
				pt.SetDieTime( 1 );
				pt.SetAirResistance( 250 );
				pt.SetStartAlpha( 85 );
				pt.SetEndAlpha( 255 );
				pt.SetStartSize( 3 );
				pt.SetEndSize( 0.4 );
				pt.SetColor( math.random( 0, 255 ), math.random( 0, 255 ), math.random( 0, 255 ) );
				//pt:VelocityDecay(false);
				//self.Emitter:Finish();

				var size = math.random( 0.5, 0.7 ); // math.random with floats floors to an int in GMod's Lua
				var pt2 = Emitter2.Add( "sprites/gmdm_pickups/light", Ent.GetPos() );
				pt2.SetDieTime( 0.2 );
				pt2.SetAirResistance( 150 );
				pt2.SetStartAlpha( 0 );
				pt2.SetEndAlpha( 255 );
				pt2.SetStartSize( size );
				pt2.SetEndSize( size );
				pt2.SetColor( math.random( 0, 255 ), math.random( 0, 255 ), math.random( 0, 255 ) );
				//pt2:VelocityDecay(false);
				//self.Emitter2:Finish();

				var dynlight2 = DynamicLight( 0 );
				dynlight2.Pos = Ent.GetPos() - Ent.GetUp() * 10;
				dynlight2.Size = 200;
				dynlight2.Decay = 300;
				var col = GetNWVector( "EffColor" );
				dynlight2.R = col.X * 0.5;
				dynlight2.G = col.Y * 0.5;
				dynlight2.B = col.Z * 0.5;
				dynlight2.DieTime = CurTime() + 3;
			}
		}
	}

	/// <summary>The file body at load: vgui.Register("MCDEntry", VGUI) and net.Receive("MCD") of the client.</summary>
	public static void Hooks()
	{
		vgui.Register( "MCDEntry", () => new MCDEntry() );
		net.Receive( "MCD", ( int len ) =>
		{
			var e = net.ReadEntity();
			if ( !GmodLib.IsValid( e ) ) return;

			var Window = (MCDEntry)vgui.Create( "MCDEntry" );
			Window.SetMouseInputEnabled( true );
			Window.SetVisible( true );
			Window.SetEntity( e, net.ReadTable() as Dictionary<string, object?> ?? new() );
		} );
	}
}

/// <summary>The VGUI table "MCDEntry" of cl_init.lua.</summary>
public sealed class MCDEntry : Panel
{
	public DListView ComboBox = null!;
	/// <summary>ComboBox.Setup = function(self,classes): a field of the Lua list panel.</summary>
	public Action<Dictionary<string, object?>> Setup = null!;
	public Panel EffColor = null!;
	public new Entity? Entity;

	// function VGUI:Init()
	public override void Init()
	{
		var DermaPanel = vgui.Create( "DFrame" );
		//DermaPanel:SetPos( ScrW()/2 - 163.5,ScrH()/2 - 227.5 )
		DermaPanel.SetSize( 500, 455 );
		DermaPanel.Center();
		DermaPanel.SetTitle( SGLanguage.GetMessage( "mcd_title" ) );
		DermaPanel.SetVisible( true );
		DermaPanel.SetDraggable( false );
		DermaPanel.ShowCloseButton( true );
		DermaPanel.MakePopup();
		DermaPanel.Paint = () =>
		{
			surface.SetDrawColor( 80, 80, 80, 185 );
			surface.DrawRect( 0, 0, DermaPanel.GetWide(), DermaPanel.GetTall() );
		};
		/*
		local title = vgui.Create( "DLabel", DermaPanel );
		title:SetText(SGLanguage.GetMessage("mcd_title"));
		title:SetPos( 25, 0 );
		title:SetSize( 400, 25 );

		local image = vgui.Create("DImage" , DermaPanel);
		image:SetSize(16, 16);
		image:SetPos(5, 5);
		image:SetImage("gui/cap_logo");*/

		var DermaSettings = vgui.Create( "DPanel", DermaPanel );
		DermaSettings.SetPos( 230, 30 );
		DermaSettings.SetSize( 255, 410 );
		DermaSettings.Paint = () =>
		{
			var alpha = 100;
			var col = Color( 170, 170, 170, alpha );
			var col2 = Color( 100, 100, 100, alpha );
			var bor = 6;
			var diff = 2;

			draw.RoundedBox( bor, 0, 0, DermaSettings.GetWide(), DermaSettings.GetTall(), col );
			draw.RoundedBox( bor, diff, diff, DermaSettings.GetWide() - 2 * diff, DermaSettings.GetTall() - 2 * diff, col2 );
		};

		// DermaSettings.Label, .NumPad, .SizeNum, .Imm, .Phase, .Strengh, .Buble, .Effect, .Cont, .AntiNC, .Color: fields of the Lua panel table, locals here
		Panel Label_ = null!, NumPad = null!, SizeNum = null!, Imm = null!, Phase = null!, Strengh = null!, Buble = null!, Effect = null!, Cont = null!, AntiNC = null!, Color_ = null!;

		void UpdateSettings( string class_ ) // function DermaSettings:UpdateSettings(class)
		{
			Label_.SetVisible( true );
			NumPad.SetVisible( false );
			Color_.SetVisible( false );
			SizeNum.SetVisible( false );
			Imm.SetVisible( false );
			Phase.SetVisible( false );
			Strengh.SetVisible( false );
			Buble.SetVisible( false );
			Effect.SetVisible( false );
			Cont.SetVisible( false );
			AntiNC.SetVisible( false );

			if ( class_ == "jamming_device" || class_ == "shield_generator" || class_ == "cloaking_generator" || class_ == "tollan_disabler" )
			{
				NumPad.SetVisible( true );
				SizeNum.SetVisible( true );
				Imm.SetVisible( true );
				Label_.SetVisible( false );
			}

			if ( class_ == "shield_generator" )
			{
				Color_.SetVisible( true );
				Strengh.SetVisible( true );
				Buble.SetVisible( true );
				Effect.SetVisible( true );
				Cont.SetVisible( true );
				AntiNC.SetVisible( true );
				Imm.SetText( SGLanguage.GetMessage( "stool_immunity" ) );
				Imm.SetToolTip( SGLanguage.GetMessage( "stool_stargate_shield_imm" ) );
				Imm.SizeToContents();
			}

			if ( class_ == "cloaking_generator" )
			{
				Phase.SetVisible( true );
				Imm.SetText( SGLanguage.GetMessage( "stool_stargate_cloaking_ow" ) );
				Imm.SetToolTip( SGLanguage.GetMessage( "stool_stargate_cloaking_ow_desc" ) );
				Imm.SizeToContents();
			}

			if ( class_ == "jamming_device" )
			{
				Imm.SetText( SGLanguage.GetMessage( "stool_immunity" ) );
				Imm.SetToolTip( SGLanguage.GetMessage( "stool_jamming_imm_desc" ) );
				Imm.SizeToContents();
			}

			if ( class_ == "tollan_disabler" )
			{
				Imm.SetText( SGLanguage.GetMessage( "stool_immunity" ) );
				Imm.SetToolTip( SGLanguage.GetMessage( "stool_tollan_disabler_imm" ) );
				Imm.SizeToContents();
			}
		}

		var DPanel = vgui.Create( "DPanel", DermaSettings );
		DPanel.SetPos( 0, 5 );
		DPanel.SetSize( DermaSettings.GetWide() - 10, 20 );
		DPanel.CenterHorizontal();

		var Label = vgui.Create( "DLabel", DPanel );
		Label.SetFont( "OldDefaultSmall" );
		Label.SetPos( 15, 0 );
		Label.SetText( SGLanguage.GetMessage( "mcd_settings" ) );
		Label.SizeToContents();
		Label.SetColor( Color( 0, 0, 0 ) );
		Label.Center();

		Label = vgui.Create( "DLabel", DermaSettings );
		Label.SetPos( 0, 30 );
		Label.SetText( SGLanguage.GetMessage( "mcd_nosettings" ) );
		Label.SizeToContents();
		Label.Center();
		Label_ = Label;

		var NumPad_ = vgui.Create( "CtrlNumPad", DermaSettings );
		NumPad_.SetPos( 0, 30 );
		NumPad_.SetSize( 220, 100 );
		NumPad_.SetLabel1( SGLanguage.GetMessage( "mcd_toggle" ) );
		NumPad_.SetToolTip( SGLanguage.GetMessage( "mcd_toggle_desc" ) );
		NumPad_.CenterHorizontal();
		NumPad_.SetVisible( false );
		NumPad = NumPad_;

		var NumSliderThingy1 = vgui.Create( "DNumSlider", DermaSettings );
		NumSliderThingy1.SetPos( 15, 90 );
		NumSliderThingy1.SetSize( 235, 50 );
		NumSliderThingy1.SetText( SGLanguage.GetMessage( "mcd_size" ) );
		NumSliderThingy1.SetMin( 0 );
		NumSliderThingy1.SetMax( 1024 );
		NumSliderThingy1.SetValue( 800.0 );
		NumSliderThingy1.SetDecimals( 2 );
		NumSliderThingy1.SetToolTip( SGLanguage.GetMessage( "mcd_size_desc" ) );
		//NumSliderThingy1:CenterHorizontal();
		NumSliderThingy1.SetVisible( false );
		SizeNum = NumSliderThingy1;

		var CheckBoxThing1 = vgui.Create( "DCheckBoxLabel", DermaSettings );
		CheckBoxThing1.SetPos( 15, 130 );
		CheckBoxThing1.SetValue( 1.0 );
		CheckBoxThing1.SetVisible( false );
		Imm = CheckBoxThing1;
		var immunity = 0;

		var CheckBoxThing2 = vgui.Create( "DCheckBoxLabel", DermaSettings );
		CheckBoxThing2.SetPos( 15, 150 );
		CheckBoxThing2.SetText( SGLanguage.GetMessage( "stool_stargate_cloaking_nc" ) );
		CheckBoxThing2.SetValue( 0.0 );
		CheckBoxThing2.SizeToContents();
		CheckBoxThing2.SetToolTip( SGLanguage.GetMessage( "stool_stargate_cloaking_nc_desc" ) );
		CheckBoxThing2.SetVisible( false );
		Phase = CheckBoxThing2;
		var phaseshifting = 0;

		var NumSliderThingy2 = vgui.Create( "DNumSlider", DermaSettings );
		NumSliderThingy2.SetPos( 15, 150 );
		NumSliderThingy2.SetSize( 235, 20 );
		NumSliderThingy2.SetText( SGLanguage.GetMessage( "mcd_strengh" ) );
		NumSliderThingy2.SetMin( -5 );
		NumSliderThingy2.SetMax( 5 );
		NumSliderThingy2.SetValue( 0.0 );
		NumSliderThingy2.SetDecimals( 2 );
		NumSliderThingy2.SetToolTip( SGLanguage.GetMessage( "stool_stargate_shield_str_desc" ) );
		NumSliderThingy2.SetVisible( false );
		Strengh = NumSliderThingy2;

		var CheckBoxThing3 = vgui.Create( "DCheckBoxLabel", DermaSettings );
		CheckBoxThing3.SetPos( 15, 175 );
		CheckBoxThing3.SetText( SGLanguage.GetMessage( "stool_stargate_shield_db" ) );
		CheckBoxThing3.SetValue( 1.0 );
		CheckBoxThing3.SizeToContents();
		CheckBoxThing3.SetToolTip( SGLanguage.GetMessage( "stool_stargate_shield_db_desc" ) );
		CheckBoxThing3.SetVisible( false );
		Buble = CheckBoxThing3;
		var drawbubble = 0;

		var CheckBoxThing4 = vgui.Create( "DCheckBoxLabel", DermaSettings );
		CheckBoxThing4.SetPos( 15, 195 );
		CheckBoxThing4.SetText( SGLanguage.GetMessage( "stool_stargate_shield_se" ) );
		CheckBoxThing4.SetValue( 1.0 );
		CheckBoxThing4.SizeToContents();
		CheckBoxThing4.SetToolTip( SGLanguage.GetMessage( "stool_stargate_shield_se_desc" ) );
		CheckBoxThing4.SetVisible( false );
		Effect = CheckBoxThing4;
		var passing = 0;

		var CheckBoxThing5 = vgui.Create( "DCheckBoxLabel", DermaSettings );
		CheckBoxThing5.SetPos( 15, 215 );
		CheckBoxThing5.SetText( SGLanguage.GetMessage( "stool_stargate_shield_co" ) );
		CheckBoxThing5.SetValue( 0.0 );
		CheckBoxThing5.SizeToContents();
		CheckBoxThing5.SetToolTip( SGLanguage.GetMessage( "stool_stargate_shield_co_desc" ) );
		CheckBoxThing5.SetVisible( false );
		Cont = CheckBoxThing5;
		var containment = 0;

		var CheckBoxThing6 = vgui.Create( "DCheckBoxLabel", DermaSettings );
		CheckBoxThing6.SetPos( 15, 235 );
		CheckBoxThing6.SetText( SGLanguage.GetMessage( "stool_stargate_shield_an" ) );
		CheckBoxThing6.SetValue( 1.0 );
		CheckBoxThing6.SizeToContents();
		CheckBoxThing6.SetToolTip( SGLanguage.GetMessage( "stool_stargate_shield_an_desc" ) );
		CheckBoxThing6.SetVisible( false );
		AntiNC = CheckBoxThing6;
		var antiNC = 0;

		var color = vgui.Create( "DColorMixer", DermaSettings );
		color.SetSize( 225, 140 );
		color.SetPos( 15, 260 );
		color.SetColor( Color( 0, 0, 255, 255 ) );
		color.SetToolTip( SGLanguage.GetMessage( "mcd_color" ) );
		//color:SetPalette(false);
		color.SetAlphaBar( false );
		//color:CenterHorizontal();
		color.SetVisible( false );
		Color_ = color;

		var ComboBox_ = (DListView)vgui.Create( "DListView", DermaPanel );
		ComboBox_.SetPos( 15, 30 );
		ComboBox_.SetSize( 200, 230 );
		ComboBox_.SetMultiSelect( false );
		ComboBox_.Paint = () =>
		{
			surface.SetDrawColor( 155, 155, 155, 125 );
			surface.SetFont( "default" );
			surface.SetTextColor( 255, 255, 255, 255 );
			surface.DrawRect( 0, 0, ComboBox_.GetWide(), ComboBox_.GetTall() );
		};

		ComboBox_.AddColumn( SGLanguage.GetMessage( "mcd_device" ) );
		ComboBox_.Columns[0].DoClick = _ => { }; // ComboBox.Columns[1].DoClick = function() end
		ComboBox = ComboBox_;
		Setup = classes =>
		{
			void Row( string key, string text )
			{
				ComboBox_.AddLine( SGLanguage.GetMessage( text ), key ).SetToolTip( SGLanguage.GetMessage( "mcd_device_desc" ) + "\n" + SGLanguage.GetMessage( "mcd_classname", key ) );
			}
			bool Has( string k ) => classes.TryGetValue( k, out var v ) && Lua.Truthy( v );
			if ( Has( "cloaking_generator" ) ) Row( "cloaking_generator", "stool_cloak" );
			if ( Has( "shield_generator" ) ) Row( "shield_generator", "stool_shield" );
			if ( Has( "jamming_device" ) ) Row( "jamming_device", "stool_jamming" );
			if ( Has( "telchak" ) ) Row( "telchak", "entity_telchak" );
			if ( Has( "zpm_mk3" ) ) Row( "zpm_mk3", "stool_zpm_mk3" );
			if ( Has( "tollan_disabler" ) ) Row( "tollan_disabler", "stool_tolland" );
			//ComboBox:AddLine("Anti Preori Device", "anti_prior")
			if ( Has( "naquadah_generator" ) ) Row( "naquadah_generator", "naq_gen_mk1" );
			if ( Has( "arthur_mantle" ) ) Row( "arthur_mantle", "entity_arthurs_mantle" );
			Row( "replicator", "mcd_replicator" );
			if ( Has( "fnp90" ) ) Row( "fnp90", "weapon_p90" );
			if ( Has( "weapon_asura" ) ) Row( "weapon_asura", "weapon_asuran" );
			if ( Has( "weapon_zat" ) ) Row( "weapon_zat", "weapon_zat" );
			if ( Has( "sg_medkit" ) ) Row( "sg_medkit", "weapon_misc_atl_medkit" );
			if ( Has( "naquadah_bottle" ) ) Row( "naquadah_bottle", "stool_naq_bottle" );
			ComboBox_.SortByColumn( 1, false );
		};
		ComboBox_.SetToolTip( SGLanguage.GetMessage( "mcd_device_desc" ) );
		ComboBox_.OnRowSelected = ( self, index, row ) =>
		{
			UpdateSettings( Lua.ToStr( row.GetValue( 2 ) ) );
		};

		DPanel = vgui.Create( "DPanel", DermaPanel );
		DPanel.SetPos( 15, 270 );
		DPanel.SetSize( 200, 100 );
		var DPanel2 = DPanel;
		DPanel.Paint = () =>
		{
			var alpha = 100;
			var col = Color( 170, 170, 170, alpha );
			var col2 = Color( 100, 100, 100, alpha );
			var bor = 6;
			var diff = 2;

			draw.RoundedBox( bor, 0, 0, DPanel2.GetWide(), DPanel2.GetTall(), col );
			draw.RoundedBox( bor, diff, diff, DPanel2.GetWide() - 2 * diff, DPanel2.GetTall() - 2 * diff, col2 );
		};
		//DPanel:CenterHorizontal()

		Label = vgui.Create( "DLabel", DPanel );
		Label.SetFont( "OldDefaultSmall" );
		Label.SetPos( 0, 5 );
		Label.SetText( SGLanguage.GetMessage( "mcd_effcolor" ) );
		Label.SizeToContents();
		//Label:Center();
		Label.CenterHorizontal();

		var ecolor = vgui.Create( "DColorMixer", DPanel );
		ecolor.SetSize( 190, 68 );
		ecolor.SetPos( 0, 25 );
		ecolor.SetColor( Color( 170, 189, 255, 255 ) );
		ecolor.SetToolTip( SGLanguage.GetMessage( "mcd_effcolor_desc" ) );
		ecolor.SetPalette( false );
		ecolor.SetAlphaBar( false );
		ecolor.CenterHorizontal();
		ecolor.SetColor( Color( 247, 51, 12, 0 ) );
		EffColor = ecolor;

		var MenuButtonClose = vgui.Create( "DButton" );
		MenuButtonClose.SetParent( DermaPanel );
		MenuButtonClose.SetText( SGLanguage.GetMessage( "mcd_close" ) );
		MenuButtonClose.SetPos( 15, 415 );
		MenuButtonClose.SetSize( 200, 25 );
		MenuButtonClose.DoClick = btn =>
		{
			DermaPanel.Remove();
		};

		var MenuButtonCreate = vgui.Create( "DButton" );
		MenuButtonCreate.SetParent( DermaPanel );
		MenuButtonCreate.SetText( SGLanguage.GetMessage( "mcd_create" ) );
		MenuButtonCreate.SetPos( 15, 380 );
		MenuButtonCreate.SetSize( 200, 25 );
		MenuButtonCreate.DoClick = btn =>
		{
			var sel = ComboBox_.GetSelected();
			if ( sel.Count > 0 ) // ComboBox:GetSelected()[1] and ComboBox:GetSelected()
			{
				var class_ = Lua.ToStr( sel[0].GetValue( 2 ) );
				if ( CheckBoxThing1.GetChecked() ) { immunity = 1; }
				if ( CheckBoxThing2.GetChecked() ) { phaseshifting = 1; }
				if ( CheckBoxThing3.GetChecked() ) { drawbubble = 1; }
				if ( CheckBoxThing4.GetChecked() ) { passing = 1; }
				if ( CheckBoxThing5.GetChecked() ) { containment = 1; }
				if ( CheckBoxThing6.GetChecked() ) { antiNC = 1; }
				var col = color.GetColor();
				var ecol = ecolor.GetColor();
				// local this_ent = string.Explode(" ",tostring(e))   (e is a nil global here, tostring(nil) is the string "nil")
				net.Start( "MCD" );
				net.WriteEntity( Entity );
				net.WriteString( class_ );
				net.WriteVector( new Vec3( ecol.R, ecol.G, ecol.B ) );
				if ( class_ == "tollan_disabler" || class_ == "cloaking_generator" || class_ == "shield_generator" || class_ == "jamming_device" )
				{
					net.WriteInt( (int)NumSliderThingy1.GetValue(), 16 );
					net.WriteBit( util.tobool( immunity ) );
					net.WriteBit( util.tobool( phaseshifting ) );
					net.WriteInt( (int)NumSliderThingy2.GetValue(), 16 );
					net.WriteBit( util.tobool( drawbubble ) );
					net.WriteBit( util.tobool( passing ) );
					net.WriteBit( util.tobool( containment ) );
					net.WriteBit( util.tobool( antiNC ) );
					net.WriteInt( (int)NumPad_.NumPad1!.GetValue(), 16 );
					net.WriteInt( (int)col.R, 8 );
					net.WriteInt( (int)col.G, 8 );
					net.WriteInt( (int)col.B, 8 );
				}
				net.SendToServer();

				DermaPanel.Remove();
			}
		};
	}

	// function VGUI:SetEntity(e,classes)
	public void SetEntity( Entity? e, Dictionary<string, object?> classes )
	{
		Entity = e;
		if ( !GmodLib.IsValid( e ) ) return;
		var col = e!.GetNWVector( "EffColor" );
		EffColor.SetColor( Color( col.X, col.Y, col.Z ) );
		Setup( classes );
	}
	// vgui.Register( "MCDEntry", VGUI )  -- MolecularConstructionDeviceCl.Hooks
}
