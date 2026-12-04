using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>lua/entities/other_probe/cl_init.lua (the client part of OtherProbe).</summary>
public partial class OtherProbe
{
	// include('shared.lua')

	// local OOO = {} OOO[0] = "Off" OOO[1] = "On" OOO[2] = "Overdrive"
	static readonly Dictionary<int, string> OOO = new() { [0] = "Off", [1] = "On", [2] = "Overdrive" };

	/// <summary>The file level of cl_init.lua: language.Add.</summary>
	public static void LoadClient()
	{
		language.Add( "other_probe", "Environment Probe" );
	}

	/// <summary>The global HasOOO of the 3D2D branch: never assigned in this file (nil), so the "Mode:" block is skipped.</summary>
	static readonly object? HasOOO = null;

	/// <summary>function ENT:DoNormalDraw(bDontDrawModel)</summary>
	public override void DoNormalDraw( bool bDontDrawModel = false )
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
			var trace = LocalPlayer().GetEyeTrace();
			if ( !bDontDrawModel ) DrawModel();
			var RD = (RdClient)CAF2.OfClient( World.Wire ).GetAddon( "Resource Distribution" )!;
			var nettable = RD.GetEntityTable( this );
			if ( !nettable.exists ) return; // if table.Count(nettable) <= 0 then return end
			var playername = GetPlayerName();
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
				if ( nettable.network == 0 )
				{
					OverlayText = OverlayText + "Not connected to a network\n";
				}
				else
				{
					OverlayText = OverlayText + "Network " + Lua.Num( nettable.network ) + "\n";
				}
				OverlayText = OverlayText + "Owner: " + playername + "\n";
				var runmode = "UnKnown";
				if ( GetOOO() >= 0 && GetOOO() <= 2 )
				{
					runmode = OOO[GetOOO()];
				}
				OverlayText = OverlayText + "Mode: " + runmode + "\n";
				OverlayText = OverlayText + RD.GetProperResourceName( "energy" ) + ": " + Lua.Num( RD.GetResourceAmount( this, "energy" ).Amount ) + "/" + Lua.Num( RD.GetNetworkCapacity( this, "energy" ).Amount ) + "\n";
				if ( GetOOO() == 1 )
				{
					OverlayText = OverlayText + "Environment Info:\n";
					OverlayText = OverlayText + "Name:" + GetNetworkedString( "8" ) + "\n";
					OverlayText = OverlayText + "O2 Level: " + StringFormatG( GetNetworkedInt( "1" ) ) + "%" + "\n";
					OverlayText = OverlayText + "CO2 Level: " + StringFormatG( GetNetworkedInt( "2" ) ) + "%" + "\n";
					OverlayText = OverlayText + "Nitrogen Level: " + StringFormatG( GetNetworkedInt( "3" ) ) + "%" + "\n";
					OverlayText = OverlayText + "Hydrogen Level: " + StringFormatG( GetNetworkedInt( "4" ) ) + "%" + "\n";
					OverlayText = OverlayText + "Vacuum: " + StringFormatG( GetNetworkedInt( "9" ) ) + "%" + "\n";
					OverlayText = OverlayText + "Pressure: " + Lua.Num( GetNetworkedInt( "5" ) ) + "\n";
					OverlayText = OverlayText + "Temperature: " + Lua.Num( GetNetworkedInt( "6" ) ) + "\n";
					OverlayText = OverlayText + "Gravity: " + Lua.Num( GetNetworkedInt( "7" ) ) + "\n";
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
				if ( nettable.network == 0 )
				{
					surface.DrawText( "Not connected to a network" );
				}
				else
				{
					surface.DrawText( "Network " + Lua.Num( nettable.network ) );
				}
				TempY = TempY + 70;

				if ( HasOOO != null )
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

				// Print the used resources
				var stringUsage = "";
				surface.SetFont( "Flavour" );
				surface.SetTextColor( 155, 155, 255, 255 );
				surface.SetTextPos( textStartPos + 15, TempY );
				stringUsage = stringUsage + "[" + RD.GetProperResourceName( "energy" ) + ": " + Lua.Num( RD.GetResourceAmount( this, "energy" ).Amount ) + "/" + Lua.Num( RD.GetNetworkCapacity( this, "energy" ).Amount ) + "] ";
				surface.DrawText( "Resources: " + stringUsage );
				TempY = TempY + 70;
				surface.SetFont( "Flavour" );
				surface.SetTextColor( 155, 155, 255, 255 );
				surface.SetTextPos( textStartPos + 15, TempY );
				surface.DrawText( "Name: " + GetNetworkedString( "8" ) );
				surface.SetFont( "Flavour" );
				surface.SetTextColor( 155, 155, 255, 255 );
				surface.SetTextPos( textStartPos + 15, TempY );
				surface.DrawText( "O2 Level: " + StringFormatG( GetNetworkedInt( "1" ) ) + "%" );
				TempY = TempY + 70;
				surface.SetFont( "Flavour" );
				surface.SetTextColor( 155, 155, 255, 255 );
				surface.SetTextPos( textStartPos + 15, TempY );
				surface.DrawText( "CO2 Level: " + StringFormatG( GetNetworkedInt( "2" ) ) + "%" );
				TempY = TempY + 70;
				surface.SetFont( "Flavour" );
				surface.SetTextColor( 155, 155, 255, 255 );
				surface.SetTextPos( textStartPos + 15, TempY );
				surface.DrawText( "Nitrogen Level: " + StringFormatG( GetNetworkedInt( "3" ) ) + "%" );
				TempY = TempY + 70;
				surface.SetFont( "Flavour" );
				surface.SetTextColor( 155, 155, 255, 255 );
				surface.SetTextPos( textStartPos + 15, TempY );
				surface.DrawText( "Hydrogen Level: " + StringFormatG( GetNetworkedInt( "4" ) ) + "%" );
				TempY = TempY + 70;
				surface.SetFont( "Flavour" );
				surface.SetTextColor( 155, 155, 255, 255 );
				surface.SetTextPos( textStartPos + 15, TempY );
				surface.DrawText( "'Empty' air Level: " + StringFormatG( GetNetworkedInt( "9" ) ) + "%" );
				TempY = TempY + 70;
				surface.SetFont( "Flavour" );
				surface.SetTextColor( 155, 155, 255, 255 );
				surface.SetTextPos( textStartPos + 15, TempY );
				surface.DrawText( "Pressure: " + Lua.Num( GetNetworkedInt( "5" ) ) );
				TempY = TempY + 70;
				surface.SetFont( "Flavour" );
				surface.SetTextColor( 155, 155, 255, 255 );
				surface.SetTextPos( textStartPos + 15, TempY );
				surface.DrawText( "Temperature: " + Lua.Num( GetNetworkedInt( "6" ) ) );
				TempY = TempY + 70;
				surface.SetFont( "Flavour" );
				surface.SetTextColor( 155, 155, 255, 255 );
				surface.SetTextPos( textStartPos + 15, TempY );
				surface.DrawText( "Gravity: " + Lua.Num( GetNetworkedInt( "7" ) ) );
				TempY = TempY + 70;
				//Stop rendering
				cam.End3D2D();
			}
		}
		else
		{
			if ( !bDontDrawModel ) DrawModel();
		}
	}
}
