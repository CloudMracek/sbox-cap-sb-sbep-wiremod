using System.Collections.Generic;
using System.Linq;

namespace Wire.Tools;

/// <summary>
/// The "Create Wirelink" / "Create Entity" outputs the wiring tool offers (wireAdvUpload creates them with
/// WireLib.CreateWirelinkOutput / CreateEntityOutput) and Shift + Reload removes again (wireAdvRemoveUGLinks).
/// </summary>
public static class WireAdvSpecialOutputs
{
	static readonly HashSet<(WireNode, string)> made = new();

	/// <summary>Creates the output a "Create ..." name stands for when missing and returns the real port name; other names pass through.</summary>
	public static string Ensure( WireNode n, string name )
	{
		if ( name == WireAdvSession<object>.CreateWirelink ) { Create( n, "wirelink", WireTypes.Wirelink, () => n ); return "wirelink"; }
		if ( name == WireAdvSession<object>.CreateEntity ) { Create( n, "entity", WireTypes.Entity, () => new WireEntityRef( n ) ); return "entity"; }
		return name;
	}

	static void Create( WireNode n, string port, string type, System.Func<object> value )
	{
		made.Add( (n, port) );
		if ( n.Outputs != null )
		{
			var sorted = WireLib.Sorted( n.Outputs ).ToList();
			if ( sorted.Any( o => o.Name == port ) ) return;
			WireLib.AdjustOutputs( n, sorted.Select( o => o.Name ).Append( port ).ToList(), sorted.Select( o => o.Type ).Append( type ).ToList(),
				sorted.Select( o => o.Desc ).Append( (string?)null ).ToList() );
		}
		else WireLib.CreateOutputs( n, new[] { port }, new[] { type } );
		WireLib.TriggerOutput( n, port, value() );
	}

	/// <summary>Removes the outputs the tool created on the node.</summary>
	public static void Remove( WireNode n )
	{
		foreach ( var port in new[] { "entity", "wirelink" } )
			if ( made.Contains( (n, port) ) && n.Outputs != null && n.Outputs.ContainsKey( port ) )
			{
				WireLib.DisconnectOutput( n, port );
				n.Outputs.Remove( port );
				made.Remove( (n, port) );
			}
	}
}
