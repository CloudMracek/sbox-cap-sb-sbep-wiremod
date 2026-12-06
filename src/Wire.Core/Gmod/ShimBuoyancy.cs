namespace Wire.Gmod;

// What entities/gmod_wire_buoyancy.lua needs on top of the shim: PhysObj:SetBuoyancyRatio.

public sealed partial class PhysObj
{
	/// <summary>PhysObj:SetBuoyancyRatio(ratio): handed on to the engine body (a scripted entity's own kinematic body has no buoyancy).</summary>
	public void SetBuoyancyRatio( double ratio ) => backing?.SetBuoyancyRatio( ratio );
}
