using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gates;

/// <summary>Port of entities/gmod_wire_gate.lua.</summary>
public class WireGate : WireNode, IWireMemory
{
	public override string ClassName => "gmod_wire_gate";
	public string? ActionKey { get; private set; }
	public GateAction? Action { get; private set; }
	public bool NoClip { get; private set; }
	public override string WireDebugName => Action?.Name ?? "Gate";

	/// <summary>Free-form per-gate state (gate.Memory, gate.PrevValue... in Lua). Missing keys read as null, like nil.</summary>
	readonly Dictionary<string, object?> vars = new();
	public object? this[string key]
	{
		get => vars.TryGetValue( key, out var v ) ? v : null;
		set { if ( value == null ) vars.Remove( key ); else vars[key] = value; }
	}

	bool updating;

	public WireGate( WireWorld world ) : base( world )
	{
		WireLib.CreateInputs( this, Array.Empty<string>() );
		WireLib.CreateOutputs( this, Array.Empty<string>() );
	}

	public WireGate( WireWorld world, string action, bool noclip = false ) : this( world ) => Setup( action, noclip );

	/// <summary>ENT:Setup(action, noclip). Unknown or banned actions leave the gate untouched.</summary>
	public void Setup( string action, bool noclip = false )
	{
		var gate = GateActions.Get( action );
		if ( gate == null || gate.IsBanned ) return;

		updating = true;
		ActionKey = action;
		WireLib.AdjustInputs( this, gate.Inputs, gate.InputTypes );
		WireLib.AdjustOutputs( this, gate.Outputs ?? new[] { "Out" }, gate.OutputTypes );
		gate.Reset?.Invoke( this );
		NoClip = noclip;
		Action = gate;
		this["PrevValue"] = null;
		updating = false;
		CalcOutput();
	}

	public override void OnInputWireLink( string iname, string itype, WireNode src, string oname, string otype )
		=> Action?.OnInputWireLink?.Invoke( this, iname, itype, src, oname, otype );

	public override void OnOutputWireLink( string oname, string otype, WireNode dst, string iname, string itype )
		=> Action?.OnOutputWireLink?.Invoke( this, oname, otype, dst, iname, itype );

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( updating ) return;
		if ( Action == null || Action.Timed ) return;
		CalcOutput( iter );
	}

	public override bool WantsThink => Action is { Timed: true };

	public override bool Think()
	{
		if ( Action is { Timed: true } )
		{
			CalcOutput();
			NextThink( World.CurTime + 0.02 );
			return true;
		}
		return false;
	}

	public void CalcOutput( OutputIterator? iter = null )
	{
		var action = Action;
		if ( action == null || Outputs == null ) return;
		var args = GetActionInputs();
		if ( action.Outputs != null && action.OutputMulti != null )
		{
			var result = action.OutputMulti( this, args );
			for ( int k = 0; k < action.Outputs.Length; k++ )
			{
				var name = action.Outputs[k];
				var v = k < result.Length ? result[k] : null;
				WireLib.TriggerOutput( this, name, v ?? WireTypes.GetDefault( Outputs[name].Type ), iter );
			}
		}
		else if ( action.Output != null )
		{
			var v = action.Output( this, args );
			WireLib.TriggerOutput( this, "Out", v ?? WireTypes.GetDefault( Outputs["Out"].Type ), iter );
		}
		UpdateOverlay();
	}

	/// <summary>
	/// Values passed to the gate body. Unconnected inputs read as the type's zero even if a value was
	/// set directly. Compact gates drop unconnected inputs and pad with zeros to CompactInputs.
	/// </summary>
	public object[] GetActionInputs( bool asNames = false )
	{
		var action = Action!;
		var inputs = Inputs!;
		var args = new List<object>();
		if ( action.CompactInputs > 0 )
		{
			foreach ( var v in action.Inputs )
			{
				var name = WireLib.ParsePortName( v, WireTypes.Normal, null ).Name;
				var input = inputs[name];
				if ( input.Src is { IsValid: true } src ) args.Add( asNames ? SourceName( src, v ) : input.Value );
			}
			for ( int i = args.Count; i < action.CompactInputs; i++ )
			{
				if ( asNames ) { args.Add( i < action.Inputs.Length ? action.Inputs[i] : "*Not enough inputs*" ); continue; }
				var name = WireLib.ParsePortName( action.Inputs[i], WireTypes.Normal, null ).Name;
				args.Add( WireTypes.GetDefault( inputs[name].Type ) );
			}
		}
		else
		{
			foreach ( var v in action.Inputs )
			{
				var name = WireLib.ParsePortName( v, WireTypes.Normal, null ).Name;
				var input = inputs[name];
				if ( asNames ) args.Add( input.Src is { IsValid: true } src ? SourceName( src, v ) : v );
				else args.Add( input.Src is { IsValid: true } ? input.Value : WireTypes.GetDefault( input.Type ) );
			}
		}
		// Lua unpacks only #action.inputs values.
		return args.Take( action.Inputs.Length ).ToArray();
	}

	static string SourceName( WireNode src, string fallback ) => src.WireName ?? src.WireDebugName ?? fallback;

	/// <summary>Wire_EnableGateInputValues (default 1): overlay labels show source names instead of input values.</summary>
	public static bool LabelShowsInputNames { get; set; } = true;

	public object GetActionOutputs()
	{
		var action = Action!;
		if ( action.Outputs != null )
			return action.Outputs.ToDictionary( o => o, o => Outputs![o].Value );
		return Outputs!["Out"].Value;
	}

	void UpdateOverlay()
	{
		var action = Action;
		if ( action == null ) { OverlayText = "Invalid gate!"; return; }
		var txt = action.Name;
		if ( action.Label != null )
		{
			try { txt += "\n" + action.Label( GetActionOutputs(), GetActionInputs( LabelShowsInputNames ) ); }
			catch ( Exception e ) when ( e is InvalidCastException or IndexOutOfRangeException or KeyNotFoundException ) { }
		}
		OverlayText = txt;
	}

	public double? ReadCell( double address ) => Action?.ReadCell?.Invoke( this, address );
	public bool WriteCell( double address, double value ) => Action?.WriteCell?.Invoke( this, address, value ) ?? false;
	public bool HasMemory => Action?.ReadCell != null || Action?.WriteCell != null;
	public bool HasReadCell => Action?.ReadCell != null;
	public bool HasWriteCell => Action?.WriteCell != null;
}

/// <summary>
/// The hi-speed memory interface (ENT:ReadCell / ENT:WriteCell). HasReadCell / HasWriteCell are
/// the `ent.ReadCell` existence checks Lua callers make before calling.
/// </summary>
public interface IWireMemory
{
	bool HasReadCell { get; }
	bool HasWriteCell { get; }
	/// <summary>Null is nil.</summary>
	double? ReadCell( double address );
	bool WriteCell( double address, double value );
}
