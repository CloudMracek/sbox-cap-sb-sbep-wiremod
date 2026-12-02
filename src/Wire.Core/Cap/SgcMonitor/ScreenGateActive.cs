#pragma warning disable CS0162 // the CLIENT / SERVER of the shim keep the "if SERVER then ... else ... end" blocks of the Lua; the world decides which half runs
using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.SgcMonitor;

using Matrix = Wire.Gmod.Matrix;

/// <summary>lua/entities/sgc_monitor/screens/gate_active.lua: the "Gate active" screen (ID 7), the server and the client half in one class.</summary>
public sealed class ScreenGateActive : SgcMonitorScreen
{
	public ScreenGateActive() { Name = "Gate active"; ID = 7; }

	/// <summary>A Lua table of the server entity (server.SelfDestructCodes, server.SelfDestructClients): GAP, the sgc_server of the repo is the simplified CapSgcServer; a missing table is created empty.</summary>
	static IDictionary Tab( Entity server, string key )
	{
		if ( server[key] is not IDictionary d ) { d = new Dictionary<object, object?>(); server[key] = d; }
		return d;
	}

	/// <summary>ent:GetNW2String(name, 0) == code: the default 0 of the Lua is a number, which is never equal to a string.</summary>
	static bool NW2StringIs( Entity ent, string name, string code ) => ent.NW2Vars.ContainsKey( name ) && ent.GetNW2String( name, "" ) == code;

	/// <summary>string.PatternSafe(string.char(key)):gsub("[^0-9]",""): the digit or "".</summary>
	static string DigitOf( int key ) => key >= '0' && key <= '9' ? ( (char)key ).ToString() : "";

	// if SERVER then
	public int SelfDestructState;
	public string SelfDestructCode = "";
	public string SelfDestructName = "";

	public int SelfDestructResetState;
	public string SelfDestructResetCode = "";
	public string SelfDestructResetName = "";

	public double? SelfDestructDetect, SDOffTimer, ResetTimer;

	public override void Initialize( bool reinit = false )
	{
		if ( SERVER )
		{
			SelfDestructState = 0;
			SelfDestructCode = "";
			SelfDestructName = "";

			SelfDestructResetState = 0;
			SelfDestructResetCode = "";
			SelfDestructResetName = "";
			return;
		}
		// else
		if ( !reinit )
		{
			Digits1 = new();
			Digits1Timer = CurTime() - 10;
			Digits2 = new();
			Digits2Timer = CurTime() - 10;

			Digits3 = "";
			Digits3Timer = CurTime() - 10;

			Lines = new double?[42];
			LinesTimer = CurTime() - 10;
		}
		Open = GetServerBool( "Open", false );
		OpenCTimer = CurTime() - 10;

		Matrix = new Matrix();
	}

	public override void Think( bool curr, double dT = 0 )
	{
		if ( SERVER )
		{
			var server = Entity.Server!;
			if ( SelfDestructDetect != null && CurTime() - SelfDestructDetect.Value > 0.8 )
			{
				if ( SelfDestructState == 2 )
				{
					var good = false;
					if ( !SgcServerLink.Bool( server, "SelfDestruct" ) )
					{
						//Check for good code
						foreach ( DictionaryEntry kv in Tab( server, "SelfDestructCodes" ) )
						{
							if ( tostring( kv.Key ) == SelfDestructCode )
							{
								SelfDestructName = tostring( kv.Value );
								good = true;
								break;
							}
						}
					}
					if ( good && Tab( server, "SelfDestructCodes" ).Count > 1 )
					{
						//Check, that this code is not already entered
						foreach ( var ent in new List<object>( Tab( server, "SelfDestructClients" ).Keys.Cast<object>() ) )
						{
							if ( ent is Entity e && NW2StringIs( e, "SDCode", SelfDestructCode ) )
							{
								good = false;
								break;
							}
						}
					}
					if ( good )
					{
						Tab( server, "SelfDestructClients" )[Entity] = true;
						SelfDestructState = -1;
					}
					else
					{
						SelfDestructState = -2;
						SDOffTimer = CurTime();
					}
				}
				SelfDestructDetect = null;
			}
			if ( SgcServerLink.Bool( server, "SelfDestruct" ) && SelfDestructState != 0 )
			{
				if ( Entity.Screen == 3 )
				{
					Entity.Screen = 7;
				}
				SelfDestructState = 0;
			}
			if ( !SgcServerLink.Bool( server, "SelfDestruct" ) && SelfDestructResetState == 1 )
			{
				if ( Entity.Screen == 7 )
				{
					ResetTimer = CurTime();
					SelfDestructResetState = 3;
					EmitSound( "glebqip/self_destruct_off.wav", 65, 100, 1 );
				}
				else
				{
					SelfDestructResetState = 0;
					SelfDestructResetCode = "";
				}
			}
			if ( ResetTimer != null && CurTime() - ResetTimer.Value > 10 )
			{
				ResetTimer = null;
				SelfDestructResetState = 0;
				SelfDestructResetCode = "";
			}
			if ( SDOffTimer != null && CurTime() - SDOffTimer.Value > 3 )
			{
				SelfDestructState = 0;
				SelfDestructCode = "";
				SDOffTimer = null;
			}
			SetMonitorInt( "SDState", SelfDestructState );
			SetMonitorInt( "SDRState", SelfDestructResetState );
			SetMonitorString( "SDCode", SelfDestructCode );
			SetMonitorString( "SDRCode", SelfDestructResetCode );
			SetMonitorString( "SDName", SelfDestructName );
			SetMonitorString( "SDRName", SelfDestructResetName );
			return;
		}
		// else
		if ( !curr )
		{
			if ( !GetServerBool( "SelfDestruct", false ) && StartAnim != null )
			{
				StartAnim = null;
			}
			return;
		}
		var connected = GetServerBool( "Connected", false );
		var active = connected && GetServerBool( "Active", false );
		var open = active && GetServerBool( "Open", false );
		//self.Digits2 = {}
		if ( CurTime() - Digits1Timer > 0.25 )
		{
			var str = "";
			if ( connected )
			{
				for ( var _ = 1; _ <= 7; _++ )
				{
					str = str + tostring( math.random( 0, 9 ) );
				}
				Digits1.Insert( 0, str );
			}
			else
			{
				Digits1.Insert( 0, null ); // table.insert(self.Digits1,1,false)
			}
			if ( Digits1.Count >= 10 ) Digits1.RemoveAt( 9 ); // table.remove(self.Digits1,10)
			Digits1Timer = CurTime();
		}
		if ( CurTime() - Digits2Timer > 0.25 )
		{
			var str = "";
			if ( connected )
			{
				for ( var _ = 1; _ <= 7; _++ )
				{
					str = str + tostring( math.random( 0, 9 ) );
				}
				Digits2.Insert( 0, str );
			}
			else
			{
				// table.insert(self.Digits2,1,nil): shifts the entries up and leaves a hole; #self.Digits2 is the last entry that is not nil
				if ( Digits2.Count > 0 ) Digits2.Insert( 0, null );
			}
			if ( Digits2.Count >= 10 ) Digits2.RemoveAt( 9 ); // table.remove(self.Digits2,10)
			while ( Digits2.Count > 0 && Digits2[Digits2.Count - 1] == null ) Digits2.RemoveAt( Digits2.Count - 1 );
			Digits2Timer = CurTime();
		}
		if ( connected )
		{
			if ( CurTime() - Digits3Timer > 0.1 )
			{
				Digits3 = tostring( math.random( 0, 9 ) ) + Digits3.Substring( 0, Math.Min( 21, Digits3.Length ) );
				Digits3Timer = CurTime();
			}
			if ( CurTime() - LinesTimer > 1 )
			{
				var maxval = math.Rand( 3, 13 );
				for ( var i = 1; i <= 40; i++ )
				{
					if ( math.random() > 0.7 )
					{
						maxval = math.Rand( 0, 13 );
					}
					if ( i % 2 > 0 )
					{
						Lines[i] = math.Rand( -maxval / 3, maxval );
					}
					else
					{
						Lines[i] = math.Rand( maxval / 3, -maxval );
					}
				}
				LinesTimer = CurTime();
			}
		}
		else
		{
			if ( CurTime() - Digits3Timer > 0.1 )
			{
				Digits3 = " " + Digits3.Substring( 0, Math.Min( 21, Digits3.Length ) );
				Digits3Timer = CurTime();
			}
			if ( CurTime() - LinesTimer > 1 )
			{
				var maxval = math.Rand( 3, 13 );
				for ( var i = 1; i <= 40; i++ )
				{
					Lines[i] = null;
				}
				LinesTimer = CurTime();
			}
		}
		if ( GetServerBool( "SelfDestruct", false ) && StartAnim == null )
		{
			StartAnim = CurTime();
		}
		if ( curr && StartAnim == null )
		{
			StartAnim = CurTime() - 3;
		}
	}

	public override bool Trigger( bool curr, int key, bool value )
	{
		if ( !SERVER ) return false;
		if ( Entity.Screen != 3 && Entity.Screen != 7 )
		{
			SelfDestructState = 0;
			SelfDestructCode = "";
			return false;
		}
		if ( IsValid( Entity.Keyboard ) && key == SgcServerLink.GetRemappedKey( Entity.Keyboard!, Entity.KeyD ) && SelfDestructState != -1 && value && SDOffTimer == null )
		{
			SelfDestructState = SelfDestructState == 0 ? 1 : 0;
			SelfDestructCode = "";
			return true;
		}
		if ( SelfDestructState == 1 )
		{
			if ( key == 127 && value )
			{
				SelfDestructCode = SelfDestructCode.Length > 0 ? SelfDestructCode.Substring( 0, SelfDestructCode.Length - 1 ) : SelfDestructCode;
			}
			var @char = DigitOf( key );
			if ( value && SelfDestructCode.Length < 8 )
			{
				SelfDestructCode = SelfDestructCode + @char;
			}
			if ( key == StarGate.KeysConst[KEY_ENTER] && value && SelfDestructCode.Length >= 1 )
			{
				SelfDestructState = 2;
				SelfDestructDetect = CurTime();
				//self.SelfDestructEnterCode = false
			}
			return true;
		}
		else if ( SelfDestructState == 2 )
		{
			if ( key == StarGate.KeysConst[KEY_ENTER] && value )
			{
				SelfDestructCode = "";
				SelfDestructState = 0;
			}
			return true;
		}
		else if ( SelfDestructState == -1 )
		{
			if ( key == StarGate.KeysConst[KEY_ENTER] && value )
			{
				SelfDestructCode = "";
				SelfDestructState = 0;
			}
			return true;
		}
		if ( SgcServerLink.Bool( Entity.Server!, "SelfDestruct" ) )
		{
			if ( key == StarGate.KeysConst[KEY_BACKSPACE] && value )
			{
				SelfDestructResetCode = SelfDestructResetCode.Length > 0 ? SelfDestructResetCode.Substring( 0, SelfDestructResetCode.Length - 1 ) : SelfDestructResetCode;
			}
			var @char = DigitOf( key );
			if ( value && SelfDestructResetCode.Length < 8 )
			{
				SelfDestructResetCode = SelfDestructResetCode + @char;
			}
			if ( key == StarGate.KeysConst[KEY_ENTER] && value && SelfDestructResetCode.Length >= 1 )
			{
				var server = Entity.Server!;
				var good = false;
				//Check for good code
				foreach ( DictionaryEntry kv in Tab( server, "SelfDestructResetCodes" ) )
				{
					if ( tostring( kv.Key ) == SelfDestructResetCode )
					{
						SelfDestructResetName = tostring( kv.Value );
						good = true;
						break;
					}
				}
				if ( good && Tab( server, "SelfDestructResetCodes" ).Count > 1 )
				{
					//Check, that this code is not already entered
					foreach ( var ent in new List<object>( Tab( server, "SelfDestructClients" ).Keys.Cast<object>() ) )
					{
						if ( ent is Entity e && NW2StringIs( e, "SDRCode", SelfDestructResetCode ) )
						{
							good = false;
							break;
						}
					}
				}
				if ( good )
				{
					SelfDestructResetState = 1;
					Tab( server, "SelfDestructClients" )[Entity] = true;
				}
				else
				{
					SelfDestructResetState = 0;
					SelfDestructResetCode = "";
				}
			}
		}
		return false;
	}
	// else

	public override void Bind()
	{
		if ( SERVER ) return;
		BindServerVar( "Open", "AnimA", ( ent, name, old, @new ) =>
		{
			OpenCTimer = CurTime();
			Open = @new is true;
		} );
	}

	/// <summary>self.Digits1: a string, or false (null).</summary>
	public List<string?> Digits1 = new();
	public double Digits1Timer;
	/// <summary>self.Digits2: strings, or holes (null); the length is that of the last entry that is not nil.</summary>
	public List<string?> Digits2 = new();
	public double Digits2Timer;
	public string Digits3 = "";
	public double Digits3Timer;
	/// <summary>self.Lines: 1..40, nil entries are null; index 0 is never set.</summary>
	public double?[] Lines = new double?[42];
	public double LinesTimer;
	public bool Open;
	public double OpenCTimer;
	public double? StartAnim;
	public Matrix Matrix = new();

	/// <summary>#self.Lines</summary>
	int LinesLength() { var n = 0; while ( n + 1 < Lines.Length && Lines[n + 1] != null ) n++; return n; }

	static string CharAt( string s, int i ) => i >= 1 && i <= s.Length ? s[i - 1].ToString() : "nil";

	static readonly int MainFrame = surface.GetTextureID( "glebqip/active_screen_1/mainframe" );
	static readonly int EnterCode = surface.GetTextureID( "glebqip/active_screen_1/sd_entercode" );

	static readonly int IDCLeft = surface.GetTextureID( "glebqip/data_screen_1/main_left" );
	static readonly int IDCRight = surface.GetTextureID( "glebqip/data_screen_1/main_right" );
	static readonly int GateFrame = surface.GetTextureID( "glebqip/data_screen_1/gate_frame" );

	static readonly int Gate = surface.GetTextureID( "glebqip/data_screen_1/gate_back" );
	static readonly int Ring = surface.GetTextureID( "glebqip/dial_screen_1/ring" );
	static readonly int RingArcs = surface.GetTextureID( "glebqip/dial_screen_1/ringarcs" );
	static readonly int Chevron = surface.GetTextureID( "glebqip/dial_screen_1/chevron" );
	static readonly int Chevron7 = surface.GetTextureID( "glebqip/dial_screen_1/chevron7" );
	static readonly int ChevronBox = surface.GetTextureID( "glebqip/dial_screen_1/chevronbox" );

	static readonly int OpenRed = surface.GetTextureID( "glebqip/data_screen_1/openred" );

	static readonly int BWCircle = surface.GetTextureID( "glebqip/active_screen_1/circle" );

	static readonly WireColor Red = Color( 239, 0, 0 );

	public override void Draw( WireColor MainColor, WireColor SecondColor, WireColor ChevBoxesColor )
	{
		var connected = GetServerBool( "Connected", false );
		var open = connected && ( GetServerBool( "Open", false ) || GetServerBool( "SelfDestruct", false ) );
		var anim = StartAnim != null ? CurTime() - StartAnim.Value : 1.5;
		var fanim1 = Math.Clamp( anim * 4, 0, 1 );
		var fanim2 = Math.Clamp( ( anim - 0.25 ) * 4, 0, 1 );

		surface.SetDrawColor( MainColor );
		surface.SetTexture( MainFrame );
		surface.DrawTexturedRectRotated( 256, 192, 512, 512, 0 );
		draw.SimpleText( "SYSTEMS", "Marlett_12", 459, 219, Color( 255, 255, 255 ), TEXT_ALIGN_CENTER, TEXT_ALIGN_BOTTOM );
		surface.SetDrawColor( Color( 255, 255, 255 ) );
		surface.SetTexture( BWCircle );
		for ( var i = 0; i <= 3; i++ )
		{
			surface.DrawTexturedRectRotated( 437 + i * 15, 153, 13, 13, Mod( CurTime(), 2 ) * 360 );
		}
		render.SetScissorRect( 18, 56, 18 + 32, 120, true );
		var py = Mod( CurTime() - Digits1Timer, 0.25 ) * 4 - 1;
		if ( Digits1.Count > 0 )
		{
			for ( var i = 0; i <= Digits1.Count - 1; i++ )
			{
				if ( Digits1[i] != null )
				{
					//SCR.drawText(92,97+(i+py)*9,Digits[i+1],0,1,SecondColor,font("Marlett",10))
					draw.SimpleText( Digits1[i]!, "Marlett_10", 20, 54 + ( i + py ) * 9 + 2, SecondColor, TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
				}
			}
		}
		render.SetScissorRect( 463, 56, 463 + 32, 120, true );
		py = Mod( CurTime() - Digits2Timer, 0.25 ) * 4 - 1;
		if ( Digits2.Count > 0 )
		{
			for ( var i = 0; i <= Digits2.Count - 1; i++ )
			{
				if ( Digits2[i] != null )
				{
					//SCR.drawText(92,97+(i+py)*9,Digits[i+1],0,1,SecondColor,font("Marlett",10))
					draw.SimpleText( Digits2[i]!, "Marlett_10", 465, 54 + ( i + py ) * 9 + 2, SecondColor, TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
				}
			}
		}
		render.SetScissorRect( 185, 327, 327, 341, true );
		py = Mod( CurTime() - Digits3Timer, 0.1 ) * 10 - 2;
		for ( var i = 1; i <= Digits3.Length; i++ )
		{
			draw.SimpleText( CharAt( Digits3, i ), "Marlett_15", 330 - i * 7 - py * 7 - 2, 333, SecondColor, TEXT_ALIGN_RIGHT, TEXT_ALIGN_CENTER );
		}
		render.SetScissorRect( 23, 153, 23 + 56 * ( CurTime() - LinesTimer ), 308, true );
		surface.SetDrawColor( Color( 0, 133, 44 ) );
		//surface.SetDrawColor(Red)
		if ( connected )
		{
			var n = LinesLength();
			for ( var i = 0; i <= n; i++ )
			{
				var x1 = 56.0 / n * i;
				var x2 = 56.0 / n * ( i + 1 );
				var y1 = Lines[i] ?? 0;
				var y2 = Lines[i + 1] ?? 0;
				surface.DrawLine( 23 + x1, 167 + y1, 23 + x2, 167 + y2 );
			}
		}
		render.SetScissorRect( 0, 0, 0, 0, false );
		if ( connected )
		{
			for ( var i = 0; i <= 3; i++ )
			{
				surface.DrawRect( 430 + i * 15, 205, 13, -44 * Mod( CurTime(), 1 ) );
			}
		}


		surface.SetDrawColor( Color( 0, 133, 44 ) );
		surface.DrawLine( 23, 167, 23 + 56 * Math.Clamp( ( CurTime() - LinesTimer ) * 4, 0, 1 ), 167 );
		var code = GetMonitorString( "SDRCode", "" );
		if ( code.Length > 0 )
		{
			surface.SetDrawColor( Color( 0, 0, 0 ) );
			surface.DrawRect( 166, 325, 180, 16 );
			surface.SetDrawColor( MainColor );
			surface.SetTexture( EnterCode );
			surface.DrawTexturedRectRotated( 256, 321, 256, 64, 0 );
			draw.SimpleText( "ENTER CODE", "Marlett_29", 256, 345, Color( 100, 35, 15 ), TEXT_ALIGN_CENTER, TEXT_ALIGN_TOP );
		}
		else if ( GetServerBool( "SelfDestruct", false ) )
		{
			draw.SimpleText( "AUTODESTRUCT IN PROGRESS", "Marlett_21", 256, 290, Color( 215, 75, 35 ), TEXT_ALIGN_CENTER, TEXT_ALIGN_TOP );
		}
		else if ( open )
		{
			draw.SimpleText( "DEVICE ACTIVE", "Marlett_35", 256, 290, Color( 255, 255, 255 ), TEXT_ALIGN_CENTER, TEXT_ALIGN_TOP );
		}
		else if ( !connected )
		{
			draw.SimpleText( "OFFLINE", "Marlett_35", 256, 290, Red, TEXT_ALIGN_CENTER, TEXT_ALIGN_TOP );
		}
		for ( var i = 1; i <= code.Length; i++ )
		{
			draw.SimpleText( CharAt( code, i ), "Marlett_35", 126 + i * 29, 329, Color( 200, 200, 182 ), TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
		}
		if ( GetMonitorInt( "SDRState", 0 ) > 0 )
		{
			surface.SetDrawColor( Color( 20, 200, 20, 150 ) );
			surface.DrawRect( 139, 310, 29.2 * code.Length, 36 );
			var name = GetMonitorString( "SDRName", "" );
			for ( var i = 1; i <= name.Length; i++ ) draw.SimpleText( CharAt( name, i ), "Marlett_12", 132 + i * 11, 301, Color( 200, 200, 182 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
		}

		surface.SetDrawColor( Color( 54, 66, 11 ) );
		var banim = 8 - Math.Floor( Mod( CurTime(), 2 ) * 10 );
		if ( 0 <= banim && banim <= 8 )
		{
			surface.DrawRect( 95, 61 + banim * 26.2, 16, 8 );
			surface.DrawRect( 401, 61 + banim * 26.2, 16, 8 );
		}
		render.SetScissorRect( 0, 0, 0, 0, false );
		banim = 1 - Math.Clamp( ( anim - 1 ) * 2, 0, 1 ); ///CurTime()%1.3/1.3
		surface.SetDrawColor( Color( 0, 0, 0 ) );
		surface.DrawRect( 0, 0, 512, 384 * banim );

		surface.SetDrawColor( MainColor );
		surface.SetTexture( IDCLeft );
		surface.DrawTexturedRectRotated( 127 - fanim1 * 256, 192, 256, 512, 0 );
		surface.SetTexture( IDCRight );
		surface.DrawTexturedRectRotated( 380, 303 + 256 * fanim2, 256, 256, 0 );
		surface.SetTexture( GateFrame );
		surface.DrawTexturedRectRotated( 380 + fanim1 * 262, 105, 256, 256, 0 );

		var manim = 1 - Math.Clamp( ( anim - 0.5 ) * 2, 0, 1 ); ///CurTime()%1.3/1.3
		var scale = 1 + ( 1 - manim ) * 0.25;
		Matrix = new Matrix();
		Matrix.Translate( new Vec3( Lerp( manim, 256, 381 ), Lerp( manim, 164, 105 ), 0 ) );
		Matrix.Scale( new Vec3( scale, scale, scale ) );
		Matrix.Translate( new Vec3( 0, 0, 0 ) );
		cam.PushModelMatrix( Matrix );
		surface.SetTexture( Gate );
		surface.DrawTexturedRectRotated( 0, 0, 256, 256, 0 );
		surface.SetDrawColor( SecondColor );
		surface.SetTexture( RingArcs );
		surface.DrawTexturedRectRotated( 0, 0, 196, 196, 0 );
		surface.SetTexture( Ring );
		surface.DrawTexturedRectRotated( 0, 0, 197, 197, GetServerInt( "RingAngle", 0 ) - 4.615 );
		surface.SetTexture( OpenRed );
		if ( open )
		{
			for ( var i = 0; i <= ( CurTime() - OpenCTimer > 2 ? 2 : 0 ); i++ )
			{
				var anim2 = Mod( CurTime() + i * 2 - OpenCTimer, 4 );
				if ( anim2 < 3 )
				{
					surface.SetDrawColor( Red );
					surface.DrawTexturedRectRotated( 0, 0, 256 * anim2 / 3, 256 * anim2 / 3, 0 );
				}
				else if ( anim2 < 4 )
				{
					surface.SetDrawColor( Color( 220, 0, 0, ( 4 - anim2 ) * 255 ) );
					surface.DrawTexturedRectRotated( 0, 0, 256, 256, 0 );
				}
			}

			surface.SetDrawColor( Red );
			SgcDraw.DrawTLine( 0, -74, 0, 74, 2 );
			SgcDraw.DrawTLine( -75, 0, 75, 0, 2 );
		}
		else
		{
			surface.SetDrawColor( MainColor );
			SgcDraw.DrawTLine( 0, -22, 0, 22, 2 );
			SgcDraw.DrawTLine( -22, 0, 22, 0, 2 );
		}

		surface.SetDrawColor( SecondColor );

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
				surface.DrawTexturedRectRotated( 0 + X, 0 + Y, 25, 25, ang + 180 );
			}
			else
			{
				surface.SetTexture( Chevron7 );
				surface.DrawTexturedRectRotated( 0 + X, 0 + Y, 25, 25, 0 );
			}
			surface.SetDrawColor( active ? Red : ChevBoxesColor );
			surface.SetTexture( ChevronBox );
			surface.DrawTexturedRectRotated( 0 + X2, 0 + Y2, 12, 12, ang + 180 );
		}
		if ( GetServerBool( "SelfDestruct", false ) && anim > 2 )
		{
			var time = Math.Abs( GetServerInt( "SDTimer" ) );
			var str1 = Wire.Gates.G.Fmt( "%02d", Math.Floor( time / 60.0 ) );
			var str2 = Wire.Gates.G.Fmt( ".%02d", Math.Floor( Mod( time, 60 ) ) );
			draw.SimpleText( str1, "Marlett_45", 0 - 2, 0, Color( 255, 255, 255 ), TEXT_ALIGN_RIGHT, TEXT_ALIGN_CENTER );
			draw.SimpleText( str2, "Marlett_45", -5, 0, Color( 255, 255, 255 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
		}
		cam.PopModelMatrix();

		if ( GetMonitorInt( "SDRState", 0 ) > 1 )
		{
			surface.SetDrawColor( 255, 255, 255, 255 );
			surface.DrawRect( 88, 136, 336, 120 );
			surface.SetDrawColor( 220, 84, 45, 255 );
			surface.DrawRect( 93, 141, 326, 110 );
			draw.SimpleText( "DESTRUCT", "Marlett_50", 256, 165, Color( 0, 0, 0 ), TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
			draw.SimpleText( "ABORTED", "Marlett_50", 256, 208, Color( 0, 0, 0 ), TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
		}
	}
	// end
}
