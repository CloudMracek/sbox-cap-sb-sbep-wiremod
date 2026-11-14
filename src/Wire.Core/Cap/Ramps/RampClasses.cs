using Wire.Gmod;

namespace Wire.Cap.Ramps;

/// <summary>
/// The file level registrations of the ramp Lua files (ramp, ramp_2, future_ramp, goauld_ramp, icarus_ramp, sgc_ramp, sgu_ramp, bearing and the
/// icarus_zap effect), made once per world.
/// </summary>
public static class RampClasses
{
	const string Key = "cap.ramps.classes";

	public static GmodWorld Register( WireWorld wire )
	{
		var w = GmodWorld.For( wire );
		if ( wire.Globals.ContainsKey( Key ) ) return w.Enter();
		wire.Globals[Key] = true;
		w.Enter();
		// The stool anim_ramps (Limit 10) makes this ConVar in GMod (cleanup.Register / CreateConVar of the stool base): the ramps read it in PostEntityPaste.
		Gmod.Gmod.CreateConVar( "sbox_maxanim_ramps", "10" );
		Ramp.Register( w );
		Ramp2.Register( w );
		FutureRamp.Register( w );
		GoauldRamp.Register( w );
		IcarusRamp.Register( w );
		SgcRamp.Register( w );
		SguRamp.Register( w );
		BearingEntity.Register( w );
		IcarusZap.Load( w );
		return w;
	}
}
