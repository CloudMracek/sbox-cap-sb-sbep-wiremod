using System.Collections.Generic;
using Wire;
using Wire.Gates;
using Xunit;

namespace Wire.Tests;

/// <summary>Drives a gate the way the wire tool would: constant sources wired to its inputs.</summary>
sealed class GateHarness
{
	public readonly WireWorld World = new();
	public readonly WireGate Gate;
	readonly Dictionary<string, Source> sources = new();

	public sealed class Source : WireNode
	{
		public Source( WireWorld w, string type ) : base( w ) => WireLib.CreateOutputs( this, new[] { "Out" }, new[] { type } );
		public override string WireDebugName => "Constant Value";
	}

	public GateHarness( string action, IGameWorld? game = null )
	{
		World.Game = game;
		Gate = new WireGate( World, action );
		Assert.NotNull( Gate.Action );
	}

	/// <summary>Wires a source to the input (once) and sets its value.</summary>
	public GateHarness Set( string input, object value )
	{
		if ( !sources.TryGetValue( input, out var s ) )
		{
			s = new Source( World, Gate.Inputs![input].Type );
			sources[input] = s;
			Assert.Null( WireLib.Link( Gate, input, s, "Out" ) );
		}
		WireLib.TriggerOutput( s, "Out", value );
		return this;
	}

	public object Out( string name = "Out" ) => Gate.Outputs![name].Value;
	public double N( string name = "Out" ) => (double)Out( name );

	public void Tick( int n = 1 ) { for ( int i = 0; i < n; i++ ) World.Tick(); }
}

/// <summary>Tests that flip the static WireGate.LabelShowsInputNames run alone, after the parallel ones, so other overlay tests never see it off.</summary>
[Xunit.CollectionDefinition( "GlobalLabelSetting", DisableParallelization = true )]
public sealed class GlobalLabelSettingCollection { }
