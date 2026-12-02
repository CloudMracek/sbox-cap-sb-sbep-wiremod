using Wire.Gmod;

namespace Wire.Cap.GateExtras;

/// <summary>
/// The file level registrations of floorchevron, brazier, kino_dispenser, mobile_dhd, gravitycontroller and destiny_console, made once per world.
/// GAP: the <c>StarGate.CheckModule("extra"/"base")</c> returns of those files are not ported (the modules are always on).
/// </summary>
public static class GateExtrasClasses
{
	const string Key = "cap.gateextras.classes";

	public static GmodWorld Register( WireWorld wire )
	{
		var w = GmodWorld.For( wire );
		if ( wire.Globals.ContainsKey( Key ) ) return w.Enter();
		wire.Globals[Key] = true;
		w.Enter();
		// lua/stargate/server/convars.lua: CreateConVar("CAP_"..val[2].."_max", val[3]) for {"KINO Dispenser", "dispenser", 1} and {"Destiny Console", "destcon", 5}
		Gmod.Gmod.CreateConVar( "CAP_dispenser_max", "1" );
		Gmod.Gmod.CreateConVar( "CAP_destcon_max", "5" );
		Wire.Cap.Protection.Load( w ); // lua/stargate/shared/protection.lua
		w.Register( "gmod_light", () => new GmodLight() );
		w.Register( "floorchevron", () => new FloorchevronEntity() );
		BrazierEntity.Register( w );
		KinoDispenserEntity.Register( w );
		MobileDhdEntity.Register( w );
		GravitycontrollerEntity.Register( w );
		DestinyConsoleEntity.Register( w );
		return w;
	}
}
