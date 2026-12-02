using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using System.Linq;
using Xunit;

namespace Wire.Tests.Entities;

/// <summary>lua/entities/gmod_wire_button.lua and gmod_wire_dynamic_button.lua, through the engine path (registry device + translated entity).</summary>
public class WireButtonTests
{
	/// <summary>EntityRegistry.Create with the Setup values the tool hands over (keyed by the RegisterEntityClass names).</summary>
	static (WireEntDevice D, T E) Make<T>( WireWorld w, string cls, Dictionary<string, object> s ) where T : Entity
	{
		var d = (WireEntDevice)EntityRegistry.Create( w, cls, s )!;
		return (d, Assert.IsType<T>( d.Scripted ));
	}

	static Dictionary<string, object> Btn( bool toggle, double off, double on, bool entityout = false )
		=> new() { ["toggle"] = toggle, ["value_off"] = off, ["value_on"] = on, ["description"] = "", ["entityout"] = entityout };

	[Fact]
	public void ClassNames()
	{
		var w = new WireWorld();
		Assert.Equal( "gmod_wire_button", Make<GmodWireButton>( w, "gmod_wire_button", Btn( false, 0, 1 ) ).D.ClassName );
		Assert.Equal( "gmod_wire_dynamic_button", Make<GmodWireDynamicButton>( w, "gmod_wire_dynamic_button", new() ).D.ClassName );
		Assert.Equal( "Button", Make<GmodWireButton>( w, "gmod_wire_button", Btn( false, 0, 1 ) ).D.WireDebugName );
	}

	[Fact]
	public void MomentaryPressHoldsWhileUseKeyIsDown()
	{
		var w = new WireWorld();
		var (b, e) = Make<GmodWireButton>( w, "gmod_wire_button", Btn( false, 0, 5 ) );
		Assert.Equal( "(0 - 5) = 0", b.OverlayText );
		Assert.Null( b.Inputs!.GetValueOrDefault( "Set" ) );

		var p = Dev.Player();
		p.Keys.Add( 32 ); // IN_USE
		b.Use( p, null );
		Assert.Equal( 5.0, Dev.N( b ) );
		Assert.True( e.GetOn() );
		Dev.Tick( w, 20 );
		Assert.Equal( 5.0, Dev.N( b ) );
		Assert.Equal( "(0 - 5) = 5", b.OverlayText );

		p.Keys.Clear();
		Dev.Tick( w, 20 );
		Assert.Equal( 0.0, Dev.N( b ) );
		Assert.Null( e.PrevUser );
	}

	[Fact]
	public void PodPressUsesAttackKey()
	{
		var w = new WireWorld();
		var (b, e) = Make<GmodWireButton>( w, "gmod_wire_button", Btn( false, 0, 1 ) );
		var p = Dev.Player();
		p.Keys.Add( 1 ); // IN_ATTACK
		b.Use( p, new FakeEntity( 9, "gmod_wire_pod" ) );
		Assert.Equal( true, e.podpress );
		Dev.Tick( w, 20 );
		Assert.Equal( 1.0, Dev.N( b ) );
		p.Keys.Clear();
		Dev.Tick( w, 20 );
		Assert.Equal( 0.0, Dev.N( b ) );
	}

	[Fact]
	public void ToggleStaysOnAndSetInputSwitches()
	{
		var w = new WireWorld();
		var (b, _) = Make<GmodWireButton>( w, "gmod_wire_button", Btn( true, 0, 3 ) );
		var p = Dev.Player();
		p.Keys.Add( 32 );
		b.Use( p, null );
		p.Keys.Clear();
		Dev.Tick( w, 20 ); // released: stays on (toggle) but PrevUser is dropped
		Assert.Equal( 3.0, Dev.N( b ) );
		b.Use( p, null ); // second use turns it off
		Assert.Equal( 0.0, Dev.N( b ) );

		var set = Dev.Drive( b, "Set" );
		Dev.Set( set, 1.0 );
		Assert.Equal( 3.0, Dev.N( b ) );
		Dev.Set( set, 0.0 );
		Assert.Equal( 0.0, Dev.N( b ) );
	}

	[Fact]
	public void EntityOutputReportsThePresser()
	{
		var w = new WireWorld();
		var (b, _) = Make<GmodWireButton>( w, "gmod_wire_button", Btn( false, 0, 1, true ) );
		Assert.Equal( new[] { "Out", "EntID", "Entity" }, WireLib.Sorted( b.Outputs ).Select( o => o.Name ).ToArray() );
		Assert.Equal( "ENTITY", b.Outputs!["Entity"].Type );
		var p = Dev.Player( 12 );
		p.Keys.Add( 32 );
		b.Use( p, null );
		Assert.Equal( 12.0, Dev.N( b, "EntID" ) );
		Assert.Same( WireEntityRef.Of( p ), Dev.Out( b, "Entity" ) );
		p.Keys.Clear();
		Dev.Tick( w, 20 );
		Assert.Equal( 0.0, Dev.N( b, "EntID" ) );
		Assert.Same( WireEntityRef.Null, Dev.Out( b, "Entity" ) );
	}

	[Fact]
	public void SettingsRoundTrip()
	{
		var w = new WireWorld();
		var (b, _) = Make<GmodWireButton>( w, "gmod_wire_button", new Dictionary<string, object> { ["toggle"] = true, ["value_on"] = 7.0, ["value_off"] = 2.0 } );
		Assert.Equal( "(2 - 7) = 2", b.OverlayText );
		Assert.True( (bool)b.Settings["toggle"] );
		Assert.False( b.Settings.ContainsKey( "description" ) ); // ENT:Setup does not keep it, so the duplicator has nothing to copy
		Assert.Equal( false, b.Settings[WireEntHost.DtPrefix + "On"] );
		Assert.NotNull( b.Inputs!.GetValueOrDefault( "Set" ) );
		var (copy, _) = Make<GmodWireButton>( w, "gmod_wire_button", b.Settings );
		Assert.Equal( "(2 - 7) = 2", copy.OverlayText );
	}

	[Fact]
	public void LeverFollowsTheStateOnTheClient()
	{
		var w = new WireWorld();
		var (b, e) = Make<GmodWireButton>( w, "gmod_wire_button", Btn( true, 0, 1 ) );
		Assert.Equal( 0.0, e.PosePosition );
		Dev.Set( Dev.Drive( b, "Set" ), 1.0 );
		Dev.Tick( w, 40 );
		Assert.Equal( 1.0, e.GetPoseParameter( "switch" ) ); // math.Approach to 1 at FrameTime() * 5 per frame
	}

	[Fact]
	public void SwitchModelPlaysItsSequences()
	{
		var w = new WireWorld();
		var d = new WireEntDevice( w, "gmod_wire_button" );
		var gw = GmodWorld.For( w );
		d.ApplySettings( Btn( true, 0, 1 ) );
		var e = (GmodWireButton)d.Scripted!;
		e.SetModel( "models/props/switch001.mdl" );
		e.Switch( true );
		Assert.Equal( 2, e.AnimSeq ); // anims[model][1], the on animation
		e.Switch( false );
		Assert.Equal( 1, e.AnimSeq );
		_ = gw;
	}

	[Fact]
	public void DynamicButtonChangesMaterialAndColour()
	{
		var w = new WireWorld();
		var (b, e) = Make<GmodWireDynamicButton>( w, "gmod_wire_dynamic_button", new Dictionary<string, object>
		{
			["toggle"] = false, ["value_on"] = 1.0, ["value_off"] = 0.0, ["description"] = "", ["entityout"] = false,
			["material_on"] = "on_mat", ["material_off"] = "off_mat",
			["on_r"] = 0.0, ["on_g"] = 255.0, ["on_b"] = 0.0, ["off_r"] = 255.0, ["off_g"] = 0.0, ["off_b"] = 0.0,
		} );
		Assert.Equal( "off_mat", e.GetMaterial() );
		Assert.Equal( new WireColor( 255, 0, 0, 255 ), e.GetColor() );
		var p = Dev.Player();
		p.Keys.Add( 32 );
		b.Use( p, null );
		Assert.Equal( 1.0, Dev.N( b ) );
		Assert.Equal( "on_mat", e.GetMaterial() );
		Assert.Equal( new WireColor( 0, 255, 0, 255 ), e.GetColor() );
		Dev.Tick( w, 1 );
		Assert.Equal( "(0 - 1) = 1", b.OverlayText );
		Assert.Equal( 255.0, b.Settings["on_g"] );
	}
}
