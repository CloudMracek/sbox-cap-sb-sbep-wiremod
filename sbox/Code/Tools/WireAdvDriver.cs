using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Sandbox;
using Wire.Tools;
using static Wire.Sbox.SboxConvert;

namespace Wire.Sbox;

/// <summary>
/// The Wiremod wiring tool (wire_adv) on S&amp;box objects. Like the Lua tool the clicks run on the owner's client
/// (<see cref="WireAdvSession{TEnt}"/> in Wire.Core: stages, port wheel, multi select); finished wirings are uploaded to the
/// host in one batch and linked there with the width, material and colour of the tool's settings. Used by the Wire stool
/// mode for "wire_adv" (what the Wire tab selects) and by the stand-alone <see cref="WireLinkTool"/>.
/// </summary>
public sealed class WireAdvDriver
{
	readonly ToolMode tool;
	readonly Func<string> settings;
	public readonly WireAdvSession<GameObject> Session;

	public WireAdvDriver( ToolMode tool, Func<string> settings )
	{
		this.tool = tool;
		this.settings = settings;
		Session = new WireAdvSession<GameObject>(
			go => Ports( go, true ), go => Ports( go, false ),
			go => go.Name, go => go.IsValid() );
	}

	// ---- ports of a GameObject: the synced specs of its WireEntity ----
	static readonly AdvPort[] None = new AdvPort[0];

	public static WireEntity EntityOf( GameObject go ) => go.IsValid() ? go.GetComponentInParent<WireEntity>() : null;

	static IReadOnlyList<AdvPort> Ports( GameObject go, bool inputs )
	{
		var ent = EntityOf( go );
		if ( ent == null ) return None;
		return (inputs ? ent.InputPorts : ent.OutputPorts).Select( p => new AdvPort( p.Name, p.Type ) ).ToArray();
	}

	/// <summary>The wire entity object under a trace hit (the device may be a child of what was hit).</summary>
	static GameObject Aimed( ToolMode.SelectionPoint sel ) => sel.IsValid() ? EntityOf( sel.GameObject )?.GameObject : null;

	// ---- settings: the stool's client convars as "name=value" lines, the Lua defaults for the rest ----
	string Setting( string name, string def )
	{
		foreach ( var line in (settings() ?? "").Split( '\n', StringSplitOptions.RemoveEmptyEntries ) )
		{
			int eq = line.IndexOf( '=' );
			if ( eq > 0 && line[..eq].Trim() == name ) return line[(eq + 1)..].Trim();
		}
		return def;
	}

	float Num( string name, float def ) => float.TryParse( Setting( name, "" ), NumberStyles.Float, CultureInfo.InvariantCulture, out var v ) ? v : def;

	// ---- per-frame, owner client ----
	public static bool Shift => Input.Down( "Run" );
	public static bool Alt => Input.Down( "Walk" );

	/// <summary>Call from OnControl before the base class dispatches the buttons.</summary>
	public bool Update( DebugOverlaySystem overlay )
	{
		var sel = tool.TraceSelect();
		var aimed = Aimed( sel );

		var wheel = Input.MouseWheel.y;
		if ( !wheel.AlmostEqual( 0f ) && Session.Scroll( aimed, wheel > 0 ? -1 : 1 ) )
			Sandbox.Inventory.ConsumeMouseWheel();

		if ( Input.Pressed( "Flashlight" ) && !Shift && Session.UndoWirepoint() ) Input.Clear( "Flashlight" );

		if ( Session.Think( aimed, Shift ) is { Count: > 0 } done )
			Send( done );
		Flush();

		Draw( overlay, sel, aimed );
		return aimed != null || Session.Stage == 2;
	}

	void Flush()
	{
		foreach ( var m in Session.Messages ) Log.Info( $"[wire] {m}" );
		Session.Messages.Clear();
	}

	public void OnDisabled() => Session.Reset();

	public string Description => Session.Stage switch
	{
		0 => "Select input (Shift: select multiple; Alt: select all)",
		1 => "Select entity",
		_ => "Select output (Alt: auto-connect matching input/outputs)",
	};

	public string Primary => Session.Stage switch { 0 => "Select input", 1 => "Select entity", _ => "Select output" };
	public string Secondary => Session.Stage == 1 ? "Add wirepoint" : "Next";
	public string Reload => Session.Stage == 0 ? "Unlink (Alt: unlink all)" : "Cancel";

	// ---- buttons ----
	public void OnPrimary()
	{
		var sel = tool.TraceSelect();
		var go = Aimed( sel );
		var local = go.IsValid() ? go.WorldTransform.PointToLocal( sel.WorldPosition() ) : Vector3.Zero;
		Session.LeftClick( go, ToW( local ), Shift, Alt );
		Flush();
	}

	public void OnSecondary()
	{
		var sel = tool.TraceSelect();
		var go = Aimed( sel );
		// wirepoints sit half a wire width above the surface
		var pos = sel.IsValid() ? sel.WorldPosition() + sel.WorldTransform().Rotation.Forward * (Num( "width", 2 ) / 2) : Vector3.Zero;
		Session.RightClick( go, ToW( go.IsValid() ? go.WorldTransform.PointToLocal( pos ) : pos ) );
	}

	public void OnReload( Action<GameObject, string> unwire )
	{
		var go = Aimed( tool.TraceSelect() );
		var (kind, ent, names) = Session.Reload( go, Shift, Alt );
		if ( kind == WireAdvSession<GameObject>.ReloadKind.Unwire ) unwire( ent, string.Join( "\n", names ) );
	}

	// ---- upload (client -> host) ----
	void Send( List<AdvWiring<GameObject>> done ) => Upload?.Invoke( Encode( done ), settings() );

	/// <summary>The tool mode's host RPC that carries the batch.</summary>
	public Action<string, string> Upload;

	static string F( float f ) => f.ToString( "R", CultureInfo.InvariantCulture );
	static string V( Vector3 v ) => $"{F( v.x )},{F( v.y )},{F( v.z )}";

	public static string Encode( IEnumerable<AdvWiring<GameObject>> wirings )
	{
		var sb = new StringBuilder();
		foreach ( var w in wirings )
		{
			var nodes = string.Join( "|", w.Nodes.Select( n => n.Ent.Id + "," + V( ToS( n.Pos ) ) ) );
			sb.Append( w.InputName ).Append( '\t' ).Append( w.InputEnt.Id ).Append( '\t' ).Append( V( ToS( w.InputPos ) ) ).Append( '\t' )
			  .Append( nodes ).Append( '\t' ).Append( w.OutputEnt.Id ).Append( '\t' ).Append( V( ToS( w.OutputPos ) ) ).Append( '\t' )
			  .Append( w.OutputName ).Append( '\n' );
		}
		return sb.ToString();
	}

	// ---- host ----

	static Vector3 ParseV( string s )
	{
		var p = s.Split( ',' );
		return new Vector3( float.Parse( p[^3], CultureInfo.InvariantCulture ), float.Parse( p[^2], CultureInfo.InvariantCulture ), float.Parse( p[^1], CultureInfo.InvariantCulture ) );
	}

	static WireEntity Find( Scene scene, string guid ) => Guid.TryParse( guid, out var id ) && scene.Directory.FindByGuid( id ) is { } go ? EntityOf( go ) : null;

	/// <summary>Wire_Link_Start / Link_Node / Link_End for each uploaded wiring; returns the lines to tell the player.</summary>
	public static List<string> ApplyUpload( Scene scene, string data, string settings )
	{
		var errors = new List<string>();
		var cfg = new Settings( settings );
		foreach ( var line in (data ?? "").Split( '\n', StringSplitOptions.RemoveEmptyEntries ) )
		{
			var f = line.Split( '\t' );
			if ( f.Length != 7 ) continue;
			var dst = Find( scene, f[1] );
			var src = Find( scene, f[4] );
			if ( dst?.Node == null || src?.Node == null ) continue;

			var path = new List<WirePathPoint>();
			foreach ( var n in f[3].Split( '|', StringSplitOptions.RemoveEmptyEntries ) )
			{
				var parts = n.Split( ',', 2 );
				var ne = Find( scene, parts[0] );
				path.Add( new WirePathPoint( ne?.Node, ToW( ParseV( parts[1] ) ) ) );
			}
			path.Add( new WirePathPoint( src.Node, ToW( ParseV( f[5] ) ) ) );

			var err = WireLib.Link( dst.Node, f[0], src.Node, f[6], path );
			if ( err != null ) { errors.Add( err ); continue; }
			if ( dst.Node.Inputs != null && dst.Node.Inputs.TryGetValue( f[0], out var input ) )
			{
				input.Material = cfg.Material;
				input.Color = cfg.Color;
				input.Width = cfg.Width;
				input.StartPos = ToW( ParseV( f[2] ) );
			}
		}
		return errors;
	}

	sealed class Settings
	{
		readonly Dictionary<string, string> v = new();
		public Settings( string text )
		{
			foreach ( var line in (text ?? "").Split( '\n', StringSplitOptions.RemoveEmptyEntries ) )
			{
				int eq = line.IndexOf( '=' );
				if ( eq > 0 ) v[line[..eq].Trim()] = line[(eq + 1)..].Trim();
			}
		}
		double Num( string k, double d ) => v.TryGetValue( k, out var s ) && double.TryParse( s, NumberStyles.Float, CultureInfo.InvariantCulture, out var r ) ? r : d;
		public double Width => Num( "width", 2 );
		public string Material => v.TryGetValue( "material", out var m ) && m.Length > 0 ? m : "cable/cable2";
		public WireColor Color => new( Num( "r", 255 ), Num( "g", 255 ), Num( "b", 255 ) );
	}

	/// <summary>wireAdvUnwire: clears the named inputs of the entity.</summary>
	public static void ApplyUnwire( GameObject go, string names )
	{
		var ent = EntityOf( go );
		if ( ent?.Node == null ) return;
		foreach ( var n in (names ?? "").Split( '\n', StringSplitOptions.RemoveEmptyEntries ) ) WireLib.LinkClear( ent.Node, n );
	}

	// ---- HUD ----
	void Draw( DebugOverlaySystem overlay, ToolMode.SelectionPoint sel, GameObject aimed )
	{
		var s = Session;
		// the wires being drawn: from each picked input to the crosshair
		var end = sel.IsValid() ? sel.WorldPosition() : tool.Player.IsValid() ? tool.Player.EyeTransform.Position + tool.Player.EyeTransform.Forward * 200 : Vector3.Zero;
		foreach (var w in s.Wiring)
		{
			if ( !w.InputEnt.IsValid() ) continue;
			var from = w.InputEnt.WorldTransform.PointToWorld( ToS( w.InputPos ) );
			foreach ( var n in w.Nodes )
			{
				if ( !n.Ent.IsValid() ) continue;
				var np = n.Ent.WorldTransform.PointToWorld( ToS( n.Pos ) );
				overlay.Line( from, np, Color.Yellow, 0 );
				from = np;
			}
			overlay.Line( from, s.Stage == 2 && s.CurrentEntity.IsValid() ? w.OutputEnt.WorldTransform.PointToWorld( ToS( w.OutputPos ) ) : end, Color.Yellow, 0 );
		}

		var shown = s.Stage == 2 ? s.CurrentEntity : aimed;
		if ( !shown.IsValid() || EntityOf( shown ) is not { } ent ) return;
		var ports = s.Stage == 0 ? Ports( shown, true ) : s.Stage == 2 ? Ports( shown, false ) : Ports( shown, false );
		var lines = new List<string>();
		for ( int i = 0; i < ports.Count; i++ )
		{
			var p = ports[i];
			var mark = s.Stage == 0 ? (s.IsSelected( shown, p ) ? "#" : i == s.Index ? ">" : " ")
				: s.Stage == 2 ? (i == s.Index ? ">" : s.IsBlocked( p ) ? "x" : " ") : (s.IsBlocked( p ) ? "x" : " ");
			lines.Add( $"{mark} {p.Name}" + (p.Type != "NORMAL" ? $" [{p.Type}]" : "") );
		}
		var text = (string.IsNullOrEmpty( ent.Overlay ) ? "" : ent.Overlay + "\n\n") + string.Join( "\n", lines );
		overlay.Text( shown.WorldPosition, text, 14, TextFlag.LeftTop, Color.White, 0, false );
	}
}
