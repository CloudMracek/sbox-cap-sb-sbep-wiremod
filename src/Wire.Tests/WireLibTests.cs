using System.Collections.Generic;
using Wire;
using Xunit;

namespace Wire.Tests;

/// <summary>A minimal device: records triggers and can forward an input to an output.</summary>
class Probe : WireNode
{
	public readonly List<(string, object)> Got = new();
	public bool Forward;
	public Probe( WireWorld w, string[] ins, string[] outs, string[]? itypes = null, string[]? otypes = null ) : base( w )
	{
		WireLib.CreateInputs( this, ins, itypes );
		WireLib.CreateOutputs( this, outs, otypes );
	}
	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		Got.Add( (name, value) );
		if ( Forward ) WireLib.TriggerOutput( this, "Out", value, iter );
	}
}

public class WireLibTests
{
	[Theory]
	[InlineData( "A", "A", null, "NORMAL" )]
	[InlineData( "Pos [VECTOR]", "Pos", null, "VECTOR" )]
	[InlineData( "On (Turns it on)", "On", "Turns it on", "NORMAL" )]
	[InlineData( "Dir (Direction) [ANGLE]", "Dir", "Direction", "ANGLE" )]
	public void ParsePortName( string decl, string name, string? desc, string type )
	{
		var r = WireLib.ParsePortName( decl, "NORMAL", null );
		Assert.Equal( (name, desc, type), r );
	}

	[Fact]
	public void LinkPushesCurrentValueAndPropagates()
	{
		var w = new WireWorld();
		var a = new Probe( w, new string[0], new[] { "Out" } );
		var b = new Probe( w, new[] { "In" }, new string[0] );
		WireLib.TriggerOutput( a, "Out", 5.0 );
		Assert.Null( WireLib.Link( b, "In", a, "Out" ) );
		Assert.Equal( 5.0, b.Inputs!["In"].Value );
		WireLib.TriggerOutput( a, "Out", 7.0 );
		Assert.Equal( new[] { ("In", (object)5.0), ("In", 7.0) }, b.Got );
	}

	[Fact]
	public void UnchangedOutputDoesNotFire()
	{
		var w = new WireWorld();
		var a = new Probe( w, new string[0], new[] { "Out" } );
		var b = new Probe( w, new[] { "In" }, new string[0] );
		WireLib.Link( b, "In", a, "Out" );
		WireLib.TriggerOutput( a, "Out", 0.0 );
		WireLib.TriggerOutput( a, "Out", 0.0, force: false );
		Assert.Single( b.Got ); // only the push on link
	}

	[Fact]
	public void TypeMismatchRefused()
	{
		var w = new WireWorld();
		var a = new Probe( w, new string[0], new[] { "Out" }, otypes: new[] { "VECTOR" } );
		var b = new Probe( w, new[] { "In" }, new string[0] );
		Assert.Equal( "Data Type Mismatch! Input takes NORMAL and Output gives VECTOR", WireLib.Link( b, "In", a, "Out" ) );
	}

	[Fact]
	public void InvalidValueBecomesZero()
	{
		var w = new WireWorld();
		var b = new Probe( w, new[] { "In" }, new string[0] );
		WireLib.TriggerInput( b, "In", "text" );
		Assert.Equal( 0.0, b.Inputs!["In"].Value );
	}

	[Fact]
	public void FeedbackLoopIsCappedPerTick()
	{
		// Two forwarding nodes in a ring with a changing value: each output may fire 8 times per tick.
		var w = new WireWorld();
		var a = new Probe( w, new[] { "In" }, new[] { "Out" } ) { Forward = false };
		var b = new Inc( w );
		WireLib.Link( b, "In", a, "Out" );
		WireLib.Link( a, "In", b, "Out" );
		a.Forward = true;
		WireLib.TriggerOutput( a, "Out", 1.0 );
		// a fired once directly; the ring then stops when an output limit is used up.
		Assert.InRange( b.Fired, 1, 9 );
		var before = b.Fired;
		w.Tick();
		WireLib.TriggerOutput( a, "Out", 100.0 );
		Assert.True( b.Fired > before );
	}

	class Inc : WireNode
	{
		public int Fired;
		public Inc( WireWorld w ) : base( w ) { WireLib.CreateInputs( this, new[] { "In" } ); WireLib.CreateOutputs( this, new[] { "Out" } ); }
		public override void TriggerInput( string name, object value, OutputIterator? iter )
		{
			Fired++;
			WireLib.TriggerOutput( this, "Out", (double)value + 1, iter );
		}
	}

	[Fact]
	public void BreadthFirstOrder()
	{
		// a -> b1, a -> b2 ; b1 -> c. With the iterator, b2 must see the value before c does.
		var w = new WireWorld();
		var order = new List<string>();
		var a = new Probe( w, new string[0], new[] { "Out" } );
		var b1 = new Rec( w, "b1", order, true );
		var b2 = new Rec( w, "b2", order, false );
		var c = new Rec( w, "c", order, false );
		WireLib.Link( b1, "In", a, "Out" );
		WireLib.Link( b2, "In", a, "Out" );
		WireLib.Link( c, "In", b1, "Out" );
		order.Clear();
		WireLib.TriggerOutput( a, "Out", 3.0 );
		Assert.Equal( new[] { "b1", "b2", "c" }, order );
	}

	class Rec : WireNode
	{
		readonly string tag; readonly List<string> log; readonly bool fwd;
		public Rec( WireWorld w, string tag, List<string> log, bool fwd ) : base( w )
		{
			this.tag = tag; this.log = log; this.fwd = fwd;
			WireLib.CreateInputs( this, new[] { "In" } ); WireLib.CreateOutputs( this, new[] { "Out" } );
		}
		public override void TriggerInput( string name, object value, OutputIterator? iter )
		{
			log.Add( tag );
			if ( fwd ) WireLib.TriggerOutput( this, "Out", value, iter );
		}
	}

	[Fact]
	public void RemoveResetsDownstreamInputs()
	{
		var w = new WireWorld();
		var a = new Probe( w, new string[0], new[] { "Out" } );
		var b = new Probe( w, new[] { "In" }, new string[0] );
		WireLib.Link( b, "In", a, "Out" );
		WireLib.TriggerOutput( a, "Out", 9.0 );
		a.Remove();
		Assert.Equal( 0.0, b.Inputs!["In"].Value );
		Assert.Null( b.Inputs["In"].Src );
	}

	[Fact]
	public void AdjustInputsKeepsLinksAndClearsRetyped()
	{
		var w = new WireWorld();
		var a = new Probe( w, new string[0], new[] { "Out" } );
		var b = new Probe( w, new[] { "A", "B" }, new string[0] );
		WireLib.Link( b, "A", a, "Out" );
		WireLib.Link( b, "B", a, "Out" );
		WireLib.AdjustInputs( b, new[] { "A", "B [VECTOR]", "C" } );
		Assert.Same( a, b.Inputs!["A"].Src );
		Assert.Null( b.Inputs["B"].Src );
		Assert.Equal( Vec3.Zero, b.Inputs["B"].Value );
		WireLib.AdjustInputs( b, new[] { "C" } );
		Assert.False( b.Inputs.ContainsKey( "A" ) );
		Assert.Empty( a.Outputs!["Out"].Connected );
	}

	[Theory]
	[InlineData( 1.0, "1" )]
	[InlineData( 0.1, "0.1" )]
	[InlineData( 1.0 / 3, "0.33333333333333" )]
	[InlineData( 1e20, "1e+20" )]
	[InlineData( -0.0, "-0" )]
	[InlineData( 123456789012.5, "123456789012.5" )]
	public void LuaNumberFormat( double v, string s ) => Assert.Equal( s, Lua.Num( v ) );
}
