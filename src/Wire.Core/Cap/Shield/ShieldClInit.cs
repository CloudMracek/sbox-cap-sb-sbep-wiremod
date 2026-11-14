using Wire.Gmod;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Shield;

// lua/entities/shield/cl_init.lua
public partial class Shield
{
	// include("shared.lua"); include("modules/bullets.lua");
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then language.Add("shield",SGLanguage.GetMessage("stool_shield")); end
	// GAP: language.Add is the engine layer's job.

	/// <summary>
	/// The client registration of StarGate.Trace:Add("shield", ...): it reads the networked "depleted" and "containment" instead of
	/// Parent. Not registered here: the shim has one StarGate.Trace table for server and client, and this would replace the
	/// condition of ShieldInit.cs.
	/// </summary>
	public static bool ClientTraceCondition( Entity e, object?[] values, TraceRes trace, bool in_box )
	{
		var depleted = e.GetNetworkedBool( "depleted", false );
		var containment = e.GetNWBool( "containment", false );
		if ( !depleted )
		{
			if ( (containment && in_box) || (!containment && !in_box) ) return true;
		}
		return false;
	}

	// function ENT:Draw() end -- Do not draw the shield
	public override void Draw() { }

	//################# Retrieves the shield color @aVoN
	public WireColor GetShieldColor()
	{
		var v = GetNWVector( "shield_color", new Vec3( 1, 1, 1 ) );
		return GmodLib.Color( v.X, v.Y, v.Z );
	}
}
