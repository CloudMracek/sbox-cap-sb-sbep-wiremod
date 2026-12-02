#pragma warning disable CS0162 // the CLIENT / SERVER of the shim keep the "if SERVER then ... else ... end" blocks of the Lua; the world decides which half runs
using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.SgcMonitor;

/// <summary>lua/entities/sgc_monitor/screens/energy_output_s.lua: the "Energy output (series)" screen (ID 9), the server and the client half in one class.</summary>
public sealed class ScreenEnergyOutputS : SgcMonitorScreen
{
	public ScreenEnergyOutputS() { Name = "Energy output (series)"; ID = 9; }

	// if SERVER then (Initialize, Think and Trigger are empty)

	// else
	/// <summary>self.Lines: a Lua table with holes (Lines[ie] is set and cleared one by one).</summary>
	public Dictionary<int, double> Lines = new();
	int LinesLength() { var n = 0; while ( Lines.ContainsKey( n + 1 ) ) n++; return n; }
	public double[] Lines2 = new double[0], Lines3 = new double[0];
	public double LinesTimer;
	public bool Active;
	public string String1 = "";
	public double FileIter;
	public double Max;
	public int? EndLine;

	public override void Initialize( bool reinit = false )
	{
		if ( SERVER ) return;
		Lines = new();
		Lines2 = new double[21];
		Lines3 = new double[21];
		l2n = l3n = 0;
		LinesTimer = CurTime() - 3;
		Active = false;

		String1 = "4572 FGO895";
		FileIter = 0;

		Max = math.Rand( 0.05, 1 );
	}
	// #self.Lines2 and #self.Lines3: 0 until Think fills 1..20 (the arrays above are 1-based)
	int l2n, l3n;

	static readonly int MainFrame = surface.GetTextureID( "glebqip/energy_output_s/mainframe" );
	static readonly int Circle = surface.GetTextureID( "glebqip/energy_output_s/rw_circle" );

	static readonly int GradientL = surface.GetTextureID( "gui/gradient" );
	static readonly int GradientR = surface.GetTextureID( "vgui/gradient-r" );
	static readonly int Gradient = surface.GetTextureID( "glebqip/energy_output_f/gradient" );


	static readonly WireColor Red = Color( 239, 0, 0 );

	public override void Draw( WireColor MainColor, WireColor SecondColor, WireColor ChevBoxesColor )
	{
		surface.SetDrawColor( MainColor );
		surface.SetTexture( MainFrame );
		surface.DrawTexturedRectRotated( 256, 192, 512, 512, 0 );
		var anim = Mod( CurTime() - LinesTimer, 3 );
		double st = 0, en = 1; //math.Clamp(anim < 3 and anim*2 or 4-anim,0,1)
		if ( anim <= 1 ) { st = 0; en = 0; }
		if ( anim > 1 ) en = Math.Min( 1, anim - 1 );
		if ( anim > 2 ) st = Math.Min( 1, anim - 2 );

		surface.SetDrawColor( Color( 141, 150, 110 ) );
		//math.ceil((#self.Lines2-1)*st),math.ceil((#self.Lines2-1)*en)
		render.SetScissorRect( 19 + 89 * st, 194, 19 + 89 * en, 227, true );
		for ( var i = 1; i <= l2n - 1; i++ )
		{
			var x1 = Math.Floor( 89.0 / l2n * i );
			var x2 = Math.Floor( 89.0 / l2n * ( i + 1 ) );
			var y1 = Lines2[i];
			var y2 = Math.Floor( Lines2[i + 1] );
			surface.DrawLine( 15 + x1, 224 + y1, 15 + x2, 224 + y2 );
		}
		surface.SetDrawColor( Color( 133, 60, 38 ) );
		for ( var i = 1; i <= l3n - 1; i++ )
		{
			var x1 = Math.Floor( 89.0 / l3n * i );
			var x2 = Math.Floor( 89.0 / l3n * ( i + 1 ) );
			var y1 = Lines3[i];
			var y2 = Math.Floor( Lines3[i + 1] );
			surface.DrawLine( 15 + x1, 224 + y1, 15 + x2, 224 + y2 );
		}
		render.SetScissorRect( 0, 0, 0, 0, false );

		double st2 = 0, en2 = 1; //math.Clamp(anim < 3 and anim*2 or 4-anim,0,1)
		if ( anim > 2 ) st2 = anim - 2;
		if ( anim < 1 ) en2 = anim;
		render.SetScissorRect( 136 + 367 * st2, 347, 136 + 367 * en2, 371, true );
		surface.SetTexture( GradientL );
		surface.SetDrawColor( Color( 75, 42, 47 ) );
		surface.DrawTexturedRect( 134, 345, 371, 29 );
		surface.SetTexture( GradientR );
		surface.SetDrawColor( Color( 14, 26, 52 ) );
		surface.DrawTexturedRect( 134, 345, 371, 29 );
		render.SetScissorRect( 0, 0, 0, 0, false );

		surface.SetTexture( Circle );
		surface.SetDrawColor( Color( 255, 255, 255 ) );
		surface.DrawTexturedRectRotated( 25, 237, 16, 16, 90 );
		draw.SimpleText( "STARGATE ENERGY OUTPUT", "Marlett_29", 134, 35, Color( 138, 170, 222 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
		draw.SimpleText( "SGO 463-TR 5029", "Marlett_15", 470, 55, Color( 138, 170, 222 ), TEXT_ALIGN_RIGHT, TEXT_ALIGN_CENTER );

		for ( double i = -100; i <= 100; i += 10 )
		{
			draw.SimpleText( tostring( -i ), "Marlett_16", 161, 202 + i * 1.18, Color( 141, 150, 110 ), TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
		}

		if ( GetServerBool( "Open" ) )
		{
			draw.SimpleText( "HIGH rad. alert.", "Marlett_15", 13, 50, Color( 141, 150, 110 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
		}
		draw.SimpleText( String1, "Marlett_15", 13, 65, Color( 141, 150, 110 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
		draw.SimpleText( "Start file:" + tostring( FileIter ), "Marlett_15", 13, 80, Color( 141, 150, 110 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
		draw.SimpleText( "Resonance of", "Marlett_15", 13, 105, Color( 141, 150, 110 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
		draw.SimpleText( "Stargate:", "Marlett_15", 13, 120, Color( 141, 150, 110 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
		if ( GetServerBool( "Open" ) )
		{
			draw.SimpleText( "245 Khz", "Marlett_15", 30, 135, Color( 141, 150, 110 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
		}
		else if ( GetServerBool( "Active", false ) )
		{
			draw.SimpleText( "50 Khz", "Marlett_15", 30, 135, Color( 141, 150, 110 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
		}
		else if ( GetServerBool( "Connected", false ) )
		{
			draw.SimpleText( "20 Khz", "Marlett_15", 30, 135, Color( 141, 150, 110 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
		}
		else
		{
			draw.SimpleText( "unknown Khz", "Marlett_15", 20, 135, Color( 141, 150, 110 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
		}

		draw.SimpleText( "AMPLITUDE PEAK", "Marlett_10", 70, 232, Color( 141, 150, 110 ), TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
		draw.SimpleText( "SGC-68477 345", "Marlett_11", 70, 242, Color( 141, 150, 110 ), TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );

		draw.SimpleText( "Stargate Energy", "Marlett_15", 13, 290, Color( 141, 150, 110 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
		draw.SimpleText( "Field Output", "Marlett_15", 13, 305, Color( 141, 150, 110 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
		draw.SimpleText( "locked in", "Marlett_15", 13, 320, Color( 141, 150, 110 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
		draw.SimpleText( "magnatomic flux", "Marlett_15", 13, 335, Color( 141, 150, 110 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
		surface.SetDrawColor( Color( 255, 255, 255 ) );

		render.SetScissorRect( 183 + 313 * st2, 76, 183 + 313 * en2, 327, true );
		render.ClearStencil();
		render.SetStencilEnable( true );
		render.SetStencilTestMask( 255 ); render.SetStencilWriteMask( 255 ); render.SetStencilReferenceValue( 10 );
		render.SetStencilPassOperation( STENCIL_REPLACE );
		render.SetStencilFailOperation( STENCIL_KEEP );
		render.SetStencilZFailOperation( STENCIL_KEEP );
		render.SetStencilCompareFunction( STENCIL_ALWAYS );
		SgcDraw.DrawTLine( 183, 202, 208, 202, 2 );
		SgcDraw.DrawTLine( 471, 202, 496, 202, 2 );
		//surface.DrawLine(126+310+29*st,193,126+347,193)
		double st3 = 0, en3 = 1; //math.Clamp(anim < 3 and anim*2 or 4-anim,0,1)
		if ( anim < 1 ) en3 = Math.Min( anim + anim * 40 / 305 - 20.0 / 305, 1 );
		if ( anim > 2 )
		{
			anim = anim - 2;
			st3 = Math.Max( anim + anim * 40 / 305 - 20.0 / 305, 0 );
		}
		var ie = (int)Math.Ceiling( 55 * ( en3 + 0.08 ) );
		if ( ie != EndLine && ie > 1 && ie < 55 )
		{
			if ( GetServerBool( "Connected", false ) && Active )
			{
				var @double = !GetServerBool( "Local", false );
				var open = GetServerBool( "Open", false );
				var power = ( open ? 1 : 0.8 ) + ( @double ? 0.25 : 0 );
				if ( math.random() > 0.7 )
				{
					Max = math.Rand( 0.5, 1 );
				}
				var maxval = ( Max * power ) * 100 * ( ie % 2 == 0 ? -1 : 1 );
				Lines[ie] = math.Rand( maxval / 4, maxval );
			}
			else if ( Lines.ContainsKey( ie ) )
			{
				Lines.Remove( ie );
			}
			EndLine = ie;
		}
		for ( var i = 1; i <= 55; i++ )
		{
			var x1 = Math.Floor( 269.0 / 55 * i );
			var x2 = Math.Floor( 269.0 / 55 * ( i + 1 ) );
			var y1 = Lines.TryGetValue( i, out var l1 ) ? l1 : 0;
			var y2 = Math.Floor( Lines.TryGetValue( i + 1, out var l2 ) ? l2 : 0 ); // oldy = y2 (a global of the Lua)
			//draw.DrawTLine(240+x1,263+y1,238+x2,263+y2,2)
			SgcDraw.DrawTLine( 203 + x1, 202 + y1, 203 + x2, 202 + y2, 2 );
		}
		render.SetScissorRect( 0, 0, 0, 0, false );
		render.SetStencilCompareFunction( STENCIL_EQUAL );
		surface.SetDrawColor( Color( 150, 150, 150 ) );
		surface.SetTexture( Gradient );
		surface.DrawTexturedRectRotated( 340, 202, 313, 252, 0 );
		render.SetStencilEnable( false );
	}

	public override void Think( bool curr, double dT = 0 )
	{
		if ( SERVER ) return;
		if ( !curr ) return;

		var active = GetServerBool( "Connected", false ) && GetServerBool( "Active", false );
		var @double = !GetServerBool( "Local", false );
		var open = GetServerBool( "Open", false );
		if ( active != Active )
		{
			Active = active;
		}
		if ( CurTime() - LinesTimer > 3 )
		{
			if ( GetServerBool( "Connected", false ) )
			{
				if ( Active )
				{
					EmitSound( "glebqip/energy_big.wav", 65, 100, 0.55 );
				}
				else if ( !Active && LinesLength() > 0 )
				{
					Lines = new();
				}
				for ( var i = 1; i <= 20; i++ )
				{
					var maxval = 28;
					Lines2[i] = -math.Rand( 2, maxval );
					Lines3[i] = -math.Rand( 5, maxval - 5 );
				}
				l2n = l3n = 20;
				FileIter = FileIter + 1;
				if ( FileIter > 1000 ) FileIter = 1;
			}

			if ( math.random() > 0.6 )
			{
				String1 = "";
				for ( var i = 1; i <= 4; i++ )
				{
					String1 = String1 + tostring( math.random( 0, 9 ) );
				}
				String1 = String1 + " FGO";
				for ( var i = 1; i <= 3; i++ )
				{
					String1 = String1 + tostring( math.random( 0, 9 ) );
				}
			}
			LinesTimer = CurTime();
		}
	}
	// end
}
