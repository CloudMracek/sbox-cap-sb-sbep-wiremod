using System.Collections.Generic;
using Wire.Gmod;
using Wire.Tests.Space;
using Xunit;

namespace Wire.Tests.Wiremod;

/// <summary>wire/client/cl_modelplug.lua: the file level fills the spawn lists through list.Set and ModelPlug.ListAddModels / ListAddGenerics.</summary>
[Collection( "WireGlobals" )]
public class ClModelplugTests
{
	static GmodWorld Load()
	{
		var w = GmodWorld.For( Sp.W() );
		w.Enter();
		return w;
	}

	[Fact]
	public void TheModelListsHoldTheirModels()
	{
		var w = Load();
		Assert.Equal( "0", w.ConVars["cl_showmodeltextbox"].GetString() );
		Assert.True( list.Get( "WireScreenModels" ).ContainsKey( "models/props_c17/tv_monitor01.mdl" ) );
		Assert.True( list.Get( "Wire_Light_Models" ).ContainsKey( "models/fasteroid/led_nano.mdl" ) );
		Assert.True( list.Get( "Wire_button_Models" ).ContainsKey( "models/bull/buttons/key_switch.mdl" ) ); // after the --animated buttons comment
		Assert.Equal( "k_lab.teleport_heartbeat", list.Get( "WireSounds" )["Heartbeat"] );
	}

	[Fact]
	public void ExternalModelsNeedTheFileAndTheSingletonsSetNil()
	{
		Load();
		Assert.False( list.Get( "Wire_button_Models" ).ContainsKey( "models/props/switch001.mdl" ) ); // file.Exists(v[2], "GAME") is false here
		Assert.Empty( list.Get( "Wire_waypoint_Models" ) ); // list.Set(name, model) with no value stores nil
		Assert.Empty( list.Get( "Wire_control_Models" ) );
	}

	[Fact]
	public void DynamicButtonMaterialsAndCheezesButtons()
	{
		Load();
		var on = (Dictionary<string, object?>)list.Get( "WireDynamicButtonMaterialsOn" )["Clean"]!;
		Assert.Equal( "bull/dynamic_button_clean", on["wire_dynamic_button_material_on"] );
		var off = (Dictionary<string, object?>)list.Get( "WireDynamicButtonMaterialsOff" )["No Material"]!;
		Assert.Equal( "", off["wire_dynamic_button_material_off"] );
		Assert.Equal( true, list.Get( "Wire_button_Models" )["models/cheeze/buttons/button_arm.mdl"] );
		Assert.Equal( true, list.Get( "Wire_button_small_Models" )["models/cheeze/buttons/button_9.mdl"] );
		Assert.IsType<Dictionary<string, object?>>( list.Get( "ButtonModels" )["models/cheeze/buttons/button_0.mdl"] );
	}
}
