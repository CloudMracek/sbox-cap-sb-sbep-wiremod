using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>
/// lua/entities/destiny_timer.lua: the CLIENT block (fonts, Draw, and the net.Receive window).
/// GAPS: the Lua `autocloseval` global is nil, so SetValue(autocloseval) is SetValue(nil); SGLanguage.GetMessage("entity_main_cat"/"entity_dest_timer") set Category / PrintName.
/// </summary>
public class DestinyTimerCl : Entity
{
	public string PrintName = "Destiny Timer";
	public string Category = "Stargate Carter Addon Pack";
	public int RenderGroup = GmodConstShieldCore.RENDERGROUP_BOTH;
	public bool AutomaticFrameAdvance = true;

	public override void Draw()
	{
		DrawModel();

		var pos = GetPos() + GetUp() * 2.5 - GetForward() * 2;
		var ang = GetAngles();
		ang = ang.RotateAroundAxis( ang.Up(), -90 );
		ang = ang.RotateAroundAxis( ang.Up(), 180 );

		var Time = GetNetworkedInt( "time", 0 );
		var maxtime = GetNetworkedInt( "maxtime", 0 );

		var Col = Color( 200, 230, 255, 255 );
		if ( Time < 11 && maxtime == 0 ) Col = Color( 225, 50, 50, 255 );
		else if ( maxtime != 0 && Time > maxtime - 11 ) Col = Color( 225, 50, 50, 255 );

		var TimeStr = gmstring.ToMinutesSeconds( Time );
		//surface.SetFont("AncientsT");

		var font = "AncientsT";
		if ( GetNWBool( "Font", false ) )
		{
			font = "DigitalTimer";
			pos = GetPos() + GetUp() * 2.5 - GetForward() * 3.2;
		}

		cam.Start3D2D( pos, ang, 0.07 );
		draw.DrawText( TimeStr, font, 0, 0, Col, TEXT_ALIGN_CENTER );
		cam.End3D2D();
	}

	static void Send( Entity ent, int type, int? t = null, bool? bit = null, double? val = null )
	{
		net.Start( "CAP.DestinyTimer" );
		net.WriteEntity( ent );
		net.WriteInt( type, 4 );
		if ( t != null ) net.WriteInt( t.Value, 8 );
		if ( val != null ) net.WriteInt( (int)math.Clamp( val.Value, 0, 59 ), 8 );
		if ( bit != null ) net.WriteBit( bit.Value );
		net.SendToServer();
	}

	/// <summary>The file body at load: the two surface.CreateFont calls and the net.Receive of the client.</summary>
	public static void Hooks()
	{
		surface.CreateFont( "AncientsT", new Dictionary<string, object?> { ["font"] = "Anquietas", ["size"] = 70, ["weight"] = 400, ["antialias"] = true, ["additive"] = true } );
		surface.CreateFont( "DigitalTimer", new Dictionary<string, object?> { ["font"] = "quiver", ["size"] = 90, ["weight"] = 400, ["antialias"] = true, ["additive"] = true } );

		net.Receive( "CAP.DestinyTimer", ( int len ) =>
		{
			var ent = net.ReadEntity();
			if ( !Wire.Gmod.Gmod.IsValid( ent ) ) return;
			var val_min = net.ReadInt( 16 );
			var val_sec = net.ReadInt( 16 );
			var val_start = util.tobool( net.ReadBit() );
			var val_stop = util.tobool( net.ReadBit() );
			var val_close = util.tobool( net.ReadBit() );
			var val_countup = util.tobool( net.ReadBit() );
			var val_font = util.tobool( net.ReadBit() );

			var DermaPanel = vgui.Create( "DFrame" );
			DermaPanel.SetSize( 300, 160 );
			DermaPanel.Center();
			DermaPanel.SetTitle( "" );
			DermaPanel.SetVisible( true );
			DermaPanel.SetDraggable( false );
			DermaPanel.ShowCloseButton( true );
			DermaPanel.MakePopup();
			DermaPanel.Paint = () =>
			{
				surface.SetDrawColor( 80, 80, 80, 185 );
				surface.DrawRect( 0, 0, DermaPanel.GetWide(), DermaPanel.GetTall() );
			};

			var image = vgui.Create( "DImage", DermaPanel );
			image.SetSize( 16, 16 );
			image.SetPos( 5, 5 );
			( (DImage)image ).SetImage( "gui/cap_logo" );

			var title = vgui.Create( "DLabel", DermaPanel );
			title.SetText( SGLanguage.GetMessage( "destimer_title" ) );
			title.SetPos( 25, 0 );
			title.SetSize( 400, 25 );

			title = vgui.Create( "DLabel", DermaPanel );
			title.SetText( SGLanguage.GetMessage( "destimer_time" ) );
			title.SetPos( 10, 32 );
			title.SizeToContents();

			// minwang.OnValueChanged / secwang.OnValueChanged: the clamp of the text, then the message
			Action<Panel, double> wang( int t ) => ( self, val ) =>
			{
				var w = (DNumberWang)self;
				if ( val > w.m_numMax ) w.SetText( w.m_numMax!.Value.ToString() );
				else if ( val < w.m_numMin ) w.SetText( w.m_numMin!.Value.ToString() );
				Send( ent!, 0, t, null, val );
			};

			var minwang = (DNumberWang)vgui.Create( "DNumberWang", DermaPanel );
			minwang.SetPos( 65, 30 );
			minwang.SetSize( 30, 20 );
			minwang.SetMinMax( 0, 59 );
			minwang.SetDecimals( 0 );
			minwang.SetValue( val_min );
			( (Panel)minwang ).OnValueChanged = wang( 0 );

			var secwang = (DNumberWang)vgui.Create( "DNumberWang", DermaPanel );
			secwang.SetPos( 100, 30 );
			secwang.SetSize( 30, 20 );
			secwang.SetMinMax( 0, 59 );
			secwang.SetDecimals( 0 );
			secwang.SetValue( val_sec );
			( (Panel)secwang ).OnValueChanged = wang( 1 );

			DCheckBoxLabel check( string text, string desc, int y, bool val, int t )
			{
				var cb = (DCheckBoxLabel)vgui.Create( "DCheckBoxLabel", DermaPanel );
				cb.SetText( SGLanguage.GetMessage( text ) );
				cb.SizeToContents();
				cb.SetPos( 10, y );
				cb.SetValue( (object?)null ); // SetValue( autocloseval ): the global is nil
				cb.SizeToContents();
				cb.SetToolTip( SGLanguage.GetMessage( desc ) );
				cb.SetChecked( val );
				cb.OnChange = ( self, v ) => Send( ent!, 0, t, v );
				return cb;
			}

			var autostart = check( "destimer_autostart", "destimer_autostart_desc", 55, val_start, 2 );
			var autostop = check( "destimer_autostop", "destimer_autostop_desc", 75, val_stop, 3 );
			var autoclose = check( "destimer_autoclose", "destimer_autoclose_desc", 95, val_close, 4 );
			var countup = check( "destimer_countup", "destimer_countup_desc", 115, val_countup, 5 );
			var font = check( "destimer_font", "destimer_font_desc", 135, val_font, 6 );

			Panel button( string text, int y, int type )
			{
				var b = vgui.Create( "DButton", DermaPanel );
				b.SetParent( DermaPanel );
				b.SetText( SGLanguage.GetMessage( text ) );
				b.SetPos( 160, y );
				b.SetSize( 130, 25 );
				( (DButton)b ).DoClick = _ => Send( ent!, type );
				return b;
			}

			var startButton = button( "destimer_start", 34, 1 );
			var stopButton = button( "destimer_stop", 64, 2 );
			var resetButton = button( "destimer_reset", 94, 3 );
			var closeButton = button( "destimer_close", 124, 4 );
		} );
	}
}
