using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>lua/entities/resource_node/cl_init.lua (the client part of ResourceNode).</summary>
public partial class ResourceNode
{
	// include('shared.lua')

	// ENT.RenderGroup = RENDERGROUP_BOTH
	public int RenderGroup = RENDERGROUP_BOTH;

	/// <summary>The file level of cl_init.lua: the two surface.CreateFont calls.</summary>
	public static void LoadClient()
	{
		surface.CreateFont( "ConflictText", new Dictionary<string, object?> { ["font"] = "Verdana", ["size"] = 60.0, ["weight"] = 600.0 } );
		surface.CreateFont( "Flavour", new Dictionary<string, object?> { ["font"] = "Verdana", ["size"] = 40.0, ["weight"] = 600.0 } );
	}

	static RdClient ClientRD() => (RdClient)CAF2.OfClient( GmodWorld.Current.Wire ).GetAddon( "Resource Distribution" )!;

	/// <summary>function ENT:Draw( bDontDrawModel )</summary>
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

	/// <summary>function ENT:DrawTranslucent( bDontDrawModel ) if ( bDontDrawModel ) then return end self:Draw() end</summary>
	public void DrawTranslucent( bool bDontDrawModel = false )
	{
		if ( bDontDrawModel ) return;
		Draw();
	}

	/// <summary>function ENT:DoNormalDraw( bDontDrawModel )</summary>
	public void DoNormalDraw( bool bDontDrawModel = false )
	{
		double mode = GetNetworkedInt( "overlaymode" );
		var RD_OverLay_Mode = RdClient.CurrentOrNull?.RD_OverLay_Mode;
		var RD_OverLay_Distance = RdClient.CurrentOrNull?.RD_OverLay_Distance;
		if ( RD_OverLay_Mode != null && mode != 0 ) // Don't enable it if disabled by default!
		{
			// if RD_OverLay_Mode.GetInt then
			var nr = math.Round( RD_OverLay_Mode.GetInt() );
			if ( nr >= 0 && nr <= 3 )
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
		if ( (Gmod.Gmod.EyePos().Distance( GetPos() ) < rd_overlay_dist && mode != 0) && ((mode != 1 && !GetModel().Contains( "s_small_res" )) || LocalPlayer().GetEyeTrace().Entity == this) )
		{
			var trace = LocalPlayer().GetEyeTrace();
			if ( !bDontDrawModel ) DrawModel();
			var RD = ClientRD();
			var netid = GetNetworkedInt( "netid" );
			var nettable = RD.GetNetTable( netid );

			var range = GetNetworkedInt( "range" );
			var playername = GetPlayerName();
			var nodename = GetNetworkedString( "rd_node_name" );
			if ( playername == "" )
			{
				playername = "World";
			}
			// 0 = no overlay
			// 1 = default overlaytext
			// 2 = new overlaytext

			if ( mode == 1 || GetModel().Contains( "s_small_res" ) )
			{
				var OverlayText = "";
				OverlayText = OverlayText + "Network " + Lua.Num( netid ) + "\n";
				if ( nodename != "" )
				{
					OverlayText = OverlayText + "Networkname " + nodename + "\n";
				}
				OverlayText = OverlayText + "Owner: " + playername + "\n";
				OverlayText = OverlayText + "Range: " + Lua.Num( range ) + "\n";
				if ( !nettable.exists )
				{
					OverlayText = OverlayText + "Loading network data...\n";
				}
				else
				{
					var cons = nettable.cons!;
					if ( cons.Count > 0 )
					{
						OverlayText = OverlayText + "Connected to networks: ";
						foreach ( var v in cons )
						{
							OverlayText = OverlayText + Lua.Num( v ) + " ";
						}
						OverlayText = OverlayText + "\n";
					}
					var resources = nettable.resources!;
					if ( resources.Count > 0 )
					{
						foreach ( var (k, v) in resources )
						{
							OverlayText = OverlayText + RD.GetProperResourceName( k ) + ": " + Lua.Num( v.value ) + "/" + Lua.Num( v.maxvalue ) + "\n";
						}
					}
					else
					{
						OverlayText = OverlayText + "No Resources Connected\n";
					}
				}
				AddWorldTip( EntIndex(), OverlayText, 0.5, GetPos(), this );
			}
			else
			{
				double TempY = 0;
				double mul_up = 10;
				double mul_ri = -16.5;
				double mul_fr = -12.5;
				if ( GetModel().Contains( "small_res" ) )
				{
					mul_up = 5.2;
				}
				else if ( GetModel().Contains( "medium_res" ) )
				{
					mul_up = 10.2;
				}
				else if ( GetModel().Contains( "large_res" ) )
				{
					mul_up = 15.2;
				}
				//local pos = self:GetPos() + (self:GetForward() ) + (self:GetUp() * 40 ) + (self:GetRight())
				var pos = GetPos() + (GetUp() * mul_up) + (GetRight() * mul_ri) + (GetForward() * mul_fr);
				/*local angle =  (LocalPlayer():GetPos() - trace.HitPos):Angle()
				angle.r = angle.r  + 90
				angle.y = angle.y + 90
				angle.p = 0*/

				var angle = GetAngles();

				double textStartPos = -375;

				cam.Start3D2D( pos, angle, 0.05 );

				surface.SetDrawColor( 0, 0, 0, 255 );
				surface.DrawRect( textStartPos, 0, 1250, 675 );

				surface.SetDrawColor( 155, 155, 155, 255 );
				surface.DrawRect( textStartPos, 0, -5, 675 );
				surface.DrawRect( textStartPos, 0, 1250, -5 );
				surface.DrawRect( textStartPos, 675, 1250, -5 );
				surface.DrawRect( textStartPos + 1250, 0, 5, 675 );

				TempY = TempY + 10;
				surface.SetFont( "ConflictText" );
				surface.SetTextColor( 255, 255, 255, 255 );
				surface.SetTextPos( textStartPos + 15, TempY );

				surface.DrawText( "Network " + Lua.Num( netid ) );
				TempY = TempY + 70;
				double extra = 70;
				if ( mode == 3 )
				{
					extra = 50;
				}
				surface.SetFont( "Flavour" );
				surface.SetTextColor( 200, 200, 255, 255 );
				surface.SetTextPos( textStartPos + 15, TempY );
				surface.DrawText( "Owner: " + playername );
				TempY = TempY + extra;

				if ( nodename != "" )
				{
					surface.SetFont( "Flavour" );
					surface.SetTextColor( 200, 200, 255, 255 );
					surface.SetTextPos( textStartPos + 15, TempY );
					surface.DrawText( "Nodename: " + nodename );
					TempY = TempY + extra;
				}
				surface.SetFont( "Flavour" );
				surface.SetTextColor( 200, 200, 255, 255 );
				surface.SetTextPos( textStartPos + 15, TempY );
				surface.DrawText( "Range: " + Lua.Num( range ) );
				TempY = TempY + extra;

				if ( !nettable.exists )
				{
					surface.SetFont( "Flavour" );
					surface.SetTextColor( 200, 200, 255, 255 );
					surface.SetTextPos( textStartPos + 15, TempY );
					surface.DrawText( "Loading data..." );
					TempY = TempY + extra;
				}
				else
				{
					// Print the used resources
					var stringUsage = "";
					var cons = nettable.cons!;
					if ( cons.Count > 0 )
					{
						var i = 0;
						surface.SetFont( "Flavour" );
						surface.SetTextColor( 200, 200, 255, 255 );
						foreach ( var v in cons )
						{
							stringUsage = stringUsage + Lua.Num( v ) + " ";
						}
						surface.SetTextPos( textStartPos + 15, TempY );
						surface.DrawText( "Connected to networks: " + stringUsage );
						TempY = TempY + extra;
					}
					stringUsage = "";
					var resources = nettable.resources!;
					if ( resources.Count > 0 )
					{
						var i = 0;
						surface.SetFont( "Flavour" );
						surface.SetTextColor( 200, 200, 255, 255 );
						surface.SetTextPos( textStartPos + 15, TempY );
						surface.DrawText( "Resources: " );
						TempY = TempY + extra;
						foreach ( var (k, v) in resources )
						{
							if ( mode == 3 )
							{
								surface.SetTextColor( 200, 200, 255, 255 );
								var amt = v.value / v.maxvalue; // amt = ... (a global in the Lua)
								surface.SetTextPos( textStartPos + 15, TempY );
								surface.DrawText( "   " + RD.GetProperResourceName( k ) );
								surface.DrawOutlinedRect( -20, TempY - 5, -2 * (textStartPos) + 20, 40 );
								surface.DrawRect( -20, TempY - 5, ((-2 * textStartPos) + 20) * amt, 40 );
								TempY = TempY + 50;
								var (value, h) = surface.GetTextSize( Lua.Num( v.value ) );
								if ( amt < 0.5 )
								{
									surface.SetTextColor( 200, 200, 255, 255 );
									surface.SetTextPos( -2 * (textStartPos) * amt - 5, TempY - 15 - h );
									surface.DrawText( Lua.Num( v.value ) );
								}
								else
								{
									surface.SetTextColor( 0, 0, 0, 255 );
									surface.SetTextPos( -2 * (textStartPos) * amt - 15 - value, TempY - 15 - h );
									surface.DrawText( Lua.Num( v.value ) );
								}
							}
							else
							{
								stringUsage = stringUsage + "[" + RD.GetProperResourceName( k ) + ": " + Lua.Num( v.value ) + "/" + Lua.Num( v.maxvalue ) + "] ";
								i = i + 1;
								if ( i == 3 )
								{
									surface.SetTextPos( textStartPos + 15, TempY );
									surface.DrawText( "   " + stringUsage );
									TempY = TempY + 70;
									stringUsage = "";
									i = 0;
								}
							}
						}
						if ( mode != 3 )
						{
							surface.SetTextPos( textStartPos + 15, TempY );
							surface.DrawText( "   " + stringUsage );
							TempY = TempY + 70;
						}
					}
					else
					{
						surface.SetFont( "Flavour" );
						surface.SetTextColor( 200, 200, 255, 255 );
						surface.SetTextPos( textStartPos + 15, TempY );
						surface.DrawText( "No resources connected" );
						TempY = TempY + 70;
					}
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
