using Wire.Cap.Stargate;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>autorun/sg_language_lib.lua translated: the language files of the addon are read, not a table of strings.</summary>
public class SgLanguageTests
{
	[Fact]
	public void TheEnglishFilesAreParsed()
	{
		Assert.Equal( "Address", SGLanguage.GetMessage( "stargate_address" ) );
		Assert.Equal( "Is Galaxy", SGLanguage.GetMessage( "stargate_galaxy" ) );
		Assert.True( SGLanguage.ValidMessage( "stargate_name" ) );
		Assert.Equal( "no_such_key", SGLanguage.GetMessage( "no_such_key" ) );
	}

	[Fact]
	public void TheStringsAreFormattedLikeStringFormat()
	{
		Assert.Equal( "Teleport player\nto base", SGLanguage.GetMessage( "asgardtp_act", "player", "base" ) );
	}

	[Fact]
	public void EveryLanguageHasAName()
	{
		Assert.Equal( "English", SGLanguage.GetLanguageName( "en" ) );
		Assert.Equal( "en", SGLanguage.GetLanguageFromName( "English" ) );
		Assert.Equal( "Error", SGLanguage.GetLanguageName( "xx" ) );
		Assert.True( SGLanguage.CountMessagesInLanguage( "en" ) > 1000 );
	}

	[Fact]
	public void TheMultilineMessagesKeepTheirLines()
	{
		var ini = LANGParser.@new( "lua/data/language/en/stargate_cap.lua" );
		Assert.NotNull( ini );
		Assert.Contains( ini!.messages![1].Values, v => v.Contains( '\n' ) );
	}

	[Fact]
	public void TheGateInfoTextIsBuiltFromTheMessages()
	{
		Assert.Equal( "Address: ABC123 - Group: G1 - Name: N/A", StargateBaseCl.AddressMessage( true, true, true, "stargate_sg1", "ABC123", "G1", "", false ) );
		Assert.Equal( "Address: ABC123 - Type: G1 - Name: x", StargateBaseCl.AddressMessage( true, true, true, "stargate_universe", "ABC123", "G1", "x", false ) );
		Assert.Equal( "Address: ABCDEF - Name: x - Is Galaxy: Yes", StargateBaseCl.AddressMessage( true, true, false, "stargate_sg1", "ABCDEF", "", "x", true ) );
		Assert.Equal( "Address: ABCDEF - Name: x", StargateBaseCl.AddressMessage( true, false, false, "stargate_sg1", "ABCDEF", "", "x", true ) );
		Assert.Null( StargateBaseCl.AddressMessage( true, false, false, "stargate_sg1", "", "", "x", true ) );
	}
}
