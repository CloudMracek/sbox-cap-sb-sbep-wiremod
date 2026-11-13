using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class WireKeypadTests
{
	static (WireWorld W, WireKeypad K, FakePlayer P) Make( string pass = "2615402659", bool secure = false )
	{
		var w = new WireWorld { Game = new FakeWorld() };
		var k = new WireKeypad( w );
		k.Setup( pass, secure );
		return (w, k, Dev.Player());
	}

	static void Type( WireKeypad k, FakePlayer p, params int[] keys ) { foreach ( var key in keys ) k.Press( p, key ); }

	[Fact]
	public void CorrectCodeGrantsAccessForTwoSeconds()
	{
		var (w, k, p) = Make(); // 2615402659 = util.CRC("1234")
		Assert.Equal( "gmod_wire_keypad", k.ClassName );
		Type( k, p, 1, 2, 3, 4 );
		Assert.Equal( "1234", k.DisplayText );
		k.Press( p, 11 );
		Assert.Equal( "y", k.DisplayText );
		Assert.Equal( 1.0, Dev.N( k, "Valid" ) );
		Assert.Equal( 0.0, Dev.N( k, "Invalid" ) );
		Assert.Equal( -1.0, k.CurrentNum );
		k.Press( p, 5 ); // ignored while the verdict shows
		Assert.Equal( "y", k.DisplayText );

		Dev.Tick( w, 100 ); // ~1.5 s
		Assert.Equal( 1.0, Dev.N( k, "Valid" ) );
		Dev.Tick( w, 100 );
		Assert.Equal( 0.0, Dev.N( k, "Valid" ) );
		Assert.Equal( "", k.DisplayText );
		Assert.Equal( 0.0, k.CurrentNum );
	}

	[Fact]
	public void WrongCodeIsDenied()
	{
		var (w, k, p) = Make();
		Type( k, p, 1, 2, 3, 5, 11 );
		Assert.Equal( "n", k.DisplayText );
		Assert.Equal( 1.0, Dev.N( k, "Invalid" ) );
		Dev.Tick( w, 200 );
		Assert.Equal( 0.0, Dev.N( k, "Invalid" ) );
	}

	[Fact]
	public void AbortClearsAndSecureModeShowsStars()
	{
		var (_, k, p) = Make( secure: true );
		Type( k, p, 7, 8 );
		Assert.Equal( "**", k.DisplayText );
		k.Press( p, 10 );
		Assert.Equal( "", k.DisplayText );
		Assert.Equal( 0.0, k.CurrentNum );
	}

	[Fact]
	public void FiveDigitsAreJudgedWithoutOk()
	{
		var (_, k, p) = Make( pass: "0" );
		Type( k, p, 1, 2, 3, 4 ); // 1234 > 999 on the next press
		k.Press( p, 5 );
		Assert.Equal( "n", k.DisplayText );
	}

	[Fact]
	public void FarAwayPlayersAndUnsetKeypadsAreIgnored()
	{
		var (_, k, p) = Make();
		p.ShootPos = new Vec3( 100, 0, 0 ); // keypad is at the origin
		k.Press( p, 1 );
		Assert.Equal( "", k.DisplayText );
		p.ShootPos = new Vec3( 64, 0, 0 );
		k.Press( p, 1 );
		Assert.Equal( "1", k.DisplayText );

		var w = new WireWorld { Game = new FakeWorld() };
		var unset = new WireKeypad( w );
		unset.Press( p, 1 );
		Assert.Equal( "", unset.DisplayText );
	}
}
