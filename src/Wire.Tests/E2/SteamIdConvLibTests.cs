using Xunit;
using static Wire.Tests.E2.E2Harness;

namespace Wire.Tests.E2;

/// <summary>core/steamidconv.lua; 76561197960265728 is account 0 (universe 1, individual, instance 1).</summary>
public class SteamIdConvLibTests
{
	public static readonly TheoryData<string, string, string> StrCases = new()
	{
		// 76561197960287930 - 76561197960265728 = 22202 = 2 * 11101 + 0
		{ "string steamIDFrom64(string community_id)", "steamIDFrom64(\"76561197960287930\")", "STEAM_0:0:11101" },
		{ "string steamIDFrom64(string community_id)", "steamIDFrom64(\"76561197960287931\")", "STEAM_0:1:11101" },
		{ "string steamIDFrom64(string community_id)", "steamIDFrom64(\"\")", "STEAM_0:0:0" },
		{ "string steamIDFrom64(string community_id)", "steamIDFrom64(\"abc\")", "STEAM_0:0:0" },
		// only the low 32 bits (the account id) are used
		{ "string steamIDFrom64(string community_id)", "steamIDFrom64(\"5\")", "STEAM_0:1:2" },
		{ "string steamIDFrom64(string community_id)", "steamIDFrom64(\" 76561197960287930xyz\")", "STEAM_0:0:11101" },
		{ "string steamIDTo64(string id)", "steamIDTo64(\"STEAM_0:0:11101\")", "76561197960287930" },
		{ "string steamIDTo64(string id)", "steamIDTo64(\"STEAM_1:1:11101\")", "76561197960287931" },
		{ "string steamIDTo64(string id)", "steamIDTo64(\"STEAM_0:0:0\")", "76561197960265728" },
		{ "string steamIDTo64(string id)", "steamIDTo64(\"BOT\")", "0" },
		{ "string steamIDTo64(string id)", "steamIDTo64(\"STEAM_0:0\")", "0" },
		{ "string steamIDTo64(string id)", "steamIDTo64(\"\")", "0" },
	};

	[Theory]
	[MemberData( nameof( StrCases ) )]
	public void Strings( string signature, string expr, string expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, Str( expr ) );
	}
}
