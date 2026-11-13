using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// core/http.lua. The fake world records every http.Fetch; the tests answer it by hand. Bob (the chip owner) is the
/// requesting player. The result is S.
/// </summary>
public class HttpLibTests
{
	public static readonly TheoryData<string, string, string> Cases = new()
	{
		{ "void httpRequest( string url )", "httpRequest(\"http://x\") S = httpRequestUrl()", "http://x" },
		{ "void httpRequest( string url )", "!httpRequest(\"\")", "error: httpRequest cooldown!" },
		{ "void httpRequest( string url )", "!httpRequest(\"a\") httpRequest(\"b\")", "error: httpRequest cooldown!" },
		{ "number httpCanRequest()", "S = \"\" + httpCanRequest() httpRequest(\"a\") S = S + httpCanRequest()", "10" },
		{ "number httpClk()", "S = \"\" + httpClk()", "0" },
		{ "string httpData()", "S = \"[\" + httpData() + \"]\"", "[]" },
		{ "number httpSuccess()", "S = \"\" + httpSuccess()", "0" },
		{ "string httpRequestUrl()", "S = \"[\" + httpRequestUrl() + \"]\"", "[]" },
		{ "string httpUrlEncode(string data)", "S = httpUrlEncode(\"a b+c/d_e~f.g-h&é\")", "a+b%2Bc%2Fd_e~f.g-h%26%C3%A9" },
		{ "string httpUrlDecode(string data)", "S = httpUrlDecode(\"a+b%2Bc%2fd%zz%4\")", "a b+c/d%zz%4" },
		{ "void runOnHTTP( number rohttp )", "runOnHTTP(1) runOnHTTP(0) S = \"ok\"", "ok" },
	};

	[Theory, MemberData( nameof( Cases ) )]
	public void Signature( string signature, string code, string expected )
	{
		_ = signature;
		Assert.Equal( expected, new GameScene().Run( code ) );
	}

	const string Handlers = "|||event httpLoaded(B:string, N:number, U:string) { S = \"L\" + B + N + U + httpSuccess() + httpClk() }\n"
		+ "event httpErrored(E:string, U:string) { S = \"E\" + E + U + httpSuccess() }";

	[Fact]
	public void SuccessFiresHttpLoaded()
	{
		var sc = new GameScene();
		var r = sc.Run( "httpRequest(\"u\")" + Handlers, () => sc.World.Http[0].Ok( "body", 4 ) );
		Assert.Equal( "Lbody4u10", r );
	}

	[Fact]
	public void FailureFiresHttpErrored()
	{
		var sc = new GameScene();
		var r = sc.Run( "httpRequest(\"u\")" + Handlers, () => sc.World.Http[0].Fail( "timedout" ) );
		Assert.Equal( "Etimedoutu0", r );
	}

	[Fact]
	public void RunOnHttpReRunsTheChipWithHttpClk()
	{
		var sc = new GameScene();
		sc.Run( "runOnHTTP(1) httpRequest(\"u\")|||@persist C K\nC++ if (httpClk()) { K = httpSuccess() }", () => sc.World.Http[0].Ok( "b", 1 ) );
		Assert.Equal( 1.0, sc.Chip.GetVar( "K" ) );
	}

	[Fact]
	public void TheCooldownEndsAfterTheDelay()
	{
		var sc = new GameScene();
		sc.Run( "httpRequest(\"u\") S = \"x\"" );
		sc.World.Http[0].Ok( "b", 1 );
		Assert.Equal( 1, sc.World.Http.Count );
		// answered at t = 0: ready again after wire_expression2_http_delay (3 s)
		sc.Wire.SetTime( 2 );
		WireLib.TriggerInput( sc.Chip, "Q", 2.0 );
		sc.Wire.SetTime( 3.5 );
		WireLib.TriggerInput( sc.Chip, "Q", 3.0 );
		Assert.Equal( 2, sc.World.Http.Count );
	}
}
