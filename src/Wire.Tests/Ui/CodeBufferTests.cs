using System.Linq;
using Wire.Editor;
using Xunit;

namespace Wire.Tests.Ui;

public class CodeBufferTests
{
	static CodeBuffer B( string t = "" ) => new( t );

	[Fact]
	public void TypeAndUndoGroupsRuns()
	{
		var b = B();
		foreach ( var c in "hello" ) b.Type( c );
		Assert.Equal( "hello", b.Text );
		b.Undo();
		Assert.Equal( "", b.Text );
		b.Redo();
		Assert.Equal( "hello", b.Text );
	}

	[Fact]
	public void NewlineKeepsIndentAndOpensBlock()
	{
		var b = B( "if(1){" );
		b.DocumentEnd( false );
		b.Newline();
		Assert.Equal( "if(1){\n    ", b.Text );
		b.Type( 'x' ); b.Newline();
		Assert.Equal( "    ", b.Line( 2 ) );
	}

	[Fact]
	public void BackspaceRemovesIndentBlock()
	{
		var b = B( "        x" );
		b.SetCaret( new TextPos( 0, 8 ) );
		b.Backspace( false );
		Assert.Equal( "    x", b.Text );
	}

	[Fact]
	public void TabAndIndentSelection()
	{
		var b = B( "a\nb" );
		b.Tab( false );
		Assert.Equal( "    a\nb", b.Text );
		b.SelectAll(); b.Tab( false );
		Assert.Equal( "        a\n    b", b.Text );
		b.Tab( true );
		Assert.Equal( "    a\nb", b.Text );
	}

	[Fact]
	public void SelectionReplaceAndCut()
	{
		var b = B( "hello world" );
		b.SetSelection( new TextPos( 0, 0 ), new TextPos( 0, 5 ) );
		Assert.Equal( "hello", b.Cut() );
		Assert.Equal( " world", b.Text );
		b.Paste( "a\nb" );
		Assert.Equal( "a\nb world", b.Text );
		Assert.Equal( new TextPos( 1, 1 ), b.Caret );
	}

	[Fact]
	public void MovementWordsAndVertical()
	{
		var b = B( "abc def\nxy" );
		b.SetCaret( new TextPos( 0, 7 ) );
		b.MoveVertical( 1, false );
		Assert.Equal( new TextPos( 1, 2 ), b.Caret );
		b.MoveVertical( -1, false );
		Assert.Equal( new TextPos( 0, 7 ), b.Caret );
		b.MoveLeft( false, true );
		Assert.Equal( new TextPos( 0, 4 ), b.Caret );
		b.MoveRight( false, true );
		Assert.Equal( new TextPos( 0, 7 ), b.Caret );
	}

	[Fact]
	public void FindReplace()
	{
		var b = B( "foo Foo bar foo" );
		var o = new FindOptions();
		Assert.True( b.Find( "foo", o ) );
		Assert.Equal( new TextPos( 0, 3 ), b.Selection.End );
		Assert.True( b.Find( "foo", o ) );
		Assert.Equal( new TextPos( 0, 4 ), b.Selection.Start );
		Assert.Equal( 3, b.ReplaceAll( "foo", "x", o ) );
		Assert.Equal( "x x bar x", b.Text );
		Assert.False( b.Find( "nope", o ) );
	}

	[Fact]
	public void BracketMatchSkipsStringsAndComments()
	{
		var b = B( "f(\")\" # )\n)" );
		b.SetCaret( new TextPos( 0, 2 ) );
		var m = b.BracketMatch();
		Assert.NotNull( m );
		Assert.Equal( new TextPos( 1, 0 ), m!.Value.B );
	}

	[Fact]
	public void CommentToggle()
	{
		var b = B( "abc" );
		b.SelectAll(); b.CommentSelection( false );
		Assert.Equal( "#[abc]#", b.Text );
		b.CommentSelection( true );
		Assert.Equal( "abc", b.Text );
	}

	[Fact]
	public void RunsSplitPerLine()
	{
		var b = B( "#[a\nb]# x" );
		Assert.Contains( b.RunsFor( 0 ), r => r.Class == HlClass.Comment );
		Assert.Contains( b.RunsFor( 1 ), r => r.Class == HlClass.Comment );
	}

	[Fact]
	public void HelperFindsFunctions()
	{
		Assert.True( E2Helper.Rows.Count > 500 );
		var r = E2Helper.Search( E2Helper.Rows, "abs" );
		Assert.Contains( r, x => x.Name == "abs" );
		Assert.True( E2Helper.Rows.Any( x => x.Description.Length > 0 ) );
	}
}
