using System.Collections.Generic;
using System.Linq;
using Sandbox;
using Wire.Entities;

namespace Wire.Sbox;

/// <summary>
/// wiremod_entity: places any registered wire device by entity class name (the Wire.Core entity registry),
/// primary welded to the surface, secondary unwelded. The device is made with default settings; "Settings"
/// takes the duplicator dictionary as "key=n:1" lines (see <see cref="DeviceEntity"/>).
/// </summary>
[Title( "Wire Entity" )]
[Icon( "🔌" )]
[ClassName( "wiremod_entity" )]
[Group( "Wire" )]
public sealed class WireEntityTool : ToolMode, IWireTool
{
	[Property, Title( "Entity" )]
	public string EntityClass { get; set; } = "gmod_wire_button";

	[Property, Title( "Settings" )]
	public string Settings { get; set; } = "";

	public override string Description => EntityRegistry.Has( EntityClass ) ? EntityClass : $"Unknown wire entity '{EntityClass}'";
	public override IEnumerable<string> TraceIgnoreTags => ["constraint", "collision"];

	protected override void OnStart()
	{
		base.OnStart();
		RegisterAction( ToolInput.Primary, () => "Place entity", () => Place( false ) );
		RegisterAction( ToolInput.Secondary, () => "Place without weld", () => Place( true ) );
	}

	void Place( bool noWeld )
	{
		var select = TraceSelect();
		if ( !select.IsValid() ) return;
		var surface = select.WorldTransform();
		Spawn( select, EntityClass, Settings, new Transform( surface.Position, surface.Rotation ), noWeld );
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	public void Spawn( SelectionPoint point, string entityClass, string settings, Transform transform, bool noWeld )
	{
		var input = noWeld ? ToolInput.Secondary : ToolInput.Primary;
		if ( !EntityRegistry.Has( entityClass ) ) return;
		if ( !FireToolAction( input ) ) return;

		// Placeholder model: every device is the scaled dev box until the asset pipeline provides the real ones.
		var go = WireSpawn.Device( entityClass, transform, point, noWeld );
		var ent = go.AddComponent<DeviceEntity>();
		ent.ClassKey = entityClass;
		ent.SettingsSpec = settings;
		ApplyPhysicsProperties( go );
		Ownable.Set( go, Rpc.Caller );
		go.NetworkSpawn( true, null );
		Track( go );
		CheckContraptionStats( point.GameObject );
		FirePostToolAction( input );
	}
}
