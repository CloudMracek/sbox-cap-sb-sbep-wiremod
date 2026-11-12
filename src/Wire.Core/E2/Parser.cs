using System;
using System.Collections.Generic;

namespace Wire.E2;

/// <summary>
/// base/parser.lua, a line-by-line port. Errors are thrown as <see cref="E2ParseException"/> and caught in
/// <see cref="Execute"/>; places where the Lua would raise a runtime error (indexing a nil token) become the
/// trace-less internal error, as E2Lib.errorHandler does.
/// </summary>
public sealed class Parser
{
	/// <summary>
	/// Nesting limit for expressions and blocks. LuaJIT fails with "stack overflow" (an internal error) at some
	/// depth that depends on frame sizes; C# would crash the process instead, so we stop earlier with the same error.
	/// </summary>
	public const int MaxDepth = 200;

	List<Token> tokens = new();
	int ntokens;
	// 1-based like the Lua.
	int index = 1;
	int depth;
	Dictionary<int, (int Index, Node Node)> cache = new();

	public List<E2Warning> Warnings { get; private set; } = new();
	public HashSet<string> DeltaVars { get; private set; } = new();
	public List<string> IncludeFiles { get; private set; } = new();

	/// <summary>Parser.Execute(tokens): ok, ast or error, delta vars, include files.</summary>
	public static (bool Ok, BlockNode? Ast, E2Error? Error, Parser Self) Execute( List<Token> tokens )
	{
		var p = new Parser();
		try
		{
			return (true, p.Process( tokens ), null, p);
		}
		catch ( E2ParseException e )
		{
			return (false, null, e.Error, p);
		}
		catch ( Exception )
		{
			// A bug in the port; upstream would report the same for a Lua runtime error.
			return (false, null, new E2Error( E2Debug.InternalError, null ), p);
		}
	}

	static E2ParseException Internal() => new( new E2Error( E2Debug.InternalError, null ) );

	bool Eof() => index > ntokens;
	Token? Peek() => index < ntokens ? tokens[index] : null;
	Token? At() => index >= 1 && index <= ntokens ? tokens[index - 1] : null;
	Token? Prev() => index - 1 >= 1 && index - 1 <= ntokens ? tokens[index - 2] : null;

	/// <summary>self:At().trace, failing like Lua when there is no token.</summary>
	Trace AtTrace() => (At() ?? throw Internal()).Trace;
	Trace PrevTrace() => (Prev() ?? throw Internal()).Trace;

	Token? Consume( TokenVariant variant )
	{
		var token = At();
		if ( token == null || token.Variant != variant ) return null;
		index++;
		return token;
	}

	Token? ConsumeValue( TokenVariant variant, object value )
	{
		var token = At();
		if ( token == null || token.Variant != variant || !Equals( token.Value, value ) ) return null;
		index++;
		return token;
	}

	Token? ConsumeTailing( TokenVariant variant, object? value = null )
	{
		var token = At();
		if ( token == null || token.Variant != variant || token.Whitespaced ) return null;
		if ( value != null && !Equals( token.Value, value ) ) return null;
		index++;
		return token;
	}

	Token? ConsumeLeading( TokenVariant variant, object value )
	{
		var token = Peek();
		if ( token == null || token.Whitespaced ) return null;
		var at = At()!;
		if ( at.Variant != variant || !Equals( at.Value, value ) ) return null;
		index++;
		return at;
	}

	Token? Kw( Keyword k ) => ConsumeValue( TokenVariant.Keyword, k );
	Token? Gr( Grammar g ) => ConsumeValue( TokenVariant.Grammar, g );
	Token? Op( Operator o ) => ConsumeValue( TokenVariant.Operator, o );

	E2ParseException Error( string message, Trace? trace = null, IReadOnlyList<QuickFix>? quickFix = null )
		=> new( new E2Error( message, trace ?? PrevTrace(), quickFix ) );

	void Warning( string message, Trace? trace = null, IReadOnlyList<QuickFix>? quickFix = null )
		=> Warnings.Add( new E2Warning( message, trace ?? PrevTrace(), quickFix ) );

	T Assert<T>( T? v, string message, Trace? trace = null ) where T : class
	{
		if ( v == null ) throw new E2ParseException( new E2Error( message, trace ?? PrevTrace() ) );
		return v;
	}

	void Assert( bool v, string message, Trace? trace = null )
	{
		if ( !v ) throw new E2ParseException( new E2Error( message, trace ?? PrevTrace() ) );
	}

	void Enter()
	{
		if ( ++depth > MaxDepth ) throw Internal();
	}

	public BlockNode Process( List<Token> tokens )
	{
		index = 1; this.tokens = tokens; ntokens = tokens.Count; Warnings = new(); DeltaVars = new(); IncludeFiles = new(); cache = new(); depth = 0;

		var stmts = new List<Node>();
		if ( Eof() ) return new BlockNode( stmts, new Trace( 0, 0, 0, 0 ) );

		while ( true )
		{
			if ( Gr( Grammar.Comma ) != null ) throw Error( "Statement separator (,) must not appear multiple times" );

			var stmt = Stmt() ?? Expr();
			stmts.Add( stmt );

			if ( Eof() ) break;

			if ( Gr( Grammar.Comma ) == null )
				Assert( At()!.Whitespaced, "Statements must be separated by comma (,) or whitespace", stmt.Trace );
		}

		var trace = stmts.Count != 0 ? stmts[0].Trace.Stitch( stmts[^1].Trace ) : new Trace( 1, 1, 1, 1 );
		return new BlockNode( stmts, trace );
	}

	Node Cache( int i, Node n )
	{
		cache[i] = (index, n);
		return n;
	}

	Node Condition()
	{
		Assert( Gr( Grammar.LParen ), "Left parenthesis (() expected before condition" );
		var expr = Expr();
		Assert( Gr( Grammar.RParen ), "Right parenthesis ()) missing, to close condition" );
		return expr;
	}

	Node? Stmt()
	{
		if ( Kw( Keyword.If ) != null )
		{
			var cond = Condition();
			var block = Assert( Block(), "Expected block after if condition" );

			var chain = new List<(Node? Cond, BlockNode Block)> { (cond, block) };
			while ( Kw( Keyword.Elseif ) != null )
			{
				var c = Condition();
				var b = Assert( Block(), "Expected block after elseif condition" );
				chain.Add( (c, b) );
			}

			if ( Kw( Keyword.Else ) != null )
				chain.Add( (null, Assert( Block(), "Expected block after else keyword" )) );

			return new IfNode( chain, cond.Trace.Stitch( PrevTrace() ) );
		}

		if ( Kw( Keyword.While ) != null )
		{
			var trace = PrevTrace();
			var cond = Condition();
			var block = Block();
			return new WhileNode( cond, block, false, trace.Stitch( PrevTrace() ) );
		}

		if ( Kw( Keyword.For ) != null )
		{
			var trace = PrevTrace();
			if ( Gr( Grammar.LParen ) == null ) throw Error( "Left Parenthesis (() must appear before condition" );

			var var = Assert( Consume( TokenVariant.Ident ), "Variable expected for numeric index" );
			Assert( Op( Operator.Ass ), "Assignment operator (=) expected to preceed variable" );

			var start = Expr();
			Assert( Gr( Grammar.Comma ), "Comma (,) expected after start value" );

			var stop = Expr();

			Node? step = null;
			if ( Gr( Grammar.Comma ) != null ) step = Expr();

			Assert( Gr( Grammar.RParen ), "Right parenthesis ()) missing, to close for statement" );

			var block = Block();
			return new ForNode( var, start, stop, step, block, trace.Stitch( PrevTrace() ) );
		}

		if ( Kw( Keyword.Foreach ) != null )
		{
			var trace = PrevTrace();
			Assert( Gr( Grammar.LParen ), "Left parenthesis (() missing after foreach statement" );

			var key = Assert( Consume( TokenVariant.Ident ), "Variable expected to hold the key" );

			Token? keyType = null;
			if ( Op( Operator.Col ) != null ) keyType = Assert( Type(), "Type expected after colon" );

			Assert( Gr( Grammar.Comma ), "Comma (,) expected after key variable" );

			var value = Assert( Consume( TokenVariant.Ident ), "Variable expected to hold the value" );
			Assert( Op( Operator.Col ), "Colon (:) expected to separate type from variable" );

			var valueType = Assert( Type(), "Type expected after colon" );
			Assert( Op( Operator.Ass ), "Equals sign (=) expected after value type to specify table" );

			var table = Expr();

			Assert( Gr( Grammar.RParen ), "Missing right parenthesis after foreach statement" );

			var block = Block();
			return new ForeachNode( key, keyType, value, valueType, table, block, trace.Stitch( PrevTrace() ) );
		}

		if ( Kw( Keyword.Break ) != null ) return new SimpleNode( NodeVariant.Break, PrevTrace() );
		if ( Kw( Keyword.Continue ) != null ) return new SimpleNode( NodeVariant.Continue, PrevTrace() );

		if ( Kw( Keyword.Return ) != null )
		{
			var trace = PrevTrace();
			if ( ConsumeValue( TokenVariant.LowerIdent, "void" ) != null )
				return new ReturnNode( null, trace.Stitch( PrevTrace() ) );
			if ( Gr( Grammar.RCurly ) != null )
			{
				index--;
				return new ReturnNode( null, trace );
			}
			var expr = Expr();
			// Upstream stitches to self:At(), which is nil (an internal error) when the return ends the code.
			return new ReturnNode( expr, trace.Stitch( AtTrace() ) );
		}

		var ident = Consume( TokenVariant.Ident );
		if ( ident != null )
		{
			// Increment / Decrement
			if ( ConsumeTailing( TokenVariant.Operator, Operator.Inc ) != null )
				return new IncDecNode( NodeVariant.Increment, ident, ident.Trace.Stitch( PrevTrace() ) );
			else if ( Op( Operator.Inc ) != null )
				throw Error( "Increment operator (++) must not be preceded by whitespace" );

			if ( ConsumeTailing( TokenVariant.Operator, Operator.Dec ) != null )
				return new IncDecNode( NodeVariant.Decrement, ident, ident.Trace.Stitch( PrevTrace() ) );
			else if ( Op( Operator.Dec ) != null )
				throw Error( "Decrement operator (--) must not be preceded by whitespace" );

			// Compound Assignment
			Operator? compound = Op( Operator.Aadd ) != null ? Operator.Add
				: Op( Operator.Asub ) != null ? Operator.Sub
				: Op( Operator.Amul ) != null ? Operator.Mul
				: Op( Operator.Adiv ) != null ? Operator.Div
				: null;
			if ( compound != null )
			{
				var expr = Expr();
				return new CompoundArithmeticNode( ident, compound.Value, expr, ident.Trace.Stitch( PrevTrace() ) );
			}

			// Didn't match anything. Might be something else.
			index--;
		}

		if ( Kw( Keyword.Const ) != null )
		{
			var trace = PrevTrace();
			var name = Assert( Consume( TokenVariant.Ident ), "Expected variable name after const" );
			Assert( Op( Operator.Ass ), "Expected = for constant declaration" );
			var value = Assert( Expr(), "Expected expression for constant declaration" );
			return new ConstNode( name, value, trace.Stitch( PrevTrace() ) );
		}

		var isLocal = Kw( Keyword.Local ) ?? Kw( Keyword.Let );
		var var_ = Consume( TokenVariant.Ident );
		if ( var_ == null )
		{
			Assert( isLocal == null, "Invalid operator (local) must be used for variable declaration." );
		}
		else
		{
			int revert = index, prev = index;
			var first = isLocal != null ? new List<Index>() : Indices();
			var assignments = new List<AssignTarget> { new( var_, first, (isLocal ?? var_).Trace.Stitch( PrevTrace() ) ) };
			while ( Op( Operator.Ass ) != null )
			{
				var id = Consume( TokenVariant.Ident );
				if ( id != null )
				{
					prev = index;
					var indices = Indices();
					assignments.Add( new AssignTarget( id, indices, id.Trace.Stitch( PrevTrace() ) ) );
				}
				else
				{
					var expr = Expr();
					return new AssignmentNode( isLocal, assignments, expr, (isLocal ?? var_).Trace.Stitch( PrevTrace() ) );
				}
			}

			if ( assignments.Count == 1 )
			{
				// No assignment. Note a consumed local/let keyword stays consumed.
				index = revert - 1;
			}
			else
			{
				// Last 'assignment' is the expression.
				assignments.RemoveAt( assignments.Count - 1 );
				index = prev - 1;
				var expr = Expr();
				return new AssignmentNode( isLocal, assignments, expr, (isLocal ?? var_).Trace.Stitch( PrevTrace() ) );
			}
		}

		// Switch Case
		if ( Kw( Keyword.Switch ) != null )
		{
			var trace = PrevTrace();
			Assert( Gr( Grammar.LParen ), "Left parenthesis (() expected before switch condition" );
			var expr = Expr();
			Assert( Gr( Grammar.RParen ), "Right parenthesis ()) expected before switch condition" );

			Assert( Gr( Grammar.LCurly ), "Left curly bracket ({) expected after switch condition" );

			var cases = new List<(Node Expr, BlockNode Block)>();
			BlockNode? @default = null;
			// Upstream checks for a right *parenthesis* here, so an empty switch body errors below.
			if ( !Eof() && Gr( Grammar.RParen ) == null )
			{
				Assert( Kw( Keyword.Case ) ?? Kw( Keyword.Default ), "Expected case or default in switch block" );
				index--;

				while ( true )
				{
					Node? caseExpr = null;
					var @case = Kw( Keyword.Case );
					if ( @case != null )
					{
						caseExpr = Expr();
						Assert( Gr( Grammar.Comma ), "Comma (,) expected after case condition" );
					}

					var default_ = Kw( Keyword.Default );
					if ( default_ != null )
					{
						Assert( @default == null, "Only one default case (default:) may exist." );
						Assert( Gr( Grammar.Comma ), "Comma (,) expected after default case" );
					}
					else if ( @case == null )
					{
						break;
					}

					if ( Eof() ) throw Error( "Case block is missing after case declaration." );

					var block = new List<Node>();
					while ( true )
					{
						if ( Kw( Keyword.Case ) != null || Kw( Keyword.Default ) != null || Gr( Grammar.RCurly ) != null )
						{
							index--;
							break;
						}
						else if ( Gr( Grammar.Comma ) != null )
						{
							throw Error( "Statement separator (,) must not appear multiple times" );
						}

						var stmt = Stmt() ?? Expr();
						block.Add( stmt );

						if ( Gr( Grammar.Comma ) == null )
						{
							if ( Eof() ) break;
							if ( !At()!.Whitespaced ) throw Error( "Statements must be separated by comma (,) or whitespace", stmt.Trace );
						}
					}

					if ( default_ != null )
					{
						var t = block.Count != 0 ? default_.Trace.Stitch( block[0].Trace ).Stitch( block[^1].Trace ) : default_.Trace;
						@default = new BlockNode( block, t );
					}
					else
					{
						var t = block.Count != 0 ? @case!.Trace.Stitch( block[0].Trace ).Stitch( block[^1].Trace ) : @case!.Trace;
						cases.Add( (caseExpr!, new BlockNode( block, t )) );
					}
				}
			}

			Assert( Gr( Grammar.RCurly ), "Right curly bracket (}) missing, to close switch block" );

			return new SwitchNode( expr, cases, @default, trace.Stitch( PrevTrace() ) );
		}

		// Function definition
		if ( Kw( Keyword.Function ) != null )
		{
			var trace = PrevTrace();
			var typeOrName = Assert( Type(), "Expected function return type or name after function keyword" );

			if ( Op( Operator.Col ) != null )
			{
				// function entity:xyz()
				var name = Assert( Consume( TokenVariant.LowerIdent ), "Expected function name after colon (:)" );
				var ps = Parameters();
				var block = Block();
				return new FunctionNode( null, typeOrName, name, ps, block, trace.Stitch( PrevTrace() ) );
			}

			var metaOrName = Consume( TokenVariant.LowerIdent );
			if ( metaOrName != null )
			{
				if ( Op( Operator.Col ) != null )
				{
					// function void entity:xyz()
					var name = Assert( Consume( TokenVariant.LowerIdent ), "Expected function name after colon (:)" );
					var ps = Parameters();
					var block = Block();
					return new FunctionNode( typeOrName, metaOrName, name, ps, block, trace.Stitch( PrevTrace() ) );
				}
				else
				{
					// function void test()
					var ps = Parameters();
					var block = Block();
					return new FunctionNode( typeOrName, null, metaOrName, ps, block, trace.Stitch( PrevTrace() ) );
				}
			}
			else
			{
				// function test()
				Assert( !Equals( typeOrName.Value, "function" ), "Identifier expected. \"function\" is a reserved keyword that cannot be used here", trace );
				var ps = Parameters();
				var block = Block();
				return new FunctionNode( null, null, typeOrName, ps, block, trace.Stitch( PrevTrace() ) );
			}
		}

		// #include
		if ( Kw( Keyword.Include ) != null )
		{
			var trace = PrevTrace();
			var path = Assert( Consume( TokenVariant.String ), "include path (string) expected after #include" );
			var p = (string)path.Value!;
			IncludeFiles.Add( p );
			return new IncludeNode( p, trace.Stitch( path.Trace ) );
		}

		// Try catch
		if ( Kw( Keyword.Try ) != null )
		{
			var trace = PrevTrace();
			var stmt = Block();

			if ( Kw( Keyword.Catch ) != null )
			{
				if ( Gr( Grammar.LParen ) == null ) throw Error( "Left parenthesis (() expected after catch keyword" );

				var errIdent = Consume( TokenVariant.Ident );
				if ( errIdent == null ) throw Error( "Variable expected after left parenthesis (() in catch statement" );

				Token? ty = null;
				if ( Op( Operator.Col ) != null ) ty = Assert( Type(), "Expected type name after : for error value", trace );

				if ( Gr( Grammar.RParen ) == null ) throw Error( "Right parenthesis ()) missing, to close catch statement" );

				var block = Block();
				return new TryNode( stmt, errIdent, ty, block, trace.Stitch( PrevTrace() ) );
			}
			else
			{
				throw Error( "Try block must be followed by catch statement" );
			}
		}

		// Do while
		if ( Kw( Keyword.Do ) != null )
		{
			var trace = PrevTrace();
			var block = Block();
			Assert( Kw( Keyword.While ), "while expected after do and code block (do {...} )" );
			var cond = Condition();
			return new WhileNode( cond, block, true, trace.Stitch( PrevTrace() ) );
		}

		// Event
		if ( Kw( Keyword.Event ) != null )
		{
			var trace = PrevTrace();
			var name = Assert( Consume( TokenVariant.LowerIdent ), "Expected event name after 'event' keyword" );
			var ps = Parameters();
			var block = Block();
			return new EventNode( name, ps, block, trace.Stitch( PrevTrace() ) );
		}

		return null;
	}

	/// <summary>Parser:Type(). Mutates the token: "normal" becomes "number", the function keyword a LowerIdent.</summary>
	Token? Type()
	{
		var type = Consume( TokenVariant.LowerIdent );
		if ( type != null )
		{
			if ( Equals( type.Value, "normal" ) )
			{
				Warning( "Use of deprecated type [normal]", type.Trace, new[] { new QuickFix( "number", type.Trace ) } );
				type.Value = "number";
			}
		}
		else
		{
			// workaround to allow "function" as type while also being a keyword
			var fn = Kw( Keyword.Function );
			if ( fn != null )
			{
				fn.Value = "function";
				fn.Variant = TokenVariant.LowerIdent;
				return fn;
			}
		}
		return type;
	}

	List<Index> Indices()
	{
		var indices = new List<Index>();
		while ( true )
		{
			var lsb = ConsumeTailing( TokenVariant.Grammar, Grammar.LSquare );
			if ( lsb == null ) break;

			var exp = Expr();

			if ( Gr( Grammar.Comma ) != null )
			{
				var type = Assert( Type(), "Indexing operator ([]) requires a valid type [X, t]" );
				var rsb = Assert( Gr( Grammar.RSquare ), "Right square bracket (]) missing, to close indexing operator [X,t]" );
				indices.Add( new Index( exp, type, lsb.Trace.Stitch( rsb.Trace ) ) );
			}
			else if ( ConsumeTailing( TokenVariant.Grammar, Grammar.RSquare ) != null )
			{
				indices.Add( new Index( exp, null, lsb.Trace.Stitch( PrevTrace() ) ) );
			}
			else
			{
				throw Error( "Indexing operator ([]) must not be preceded by whitespace" );
			}
		}
		return indices;
	}

	BlockNode Block()
	{
		var lcb = Assert( Gr( Grammar.LCurly ), "Left curly bracket ({) expected for block" );

		var stmts = new List<Node>();
		if ( Gr( Grammar.RCurly ) != null ) return new BlockNode( stmts, lcb.Trace.Stitch( PrevTrace() ) );

		Enter();
		if ( !Eof() )
		{
			while ( true )
			{
				if ( Gr( Grammar.Comma ) != null ) throw Error( "Statement separator (,) must not appear multiple times" );
				else if ( Gr( Grammar.RCurly ) != null ) throw Error( "Statement separator (,) must be suceeded by statement" );

				stmts.Add( Stmt() ?? Expr() );

				if ( Gr( Grammar.RCurly ) != null )
				{
					depth--;
					return new BlockNode( stmts, lcb.Trace.Stitch( PrevTrace() ) );
				}

				if ( Gr( Grammar.Comma ) == null )
				{
					if ( Eof() ) break;
					Assert( At()!.Whitespaced, "Statements must be separated by comma (,) or whitespace" );
				}
			}
		}

		throw Error( "Right curly bracket (}) missing, to close block" );
	}

	List<Parameter> Parameters()
	{
		Assert( Gr( Grammar.LParen ), "Left parenthesis (() must appear for function parameters name" );

		var ps = new List<Parameter>();
		if ( Gr( Grammar.RParen ) != null ) return ps;

		while ( true )
		{
			Token? variadic = null;
			if ( Gr( Grammar.LSquare ) != null )
			{
				var temp = new List<Token>();
				do
				{
					temp.Add( Assert( Consume( TokenVariant.Ident ), "Expected parameter name" ) );
				} while ( Gr( Grammar.RSquare ) == null );

				Token? typ = null;
				if ( Op( Operator.Col ) != null ) typ = Assert( Type(), "Expected type after colon (:)" );
				else Warning( "You should explicitly mark the type of these parameters" );

				foreach ( var name in temp ) ps.Add( new Parameter( name, typ, false ) );
			}
			else
			{
				variadic = Op( Operator.Spread );

				var name = Assert( Consume( TokenVariant.Ident ), "Expected parameter name" );
				Token? type = null;
				if ( Op( Operator.Col ) != null ) type = Assert( Type(), "Expected valid parameter type" );

				ps.Add( new Parameter( name, type, variadic != null ) );
			}

			if ( variadic != null )
			{
				Assert( Gr( Grammar.RParen ), "Variadic parameter must be final in list" );
				return ps;
			}
			else if ( Gr( Grammar.Comma ) != null ) { }
			else if ( Gr( Grammar.RParen ) != null ) return ps;
			else throw Error( "Expected comma (,) to separate parameters" );
		}
	}

	Node Expr( bool ignoreAssign = false )
	{
		int startingIndex = index;
		if ( cache.TryGetValue( startingIndex, out var cached ) )
		{
			index = cached.Index;
			return cached.Node;
		}

		Enter();

		// Error for compound operators in expression
		if ( Consume( TokenVariant.Ident ) != null )
		{
			if ( !ignoreAssign && Op( Operator.Ass ) != null )
				throw Error( "Assignment operator (=) must not be part of equation ( Did you mean == ? )" );

			if ( Op( Operator.Aadd ) != null ) throw Error( "Additive assignment operator (+=) must not be part of equation" );
			else if ( Op( Operator.Asub ) != null ) throw Error( "Subtractive assignment operator (-=) must not be part of equation" );
			else if ( Op( Operator.Amul ) != null ) throw Error( "Multiplicative assignment operator (*=) must not be part of equation" );
			else if ( Op( Operator.Adiv ) != null ) throw Error( "Divisive assignment operator (/=) must not be part of equation" );

			index--;
		}

		// Ternary or Default
		Node result;
		var cond = Expr2();
		if ( Op( Operator.Qsm ) != null )
		{
			var ifTrue = Expr();

			// perhaps we want to make sure there is space around this (method bug)
			if ( Op( Operator.Col ) == null ) throw Error( "Conditional operator (:) must appear after expression to complete conditional" );

			var ifFalse = Expr();

			result = Cache( startingIndex, new TernaryNode( cond, ifTrue, ifFalse, cond.Trace.Stitch( ifTrue.Trace ).Stitch( ifFalse.Trace ) ) );
		}
		else if ( Op( Operator.Def ) != null )
		{
			var rhs = Expr();
			result = Cache( startingIndex, new DefaultNode( cond, rhs, cond.Trace.Stitch( rhs.Trace ) ) );
		}
		else
		{
			result = Cache( startingIndex, cond );
		}

		depth--;
		return result;
	}

	// Parser:RecurseLeft(func, variant, tbl), unrolled per precedence level.
	Node RecurseLeft( Func<Node> func, NodeVariant variant, Operator a )
	{
		var lhs = func();
		while ( Op( a ) != null )
		{
			var rhs = func();
			lhs = new BinaryNode( variant, lhs, a, rhs, lhs.Trace.Stitch( rhs.Trace ) );
		}
		return lhs;
	}

	Node RecurseLeft( Func<Node> func, NodeVariant variant, Operator[] tbl )
	{
		var lhs = func();
		bool hit = true;
		while ( hit )
		{
			hit = false;
			foreach ( var op in tbl )
			{
				if ( Op( op ) != null )
				{
					var rhs = func();
					hit = true;
					lhs = new BinaryNode( variant, lhs, op, rhs, lhs.Trace.Stitch( rhs.Trace ) );
					break;
				}
			}
		}
		return lhs;
	}

	static readonly Operator[] EqOps = { Operator.Eq, Operator.Neq };
	static readonly Operator[] CmpOps = { Operator.Gth, Operator.Lth, Operator.Geq, Operator.Leq };
	static readonly Operator[] ShiftOps = { Operator.Bshr, Operator.Bshl };
	static readonly Operator[] AddOps = { Operator.Add, Operator.Sub };
	static readonly Operator[] MulOps = { Operator.Mul, Operator.Div, Operator.Mod };

	Node Expr2() => RecurseLeft( Expr3, NodeVariant.ExprLogicalOp, Operator.Or );
	Node Expr3() => RecurseLeft( Expr4, NodeVariant.ExprLogicalOp, Operator.And );
	Node Expr4() => RecurseLeft( Expr5, NodeVariant.ExprBinaryOp, Operator.Bor );
	Node Expr5() => RecurseLeft( Expr6, NodeVariant.ExprBinaryOp, Operator.Band );
	Node Expr6() => RecurseLeft( Expr7, NodeVariant.ExprBinaryOp, Operator.Bxor );
	Node Expr7() => RecurseLeft( Expr8, NodeVariant.ExprEquals, EqOps );
	Node Expr8() => RecurseLeft( Expr9, NodeVariant.ExprComparison, CmpOps );
	Node Expr9() => RecurseLeft( Expr10, NodeVariant.ExprBitShift, ShiftOps );
	Node Expr10() => RecurseLeft( Expr11, NodeVariant.ExprArithmetic, AddOps );
	Node Expr11() => RecurseLeft( Expr12, NodeVariant.ExprArithmetic, MulOps );
	Node Expr12() => RecurseLeft( Expr13, NodeVariant.ExprArithmetic, Operator.Exp );

	Node Expr13()
	{
		if ( ConsumeLeading( TokenVariant.Operator, Operator.Add ) != null ) return Expr14();
		else if ( Op( Operator.Add ) != null ) throw Error( "Identity operator (+) must not be succeeded by whitespace" );

		if ( ConsumeLeading( TokenVariant.Operator, Operator.Sub ) != null )
		{
			var trace = PrevTrace();
			var exp = Expr14();
			return new UnaryOpNode( Operator.Sub, exp, trace.Stitch( exp.Trace ) );
		}
		else if ( Op( Operator.Sub ) != null ) throw Error( "Negation operator (-) must not be succeeded by whitespace" );

		if ( ConsumeLeading( TokenVariant.Operator, Operator.Not ) != null )
		{
			var trace = PrevTrace();
			Enter();
			var exp = Expr13();
			depth--;
			return new UnaryOpNode( Operator.Not, exp, trace.Stitch( exp.Trace ) );
		}
		else if ( Op( Operator.Not ) != null ) throw Error( "Logical not operator (!) must not be succeeded by whitespace" );

		return Expr14();
	}

	List<Node> Arguments()
	{
		if ( ConsumeTailing( TokenVariant.Grammar, Grammar.LParen ) == null )
		{
			if ( Gr( Grammar.LParen ) != null ) throw Error( "Left parenthesis (() must not be preceded by whitespace" );
			else throw Error( "Left parenthesis (() must appear to start argument list" );
		}

		var arguments = new List<Node>();
		if ( Gr( Grammar.RParen ) != null ) return arguments;

		do
		{
			arguments.Add( Expr() );
		} while ( Gr( Grammar.Comma ) != null );

		if ( Gr( Grammar.RParen ) == null ) throw Error( "Right parenthesis ()) missing, to close argument list" );

		return arguments;
	}

	List<(Node Key, Node Value)>? ArgumentsKV( Grammar startBracket, Grammar endBracket )
	{
		int before = index;
		if ( ConsumeTailing( TokenVariant.Grammar, startBracket ) == null )
		{
			if ( Gr( startBracket ) != null ) throw Error( "Bracket must not be preceded by whitespace" );
			index = before;
			return null;
		}

		if ( Gr( endBracket ) != null ) return new();

		var first = Expr( true );

		if ( Op( Operator.Ass ) == null )
		{
			index = before;
			return null;
		}

		var arguments = new List<(Node Key, Node Value)> { (first, Expr()) };

		if ( Gr( endBracket ) != null ) return arguments;

		while ( true )
		{
			Assert( Gr( Grammar.Comma ), "Expected comma (,) in between key value arguments" );

			var key = Expr();
			Assert( Op( Operator.Ass ), "Assignment operator (=) missing, to complete expression" );
			arguments.Add( (key, Expr()) );

			if ( Gr( endBracket ) != null ) return arguments;
		}
	}

	Node Expr14()
	{
		var expr = Expr15();

		while ( true )
		{
			if ( ConsumeTailing( TokenVariant.Operator, Operator.Col ) != null )
			{
				var fn = ConsumeTailing( TokenVariant.LowerIdent );
				if ( fn == null )
				{
					if ( Consume( TokenVariant.LowerIdent ) != null ) throw Error( "Method operator (:) must not be preceded by whitespace" );
					else throw Error( "Method operator (:) must be followed by method name" );
				}

				var args = Arguments();
				expr = new MethodCallNode( expr, fn, args, expr.Trace.Stitch( PrevTrace() ) );
			}
			else
			{
				var indices = Indices();
				if ( indices.Count > 0 )
				{
					expr = new IndexNode( expr, indices, expr.Trace.Stitch( PrevTrace() ) );
				}
				else if ( Gr( Grammar.LSquare ) != null )
				{
					throw Error( "Indexing operator ([]) must not be preceded by whitespace" );
				}
				else if ( ConsumeTailing( TokenVariant.Grammar, Grammar.LParen ) != null )
				{
					index--;

					var args = Arguments();
					Token? typ = null;

					if ( Gr( Grammar.LSquare ) != null )
					{
						typ = Assert( Type(), "Return type operator ([]) requires a lower case type [type]" );
						if ( Gr( Grammar.RSquare ) == null ) throw Error( "Right square bracket (]) missing, to close return type operator [type]" );
					}

					return new DynCallNode( expr, args, typ, expr.Trace.Stitch( PrevTrace() ) );
				}
				else
				{
					break;
				}
			}
		}

		return expr;
	}

	static readonly (string Sym, Operator Op)[] WireOps = { ("~", Operator.Trg), ("$", Operator.Dlt), ("->", Operator.Imp) };

	Node Expr15()
	{
		if ( Gr( Grammar.LParen ) != null )
		{
			var expr = Expr();
			Assert( Gr( Grammar.RParen ), "Right parenthesis ()) missing, to close grouped equation" );
			return expr;
		}

		var fn = Consume( TokenVariant.LowerIdent );
		if ( fn != null )
		{
			// Transform key value
			if ( Equals( fn.Value, "array" ) || Equals( fn.Value, "table" ) )
			{
				var variant = Equals( fn.Value, "array" ) ? NodeVariant.ExprArray : NodeVariant.ExprTable;
				var kv = ArgumentsKV( Grammar.LParen, Grammar.RParen );
				var values = kv == null ? Arguments() : null;
				return new CollectionNode( variant, values, kv, fn.Trace.Stitch( PrevTrace() ) );
			}

			var args = Arguments();
			return new CallNode( fn, args, fn.Trace.Stitch( PrevTrace() ) );
		}

		var lambda = Kw( Keyword.Function );
		if ( lambda != null )
		{
			var ps = Parameters();
			var block = Assert( Block(), "Expected block to follow function" );
			return new LambdaNode( ps, block, lambda.Trace.Stitch( PrevTrace() ) );
		}

		// Decimal / Hexadecimal / Binary numbers
		var num = Consume( TokenVariant.Decimal ) ?? Consume( TokenVariant.Hexadecimal ) ?? Consume( TokenVariant.Binary );
		if ( num != null ) return new LiteralNode( "n", (double)num.Value!, num.Trace );

		// Complex / Quaternion numbers
		var advNum = Consume( TokenVariant.Complex ) ?? Consume( TokenVariant.Quat );
		if ( advNum != null )
		{
			// adv_num.value:match("^([-+e0-9.]*)(.*)$")
			var text = (string)advNum.Value!;
			int split = 0;
			while ( split < text.Length && (text[split] is '-' or '+' or 'e' or '.' || (text[split] >= '0' && text[split] <= '9')) ) split++;
			var suffix = text.Substring( split );
			var n = (double?)ToNumber( text.Substring( 0, split ) );
			if ( n == null ) throw new E2ParseException( new E2Error( "Malformed numeric literal", PrevTrace() ) );

			string type;
			object value;
			switch ( suffix )
			{
				case "": value = n.Value; type = "n"; break;
				case "i": value = new double[] { 0, n.Value }; type = "c"; break;
				case "j": value = new double[] { 0, 0, n.Value, 0 }; type = "q"; break;
				case "k": value = new double[] { 0, 0, 0, n.Value }; type = "q"; break;
				default: throw Error( "unrecognized numeric suffix " + suffix );
			}

			return new LiteralNode( type, value, advNum.Trace );
		}

		// String
		var str = Consume( TokenVariant.String );
		if ( str != null ) return new LiteralNode( "s", (string)str.Value!, str.Trace );

		// Unary Wiremod Operators
		foreach ( var (sym, wop) in WireOps )
		{
			var op = Op( wop );
			if ( op == null ) continue;

			var ident = ConsumeTailing( TokenVariant.Ident );
			if ( ident == null )
			{
				if ( Consume( TokenVariant.Ident ) != null ) throw Error( "Operator (" + sym + ") must not be succeeded by whitespace" );
				else throw Error( "Operator (" + sym + ") must be followed by variable" );
			}

			// TODO upstream: Delete this and move to analyzer step
			if ( wop == Operator.Dlt ) DeltaVars.Add( (string)ident.Value! );

			return new UnaryWireNode( wop, ident, op.Trace.Stitch( ident.Trace ) );
		}

		// Increment/Decrement
		if ( Consume( TokenVariant.Ident ) != null )
		{
			if ( ConsumeTailing( TokenVariant.Operator, Operator.Inc ) != null ) throw Error( "Increment operator (++) must not be part of equation" );
			else if ( Op( Operator.Inc ) != null ) throw Error( "Increment operator (++) must not be preceded by whitespace" );

			if ( ConsumeTailing( TokenVariant.Operator, Operator.Dec ) != null ) throw Error( "Decrement operator (--) must not be part of equation" );
			else if ( Op( Operator.Dec ) != null ) throw Error( "Decrement operator (--) must not be preceded by whitespace" );

			index--;
		}

		// Variables
		var id = Consume( TokenVariant.Ident );
		if ( id != null ) return new IdentNode( NodeVariant.ExprIdent, id, id.Trace );

		var constant = Consume( TokenVariant.Constant );
		if ( constant != null ) return new IdentNode( NodeVariant.ExprConstant, constant, constant.Trace );

		// Error Messages
		if ( Eof() ) throw Error( "Further input required at end of code, incomplete expression" );

		if ( Op( Operator.Add ) != null ) throw Error( "Addition operator (+) must be preceded by equation or value" );
		else if ( Op( Operator.Sub ) != null ) throw Error( "Subtraction operator (-) must be preceded by equation or value" );
		else if ( Op( Operator.Mul ) != null ) throw Error( "Multiplication operator (*) must be preceded by equation or value" );
		else if ( Op( Operator.Div ) != null ) throw Error( "Division operator (/) must be preceded by equation or value" );
		else if ( Op( Operator.Mod ) != null ) throw Error( "Modulo operator (%) must be preceded by equation or value" );
		else if ( Op( Operator.Exp ) != null ) throw Error( "Exponentiation operator (^) must be preceded by equation or value" );

		else if ( Op( Operator.Ass ) != null ) throw Error( "Assignment operator (=) must be preceded by variable" );
		else if ( Op( Operator.Aadd ) != null ) throw Error( "Additive assignment operator (+=) must be preceded by variable" );
		else if ( Op( Operator.Asub ) != null ) throw Error( "Subtractive assignment operator (-=) must be preceded by variable" );
		else if ( Op( Operator.Amul ) != null ) throw Error( "Multiplicative assignment operator (*=) must be preceded by variable" );
		else if ( Op( Operator.Adiv ) != null ) throw Error( "Divisive assignment operator (/=) must be preceded by variable" );

		else if ( Op( Operator.And ) != null ) throw Error( "Logical and operator (&) must be preceded by equation or value" );
		else if ( Op( Operator.Or ) != null ) throw Error( "Logical or operator (|) must be preceded by equation or value" );

		else if ( Op( Operator.Eq ) != null ) throw Error( "Equality operator (==) must be preceded by equation or value" );
		else if ( Op( Operator.Neq ) != null ) throw Error( "Inequality operator (!=) must be preceded by equation or value" );
		// The next four messages are swapped upstream; kept verbatim.
		else if ( Op( Operator.Gth ) != null ) throw Error( "Greater than or equal to operator (>=) must be preceded by equation or value" );
		else if ( Op( Operator.Lth ) != null ) throw Error( "Less than or equal to operator (<=) must be preceded by equation or value" );
		else if ( Op( Operator.Geq ) != null ) throw Error( "Greater than operator (>) must be preceded by equation or value" );
		else if ( Op( Operator.Leq ) != null ) throw Error( "Less than operator (<) must be preceded by equation or value" );

		else if ( Op( Operator.Inc ) != null ) throw Error( "Increment operator (++) must be preceded by variable" );
		else if ( Op( Operator.Dec ) != null ) throw Error( "Decrement operator (--) must be preceded by variable" );

		else if ( Gr( Grammar.RParen ) != null ) throw Error( "Right parenthesis ()) without matching left parenthesis" );
		else if ( Gr( Grammar.LCurly ) != null ) throw Error( "Left curly bracket ({) must be part of an if/while/for-statement block" );
		else if ( Gr( Grammar.RCurly ) != null ) throw Error( "Right curly bracket (}) without matching left curly bracket" );
		else if ( Gr( Grammar.LSquare ) != null ) throw Error( "Left square bracket ([) must be preceded by variable" );
		else if ( Gr( Grammar.RSquare ) != null ) throw Error( "Right square bracket (]) without matching left square bracket" );

		else if ( Gr( Grammar.Comma ) != null ) throw Error( "Comma (,) not expected here, missing an argument?" );
		else if ( Op( Operator.Col ) != null ) throw Error( "Method operator (:) must not be preceded by whitespace" );
		else if ( Op( Operator.Spread ) != null ) throw Error( "Spread operator (...) must only be used as a function parameter" );

		else if ( Kw( Keyword.If ) != null ) throw Error( "If keyword (if) must not appear inside an equation" );
		else if ( Kw( Keyword.Elseif ) != null ) throw Error( "Else-if keyword (elseif) must be part of an if-statement" );
		else if ( Kw( Keyword.Else ) != null ) throw Error( "Else keyword (else) must be part of an if-statement" );

		var at = At()!;
		throw Error( "Unexpected token found (" + at.Display() + ")", at.Trace );
	}

	/// <summary>
	/// Lua tonumber(s) for the strings "^[-+e0-9.]*" can produce: optional sign, digits with at most one dot
	/// (at least one digit), optional exponent with optional sign and at least one digit; nothing else.
	/// </summary>
	static double? ToNumber( string s )
	{
		int i = 0, n = s.Length;
		if ( i < n && (s[i] == '-' || s[i] == '+') ) i++;
		int digits = 0;
		while ( i < n && s[i] >= '0' && s[i] <= '9' ) { i++; digits++; }
		if ( i < n && s[i] == '.' )
		{
			i++;
			while ( i < n && s[i] >= '0' && s[i] <= '9' ) { i++; digits++; }
		}
		if ( digits == 0 ) return null;
		if ( i < n && s[i] == 'e' )
		{
			i++;
			if ( i < n && (s[i] == '-' || s[i] == '+') ) i++;
			int exp = 0;
			while ( i < n && s[i] >= '0' && s[i] <= '9' ) { i++; exp++; }
			if ( exp == 0 ) return null;
		}
		if ( i != n ) return null;
		return double.Parse( s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture );
	}
}
