using System.Linq;
using Sandbox;
using Wire.Entities;
using Wire.Menu;
using static Wire.Sbox.SboxConvert;

namespace Wire.Sbox;

/// <summary>
/// The engine entity of a device a script made with ents.Create (the CAP gatespawner): the same object the spawn stool stands for a class
/// (WireStoolTool.MakeWireEnt), without a player. <see cref="WireWorld.SpawnDevice"/> hands it to the translated scripted entity.
/// </summary>
public static class ScriptedDevices
{
	public static WireDevice Stand( string className, Vec3 pos, Ang ang, string model = "" )
	{
		if ( !EntityRegistry.Has( className ) ) return null;
		var cap = CapCatalog.Entries.FirstOrDefault( e => e.Class == className );
		var src = !string.IsNullOrEmpty( model ) ? model : CapCatalog.ModelOf( className );
		var m = src.Length > 0 ? ModelMap.Resolve( src ) : new SboxModel( ModelMap.Box, 0.2f );
		var go = WireSpawn.Device( className, new Transform( ToS( pos ), Rot( ang ) ), default, true, m.Path, m.Scale, src.Length > 0 ? ModelMap.Shape( src ) : default, cap?.Kind );
		var ent = go.AddComponent<DeviceEntity>();
		if ( cap != null ) go.AddComponent<CapVisual>();
		ent.ClassKey = className;
		go.NetworkSpawn( true, null );
		// stargate_base: phys:EnableMotion(false) (a stargate weighs 32 tons)
		if ( cap?.Kind == CapKind.Gate && go.GetComponent<Rigidbody>() is { } rb ) rb.MotionEnabled = false;
		ent.EnsureNode();
		return ent.Device;
	}
}
