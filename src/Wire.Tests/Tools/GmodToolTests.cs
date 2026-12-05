using Wire.Tools;
using Xunit;

namespace Wire.Tests.Tools;

/// <summary>gmod_tool's selection: gmod_toolmode written by a click (CC_GMOD_Tool), read by SWEP:Think every frame.</summary>
public class GmodToolTests
{
	[Fact]
	public void NothingClickedKeepsTheModesOwnStool()
	{
		var cv = new GmodTool();
		string stool = "thruster", settings = "force=5";
		Assert.False( cv.Think( ref stool, ref settings ) );
		Assert.Equal( "thruster", stool );
		Assert.Equal( "force=5", settings );
	}

	[Fact]
	public void TheLastClickWinsAcrossTabs()
	{
		var cv = new GmodTool();
		// the Wire tab clicks button, then the CAP tab clicks the creator
		cv.SetSettings( "button", "toggle=1" );
		cv.CC_GMOD_Tool( "button" );
		cv.SetSettings( "cap_creator", "name=stargate_sg1" );
		cv.CC_GMOD_Tool( "cap_creator" );
		string stool = "button", settings = "toggle=1";
		Assert.True( cv.Think( ref stool, ref settings ) );
		Assert.Equal( "cap_creator", stool );
		Assert.Equal( "name=stargate_sg1", settings );
		// writing the convars of another tool (a panel that is open) does not select it
		cv.SetSettings( "button", "toggle=0" );
		Assert.False( cv.Think( ref stool, ref settings ) );
		Assert.Equal( "cap_creator", stool );
	}

	[Fact]
	public void AStoolOverwrittenUnderTheConvarComesBackNextThink()
	{
		// ToolMode.OnEnabled loads the stool cookie, a hotload leaves an old instance: the convar is read again every Think
		var cv = new GmodTool();
		cv.SetSettings( "button", "" );
		cv.CC_GMOD_Tool( "button" );
		string stool = "thruster", settings = "force=5";
		Assert.True( cv.Think( ref stool, ref settings ) );
		Assert.Equal( "button", stool );
		Assert.Equal( "", settings );
		stool = "thruster";
		Assert.True( cv.Think( ref stool, ref settings ) );
		Assert.Equal( "button", stool );
	}

	[Fact]
	public void ANilModeIsIgnored()
	{
		var cv = new GmodTool();
		cv.CC_GMOD_Tool( "button" );
		cv.CC_GMOD_Tool( null );
		Assert.Equal( "button", cv.ToolMode );
	}
}
