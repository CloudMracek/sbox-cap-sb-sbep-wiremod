using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space.Caf;
using System.Linq;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>lua/entities/other_screen/cl_init.lua (the client part of OtherScreen).</summary>
public partial class OtherScreen
{
	// include('shared.lua')

	// local MainFrames = {}
	static readonly Dictionary<int, Panel> MainFrames = new();

	/// <summary>The file level of cl_init.lua: language.Add and the three net.Receive calls.</summary>
	public static void LoadClient()
	{
		language.Add( "other_screen", "Life Support Screen" );
		net.Receive( "LS_Open_Screen_Menu", _ => OpenMenu() );
		net.Receive( "LS_Add_ScreenResource", _ => AddResource() );
		net.Receive( "LS_Remove_ScreenResource", _ => RemoveResource() );
	}

	/// <summary>function ENT:Initialize() self.resources = {} end (the client's; the server's is Initialize in OtherScreen.cs).</summary>
	public void InitializeClient()
	{
		this["resources"] = new List<object?>();
	}

	static RdClient ClientRD() => (RdClient)CAF2.OfClient( GmodWorld.Current.Wire ).GetAddon( "Resource Distribution" )!;

	static void loadSelectedResourcesTree( Entity ent )
	{
		var RD = ClientRD();
		if ( MainFrames.TryGetValue( ent.EntIndex(), out var frame ) && frame.IsVisible() )
		{
			var LeftTree = (DListView)MainFrames[ent.EntIndex()]["lefttree"]!;
			LeftTree.Clear();
			if ( table.Count( ent["resources"] ) > 0 )
			{
				foreach ( var v in table.Values( ent["resources"] ).ToArray() )
				{
					var title = RD.GetProperResourceName( (string?)v );
					var node = LeftTree.AddLine( title );
					node["res"] = v;
				}
			}
		}
	}

	static void OpenMenu()
	{
		var ent = net.ReadEntity();
		if ( ent == null ) return;
		if ( MainFrames.TryGetValue( ent.EntIndex(), out var old ) && old.IsActive() && old.IsVisible() ) old.Close();
		var MainFrame = vgui.Create( "DFrame" );
		MainFrames[ent.EntIndex()] = MainFrame;
		MainFrame.SetDeleteOnClose();
		MainFrame.SetDraggable( false );
		MainFrame.SetTitle( "LS Screen Control Panel" );
		MainFrame.SetSize( 600, 350 );
		MainFrame.Center();

		var RD = ClientRD();
		var resources = RD.GetRegisteredResources();
		var res2 = RD.GetAllRegisteredResources();
		if ( res2.Count > 0 )
		{
			foreach ( var (k, v) in res2 )
			{
				if ( !resources.Contains( k ) )
				{
					resources.Add( k );
				}
			}
		}

		MainFrame["SelectedNode"] = null;
		var LeftTree = (DListView)vgui.Create( "DListView", MainFrame );
		LeftTree.SetMultiSelect( false );
		LeftTree.SetSize( 180, 300 );
		LeftTree.SetPos( 20, 25 );
		LeftTree.AddColumn( "monitored resources" );
		MainFrame["lefttree"] = LeftTree;
		loadSelectedResourcesTree( ent );

		var RightTree = (DListView)vgui.Create( "DListView", MainFrame );
		RightTree.SetMultiSelect( false );
		RightTree.SetSize( 180, 300 );
		RightTree.SetPos( 400, 25 );
		RightTree.AddColumn( "available resources" );

		var RightPanel = vgui.Create( "DPanel", MainFrame );
		RightPanel.SetSize( 180, 250 );
		RightPanel.SetPos( 210, 25 );

		if ( resources != null && resources.Count > 0 )
		{
			foreach ( var v in resources )
			{
				var title = RD.GetProperResourceName( v );
				var node = RightTree.AddLine( title );
				node["res"] = v;
			}
		}
		LeftTree.OnRowSelected = ( self, rowIndex, row ) =>
		{
			MainFrame["SelectedNode"] = row;
		};
		RightTree.OnRowSelected = ( self, rowIndex, row ) =>
		{
			MainFrame["SelectedNode"] = row;
		};

		var RButton2 = vgui.Create( "DButton", RightPanel );
		RButton2.SetPos( 20, 90 );
		RButton2.SetSize( 140, 30 );
		RButton2.SetText( "Remove Selected Resource" );
		RButton2.DoClick = self =>
		{
			if ( MainFrame["SelectedNode"] is DListView_Line sel && sel["res"] != null )
			{
				RunConsoleCommand( "RemoveLSSCreenResource", Lua.Num( ent.EntIndex() ), Lua.ToStr( sel["res"] ) );
			}
		};

		var RButton3 = vgui.Create( "DButton", RightPanel );
		RButton3.SetPos( 20, 60 );
		RButton3.SetSize( 140, 30 );
		RButton3.SetText( "Add Resource" );
		RButton3.DoClick = self =>
		{
			if ( MainFrame["SelectedNode"] is DListView_Line sel && sel["res"] != null )
			{
				RunConsoleCommand( "AddLSSCreenResource", Lua.Num( ent.EntIndex() ), Lua.ToStr( sel["res"] ) );
			}
		};

		var button = vgui.Create( "DButton", MainFrame );

		button.SetPos( 225, 290 );
		button.SetSize( 140, 30 );

		var screen = (OtherScreen)ent;
		var on = screen.GetOOO() == 1;
		var txt = on ? "Turn off" : "Turn on";
		button.SetText( txt );
		button["turnOff"] = on;
		button.DoClick = self =>
		{
			if ( !IsValid( ent ) ) { MainFrame.Close(); return; }

			if ( (bool)self["turnOff"]! )
			{
				RunConsoleCommand( "LSScreenTurnOff", Lua.Num( ent.EntIndex() ) );
			}
			else
			{
				RunConsoleCommand( "LSScreenTurnOn", Lua.Num( ent.EntIndex() ) );
			}
		};
		button.Think = self =>
		{
			if ( !IsValid( ent ) ) { MainFrame.Close(); return; }

			self["turnOff"] = screen.GetOOO() == 1;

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

		MainFrame.MakePopup();
	}

	static void AddResource()
	{
		var ent = net.ReadEntity();
		var res = net.ReadString();
		if ( ent == null || ent["resources"] == null ) return;
		table.insert( (List<object?>)ent["resources"]!, res );
		loadSelectedResourcesTree( ent );
	}

	static void RemoveResource()
	{
		var ent = net.ReadEntity();
		var res = net.ReadString();
		if ( ent == null || ent["resources"] == null ) return;
		var list = (List<object?>)ent["resources"]!;
		for ( var k = 1; k <= list.Count; k++ )
		{
			var v = list[k - 1];
			if ( Lua.RawEq( v, res ) )
			{
				table.remove( list, k );
				break;
			}
		}
		loadSelectedResourcesTree( ent );
	}

	/// <summary>function ENT:DoNormalDraw(bDontDrawModel)</summary>
	public override void DoNormalDraw( bool bDontDrawModel = false )
	{
		double rd_overlay_dist = 512;
		var RD_OverLay_Distance = RdClient.CurrentOrNull?.RD_OverLay_Distance;
		if ( RD_OverLay_Distance != null )
		{
			// if RD_OverLay_Distance.GetInt then
			var nr = RD_OverLay_Distance.GetInt();
			if ( nr >= 256 )
			{
				rd_overlay_dist = nr;
			}
		}
		if ( Gmod.Gmod.EyePos().Distance( GetPos() ) < rd_overlay_dist && GetOOO() == 1 )
		{
			var trace = LocalPlayer().GetEyeTrace();
			if ( !bDontDrawModel ) DrawModel();
			var RD = ClientRD();
			var enttable = RD.GetEntityTable( this );
			double TempY = 0;
			double mul_up = 5.2;
			double mul_ri = -16.5;
			double mul_fr = -12.5;
			double res = 0.05;
			double mul = 1;
			if ( GetModel().Contains( "s_small_screen" ) )
			{
				mul_ri = -8.25;
				mul_fr = -6.25;
				res = 0.025;
				mul = 0.5;
			}
			else if ( GetModel().Contains( "small_screen" ) )
			{
				mul_ri = -16.5;
				mul_fr = -12.5;
				res = 0.05;
			}
			else if ( GetModel().Contains( "medium_screen" ) )
			{
				mul_ri = -33;
				mul_fr = -25;
				res = 0.1;
				mul = 1.5;
			}
			else if ( GetModel().Contains( "large_screen" ) )
			{
				mul_ri = -66;
				mul_fr = -50;
				res = 0.2;
				mul = 2;
			}
			//local pos = self:GetPos() + (self:GetForward() ) + (self:GetUp() * 40 ) + (self:GetRight())
			var pos = GetPos() + (GetUp() * mul_up) + (GetRight() * mul_ri) + (GetForward() * mul_fr);
			/*local angle =  (LocalPlayer():GetPos() - trace.HitPos):Angle()
			  angle.r = angle.r  + 90
			  angle.y = angle.y + 90
			  angle.p = 0*/

			var angle = GetAngles();

			double textStartPos = -375;

			cam.Start3D2D( pos, angle, res );

			surface.SetDrawColor( 0, 0, 0, 255 );
			surface.DrawRect( textStartPos, 0, 1250, 675 );

			surface.SetDrawColor( 155, 155, 255, 255 );
			surface.DrawRect( textStartPos, 0, -5, 675 );
			surface.DrawRect( textStartPos, 0, 1250, -5 );
			surface.DrawRect( textStartPos, 675, 1250, -5 );
			surface.DrawRect( textStartPos + 1250, 0, 5, 675 );

			TempY = TempY + 10;
			surface.SetFont( "Flavour" );
			surface.SetTextColor( 200, 200, 255, 255 );
			surface.SetTextPos( textStartPos + 15, TempY );
			surface.DrawText( "Resource: amount/maxamount\t[amount/maxamount in other nodes]" );
			TempY = TempY + (70 / mul);

			if ( table.Count( this["resources"] ) > 0 )
			{
				var i = 0;
				foreach ( string v in table.Values( this["resources"] ).ToArray() )
				{
					surface.SetFont( "Flavour" );
					surface.SetTextColor( 200, 200, 255, 255 );
					surface.SetTextPos( textStartPos + 15, TempY );
					double firstNetworkCapacity = 0;
					double firstNetworkAmount = 0;
					double otherNetworksCapacity = 0;
					double otherNetworksAmount = 0;
					if ( enttable.network != 0 )
					{
						var nettable = RD.GetNetTable( enttable.network );
						if ( nettable.exists )
						{
							if ( nettable.resources != null && nettable.resources.ContainsKey( v ) )
							{
								firstNetworkCapacity = nettable.resources[v].localmaxvalue;
								firstNetworkAmount = nettable.resources[v].localvalue;
								otherNetworksCapacity = RD.GetNetNetworkCapacity( enttable.network, v ).Amount - firstNetworkCapacity;
								otherNetworksAmount = RD.GetNetResourceAmount( enttable.network, v ).Amount - firstNetworkAmount;
							}
							else
							{
								otherNetworksCapacity = RD.GetNetNetworkCapacity( enttable.network, v ).Amount;
								otherNetworksAmount = RD.GetNetResourceAmount( enttable.network, v ).Amount;
							}
						}
					}
					surface.DrawText( RD.GetProperResourceName( v ) + ": " + Lua.Num( firstNetworkAmount ) + "/" + Lua.Num( firstNetworkCapacity ) + "\t[" + Lua.Num( otherNetworksAmount ) + "/" + Lua.Num( otherNetworksCapacity ) + "]" );
					TempY = TempY + (70 / mul);
					i = i + 1;
					if ( i >= 8 * mul ) break;
				}
			}
			else
			{
				surface.SetFont( "Flavour" );
				surface.SetTextColor( 200, 200, 255, 255 );
				surface.SetTextPos( textStartPos + 15, TempY );
				surface.DrawText( "No resources Selected" );
				TempY = TempY + 70;
			}
			//Stop rendering
			cam.End3D2D();
		}
		else
		{
			if ( !bDontDrawModel ) DrawModel();
		}
	}
}
