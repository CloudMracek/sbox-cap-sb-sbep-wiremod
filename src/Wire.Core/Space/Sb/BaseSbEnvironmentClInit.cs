using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space;

/// <summary>lua/entities/base_sb_environment/cl_init.lua (the client part of BaseSbEnvironment).</summary>
public partial class BaseSbEnvironment
{
	// include('shared.lua')

	// ENT.RenderGroup = RENDERGROUP_BOTH
	public int RenderGroup = RENDERGROUP_BOTH;

	// local OOO = {} OOO[0] = "Off" OOO[1] = "On" OOO[2] = "Overdrive"
	static readonly Dictionary<int, string> OOO = new() { [0] = "Off", [1] = "On", [2] = "Overdrive" };

	/// <summary>function ENT:Draw(bDontDrawModel)</summary>
	public virtual void Draw( bool bDontDrawModel )
	{
		DoNormalDraw();
		//draw beams by MadDog
		// if CAF then local RD = CAF.GetAddon("Resource Distribution") if RD then RD.Beam_Render(self) end end
		var RD = CAF2.OfClient( World.Wire ).GetAddon( "Resource Distribution" ) as RdClient;
		if ( RD != null )
		{
			RD.Beam_Render( this );
		}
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

	static string Res( RdClient RD, Entity self, string k ) =>
		RD.GetProperResourceName( k ) + ": " + Lua.Num( RD.GetResourceAmount( self, k ).Amount ) + "/" + Lua.Num( RD.GetNetworkCapacity( self, k ).Amount );

	/// <summary>function ENT:DoNormalDraw(bDontDrawModel)</summary>
	public void DoNormalDraw( bool bDontDrawModel = false )
	{
		RdClient? RD = null;
		// if CAF then RD = CAF.GetAddon("Resource Distribution") end
		RD = CAF2.OfClient( World.Wire ).GetAddon( "Resource Distribution" ) as RdClient;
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
		if ( RD != null && (LocalPlayer().GetEyeTrace().Entity == this && Gmod.Gmod.EyePos().Distance( GetPos() ) < rd_overlay_dist && mode != 0) )
		{
			//overlaysettings
			var OverlaySettings = (Dictionary<string, object?>)list.Get( "LSEntOverlayText" )[GetClass()]!;
			var HasOOO = OverlaySettings.GetValueOrDefault( "HasOOO" ) is bool b ? b : OverlaySettings.GetValueOrDefault( "HasOOO" ) != null;
			var num = OverlaySettings.GetValueOrDefault( "num" ) as double? ?? 0;
			var strings = OverlaySettings.GetValueOrDefault( "strings" );
			var resnames = OverlaySettings.GetValueOrDefault( "resnames" ) as List<object?>;
			//End overlaysettings
			var trace = LocalPlayer().GetEyeTrace();
			if ( !bDontDrawModel ) DrawModel();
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
				if ( HasOOO )
				{
					var runmode = "UnKnown";
					if ( GetOOO() >= 0 && GetOOO() <= 2 )
					{
						runmode = OOO[GetOOO()];
					}
					OverlayText = OverlayText + "Mode: " + runmode + "\n";
				}

				var resources = nettable.resources!;
				if ( num == -1 )
				{
					if ( resources.Count > 0 )
					{
						foreach ( var (k, v) in resources )
						{
							OverlayText = OverlayText + Res( RD, this, k ) + "\n";
						}
					}
					else
					{
						OverlayText = OverlayText + "No Resources Connected\n";
					}
				}
				else
				{
					if ( resnames != null && resnames.Count > 0 )
					{
						foreach ( string k in resnames )
						{
							OverlayText = OverlayText + Res( RD, this, k ) + "\n";
						}
					}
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

				// Print the used resources
				var stringUsage = "";
				var resources = nettable.resources!;
				if ( resources.Count > 0 )
				{
					var i = 0;
					surface.SetFont( "Flavour" );
					surface.SetTextColor( 155, 155, 255, 255 );
					surface.SetTextPos( textStartPos + 15, TempY );
					surface.DrawText( "Resources: " );
					TempY = TempY + 70;
					if ( num == -1 )
					{
						foreach ( var (k, v) in resources )
						{
							stringUsage = stringUsage + "[" + Res( RD, this, k ) + "] ";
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
					else
					{
						if ( resnames != null && resnames.Count > 0 )
						{
							foreach ( string k in resnames )
							{
								stringUsage = stringUsage + "[" + Res( RD, this, k ) + "] ";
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
					}
					surface.SetTextPos( textStartPos + 15, TempY );
					surface.DrawText( "   " + stringUsage );
					TempY = TempY + 70;
				}
				else
				{
					surface.SetFont( "Flavour" );
					surface.SetTextColor( 155, 155, 255, 255 );
					surface.SetTextPos( textStartPos + 15, TempY );
					surface.DrawText( "No resources connected" );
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

	/// <summary>
	/// if Wire_UpdateRenderBounds then function ENT:Think() Wire_UpdateRenderBounds(self) self:NextThink(CurTime() + 3) end end: only defined while the
	/// client wirelib global is set (a gap), so the engine layer's client think calls this when it is.
	/// </summary>
	public void ThinkClient()
	{
		if ( Wire_UpdateRenderBounds == null ) return;
		Wire_UpdateRenderBounds( this );
		NextThink( CurTime() + 3 );
	}
}
