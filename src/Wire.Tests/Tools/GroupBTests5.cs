using System.Linq;
using Wire.Entities;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Tools;

public class GroupBTests5
{
	[Fact]
	public void InputSettingsAndDefaultKeygroup()
	{
		var env = GBT.Mk( "input" );
		Assert.Equal( "input", env.Tool.ToolName );
		var s = env.Tool.GetConVars();
		Assert.Equal( 7.0, s["keygroup"] );
		Assert.Equal( 0.0, s["toggle"] );
		Assert.Equal( 0.0, s["value_off"] );
		Assert.Equal( 1.0, s["value_on"] );
		env.ConVars.Set( "keygroup", "3" );
		env.ConVars.Set( "toggle", "1" );
		env.ConVars.Set( "value_off", "-2" );
		env.ConVars.Set( "value_on", "9" );
		var e = GBT.Spawn( env );
		var inp = (GmodWireInput)((WireEntDevice)env.DeviceOf( e )).Scripted!;
		Assert.Equal( 3.0, inp.keygroup );
		Assert.Equal( true, inp.toggle );
		Assert.Equal( -2.0, inp.value_off );
		Assert.Equal( 9.0, inp.value_on );
	}

	[Fact]
	public void InteractivePropSpawnsOnItsModel()
	{
		var env = GBT.Mk( "interactiveprop" );
		Assert.Equal( "interactiveprop", env.Tool.ToolName );
		Assert.Equal( "Interactive Props", env.Tool.PluralName );
		var e = GBT.Spawn( env );
		Assert.IsType<WireInteractiveProp>( env.DeviceOf( e ) );
		Assert.Equal( "models/props_lab/receiver01a.mdl", e.Model );
	}

	[Fact]
	public void KeyboardSettingsAndVehicleLink()
	{
		var env = GBT.Mk( "keyboard" );
		Assert.Equal( "keyboard", env.Tool.ToolName );
		Assert.Equal( "81", env.Tool.ClientConVar["leavekey"] ); // KEY_LALT
		env.ConVars.Set( "sync", "0" );
		var s = env.Tool.GetConVars();
		Assert.Equal( true, s["AutoBuffer"] );
		Assert.Equal( false, s["Synchronous"] );
		Assert.Equal( true, s["EnterKeyAscii"] );
		var ctl = GBT.Spawn( env );
		var kb = (WireKeyboard)env.DeviceOf( ctl );
		Assert.True( kb.AutoBuffer );
		Assert.False( kb.Synchronous );
		var veh = GBT.Prop( 110, true );
		env.Tool.RightClick( GBT.Hit( ctl ) );
		Assert.True( env.Tool.RightClick( GBT.Hit( veh ) ) );
		Assert.Same( veh, kb.Pod );
		Assert.Equal( 0, env.Tool.Stage );
		Assert.True( env.Tool.Reload( GBT.Hit( ctl ) ) );
		Assert.Null( kb.Pod );
	}

	[Fact]
	public void KeypadStoresCrcOfValidPassword()
	{
		var env = GBT.Mk( "keypad" );
		Assert.Equal( "keypad", env.Tool.ToolName );
		Assert.Equal( 10, env.Tool.MaxDefault );
		env.ConVars.Set( "password", "1234" );
		env.ConVars.Set( "secure", "1" );
		var s = env.Tool.GetConVars();
		Assert.Equal( global::Wire.E2.Lib.Hashes.Crc( "1234" ), s["Password"] );
		Assert.Equal( true, s["Secure"] );
		var e = GBT.Spawn( env );
		var kp = (WireKeypad)env.DeviceOf( e );
		Assert.Equal( global::Wire.E2.Lib.Hashes.Crc( "1234" ), kp.Password );
		Assert.True( kp.Secure );
	}

	[Theory]
	[InlineData( "", "Password can only contain numbers 1-9" )]
	[InlineData( "1203", "Password can only contain numbers 1-9" )]
	[InlineData( "12345", "Password cannot be over 4 characters" )]
	public void KeypadRejectsBadPasswords( string password, string message )
	{
		var env = GBT.Mk( "keypad" );
		env.ConVars.Set( "password", password );
		env.Tool.LeftClick( GBT.Hit( GBT.World() ) );
		Assert.Empty( env.Made );
		Assert.Equal( message, env.Notes.Last() );
	}
}
