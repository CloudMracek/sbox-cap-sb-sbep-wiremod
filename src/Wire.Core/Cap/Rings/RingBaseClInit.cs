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
///   hook "HUDPaint" RingTransporterHUDPaint + usermessage "RingTransporterTele" the white flash (rate 2000 in, 1000 out, safety timer 5 s)
/// GAP: the vgui windows and the flash are client UI; they are raised as umsg events by the shim and not drawn here.
/// </summary>
public abstract partial class RingBase
{
	// function ENT:Initialize() self.DAmt=0 end  (client)

	/// <summary>function ENT:GetRingAddress() return self:GetNetworkedString("address","") end</summary>
	public string GetRingAddress() => GetNetworkedString( "address", "" );
}
