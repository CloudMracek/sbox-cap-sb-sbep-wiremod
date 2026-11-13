using System;
using System.Collections.Generic;

namespace Wire.Cap;

/// <summary>
/// Visible and audible events of the CAP simulations (a shield absorbing a hit, a pulse leaving a turret, a transporter firing).
/// The simulation raises them on the host; an engine layer relays them to every machine that shows the device.
/// </summary>
public sealed class CapFxBus
{
	const string Key = "cap.fx.bus";
	public readonly record struct Fx( object Source, string Name, Vec3 A, Vec3 B, double F, int Id );

	public event Action<Fx>? Raised;
	int nextId;

	public static CapFxBus For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (CapFxBus)h;
		var bus = new CapFxBus();
		w.Globals[Key] = bus;
		return bus;
	}

	public int NewId() => ++nextId;
	public void Raise( object source, string name, Vec3 a = default, Vec3 b = default, double f = 0, int id = 0 ) => Raised?.Invoke( new Fx( source, name, a, b, f, id ) );
}
