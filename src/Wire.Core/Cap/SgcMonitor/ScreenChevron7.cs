#pragma warning disable CS0162 // the CLIENT / SERVER of the shim keep the "if SERVER then ... else ... end" blocks of the Lua; the world decides which half runs
using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.SgcMonitor;

/// <summary>lua/entities/sgc_monitor/screens/chevron7.lua: the "7 Chevron" screen (ID 6), the server and the client half in one class.</summary>
public sealed class ScreenChevron7 : SgcMonitorScreen
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	/// <summary>The file body at include: the hook, then the screen table.</summary>
	public static ScreenChevron7 Include()
	{
		hook.Add( "SetupPlayerVisibility", "ScreenPVSChecks", a =>
		{
			var ply = (Entity)a[0]!;
			// GAP: the Lua asks for "gmod_sg_monitor" (the class of the old addon), so no entity of "sgc_monitor" is ever found; kept as it is
			foreach ( var ent in ents.FindByClass( "gmod_sg_monitor" ) )
			{
				if ( SgcServerLink.Bool( ent, "On" ) && SgcServerLink.Num( ent, "Screen" ) == 6 && IsValid( SgcServerLink.Ent( ent, "Server" ) ) && IsValid( SgcServerLink.Ent( SgcServerLink.Ent( ent, "Server" )!, "LockedGate" ) ) && ply.TestPVS( ent ) )
				{
					ply.World.PvsOrigins.Add( SgcServerLink.Ent( SgcServerLink.Ent( ent, "Server" )!, "LockedGate" )!.GetPos() ); // AddOriginToPVS(ent.Server.LockedGate:GetPos())
				}
			}
			return null;
		} );
		return new ScreenChevron7();
	}

	public ScreenChevron7() { Name = "7 Chevron"; ID = 6; }

	// if SERVER then
	public bool Move;
	public double BoxTimer;

	public override void Initialize( bool reinit = false )
	{
		if ( SERVER )
		{
			Move = false;
		}
		else
		{
		}
	}

	public override bool Trigger( bool curr, int key, bool value )
	{
		if ( !curr ) return false;
		var server = Entity.Server;
		if ( key == StarGate.KeysConst[KEY_ENTER] && value && IsValid( server ) && IsValid( SgcServerLink.Ent( server!, "LockedGate" ) ) )
		{
			var gate = SgcServerLink.Ent( server!, "LockedGate" )!;
			Move = !Move;
			gate["RingSpeed"] = 0.0;
			BoxTimer = CurTime();
			//self.Server.LockedGate:ActivateRing(self.Move,false)
			SgcServerLink.Call( gate, "ActivateRing", Move, Move );
		}
		return false;
	}

	// else
	static readonly int MainFrame = surface.GetTextureID( "glebqip/chevron7_screen/mainframe" );

	static readonly WireColor Red = Color( 239, 0, 0 );
	const string SEQ = "l/-\\";

	public override void Draw( WireColor MainColor, WireColor SecondColor, WireColor ChevBoxesColor )
	{
		//local x, y = self:GetPos()
		var gate = GetServerEntity( "Gate" );
		if ( GetServerBool( "Connected", false ) && IsValid( gate ) )
		{
			render.RenderView( new RenderViewTable
			{
				origin = gate!.LocalToWorld( new Vec3( 26, 0, 120 ) ), // change to your liking
				angles = gate.LocalToWorldAngles( new Ang( 0, 180, 20 ) ), // change to your liking
				x = 1,
				y = 1,
				w = 510,
				h = 382,
				fov = 70,
				drawviewmodel = false
			} );
		}
		else
		{
			draw.SimpleText( "OFFLINE", "Marlett_61", 247, 190, Color( 200, 0, 0, Math.Abs( Math.Sin( CurTime() * Math.PI / 2 ) ) * 255 ), TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
		}

		surface.SetAlphaMultiplier( 0.6 );
		surface.SetDrawColor( MainColor );
		surface.SetTexture( MainFrame );
		surface.DrawTexturedRectRotated( 256, 192, 512, 512, 0 );
		if ( GetServerBool( "RingRotation", false ) )
		{
			surface.SetAlphaMultiplier( 1 );
			//draw.SimpleText("ROTATING"..string.rep(".",CurTime()%0.5*6+0.5), "Marlett_40", 38, 344, Color(0,0,0), TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER)
			draw.SimpleText( "ROTATING", "Marlett_40", 38, 344, Color( 0, 0, 0 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
			surface.SetDrawColor( 0, 0, 0, 255 );
			var anim = Math.Ceiling( Mod( CurTime(), 0.5 ) * 8 );
			if ( !GetServerBool( "RingDir", false ) )
			{
				anim = 5 - anim;
			}
			if ( anim != 4 )
			{
				SgcDraw.DrawTLine( 218 + 3, 344 + Math.Max( -1, 2 - anim ) * 12, 232 + 3, 344 - Math.Max( -1, 2 - anim ) * 12, 4 ); //225
			}
			else
			{
				SgcDraw.DrawTLine( 225 + 3, 344 - 12, 225 + 3, 344 + 12, 4 ); //225
			}
			//draw.SimpleText(SEQ[math.ceil(CurTime()%0.5*8)], "Marlett_40", 215, 344, Color(0,0,0), TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER)
		}

	}

	// the client Think: if not curr then return end (the server Think is empty)
	public override void Think( bool curr, double dT = 0 )
	{
		if ( SERVER ) return;
		if ( !curr ) return;
	}
	// end
}
