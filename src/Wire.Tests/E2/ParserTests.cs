using System.Linq;
using Wire.E2;
using Xunit;

namespace Wire.Tests.E2;

// Expectations worked out by hand from base/parser.lua.
public class ParserTests
{
	static (BlockNode Ast, Parser Self) Parse( string code )
	{
		var (tokOk, tokens, tok) = Tokenizer.Execute( code );
		Assert.True( tokOk, string.Join( "; ", tok.Errors.Select( e => e.Display() ) ) );
		var (ok, ast, error, self) = Parser.Execute( tokens );
		Assert.True( ok, error?.Display() );
		return (ast!, self);
	}

	static E2Error Fail( string code )
	{
		var (tokOk, tokens, _) = Tokenizer.Execute( code );
		Assert.True( tokOk );
		var (ok, _, error, _) = Parser.Execute( tokens );
		Assert.False( ok );
		return error!;
	}

	static Node Single( string code ) => Assert.Single( Parse( code ).Ast.Stmts );
	static Node Value( string code ) => Assert.IsType<AssignmentNode>( Single( code ) ).Value;

	static string S( Node n ) => n switch
	{
		BinaryNode b => $"({S( b.Lhs )} {E2Lexicon.OperatorName( b.Op )} {S( b.Rhs )})",
		UnaryOpNode u => $"({E2Lexicon.OperatorName( u.Op )} {S( u.Expr )})",
		TernaryNode t => $"({S( t.Cond )} ? {S( t.IfTrue )} : {S( t.IfFalse )})",
		DefaultNode d => $"({S( d.Cond )} ?: {S( d.Rhs )})",
		LiteralNode { Value: double v } => Lua.Num( v ),
		LiteralNode l => $"{l.Type}:{l.Value}",
		IdentNode i => (string)i.Token.Value!,
		_ => n.Variant.ToString(),
	};

	[Fact]
	public void EmptyCode() => Assert.Equal( new Trace( 0, 0, 0, 0 ), Parse( "" ).Ast.Trace );

	[Theory]
	[InlineData( "X = 1 + 2 * 3 ^ 4", "(1 Add (2 Mul (3 Exp 4)))" )]
	[InlineData( "X = 1 - 2 - 3", "((1 Sub 2) Sub 3)" )]
	[InlineData( "X = A | B & C", "(A Or (B And C))" )]
	[InlineData( "X = A || B && C ^^ D", "(A Bor (B Band (C Bxor D)))" )]
	[InlineData( "X = A == B > C << 1", "(A Eq (B Gth (C Bshl 1)))" )]
	[InlineData( "X = A ? B : C ?: D", "(A ? B : (C ?: D))" )]
	[InlineData( "X = -A ^ 2", "((Sub A) Exp 2)" )]
	[InlineData( "X = !!A", "(Not (Not A))" )]
	[InlineData( "X = +A", "A" )]
	[InlineData( "X = (1 + 2) * 3", "((1 Add 2) Mul 3)" )]
	[InlineData( "X = 0xF + 0b11", "(15 Add 3)" )]
	public void Precedence( string code, string expected ) => Assert.Equal( expected, S( Value( code ) ) );

	[Fact]
	public void BinaryTraceSpansOperands()
	{
		var v = Value( "X = A + B" );
		Assert.Equal( NodeVariant.ExprArithmetic, v.Variant );
		Assert.Equal( new Trace( 1, 5, 1, 10 ), v.Trace );
	}

	[Fact]
	public void Literals()
	{
		var c = Assert.IsType<LiteralNode>( Value( "X = 4i" ) );
		Assert.Equal( "c", c.Type );
		Assert.Equal( new double[] { 0, 4 }, (double[])c.Value );
		var j = Assert.IsType<LiteralNode>( Value( "X = 2.5j" ) );
		Assert.Equal( "q", j.Type );
		Assert.Equal( new double[] { 0, 0, 2.5, 0 }, (double[])j.Value );
		var k = Assert.IsType<LiteralNode>( Value( "X = 3k" ) );
		Assert.Equal( new double[] { 0, 0, 0, 3 }, (double[])k.Value );
		var s = Assert.IsType<LiteralNode>( Value( "X = \"hi\"" ) );
		Assert.Equal( ("s", (object)"hi"), (s.Type, s.Value) );
	}

	[Fact]
	public void Assignments()
	{
		var a = Assert.IsType<AssignmentNode>( Single( "A = B[1, number] = 5" ) );
		Assert.Null( a.Local );
		Assert.Equal( new[] { "A", "B" }, a.Targets.Select( t => (string)t.Ident.Value! ) );
		var idx = Assert.Single( a.Targets[1].Indices );
		Assert.Equal( "number", idx.Type!.Value );
		Assert.Equal( "5", S( a.Value ) );
		Assert.Equal( new Trace( 1, 1, 1, 21 ), a.Trace );

		var l = Assert.IsType<AssignmentNode>( Single( "local A = 1" ) );
		Assert.Equal( Keyword.Local, l.Local!.Value );

		var let = Assert.IsType<AssignmentNode>( Single( "let A = B = 2" ) );
		Assert.Equal( 2, let.Targets.Count );
		Assert.Empty( let.Targets[0].Indices );

		// X = Y + 1: Y is first taken as a target, then the parser backtracks and parses it as the value.
		var back = Assert.IsType<AssignmentNode>( Single( "X = Y + 1" ) );
		Assert.Single( back.Targets );
		Assert.Equal( "(Y Add 1)", S( back.Value ) );
	}

	[Fact]
	public void LocalWithoutAssignmentDropsTheKeyword()
	{
		var n = Assert.IsType<IdentNode>( Single( "local A" ) );
		Assert.Equal( NodeVariant.ExprIdent, n.Variant );
	}

	[Fact]
	public void IncDecCompound()
	{
		Assert.Equal( NodeVariant.Increment, Single( "A++" ).Variant );
		Assert.Equal( NodeVariant.Decrement, Single( "A--" ).Variant );
		var c = Assert.IsType<CompoundArithmeticNode>( Single( "A /= 2" ) );
		Assert.Equal( Operator.Div, c.Op );
	}

	[Fact]
	public void Statements()
	{
		var i = Assert.IsType<IfNode>( Single( "if (A) {} elseif (B) {B = 1} else {}" ) );
		Assert.Equal( 3, i.Chain.Count );
		Assert.Null( i.Chain[2].Cond );
		Assert.Single( i.Chain[1].Block.Stmts );
		// Upstream starts the trace at the condition, not the keyword.
		Assert.Equal( new Trace( 1, 5, 1, 37 ), i.Trace );

		var f = Assert.IsType<ForNode>( Single( "for (I = 1, 10, 2) {}" ) );
		Assert.NotNull( f.Step );
		var fe = Assert.IsType<ForeachNode>( Single( "foreach (K:number, V:string = T) {}" ) );
		Assert.Equal( "number", fe.KeyType!.Value );
		Assert.Equal( "string", fe.ValueType.Value );
		var w = Assert.IsType<WhileNode>( Single( "do { break } while (1)" ) );
		Assert.True( w.IsDoWhile );
		Assert.Equal( NodeVariant.Break, Assert.Single( w.Block.Stmts ).Variant );
		var t = Assert.IsType<TryNode>( Single( "try {} catch (E:string) {}" ) );
		Assert.Equal( "string", t.ErrType!.Value );
		var c = Assert.IsType<ConstNode>( Single( "const X = 5" ) );
		Assert.Equal( "X", c.Name.Value );
		var e = Assert.IsType<EventNode>( Single( "event tick() {}" ) );
		Assert.Equal( "tick", e.Name.Value );
	}

	[Fact]
	public void Functions()
	{
		var f = Assert.IsType<FunctionNode>( Single( "function number entity:foo(A, [B C]:string, ...D:array) { return A }" ) );
		Assert.Equal( "number", f.ReturnType!.Value );
		Assert.Equal( "entity", f.MetaType!.Value );
		Assert.Equal( "foo", f.Name.Value );
		Assert.Equal( new[] { "A", "B", "C", "D" }, f.Parameters.Select( p => (string)p.Name.Value! ) );
		Assert.Null( f.Parameters[0].Type );
		Assert.Equal( "string", f.Parameters[2].Type!.Value );
		Assert.True( f.Parameters[3].Variadic );
		// return X stitches to the following token, here the closing curly.
		var ret = Assert.IsType<ReturnNode>( Assert.Single( f.Block.Stmts ) );
		Assert.Equal( new Trace( 1, 59, 1, 69 ), ret.Trace );

		var m = Assert.IsType<FunctionNode>( Single( "function entity:bar() {}" ) );
		Assert.Null( m.ReturnType );
		Assert.Equal( "entity", m.MetaType!.Value );

		var p = Assert.IsType<FunctionNode>( Single( "function plain() {}" ) );
		Assert.Null( p.ReturnType );
		Assert.Equal( "plain", p.Name.Value );

		// The function keyword is accepted as a type (and rewritten into a LowerIdent).
		var fr = Assert.IsType<FunctionNode>( Single( "function function getter() {}" ) );
		Assert.Equal( (TokenVariant.LowerIdent, (object)"function"), (fr.ReturnType!.Variant, fr.ReturnType.Value!) );

		var lam = Assert.IsType<LambdaNode>( Value( "F = function(A:number) { return void }" ) );
		Assert.Single( lam.Parameters );
	}

	[Fact]
	public void DeprecatedNormalAndUntypedGroupWarn()
	{
		var (ast, self) = Parse( "function normal f([A B]) {}" );
		var f = Assert.IsType<FunctionNode>( Assert.Single( ast.Stmts ) );
		Assert.Equal( "number", f.ReturnType!.Value );
		Assert.Equal( new[] { "Use of deprecated type [normal]", "You should explicitly mark the type of these parameters" }, self.Warnings.Select( w => w.Message ) );
		Assert.Equal( "number", self.Warnings[0].QuickFix![0].Replace );
	}

	[Fact]
	public void Switch()
	{
		var s = Assert.IsType<SwitchNode>( Single( "switch (A) { case 1, B = 1 case 2, default, C = 2 }" ) );
		// "case 2, default," gives the block to default and drops case 2.
		Assert.Single( s.Cases );
		Assert.Equal( "1", S( s.Cases[0].Expr ) );
		Assert.Single( s.Default!.Stmts );
	}

	[Fact]
	public void CollectionsAndCalls()
	{
		var kv = Assert.IsType<CollectionNode>( Value( "X = array(1 = 2, 3 = 4)" ) );
		Assert.Equal( NodeVariant.ExprArray, kv.Variant );
		Assert.Equal( 2, kv.Pairs!.Count );
		var pos = Assert.IsType<CollectionNode>( Value( "X = table(1, A == 2)" ) );
		Assert.Equal( NodeVariant.ExprTable, pos.Variant );
		Assert.Equal( 2, pos.Values!.Count );
		Assert.Empty( Assert.IsType<CollectionNode>( Value( "X = array()" ) ).Pairs! );

		var mc = Assert.IsType<MethodCallNode>( Value( "X = E:pos()[1]:foo(1, 2)" ) );
		Assert.Equal( "foo", mc.Method.Value );
		Assert.Equal( NodeVariant.ExprIndex, mc.Expr.Variant );
		Assert.Equal( 2, mc.Args.Count );

		var dc = Assert.IsType<DynCallNode>( Value( "X = F(1)[number]" ) );
		Assert.Equal( "number", dc.ReturnType!.Value );
	}

	[Fact]
	public void WireOperatorsAndIncludes()
	{
		var (ast, self) = Parse( "X = $A + ~B + ->C\n#include \"lib/x\"" );
		Assert.Equal( new[] { "A" }, self.DeltaVars );
		Assert.Equal( new[] { "lib/x" }, self.IncludeFiles );
		Assert.Equal( NodeVariant.Include, ast.Stmts[1].Variant );
	}

	[Theory]
	[InlineData( "X = - A", "Negation operator (-) must not be succeeded by whitespace" )]
	[InlineData( "X = 1 +", "Further input required at end of code, incomplete expression" )]
	[InlineData( "A ++", "Increment operator (++) must not be preceded by whitespace" )]
	[InlineData( "local", "Invalid operator (local) must be used for variable declaration." )]
	[InlineData( "switch (A) {}", "Expected case or default in switch block" )]
	[InlineData( "function function() {}", "Identifier expected. \"function\" is a reserved keyword that cannot be used here" )]
	[InlineData( "X = $ A", "Operator ($) must not be succeeded by whitespace" )]
	[InlineData( "X = $", "Operator ($) must be followed by variable" )]
	[InlineData( "A [1]", "Indexing operator ([]) must not be preceded by whitespace" )]
	[InlineData( "E :pos()", "Method operator (:) must not be preceded by whitespace" )]
	[InlineData( "X = > 1", "Greater than or equal to operator (>=) must be preceded by equation or value" )]
	[InlineData( "X = >= 1", "Greater than operator (>) must be preceded by equation or value" )]
	[InlineData( ",A", "Statement separator (,) must not appear multiple times" )]
	[InlineData( "try {}", "Try block must be followed by catch statement" )]
	[InlineData( "foo(A = 1)", "Assignment operator (=) must not be part of equation ( Did you mean == ? )" )]
	[InlineData( "if (A) { B = 1, }", "Statement separator (,) must be suceeded by statement" )]
	[InlineData( "if (A) { B = 1", "Right curly bracket (}) missing, to close block" )]
	[InlineData( "X = 1 ? 2", "Conditional operator (:) must appear after expression to complete conditional" )]
	[InlineData( "function f(...A, B) {}", "Variadic parameter must be final in list" )]
	[InlineData( "X = array(1 = 2 3 = 4)", "Expected comma (,) in between key value arguments" )]
	public void Errors( string code, string message ) => Assert.Equal( message, Fail( code ).Message );

	[Fact]
	public void ErrorTraces()
	{
		Assert.Equal( new Trace( 1, 7, 1, 8 ), Fail( "X = 1 +" ).Trace );
		Assert.Equal( new Trace( 1, 1, 1, 9 ), Fail( "function function() {}" ).Trace );
		// Unexpected tokens are reported at the token itself; booleans are not expressions.
		var b = Fail( "X = true" );
		Assert.Equal( "Unexpected token found (Boolean)", b.Message );
		Assert.Equal( new Trace( 1, 5, 1, 9 ), b.Trace );
		// Missing separator is reported on the previous statement.
		var sep = Fail( "F()[number]:foo()" );
		Assert.Equal( "Statements must be separated by comma (,) or whitespace", sep.Message );
		Assert.Equal( new Trace( 1, 1, 1, 12 ), sep.Trace );
	}

	[Theory]
	[InlineData( "return 5" )] // stitches to self:At(), which is nil at the end of the code
	[InlineData( "X = 1\nreturn A + 1" )]
	public void InternalErrors( string code )
	{
		var e = Fail( code );
		Assert.Equal( E2Debug.InternalError, e.Message );
		Assert.Null( e.Trace );
	}

	[Fact]
	public void StrayGrammar()
	{
		var e = Fail( "{" );
		Assert.Equal( "Left curly bracket ({) must be part of an if/while/for-statement block", e.Message );
		Assert.Equal( new Trace( 1, 1, 1, 2 ), e.Trace );
	}

	[Fact]
	public void DeepNestingFailsInsteadOfCrashing()
	{
		var code = "X = " + new string( '(', 5000 ) + "1" + new string( ')', 5000 );
		var e = Fail( code );
		Assert.Equal( E2Debug.InternalError, e.Message );
	}
}
