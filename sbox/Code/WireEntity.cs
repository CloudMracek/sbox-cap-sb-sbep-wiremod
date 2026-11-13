using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Sandbox;

namespace Wire.Sbox;

/// <summary>
/// The engine side of a wire device. The host owns the <see cref="WireNode"/>; clients only see the
/// synced port lists, links and overlay text, which is all the tools and the renderer need.
/// </summary>
public abstract class WireEntity : Component
{
	/// <summary>Host only. Null on clients and before OnStart.</summary>
	public WireNode Node { get; private set; }

	/// <summary>"Name\tTYPE" per line.</summary>
	[Sync] public string InputSpec { get; set; } = "";
	[Sync] public string OutputSpec { get; set; } = "";
	/// <summary>"Input\tSourceGameObjectId\tOutput" per line.</summary>
	[Sync] public string LinkSpec { get; set; } = "";
	[Sync] public string Overlay { get; set; } = "";

	protected abstract WireNode CreateNode( WireWorld world );

	/// <summary>The overlay text to sync for a node; devices add their header.</summary>
	protected virtual string OverlayOf( WireNode node ) => node.OverlayText;

	static readonly Dictionary<WireNode, WireEntity> byNode = new();

	public static WireEntity Of( WireNode node ) => node != null && byNode.TryGetValue( node, out var e ) ? e : null;

	protected override void OnStart()
	{
		if ( !Networking.IsHost ) return;
		Rebuild();
	}

	/// <summary>Recreates the node (e.g. after a gate's action changed). Links are dropped, as Setup does in GMod.</summary>
	public void Rebuild()
	{
		if ( Node != null ) { byNode.Remove( Node ); Node.Remove(); }
		var world = Scene.GetSystem<WireSystem>().World;
		Node = CreateNode( world );
		Node.Owner = this;
		byNode[Node] = this;
		Publish();
	}

	protected override void OnDestroy()
	{
		if ( Node == null ) return;
		byNode.Remove( Node );
		Node.Remove();
		Node = null;
	}

	protected override void OnFixedUpdate()
	{
		if ( Node != null ) Publish();
	}

	/// <summary>Copies node state into the synced strings; assigning an unchanged string sends nothing.</summary>
	void Publish()
	{
		InputSpec = Spec( Node.Inputs?.Values.OrderBy( p => p.Num ).Select( p => (p.Name, p.Type) ) );
		OutputSpec = Spec( Node.Outputs?.Values.OrderBy( p => p.Num ).Select( p => (p.Name, p.Type) ) );
		var links = new StringBuilder();
		if ( Node.Inputs != null )
			foreach ( var i in Node.Inputs.Values.OrderBy( p => p.Num ) )
				if ( i.Src != null && Of( i.Src ) is { } src )
					links.Append( i.Name ).Append( '\t' ).Append( src.GameObject.Id ).Append( '\t' ).Append( i.SrcId ).Append( '\n' );
		LinkSpec = links.ToString();
		Overlay = OverlayOf( Node );
	}

	static string Spec( IEnumerable<(string Name, string Type)> ports )
		=> ports == null ? "" : string.Concat( ports.Select( p => $"{p.Name}\t{p.Type}\n" ) );

	public static IReadOnlyList<(string Name, string Type)> ParseSpec( string spec )
		=> spec.Split( '\n', StringSplitOptions.RemoveEmptyEntries )
			.Select( l => l.Split( '\t' ) ).Where( p => p.Length == 2 ).Select( p => (p[0], p[1]) ).ToList();

	public IReadOnlyList<(string Name, string Type)> InputPorts => ParseSpec( InputSpec );
	public IReadOnlyList<(string Name, string Type)> OutputPorts => ParseSpec( OutputSpec );

	public IEnumerable<(string Input, GameObject Source, string Output)> Links()
	{
		foreach ( var l in LinkSpec.Split( '\n', StringSplitOptions.RemoveEmptyEntries ) )
		{
			var p = l.Split( '\t' );
			if ( p.Length != 3 || !Guid.TryParse( p[1], out var id ) ) continue;
			if ( Scene.Directory.FindByGuid( id ) is GameObject go ) yield return (p[0], go, p[2]);
		}
	}

	/// <summary>Wires are drawn on every client from the synced link list.</summary>
	protected override void OnUpdate()
	{
		foreach ( var (_, src, _) in Links() )
			DebugOverlay.Line( WorldPosition, src.WorldPosition, Color.White );
	}
}
