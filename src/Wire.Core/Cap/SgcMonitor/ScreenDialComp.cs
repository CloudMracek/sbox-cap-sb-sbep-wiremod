#pragma warning disable CS0162 // the CLIENT / SERVER of the shim keep the "if SERVER then ... else ... end" blocks of the Lua; the world decides which half runs
using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.SgcMonitor;

using Matrix = Wire.Gmod.Matrix;

/// <summary>lua/entities/sgc_monitor/screens/dial_comp.lua: the "Dialing computer" screen (ID 1), the server and the client half in one class.</summary>
public sealed class ScreenDialComp : SgcMonitorScreen
{
	public ScreenDialComp() { Name = "Dialing computer"; ID = 1; }

	static Entity Srv( ScreenDialComp s ) => s.Entity.Server!;
	static double N( Entity e, string k ) => SgcServerLink.Num( e, k );

	// if SERVER then
	public string EnteredAddress = "";

	public override void Initialize( bool reinital = false )
	{
		if ( SERVER )
		{
			EnteredAddress = "";
			return;
		}
		// else
		// Blinking boxes
		Boxes1 = new bool[25];
		Boxes2 = new bool[37];
		Boxes1Timer = CurTime() - 10;
		Boxes2Timer = CurTime() - 10;

		//Gradient anim boxes
		GradientsTimers = new double[10];
		GradientSpeeds = new double[10];

		//Random digits
		Digits = new();
		DigitsTimer = CurTime() - 10;
		var connected = GetServerBool( "Connected", false );
		var active = GetServerBool( "Active", false );
		if ( connected && active )
		{
			for ( var i = 1; i <= 13; i++ )
			{
				var str = "";
				var typ = math.random() > 0.3;
				var lo = math.random( 2, 4 );
				var hi = math.random( 6, 11 );
				for ( var _ = lo; _ <= hi; _++ )
				{
					if ( typ )
					{
						str = str + tostring( math.random( 0, 9 ) );
					}
					else
					{
						str = str + tostring( math.random( 0, 1 ) );
					}
				}
				Digits.Insert( 0, str );
			}
		}
		//Chevron open animation
		OpenCTimer = CurTime() - 10;
		Open = GetServerBool( "Open", false );
		//Dial symbol animation
		SymbolAnim = null;
		SymbolAnim2 = null;
		//End timer
		EndTimer = null; EndTimerFalse = false;
		for ( var i = 1; i <= 9; i++ )
		{
			GradientSpeeds[i] = math.Rand( 0.4, 0.8 );
			GradientsTimers[i] = CurTime() - GradientSpeeds[i] / math.random();
		}

		OldDialingAddress = GetServerString( "DialingAddress", "" );

		Matrix = new Matrix();
		Dialed = false;
		Locked = false;
		LastDialSymb = "";
		ErrorTimer = null;

		Timer8 = null;
	}

	public override void Think( bool curr, double dT = 0 )
	{
		if ( SERVER )
		{
			SetMonitorString( "EnteredAddress", EnteredAddress );
			if ( EnteredAddress.Length > 0 && GetServerBool( "Active", false ) )
			{
				EnteredAddress = "";
			}
			return;
		}
		// else
		var connected = GetServerBool( "Connected", false );
		var active = GetServerBool( "Active", false );
		var open = GetServerBool( "Open", false );
		var inbound = GetServerBool( "Inbound", false );
		var chevron = GetServerInt( "Chevron", 0 );
		var locked = GetServerBool( "ChevronLocked", false );
		if ( !curr ) return;
		Movie = GetServerBool( "IsMovie", false );
		if ( CurTime() - Boxes1Timer > 0.5 && connected )
		{
			for ( var i = 1; i <= 24; i++ )
			{
				Boxes1[i] = math.random() > 0.6;
			}
			if ( Movie )
			{
				Boxes1Timer = CurTime() - 0.25;
			}
			else
			{
				Boxes1Timer = CurTime();
			}
		}
		if ( CurTime() - Boxes2Timer > 0.15 && connected )
		{
			for ( var i = 1; i <= 36; i++ )
			{
				Boxes2[i] = math.random() > 0.4;
			}
			Boxes2Timer = CurTime();
		}

		if ( CurTime() - DigitsTimer > 0.15 )
		{
			if ( connected && active && math.random() > 0.15 )
			{
				var str = "";
				if ( math.random() > 0.8 )
				{
					DigitsType = math.random() > 0.5;
				}
				if ( !Movie || DigitsType == true )
				{
					var lo = math.random( 2, 4 );
					var hi = math.random( 6, 11 );
					for ( var _ = lo; _ <= hi; _++ )
					{
						if ( DigitsType == true )
						{
							str = str + tostring( math.random( 0, 9 ) );
						}
						else
						{
							str = str + tostring( math.random( 0, 1 ) );
						}
					}
				}
				else
				{
					var @char = tostring( math.random( 0, 1 ) );
					for ( var _ = 1; _ <= 11; _++ ) str = str + @char;
				}
				Digits.Insert( 0, str );
			}
			else
			{
				Digits.Insert( 0, null ); // table.insert(self.Digits,1,false)
			}
			if ( Digits.Count >= 14 ) Digits.RemoveAt( 13 ); // table.remove(self.Digits,14)
			if ( Movie )
			{
				DigitsTimer = CurTime() - 0.05;
			}
			else
			{
				DigitsTimer = CurTime();
			}
		}

		for ( var i = 1; i <= 9; i++ )
		{
			if ( CurTime() - GradientsTimers[i] > GradientSpeeds[i] && active && ( inbound || open || GetServerBool( "RingRotation", false ) ) )
			{
				GradientSpeeds[i] = math.Rand( 0.4, 0.7 );
				GradientsTimers[i] = CurTime();
			}
		}

		var dialadd = GetServerString( "DialingAddress", "" );
		if ( SymbolAnim2 != null && ( CurTime() - SymbolAnim2.Value ) > 0.6 ) dialadd = dialadd + GetServerString( "DialingAddressDelta", "" );
		var dialsymb = GetServerString( "DialingSymbol", "" );
		var dialdsymb = GetServerString( "DialedSymbol", "" );
		var ringsymb = GetServerString( "RingSymbol", "" );
		var ringrot = GetServerBool( "RingRotation", false );
		Error = GetServerInt( "DCError", 0 );
		ErrorSymbol = GetServerString( "DCErrorSymbol", "" );
		if ( Error != 0 && ErrorTimer == null ) // we fail dial
		{
			ErrorTimer = CurTime();
			ErrorStart = ErrorTimer;
			if ( Error < 0 )
			{
				ErrorTimer = CurTime() + 0.6;
				//self:EmitSound("glebqip/dial_chevron_encode.wav",65,100,0.8)
			}
			else if ( Error >= 3 )
			{
				ErrorTimer = CurTime() + 2;
				EmitSound( "glebqip/error_start.wav", 65, 100, 0.6 );
			}
			else
			{
				Error1Played = true;
			}
		}
		else if ( Error == 0 && ErrorTimer != null )
		{
			ErrorTimer = null;
			ErrorStart = null;
		}
		if ( Error != 0 && ErrorTimer != null && CurTime() - ErrorTimer.Value > 0 && !Error2Played )
		{
			EmitSound( "glebqip/error_end.wav", 65, 100, 0.6 );
			Error2Played = true;
		}
		if ( Error != 0 && ErrorTimer != null && CurTime() - ErrorTimer.Value > -0.6 && !Error1Played )
		{
			EmitSound( "glebqip/dial_chevron_encode2.wav", 65, 100, 1 );
			Error1Played = true;
		}
		if ( ( Error1Played || Error2Played ) && Error == 0 )
		{
			Error1Played = false;
			Error2Played = false;
		}

		if ( GetServerBool( "ChevronFirst", false ) && SymbolAnim == null )
		{
			SymbolAnim = CurTime();
			if ( Movie )
			{
				EmitSound( "glebqip/f_chevron_encode.wav", 65, 100, 0.6 );
			}
			else
			{
				EmitSound( "glebqip/dial_chevron_encode2.wav", 65, 100, 1 );
			}
			//self:EmitSound("alexalx/glebqip/dp_locking.wav",65,100,0.8)
		}
		else if ( !GetServerBool( "ChevronFirst", false ) && SymbolAnim != null )
		{
			SymbolAnim = null;
		}
		if ( GetServerBool( "ChevronSecond", false ) && SymbolAnim2 == null )
		{
			SymbolAnim2 = CurTime();
			if ( !Movie )
			{
				EmitSound( "glebqip/dial_chevron_encode2.wav", 65, 100, 1 );
			}
		}
		else if ( !GetServerBool( "ChevronSecond", false ) && SymbolAnim2 != null )
		{
			SymbolAnim2 = null;
		}

		if ( OldDialingAddress != dialadd )
		{
			if ( OldDialingAddress.Length < dialadd.Length && chevron != 0 && !inbound )
			{
				if ( Movie )
				{
					EmitSound( "glebqip/f_chevron_lock.wav", 65, 100, 0.6 );
					Digits = new();
					DigitsTimer = CurTime();
				}
				else
				{
					EmitSound( "glebqip/dial_chevron_beep2.wav", 65, 100, 0.8 );
				}
			}
			OldDialingAddress = dialadd;
		}
		if ( Movie )
		{
			bool? endT = EndTimer != null ? Mod( CurTime() - EndTimer.Value, 0.6 ) > 0.3 : EndTimerFalse ? false : null;
			if ( OldLocked != endT )
			{
				if ( endT == true ) EmitSound( "glebqip/f_complete.wav", 65, 100, 0.6 );
				OldLocked = endT;
			}
		}
		else
		{
			bool? endT = EndTimer != null ? Mod( CurTime() - EndTimer.Value, 0.4 ) > 0.2 : EndTimerFalse ? false : null;
			if ( OldLocked != endT )
			{
				if ( endT == true ) EmitSound( "alexalx/glebqip/dp_lock.wav", 65, 100, 0.8 );
				OldLocked = endT;
			}
		}
		var LastSecond = active && !open && !inbound && locked && ( SymbolAnim2 == null || ( CurTime() - SymbolAnim2.Value ) > 0.6 );
		if ( LastSecond )
		{
			if ( EndTimer == null && !EndTimerFalse )
			{
				if ( Movie )
				{
					EndTimer = CurTime();
				}
				else
				{
					EndTimer = CurTime() - 0.2;
				}
			}
		}
		if ( ( EndTimer != null || EndTimerFalse ) && ( open || !active || inbound ) )
		{
			EndTimer = null; EndTimerFalse = false;
		}
		else if ( EndTimer != null && CurTime() - EndTimer.Value > 1.2 )
		{
			EndTimer = null; EndTimerFalse = true; // self.EndTimer = false
		}
		//SG1 The fifth race series 8 chevron anim
		if ( !GetServerBool( "Local", false ) && !inbound && ( ( dialadd.Length == 7 && !GetServerBool( "LastChev", false ) ) || dialadd.Length > 7 ) && Timer8 == null )
		{
			Timer8 = CurTime();
		}
		if ( ( GetServerBool( "Local", false ) || dialadd.Length < 7 || inbound ) && Timer8 != null )
		{
			Timer8 = null; // self.Timer8 = false
		}
	}

	public override bool Trigger( bool curr, int key, bool value )
	{
		if ( !SERVER ) return false;
		if ( !curr || GetMonitorInt( "SDState", 0 ) != 0 ) return false;
		if ( GetMonitorBool( "ServerConnected", false ) )
		{
			// \, iris toggle
			if ( key == 92 && value ) SgcServerLink.Call( Srv( this ), "ToggleIris" );
			// Backspace, close gate
			if ( key == 127 && GetServerBool( "Connected", false ) && GetServerBool( "Active", false ) && value ) SgcServerLink.Call( SgcServerLink.Ent( Srv( this ), "LockedGate" )!, "AbortDialling" );
		}
		//Reset error by pressing any key
		if ( N( Srv( this ), "DCError" ) != 0 && CurTime() - N( Srv( this ), "DCErrorTimer" ) > 2 && value ) Srv( this )["DCError"] = 0.0;
		if ( !GetServerBool( "Active", false ) )
		{
			//Backspace,remove a 1 symbol
			if ( key == 127 && value ) EnteredAddress = EnteredAddress.Length > 0 ? EnteredAddress.Substring( 0, EnteredAddress.Length - 1 ) : EnteredAddress;
			//Any char, add a 1 symbol
			// string.PatternSafe(string.char(key)):gsub("[^%w%d#@*]","") keeps one character of [A-Za-z0-9#@*] or leaves ""
			var @char = key >= 0 && key <= 255 && ( ( key >= '0' && key <= '9' ) || ( key >= 'a' && key <= 'z' ) || ( key >= 'A' && key <= 'Z' ) || key == '#' || key == '@' || key == '*' ) ? ( (char)key ).ToString() : "";
			var upper = @char.ToUpperInvariant();
			var found = upper.Length == 0 || EnteredAddress.Contains( upper ); // find("") matches at 1
			if ( value && !found && ( ( EnteredAddress.Length < 6 && @char != "#" ) || EnteredAddress.Length >= 6 ) && EnteredAddress.Length < 7 )
			{
				EnteredAddress = EnteredAddress + upper;
			}
			//Enter, try dial or get error
			if ( key == StarGate.KeysConst[KEY_ENTER] && value && EnteredAddress.Length >= 6 )
			{
				if ( 6 <= EnteredAddress.Length && EnteredAddress.Length < 9 && EnteredAddress[EnteredAddress.Length - 1] != '#' )
				{
					EnteredAddress = EnteredAddress + "#";
				}
				else if ( EnteredAddress.Length > 6 )
				{
					if ( ( EnteredAddress.Length > 7 && GetServerBool( "Local", false ) ) || !GetServerBool( "HaveEnergy", false ) )
					{
						if ( !GetServerBool( "HaveEnergy", false ) )
						{
							Srv( this )["DCError"] = 4.0;
						}
						else
						{
							Srv( this )["DCError"] = 3.0;
						}
						Srv( this )["ErrorAnim"] = false;
						Srv( this )["DCErrorTimer"] = CurTime() + 2;
						Srv( this )["DialingAddress"] = EnteredAddress.Substring( 0, EnteredAddress.Length - 1 );
						Srv( this )["ErrorSymb"] = EnteredAddress.Substring( EnteredAddress.Length - 1 );
					}
					else
					{
						SgcServerLink.Call( Srv( this ), "Dial", EnteredAddress );
					}
					EnteredAddress = "";
				}
			}
		}
		return false;
	}
	// else
	static readonly int MainFrame = surface.GetTextureID( "glebqip/dial_screen_1/mainframe" );
	static readonly int Boxes = surface.GetTextureID( "glebqip/dial_screen_1/boxes" );
	static readonly int Ring = surface.GetTextureID( "glebqip/dial_screen_1/ring" );
	static readonly int RingArcs = surface.GetTextureID( "glebqip/dial_screen_1/ringarcs" );
	static readonly int Chevron = surface.GetTextureID( "glebqip/dial_screen_1/chevron" );
	static readonly int Chevron7 = surface.GetTextureID( "glebqip/dial_screen_1/chevron7" );
	static readonly int ChevronBox = surface.GetTextureID( "glebqip/dial_screen_1/chevronbox" );
	static readonly int Gradient = surface.GetTextureID( "vgui/gradient_down" );
	static readonly WireColor Red = Color( 239, 0, 0 );

	public bool[] Boxes1 = new bool[25], Boxes2 = new bool[37];
	public double Boxes1Timer, Boxes2Timer;
	public double[] GradientsTimers = new double[10], GradientSpeeds = new double[10];
	/// <summary>self.Digits: a string, or false (null) for a hole in the column.</summary>
	public List<string?> Digits = new();
	public double DigitsTimer;
	public bool? DigitsType;
	public double OpenCTimer;
	public bool Open;
	public double? SymbolAnim, SymbolAnim2;
	/// <summary>self.EndTimer: nil, false (EndTimerFalse) or the time it started.</summary>
	public double? EndTimer;
	public bool EndTimerFalse;
	public string OldDialingAddress = "";
	public Matrix Matrix = new();
	public bool Dialed, Locked;
	public string LastDialSymb = "";
	public double? ErrorTimer, ErrorStart;
	/// <summary>self.Timer8: nil or false (null) or the time it started; only its truthiness is used.</summary>
	public double? Timer8;
	public bool Movie;
	public double? Error;
	public string? ErrorSymbol;
	public bool Error1Played, Error2Played;
	public bool? OldLocked;

	public override void Bind()
	{
		if ( SERVER ) return;
		BindServerVar( "Open", "AnimDC", ( ent, name, old, @new ) =>
		{
			OpenCTimer = CurTime();
			Open = @new is true;
		} );
	}

	static (double, double) AnimFromToXY( double srcx, double srcy, double targetx, double targety, double state )
	{
		return (Lerp( state, srcx, targetx ), Lerp( state, srcy, targety ));
	}

	/// <summary>dialadd[i] with i 1-based; a character past the end is nil, which draw.SimpleText turns into "nil" (text = tostring(text)).</summary>
	static string CharAt( string s, int i ) => i >= 1 && i <= s.Length ? s[i - 1].ToString() : "nil";

	public override void Draw( WireColor MainColor, WireColor SecondColor, WireColor ChevBoxesColor )
	{
		var Alpha = Math.Abs( math.sin( CurTime() * math.pi / 2 ) );
		var dialadd = GetServerString( "DialingAddress", "" );
		if ( SymbolAnim2 != null && ( CurTime() - SymbolAnim2.Value ) > 0.6 ) dialadd = dialadd + GetServerString( "DialingAddressDelta", "" );
		if ( dialadd == "" )
		{
			dialadd = GetMonitorString( "EnteredAddress", "" );
		}
		if ( Error != 0 && ErrorSymbol != "" )
		{
			dialadd = dialadd + " ";
		}
		var NLocal = !GetServerBool( "Local", false ) || GetMonitorString( "EnteredAddress", "" ).Length == 8 || Error == 3 || dialadd.Length == 8;
		surface.SetDrawColor( MainColor );
		surface.SetTexture( MainFrame );
		surface.DrawTexturedRectRotated( 256, 192, 512, 512, 0 );

		surface.SetTexture( Gradient );
		for ( var i = 0; i <= 8; i++ )
		{
			var state = ( CurTime() - GradientsTimers[i + 1] ) / GradientSpeeds[i + 1];
			if ( state < 1 )
			{
				var size = Math.Min( 1, state * 1.4 ) * 45;
				var alpha = 1 - Math.Max( 0, state * 1.4 - 1 ) * 2.5;
				surface.SetDrawColor( MainColor.R, MainColor.G, MainColor.B, alpha * 255 );
				render.SetScissorRect( 10 + i * 17, 344, 10 + i * 17 + 14, 344 - size, true );
				surface.DrawTexturedRect( 10 + i * 17, 299 + 0, 14, 47 );
				render.SetScissorRect( 0, 0, 0, 0, false );
				//surface.SetDrawColor(0,0,0,alpha*255)
				//surface.DrawRect(10 + i*17,299,14,45-size)
			}
		}
		surface.SetAlphaMultiplier( 1 );

		surface.SetDrawColor( SecondColor );
		surface.SetTexture( RingArcs );
		surface.DrawTexturedRectRotated( 257, 166, 256, 256, 0 );
		surface.SetTexture( Ring );
		surface.DrawTexturedRectRotated( 257, 166, 256, 256, GetServerInt( "RingAngle", 0 ) - 4.615 );

		for ( var i = 1; i <= 36; i++ )
		{
			if ( Boxes2[i] )
			{
				double x = 0, y = 0;
				if ( i > 18 ) x = 34;
				if ( ( i > 9 && i < 19 ) || i > 27 ) y = 32;
				if ( Boxes2[i] )
				{
					surface.DrawRect( 24 + i % 3 * 6 + x, 229 + Mod( Math.Ceiling( i / 3.0 - 1 ), 3 ) * 6 + y, 4, 4 );
				}
			}
		}

		surface.SetDrawColor( MainColor );
		for ( var i = 0; i <= 12; i++ )
		{
			if ( 13 - i <= Digits.Count && Digits[13 - i - 1] != null )
			{
				draw.SimpleText( Digits[13 - i - 1]!, "Marlett_15", 87, 45 + i * 13, MainColor, TEXT_ALIGN_RIGHT, TEXT_ALIGN_CENTER );
			}
		}

		surface.SetDrawColor( color_white );
		for ( var i = 1; i <= 24; i++ )
		{
			if ( Boxes1[i] )
			{
				surface.DrawRect( 171 + i % 8 * 8, 298 + Math.Ceiling( i / 8.0 - 1 ) * 16, 6, 15 );
			}
		}

		surface.SetDrawColor( MainColor );
		surface.SetTexture( Boxes );
		surface.DrawTexturedRectRotated( 202, 322, 128, 64, 0 );

		var ChevronState = Math.Clamp( ( CurTime() - OpenCTimer ) * 4, 0, 1 );
		if ( Error != 0 )
		{
			ChevronState = Math.Max( 1 - ChevronState, 0.6 - ( CurTime() - ErrorStart!.Value ) );
		}
		if ( !GetServerBool( "Open" ) ) ChevronState = 1 - ChevronState;
		for ( var i = 1; i <= 9; i++ )
		{
			var ang = 180 - ( 360.0 / 9 ) * i;
			var rad = math.rad( ang );
			double X = math.sin( rad ) * ( 113 - ChevronState * 6 ), Y = math.cos( rad ) * ( 113 - ChevronState * 6 );
			double X2 = math.sin( rad ) * ( 122 + ChevronState * 6 ), Y2 = math.cos( rad ) * ( 122 + ChevronState * 6 );
			var active = CharAt( GetServerString( "Chevrons", "" ), i == 9 ? 7 : i > 5 ? i - 2 : i > 3 ? i + 4 : i ) == "1" || Error != 0;
			surface.SetDrawColor( active ? Red : SecondColor );
			if ( i < 9 )
			{
				surface.SetTexture( Chevron );
				surface.DrawTexturedRectRotated( 257 + X, 166 + Y, 32, 32, ang + 180 );
			}
			else
			{
				surface.SetTexture( Chevron7 );
				surface.DrawTexturedRectRotated( 257 + X, 166 + Y, 32, 32, 0 );
			}
			surface.SetDrawColor( active ? Red : ChevBoxesColor );
			surface.SetTexture( ChevronBox );
			surface.DrawTexturedRectRotated( 257 + X2, 166 + Y2, 16, 16, ang + 180 );
		}
		surface.SetDrawColor( MainColor );
		if ( NLocal )
		{
			double? tm8 = Timer8 != null ? Math.Min( 1, CurTime() - Timer8.Value ) * 3 : null;
			if ( tm8 == null || tm8 < 1 )
			{
				for ( var i = 1; i <= 7; i++ )
				{
					var state = ( CurTime() - GradientsTimers[i + 1] ) / GradientSpeeds[i + 1];
					if ( state < 1 )
					{
						var size = Math.Min( 1, state * 1.4 ) * 40;
						var alpha = 1 - Math.Max( 0, state * 1.4 - 1 ) * 2.5;
						surface.SetDrawColor( MainColor.R, MainColor.G, MainColor.B, alpha * 255 );
						surface.DrawTexturedRect( 437 + i * 8 - 4, 309 + ( 40 - size ), 14, size );
					}
				}
				if ( tm8 != null )
				{
					surface.SetDrawColor( color_black );
					surface.DrawRect( 440, 35 + 7 * 39 + 40, 64, -40 * tm8.Value );
				}
			}
			surface.SetDrawColor( MainColor );
			for ( var i = 0; i <= 7; i++ )
			{
				SgcDraw.OutlinedBox( 440, 35 + i * 39, 64, 40, 2 );
			}
		}
		else
		{
			for ( var i = 0; i <= 6; i++ )
			{
				SgcDraw.OutlinedBox( 440, 37 + i * 43, 64, 40, 2 );
			}
		}

		if ( Movie && EndTimer != null && Mod( CurTime() - EndTimer.Value, 0.6 ) > 0.3 )
		{
			for ( var i = 0; i <= dialadd.Length - 1; i++ )
			{
				surface.SetDrawColor( MainColor );
				if ( NLocal ) surface.DrawRect( 439, 35 + i * 39, 65, 41 ); else surface.DrawRect( 439, 37 + i * 43, 65, 41 );
			}
		}

		if ( !GetServerBool( "Inbound", false ) )
		{
			var color = color_white;
			if ( Error != 0 )
			{
				var anim = Math.Max( 0, 0.6 - ( CurTime() - ErrorStart!.Value ) );
				color = Color( Red.R + 255 - Red.R, 255 * anim, 255 * anim );
			}
			for ( var i = 0; i <= dialadd.Length; i++ )
			{
				if ( NLocal )
				{
					draw.SimpleText( CharAt( dialadd, i + 1 ), "SGC_SG1", 472, 56 + i * 39, color, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
				}
				else
				{
					draw.SimpleText( CharAt( dialadd, i + 1 ), "SGC_SG1", 472, 58 + i * 43, color, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
				}
			}
		}

		if ( !Movie && EndTimer != null )
		{
			var anim = Math.Abs( math.sin( Mod( CurTime() - EndTimer.Value, 0.4 ) / 0.4 * math.pi ) ) * 240; ///EndTimer
			for ( var i = 0; i <= dialadd.Length - 1; i++ )
			{
				surface.SetDrawColor( Color( 12, 96, 104, Math.Min( 255, anim ) ) );
				if ( NLocal ) surface.DrawRect( 439, 35 + i * 39, 65, 41 ); else surface.DrawRect( 439, 37 + i * 43, 65, 41 );
			}
		}

		surface.SetAlphaMultiplier( 1 );

		for ( var i = 1; i <= dialadd.Length + ( Timer8 != null && dialadd.Length < 8 ? 1 : 0 ); i++ )
		{
			if ( NLocal )
			{
				double? tm8 = Timer8 != null ? Math.Min( 1, CurTime() - Timer8.Value ) * 3 : null;
				draw.SimpleText( tostring( i ), "Marlett_29", 436, 15 + i * 39, i == 8 && tm8 != null ? Red : SecondColor, TEXT_ALIGN_RIGHT, TEXT_ALIGN_CENTER );
				if ( i == 8 && tm8 != null && tm8 < 1 )
				{
					surface.SetDrawColor( color_black );
					surface.DrawRect( 420, 4 + 8 * 39, 20, 20 - 20 * tm8.Value );
				}
			}
			else
			{
				draw.SimpleText( tostring( i ), "Marlett_25", 436, 33 + i * 43, SecondColor, TEXT_ALIGN_RIGHT, TEXT_ALIGN_BOTTOM );
			}
		}

		surface.SetDrawColor( color_white );
		//local OpenChev = CurTime()%2
		if ( SymbolAnim != null || SymbolAnim2 != null || Error != 0 )
		{
			double x = 0, y = 0, scale = 0;
			var symbol = "";
			double alpha = 0;
			var Sm2 = SymbolAnim2 != null && ( CurTime() - SymbolAnim2.Value ) < 0.6;
			var color = color_white;
			double? xb = null, yb = null, wb = null, hb = null;
			if ( Sm2 )
			{
				var anim = Math.Min( 1, ( CurTime() - SymbolAnim2!.Value ) * 1.66 );
				if ( NLocal )
				{
					( x, y ) = AnimFromToXY( 258, 167, 472, 17 + 39 * ( dialadd.Length + 1 ), anim );
				}
				else
				{
					( x, y ) = AnimFromToXY( 258, 167, 472, 15 + 43 * ( dialadd.Length + 1 ), anim );
				}
				scale = 2.4 - ( anim * 2.4 ) / 90 * 76;
				symbol = GetServerString( "RingSymbol", "" );
				var xanim = 1 - anim * 0.8;
				var yanim = 1 - anim * 0.842;
				alpha = Math.Max( 0, xanim );
				xb = -325.0 / 2 * xanim + ( 1 - xanim ) * 1 + x; yb = -256.0 / 2 * yanim + y;
				wb = 325 * xanim; hb = 257 * yanim;
			}
			else if ( SymbolAnim != null )
			{
				var anim = Math.Min( 1, ( CurTime() - SymbolAnim.Value ) * 1.5 );
				x = 258; y = Lerp( anim, 59, 165 );
				x = 258; y = 59 + anim * 106;
				scale = anim * 2.4;
				symbol = GetServerString( "DialingSymbol", "" );
				alpha = anim;
				xb = -325.0 / 2 * anim + x; yb = -257.0 / 2 * anim + y + 1; wb = 325 * anim; hb = 257 * anim;
			}
			if ( Error != 0 )
			{
				x = 258; y = 59 + 106;
				scale = 2.4;
				symbol = ErrorSymbol!;
				color = Red;
				alpha = 1;
				var timer = CurTime() - ErrorTimer!.Value;
				if ( timer > 0 )
				{
					surface.SetDrawColor( color_black );
					surface.DrawRect( x - 100, y + 75, 200, 50 );
					surface.SetDrawColor( color );
					SgcDraw.OutlinedBox( x - 100, y + 75, 200, 50, 2 );
					if ( Math.Abs( Error!.Value ) == 1 )
					{
						draw.SimpleText( "DIAL ERROR", "Marlett_Err", x, y + 85, color, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
						draw.SimpleText( "LINE 352", "Marlett_Err", x, y + 85 + 15, color, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
						draw.SimpleText( "\"NOT FOUND\"", "Marlett_Err", x, y + 85 + 30, color, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
					}
					else if ( Math.Abs( Error!.Value ) == 2 )
					{
						draw.SimpleText( "DIAL ERROR", "Marlett_Err", x, y + 85, color, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
						draw.SimpleText( "LINE 352", "Marlett_Err", x, y + 85 + 15, color, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
						draw.SimpleText( "\"OCCUPIED\"", "Marlett_Err", x, y + 85 + 30, color, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
					}
					else if ( Error == 3 )
					{
						draw.SimpleText( "FATAL ERROR", "Marlett_Err", x, y + 85, color, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
						draw.SimpleText( "LINE 230", "Marlett_Err", x, y + 85 + 15, color, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
						draw.SimpleText( "\"DATA PARSE FAILURE\"", "Marlett_Err", x, y + 85 + 30, color, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
					}
					else if ( Error == 4 || Math.Abs( Error!.Value ) == 5 )
					{
						draw.SimpleText( "FATAL ERROR", "Marlett_Err", x, y + 85, color, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
						draw.SimpleText( "LINE 152", "Marlett_Err", x, y + 85 + 15, color, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
						draw.SimpleText( "\"LOW ENERGY INPUT\"", "Marlett_Err", x, y + 85 + 30, color, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
					}
				}
				else if ( timer < 0 )
				{
					var anim = Math.Clamp( -timer * 1.66, 0, 1 );
					var animC = Math.Max( 0, 0.6 - ( CurTime() - ErrorStart!.Value ) );
					if ( NLocal )
					{
						( x, y ) = AnimFromToXY( 258, 167, 472, 17 + 39 * ( dialadd.Length ), anim );
					}
					else
					{
						( x, y ) = AnimFromToXY( 258, 167, 472, 15 + 43 * ( dialadd.Length ), anim );
					}
					scale = 2.4 - ( anim * 2.4 ) / 90 * 76;
				}
			}
			Matrix = new Matrix();
			Matrix.Translate( new Vec3( x, y, 0 ) );
			Matrix.Scale( new Vec3( scale, scale, scale ) );
			Matrix.Translate( new Vec3( 0, 0, 0 ) );
			//surface.SetAlphaMultiplier(alpha)
			if ( xb != null )
			{
				if ( Movie )
				{
					surface.SetDrawColor( Color( 239, 50, 50, alpha * 255 ) );
					surface.DrawOutlinedRect( xb.Value, yb!.Value, wb!.Value, hb!.Value );
					surface.SetDrawColor( Color( 255, 255, 255, alpha * 255 ) );
				}
				else
				{
					surface.SetDrawColor( Color( 255, 255, 255, alpha * 255 ) );
					SgcDraw.OutlinedBox( xb.Value, yb!.Value, wb!.Value, hb!.Value, 2 );
				}
			}
			//surface.SetAlphaMultiplier(1)
			cam.PushModelMatrix( Matrix );
			draw.SimpleText( symbol, "SGC_Symb", 0, 0, color, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
			cam.PopModelMatrix();
		}

		surface.SetDrawColor( MainColor );
		surface.SetAlphaMultiplier( Alpha );
		//local MainColorA = Color(MainColor.r,MainColor.g,MainColor.b,Alpha)
		if ( Error != 0 )
		{
			surface.SetDrawColor( Red );
			surface.DrawRect( 246, 296, 172, 7 );
			draw.SimpleText( "ERROR", "Marlett_Error", 330, 317 + 5, Red, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
			surface.DrawRect( 246, 340, 172, 7 );
		}
		else if ( GetServerBool( "Inbound", false ) )
		{
			surface.SetDrawColor( Red );
			surface.DrawRect( 97, 39, 38, 38 );
			surface.DrawRect( 97, 254, 38, 38 );
			surface.DrawRect( 380, 39, 38, 38 );
			surface.DrawRect( 380, 254, 38, 38 );
			//surface.drawText(328,310,"OFFWORLD",1,1, red,font("Marlett",27))
			//surface.drawText(328,332,"ACTIVATION",1,1, red,font("Marlett",29))
			draw.SimpleText( "OFFWORLD", "Marlett_27", 328, 310, Red, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
			draw.SimpleText( "ACTIVATION", "Marlett_29", 328, 332, Red, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
		}
		else if ( GetServerBool( "Open", false ) )
		{
			surface.SetDrawColor( Red );
			surface.DrawRect( 246, 296, 168, 9 );
			draw.SimpleText( "LOCKED", "Marlett_Open", 330, 317 + 5, Red, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
			surface.DrawRect( 246, 338, 168, 9 );
		}
		else if ( GetServerBool( "ChevronLocked", false ) )
		{
			draw.SimpleText( "SEQUENCE", "Marlett_22", 328, 311, MainColor, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
			draw.SimpleText( "COMPLETE", "Marlett_27", 328, 331, MainColor, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
		}
		else if ( GetServerBool( "Active", false ) )
		{
			draw.SimpleText( "SEQUENCE", "Marlett_25", 328, 311, MainColor, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
			draw.SimpleText( "IN PROGRESS", "Marlett_25", 328, 331, MainColor, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
		}
		else if ( GetServerBool( "Connected", false ) )
		{
			draw.SimpleText( "IDLE", "Marlett_22", 238, 297, MainColor, TEXT_ALIGN_LEFT, TEXT_ALIGN_TOP );
		}
		else
		{
			draw.SimpleText( "DISCONNECTED", "Marlett_22", 328, 320, Red, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
		}
		var entereda = GetMonitorString( "EnteredAddress", "" );
		if ( entereda.Length == 9 || ( entereda.Length > 6 && entereda[entereda.Length - 1] == '#' ) )
		{
			//TODO
		}
	}
	// end
}
