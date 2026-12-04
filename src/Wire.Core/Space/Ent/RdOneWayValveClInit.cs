using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>lua/entities/rd_one_way_valve/cl_init.lua (the client part of RdOneWayValve).</summary>
public partial class RdOneWayValve
{
	// include('shared.lua')

	// ENT.RenderGroup = RENDERGROUP_BOTH
	public int RenderGroup = RENDERGROUP_BOTH;

	// local OOO = {} OOO[0] = "Closed" OOO[1] = "Open"
	static readonly Dictionary<int, string> OOO = new() { [0] = "Closed", [1] = "Open" };

	static RdClient ClientRD() => (RdClient)CAF2.OfClient( GmodWorld.Current.Wire ).GetAddon( "Resource Distribution" )!;

	/// <summary>function ENT:Draw(bDontDrawModel)</summary>
	public void Draw( bool bDontDrawModel )
	{
		DoNormalDraw();

		//draw beams by MadDog
		ClientRD().Beam_Render( this );

		if ( Wire_Render != null )
		{
			Wire_Render( this );
		}
	}
	public override void Draw() => Draw( false );

	/// <summary>function ENT:DrawTranslucent(bDontDrawModel) if (bDontDrawModel) then return end self:Draw() end</summary>
	public void DrawTranslucent( bool bDontDrawModel = false )
	{
		if ( bDontDrawModel ) return;
		Draw();
	}

	/// <summary>function ENT:GetOOO() return self:GetNetworkedInt("OOO") or 0 end</summary>
	public int GetOOO() => GetNetworkedInt( "OOO" );

	/// <summary>function ENT:DoNormalDraw(bDontDrawModel)</summary>
	public void DoNormalDraw( bool bDontDrawModel = false )
	{
		double mode = GetNetworkedInt( "overlaymode" );
		var RD_OverLay_Mode = RdClient.CurrentOrNull?.RD_OverLay_Mode;
		var RD_OverLay_Distance = RdClient.CurrentOrNull?.RD_OverLay_Distance;
		if ( RD_OverLay_Mode != null && mode != 0 ) // Don't enable it if disabled by default!
		{
			// if RD_OverLay_Mode.GetInt then
			var nr = math.Round( RD_OverLay_Mode.GetInt() );
			if ( nr >= 0 && nr <= 2 )
			{
				mode = nr;
			}
		}
		double rd_overlay_dist = 512;
		if ( RD_OverLay_Distance != null )
		{
			// if RD_OverLay_Distance.GetInt then
			var nr = RD_OverLay_Distance.GetInt();
			if ( nr >= 256 )
			{
				rd_overlay_dist = nr;
			}
		}
		if ( LocalPlayer().GetEyeTrace().Entity == this && Gmod.Gmod.EyePos().Distance( GetPos() ) < rd_overlay_dist && mode != 0 )
		{
			var HasOOO = true;
			var trace = LocalPlayer().GetEyeTrace();
			if ( !bDontDrawModel ) DrawModel();
			var playername = GetPlayerName();
			var netid = GetNetworkedInt( "netid1" );
			var netid2 = GetNetworkedInt( "netid2" );
			if ( playername == "" )
			{
				playername = "World";
			}
			// 0 = no overlay!
			// 1 = default overlaytext
			// 2 = new overlaytext

			if ( mode != 2 )
			{
				var OverlayText = "";
				OverlayText = OverlayText + PrintName + "\n";
				if ( netid == 0 )
				{
					OverlayText = OverlayText + "Not connected to a Resource Node\n";
				}
				else
				{
					OverlayText = OverlayText + "Connected to Resource Node " + Lua.Num( netid ) + "\n";
				}
				if ( netid2 == 0 )
				{
					OverlayText = OverlayText + "Not connected to a 2nd Resource Node\n";
				}
				else
				{
					OverlayText = OverlayText + "Connected to Resource Node " + Lua.Num( netid2 ) + "\n";
				}
				OverlayText = OverlayText + "Owner: " + playername + "\n";
				if ( HasOOO )
				{
					var runmode = "UnKnown";
					if ( GetOOO() >= 0 && GetOOO() <= 2 )
					{
						runmode = OOO[GetOOO()];
					}
					OverlayText = OverlayText + "Mode: " + runmode + "\n";
				}
				AddWorldTip( EntIndex(), OverlayText, 0.5, GetPos(), this );
			}
			else
			{
				var rot = new Vec3( 0, 0, 90 );
				double TempY = 0;

				//local pos = self:GetPos() + (self:GetForward() ) + (self:GetUp() * 40 ) + (self:GetRight())
				var pos = GetPos() + (GetUp() * (BoundingRadius() + 10));
				var angle = (LocalPlayer().GetPos() - trace.HitPos).Angle();
				angle = angle with { R = angle.R + 90 };
				angle = angle with { Y = angle.Y + 90 };
				angle = angle with { P = 0 };

				double textStartPos = -375;

				cam.Start3D2D( pos, angle, 0.03 );

				surface.SetDrawColor( 0, 0, 0, 125 );
				surface.DrawRect( textStartPos, 0, 1250, 500 );

				surface.SetDrawColor( 155, 155, 155, 255 );
				surface.DrawRect( textStartPos, 0, -5, 500 );
				surface.DrawRect( textStartPos, 0, 1250, -5 );
				surface.DrawRect( textStartPos, 500, 1250, -5 );
				surface.DrawRect( textStartPos + 1250, 0, 5, 500 );

				TempY = TempY + 10;
				surface.SetFont( "ConflictText" );
				surface.SetTextColor( 255, 255, 255, 255 );
				surface.SetTextPos( textStartPos + 15, TempY );
				surface.DrawText( PrintName );
				TempY = TempY + 70;

				surface.SetFont( "Flavour" );
				surface.SetTextColor( 155, 155, 255, 255 );
				surface.SetTextPos( textStartPos + 15, TempY );
				surface.DrawText( "Owner: " + playername );
				TempY = TempY + 70;

				surface.SetFont( "Flavour" );
				surface.SetTextColor( 155, 155, 255, 255 );
				surface.SetTextPos( textStartPos + 15, TempY );
				if ( netid == 0 )
				{
					surface.DrawText( "Not connected to a Resource Node" );
				}
				else
				{
					surface.DrawText( "Connected to Resource Node " + Lua.Num( netid ) );
				}
				TempY = TempY + 70;
				surface.SetFont( "Flavour" );
				surface.SetTextColor( 155, 155, 255, 255 );
				surface.SetTextPos( textStartPos + 15, TempY );
				if ( netid2 == 0 )
				{
					surface.DrawText( "Not connected to a 2nd Resource Node" );
				}
				else
				{
					surface.DrawText( "Connected to Resource Node " + Lua.Num( netid2 ) );
				}
				TempY = TempY + 70;

				if ( HasOOO )
				{
					var runmode = "UnKnown";
					if ( GetOOO() >= 0 && GetOOO() <= 2 )
					{
						runmode = OOO[GetOOO()];
					}
					surface.SetFont( "Flavour" );
					surface.SetTextColor( 155, 155, 255, 255 );
					surface.SetTextPos( textStartPos + 15, TempY );
					surface.DrawText( "Mode: " + runmode );
					TempY = TempY + 70;
				}
				//Stop rendering
				cam.End3D2D();
			}
		}
		else
		{
			if ( !bDontDrawModel ) DrawModel();
		}
	}

	/// <summary>if Wire_UpdateRenderBounds then function ENT:Think() ... end end: defined only while the client wirelib global is set (a gap).</summary>
	public void ThinkClient()
	{
		if ( Wire_UpdateRenderBounds == null ) return;
		Wire_UpdateRenderBounds( this );
		NextThink( CurTime() + 3 );
	}
}
