#pragma warning disable CS0162 // the CLIENT / SERVER of the shim keep the "if SERVER then ... else ... end" blocks of the Lua; the world decides which half runs
using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.SgcMonitor;

/// <summary>lua/entities/sgc_monitor/screens/energy_output_f.lua: the "Energy output (movie)" screen (ID 8), the server and the client half in one class.</summary>
public sealed class ScreenEnergyOutputF : SgcMonitorScreen
{
	public ScreenEnergyOutputF() { Name = "Energy output (movie)"; ID = 8; }

	// if SERVER then (Initialize, Think and Trigger are empty)

	// else
	public List<string> Digits = new();
	public double DigitsTimer;

	/// <summary>self.Lines: a Lua table with holes (Lines[ie] is set and cleared one by one).</summary>
	public Dictionary<int, double> Lines = new();
	/// <summary>#self.Lines: a border, which is the first key that is missing, minus one (LuaJIT stops at a missing key 1).</summary>
	int LinesLength() { var n = 0; while ( Lines.ContainsKey( n + 1 ) ) n++; return n; }
	public double LinesTimer;
	public bool Active;
	public double Max;
	public int? EndLine;

	public override void Initialize( bool reinit = false )
	{
		if ( SERVER ) return;
		Digits = new();
		DigitsTimer = CurTime() - 10;

		Lines = new();
		LinesTimer = CurTime() - 3;
		Active = false;
		Max = math.Rand( 0.05, 1 );
	}

	static readonly int MainFrame = surface.GetTextureID( "glebqip/energy_output_f/mainframe" );

	static readonly int Gradient = surface.GetTextureID( "glebqip/energy_output_f/gradient" );

	static readonly WireColor Red = Color( 239, 0, 0 );

	public override void Draw( WireColor MainColor, WireColor SecondColor, WireColor ChevBoxesColor )
	{
		surface.SetDrawColor( MainColor );
		surface.SetTexture( MainFrame );
		surface.DrawTexturedRectRotated( 256, 192, 512, 512, 0 );
		render.SetScissorRect( 0, 37, 178, 350, true );
		var py = Mod( CurTime() - DigitsTimer, 0.2 ) * 5 - 1;
		for ( var i = 1; i <= Digits.Count; i++ )
		{
			if ( Digits[i - 1] != null )
			{
				draw.SimpleText( Digits[i - 1], "Marlett_12", 97, 43 + ( i - 1 ) * 13 + py * 13, MainColor, TEXT_ALIGN_RIGHT, TEXT_ALIGN_CENTER );
			}
		}
		render.SetScissorRect( 0, 0, 0, 0, false );

		var anim = Mod( CurTime() - LinesTimer, 3 );
		double st = 0, en = 1; //math.Clamp(anim < 3 and anim*2 or 4-anim,0,1)
		if ( anim > 2 ) st = anim - 2;
		if ( anim < 1 ) en = anim;
		render.SetScissorRect( 126 + st * 351, 107, 126 + en * 351, 344, true );
		render.ClearStencil();
		render.SetStencilEnable( true );
		render.SetStencilTestMask( 255 ); render.SetStencilWriteMask( 255 ); render.SetStencilReferenceValue( 10 );
		render.SetStencilPassOperation( STENCIL_REPLACE );
		render.SetStencilFailOperation( STENCIL_KEEP );
		render.SetStencilZFailOperation( STENCIL_KEEP );
		render.SetStencilCompareFunction( STENCIL_ALWAYS );
		//surface.SetDrawColor(Color(45,150,60))
		SgcDraw.DrawTLine( 126, 195, 152, 195, 2 );
		SgcDraw.DrawTLine( 447, 195, 473, 195, 2 );
		double st2 = 0, en2 = 1; //math.Clamp(anim < 3 and anim*2 or 4-anim,0,1)
		if ( anim < 1 ) en2 = Math.Min( anim + anim * 40 / 305 - 20.0 / 305, 1 );
		if ( anim > 2 )
		{
			anim = anim - 2;
			st2 = Math.Max( anim + anim * 40 / 305 - 20.0 / 305, 0 );
		}
		var ie = (int)Math.Ceiling( 60 * ( en2 + 0.08 ) );
		if ( ie != EndLine && ie > 1 && ie < 60 )
		{
			if ( Active )
			{
				var @double = !GetServerBool( "Local", false );
				var open = GetServerBool( "Open", false );
				var power = ( open ? 1 : 0.8 ) + ( @double ? 0.25 : 0 );
				if ( math.random() > 0.7 )
				{
					Max = math.Rand( 0.5, 1 );
				}
				var maxval = Max * power * 119 * ( ie % 2 == 0 ? -1 : 1 );
				Lines[ie] = math.Rand( maxval / 4, maxval );
			}
			else if ( Lines.ContainsKey( ie ) )
			{
				Lines.Remove( ie );
			}
			EndLine = ie;
		}
		for ( var i = 1; i <= 60; i++ )
		{
			var x1 = Math.Floor( 301.0 / 60 * i );
			var x2 = Math.Floor( 301.0 / 60 * ( i + 1 ) );
			var y1 = Lines.TryGetValue( i, out var l1 ) ? l1 : 0;
			var y2 = Math.Floor( Lines.TryGetValue( i + 1, out var l2 ) ? l2 : 0 ); // oldy = y2 (a global of the Lua)
			//draw.DrawTLine(240+x1,263+y1,238+x2,263+y2,2)
			SgcDraw.DrawTLine( 146 + x1, 195 + y1, 146 + x2, 195 + y2, 2 );
		}
		render.SetStencilCompareFunction( STENCIL_EQUAL );
		surface.SetDrawColor( Color( 150, 150, 150 ) );
		surface.SetTexture( Gradient );
		surface.DrawTexturedRectRotated( 300, 194, 351, 301, 0 );
		render.SetStencilEnable( false );
		render.SetScissorRect( 0, 0, 0, 0, false );
		//render.SetStencilTestMask(3);render.SetStencilWriteMask(3);render.SetStencilReferenceValue(3)
	}

	public override void Think( bool curr, double dT = 0 )
	{
		if ( SERVER ) return;
		if ( !curr ) return;
		if ( CurTime() - DigitsTimer > 0.2 )
		{
			var str = ""; // a global of the Lua
			if ( GetServerBool( "Connected", false ) )
			{
				if ( math.random() > 0.4 )
				{
					for ( var _ = 1; _ <= 15; _++ )
					{
						str = str + tostring( math.random( 0, 9 ) );
					}
				}
				Digits.Insert( 0, str );
			}
			else
			{
				Digits.Insert( 0, "" );
			}
			if ( Digits.Count >= 26 ) Digits.RemoveAt( 25 ); // table.remove(self.Digits,26)
			DigitsTimer = CurTime();
		}

		var active = GetServerBool( "Connected", false ) && GetServerBool( "Active", false );
		var @double = !GetServerBool( "Local", false );
		var open = GetServerBool( "Open", false );
		if ( active != Active )
		{
			Active = active;
		}
		if ( CurTime() - LinesTimer > 3 )
		{
			if ( Active )
			{
			}
			else if ( !Active && LinesLength() > 0 )
			{
				Lines = new();
			}
			LinesTimer = CurTime();
		}
	}
	// end
}
