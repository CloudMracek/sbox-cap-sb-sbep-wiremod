using System.Collections.Generic;
using Wire.Cap.Vgui;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Ui;

/// <summary>vgui/dproperties.lua, prop_generic.lua, prop_boolean.lua, dexpandbutton.lua and CAP's DProperty_CapNumber.</summary>
public class DPropertiesTests
{
	static (GmodWorld W, DFrame F, DProperties P) Make()
	{
		var w = new GmodWorld( new WireWorld { Game = new FakeWorld() } );
		w.Enter();
		DProperty_CapNumber.Register();
		vgui.Roots.Clear();
		var f = (DFrame)vgui.Create( "DFrame" );
		f.SetPos( 50, 50 ); f.SetSize( 400, 300 ); f.MakePopup();
		var p = (DProperties)vgui.Create( "DProperties", f );
		p.SetPos( 0, 30 ); p.SetSize( 380, 200 );
		return (w, f, p);
	}

	[Fact]
	public void CreateRow_makes_the_category_and_the_row_once()
	{
		var (_, _, p) = Make();
		var r1 = p.CreateRow( "Cat", "a" );
		var r2 = p.CreateRow( "Cat", "b" );
		Assert.Same( r1, p.CreateRow( "Cat", "a" ) );
		Assert.NotSame( r1, r2 );
		var cat = p.GetCategory( "Cat" )!;
		Assert.Equal( 2, cat.Rows.Count );
		Assert.Equal( "a", r1.Label.GetText() );
		Assert.Null( p.GetCategory( "nope" ) );
		Assert.True( cat.Expand.GetExpanded() );
		cat.Expand.DoClick!( cat.Expand );
		Assert.False( cat.Container.IsVisible() );
		Assert.False( cat.Expand.GetExpanded() );
	}

	[Fact]
	public void Number_row_reports_typed_values_to_DataChanged_and_caches_SetValue()
	{
		var (_, _, p) = Make();
		var row = p.CreateRow( "Cat", "n" );
		row.Setup( "CapNumber" );
		Assert.IsType<DProperty_CapNumber>( row.Inner );
		object? got = null;
		row.DataChanged = ( r, v ) => got = v;
		row.SetValue( 12.5 );
		Assert.Equal( "12.5", ( (DProperty_CapNumber)row.Inner! ).TextEntry.GetText() );
		row.SetValue( 12.5 ); // cached: no second write
		( (DProperty_CapNumber)row.Inner! ).TextEntry.SetText( "99" );
		row.SetValue( 12.5 );
		Assert.Equal( "99", ( (DProperty_CapNumber)row.Inner! ).TextEntry.GetText() );
		Assert.Null( got ); // not editing: ValueChanged is not forwarded
		row.Inner!.ValueChanged( "7", true );
		Assert.Equal( "7", got );
	}

	[Fact]
	public void Boolean_row_and_readonly_and_unknown_type_fallback()
	{
		var (_, _, p) = Make();
		var b = p.CreateRow( "Cat", "b" );
		b.Setup( "Bool" ); // the NetworkVar shortcut
		Assert.IsType<DProperty_Boolean>( b.Inner );
		b.SetValue( true );
		Assert.True( ( (DCheckBox)b.Inner!.Children[0] ).GetChecked() );
		b.SetValue( 0.0 );
		Assert.False( ( (DCheckBox)b.Inner!.Children[0] ).GetChecked() ); // tobool( 0 ) is false
		var g = p.CreateRow( "Cat", "g" );
		g.Setup( "Generic", new Dictionary<string, object?> { ["readonly"] = true } );
		Assert.False( g.IsEnabled() );
		Assert.False( g.Inner!.IsEnabled() );
		var s = p.CreateRow( "Cat", "s" );
		s.Setup( "String" );
		Assert.IsType<DProperty_Generic>( s.Inner );
		Assert.True( s.IsEnabled() );
	}

	[Fact]
	public void TypeToString_follows_util_lua()
	{
		Assert.Equal( "0", util.TypeToString( 0.0 ) );
		Assert.Equal( "0.1", util.TypeToString( 0.1 ) );
		Assert.Equal( "5.9", util.TypeToString( 5.9 ) );
		Assert.Equal( "-1.49", util.TypeToString( -1.49 ) );
		Assert.Equal( "1.00 2.50 -3.00", util.TypeToString( new Vec3( 1, 2.5, -3 ) ) );
		Assert.Equal( "abc", util.TypeToString( "abc" ) );
		Assert.Equal( "true", util.TypeToString( true ) );
	}
}
