using System;
using Wire.Gmod;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>lua/entities/nature_plant/cl_init.lua (the client part of NaturePlant).</summary>
public partial class NaturePlant
{
	// include('shared.lua')

	/// <summary>The file level of cl_init.lua: language.Add.</summary>
	public static void LoadClient()
	{
		language.Add( "nature_planet", "Plant" );
	}

	/// <summary>function ENT:DoNormalDraw(bDontDrawModel)</summary>
	public override void DoNormalDraw( bool bDontDrawModel = false )
	{
		double mode = GetNetworkedInt( "overlaymode" );
		if ( LocalPlayer().GetEyeTrace().Entity == this && Gmod.Gmod.EyePos().Distance( GetPos() ) < 256 && mode != 0 )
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
				if ( GetOOO() == 0 )
				{
					OverlayText = OverlayText + "This Plant needs water\n";
				}
				else
				{
					OverlayText = OverlayText + "This plant is healthy and has " + Lua.Num( GetNetworkedInt( "1" ) ) + " water left\n";
				}
				OverlayText = OverlayText + "Connected resources:\n";
				OverlayText = OverlayText + RD.GetProperResourceName( "carbon dioxide" ) + ": " + Lua.Num( RD.GetResourceAmount( this, "carbon dioxide" ).Amount ) + "\n";
				OverlayText = OverlayText + RD.GetProperResourceName( "water" ) + ": " + Lua.Num( RD.GetResourceAmount( this, "water" ).Amount ) + "\n";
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
				surface.SetFont( "Flavour" );
				surface.SetTextColor( 155, 155, 255, 255 );
				surface.SetTextPos( textStartPos + 15, TempY );
				if ( GetOOO() == 0 )
				{
					surface.DrawText( "This Plant needs water" );
				}
				else
				{
					surface.DrawText( "This plant is healthy and has " + Lua.Num( GetNetworkedInt( "1" ) ) + " water left" );
				}
				TempY = TempY + 70;
				var stringUsage = "";
				surface.SetFont( "Flavour" );
				surface.SetTextColor( 155, 155, 255, 255 );
				surface.SetTextPos( textStartPos + 15, TempY );
				stringUsage = stringUsage + "[" + RD.GetProperResourceName( "water" ) + ": " + Lua.Num( RD.GetResourceAmount( this, "water" ).Amount ) + "] ";
				surface.DrawText( stringUsage );
				TempY = TempY + 70;
				stringUsage = "";
				surface.SetFont( "Flavour" );
				surface.SetTextColor( 155, 155, 255, 255 );
				surface.SetTextPos( textStartPos + 15, TempY );
				stringUsage = stringUsage + "[" + RD.GetProperResourceName( "carbon dioxide" ) + ": " + Lua.Num( RD.GetResourceAmount( this, "carbon dioxide" ).Amount ) + "] ";
				surface.DrawText( stringUsage );
				TempY = TempY + 70;
				cam.End3D2D();
			}
		}
		else
		{
			if ( !bDontDrawModel ) DrawModel();
		}
	}
}
