#pragma warning disable CS0162 // the CLIENT / SERVER of the shim keep the "if SERVER then ... else ... end" blocks of the Lua; the world decides which half runs
using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.SgcMonitor;

/// <summary>lua/entities/sgc_monitor/screens/gate_data.lua: the "Gate data monitor" screen (ID 3), the server and the client half in one class. draw.DrawTLine of that file is SgcDraw.DrawTLine (ShimSgcMonitor.cs).</summary>
public sealed class ScreenGateData : SgcMonitorScreen
{
	public ScreenGateData() { Name = "Gate data monitor"; ID = 3; }

	static string CharAt( string s, int i ) => i >= 1 && i <= s.Length ? s[i - 1].ToString() : "nil";

	// if SERVER then (Initialize and Think are empty)
	public override bool Trigger( bool curr, int key, bool value )
	{
		if ( !SERVER ) return false;
		if ( !curr ) return false;
		return false;
	}
	// else

	public override void Bind()
	{
		if ( SERVER ) return;
		BindServerVar( "Open", "AnimDA", ( ent, name, old, @new ) =>
		{
			OpenCTimer = CurTime();
			Open = @new is true;
		} );
	}

	public bool[] Boxes = new bool[37];
	public double BoxesTimer;
	/// <summary>self.Digits1: a string, or false (null).</summary>
	public List<string?> Digits1 = new();
	public double Digits1Timer;
	public string?[] Digits2 = new string?[5];
	public double Digits2Timer;
	public double OpenCTimer;
	public bool Open;

	public override void Initialize( bool reinit = false )
	{
		if ( SERVER ) return;
		Boxes = new bool[37];
		BoxesTimer = CurTime();

		Digits1 = new();
		Digits1Timer = CurTime() - 1;
		if ( GetServerBool( "Connected", false ) && GetServerBool( "Active", false ) )
		{
			for ( var i = 1; i <= 32; i++ )
			{
				var str = "";
				for ( var _ = 1; _ <= 25; _++ )
				{
					str = str + tostring( math.random( 0, 9 ) );
				}
				Digits1.Insert( 0, str );
			}
		}
		Digits2 = new string?[5];
		Digits2Timer = CurTime() - 3;

		OpenCTimer = CurTime() - 1;
		Open = GetServerBool( "Open", false );
	}

	static readonly int MainLeft = surface.GetTextureID( "glebqip/data_screen_1/main_left" );
	static readonly int MainRight = surface.GetTextureID( "glebqip/data_screen_1/main_right" );
	static readonly int GateFrame = surface.GetTextureID( "glebqip/data_screen_1/gate_frame" );

	static readonly int Gate = surface.GetTextureID( "glebqip/data_screen_1/gate_back" );
	static readonly int Ring = surface.GetTextureID( "glebqip/dial_screen_1/ring" );
	static readonly int RingArcs = surface.GetTextureID( "glebqip/dial_screen_1/ringarcs" );
	static readonly int Chevron = surface.GetTextureID( "glebqip/dial_screen_1/chevron" );
	static readonly int Chevron7 = surface.GetTextureID( "glebqip/dial_screen_1/chevron7" );
	static readonly int ChevronBox = surface.GetTextureID( "glebqip/dial_screen_1/chevronbox" );

	static readonly int OpenRed = surface.GetTextureID( "glebqip/data_screen_1/openred" );

	static readonly WireColor Red = Color( 239, 0, 0 );

	// function draw.DrawTLine(x1,y1,x2,y2,sz) ... end: SgcDraw.DrawTLine (ShimSgcMonitor.cs)

	public override void Draw( WireColor MainColor, WireColor SecondColor, WireColor ChevBoxesColor )
	{
		var open = GetServerBool( "Open", false );
		var py = Mod( CurTime() - Digits1Timer, 0.5 ) * 2 - 1;

		surface.SetDrawColor( MainColor );
		surface.SetTexture( MainLeft );
		surface.DrawTexturedRectRotated( 127, 192, 256, 512, 0 );
		surface.SetTexture( MainRight );
		surface.DrawTexturedRectRotated( 380, 303, 256, 256, 0 );
		surface.SetTexture( GateFrame );
		surface.DrawTexturedRectRotated( 380, 105, 256, 256, 0 );
		surface.SetTexture( Gate );
		surface.DrawTexturedRectRotated( 381, 105, 256, 256, 0 );
		surface.SetDrawColor( SecondColor );
		surface.SetTexture( RingArcs );
		surface.DrawTexturedRectRotated( 381, 105, 196, 196, 0 );
		surface.SetTexture( Ring );
		surface.DrawTexturedRectRotated( 381, 105, 197, 197, GetServerInt( "RingAngle", 0 ) - 4.615 );

		surface.SetTexture( OpenRed );
		if ( open )
		{
			for ( var i = 0; i <= ( CurTime() - OpenCTimer > 2 ? 2 : 0 ); i++ )
			{
				var anim = Mod( CurTime() + i * 2 - OpenCTimer, 4 );
				if ( anim < 3 )
				{
					surface.SetDrawColor( Red );
					surface.DrawTexturedRectRotated( 381, 105, 256 * anim / 3, 256 * anim / 3, 0 );
				}
				else if ( anim < 4 )
				{
					surface.SetDrawColor( Color( 220, 0, 0, ( 4 - anim ) * 255 ) );
					surface.DrawTexturedRectRotated( 381, 105, 256, 256, 0 );
				}
			}

			surface.SetDrawColor( Red );
			SgcDraw.DrawTLine( 381, 31, 381, 179, 2 );
			SgcDraw.DrawTLine( 307, 105, 456, 105, 2 );
		}
		else
		{
			surface.SetDrawColor( MainColor );
			SgcDraw.DrawTLine( 381, 83, 381, 127, 2 );
			SgcDraw.DrawTLine( 359, 105, 403, 105, 2 );
		}

		surface.SetDrawColor( SecondColor );
		for ( var i = 1; i <= 36; i++ )
		{
			if ( Boxes[i] )
			{
				double x = 0, y = 0;
				if ( i > 18 ) x = 34;
				if ( ( i > 9 && i < 19 ) || i > 27 ) y = 32;
				if ( Boxes[i] )
				{
					surface.DrawRect( 436 + i % 3 * 6 + x, 313 + Mod( Math.Ceiling( i / 3.0 - 1 ), 3 ) * 6 + y, 4, 4 );
				}
			}
		}

		var ChevronState = Math.Clamp( ( CurTime() - OpenCTimer ) * 4, 0, 1 );
		if ( !GetServerBool( "Open" ) ) ChevronState = 1 - ChevronState;
		for ( var i = 1; i <= 9; i++ )
		{
			var ang = 180 - ( 360.0 / 9 ) * i;
			var rad = math.rad( ang );
			double X = math.sin( rad ) * ( 86 - ChevronState * 4.5 ), Y = math.cos( rad ) * ( 86 - ChevronState * 4.5 );
			double X2 = math.sin( rad ) * ( 93 + ChevronState * 4.5 ), Y2 = math.cos( rad ) * ( 93 + ChevronState * 4.5 );
			var active = CharAt( GetServerString( "Chevrons" ), i == 9 ? 7 : i > 5 ? i - 2 : i > 3 ? i + 4 : i ) == "1";
			surface.SetDrawColor( active ? Red : SecondColor );
			if ( i < 9 )
			{
				surface.SetTexture( Chevron );
				surface.DrawTexturedRectRotated( 381 + X, 105 + Y, 25, 25, ang + 180 );
			}
			else
			{
				surface.SetTexture( Chevron7 );
				surface.DrawTexturedRectRotated( 381 + X, 105 + Y, 25, 25, 0 );
			}
			surface.SetDrawColor( active ? Red : ChevBoxesColor );
			surface.SetTexture( ChevronBox );
			surface.DrawTexturedRectRotated( 381 + X2, 105 + Y2, 12, 12, ang + 180 );
		}

		draw.SimpleText( "RECEIVING DATA", "Marlett_21", 90, 19, SecondColor, TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );

		draw.SimpleText( "CONDITION:", "Marlett_15", 255, 210, MainColor, TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );

		if ( CurTime() - Digits2Timer < 4 )
		{
			var anim = Mod( CurTime() - Digits2Timer, 4 );
			double x = 0, w = 0;
			if ( anim < 1 )
			{
				w = anim;
			}
			else if ( anim > 3 )
			{
				x = anim - 3;
				w = 1;
			}
			if ( w > 0 ) render.SetScissorRect( 255 + x * 152, 332, 255 + x * 152 + 152 * w, 332 + 41, true );
			for ( var i = 0; i <= 3; i++ )
			{
				if ( Digits2[i + 1] != null )
				{
					draw.SimpleText( Digits2[i + 1]!, "Marlett_10", 259, 338 + i * 10, SecondColor, TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
					//SCR.drawText(259,402+i*10,self.Digits2[i+1],0,1,SecondColor,font("Marlett",10)) --FIXME
				}
			}
		}

		render.SetScissorRect( 88, 33, 246, 371, true );
		if ( Digits1.Count > 0 )
		{
			for ( var i = 0; i <= Digits1.Count - 1; i++ )
			{
				if ( Digits1[i] != null )
				{
					//SCR.drawText(92,97+(i+py)*9,Digits[i+1],0,1,SecondColor,font("Marlett",10))
					draw.SimpleText( Digits1[i]!, "Marlett_12", 92, 33 + ( i + py ) * 11 + 2, SecondColor, TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
				}
			}
		}
		render.SetScissorRect( 0, 0, 0, 0, false );
		if ( open )
		{
			surface.SetDrawColor( Color( 109, 196, 255, 100 ) );
			surface.DrawRect( 88, 350, 158, 22 );
		}
		if ( open )
		{
			draw.SimpleText( "ACTIVE", "Marlett_15", 330, 210, Color( 20, 160, 20 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
		}
		else
		{
			var Alpha = Math.Abs( math.sin( CurTime() * math.pi / 2 ) );
			surface.SetAlphaMultiplier( Alpha );
			if ( GetServerBool( "Connected", false ) )
			{
				draw.SimpleText( "IDLE", "Marlett_15", 330, 210, MainColor, TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
			}
			else
			{
				draw.SimpleText( "UNKNOWN", "Marlett_15", 330, 210, Red, TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
			}
		}
		if ( open ) draw.SimpleText( "PROCESSING", "Marlett_15", 8, 366, SecondColor, TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
	}

	public override void Think( bool curr, double dT = 0 )
	{
		if ( SERVER ) return;
		if ( !curr ) return;
		var connected = GetServerBool( "Connected", false );
		var active = GetServerBool( "Active", false );
		var open = GetServerBool( "Open", false );

		if ( CurTime() - BoxesTimer > 0.15 && connected )
		{
			for ( var i = 1; i <= 36; i++ )
			{
				Boxes[i] = math.random() > 0.4;
			}
			BoxesTimer = CurTime();
		}
		if ( CurTime() - Digits1Timer > 0.5 )
		{
			if ( connected && active )
			{
				var str = "";
				for ( var _ = 1; _ <= 25; _++ )
				{
					str = str + tostring( math.random( 0, 9 ) );
				}
				Digits1.Insert( 0, str );
			}
			else
			{
				Digits1.Insert( 0, null ); // table.insert(self.Digits1,1,false)
			}
			if ( Digits1.Count >= 33 ) Digits1.RemoveAt( 32 ); // table.remove(self.Digits1,33)
			Digits1Timer = CurTime();
		}
		if ( CurTime() - Digits2Timer > 4 )
		{
			if ( connected && active )
			{
				for ( var i = 1; i <= 4; i++ )
				{
					var str = "";
					for ( var j = 1; j <= 36; j++ )
					{
						str = str + tostring( math.random( 0, 9 ) );
					}
					Digits2[i] = str;
				}
			}
			else
			{
				if ( Digits2[1] != null ) Digits2 = new string?[5];
			}
			Digits2Timer = CurTime();
		}
	}
	// end
}
