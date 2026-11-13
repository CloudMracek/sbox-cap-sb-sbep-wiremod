using Sandbox;

namespace Wire.Sbox;

/// <summary>
/// The stand-alone Wiremod wiring tool (wire_adv): primary picks inputs (Shift several, Alt all), then the entity and the
/// output; secondary / mouse wheel pick the next port (secondary adds a wirepoint while walking to the output entity);
/// reload unlinks the selected input (Alt all) or cancels. The click logic is <see cref="WireAdvDriver"/>.
/// The Wire tab reaches the same tool through the Wire stool mode.
/// </summary>
[Title( "Wire" )]
[Icon( "〰️" )]
[ClassName( "wiremod_wire" )]
[Group( "Wire" )]
public sealed class WireLinkTool : ToolMode, IWireTool
{
	/// <summary>The stool's client convars as "name=value" lines: width, material, r, g, b, stick.</summary>
	[Property, Title( "Settings" )]
	public string Settings { get; set; } = "";

	WireAdvDriver driver;
	WireAdvDriver Driver => driver ??= new WireAdvDriver( this, () => Settings ) { Upload = Upload };

	public override string Description => Driver.Description;
	public override bool UseSnapGrid => false;

	protected override void OnStart()
	{
		base.OnStart();
		RegisterAction( ToolInput.Primary, () => Driver.Primary, () => Driver.OnPrimary() );
		RegisterAction( ToolInput.Secondary, () => Driver.Secondary, () => Driver.OnSecondary() );
		RegisterAction( ToolInput.Reload, () => Driver.Reload, () => Driver.OnReload( Unwire ) );
	}

	protected override void OnDisabled()
	{
		base.OnDisabled();
		driver?.OnDisabled();
	}

	public override void OnControl()
	{
		IsValidState = Driver.Update( DebugOverlay );
		base.OnControl();
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	public void Upload( string data, string settings )
	{
		if ( !FireToolAction( ToolInput.Primary ) ) return;
		foreach ( var err in WireAdvDriver.ApplyUpload( Scene, data, settings ) ) Log.Warning( $"[wire] {err}" );
		FirePostToolAction( ToolInput.Primary );
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	public void Unwire( GameObject ent, string names )
	{
		if ( !FireToolAction( ToolInput.Reload ) ) return;
		WireAdvDriver.ApplyUnwire( ent, names );
		FirePostToolAction( ToolInput.Reload );
	}
}
