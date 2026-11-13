using Sandbox;
using Wire.E2;

namespace Wire.Sbox;

/// <summary>gmod_wire_expression2: a chip prop running an E2 script. The script is uploaded by its owner from the Wire tab's editor.</summary>
public sealed class E2ChipEntity : WireEntity
{
	public E2Chip Chip => Node as E2Chip;

	protected override WireNode CreateNode( WireWorld world ) => new E2Chip( world );

	protected override void OnStart()
	{
		base.OnStart();
		if ( !Networking.IsHost || Node == null ) return;
		if ( GameObject.Root.GetComponent<Ownable>()?.Owner is { } conn )
			Node.Owner = Scene.GetSystem<WireSystem>().Game.Wrap( Player.FindForConnection( conn )?.GameObject ) as IGamePlayer;
	}

	/// <summary>wire_expression2_tool_upload: the owner's editor script is compiled on the chip.</summary>
	[Rpc.Host]
	public void UploadCode( string code )
	{
		if ( GameObject.Root.GetComponent<Ownable>()?.Owner is { } owner && owner != Rpc.Caller ) return;
		Chip?.Setup( code ?? "" );
	}
}
