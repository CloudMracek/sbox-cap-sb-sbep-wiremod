using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Tools;

/// <summary>The menu tools the engine layer implements itself (they are not Core stools): the wiring tool and the debugger.</summary>
public static class WireAdvNames
{
	public const string Adv = "wire_adv";
	public const string Debugger = "wire_debugger";
}

/// <summary>A port as the wiring tool lists it: name and wire type ("NORMAL", "STRING", ...).</summary>
public readonly record struct AdvPort( string Name, string Type, string? Desc = null, bool Wired = false );

/// <summary>One wire being drawn (wire_adv's Wiring[x]): input, the wirepoints in between, the output once chosen.</summary>
public sealed class AdvWiring<TEnt> where TEnt : class
{
	public string InputName = "";
	public string InputType = "";
	public TEnt InputEnt = null!;
	public Vec3 InputPos;
	public List<(TEnt Ent, Vec3 Pos)> Nodes = new();
	public TEnt? OutputEnt;
	public Vec3 OutputPos;
	public string? OutputName;
}

/// <summary>
/// The click logic of the Wiremod wiring tool (wire_adv.lua, the client side): stage 0 picks inputs, stage 1 walks to the
/// output entity (right click adds wirepoints), stage 2 picks the output; finished wirings are uploaded as one batch.
/// Engine-free: entities are opaque keys, the engine layer supplies their ports.
/// </summary>
public sealed partial class WireAdvSession<TEnt> where TEnt : class
{
	readonly Func<TEnt, IReadOnlyList<AdvPort>> inputsOf;
	readonly Func<TEnt, IReadOnlyList<AdvPort>> outputsOf;
	readonly Func<TEnt, string> classOf;
	readonly Func<TEnt, bool> isValid;

	public WireAdvSession( Func<TEnt, IReadOnlyList<AdvPort>> inputs, Func<TEnt, IReadOnlyList<AdvPort>> outputs, Func<TEnt, string> classOf, Func<TEnt, bool>? isValid = null )
	{
		inputsOf = inputs;
		outputsOf = outputs;
		this.classOf = classOf;
		this.isValid = isValid ?? (e => true);
	}

	/// <summary>Stage 0 pick inputs, 1 pick the output entity, 2 pick the output.</summary>
	public int Stage { get; private set; }
	/// <summary>The 0-based index into the ports of the entity under the crosshair (Lua CurrentWireIndex - 1).</summary>
	public int Index { get; private set; }
	public TEnt? CurrentEntity { get; private set; }
	public IReadOnlyList<AdvWiring<TEnt>> Wiring => wiring;
	readonly List<AdvWiring<TEnt>> wiring = new();
	/// <summary>Messages for the player (WireLib.AddNotify).</summary>
	public List<string> Messages { get; } = new();
	/// <summary>Set by finishing a wiring: the host should receive <see cref="TakeUpload"/> on the next Think.</summary>
	public bool NeedsUpload { get; private set; }

	readonly Dictionary<object, Dictionary<int, int>> memory = new();
	TEnt? aiming;
	int aimingStage;
	Dictionary<string, int?> autoLookup = new();

	// ---- helpers ----
	IReadOnlyList<AdvPort> Inputs( TEnt e ) => inputsOf( e ) ?? Array.Empty<AdvPort>();
	/// <summary>CachePorts: "Create Wirelink" / "Create Entity" are offered as extra outputs once a WIRELINK / ENTITY input was picked.</summary>
	IReadOnlyList<AdvPort> Outputs( TEnt e )
	{
		var outs = outputsOf( e ) ?? Array.Empty<AdvPort>();
		if ( !ShowWirelink && !ShowEntity ) return outs;
		List<AdvPort>? copy = null;
		if ( ShowWirelink && !outs.Any( o => o.Type == "WIRELINK" ) ) { copy = new( outs ); copy.Add( new AdvPort( CreateWirelink, "WIRELINK" ) ); }
		if ( ShowEntity && !outs.Any( o => (o.Name == "entity" || o.Name == "Create Entity") && o.Type == "ENTITY" ) ) { copy ??= new( outs ); copy.Add( new AdvPort( CreateEntity, "ENTITY" ) ); }
		return copy ?? outs;
	}

	public const string CreateWirelink = "Create Wirelink";
	public const string CreateEntity = "Create Entity";
	public bool ShowWirelink { get; private set; }
	public bool ShowEntity { get; private set; }

	/// <summary>The ports the wheel and the HUD walk for an entity at the current stage.</summary>
	public IReadOnlyList<AdvPort> Listed( TEnt e ) => Stage == 0 ? Inputs( e ) : Outputs( e );

	public static bool IsMatch( string inName, string inType, string outName, string outType, bool checkCreated = false )
	{
		if ( outName == inName && outType == inType ) return true;
		if ( !checkCreated ) return false;
		return (inType == "WIRELINK" && (outName == "wirelink" || outName == "Create Wirelink") && outType == "WIRELINK")
			|| (inType == "ENTITY" && (outName == "entity" || outName == "Create Entity") && outType == "ENTITY");
	}

	AdvWiring<TEnt>? FindWiring( TEnt e, string name, string type ) => wiring.FirstOrDefault( w => w.InputName == name && ReferenceEquals( w.InputEnt, e ) && w.InputType == type );

	public bool IsSelected( TEnt e, AdvPort p ) => FindWiring( e, p.Name, p.Type ) != null;

	void WireStart( TEnt e, Vec3 pos, string name, string type )
	{
		var w = FindWiring( e, name, type );
		if ( w != null ) { wiring.Remove( w ); return; } // already started: the user cancels it
		wiring.Add( new AdvWiring<TEnt> { InputName = name, InputType = type, InputEnt = e, InputPos = pos } );
		if ( type == "WIRELINK" ) ShowWirelink = true;
		else if ( type == "ENTITY" ) ShowEntity = true;
	}

	void WireEnd( AdvWiring<TEnt> w, string outputName ) { w.OutputName = outputName; NeedsUpload = true; }

	/// <summary>Holster: forget everything.</summary>
	public void Reset()
	{
		CurrentEntity = null;
		wiring.Clear();
		Stage = 0;
		NeedsUpload = false;
		ShowWirelink = ShowEntity = false;
	}

	// ---- memorized port index per entity and class (LoadMemorizedIndex) ----
	void Remember( TEnt e, int stage, int idx )
	{
		foreach ( var key in new object[] { e, classOf( e ) } )
		{
			if ( !memory.TryGetValue( key, out var m ) ) memory[key] = m = new();
			m[stage] = idx;
		}
	}

	/// <summary>Per tick with the entity under the crosshair: restores the port index remembered for it.</summary>
	public void LoadMemorizedIndex( TEnt? ent, bool force = false )
	{
		if ( ReferenceEquals( ent, aiming ) && Stage == aimingStage && !force ) return;
		if ( Stage == 2 && !ReferenceEquals( CurrentEntity, ent ) ) return; // aiming away during stage 2 keeps the output index

		if ( aiming != null && isValid( aiming ) && !force ) Remember( aiming, aimingStage, Index );

		if ( ent != null && isValid( ent ) )
		{
			if ( memory.TryGetValue( ent, out var m ) && m.TryGetValue( Stage, out var i ) ) Index = i;
			else if ( memory.TryGetValue( classOf( ent ), out var mc ) && mc.TryGetValue( Stage, out var ic ) ) Index = ic;
			else Index = 0;
			var check = Listed( ent );
			if ( check.Count > 0 ) Index = Math.Clamp( Index, 0, check.Count - 1 );
		}
		aiming = ent;
		aimingStage = Stage;
	}

	// ---- buttons ----
	public void LeftClick( TEnt? ent, Vec3 hitPos, bool shift, bool alt )
	{
		if ( ent != null && isValid( ent ) )
		{
			if ( Stage == 0 )
			{
				var inputs = Inputs( ent );
				if ( inputs.Count == 0 ) return;
				if ( alt )
					foreach ( var p in inputs ) WireStart( ent, hitPos, p.Name, p.Type );
				else
				{
					if ( Index < 0 || Index >= inputs.Count ) return;
					WireStart( ent, hitPos, inputs[Index].Name, inputs[Index].Type );
				}
				if ( !shift ) Stage = 1; // Lua: set at once so the HUD doesn't glitch
				return;
			}
			if ( Stage == 1 )
			{
				var outputs = Outputs( ent );
				if ( outputs.Count == 0 ) return;
				if ( wiring.Count == 0 ) { Stage = 0; return; }

				CurrentEntity = ent;
				BuildAutoLookup( outputs );
				Stage = 2;
				foreach ( var w in wiring ) { w.OutputEnt = ent; w.OutputPos = hitPos; }

				if ( outputs.Count == 1 ) { LeftClick( ent, hitPos, shift, alt ); return; } // only one output: wire it right away

				LoadMemorizedIndex( ent, true );
				// first output matching by name and type, else by type
				int old = Index, port = Index;
				int byName = -1, byType = -1;
				var first = wiring[0];
				do
				{
					if ( outputs[port].Name == first.InputName && outputs[port].Type == first.InputType && byName < 0 ) byName = port;
					if ( outputs[port].Type == first.InputType && byType < 0 ) byType = port;
					port = (port + 1) % outputs.Count;
				} while ( port != old && !(byName >= 0 && byType >= 0) );
				if ( byName >= 0 ) Index = byName;
				else if ( byType >= 0 ) Index = byType;
				return;
			}
		}

		if ( Stage == 2 )
		{
			if ( CurrentEntity == null || !isValid( CurrentEntity ) ) { Stage = 0; return; }
			var outputs = Outputs( CurrentEntity );
			if ( outputs.Count == 0 ) { Stage = 0; return; }
			Index = Math.Clamp( Index, 0, outputs.Count - 1 );

			if ( alt ) // auto-wiring
			{
				int notWired = 0, typeMatched = 0;
				foreach ( var w in wiring )
				{
					var hit = outputs.FirstOrDefault( o => IsMatch( w.InputName, w.InputType, o.Name, o.Type, true ) );
					if ( hit.Name != null ) { WireEnd( w, hit.Name ); continue; }
					if ( autoLookup.TryGetValue( w.InputType, out var idx ) && idx is { } single ) { WireEnd( w, outputs[single].Name ); typeMatched++; }
					else notWired++;
				}
				if ( notWired > 0 ) Messages.Add( $"Could not find a matching name/type for {notWired} inputs. They were not wired." );
				if ( typeMatched > 0 ) Messages.Add( $"Could not find a matching name/type for {typeMatched} inputs. However, a single output of that type was found, which was used instead." );
			}
			else
			{
				int notWired = 0;
				foreach ( var w in wiring )
				{
					if ( outputs[Index].Type == w.InputType ) WireEnd( w, outputs[Index].Name );
					else notWired++;
				}
				if ( notWired > 0 ) Messages.Add( $"The type did not match for {notWired} inputs. They were not wired." );
			}
			Stage = 0;
		}
	}

	void BuildAutoLookup( IReadOnlyList<AdvPort> outputs )
	{
		autoLookup = new();
		for ( int i = 0; i < outputs.Count; i++ )
			autoLookup[outputs[i].Type] = autoLookup.ContainsKey( outputs[i].Type ) ? null : i; // a type seen twice is ambiguous
	}

	/// <summary>Right click: stage 0 and 2 go to the next port, stage 1 adds a wirepoint at the hit (already offset by half the width).</summary>
	public void RightClick( TEnt? ent, Vec3 pointPos )
	{
		if ( Stage == 0 || Stage == 2 ) { Scroll( ent, 1 ); return; }
		if ( ent != null && isValid( ent ) && Stage == 1 )
			foreach ( var w in wiring ) w.Nodes.Add( (ent, pointPos) );
	}

	/// <summary>What Reload asks the host to do.</summary>
	public enum ReloadKind { None, Cancel, Unwire, RemoveSpecialOutputs }

	/// <summary>Reload: at stage 0 unlinks the selected input (alt: all inputs; shift: removes wirelink/entity outputs), else cancels.</summary>
	public (ReloadKind Kind, TEnt? Ent, string[] Names) Reload( TEnt? ent, bool shift, bool alt )
	{
		if ( Stage == 0 && ent != null && isValid( ent ) && (Inputs( ent ).Count > 0 || Outputs( ent ).Count > 0) )
		{
			if ( shift ) return (ReloadKind.RemoveSpecialOutputs, ent, Array.Empty<string>());
			var inputs = Inputs( ent );
			if ( inputs.Count == 0 ) return (ReloadKind.None, null, Array.Empty<string>());
			if ( alt ) return (ReloadKind.Unwire, ent, inputs.Select( p => p.Name ).ToArray());
			return (ReloadKind.Unwire, ent, new[] { inputs[Math.Clamp( Index, 0, inputs.Count - 1 )].Name });
		}
		Reset();
		return (ReloadKind.Cancel, null, Array.Empty<string>());
	}

	/// <summary>Mouse wheel / right click: moves to the next (dir 1) or previous (-1) port; false when there was nothing to scroll.</summary>
	public bool Scroll( TEnt? aimed, int dir )
	{
		var ent = Stage == 0 ? aimed : CurrentEntity;
		if ( ent == null || !isValid( ent ) ) return false;
		var inputs = Inputs( ent );
		var outputs = Outputs( ent );
		if ( inputs.Count == 0 && outputs.Count == 0 ) return false;
		var check = Stage == 0 ? inputs : outputs;
		if ( check.Count == 0 ) return false;

		int old = Index;
		if ( Stage == 2 )
		{
			do { Index = ((Index + dir) % check.Count + check.Count) % check.Count; }
			while ( IsBlocked( check[Index] ) && Index != old );
		}
		else
			Index = ((Index + dir) % check.Count + check.Count) % check.Count;
		return true;
	}

	/// <summary>Stage 2: an output none of the chosen inputs can take is greyed out and skipped by the wheel.</summary>
	public bool IsBlocked( AdvPort output ) => Stage > 0 && wiring.Count > 0 && wiring.All( w => w.InputType != output.Type );

	/// <summary>F while wiring: removes the newest wirepoint of every wire. True when any was removed.</summary>
	public bool UndoWirepoint()
	{
		if ( Stage != 1 ) return false;
		bool any = false;
		foreach ( var w in wiring ) if ( w.Nodes.Count > 0 ) { w.Nodes.RemoveAt( w.Nodes.Count - 1 ); any = true; }
		return any;
	}

	/// <summary>Per tick: follows the held shift key between stages 0 and 1, restores the index for the aimed entity; returns the finished wirings to upload, or null.</summary>
	public List<AdvWiring<TEnt>>? Think( TEnt? aimed, bool shift )
	{
		LoadMemorizedIndex( aimed );
		if ( wiring.Count > 0 && Stage == 0 && !shift ) Stage = 1;
		else if ( wiring.Count > 0 && Stage == 1 && shift ) Stage = 0;

		if ( !NeedsUpload ) return null;
		NeedsUpload = false;
		var done = wiring.Where( w => w.OutputEnt != null && w.OutputName != null && isValid( w.InputEnt ) && isValid( w.OutputEnt ) ).ToList();
		Reset();
		return done;
	}

	/// <summary>The inputs picked so far, for the HUD ("x2" counts of equal names).</summary>
	public IEnumerable<(string Name, string Type, int Count)> Selected()
		=> wiring.GroupBy( w => (w.InputName, w.InputType) ).Select( g => (g.Key.InputName, g.Key.InputType, g.Count()) );
}
