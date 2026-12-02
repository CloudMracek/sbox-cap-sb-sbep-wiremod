#pragma warning disable CS0162 // the CLIENT / SERVER of the shim keep the "if SERVER then ... else ... end" blocks of the Lua; the world decides which half runs
using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.SgcMonitor;

/// <summary>lua/entities/sgc_monitor/screens/energy_flux.lua: the "Energy flux" screen (ID 10), the server and the client half in one class.</summary>
public sealed class ScreenEnergyFlux : SgcMonitorScreen
{
	public ScreenEnergyFlux() { Name = "Energy flux"; ID = 10; }

	// if SERVER then (Initialize, Think and Trigger are empty)

	// else
	public List<string> Digits = new();
	public double DigitsTimer;
	public double[] GradientsTimers = new double[31];
	public double[] GradientSpeeds = new double[31];

	public override void Initialize( bool reinit = false )
	{
		if ( SERVER ) return;
		Digits = new();
		DigitsTimer = CurTime() - 10;
		GradientsTimers = new double[31];
		GradientSpeeds = new double[31];
		for ( var i = 1; i <= 30; i++ )
		{
			GradientSpeeds[i] = math.Rand( 0.8, 1.2 );
			GradientsTimers[i] = CurTime() - GradientSpeeds[i] / math.random();
		}
	}

	static readonly int MainFrame = surface.GetTextureID( "glebqip/energy_flux_1/mainframe" );

	static readonly int Gradient = surface.GetTextureID( "vgui/gradient_down" );

	static readonly WireColor Red = Color( 239, 0, 0 );

	public override void Draw( WireColor MainColor, WireColor SecondColor, WireColor ChevBoxesColor )
	{
		surface.SetDrawColor( MainColor );
		surface.SetTexture( MainFrame );
		surface.DrawTexturedRectRotated( 256, 192, 512, 512, 0 );

		surface.SetTexture( Gradient );
		surface.SetDrawColor( MainColor );

		for ( var i = 1; i <= 3 * 5 * 3 * 2; i++ )
		{
			var id = Math.Ceiling( i / 3.0 ) - 1;
			if ( ( CurTime() - GradientsTimers[(int)id + 1] ) / GradientSpeeds[(int)id + 1] > 1 ) continue;
			var speed = i % 3 == 0 ? 5 : i % 3 == 1 ? 3 : 1;
			var state = Mod( ( ( CurTime() - GradientsTimers[(int)id + 1] ) / GradientSpeeds[(int)id + 1] ) * speed, 1 );
			var size = state * 39;

			var x = i % 3 * 14 + id % 5 * 60 + ( id % 5 == 4 ? 13 : 0 );
			var y = ( Math.Ceiling( ( id - 4 ) / 5 ) ) * 53 + ( id >= 15 ? 25 : 0 ); //(39-size) +
			render.SetScissorRect( 182 + x, 18 + 39 + y, 182 + x + 11, 18 + 39 + y - size, true );
			surface.DrawTexturedRect( 182 + x, 18 + y, 11, 39 );
			render.SetScissorRect( 0, 0, 0, 0, false );
		}

		render.SetScissorRect( 54, 14, 178, 351, true );
		var py = Mod( CurTime() - DigitsTimer, 0.2 ) * 5 - 1;
		for ( var i = 1; i <= 27; i++ )
		{
			if ( i <= Digits.Count && Digits[i - 1] != null )
			{
				draw.SimpleText( Digits[i - 1], "Marlett_12", 150, 20 + ( i - 1 ) * 13 + py * 13, MainColor, TEXT_ALIGN_RIGHT, TEXT_ALIGN_CENTER );
			}
		}
		render.SetScissorRect( 0, 0, 0, 0, false );
	}

	public override void Think( bool curr, double dT = 0 )
	{
		if ( SERVER ) return;
		if ( !curr ) return;
		for ( var i = 1; i <= 30; i++ )
		{
			if ( CurTime() - GradientsTimers[i] > GradientSpeeds[i] && GetServerBool( "Active", false ) )
			{
				GradientSpeeds[i] = math.Rand( 0.8, 1.2 );
				GradientsTimers[i] = CurTime();
			}
		}
		if ( CurTime() - DigitsTimer > 0.2 )
		{
			var str = ""; // str = "" is a global of the Lua
			if ( GetServerBool( "Connected", false ) )
			{
				if ( math.random() > 0.4 )
				{
					for ( var _ = 1; _ <= 16; _++ )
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
			if ( Digits.Count >= 28 ) Digits.RemoveAt( 27 ); // table.remove(self.Digits,28)
			DigitsTimer = CurTime();
		}
	}
	// end
}
