using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Ui;

/// <summary>includes/extensions/table.lua: table.SortByMember and the sorted pairs functions, on the ported auxsort; string.lower.</summary>
public class TableSortTests
{
	sealed class Row { public object? Name; }

	[Fact]
	public void SortByMemberIsDescendingUnlessAscIsGivenAndIgnoresCase()
	{
		var rows = new List<Row> { new() { Name = "b" }, new() { Name = "A" }, new() { Name = "c" } };
		table.SortByMember( rows, r => r.Name );
		Assert.Equal( new object?[] { "c", "b", "A" }, rows.Select( r => r.Name ) );
		table.SortByMember( rows, r => r.Name, true );
		Assert.Equal( new object?[] { "A", "b", "c" }, rows.Select( r => r.Name ) );
	}

	[Fact]
	public void SortByMemberPutsRowsWithoutTheMemberLast()
	{
		var rows = new List<Row> { new() { Name = null }, new() { Name = 2.0 }, new() { Name = 1.0 } };
		table.SortByMember( rows, r => r.Name, true );
		Assert.Equal( new object?[] { 1.0, 2.0, null }, rows.Select( r => r.Name ) );
	}

	[Fact]
	public void SortedPairsWalksTheKeysInOrder()
	{
		var t = new Dictionary<double, string> { [3] = "c", [1] = "a", [2] = "b" };
		Assert.Equal( new[] { "a", "b", "c" }, table.SortedPairs( t ).Select( kv => kv.Value ) );
		Assert.Equal( new[] { "c", "b", "a" }, table.SortedPairs( t, true ).Select( kv => kv.Value ) );
	}

	[Fact]
	public void SortedPairsByValueAndByMemberValue()
	{
		var t = new Dictionary<string, double> { ["a"] = 3, ["b"] = 1, ["c"] = 2 };
		Assert.Equal( new[] { "b", "c", "a" }, table.SortedPairsByValue( t ).Select( kv => kv.Key ) );
		Assert.Equal( new[] { "a", "c", "b" }, table.SortedPairsByValue( t, true ).Select( kv => kv.Key ) );
		var m = new Dictionary<int, Row> { [1] = new() { Name = "Zed" }, [2] = new() { Name = "alf" } };
		Assert.Equal( new[] { 2, 1 }, table.SortedPairsByMemberValue( m, r => r.Name ).Select( kv => kv.Key ) );
		Assert.Equal( new[] { 1, 2 }, table.SortedPairsByMemberValue( m, r => r.Name, true ).Select( kv => kv.Key ) );
	}

	[Fact]
	public void LowerOnlyTouchesAsciiLetters()
	{
		Assert.Equal( "Éabc_1", gmstring.lower( "ÉABC_1" ) );
	}
}
