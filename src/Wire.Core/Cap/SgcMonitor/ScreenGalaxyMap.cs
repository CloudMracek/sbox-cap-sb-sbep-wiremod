#pragma warning disable CS0162 // the CLIENT / SERVER of the shim keep the "if SERVER then ... else ... end" blocks of the Lua; the world decides which half runs
using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.SgcMonitor;

/// <summary>lua/entities/sgc_monitor/screens/galaxy_map.lua: the "Galaxy map" screen (ID 5), the server and the client half in one class.</summary>
public sealed class ScreenGalaxyMap : SgcMonitorScreen
{
	public ScreenGalaxyMap() { Name = "Galaxy map"; ID = 5; }

	// if SERVER then
	// the Lua fields are false or a number; 0 is truthy
	public double ScrollX, ScrollY, Zoom;
	public double? ScrollingX, ScrollingY, Zooming;

	// client
	public int Show;
	public double ShowTimer;
	public double? Scrooling;
	public sealed class Star { public double xsz, ysz, x, y; public int texture; public int ang; public WireColor col; }
	public List<Star> Stars = new();

	public override void Bind()
	{
		if ( SERVER ) return;
		BindMonitorVar( "GalaxyMapZoom", "Sound", ( _, _, _, _ ) => { Scrooling = CurTime(); } );
		BindMonitorVar( "GalaxyMapScrollX", "Sound", ( _, _, _, _ ) => { Scrooling = CurTime(); } );
		BindMonitorVar( "GalaxyMapScrollY", "Sound", ( _, _, _, _ ) => { Scrooling = CurTime(); } );
	}

	static readonly int[] StarTextures = BuildStars();
	static int[] BuildStars()
	{
		var s = new int[20];
		for ( var i = 1; i <= 20; i++ )
		{
			s[i - 1] = surface.GetTextureID( "glebqip/galaxy_map_1/stars" + i );
		}
		return s;
	}

	public override void Initialize( bool reinit = false )
	{
		if ( SERVER )
		{
			ScrollX = 0;
			ScrollingX = null;
			ScrollY = 0;
			ScrollingY = null;
			Zoom = 0;
			Zooming = 0;
			return;
		}
		Show = -1;
		ShowTimer = CurTime() - 2;
		Stars = new();

		var layers = 1;
		for ( var ly = layers; ly >= 0; ly-- ) //layers
		{
			for ( var i = 1; i <= ( ly == 0 ? 4 : 9 ); i++ )
			{
				double x, y;
				double xsize = 395.0 / 2, ysize = 364.0 / 2;
				if ( ly == 0 )
				{
					x = xsize * ( ( i - 1 ) % 2 ) - xsize / 2; y = ysize * Math.Floor( ( i - 1 ) / 2.0 ) - ysize / 2;
				}
				else
				{
					x = -xsize + xsize * ( ( i - 1 ) % 3 ); y = -ysize + ysize * Math.Floor( ( i - 1 ) / 3.0 );
				}
				double mxx = xsize + ly * 80, mxy = ( 328 - 32 ) / 2.0 + (double)ly / layers * 80;
				Stars.Add( new Star
				{
					xsz = mxx,
					ysz = mxy,
					x = x,
					y = y,
					texture = StarTextures[(int)math.random( 1, StarTextures.Length ) - 1],
					ang = (int)math.random( 1, 4 ),
					col = Color( 200, 200, 200, 255 - 150.0 / layers * ly )
				} );
			}
		}
	}

	const double ADD = 1.11;
	public override void Think( bool curr, double dT = 0 )
	{
		if ( SERVER )
		{
			if ( !curr ) return;
			if ( ScrollingX != null )
			{
				ScrollX = math.Clamp( ScrollX + dT * ScrollingX.Value, -Zoom * ADD, Zoom * ADD );
				SetMonitorFloat( "GalaxyMapScrollX", ScrollX );
			}
			if ( ScrollingY != null )
			{
				ScrollY = math.Clamp( ScrollY + dT * ScrollingY.Value, -Zoom * ADD, Zoom * ADD );
				SetMonitorFloat( "GalaxyMapScrollY", ScrollY );
			}
			if ( Zooming != null )
			{
				Zoom = math.Clamp( Zoom + dT * 2 * Zooming.Value, 0, 2 );
				ScrollX = math.Clamp( ScrollX, -Zoom * ADD, Zoom * ADD );
				ScrollY = math.Clamp( ScrollY, -Zoom * ADD, Zoom * ADD );
				SetMonitorFloat( "GalaxyMapZoom", Zoom );
				SetMonitorFloat( "GalaxyMapScrollX", ScrollX );
				SetMonitorFloat( "GalaxyMapScrollY", ScrollY );
			}
			return;
		}
		if ( !curr ) return;
		var count = GetServerBool( "Connected", false ) ? GetServerInt( "AddressCount", 0 ) : 0;
		if ( Show != count && CurTime() - ShowTimer > 0.1 )
		{
			if ( Show < count )
			{
				Show = Show + 1;
			}
			else
			{
				Show = Show - 1;
			}
			EmitSound( "glebqip/galaxy_map_beep2.wav", 65, 100, 0.8 );
			ShowTimer = CurTime();
		}
		if ( Scrooling != null && CurTime() - Scrooling.Value > 0.15 ) Scrooling = null;
	}

	public override bool Trigger( bool curr, int key, bool value )
	{
		if ( key == 151 ) Zooming = value ? 1 : null;
		if ( key == 152 ) Zooming = value ? -1 : null;
		if ( key == 17 ) ScrollingY = value ? -1 : null;
		if ( key == 18 ) ScrollingY = value ? 1 : null;
		if ( key == 19 ) ScrollingX = value ? -1 : null;
		if ( key == 20 ) ScrollingX = value ? 1 : null;
		return false;
	}

	// else
	static readonly int MainFrame = surface.GetTextureID( "glebqip/galaxy_map_1/mainframe" );
	static readonly int Gate = surface.GetTextureID( "glebqip/galaxy_map_1/gate" );
	static readonly int Arrow = surface.GetTextureID( "glebqip/galaxy_map_1/arrow" );
	static readonly WireColor Red = Color( 239, 0, 0 );

	static readonly string[] gates = { "STD", "MOV", "INF", "ATL", "TOL", "UNI" };
	static string GateType( int t ) => t >= 1 && t <= gates.Length ? gates[t - 1] : "";

	public override void Draw( WireColor MainColor, WireColor SecondColor, WireColor ChevBoxesColor )
	{
		surface.SetDrawColor( MainColor );
		surface.SetTexture( MainFrame );
		surface.DrawTexturedRectRotated( 256, 192, 512, 512, 0 );

		var zoom = GetMonitorFloat( "GalaxyMapZoom", 0 ) + 1;
		var size = zoom - 1;
		double scrx = GetMonitorFloat( "GalaxyMapScrollX", 0 ), scry = GetMonitorFloat( "GalaxyMapScrollY", 0 );
		//render stars
		var xsize = 395.0 / 2 * zoom;
		var ysize = 364.0 / 2 * zoom;
		render.SetScissorRect( 11, 12, 402, 372, true );
		foreach ( var tbl in Stars )
		{
			var x = 207 + tbl.x * zoom - tbl.xsz * scrx; // + (xsize-1)*(i%2) - xsize/2
			var y = 192 + tbl.y * zoom - tbl.ysz * scry; //(scry*layer)/2*(328-32)+ysize*math.ceil(i/2-1) - ysize/2
			surface.SetTexture( tbl.texture );
			//surface.SetDrawColor(Color(150 - (layer-1)*150,150 - (layer-1)*150,150 - (layer-1)*150))
			surface.SetDrawColor( tbl.col );
			var ang = tbl.ang;
			surface.DrawTexturedRectRotated( x, y, ang % 2 == 0 ? xsize : ysize, ang % 2 == 1 ? xsize : ysize, ang * 90 );
		}
		if ( Show >= 0 )
		{
			surface.SetTexture( Gate );
			double minx = 9 - 16 * zoom, maxx = 404 + 16 * zoom, miny = 10 - ( 16 + 8 ) * zoom, maxy = 374 + 16 * zoom;
			for ( var i = 0; i <= Show; i++ )
			{
				var col = GetServerBool( "AddressBlocked" + i, false ) ? Red : SecondColor;
				var tcol = GetServerBool( "AddressBlocked" + i, false ) ? Red : Color( 50, 150, 50 );
				double x = ( GetServerFloat( "AddressX" + i, 0 ) - 0.5 ) * zoom - scrx / 2, y = ( GetServerFloat( "AddressY" + i, 0 ) - 0.5 ) * zoom - scry / 2;
				double xpos = 207 + 16 + x * ( 359 + 16 ) + 2, ypos = 192 - 8 + y * ( 328 - 24 );
				//local xpos, ypos = 207+x*359+2, 192+y*(328-32) FIXME TEST
				if ( i == 0 && ( xpos < minx || xpos > maxx || ypos < miny || ypos > maxy ) )
				{
					var x2 = math.Clamp( x, -0.54, 0.5 );
					var y2 = math.Clamp( y, -0.51, 0.57 );
					surface.SetDrawColor( Color( 50, 200, 50 ) );
					surface.SetTexture( Arrow );
					surface.DrawTexturedRectRotated( 207 + x2 * 375 + 20, 192 + y2 * ( 328 - 24 ) - 8, 32, 32, 180 + Math.Atan2( ( x2 - 0.02 ) / 1.04, ( y2 - 0.03 ) / 1.08 ) * 180 / Math.PI );
					surface.SetTexture( Gate );
				}
				if ( xpos < minx || xpos > maxx ) continue;
				if ( ypos < miny || ypos > maxy ) continue;
				if ( i == 0 )
				{
					surface.SetDrawColor( Color( 50, 200, 50 ) );
				}
				else
				{
					surface.SetDrawColor( col );
				}

				var text = TextEllipsis( GetServerString( "AddressName" + i, "" ), 50, "Marlett_10" );
				surface.DrawTexturedRectRotated( xpos, ypos, 32 + 20 * ( size ), 32 + 20 * ( size ), 0 );
				draw.SimpleText( text ?? "", "Marlett_10", xpos, ypos + 20 + 10 * size, tcol, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
				draw.SimpleText( GetServerString( "Address" + i, "" ), "Marlett_10", xpos, ypos + 28 + 10 * size, tcol, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
				//draw.SimpleText(gates[self:GetServerInt("AddressType"..i,1)], "Marlett_12", 9+x*359+2, 10+y*328+38, SecondColor, TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER)
			}
		}
		render.SetScissorRect( 0, 0, 0, 0, false );
		var iadd = Math.Max( 0, Math.Floor( ( Show - 1 ) / 14.0 ) );
		for ( var i = iadd * 14 + 1; i <= Show; i++ )
		{
			var col = GetServerBool( "AddressBlocked" + i, false ) ? Red : SecondColor;
			var y = i - iadd * 14 - 1;
			var text = TextEllipsis( GetServerString( "AddressName" + i, "" ), 33, "Marlett_10" );
			draw.SimpleText( text ?? "", "Marlett_10", 414, 16 + y * 26, col, TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
			draw.SimpleText( GetServerString( "AddressGalaxy" + i, "" ), "Marlett_10", 414, 23 + y * 26, col, TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
			draw.SimpleText( GateType( GetServerInt( "AddressType" + i, 1 ) ), "Marlett_10", 414, 30 + y * 26, col, TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );

			draw.SimpleText( Wire.Gates.G.Fmt( "%08X", (double)GetServerInt( "AddressCRC" + i, 0 ) ), "Marlett_10", 472, 23 + y * 26, col, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
			//draw.SimpleText(self:GetServerString("Address"..i,""), "Marlett_10", xpos,ypos+28+10*size, Color(50,150,50), TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER)
		}
	}
	// end
}
