#pragma warning disable CS0162 // the CLIENT / SERVER of the shim keep the "if SERVER then ... else ... end" blocks of the Lua; the world decides which half runs
using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.SgcMonitor;

/// <summary>
/// lua/entities/sgc_monitor/screens/malp.lua: the "MALP Screen" (ID 11), the server and the client half in one class. The file ends in <c>--return SCR</c>, so
/// the include returns nothing and the monitor never registers this screen; only the hook of the file body runs (<see cref="Include"/>). The class is kept
/// whole, as the file is.
/// </summary>
public sealed class ScreenMalp : SgcMonitorScreen
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	/// <summary>The file body at include: the hook; the file returns nothing, so there is no screen.</summary>
	public static ScreenMalp? Include()
	{
		hook.Add( "SetupPlayerVisibility", "ScreenPVSChecks", a =>
		{
			var ply = (Entity)a[0]!;
			foreach ( var ent in ents.FindByClass( "gmod_sg_monitor" ) )
			{
				if ( SgcServerLink.Bool( ent, "On" ) && SgcServerLink.Num( ent, "Screen" ) == 6 && IsValid( SgcServerLink.Ent( ent, "Server" ) ) && IsValid( SgcServerLink.Ent( SgcServerLink.Ent( ent, "Server" )!, "LockedGate" ) ) && ply.TestPVS( ent ) )
				{
					ply.World.PvsOrigins.Add( SgcServerLink.Ent( SgcServerLink.Ent( ent, "Server" )!, "LockedGate" )!.GetPos() ); // AddOriginToPVS(ent.Server.LockedGate:GetPos())
				}
			}
			return null;
		} );
		return null; // --return SCR
	}

	public ScreenMalp() { Name = "MALP Screen"; ID = 11; }

	// if SERVER then
	public double MALPCheck;
	public int Selected;
	public List<Entity> MALPList = new();
	public Entity? MALP;

	Entity? ListAt( int i ) => i >= 1 && i <= MALPList.Count ? MALPList[i - 1] : null;

	public override void Initialize( bool reinit = false )
	{
		if ( SERVER )
		{
			MALPCheck = CurTime() - 10;
			Selected = 1;
			MALPList = new();
			return;
		}
		// else
		Boxes = new bool[19];
		BoxesTimer = CurTime() - 10;
		BoxTimer = CurTime();
	}

	public override void Think( bool curr, double dT = 0 )
	{
		if ( SERVER )
		{
			if ( MALP != null && !IsValid( MALP ) )
			{
				MALPCheck = CurTime() - 12;
			}
			if ( Selected > MALPList.Count )
			{
				MALP = ListAt( Selected );
				Selected = MALPList.Count;
			}
			if ( CurTime() - MALPCheck > 10 )
			{
				MALPList = ents.FindByClass( "malp" );
				MALPCheck = CurTime();
			}

			SetMonitorBool( "MALPConnected", true );
			SetMonitorEntity( "MALP", MALP != null && Lua.Truthy( MALP["SignalLost"] ) ? null : MALP );
			return;
		}
		// else
		if ( !curr ) return;
		if ( CurTime() - BoxTimer > 6 )
		{
			BoxTimer = CurTime();
		}
		if ( CurTime() - BoxesTimer > 3 && GetMonitorBool( "MALPConnected", false ) )
		{
			for ( var i = 1; i <= 18; i++ )
			{
				Boxes[i] = math.random() > 0.6;
			}
			BoxesTimer = CurTime();
		}
	}

	public override bool Trigger( bool curr, int key, bool value )
	{
		if ( !SERVER ) return false;
		if ( !curr ) return false;
		if ( key == 19 && value )
		{
			Selected = Selected - 1;
			if ( Selected < 1 ) Selected = MALPList.Count;
			MALP = ListAt( Selected );
		}
		if ( key == 20 && value )
		{
			Selected = Selected + 1;
			if ( MALPList.Count < Selected ) Selected = 1;
			MALP = ListAt( Selected );
		}
		return false;
	}
	// else
	public bool[] Boxes = new bool[19];
	public double BoxesTimer, BoxTimer;

	static readonly int MainFrame = surface.GetTextureID( "glebqip/malp_screen/mainframe" );
	static readonly int SignalLost = surface.GetTextureID( "effects/security_noise2" );

	static readonly WireColor Red = Color( 239, 0, 0 );
	//local mat = StarGate.MaterialCopy("MalpBlur","pp/blurscreen");
	public override void Draw( WireColor MainColor, WireColor SecondColor, WireColor ChevBoxesColor )
	{
		//local x, y = self:GetPos()
		var malp = GetMonitorEntity( "MALP" );
		if ( GetMonitorBool( "MALPConnected", false ) && IsValid( malp ) )
		{
			render.RenderView( new RenderViewTable
			{
				origin = malp!.LocalToWorld( new Vec3( 32.5, 15, 35.5 ) ), // change to your liking
				angles = malp.LocalToWorldAngles( new Ang( 0, 0, 0 ) ), // change to your liking
				x = 1,
				y = 1,
				w = 510,
				h = 382,
				fov = 90,
				drawviewmodel = false,
			} );
		}
		surface.SetAlphaMultiplier( 0.6 );
		surface.SetDrawColor( Color( 255, 255, 255, 20 ) );
		surface.SetTexture( SignalLost );

		surface.SetAlphaMultiplier( 0.6 );
		surface.SetDrawColor( MainColor );
		surface.SetTexture( MainFrame );
		surface.DrawTexturedRectRotated( 256, 192, 512, 512, 0 );

		var anim = CurTime() - BoxTimer;
		if ( anim < 0.5 )
		{
			surface.SetAlphaMultiplier( anim * 2 );
			print( anim * 2 );
		}
		else if ( anim > 3 )
		{
			surface.SetAlphaMultiplier( ( 3.5 - anim ) * 2 );
		}
		else
		{
			surface.SetAlphaMultiplier( 1 );
		}
		surface.SetDrawColor( MainColor );
		surface.DrawRect( 173, 332, 14, 14 );
		surface.SetAlphaMultiplier( Math.Abs( math.sin( CurTime() * math.pi / 1.1 ) ) );
		draw.SimpleText( "INPUT", "Marlett_16", 16, 305, Color( 0, 0, 0 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
		surface.SetAlphaMultiplier( 1 );
		draw.SimpleText( "M.A.L.P.", "Marlett_21", 287, 335 - 20, Color( 0, 0, 0 ), TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
		draw.SimpleText( "SIGNAL", "Marlett_21", 287, 335, Color( 0, 0, 0 ), TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
		if ( GetMonitorBool( "MALPConnected", false ) && IsValid( malp ) )
		{
			draw.SimpleText( "UPLINKED", "Marlett_21", 287, 335 + 20, Color( 0, 0, 0 ), TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
		}
		else
		{
			draw.SimpleText( "LOST", "Marlett_21", 287, 335 + 20, Color( 0, 0, 0 ), TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
		}
		surface.SetDrawColor( MainColor );
		for ( var i = 1; i <= 18; i++ )
		{
			if ( Boxes[i] )
			{
				double x = 0, y = 0;
				if ( i > 9 ) x = 38;
				surface.DrawRect( 101 + i % 3 * 7 + x, 330 + Mod( Math.Ceiling( i / 3.0 - 1 ), 3 ) * 7 + y, 4, 4 );
			}
		}
		//[[ local dist = (pos-malp:GetPos()):Length() ... the blur of a lost signal (commented out in the Lua) ]]
	}
	// end
}
