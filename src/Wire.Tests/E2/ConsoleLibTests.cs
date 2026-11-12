using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// core/console.lua on the shared <see cref="GameScene"/>. Bob owns the chip. Unless a case starts with '-', Bob has
/// wire_expression2_concmd = 1 and wire_expression2_convar = 1; 'w' sets both whitelists to "alpha,beta" (the concmd one
/// is then "alpha, beta" with a space, which Trim does not touch inside), 'b' makes the game block the command "bad"
/// and the convar "nope". Bob's client has the convars alpha = "7" and gamma = "x".
/// </summary>
public class ConsoleLibTests
{
	public static readonly TheoryData<string, string, string> Cases = new()
	{
		{ "number concmd(string command)", "S = \"\" + concmd(\"alpha 1\")", "1" },
		{ "number concmd(string command)", "concmd(\"say 100%\") S = \"ok\"", "ok" },
		{ "number concmd(string command)", "-!S = \"\" + concmd(\"alpha\")", "error: Concmd is disabled through wire_expression2_concmd" },
		{ "number concmd(string command)", "!S = \"\" + concmd(\"alpha ; ;\" + \"x\":repeat(600))", "error: Concmd is too long!" },
		{ "number concmd(string command)", "b!S = \"\" + concmd(\"bad\")", "error: This concmd is blacklisted by gmod, see https://wiki.facepunch.com/gmod/Blocked_ConCommands" },
		{ "number concmd(string command)", "h!S = \"\" + concmd(\"hooked\")", "error: Command 'hooked' was blocked by the server. " },
		{ "number concmd(string command)", "w!S = \"\" + concmd(\"alpha 1; gamma\")", "error: Command 'gamma' is not whitelisted in wire_expression2_concmd_whitelist" },
		{ "number concmd(string command)", "wS = \"\" + concmd(\"alpha 1; beta \\\"x y\\\"\")", "1" },
		{ "string convar(string cvar)", "S = convar(\"alpha\") + convar(\"gamma\") + convar(\" gamma \") + convar(\"zeta\")", "7x" },
		{ "string convar(string cvar)", "-!S = convar(\"alpha\")", "error: Convar is disabled through wire_expression2_convar" },
		{ "string convar(string cvar)", "b!S = convar(\"nope\")", "error: Convar 'nope' was blocked by the server. " },
		{ "string convar(string cvar)", "w!S = convar(\"gamma\")", "error: Convar 'gamma' is not whitelisted in wire_expression2_convar_whitelist " },
		{ "string convar(string cvar)", "!S = convar(\"\" + \"x\":repeat(600))", "error: Convar is too long!" },
		{ "number convarnum(string cvar)", "S = \"\" + convarnum(\"alpha\") + convarnum(\"gamma\")", "70" },
		{ "number convarnum(string cvar)", "-!S = \"\" + convarnum(\"alpha\")", "error: Convar is disabled through wire_expression2_convar" },
		{ "number maxOfType(string typename)", "S = \"\" + maxOfType(\"props\") + \"/\" + maxOfType(\"wire_holograms\") + \"/\" + maxOfType(\"cars\")", "50/250/0" },
		{ "number playerDamage()", "S = \"\" + playerDamage()", "1" },
	};

	static string Go( GameScene sc, string code )
	{
		bool noInfo = false;
		int i = 0;
		for ( ; i < code.Length && "-wbh".IndexOf( code[i] ) >= 0; i++ )
		{
			switch ( code[i] )
			{
				case '-': noInfo = true; break;
				case 'w':
					sc.Bob.Infos["wire_expression2_concmd_whitelist"] = " alpha,beta ";
					sc.Bob.Infos["wire_expression2_convar_whitelist"] = "alpha,beta";
					break;
				case 'b': sc.World.BlockedCommands.Add( "bad" ); sc.World.BlockedConVars.Add( "nope" ); break;
				case 'h': sc.World.BlockedByHook.Add( "hooked" ); break;
			}
		}
		code = code.Substring( i );
		if ( !noInfo ) { sc.Bob.InfoNums["wire_expression2_concmd"] = 1; sc.Bob.InfoNums["wire_expression2_convar"] = 1; }
		sc.Bob.InfoNums["alpha"] = 7; sc.Bob.Infos["alpha"] = "7"; sc.Bob.Infos["gamma"] = "x";
		sc.World.Cvars["sbox_maxprops"] = 50; sc.World.Cvars["wire_holograms_max"] = 250; sc.World.Cvars["sbox_playershurtplayers"] = 1;
		return sc.Run( code );
	}

	[Theory, MemberData( nameof( Cases ) )]
	public void Signature( string signature, string code, string expected )
	{
		_ = signature;
		Assert.Equal( expected, Go( new GameScene(), code ) );
	}

	[Fact]
	public void PercentSignsAreDoubledBeforeTheCommandIsRun()
	{
		var sc = new GameScene();
		Assert.Equal( "1", Go( sc, "S = \"\" + concmd(\"say 100%\")" ) );
		Assert.Equal( new[] { "say 100%%" }, sc.Bob.ConCommands );
	}
}
