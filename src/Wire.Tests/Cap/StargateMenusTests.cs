using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Sg1;
using Wire.Cap.Stargate;
using Wire.Cap.Vgui;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>lua/stargate/vgui/stargatemenus.lua: SAddressSelect, SAddressPanel and the shim pieces they need.</summary>
public class StargateMenusTests
{
	sealed class Rig
	{
		public FakeWorld Game = new();
		public WireWorld W = new();
		public GmodWorld Gw;
		public StargateSg1Cl G;
		public Rig()
		{
			W.Game = Game; W.TickInterval = 0.05;
			Gw = Sg1Classes.Register( W );
			Gw.Enter();
			StargateMenus.Load();
			StargateMenus.StarGate_GetAll.Clear();
			SAddressSelect.Data.Addresses = new(); SAddressSelect.Data.AddressesSuper = new();
			SAddressSelect.Data.Address = ""; SAddressSelect.Data.AddressSuper = ""; SAddressSelect.Data.LastSearchText = ""; SAddressSelect.Data.LastSearchTyped = null;
			G = (StargateSg1Cl)Gw.Create( "stargate_sg1#cl" );
			G.SetNWString( "Group", "M@" );
			G.SetNWString( "Address", "QRSTUV" );
			Gate( G.EntIndex(), "QRSTUV", "M@", "Home" );
		}
		public void Gate( int ent, string address, string group, string name, bool priv = false )
		{
			StargateMenus.StarGate_GetAll[ent] = new Dictionary<string, object?>
			{
				["ent"] = ent, ["groupgate"] = 1, ["address"] = address, ["group"] = group, ["name"] = name,
				["private"] = priv, ["blocked"] = false, ["locale"] = false, ["galaxy"] = false, ["class"] = "stargate_sg1", ["pos"] = new Vec3( 100, 0, 0 ),
			};
		}
	}

	[Fact]
	public void TheListAddsTheGroupLetterForOtherGroupsAndSkipsPrivateAndOwnGates()
	{
		var r = new Rig();
		r.Gate( 900, "ABCDEF", "M@", "Bravo" );
		r.Gate( 901, "GHIJKL", "P@", "Charlie" );
		r.Gate( 902, "MNOPQR", "M@", "Secret", priv: true );
		var sel = (SAddressSelect)vgui.Create( "SAddressSelect" );
		sel.SetSettings( r.G, true, true );
		Assert.False( sel.LocalGate );
		var rows = sel.VGUI.AddressListView.Lines.Values.Select( l => ((string)l.GetColumnText( 1 )!, (string)l.GetColumnText( 2 )!, (string)l.GetColumnText( 4 )!) ).OrderBy( t => t.Item2 ).ToList();
		// SG_VGUI_GLYPHS 0: the address column gets a leading space (ss:SetValue(2," "..ss:GetValue(2)))
		Assert.Equal( new[] { ("ABCDEF#", " ABCDEF", "Bravo"), ("GHIJKLP#", " GHIJKLP", "Charlie") }, rows );
		Assert.Equal( 4, sel.VGUI.AddressListView.Columns.Count );

		// the delayed search: Think runs it 0.5 s after the last key
		SAddressSelect.Data.LastSearchText = "char";
		SAddressSelect.Data.LastSearchTyped = Wire.Gmod.Gmod.CurTime() - 1;
		sel.OnThink();
		Assert.Equal( "GHIJKLP", ( (string)Assert.Single( sel.VGUI.AddressListView.Lines ).Value.GetColumnText( 2 )! ).Trim() );
		Assert.Null( SAddressSelect.Data.LastSearchTyped );
	}

	[Fact]
	public void TheAddressFieldKeepsAllowedUniqueSymbolsAndDialKeepsTheHistory()
	{
		var r = new Rig();
		var sel = (SAddressSelect)vgui.Create( "SAddressSelect" );
		sel.SetSettings( r.G, true, false );
		Assert.True( sel.LocalGate );
		var te = sel.VGUI.AddressMultiChoice.TextEntry;
		te.SetText( "ab-cA#d e f g" );
		te.OnTextChanged!( te );
		Assert.Equal( "ABCDEF", te.GetValueString() ); // duplicates and symbols gone, cut to MaxSymbols (6)

		var dialled = new List<string>();
		sel.OnDial = ( e, a, mode ) => dialled.Add( a );
		sel.DialGate( "abc" ); // too short: the warning sound, no dial
		sel.DialGate( "abcdef" );
		sel.DialGate( "ghijkl" );
		sel.DialGate( "f e d c b a" ); // the same letters as ABCDEF: the old entry goes
		Assert.Equal( new[] { "ABCDEF", "GHIJKL", "FEDCBA" }, dialled );
		Assert.Equal( new string?[] { "FEDCBA", "GHIJKL" }, SAddressSelect.Data.Addresses );
		Assert.Equal( new[] { "FEDCBA", "GHIJKL" }, sel.VGUI.AddressMultiChoice.Choices );
	}

	[Fact]
	public void TheSortCookieIsAStringSoTheDescendingTestFailsOnceItIsSaved()
	{
		var r = new Rig();
		r.Gate( 900, "ABCDEF", "M@", "Bravo" );
		var sel = (SAddressSelect)vgui.Create( "SAddressSelect" );
		sel.SetSettings( r.G, true, true );
		Assert.False( sel.VGUI.AddressListView.Columns[0].GetDescending() ); // no cookie: column 1 sorted descending, so it ascends next
		var col2 = sel.VGUI.AddressListView.Columns[1];
		col2.DoClick!( col2 );
		Assert.Equal( "2", cookie.GetString( "StarGate.SAddressSelect.ColumnSort" ) );
		Assert.NotNull( cookie.GetString( "StarGate.SAddressSelect.ColumnSortDesc" ) );
		col2.SetDescending( false );
		sel.SortColumns();
		Assert.True( col2.GetDescending() ); // desc is false ("1" == 1 is false in Lua), so the column is set to descend next
	}

	[Fact]
	public void TheAddressPanelValidatesAgainstTheOtherGates()
	{
		var r = new Rig();
		r.Gate( 900, "ABCDEF", "M@", "Bravo" );
		var set = new List<(string, string?)>();
		var p = (SAddressPanel)vgui.Create( "SAddressPanel" );
		p.SetSettings( r.G, false );
		p.OnAddressSet = ( e, a, g ) => set.Add( (a, g) );
		var te = p.VGUI.AddressTextEntry;
		te.SetText( "a0bcdda" );
		te.OnTextChanged!( te );
		Assert.Equal( "ABCD", te.GetValueString() ); // [^1-9A-Z]: the 0 and the repeats are dropped
		Assert.Equal( SGLanguage.GetMessage( "stargate_vgui_edit" ), p.VGUI.StatusLabel.Text );

		te.SetText( "fedcba" ); te.OnTextChanged( te ); // the letters of gate 900
		Assert.Equal( SGLanguage.GetMessage( "stargate_vgui_invalid" ), p.VGUI.StatusLabel.Text );
		Assert.Empty( set );

		te.SetText( "xyzwvu" ); te.OnTextChanged( te );
		Assert.Equal( SGLanguage.GetMessage( "stargate_vgui_valid" ), p.VGUI.StatusLabel.Text );
		Assert.Equal( ("XYZWVU", (string?)null), Assert.Single( set ) );
	}

	[Theory]
	[InlineData( null, false )]
	[InlineData( false, false )]
	[InlineData( 0.0, false )]
	[InlineData( "0", false )]
	[InlineData( "false", false )]
	[InlineData( "true", true )]
	[InlineData( "1", true )]
	[InlineData( "yes", true )]
	[InlineData( 1.0, true )]
	public void ToboolFollowsGmod( object? v, bool want ) => Assert.Equal( want, Wire.Gmod.Gmod.tobool( v ) );
}
