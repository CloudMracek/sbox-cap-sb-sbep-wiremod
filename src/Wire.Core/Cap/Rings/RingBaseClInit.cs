using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Rings;

/// <summary>
/// lua/entities/ring_base/cl_init.lua. The client part of the ring base. What the server model can hold is here; the rest is drawing and vgui
/// and belongs to the S&amp;box client (sbox/Code/CapRingPanel.cs, sbox/Code/CapFx.cs):
///   ENT.RenderGroup = RENDERGROUP_BOTH, ENT:Draw() = self:DrawModel()          the engine layer draws the model
///   hook "HUDPaint" Ring.Hook.HUDPaint.ShowAddressAndNames                     the word box "Address: nnn" (needs the GetRingAddress below)
///   vgui "RingNameButtonCap" / "RingNameEntryCap", RingTransporterShowNameWindow(um) from usermessage "RingTransporterShowNameWindowCap"
///                                                                              the name window, answers with the console command "setringname <digits>"
/// GAP: the vgui windows are client UI; they are raised as umsg events by the shim and not drawn here.
/// The white flash of a teleport (hook "HUDPaint" RingTransporterHUDPaint + usermessage "RingTransporterTele") is <see cref="LoadClient"/>.
/// </summary>
public abstract partial class RingBase
{
	// function ENT:Initialize() self.DAmt=0 end  (client)

	/// <summary>function ENT:GetRingAddress() return self:GetNetworkedString("address","") end</summary>
	public string GetRingAddress() => GetNetworkedString( "address", "" );

	/// <summary>
	/// The file level of cl_init.lua that the client world runs once (GateClient): the white flash of a ring teleport. The server sends
	/// "RingTransporterTele" true to the players on the base before the teleport and false after it; the screen goes white at 2000 alpha a
	/// second and clears at 1000. The file level locals start, alpha and go are the locals of this call, which the two functions share.
	/// </summary>
	public static void LoadClient()
	{
		double? start = null;
		double alpha = 0;
		bool go = false;
		hook.Add( "HUDPaint", "RingTransporterHUDPaint",
			a =>
			{
				if ( start == null ) return null;
				double rate = 2000;
				double offset = 0;
				if ( !go )
				{
					rate = -1000;
					offset = 255;
				}
				alpha = math.Clamp( offset + ( CurTime() - start.Value ) * rate, 0, 255 );
				surface.SetDrawColor( 255, 255, 255, alpha );
				surface.DrawRect( 0, 0, ScrW(), ScrH() );
				if ( alpha == 0 ) start = null;
				return null;
			}
		);

		usermessage.Hook( "RingTransporterTele",
			data =>
			{
				go = data.ReadBool();
				start = CurTime();
				if ( go ) timer.Create( "RingTeleSafeTimer", 5, 1, () => { start = null; } );
			}
		);
	}
}
