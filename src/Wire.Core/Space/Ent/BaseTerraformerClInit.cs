using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>lua/entities/base_terraformer/cl_init.lua: the TF_Open_Menu control panel.</summary>
public partial class BaseTerraformer
{
	// include('shared.lua')

	// local OOO = {} OOO[0] = "Off" OOO[1] = "On" OOO[2] = "Overdrive"
	static readonly Dictionary<int, string> OOO = new() { [0] = "Off", [1] = "On", [2] = "Overdrive" };

	// local MainFrames = {}
	static readonly Dictionary<int, Panel> MainFrames = new();

	/// <summary>The file level of cl_init.lua: language.Add and usermessage.Hook.</summary>
	public static void LoadClient()
	{
		language.Add( "base_terraformer", "Base Terraformer" );
		usermessage.Hook( "TF_Open_Menu", OpenMenu );
	}

	static void OpenMenu( UserMessage um )
	{
		var ent = um.ReadEntity();
		if ( ent == null ) return;
		if ( MainFrames.TryGetValue( ent.EntIndex(), out var old ) && old.IsActive() && old.IsVisible() ) old.Close();

		var MainFrame = vgui.Create( "DFrame" );
		MainFrames[ent.EntIndex()] = MainFrame;
		MainFrame.SetDeleteOnClose();
		MainFrame.SetDraggable( false );
		MainFrame.SetTitle( "Terraformer " + Lua.Num( ent.EntIndex() ) + "'s Control Panel" );
		MainFrame.SetSize( 600, 350 );
		MainFrame.Center();

		var button = vgui.Create( "DButton", MainFrame );
		button.SetPos( 225, 290 );
		button.SetSize( 180, 30 );
		var tf = (BaseTerraformer)ent;
		var on = tf.GetOOO() == 1;
		var txt = on ? "Turn off" : "Turn on";
		button.SetText( txt );
		button["turnOff"] = on;
		button.DoClick = self =>
		{
			if ( !IsValid( ent ) ) { MainFrame.Close(); return; }

			if ( (bool)self["turnOff"]! )
				RunConsoleCommand( "TFTurnOff", Lua.Num( ent.EntIndex() ) );
			else
				RunConsoleCommand( "TFTurnOn", Lua.Num( ent.EntIndex() ) );
		};
		button.Think = self =>
		{
			if ( !IsValid( ent ) ) { MainFrame.Close(); return; }

			self["turnOff"] = tf.GetOOO() == 1;

			if ( (bool)self["turnOff"]! )
				self.SetText( "Turn off" );
			else
				self.SetText( "Turn on" );
		};
		MainFrame.Think = self =>
		{
			if ( !IsValid( ent ) ) { self.Close(); return; }
			// GAP: DFrame.Think(self) is the Derma base think (drag and focus); the engine layer's panel does it.
		};

		MainFrame.MakePopup();
	}
}
