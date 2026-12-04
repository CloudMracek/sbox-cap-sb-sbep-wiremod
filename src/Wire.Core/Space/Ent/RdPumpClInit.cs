using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>lua/entities/rd_pump/cl_init.lua (the client part of RdPump).</summary>
public partial class RdPump
{
	// include('shared.lua')

	// ENT.RenderGroup = RENDERGROUP_BOTH
	public int RenderGroup = RENDERGROUP_BOTH;

	// local OOO = {} OOO[0] = "Off" OOO[1] = "On" OOO[2] = "Overdrive"
	static readonly Dictionary<int, string> OOO = new() { [0] = "Off", [1] = "On", [2] = "Overdrive" };

	// local MainFrames = {}
	static readonly Dictionary<int, Panel> MainFrames = new();

	/// <summary>self.ConnectedPump of the client (nil until the overlay reads the networked int).</summary>
	public double? ConnectedPump;

	/// <summary>The file level of cl_init.lua: the two usermessage.Hook calls.</summary>
	public static void LoadClient()
	{
		usermessage.Hook( "RD_Open_Pump_Menu", OpenMenu );
		usermessage.Hook( "RD_Add_ResourceRate_to_Pump", AddResource );
	}

	/// <summary>function ENT:Initialize( ) self.ResourcesToSend = {} self.ConnectedPump = nil end (the client's; the server's is Initialize in RdPump.cs).</summary>
	public void InitializeClient()
	{
		ResourcesToSend = new();
		ConnectedPump = null;
	}

	static RdClient ClientRD() => (RdClient)CAF2.OfClient( GmodWorld.Current.Wire ).GetAddon( "Resource Distribution" )!;

	static List<Entity> GetPumps( Entity? ent, double? range )
	{
		if ( ent == null || !IsValid( ent ) || range == null || range < 1 ) return new List<Entity>();
		var pumps = new List<Entity>();
		foreach ( var v in ents.FindInSphere( ent.GetPos(), range.Value ) )
		{
			if ( v != null && IsValid( v ) && Truthy( v["IsPump"] ) && v != ent )
			{
				pumps.Add( v );
			}
		}
		return pumps;
	}

	static void OpenMenu( UserMessage um )
	{
		var ent = um.ReadEntity();
		if ( ent == null ) return;
		var pump = (RdPump)ent;
		if ( MainFrames.TryGetValue( ent.EntIndex(), out var old ) && old.IsActive() && old.IsVisible() ) old.Close();
		var MainFrame = vgui.Create( "DFrame" );
		MainFrames[ent.EntIndex()] = MainFrame;
		MainFrame.SetDeleteOnClose();
		MainFrame.SetDraggable( false );
		MainFrame.SetTitle( "Pump " + Lua.Num( ent.EntIndex() ) + " Control Panel" );
		MainFrame.SetSize( 600, 350 );
		MainFrame.Center();

		Panel? SelectedNode = null;
		var LeftTree = vgui.Create( "DTree", MainFrame );
		LeftTree.SetSize( 180, 300 );
		LeftTree.SetPos( 20, 25 );
		LeftTree.SetShowIcons( false );

		var RLabel = vgui.Create( "DLabel", MainFrame );
		RLabel.SetPos( 400, 25 );
		RLabel.SetSize( 140, 30 );
		RLabel.SetText( "Pumps in range" );

		var RightTree = vgui.Create( "DTree", MainFrame );
		RightTree.SetSize( 180, 265 );
		RightTree.SetPos( 400, 60 );
		RightTree.SetShowIcons( false );

		var RightPanel = vgui.Create( "DPanel", MainFrame );
		RightPanel.SetSize( 180, 250 );
		RightPanel.SetPos( 210, 25 );

		var NameText = vgui.Create( "DTextEntry", RightPanel );
		NameText.SetPos( 20, 25 );
		NameText.SetSize( 120, 20 );
		NameText.AllowInput( true );
		NameText.SetValue( ent.GetNetworkedString( "name" ) );

		var nameButton = vgui.Create( "DImageButton", RightPanel );
		nameButton.SetImage( "icon16/folder_go.png" );
		nameButton.SetPos( 140, 25 );
		nameButton.SetSize( 20, 20 );
		nameButton.SetToolTip( "Update Pump Name" );
		nameButton.DoClick = _ =>
		{
			RunConsoleCommand( "SetPumpName", Lua.Num( ent.EntIndex() ), NameText.GetValueString() );
		};

		var NumSlider = vgui.Create( "DNumSlider", RightPanel );
		NumSlider.SetPos( 20, 60 );
		NumSlider.SetSize( 140, 30 );
		NumSlider.SetMin( 0 );
		NumSlider.SetMax( 256 );
		NumSlider.SetDecimals( 0 );

		var RButton = vgui.Create( "DButton", RightPanel );
		RButton.SetPos( 20, 95 );
		RButton.SetSize( 140, 30 );
		RButton.SetDisabled( true );
		RButton.SetText( "Update Amount" );
		RButton.DoClick = self =>
		{
			if ( SelectedNode != null )
			{
				RunConsoleCommand( "SetResourceAmount", Lua.Num( ent.EntIndex() ), (string)SelectedNode["res"]!, Lua.Num( NumSlider.GetValue() ) );
				pump.ResourcesToSend[(string)SelectedNode["res"]!] = NumSlider.GetValue(); // tonumber(NumSlider:GetValue())
			}
		};

		var RLabel2 = vgui.Create( "DLabel", RightPanel );
		RLabel2.SetPos( 20, 130 );
		RLabel2.SetSize( 70, 30 );
		RLabel2.SetText( "Pump: " );

		var RText2 = vgui.Create( "DTextEntry", RightPanel );
		RText2.SetPos( 90, 130 );
		RText2.SetSize( 70, 30 );
		RText2.AllowInput( false );
		RText2.SetValue( "" );

		var pumps = GetPumps( ent, 768 );
		if ( pumps != null && pumps.Count > 0 )
		{
			foreach ( var v in pumps )
			{
				var title = v.GetNetworkedString( "name" );
				var node = RightTree.AddNode( title );
				node["index"] = (double)v.EntIndex();
				node.DoClick = self =>
				{
					RText2.SetValue( Lua.Num( (double)self["index"]! ) );
				};
			}
		}

		var RButton2 = vgui.Create( "DButton", RightPanel );
		RButton2.SetPos( 20, 165 );
		RButton2.SetSize( 140, 30 );
		RButton2.SetText( "Connect Pumps" );
		RButton2.DoClick = self =>
		{
			if ( RText2.GetValueString() != "" )
			{
				RunConsoleCommand( "LinkToPump", Lua.Num( ent.EntIndex() ), RText2.GetValueString() );
			}
		};

		var RButton3 = vgui.Create( "DButton", RightPanel );
		RButton3.SetPos( 20, 200 );
		RButton3.SetSize( 140, 30 );
		RButton3.SetText( "Disconnect Pump" );
		RButton3.DoClick = self =>
		{
			if ( pump.ConnectedPump != null )
			{
				RunConsoleCommand( "UnlinkPump", Lua.Num( ent.EntIndex() ) );
			}
		};

		var button = vgui.Create( "DButton", MainFrame );
		button.SetPos( 210, 290 );
		button.SetSize( 180, 30 );
		var on = pump.GetOOO() == 1;
		var txt = on ? "Turn off" : "Turn on";
		button.SetText( txt );
		button["turnOff"] = on;
		button.DoClick = self =>
		{
			if ( !IsValid( ent ) ) { MainFrame.Close(); return; }

			if ( (bool)self["turnOff"]! )
			{
				RunConsoleCommand( "PumpTurnOff", Lua.Num( ent.EntIndex() ) );
			}
			else
			{
				RunConsoleCommand( "PumpTurnOn", Lua.Num( ent.EntIndex() ) );
			}
		};
		button.Think = self =>
		{
			if ( !IsValid( ent ) ) { MainFrame.Close(); return; }

			self["turnOff"] = pump.GetOOO() == 1;

			if ( (bool)self["turnOff"]! )
			{
				self.SetText( "Turn off" );
			}
			else
			{
				self.SetText( "Turn on" );
			}
		};
		MainFrame.Think = self =>
		{
			if ( !IsValid( ent ) ) { self.Close(); return; }
			// GAP: DFrame.Think(self) is the Derma base think (drag and focus); the engine layer's panel does it.
		};
		var netid = ent.GetNetworkedInt( "netid" );
		var nettable = ClientRD().GetNetTable( netid );
		if ( nettable != null && nettable.exists && nettable.resources != null && nettable.resources.Count > 0 )
		{
			foreach ( var (k, v) in nettable.resources )
			{
				var title = k;
				var node = LeftTree.AddNode( title );
				node["res"] = k;
				node.DoClick = self =>
				{
					SelectedNode = self;
					if ( pump.ResourcesToSend.TryGetValue( (string)self["res"]!, out var sent ) )
					{
						NumSlider.SetValue( sent );
					}
					else
					{
						NumSlider.SetValue( 0.0 );
					}
					RButton.SetDisabled( false );
				};
			}
		}
		MainFrame.MakePopup();
	}

	static void AddResource( UserMessage um )
	{
		var ent = um.ReadEntity();
		var res = um.ReadString();
		var val = um.ReadShort();
		if ( ent == null || !Truthy( ent["IsPump"] ) ) return;
		((RdPump)ent).ResourcesToSend[res] = val;
	}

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

	/// <summary>function ENT:GetOOO() return self:GetNetworkedInt("OOO") or 0 end</summary>
	public int GetOOO() => GetNetworkedInt( "OOO" );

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
			//overlaysettings
			ConnectedPump = GetNetworkedInt( "connectedpump" );
			var OverlaySettings = (Dictionary<string, object?>)list.Get( "LSEntOverlayText" )[GetClass()]!;
			var HasOOO = Truthy( OverlaySettings.GetValueOrDefault( "HasOOO" ) );
			//End overlaysettings
			var trace = LocalPlayer().GetEyeTrace();
			if ( !bDontDrawModel ) DrawModel();
			var netid = GetNetworkedInt( "netid" );
			var playername = GetPlayerName();
			if ( playername == "" )
			{
				playername = "World";
			}
			// 0 = no overlay!
			// 1 = default overlaytext
			// 2 = new overlaytext
			var RD = ClientRD();

			if ( mode != 2 )
			{
				var OverlayText = "";
				OverlayText = OverlayText + GetNetworkedString( "name" ) + " (" + Lua.Num( EntIndex() ) + ")\n";
				if ( netid == 0 )
				{
					OverlayText = OverlayText + "Not connected to a network\n";
				}
				else
				{
					OverlayText = OverlayText + "Network " + Lua.Num( netid ) + "\n";
				}
				if ( ConnectedPump != null && ConnectedPump > 0 )
				{
					OverlayText = OverlayText + "Connect to pump " + Lua.Num( ConnectedPump.Value ) + "\n";
				}
				else
				{
					OverlayText = OverlayText + "Not connected to another pump\n";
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

				if ( table.Count( ResourcesToSend ) > 0 )
				{
					foreach ( var (k, v) in ResourcesToSend )
					{
						OverlayText = OverlayText + RD.GetProperResourceName( k ) + ": " + Lua.Num( v ) + "\n";
					}
				}
				else
				{
					OverlayText = OverlayText + "No Resources Are Being Transfered\n";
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
				surface.DrawText( GetNetworkedString( "name" ) + " (" + Lua.Num( EntIndex() ) + ")" );
				TempY = TempY + 70;

				surface.SetFont( "Flavour" );
				surface.SetTextColor( 155, 155, 255, 255 );
				surface.SetTextPos( textStartPos + 15, TempY );
				surface.DrawText( "Owner: " + playername );
				TempY = TempY + 70;

				surface.SetFont( "Flavour" );
				surface.SetTextColor( 155, 155, 255, 255 );
				surface.SetTextPos( textStartPos + 15, TempY );
				// if netid then (a number is always true in Lua, 0 included)
				surface.DrawText( "Not connected to a network" );
				TempY = TempY + 70;

				surface.SetFont( "Flavour" );
				surface.SetTextColor( 155, 155, 255, 255 );
				surface.SetTextPos( textStartPos + 15, TempY );
				if ( ConnectedPump != null && ConnectedPump > 0 )
				{
					surface.DrawText( "Connected to pump " + Lua.Num( ConnectedPump.Value ) );
				}
				else
				{
					surface.DrawText( "Not connected to another pump" );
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
				if ( table.Count( ResourcesToSend ) > 0 )
				{
					var i = 0;
					surface.SetFont( "Flavour" );
					surface.SetTextColor( 155, 155, 255, 255 );
					surface.SetTextPos( textStartPos + 15, TempY );
					surface.DrawText( "Resources Being Transfered: " );
					TempY = TempY + 70;
					foreach ( var (k, v) in ResourcesToSend )
					{
						stringUsage = stringUsage + "[" + RD.GetProperResourceName( k ) + ": " + Lua.Num( v ) + "] ";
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
					surface.SetTextPos( textStartPos + 15, TempY );
					surface.DrawText( "   " + stringUsage );
					TempY = TempY + 70;
				}
				else
				{
					surface.SetFont( "Flavour" );
					surface.SetTextColor( 155, 155, 255, 255 );
					surface.SetTextPos( textStartPos + 15, TempY );
					surface.DrawText( "No resources Being Transfered" );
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
