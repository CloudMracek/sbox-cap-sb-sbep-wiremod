using Wire.Gmod;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Shield;

// lua/entities/ship_shield/cl_init.lua
public partial class ShipShield
{
	// include("shared.lua");
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then language.Add("ship_shield",SGLanguage.GetMessage("ship_shield")); end
	// GAP: language.Add is the engine layer's job.

	/// <summary>
	/// The client registration of StarGate.Trace:Add("shield", ...) (identical to the one of shield/cl_init.lua). Not registered here:
	/// the shim has one StarGate.Trace table for server and client, and this would replace the server condition.
	/// </summary>
	public static bool ClientTraceCondition( Entity e, object?[] values, TraceRes trace, bool in_box ) => Shield.ClientTraceCondition( e, values, trace, in_box );

	// function ENT:Draw() end -- Do not draw the shield
	public override void Draw() { }

	//################# Retrieves the shield color @aVoN
	public WireColor GetShieldColor()
	{
		var v = GetNWVector( "shield_color", new Vec3( 1, 1, 1 ) );
		return GmodLib.Color( v.X, v.Y, v.Z );
	}
}
