using System.Linq;
using Wire.Cap.ArthurMantle;
using Wire.Cap.GateExtras;
using Wire.Entities;
using Wire.Gmod;
using Xunit;
using static Wire.Gmod.Gmod;

namespace Wire.Tests.Cap;

public class ArthurMantleTests
{
	[Fact]
	public void ClDataDecodesToNinePiecesWithValidCrc()
	{
		var str = util.Decompress( System.Text.Encoding.Latin1.GetString( ArthurMantleClData.Read() ) )!;
		var parts = gmstring.Explode( "||\n\n||", str ).Cast<string>().Where( p => p != "" ).ToList();
		Assert.Equal( 9, parts.Count );
		foreach ( var p in parts )
		{
			var tmp = gmstring.Explode( "|\n|", p ).Cast<string>().ToList();
			Assert.True( tmp.Count > 2 );
			var items = tmp.Skip( 1 ).Take( tmp.Count - 2 ).Select( x => util.Decompress( x )! );
			Assert.Equal( tmp[^1], util.CRC( string.Concat( items ) ) );
		}
	}

	[Fact]
	public void TheSecretCodeWalksThroughTheSteps()
	{
		var w = new WireWorld();
		GateExtrasClasses.Register( w ).Enter();
		var m = (ArthurMantleEntity)ents.Create( "arthur_mantle" );
		m.Spawn();
		Assert.Equal( "H5C?W#3E*", m.GetNWString( "Scr" ) );
		m.TriggerInput( "Secret Code", "wrong" ); // not the code: a new random phase
		Assert.Equal( 0, m.Step );
		Assert.InRange( m.Code.Length, 8, 14 );
		Assert.Equal( m.Code, m.GetNWString( "Phase" ) );

		m.TriggerInput( "Secret Code", m.Code.ToLowerInvariant() ); // v:upper() == Code
		Assert.Equal( 1, m.Step );
		Assert.Equal( 1, m.GetNWInt( "Step" ) );
		var task = m.GetNWString( "Phase" ); // "123+456=?"
		Assert.EndsWith( "=?", task );
		var expr = task[..^2];
		var op = expr.Skip( 1 ).First( c => "+-*".Contains( c ) );
		var parts = expr.Split( op );
		double a = double.Parse( parts[0] ), b = double.Parse( parts[1] );
		var expected = op == '+' ? a + b : op == '-' ? a - b : a * b;
		Assert.Equal( expected.ToString( "0" ), m.Code );

		m.TriggerInput( "Secret Code", m.Code );
		Assert.Equal( 2, m.Step );
		m.TriggerInput( "Secret Code", m.Code );
		Assert.Equal( 3, m.Step );
		Assert.Equal( "", m.Code );
		m.TriggerInput( "Secret Code", "Page3" );
		Assert.Equal( 5, m.GetNWInt( "Step" ) );
	}
}
