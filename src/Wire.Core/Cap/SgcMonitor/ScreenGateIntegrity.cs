#pragma warning disable CS0162 // the CLIENT / SERVER of the shim keep the "if SERVER then ... else ... end" blocks of the Lua; the world decides which half runs
using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.SgcMonitor;

using Matrix = Wire.Gmod.Matrix;

/// <summary>lua/entities/sgc_monitor/screens/gate_integrity.lua: the "Gate integrity monitor" screen (ID 4), the server and the client half in one class.</summary>
public sealed class ScreenGateIntegrity : SgcMonitorScreen
{
	public ScreenGateIntegrity() { Name = "Gate integrity monitor"; ID = 4; }

	// if SERVER then (Initialize, Think and Trigger are empty)
	public override bool Trigger( bool curr, int key, bool value ) => false;
	// else

	public bool[] Boxes = new bool[37];
	public double BoxesTimer;
	/// <summary>self.Digits: a string, or false (null).</summary>
	public List<string?> Digits = new();
	public double DigitsTimer;
	/// <summary>self.Lines: 1..200, nil entries are null.</summary>
	public double?[] Lines = new double?[202];
	int LinesLength() { var n = 0; while ( n + 1 < Lines.Length && Lines[n + 1] != null ) n++; return n; }
	public int LinesState;
	public double LinesTimer;
	public Matrix Matrix = new();
	/// <summary>self.WarnPlayed: true, false, or the number of seconds (1.5, 11, -1).</summary>
	public object WarnPlayed = true;
	public int Warn;
	public bool WarnState;
	public double WarnTimer;
	public double? TestTimer;
	/// <summary>self.AnalyzingCode: the characters of the code (string.Explode("", code)).</summary>
	public List<string> AnalyzingCode = new();
	/// <summary>self.AnalyzedCode: index (1-based) to character, a table with holes.</summary>
	public Dictionary<int, string> AnalyzedCode = new();
	public int State;
	public int CodeState;

	public override void Initialize( bool reinit = false )
	{
		if ( SERVER ) return;
		Boxes = new bool[37];
		BoxesTimer = CurTime();

		Digits = new();
		DigitsTimer = CurTime();

		Lines = new double?[202];
		LinesState = 0;
		LinesTimer = CurTime();
		Matrix = new Matrix();
		if ( !reinit )
		{
			WarnPlayed = true;
			Warn = 0;
			WarnState = false;
			WarnTimer = CurTime() - 10;


			AnalyzingCode = new();
			AnalyzedCode = new();
			State = 0;
			CodeState = 0;
		}
	}

	static string CharAt( string s, int i ) => i >= 1 && i <= s.Length ? s[i - 1].ToString() : "nil";

	static readonly int MainFrame = surface.GetTextureID( "glebqip/integrity_screen_1/mainframe" );
	static readonly int CodeRes = surface.GetTextureID( "glebqip/integrity_screen_1/code_response" );

	static readonly int WarnIncom = surface.GetTextureID( "glebqip/integrity_screen_1/warn_incomming" );
	static readonly int WarnRec = surface.GetTextureID( "glebqip/integrity_screen_1/warn_receive" );
	static readonly int WarnAcc = surface.GetTextureID( "glebqip/integrity_screen_1/warn_accept" );
	static readonly int WarnExp = surface.GetTextureID( "glebqip/integrity_screen_1/warn_expired" );
	static readonly int WarnErr = surface.GetTextureID( "glebqip/integrity_screen_1/warn_error" );

	//local Gradient = surface.GetTextureID("vgui/gradient_down")
	static readonly int CenterGrad = surface.GetTextureID( "gui/center_gradient" );

	static readonly WireColor Red = Color( 239, 0, 0 );

	public override void Draw( WireColor MainColor, WireColor SecondColor, WireColor ChevBoxesColor )
	{
		surface.SetDrawColor( MainColor );
		surface.SetTexture( MainFrame );
		surface.DrawTexturedRectRotated( 256, 192, 512, 512, 0 );
		if ( WarnState && Warn == 1 )
		{
			surface.SetDrawColor( 196, 33, 33, 255 );
			SgcDraw.DrawTLine( 0, 3, 512, 3, 8 );
			SgcDraw.DrawTLine( 0, 0, 0, 384, 8 );
			SgcDraw.DrawTLine( 0, 381, 512, 381, 8 );
			SgcDraw.DrawTLine( 514, 0, 514, 384, 8 );
		}
		surface.SetDrawColor( SecondColor );
		for ( var i = 1; i <= 36; i++ )
		{
			if ( Boxes[i] )
			{
				double x = 0, y = 0;
				if ( i > 18 ) x = 26;
				if ( ( i > 9 && i < 19 ) || i > 27 ) y = 26;
				surface.DrawRect( 21 + i % 3 * 5 + x, 305 + Mod( Math.Ceiling( i / 3.0 - 1 ), 3 ) * 5 + y, 3, 3 );
			}
		}

		draw.SimpleText( "SIGNAL DATA", "Marlett_21", 305, 32, SecondColor, TEXT_ALIGN_LEFT, TEXT_ALIGN_BOTTOM );
		draw.SimpleText( "DECODING", "Marlett_16", 305, 38, SecondColor, TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );

		var py = Mod( CurTime() - DigitsTimer, 0.1 ) * 10 - 1;
		render.SetScissorRect( 306, 45, 493, 205, true );
		if ( Digits.Count > 0 )
		{
			for ( var i = 0; i <= Digits.Count - 1; i++ )
			{
				if ( Digits[i] != null )
				{
					draw.SimpleText( Digits[i]!, "Marlett_10", 306, 49 + ( i + py ) * 9, SecondColor, TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
				}
			}
		}
		render.SetScissorRect( 0, 0, 0, 0, false );

		if ( State > 0 && State < 3 )
		{
			double oldx = 0;
			double oldy = 0;
			var max = State == 1 ? Math.Min( 1, ( CurTime() - LinesTimer ) * 3 ) : 1;
			render.SetScissorRect( 240, 217, 240 + 265 * max, 309, true );
			var n = LinesLength();
			for ( var i = 1; i <= n; i++ )
			{
				var x1 = oldx; //269/#self.Lines*i
				var x2 = Math.Floor( 263.0 / n * ( i + 1 ) ); oldx = x2;
				var y1 = oldy; //self.Lines[i] or 0
				var y2 = Math.Floor( Lines[i + 1] ?? 0 ); oldy = y2;

				if ( State == 2 && ( ( CurTime() - LinesTimer ) >= ( (double)i / n ) * 2 ) )
				{
					surface.SetDrawColor( Color( 184, 100, 85 ) );
				}
				else
				{
					surface.SetDrawColor( Color( 114, 99, 84 ) );
				}
				//draw.DrawTLine(240+x1,263+y1,238+x2,263+y2,2)
				surface.DrawLine( 240 + x1, 263 + y1, 240 + x2, 263 + y2 );
			}
			if ( State == 2 && ( CurTime() - LinesTimer ) < 2.14 )
			{
				surface.SetDrawColor( Color( 100, 190, 120 ) );
				surface.SetTexture( CenterGrad );
				surface.DrawTexturedRect( 243 + ( CurTime() - LinesTimer ) / 2 * 259, 216, 10, 94 );
				render.SetScissorRect( 306, 45, 493, 205, true );
				surface.DrawTexturedRect( 305, 196 - ( CurTime() - LinesTimer ) / 2 * 150, 189, 10 );
			}
			render.SetScissorRect( 0, 0, 0, 0, false );
		}
		if ( State >= 3 )
		{
			surface.SetDrawColor( MainColor );
			surface.SetTexture( CodeRes );
			surface.DrawTexturedRectRotated( 372, 262, 256, 128, 0 );
			for ( var i = 1; i <= 14; i++ )
			{
				if ( !AnalyzedCode.ContainsKey( i ) ) continue;
				draw.SimpleText( AnalyzedCode[i], "Marlett_35", 264 + ( i - 1 ) % 7 * 36, 247 + Math.Ceiling( i / 7.0 - 1 ) * 41, Color( 57, 153, 87 ), TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
			}
		}
		if ( State == 1 )
		{
			surface.SetAlphaMultiplier( Math.Abs( math.sin( CurTime() * math.pi ) ) );
			draw.SimpleText( "UNAUTHORIZED", "Marlett_29", 373, 330, SecondColor, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
			draw.SimpleText( "ACTIVATION", "Marlett_29", 373, 355, SecondColor, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
			surface.SetAlphaMultiplier( 1 );
		}
		else if ( State == 2 )
		{
			draw.SimpleText( "ANALYZING", "Marlett_29", 373, 330, SecondColor, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
			draw.SimpleText( "SIGNAL", "Marlett_29", 373, 355, SecondColor, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
		}
		else if ( State >= 3 )
		{
			draw.SimpleText( "SIGNAL", "Marlett_29", 373, 330, SecondColor, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
			draw.SimpleText( "ANALYZED", "Marlett_29", 373, 355, SecondColor, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
		}

		var anim = Math.Clamp( ( CurTime() - WarnTimer ) * 8, 0, 1 ); // self.WarnTimer and ... or 1: WarnTimer is always a number
		var scale = WarnState ? anim : 1 - anim;
		if ( WarnState || scale > 0 )
		{
			if ( Warn == 1 )
			{
				surface.SetTexture( WarnIncom );
			}
			else if ( Warn == 2 )
			{
				surface.SetTexture( WarnRec );
			}
			else if ( Warn == 3 )
			{
				surface.SetTexture( WarnAcc );
			}
			else if ( Warn == 4 )
			{
				surface.SetTexture( WarnExp );
			}
			else if ( Warn == 5 )
			{
				surface.SetTexture( WarnErr );
			}
			Matrix = new Matrix();
			Matrix.Translate( new Vec3( 373, 108, 0 ) );
			Matrix.Scale( new Vec3( scale, scale, scale ) );
			Matrix.Translate( new Vec3( 0, 0, 0 ) );
			cam.PushModelMatrix( Matrix );
			surface.SetDrawColor( Color( 255, 255, 255 ) );
			surface.DrawTexturedRectRotated( 0, 0, 512, 256, 0 );
			if ( Warn == 3 || Warn == 4 )
			{
				draw.SimpleText( GetServerString( "IDCName", "" ), "Marlett_29", 0, 20, Color( 0, 0, 0 ), TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
			}
			cam.PopModelMatrix();
		}
	}

	public override void Think( bool curr, double dT = 0 )
	{
		if ( SERVER ) return;
		if ( !curr ) return;
		var connected = GetServerBool( "Connected", false );
		var state = GetServerInt( "IDCState", 0 );
		if ( CurTime() - BoxesTimer > 0.15 && connected )
		{
			for ( var i = 1; i <= 36; i++ )
			{
				Boxes[i] = math.random() > 0.4;
			}
			BoxesTimer = CurTime();
		}
		if ( CurTime() - DigitsTimer > 0.1 )
		{
			if ( connected && GetServerBool( "Inbound", false ) )
			{
				var str = "";
				var n = math.random( 15, 37 );
				for ( var _ = 1; _ <= n; _++ )
				{
					str = str + Wire.Gates.G.Fmt( "%X", (double)math.random( 0, 15 ) );
				}
				Digits.Insert( 0, str );
			}
			else
			{
				Digits.Insert( 0, null ); // table.insert(self.Digits,1,false)
			}
			if ( Digits.Count >= 20 ) Digits.RemoveAt( 19 ); // table.remove(self.Digits,20)
			DigitsTimer = CurTime();
		}

		if ( State != state )
		{
			State = state;
			if ( State == 1 )
			{
				var code = GetServerString( "IDCCode", "" );
				for ( var i = 1; i <= 200; i++ )
				{
					// tonumber(code[math.ceil(i/200*14)]) or 0: a digit character is a number, anything else (or past the end) is nil
					var ch = CharAt( code, (int)Math.Ceiling( i / 200.0 * 14 ) );
					var symb = ( ch.Length == 1 && ch[0] >= '0' && ch[0] <= '9' ? ch[0] - '0' : 0 ) / 10.0;
					var maxval = ( 1 + 44 * symb ) * ( i % 2 == 0 ? -1 : 1 );
					Lines[i] = math.Rand( maxval / 4, maxval );
				}
			}
			LinesTimer = CurTime();
			if ( State == 2 )
			{
				EmitSound( "glebqip/idc_beep_start.wav", 65, 100, 0.3 );
				LinesTimer = CurTime() + 0.15;
			}
			if ( State == 3 )
			{
				EmitSound( "glebqip/idc_numb_start.wav", 65, 100, 0.3 );
				AnalyzingCode = new();
				foreach ( var c in gmstring.Explode( "", GetServerString( "IDCCode", "" ) ) ) AnalyzingCode.Add( (string)c! );
				AnalyzedCode = new();
				LinesTimer = CurTime() - 0.1;
			}
			if ( State == 6 )
			{
				AnalyzedCode = new();
				AnalyzingCode = new(); // self.AnalyzingCode = "": a string of length 0
			}
		}
		if ( State > 2 && CurTime() - LinesTimer > 0.1 )
		{
			var done = true;
			for ( var i = 1; i <= AnalyzingCode.Count; i++ )
			{
				if ( !AnalyzedCode.ContainsKey( i ) ) done = false;
			}
			if ( !done )
			{
				EmitSound( "glebqip/idc_number_beep.wav", 65, 100, 0.2 );
				for ( var j = 1; j <= 100; j++ )
				{
					var i = math.random( 1, AnalyzingCode.Count );
					if ( !AnalyzedCode.ContainsKey( i ) )
					{
						AnalyzedCode[i] = AnalyzingCode[i - 1];
						break;
					}
				}
				LinesTimer = CurTime();
			}
		}

		//Fancy warning timers
		if ( GetServerBool( "Inbound", false ) && ( State <= 2 || State == 4 ) )
		{
			var wstate = ( State == 1 || State == 2 ) ? 2 : State == 4 ? GetServerInt( "IDCCodeState", 0 ) + 3 : 1;
			if ( WarnPlayed is false || Warn != wstate )
			{
				if ( wstate == 1 ) { TestTimer = CurTime(); EmitSound( "glebqip/idc_incomming.wav", 65, 100, 0.6 ); }
				if ( wstate == 2 ) EmitSound( "glebqip/idc_incomming.wav", 65, 100, 0.6 );
				if ( wstate == 3 ) EmitSound( "glebqip/idc_accept.wav", 65, 100, 0.6 );
				if ( wstate > 3 ) EmitSound( "glebqip/idc_error.wav", 65, 100, 0.6 );

				Warn = wstate;
				WarnState = true;
				WarnPlayed = wstate == 2 ? 1.5 : wstate == 1 ? 11.0 : -1.0;
				WarnTimer = CurTime();
			}
		}
		else if ( WarnState || WarnPlayed is not false )
		{
			if ( WarnState != false )
			{
				WarnTimer = CurTime();
				WarnState = false;
			}
			WarnPlayed = false;
			TestTimer = null;
		}
		if ( !GetServerBool( "Inbound", false ) && State > 0 ) State = 0;
		if ( WarnState && !( WarnPlayed is double wp0 && wp0 == -1 ) && CurTime() - WarnTimer > (double)WarnPlayed )
		{
			WarnState = false;
			WarnTimer = CurTime();
		}
	}
	// end
}
