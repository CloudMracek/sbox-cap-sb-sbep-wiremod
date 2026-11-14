using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Sandbox;
using Wire.Entities;

namespace Wire.Sbox;

/// <summary>
/// Hosts any Wire.Core device (an <see cref="Wire.Entities.WireDevice"/>) by entity class name: the registry makes the node,
/// the base class syncs its ports, links and overlay text. Settings are the duplicator's plain dictionary,
/// kept as text so they replicate and save with the object ("key=n:1.5", "key=b:true", "key=s:text").
/// </summary>
public sealed class DeviceEntity : WireEntity, Component.IPressable
{
	[Property, Sync] public string ClassKey { get; set; } = "gmod_wire_button";
	[Property, Sync] public string SettingsSpec { get; set; } = "";

	public WireDevice Device => Node as WireDevice;

	protected override WireNode CreateNode( WireWorld world )
	{
		var sys = Scene.GetSystem<WireSystem>();
		IGamePlayer owner = null;
		if ( GameObject.Root.GetComponent<Ownable>()?.Owner is { } conn )
			owner = sys.Game.Wrap( Player.FindForConnection( conn )?.GameObject ) as IGamePlayer;
		return EntityRegistry.Create( world, ClassKey, ParseSettings( SettingsSpec ), owner )
			?? throw new System.InvalidOperationException( $"Unknown wire entity '{ClassKey}'" );
	}

	/// <summary>Overlay with the "- name -" header the client adds in GMod.</summary>
	protected override string OverlayOf( WireNode node ) => (node as WireDevice)?.GetOverlayText() ?? node.OverlayText;

	// ---- use ----

	bool Component.IPressable.CanPress( Component.IPressable.Event e ) => true;

	bool Component.IPressable.Press( Component.IPressable.Event e )
	{
		// A DHD takes the button the player aims at (ENT:GetCurrentButton); the central one with nothing entered opens the dial menu on the pressing machine.
		if ( GameObject.Root.GetComponent<CapVisual>() is { Kind: nameof( CapKind.Dhd ) } cv )
			return e.Ray is { } ray && cv.UseAt( ray );
		if ( GameObject.Root.GetComponent<CapVisual>() is { Kind: nameof( CapKind.RingPanel ) } rp )
			return e.Ray is { } rray && rp.PanelUseAt( rray );
		UseFromWorld( e.Source.GameObject );
		return true;
	}

	[Rpc.Host]
	void UseFromWorld( GameObject presser )
	{
		if ( Device is not { } dev || !presser.IsValid() ) return;
		var ply = Scene.GetSystem<WireSystem>().Game.Wrap( presser.Root ) as IGamePlayer;
		// stargate_base ENT:Use: the gate answers with net "StarGate.VGUI.Menu" to the pressing player (the dial menu opens on his machine)
		if ( dev is Wire.Entities.CapEntityDevice { Kind: Wire.Entities.CapKind.Gate } gate && gate.World.Game != null && GameObject.Root.GetComponent<CapVisual>() is { } cv )
		{
			if ( Wire.Cap.Stargate.GateHost.For( gate.World ).UseGate( gate, ply ) is not null && Rpc.Caller is { } caller )
				cv.OpenMenuFor( caller );
			return;
		}
		dev.Use( ply, null );
	}

	// ---- settings text ----

	public static string FormatSettings( IReadOnlyDictionary<string, object> s )
	{
		var sb = new StringBuilder();
		foreach ( var (k, v) in s )
		{
			string enc = v switch
			{
				double d => "n:" + d.ToString( "R", CultureInfo.InvariantCulture ),
				int i => "n:" + i.ToString( CultureInfo.InvariantCulture ),
				bool b => "b:" + (b ? "true" : "false"),
				string str => "s:" + str.Replace( "\\", "\\\\" ).Replace( "\n", "\\n" ),
				_ => null, // structured settings (e.g. the constant value's list) are not stored as text
			};
			if ( enc != null ) sb.Append( k ).Append( '=' ).Append( enc ).Append( '\n' );
		}
		return sb.ToString();
	}

	public static Dictionary<string, object> ParseSettings( string spec )
	{
		var d = new Dictionary<string, object>();
		foreach ( var line in spec.Split( '\n', System.StringSplitOptions.RemoveEmptyEntries ) )
		{
			int eq = line.IndexOf( '=' );
			if ( eq <= 0 || line.Length < eq + 3 ) continue;
			var key = line[..eq];
			var val = line[(eq + 3)..];
			switch ( line[eq + 1] )
			{
				case 'n' when double.TryParse( val, NumberStyles.Float, CultureInfo.InvariantCulture, out var n ): d[key] = n; break;
				case 'b': d[key] = val == "true"; break;
				case 's': d[key] = val.Replace( "\\n", "\n" ).Replace( "\\\\", "\\" ); break;
			}
		}
		return d;
	}
}
