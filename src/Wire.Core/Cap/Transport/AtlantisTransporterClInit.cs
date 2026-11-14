namespace Wire.Cap.Transport;

using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using Gmod = Wire.Gmod.Gmod;

/// <summary>
/// lua/entities/atlantis_transporter/cl_init.lua (CLIENT). GAPS: the HUD (surface.SetDrawColor / DrawRect), the Derma panels
/// (vgui.Create DFrame / DTextEntry / DListView / DImageButton / DLabel / Button / DCheckBoxLabel, vgui.Register) and surface.PlaySound have no
/// counterpart in the addon: <see cref="AtlantisDestinationEntryCap"/> and <see cref="AtlantisDestinationEditCap"/> carry the data and the
/// handlers the Lua attaches to the controls, the UI layer draws them and calls the handlers. The messages the server raised
/// (GmodWorld.OnUmsg / OnNet) are handed to <see cref="ClientUmsg"/> / <see cref="ClientNet"/>.
/// </summary>
public partial class AtlantisTransporter
{
	// include("shared.lua");

	/// <summary>function ENT:Draw() self:DrawModel() end</summary>
	public override void Draw() { /* self:DrawModel(): the engine renders the model */ }

	static double? start;
	static double alpha = 0;
	static bool go;

	/// <summary>The alpha the HUD overlay is drawn with (surface.SetDrawColor(255,255,255,alpha); surface.DrawRect(0,0,ScrW(),ScrH())).</summary>
	public static double HudAlpha => alpha;

	/// <summary>hook.Add("HUDPaint","AtlantisTransporterHUDPaint", function() ... end); returns whether the overlay is drawn.</summary>
	public static bool HUDPaint()
	{
		if ( start == null ) return false;
		double rate = 1000;
		double offset = 0;
		if ( !go )
		{
			rate = -1000;
			offset = 255;
		}
		alpha = Math.Clamp( offset + (Gmod.CurTime() - start.Value) * rate, 0, 255 );
		// surface.SetDrawColor(255,255,255,alpha); surface.DrawRect(0,0,ScrW(),ScrH());  -- the UI layer draws HudAlpha
		if ( alpha == 0 ) start = null;
		return true;
	}

	/// <summary>usermessage.Hook("AtlantisTransporterTele", function(data) ... end); the argument is data:ReadBool().</summary>
	static void AtlantisTransporterTele( bool data )
	{
		go = data;
		start = Gmod.CurTime();
		if ( go ) timer.Create( "AtlantisTeleSafeTimer", 5, 1, () => { start = null; } );
	}

	/// <summary>One entry of AtlTP_GetAll: name / private / group / locale.</summary>
	public sealed class AtlTPInfo
	{
		public string? name;
		public bool? @private;
		public string? group;
		public bool? locale;
	}

	/// <summary>local AtlTP_GetAll = {} (key: the entity index).</summary>
	public static Dictionary<int, AtlTPInfo> AtlTP_GetAll = new();

	/// <summary>net.Receive("UpdateAtlTP", function(len) ... end); the values are read from net.</summary>
	static void UpdateAtlTP( int len )
	{
		var ent = net.ReadInt( 16 );
		var type = net.ReadInt( 4 );
		if ( type == 0 )
		{
			AtlTP_GetAll.Remove( ent );
		}
		else if ( type == 1 )
		{
			var i = AtlTP_GetAll.TryGetValue( ent, out var a ) ? a : AtlTP_GetAll[ent] = new();
			i.name = net.ReadString();
		}
		else if ( type == 2 )
		{
			var i = AtlTP_GetAll.TryGetValue( ent, out var a ) ? a : AtlTP_GetAll[ent] = new();
			i.@private = util.tobool( net.ReadBit() );
		}
		else if ( type == 3 )
		{
			var i = AtlTP_GetAll.TryGetValue( ent, out var a ) ? a : AtlTP_GetAll[ent] = new();
			i.name = net.ReadString();
			i.@private = util.tobool( net.ReadBit() );
			i.group = net.ReadString();
			i.locale = util.tobool( net.ReadBit() );
		}
		else if ( type == 4 )
		{
			var i = AtlTP_GetAll.TryGetValue( ent, out var a ) ? a : AtlTP_GetAll[ent] = new();
			i.group = net.ReadString();
		}
		else if ( type == 5 )
		{
			var i = AtlTP_GetAll.TryGetValue( ent, out var a ) ? a : AtlTP_GetAll[ent] = new();
			i.locale = util.tobool( net.ReadBit() );
		}
	}

	/// <summary>net.Receive("RemoveAtlTPList", function(len) AtlTP_GetAll = {} end).</summary>
	static void RemoveAtlTPList( int len )
	{
		AtlTP_GetAll = new();
	}

	/// <summary>The window RingTransporterShowWindow made (local Window).</summary>
	public static AtlantisDestinationEntryCap? EntryWindow;
	/// <summary>The window RingTransporterEditWindow made (local Window).</summary>
	public static AtlantisDestinationEditCap? EditWindow;

	/// <summary>The dial window opened by usermessage "AtlantisTransporterShowWindow" (ReadEntity).</summary>
	static void RingTransporterShowWindow( Entity? ent )
	{
		if ( !Gmod.IsValid( ent ) ) return;
		var Window = new AtlantisDestinationEntryCap();
		Window.Init();
		// Window:SetKeyBoardInputEnabled(true); Window:SetMouseInputEnabled(true); Window:SetPos((ScrW()/2 - 250) / 2, ScrH()/2 - 75); Window:SetVisible(true)
		Window.SetEntity( ent );
		Window.UpdateList();
		EntryWindow = Window;
	}

	/// <summary>The edit window opened by usermessage "AtlantisTransporterEditWindow" (ReadEntity, ReadString, ReadBool, ReadString, ReadBool).</summary>
	static void RingTransporterEditWindow( Entity? ent, string name, bool priv, string grp, bool loc )
	{
		if ( !Gmod.IsValid( ent ) ) return;
		var Window = new AtlantisDestinationEditCap();
		Window.Init();
		Window.SetEntity( ent );
		Window.SetVal( name, priv, grp, loc );
		EditWindow = Window;
	}

	/// <summary>The client's usermessage.Hook dispatch: the UI layer hands the umsg the server raised (name, values in the order written).</summary>
	public static void ClientUmsg( string name, IReadOnlyList<object> v )
	{
		switch ( name )
		{
			case "AtlantisTransporterTele": AtlantisTransporterTele( v.Count > 0 && v[0] is true ); break;
			case "AtlantisTransporterShowWindow": RingTransporterShowWindow( v.Count > 0 ? v[0] as Entity : null ); break;
			case "AtlantisTransporterEditWindow":
				RingTransporterEditWindow( v.Count > 0 ? v[0] as Entity : null, v[1] as string ?? "", v[2] is true, v[3] as string ?? "", v[4] is true );
				break;
		}
	}

	/// <summary>The client's net.Receive dispatch: the UI layer hands the net message the server sent (name, values in the order written).</summary>
	public static void ClientNet( string name, params object?[] values )
	{
		net.BeginRead( values );
		try
		{
			if ( string.Equals( name, "UpdateAtlTP", StringComparison.OrdinalIgnoreCase ) ) UpdateAtlTP( 0 );
			else if ( name == "RemoveAtlTPList" ) RemoveAtlTPList( 0 );
		}
		finally { net.EndRead(); }
	}
}

/// <summary>vgui.Register("AtlantisDestinationEntryCap", PANEL, "DFrame"): the dial window as data and the handlers of its controls.</summary>
public sealed class AtlantisDestinationEntryCap
{
	public sealed class Line { public string Name = "", Group = ""; public string GetColumnText( int col ) => col == 1 ? Name : Group; }

	public Entity? Entity;
	public int? LastSelected;
	public bool Removed;
	public string TextEntry = "";
	public readonly List<Line> ListView = new();
	int? selected;

	// self:SetSize(400,250); columns SGLanguage atl_tp_05 (270 wide) and atl_tp_group (110 wide); SortByColumn(0,false); ListView:SetSize(380,170)
	public const int Width = 400, Height = 250;
	public string L1 = "";
	public string ButtonText = "";
	public string RefreshTooltip = "";

	/// <summary>The sound a click makes (surface.PlaySound(Sound("npc/turret_floor/click1.wav"))), raised for the UI layer.</summary>
	public Action<string>? PlaySound;

	public void Init()
	{
		TextEntry = "";
		L1 = SGLanguage.GetMessage( "atl_tp_02" );
		ButtonText = SGLanguage.GetMessage( "atl_tp_04" );
		RefreshTooltip = SGLanguage.GetMessage( "stargate_vgui_refresh" );
	}

	/// <summary>self.ListView.OnRowSelected(ListView, Row).</summary>
	public void OnRowSelected( int row )
	{
		selected = row;
		var name = ListView[row].GetColumnText( 1 );
		TextEntry = name;
		// Avoids confusing soundspam on double click
		if ( selected != LastSelected )
		{
			LastSelected = selected;
			PlaySound?.Invoke( "npc/turret_floor/click1.wav" );
		}
	}

	/// <summary>self.ListView.DoDoubleClick(ListView, id, List).</summary>
	public void DoDoubleClick( int id )
	{
		net.Start( "atlantis_transport" );
		net.WriteEntity( Entity );
		net.WriteBit( true );
		net.WriteString( ListView[id].GetColumnText( 1 ) );
		net.SendToServer();
		Remove();
	}

	/// <summary>self.RefreshImageButton.DoClick.</summary>
	public void RefreshDoClick()
	{
		ListView.Clear();
		UpdateList();
	}

	/// <summary>self.Button.DoClick.</summary>
	public void ButtonDoClick()
	{
		net.Start( "atlantis_transport" );
		net.WriteEntity( Entity );
		net.WriteBit( true );
		net.WriteString( TextEntry );
		net.SendToServer();
		Remove();
	}

	public void UpdateList()
	{
		foreach ( var (k, v) in AtlantisTransporter.AtlTP_GetAll )
		{
			if ( Entity!.EntIndex() != k && !string.IsNullOrEmpty( v.name ) && !string.IsNullOrEmpty( v.group ) && v.@private != true )
			{
				AtlantisTransporter.AtlTP_GetAll.TryGetValue( Entity.EntIndex(), out var ent );
				if ( ent != null && (v.group == ent.group || ent.locale != true && v.locale != true) )
				{
					ListView.Add( new Line { Name = v.name!, Group = v.group! } );
				}
			}
		}
	}

	// function PANEL:Paint(w,h) draw.RoundedBox( 10, 0, 0, w, h , Color(16,16,16,160) ) return true end  -- drawn by the UI layer

	public void SetEntity( Entity? ent )
	{
		Entity = ent;
	}

	public void Remove() { Removed = true; }
}

/// <summary>vgui.Register("AtlantisDestinationEditCap", PANEL, "DFrame"): the edit window as data and the handlers of its controls.</summary>
public sealed class AtlantisDestinationEditCap
{
	public Entity? Entity;
	public bool Removed;
	public const int Width = 400, Height = 110;
	public string TextEntry = "";
	public string GroupEntry = "ATL";
	public bool PrivateCheckbox, LocalCheckbox;
	public string L1 = "", NameLabel = "", GroupLabel = "", PrivateTip = "", LocalTip = "", PrivateText = "", LocalText = "", ButtonText = "";

	static string? group;

	public void Init()
	{
		TextEntry = "";
		L1 = SGLanguage.GetMessage( "atl_tp_01" );
		NameLabel = SGLanguage.GetMessage( "atl_tp_name" );
		GroupLabel = SGLanguage.GetMessage( "atl_tp_group" );
		PrivateText = SGLanguage.GetMessage( "atl_tp_06" );
		PrivateTip = SGLanguage.GetMessage( "atl_tp_07" );
		LocalText = SGLanguage.GetMessage( "atl_tp_local" );
		LocalTip = SGLanguage.GetMessage( "atl_tp_08" );
		GroupEntry = "ATL";
		ButtonText = SGLanguage.GetMessage( "atl_tp_03" );
	}

	/// <summary>self.Button.DoClick.</summary>
	public void ButtonDoClick()
	{
		net.Start( "atlantis_transport" );
		net.WriteEntity( Entity );
		net.WriteBit( false );
		net.WriteString( TextEntry );
		net.WriteString( GroupEntry );
		net.WriteBit( PrivateCheckbox );
		net.WriteBit( LocalCheckbox );
		net.SendToServer();
		Remove();
	}

	public void SetEntity( Entity? ent )
	{
		Entity = ent;
	}

	public void SetVal( string val, bool priv, string grp, bool loc )
	{
		TextEntry = val;
		PrivateCheckbox = priv;
		GroupEntry = grp;
		LocalCheckbox = loc;
		group = grp;
	}

	public void Remove() { Removed = true; }
}
