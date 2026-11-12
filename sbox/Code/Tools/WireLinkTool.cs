using System.Linq;
using Sandbox;

namespace Wire.Sbox;

/// <summary>
/// gmod_tool_wire: primary on an input, then primary on an output links them. The mouse wheel picks the
/// port, secondary cancels, reload clears the selected input.
/// </summary>
[Title( "Wire" )]
[Icon( "〰️" )]
[ClassName( "wiremod_wire" )]
[Group( "Wire" )]
public sealed class WireLinkTool : ToolMode, IWireTool
{
	GameObject _input;
	string _inputName, _inputType;
	int _index;
	GameObject _hovered;

	bool Linking => _input.IsValid();

	public override string Description => Linking ? $"Select an output for {_inputName} [{_inputType}]" : "Select an input";
	public override bool UseSnapGrid => false;

	protected override void OnStart()
	{
		base.OnStart();
		RegisterAction( ToolInput.Primary, () => Linking ? "Link to output" : "Select input", OnPrimary );
		RegisterAction( ToolInput.Secondary, () => "Cancel", () => _input = null );
		RegisterAction( ToolInput.Reload, () => "Unlink input", OnReload );
	}

	/// <summary>Ports offered on what we're looking at: inputs first, then outputs of the input's type.</summary>
	(string Name, string Type)[] Ports( WireEntity ent )
	{
		if ( ent == null ) return [];
		if ( !Linking ) return ent.InputPorts.ToArray();
		return ent.OutputPorts.Where( o => WireTypesCompatible( _inputType, o.Type ) ).ToArray();
	}

	static bool WireTypesCompatible( string input, string output ) => input == output || input == WireTypes.Any || output == WireTypes.Any;

	public override void OnControl()
	{
		var select = TraceSelect();
		var go = select.IsValid() ? select.GameObject : null;
		if ( go != _hovered ) { _hovered = go; _index = 0; }
		var ent = go?.GetComponentInParent<WireEntity>();
		var ports = Ports( ent );

		var wheel = Input.MouseWheel.y;
		if ( ports.Length > 1 && !wheel.AlmostEqual( 0f ) )
		{
			_index = (_index + (wheel > 0 ? -1 : 1) + ports.Length) % ports.Length;
			Sandbox.Inventory.ConsumeMouseWheel();
		}
		IsValidState = ports.Length > 0;

		base.OnControl();
		if ( ent != null ) DrawPorts( ent, ports );
	}

	void DrawPorts( WireEntity ent, (string Name, string Type)[] ports )
	{
		var text = string.Join( "\n", ports.Select( ( p, i ) => (i == _index ? "> " : "  ") + $"{p.Name} [{p.Type}]" ) );
		if ( !string.IsNullOrEmpty( ent.Overlay ) ) text = ent.Overlay + "\n\n" + text;
		DebugOverlay.Text( ent.WorldPosition, text, 14, TextFlag.LeftTop, Color.White, 0, false );
	}

	(string Name, string Type)? Selected( out GameObject target )
	{
		var select = TraceSelect();
		target = select.IsValid() ? select.GameObject : null;
		var ports = Ports( target?.GetComponentInParent<WireEntity>() );
		return ports.Length == 0 ? null : ports[_index.Clamp( 0, ports.Length - 1 )];
	}

	void OnPrimary()
	{
		if ( Selected( out var target ) is not { } port ) return;
		if ( !Linking )
		{
			_input = target;
			(_inputName, _inputType) = port;
			_index = 0;
			return;
		}
		Link( _input, _inputName, target, port.Name );
		_input = null;
	}

	void OnReload()
	{
		if ( Linking ) { _input = null; return; }
		if ( Selected( out var target ) is { } port ) Unlink( target, port.Name );
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	public void Link( GameObject dst, string input, GameObject src, string output )
	{
		var d = dst?.GetComponentInParent<WireEntity>();
		var s = src?.GetComponentInParent<WireEntity>();
		if ( d?.Node == null || s?.Node == null ) return;
		if ( !FireToolAction( ToolInput.Primary ) ) return;
		var err = WireLib.Link( d.Node, input, s.Node, output );
		if ( err != null ) Log.Warning( $"[wire] {err}" );
		FirePostToolAction( ToolInput.Primary );
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	public void Unlink( GameObject dst, string input )
	{
		var d = dst?.GetComponentInParent<WireEntity>();
		if ( d?.Node == null ) return;
		if ( !FireToolAction( ToolInput.Reload ) ) return;
		WireLib.LinkClear( d.Node, input );
		FirePostToolAction( ToolInput.Reload );
	}
}
