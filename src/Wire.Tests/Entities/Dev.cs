using System.Collections.Generic;
using Wire;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

/// <summary>Helpers to drive a wire device the way the wire tool does: a constant source per input, outputs read directly.</summary>
static class Dev
{
	public sealed class Src : WireNode
	{
		public Src( WireWorld w, string type ) : base( w ) => WireLib.CreateOutputs( this, new[] { "Out" }, new[] { type } );
	}

	/// <summary>Wires a fresh source to the input and returns it; WireLib.TriggerOutput(src, "Out", v) drives the input.</summary>
	public static Src Drive( WireNode d, string input )
	{
		var s = new Src( d.World, d.Inputs![input].Type );
		Assert.Null( WireLib.Link( d, input, s, "Out" ) );
		return s;
	}

	public static void Set( Src s, object v ) => WireLib.TriggerOutput( s, "Out", v );

	/// <summary>Sets an input of the device through a driving source (created on first use).</summary>
	public static void Set( WireNode d, Dictionary<string, Src> srcs, string input, object v )
	{
		if ( !srcs.TryGetValue( input, out var s ) ) srcs[input] = s = Drive( d, input );
		Set( s, v );
	}

	public static object Out( WireNode d, string name = "Out" ) => d.Outputs![name].Value;
	public static double N( WireNode d, string name = "Out" ) => (double)d.Outputs![name].Value;

	public static void Tick( WireWorld w, int n = 1 ) { for ( int i = 0; i < n; i++ ) w.Tick(); }

	public static FakePlayer Player( int index = 7 ) => new( index, "Bob" );

	public static T Own<T>( T d, IGamePlayer p ) where T : WireDevice { d.PlayerOverride = p; return d; }
}
