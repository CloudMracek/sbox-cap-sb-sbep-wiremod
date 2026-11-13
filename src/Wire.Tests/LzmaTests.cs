using System;
using System.Linq;
using System.Text;
using Xunit;

namespace Wire.Tests;

public class LzmaTests
{
	static byte[] Sample( int n, int seed )
	{
		var r = new Random( seed );
		var words = new[] { "wire", "expression2", "chip", "gate", "prop", "entity", "vector", "angle" };
		var sb = new StringBuilder();
		while ( sb.Length < n ) sb.Append( words[r.Next( words.Length )] ).Append( r.Next( 10 ) == 0 ? (char)r.Next( 256 ) : ' ' );
		return Encoding.Latin1.GetBytes( sb.ToString( 0, n ) );
	}

	[Theory]
	[InlineData( 0 )] [InlineData( 1 )] [InlineData( 2 )] [InlineData( 3 )] [InlineData( 100 )] [InlineData( 5000 )] [InlineData( 32768 )]
	public void RoundTrip( int n )
	{
		var data = Sample( n, n );
		var packed = Lzma.Compress( data );
		Assert.Equal( "LZMA", Encoding.ASCII.GetString( packed, 0, 4 ) );
		Assert.Equal( data, Lzma.Decompress( packed ) );
		if ( n >= 5000 ) Assert.True( packed.Length < data.Length );
	}

	[Fact]
	public void BinaryRoundTrip()
	{
		var r = new Random( 7 );
		var data = Enumerable.Range( 0, 4000 ).Select( i => (byte)(i % 3 == 0 ? r.Next( 256 ) : i & 7) ).ToArray();
		Assert.Equal( data, Lzma.Decompress( Lzma.Compress( data ) ) );
	}


	/// <summary>Produced by liblzma (python lzma, raw LZMA1, lc=3 lp=0 pb=2), which uses repeat matches the encoder here never writes.</summary>
	[Fact]
	public void DecodesLiblzmaStream()
	{
		const string hex = "4c5a4d413c020000820000005d00000100002a1a08a2032566f14b78c5a205ff2ee6d9d2201aad34f8e21de84136fadc0669bb3ce410342709ebb366e3ed3788a8f0f3927c9bcaf10d9a4b27b68354c43367bf36d0b3a8c78937d258ec8dcaddd990ed57fd648724890f4973d7c3a412a349de8fa7d1b6a0177afb5ca7b50ab4b357d438c4f576e028f1d724153fffcbf50000";
		var packed = Convert.FromHexString( hex );
		var expected = Encoding.Latin1.GetBytes( string.Concat( Enumerable.Repeat( "The quick brown fox jumps over the lazy dog. ", 6 ) ) + string.Concat( Enumerable.Repeat( "wire expression2 chip ", 10 ) ) )
			.Concat( Enumerable.Range( 0, 40 ).Select( i => (byte)i ) ).Concat( Encoding.Latin1.GetBytes( "The quick brown fox again, wire wire wire." ) ).ToArray();
		Assert.Equal( expected, Lzma.Decompress( packed ) );
	}

	[Fact]
	public void Garbage()
	{
		Assert.Null( Lzma.Decompress( new byte[] { 1, 2, 3 } ) );
		var good = Lzma.Compress( Sample( 300, 1 ) );
		good[0] = (byte)'X';
		Assert.Null( Lzma.Decompress( good ) );
		var cut = Lzma.Compress( Sample( 300, 1 ) ).Take( 25 ).ToArray();
		Assert.Null( Lzma.Decompress( cut ) );
	}

	[Fact]
	public void DumpForInterop()
	{
		if ( Environment.GetEnvironmentVariable( "LZMA_DUMP" ) == null ) return;
		for ( int i = 0; i < 3; i++ )
		{
			var d = Sample( new[] { 10, 3000, 30000 }[i], i );
			System.IO.File.WriteAllBytes( $"/tmp/lz{i}.raw", d );
			System.IO.File.WriteAllBytes( $"/tmp/lz{i}.lz", Lzma.Compress( d ) );
		}
	}
}
