using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.E2;

/// <summary>Thrown by the compiler (error(Error.new(...), 0)).</summary>
public sealed class E2CompileException : Exception
{
	public E2Error Error { get; }
	public E2CompileException( E2Error error ) : base( error.Message ) => Error = error;
}

/// <summary>VarData</summary>
public sealed class E2VarData
{
	public string Type = "";
	public Trace? TraceIfUnused;
	public bool Const;
	public bool Initialized;
	public int Depth;
}

/// <summary>EnvFunction: what GetFunction returns. User functions are shared (their Ret is filled in by `return`).</summary>
public sealed class E2FnData
{
	public List<string> Args = new();
	public string? Ret;
	public string? Meta;
	public double Cost;
	public E2Attrs Attrs = new() { Legacy = false };
	public E2Fn? Op;
	public E2LazyFn? Lazy;
}

/// <summary>An include: { tree, compiled script (or the in-progress flag), dvars }.</summary>
public sealed class E2Include
{
	public BlockNode Tree { get; }
	/// <summary>include[2]: null (not compiled), <see cref="InProgress"/>, or the compiled E2Op.</summary>
	public object? State;
	public HashSet<string> DeltaVars { get; }
	public static readonly object InProgress = new();
	public E2Include( BlockNode tree, HashSet<string>? dvars = null ) { Tree = tree; DeltaVars = dvars ?? new(); }
}

/// <summary>base/compiler.lua: type checks the AST and turns it into a tree of closures.</summary>
public sealed class E2Compiler
{
	/// <summary>The chip's game, for constants the game provides.</summary>
	readonly IGameWorld game;

	enum Dead { No, Yes, Ret }

	sealed class ScopeData
	{
		public Dead Dead;
		public bool Loop, SwitchCase;
		public (string Name, E2FnData Fn)? Function;
		public double Ops;
	}

	sealed class CScope
	{
		public CScope? Parent;
		public ScopeData Data = new();
		public Dictionary<string, E2VarData> Vars = new();

		public int Depth() => Parent != null ? 1 + Parent.Depth() : 0;
		public void DeclVar( string name, E2VarData data )
		{
			if ( name == "_" ) return;
			data.Depth = Depth();
			Vars[name] = data;
		}
		public bool IsGlobalScope => Parent == null;
		public E2VarData? LookupVar( string name ) => Vars.TryGetValue( name, out var v ) ? v : Parent?.LookupVar( name );
		public bool ResolveLoopOrSwitch() => Data.Loop || Data.SwitchCase || (Parent?.ResolveLoopOrSwitch() ?? false);
		public bool ResolveLoop() => Data.Loop || (Parent?.ResolveLoop() ?? false);
		public bool ResolveSwitch() => Data.SwitchCase || (Parent?.ResolveSwitch() ?? false);
		public (string Name, E2FnData Fn)? ResolveFunction() => Data.Function ?? Parent?.ResolveFunction();
	}

	readonly E2Registry registry;
	readonly CScope globalScope;
	CScope scope;
	string? include;
	bool includeError;

	public List<E2Warning> Warnings { get; } = new();
	public Dictionary<string, List<E2Warning>> IncludeWarnings { get; } = new();
	public Dictionary<string, Dictionary<string, Action<E2Context, object?[]>>> RegisteredEvents { get; } = new();
	public Dictionary<string, Dictionary<string, E2FnData>> UserFunctions { get; } = new();
	public Dictionary<string, Dictionary<string, Dictionary<string, E2FnData>>> UserMethods { get; } = new();
	public Dictionary<string, E2Include> Includes { get; }
	public HashSet<string> DeltaVars { get; }
	readonly IODirective persist, inputs, outputs;
	public bool Strict { get; }
	/// <summary>The builtin functions and operators this compilation resolved (for coverage reports).</summary>
	public HashSet<E2Function> UsedFunctions { get; } = new();

	E2Function? Lookup( string signature )
	{
		var f = registry.GetFunction( signature );
		if ( f != null ) UsedFunctions.Add( f );
		return f;
	}

	/// <summary>global_scope.vars (name -> type), for the chip's globvars.</summary>
	public IReadOnlyDictionary<string, E2VarData> GlobalVars => globalScope.Vars;

	static readonly HashSet<string> BlockedArrayTypes = new() { "t", "r", "xgt" };
	/// <summary>Types held as C# values whose indexset returns the changed copy.</summary>
	static readonly HashSet<string> ValueTypeContainers = new() { "v", "a" };
	static readonly HashSet<string> IOTableTypes = new() { "r", "t", "v", "xv2", "xv4", "a", "q" };

	E2Compiler( E2Registry registry, PPDirectives directives, HashSet<string>? dvars, Dictionary<string, E2Include>? includes, IGameWorld? game )
	{
		this.game = game ?? EmptyGameWorld.Instance;
		this.registry = registry;
		persist = directives.Persist; inputs = directives.Inputs; outputs = directives.Outputs; Strict = directives.Strict;
		globalScope = new CScope();
		scope = globalScope;
		DeltaVars = dvars ?? new();
		Includes = includes ?? new();
	}

	/// <summary>Compiler.Execute(ast, directives, dvars, includes)</summary>
	public static (bool Ok, E2Op? Script, E2Error? Error, E2Compiler Self) Execute( E2Registry registry, BlockNode ast, PPDirectives directives, HashSet<string>? dvars = null, Dictionary<string, E2Include>? includes = null, IGameWorld? game = null )
	{
		var c = new E2Compiler( registry, directives, dvars, includes, game );
		try { return (true, c.Process( ast ), null, c); }
		catch ( E2CompileException e ) { return (false, null, e.Error, c); }
		catch ( Exception ) { return (false, null, new E2Error( E2Debug.InternalError, null ), c); }
	}

	E2Op Process( BlockNode ast )
	{
		foreach ( var (v, t) in persist.Lookup ) globalScope.DeclVar( v, new E2VarData { Initialized = false, TraceIfUnused = persist.Traces.GetValueOrDefault( v ), Type = t } );
		foreach ( var (v, t) in inputs.Lookup ) globalScope.DeclVar( v, new E2VarData { Initialized = true, TraceIfUnused = inputs.Traces.GetValueOrDefault( v ), Type = t } );
		foreach ( var (v, t) in outputs.Lookup ) globalScope.DeclVar( v, new E2VarData { Initialized = false, Type = t } );
		return CompileStmt( ast ) ?? (_ => null);
	}

	// ---- helpers ----

	static E2CompileException Err( string message, Trace? trace, IReadOnlyList<QuickFix>? fix = null ) => new( new E2Error( message, trace, fix ) );
	void Error( string message, Trace? trace, IReadOnlyList<QuickFix>? fix = null ) => throw Err( message, trace, fix );
	void Assert( bool v, string message, Trace? trace ) { if ( !v ) throw Err( message, trace ); }
	void AssertW( bool v, string message, Trace trace ) { if ( !v ) Warning( message, trace ); }

	void Warning( string message, Trace trace, IReadOnlyList<QuickFix>? fix = null )
	{
		var w = new E2Warning( message, trace, fix );
		if ( include != null ) IncludeWarnings[include].Add( w );
		else Warnings.Add( w );
	}

	T InScope<T>( Func<CScope, T> fn )
	{
		scope = new CScope { Parent = scope };
		var ret = fn( scope );
		scope = scope.Parent!;
		return ret;
	}

	T Isolated<T>( Func<CScope, T> fn )
	{
		var old = scope;
		scope = new CScope { Parent = globalScope };
		try { return fn( scope ); }
		finally { scope = old; }
	}

	string? CheckType( Token ty )
	{
		var v = ty.Str!;
		if ( v == "number" ) return "n";
		if ( v == "void" ) return null;
		var id = registry.TypeId( Lua.Upper( v ) );
		if ( id == null ) Error( "Invalid type (" + v + ")", ty.Trace );
		return id;
	}

	static QuickFix[] Fix( string replace, Trace at ) => new[] { new QuickFix( replace, at ) };

	static void TablePerfInc( E2Context state )
	{
		var prf = state.Prf + 1;
		if ( prf > E2Quota.TickQuota ) throw state.ForceThrow( "perf" );
		state.Prf = prf;
	}

	static double Num( object? v ) => v is double d ? d : throw new InvalidCastException( "attempt to compare number with " + Wire.Gates.G.LuaType( v ) );

	/// <summary>Lua's == (DEFAULT_EQUALS): value equality for numbers, strings and vector/angle userdata, identity otherwise.</summary>
	public static bool LuaEquals( object? a, object? b ) => a switch
	{
		double x => b is double y && x == y,
		string s => b is string t && s == t,
		Vec3 v => b is Vec3 w && v.X == w.X && v.Y == w.Y && v.Z == w.Z,
		Ang p => b is Ang q && p.P == q.P && p.Y == q.Y && p.R == q.R,
		WireEntityRef e => b is WireEntityRef f && e.Equals( f ),
		bool x => b is bool y && x == y,
		null => b is null,
		_ => ReferenceEquals( a, b ),
	};

	static readonly E2Fn DefaultEquals = ( _, args, _ ) => LuaEquals( args[0], args[1] ) ? 1.0 : 0.0;

	readonly record struct OpRef( E2Fn Fn, string Ret, bool Legacy, string[] Types );

	OpRef GetOperator( string variant, string[] types, Trace? trace )
	{
		var fn = Lookup( "op:" + variant + "(" + string.Concat( types ) + ")" );
		if ( fn != null )
		{
			scope.Data.Ops += (fn.Cost ?? 2) + (fn.Attrs.Legacy ? 1 : 0);
			return new OpRef( fn.Op!, fn.Ret, fn.Attrs.Legacy, types );
		}
		if ( variant == "eq" && types.Length == 2 && types[0] == types[1] )
		{
			scope.Data.Ops += 1;
			return new OpRef( DefaultEquals, "n", false, types );
		}
		throw Err( "No such operator: " + variant + " (" + string.Join( ", ", types ) + ")", trace );
	}

	(E2FnData? Fn, bool Variadic) GetUserFunction( string name, List<string> types, string? method )
	{
		Dictionary<string, E2FnData>? overloads;
		if ( method != null )
		{
			if ( !UserMethods.TryGetValue( method, out var m ) ) return (null, false);
			overloads = m.GetValueOrDefault( name );
		}
		else overloads = UserFunctions.GetValueOrDefault( name );
		if ( overloads == null ) return (null, false);

		var paramSig = string.Concat( types );
		if ( overloads.TryGetValue( paramSig, out var exact ) ) return (exact, false);

		for ( int i = types.Count; i >= 0; i-- )
		{
			var sig = string.Concat( types.Take( i ) );
			if ( overloads.TryGetValue( sig + "..r", out var fn ) )
			{
				// for j = i, #types (1-based): from the i-th type on
				for ( int j = Math.Max( i, 1 ); j <= types.Count; j++ )
					if ( BlockedArrayTypes.Contains( types[j - 1] ) )
						Error( "Cannot call variadic array function (" + name + ") with a " + types[j - 1] + " value.", null );
				return (fn, true);
			}
			if ( overloads.TryGetValue( sig + "..t", out fn ) ) return (fn, true);
		}
		return (null, false);
	}

	static E2FnData FromBuiltin( E2Function fn, List<string> types ) => new()
	{
		Op = fn.Op, Lazy = fn.Lazy, Ret = fn.Ret, Args = types, Cost = fn.Cost ?? 0, Attrs = fn.Attrs,
	};

	(E2FnData? Fn, bool Variadic, bool User) GetFunction( string name, List<string> types, string? method = null )
	{
		var sig = string.Concat( types );
		var prefix = method != null ? method + ":" : "";
		var fn = Lookup( name + "(" + prefix + sig + ")" );
		if ( fn != null ) return (FromBuiltin( fn, types ), false, false);

		var (ufn, variadic) = GetUserFunction( name, types, method );
		if ( ufn != null ) return (ufn, variadic, true);

		for ( int i = sig.Length; i >= 0; i-- )
		{
			fn = Lookup( name + "(" + prefix + sig.Substring( 0, i ) + "...)" );
			if ( fn != null ) return (FromBuiltin( fn, types ), true, false);
		}
		return (null, false, false);
	}

	(E2Op Op, string Ty) CompileExpr( Node node )
	{
		var (op, ty) = Visit( node, false );
		if ( ty == null )
		{
			if ( node.Variant == NodeVariant.ExprDynCall ) Error( "Cannot use void in expression position ( Did you mean Call()[type] ? )", node.Trace );
			else Error( "Cannot use void in expression position", node.Trace );
		}
		return (op!, ty!);
	}

	E2Op? CompileStmt( Node node ) => Visit( node, true ).Op;

	(E2Op? Op, string? Ty) Visit( Node node, bool usedAsStmt ) => node switch
	{
		BlockNode n => (Block( n ), null),
		IfNode n => (If( n ), null),
		WhileNode n => (While( n ), null),
		ForNode n => (For( n ), null),
		ForeachNode n => (Foreach( n ), null),
		SwitchNode n => (Switch( n ), null),
		TryNode n => (Try( n ), null),
		FunctionNode n => (Function( n ), null),
		IncludeNode n => (Include( n ), null),
		SimpleNode n when n.Variant == NodeVariant.Continue => (ContinueStmt(), null),
		SimpleNode n when n.Variant == NodeVariant.Break => (BreakStmt(), null),
		ReturnNode n => (Return( n ), null),
		AssignmentNode n => (Assignment( n ), null),
		ConstNode n => (Const( n ), null),
		IncDecNode n => (CompileStmt( new AssignmentNode( null, new() { new AssignTarget( n.Var, new(), n.Trace ) },
			new BinaryNode( NodeVariant.ExprArithmetic, new IdentNode( NodeVariant.ExprIdent, n.Var, n.Var.Trace ), n.Variant == NodeVariant.Increment ? Operator.Add : Operator.Sub, new LiteralNode( "n", 1.0, n.Trace ), n.Trace ), n.Trace ) ), null),
		CompoundArithmeticNode n => (CompileStmt( new AssignmentNode( null, new() { new AssignTarget( n.Var, new(), n.Trace ) },
			new BinaryNode( NodeVariant.ExprArithmetic, new IdentNode( NodeVariant.ExprIdent, n.Var, n.Var.Trace ), n.Op, n.Expr, n.Trace ), n.Trace ) ), null),
		EventNode n => (Event( n ), null),
		DefaultNode n => ExprDefault( n ),
		TernaryNode n => ExprTernary( n ),
		LiteralNode n => ExprLiteral( n ),
		IdentNode n when n.Variant == NodeVariant.ExprIdent => ExprIdent( n ),
		IdentNode n => ExprConstant( n ),
		CollectionNode n when n.Variant == NodeVariant.ExprArray => ExprArray( n ),
		CollectionNode n => ExprTable( n ),
		LambdaNode n => ExprFunction( n ),
		BinaryNode n when n.Variant == NodeVariant.ExprLogicalOp => ExprLogicalOp( n ),
		BinaryNode n when n.Variant == NodeVariant.ExprEquals => ExprEquals( n ),
		BinaryNode n => Infix( n ),
		UnaryOpNode n => ExprUnaryOp( n ),
		UnaryWireNode n => ExprUnaryWire( n ),
		IndexNode n => ExprIndex( n ),
		CallNode n => ExprCall( n, usedAsStmt ),
		MethodCallNode n => ExprMethodCall( n, usedAsStmt ),
		DynCallNode n => ExprDynCall( n ),
		_ => throw new InvalidOperationException( "attempt to call a nil value" ),
	};

	// ---- statements ----

	E2Op Block( BlockNode node )
	{
		var stmts = new List<E2Op>();
		var traces = new List<Trace>();
		foreach ( var child in node.Stmts )
		{
			if ( scope.Data.Dead == Dead.No )
			{
				var trace = child.Trace;
				var stmt = CompileStmt( child );
				if ( stmt != null )
				{
					stmts.Add( stmt );
					traces.Add( trace );
					if ( child.IsExpr && child.Variant != NodeVariant.ExprDynCall && child.Variant != NodeVariant.ExprCall && child.Variant != NodeVariant.ExprMethodCall )
						Warning( "This expression has no effect", child.Trace, Fix( "", child.Trace ) );
				}
			}
			else
			{
				Warning( "Unreachable code detected", child.Trace, Fix( "", child.Trace ) );
				break;
			}
		}

		foreach ( var (name, v) in scope.Vars )
			if ( name != "_" && v.TraceIfUnused != null ) Warning( "Unused variable: " + name, v.TraceIfUnused );

		var cost = scope.Data.Ops;
		var nstmts = stmts.Count;
		var s = stmts.ToArray();
		var t = traces.ToArray();
		scope.Data.Ops = 0;

		if ( scope.ResolveLoopOrSwitch() )
			return state =>
			{
				state.Prf += cost;
				if ( state.Prf > E2Quota.TickQuota ) throw E2RuntimeException.Str( "perf" );
				for ( int i = 0; i < nstmts; i++ )
				{
					state.Trace = t[i];
					s[i]( state );
					if ( state.Break || state.Return || state.Continue ) break;
				}
				return null;
			};
		if ( scope.ResolveFunction() != null )
			return state =>
			{
				state.Prf += cost;
				if ( state.Prf > E2Quota.TickQuota ) throw E2RuntimeException.Str( "perf" );
				for ( int i = 0; i < nstmts; i++ )
				{
					state.Trace = t[i];
					s[i]( state );
					if ( state.Return ) break;
				}
				return null;
			};
		return state =>
		{
			state.Prf += cost;
			if ( state.Prf > E2Quota.TickQuota ) throw E2RuntimeException.Str( "perf" );
			for ( int i = 0; i < nstmts; i++ )
			{
				state.Trace = t[i];
				s[i]( state );
			}
			return null;
		};
	}

	static E2Op Nop => _ => null;

	E2Op If( IfNode node )
	{
		var chain = new List<(Func<E2Context, bool>? Cond, E2Op Block)>();
		bool dead = true, els = false;
		foreach ( var (condNode, blockNode) in node.Chain )
		{
			InScope( sc =>
			{
				if ( condNode != null )
				{
					var (expr, ty) = CompileExpr( condNode );
					if ( ty == "n" )
						chain.Add( (st => Num( expr( st ) ) != 0, CompileStmt( blockNode ) ?? Nop) );
					else
					{
						var op = GetOperator( "is", new[] { ty }, node.Trace );
						chain.Add( (st => Num( op.Fn( st, new[] { expr( st ) }, op.Types ) ) != 0, CompileStmt( blockNode ) ?? Nop) );
					}
					dead = dead && sc.Data.Dead != Dead.No;
				}
				else
				{
					chain.Add( (null, CompileStmt( blockNode ) ?? Nop) );
					dead = dead && sc.Data.Dead != Dead.No;
					els = true;
				}
				return 0;
			} );
		}
		if ( els && dead ) scope.Data.Dead = Dead.Ret;

		var c = chain.ToArray();
		return state =>
		{
			foreach ( var (cond, block) in c )
			{
				if ( cond == null || cond( state ) )
				{
					state.PushScope();
					block( state );
					state.PopScope();
					break;
				}
			}
			return null;
		};
	}

	/// <summary>The break / return / continue handling at the end of every loop iteration; true to leave the loop.</summary>
	static bool LoopExit( E2Context state )
	{
		if ( state.Break ) { state.Break = false; return true; }
		if ( state.Return ) return true;
		if ( state.Continue ) state.Continue = false;
		return false;
	}

	E2Op While( WhileNode node )
	{
		var (expr, block) = InScope( sc =>
		{
			sc.Data.Loop = true;
			var e = CompileExpr( node.Cond ).Op;
			return (e, CompileStmt( node.Block ) ?? Nop);
		} );

		if ( node.IsDoWhile )
			return state =>
			{
				state.PushScope();
				do
				{
					state.Prf += 1.0 / 20;
					block( state );
					if ( LoopExit( state ) ) break;
				} while ( Num( expr( state ) ) != 0 );
				state.PopScope();
				return null;
			};
		return state =>
		{
			state.PushScope();
			while ( Num( expr( state ) ) != 0 )
			{
				state.Prf += 1.0 / 20;
				block( state );
				if ( LoopExit( state ) ) break;
			}
			state.PopScope();
			return null;
		};
	}

	static double ForNum( object? v, string what ) => v is double d ? d : throw new InvalidCastException( "'for' " + what + " must be a number" );

	E2Op For( ForNode node )
	{
		var varTok = node.Var;
		var start = CompileExpr( node.Start ).Op;
		var stop = CompileExpr( node.Stop ).Op;
		var step = node.Step != null ? CompileExpr( node.Step ).Op : null;

		var block = InScope( sc =>
		{
			sc.Data.Loop = true;
			sc.DeclVar( varTok.Str!, new E2VarData { Initialized = true, Type = "n", TraceIfUnused = varTok.Trace } );
			return CompileStmt( node.Block ) ?? Nop;
		} );

		var var = varTok.Str!;
		bool discard = var == "_";
		return state =>
		{
			state.PushScope();
			var st = step != null ? ForNum( step( state ), "step" ) : 1;
			var sc = state.Scope;
			var i = ForNum( start( state ), "initial value" );
			var lim = ForNum( stop( state ), "limit" );
			// LuaJIT's numeric for: the direction is decided by the sign of the step.
			for ( ; st >= 0 ? i <= lim : i >= lim; i += st )
			{
				state.Prf += 1.0 / 20;
				if ( !discard ) sc[var] = i;
				block( state );
				if ( LoopExit( state ) ) break;
			}
			state.PopScope();
			return null;
		};
	}

	E2Op Foreach( ForeachNode node )
	{
		var key = node.Key;
		var keyType = node.KeyType != null ? CheckType( node.KeyType ) : null;
		var value = node.Value;
		var valueType = CheckType( node.ValueType );
		var (item, itemTy) = CompileExpr( node.Table );

		if ( keyType == null )
		{
			if ( itemTy == "t" )
			{
				Warning( "This key will default to type (string). Annotate it with :string or :number", key.Trace );
				keyType = "s";
			}
			else
			{
				Warning( "This key will default to type (number). Annotate it with :number / :type", key.Trace );
				keyType = "n";
			}
		}

		var block = InScope( sc =>
		{
			sc.Data.Loop = true;
			sc.DeclVar( key.Str!, new E2VarData { Initialized = true, TraceIfUnused = key.Trace, Type = keyType } );
			sc.DeclVar( value.Str!, new E2VarData { Initialized = true, TraceIfUnused = value.Trace, Type = valueType! } );
			return CompileStmt( node.Block ) ?? Nop;
		} );
		const double cost = 1.0 / 15;

		var intoIter = GetOperator( "iter", new[] { keyType, valueType!, "=", itemTy }, node.Trace );
		string k = key.Str!, v = value.Str!;
		bool discardKey = k == "_";

		return state =>
		{
			var iter = (IEnumerable<(object? Key, object? Value)>)intoIter.Fn( state, new[] { item( state ) }, intoIter.Types )!;
			state.PushScope();
			var sc = state.Scope;
			foreach ( var (ik, iv) in iter )
			{
				if ( ik == null ) break;
				state.Prf += cost;
				if ( !discardKey ) sc.Set( k, ik );
				sc.Set( v, iv );
				block( state );
				if ( LoopExit( state ) ) break;
			}
			state.PopScope();
			return null;
		};
	}

	E2Op Switch( SwitchNode node )
	{
		var (expr, exprTy) = CompileExpr( node.Expr );
		bool dead = true;

		var cases = new List<(OpRef Eq, E2Op Cond, E2Op Block)>();
		foreach ( var (caseExpr, caseBlock) in node.Cases )
		{
			var (cond, condTy) = CompileExpr( caseExpr );
			var block = InScope( sc =>
			{
				sc.Data.SwitchCase = true;
				var b = CompileStmt( caseBlock ) ?? Nop;
				dead = dead && sc.Data.Dead == Dead.Ret;
				return b;
			} );
			var eq = GetOperator( "eq", new[] { exprTy, condTy }, caseExpr.Trace );
			cases.Add( (eq, cond, block) );
		}

		E2Op? def = node.Default != null ? InScope( sc =>
		{
			sc.Data.SwitchCase = true;
			var b = CompileStmt( node.Default ) ?? Nop;
			dead = dead && sc.Data.Dead == Dead.Ret;
			return b;
		} ) : null;

		if ( dead && def != null ) scope.Data.Dead = Dead.Yes;

		var c = cases.ToArray();
		return state =>
		{
			var e = expr( state );
			state.PushScope();
			for ( int i = 0; i < c.Length; i++ )
			{
				var cs = c[i];
				if ( Num( cs.Eq.Fn( state, new[] { cs.Cond( state ), e }, cs.Eq.Types ) ) != 0 )
				{
					cs.Block( state );
					if ( state.Break ) { state.Break = false; goto exit; }
					if ( state.Return ) goto exit;
					for ( int j = i + 1; j < c.Length; j++ )
					{
						c[j].Block( state );
						if ( state.Break ) { state.Break = false; goto exit; }
						if ( state.Return ) goto exit;
					}
				}
			}
			if ( def != null )
			{
				def( state );
				state.Break = false;
			}
		exit:
			state.PopScope();
			return null;
		};
	}

	E2Op Try( TryNode node )
	{
		var errVar = node.ErrIdent;
		var errTy = node.ErrType;
		var tryBlock = InScope( _ => CompileStmt( node.TryBlock ) ?? Nop );

		if ( errTy != null ) Assert( errTy.Str == "string", "Error type can only be string, for now", errTy.Trace );
		else Warning( "You should explicitly annotate the error type as :string", errVar.Trace, Fix( errVar.Str + ":string", errVar.Trace ) );

		var catchBlock = InScope( sc =>
		{
			sc.DeclVar( errVar.Str!, new E2VarData { Initialized = true, TraceIfUnused = errVar.Trace, Type = "s" } );
			return CompileStmt( node.CatchBlock ) ?? Nop;
		} );

		scope.Data.Ops += 5;
		var name = errVar.Str!;

		return state =>
		{
			var sc = state.Scope;
			var id = state.ScopeID;
			var depth = state.CallDepth;
			state.PushScope();
			bool ok;
			Exception? err = null;
			try { tryBlock( state ); ok = true; }
			catch ( Exception ex ) { ok = false; err = ex; }

			if ( ok ) state.PopScope();
			else
			{
				state.Scope = sc; state.ScopeID = id; state.CallDepth = depth;
				var (catchable, msg, _) = E2RuntimeException.Unpack( err! );
				if ( catchable )
				{
					state.PushScope();
					state.Scope[name] = msg;
					catchBlock( state );
					state.PopScope();
				}
				else throw err!;
			}
			return null;
		};
	}

	E2Op? Function( FunctionNode node )
	{
		var trace = node.Trace;
		var name = node.Name;

		string? returnType = node.ReturnType != null ? CheckType( node.ReturnType ) : null;

		string? metaType = null;
		if ( node.MetaType != null )
		{
			metaType = CheckType( node.MetaType );
			Assert( metaType != null, "Cannot use void as meta type", trace );
		}

		var paramTypes = new List<string>();
		var paramNames = new List<string>();
		int? variadicInd = null;
		string? variadicTy = null;
		var existing = new HashSet<string>();
		for ( int i = 0; i < node.Parameters.Count; i++ )
		{
			var param = node.Parameters[i];
			if ( param.Type != null )
			{
				var t = CheckType( param.Type );
				Assert( t != null, "Cannot use void as parameter type", param.Name.Trace );
				if ( param.Variadic )
				{
					Assert( t == "r" || t == "t", "Variadic parameter must be of type array or table", param.Type.Trace );
					variadicInd = i + 1; variadicTy = t;
				}
				paramTypes.Add( t! );
			}
			else if ( param.Variadic ) Error( "Variadic parameter requires explicit type", param.Name.Trace );
			else
			{
				paramTypes.Add( "n" );
				Warning( "Use of implicit parameter type is deprecated (add :number)", param.Name.Trace, Fix( param.Name.Str + ":number", param.Name.Trace ) );
			}

			var pname = param.Name.Str!;
			if ( pname != "_" && existing.Contains( pname ) ) Error( "Variable '" + pname + "' is already used as a parameter", param.Name.Trace );
			paramNames.Add( pname );
			existing.Add( pname );
		}

		if ( Strict && !(scope.IsGlobalScope || (include != null && scope.Depth() == 1)) )
			Warning( "Functions should be in the top scope, nesting them does nothing", trace );

		var (fnData, lookupVariadic, userfunction) = GetFunction( name.Str!, paramTypes, metaType );
		if ( fnData != null )
		{
			if ( !userfunction )
			{
				if ( !lookupVariadic || variadicInd == 1 )
					Error( "Cannot overwrite existing function: " + (metaType != null ? metaType + ":" : "") + name.Str + "(" + string.Join( ", ", fnData.Args ) + ")", name.Trace );
			}
			else
			{
				if ( returnType != null ) Assert( fnData.Ret == returnType, "Cannot override with differing return type", trace );
				else Assert( fnData.Ret == null, "Cannot override function returning void with differing return type", trace );

				if ( !Strict ) Warning( "Do not override functions. This is a hard error with @strict.", trace );
				else Error( "Cannot override existing function '" + name.Str + "'", trace );
			}
		}

		var fn = new E2FnData { Args = paramTypes, Ret = returnType, Meta = metaType, Cost = variadicTy != null ? 10 : 5 + (Strict ? 0 : 3) };
		var sig = string.Concat( paramTypes.Take( paramTypes.Count - 1 ) ) + (variadicTy != null ? ".." : "") + (paramTypes.Count > 0 ? paramTypes[^1] : "");

		Dictionary<string, E2FnData> overloads;
		if ( metaType != null )
		{
			if ( !UserMethods.TryGetValue( metaType, out var byName ) ) UserMethods[metaType] = byName = new();
			if ( !byName.TryGetValue( name.Str!, out overloads! ) ) byName[name.Str!] = overloads = new();
		}
		else if ( !UserFunctions.TryGetValue( name.Str!, out overloads! ) ) UserFunctions[name.Str!] = overloads = new();

		if ( variadicTy != null )
		{
			var opposite = variadicTy == "r" ? "t" : "r";
			if ( overloads.ContainsKey( LuaPattern.Gsub( sig, ".." + variadicTy, ".." + opposite ).Result ) )
				Error( "Cannot override variadic " + opposite + " function with variadic " + variadicTy + " function to avoid ambiguity.", trace );
		}
		overloads[sig] = fn;

		if ( metaType != null )
		{
			paramNames.Insert( 0, "This" );
			paramTypes.Insert( 0, metaType );
		}

		E2Op block = Nop;
		var names = paramNames.ToArray();
		var nargs = names.Length;
		bool isMeta = metaType != null;

		if ( variadicTy == "r" )
		{
			int last = nargs, nonVariadic = nargs - 1;
			fn.Op = ( state, args, _ ) =>
			{
				var (ss, sid, sc) = (state.Scopes, state.ScopeID, state.Scope);
				state.EnterCall();
				var scope = new E2Scope();
				state.Scopes = E2ScopeList.Of( state.GlobalScope );
				state.Scopes[1] = scope;
				state.Scope = scope;
				state.ScopeID = 1;
				for ( int i = 0; i < nonVariadic; i++ ) scope.Set( names[i], i < args.Length ? args[i] : null );
				var a = new List<object?>();
				for ( int i = last - 1; i < args.Length; i++ ) a.Add( args[i] );
				scope[names[last - 1]] = a;
				block( state );
				state.LeaveCall();
				(state.Scopes, state.ScopeID, state.Scope) = (ss, sid, sc);
				state.Return = false;
				return state.ReturnVal;
			};
		}
		else if ( variadicTy == "t" )
		{
			int last = nargs, nonVariadic = nargs - 1;
			fn.Op = ( state, args, argTypes ) =>
			{
				var (ss, sid, sc) = (state.Scopes, state.ScopeID, state.Scope);
				state.EnterCall();
				var scope = new E2Scope();
				state.Scopes = E2ScopeList.Of( state.GlobalScope );
				state.Scopes[1] = scope;
				state.Scope = scope;
				state.ScopeID = 1;
				for ( int i = 0; i < nonVariadic; i++ ) scope.Set( names[i], i < args.Length ? args[i] : null );
				var t = new E2Table();
				for ( int i = last - 1; i < args.Length; i++ )
				{
					var k = i - last + 2;
					if ( args[i] != null ) t.N[k] = args[i]!;
					var ti = i - (isMeta ? 1 : 0);
					if ( ti >= 0 && ti < argTypes.Length ) t.NTypes[k] = argTypes[ti];
				}
				t.Size = last;
				scope[names[last - 1]] = t;
				block( state );
				state.LeaveCall();
				(state.Scopes, state.ScopeID, state.Scope) = (ss, sid, sc);
				state.Return = false;
				return state.ReturnVal;
			};
		}
		else
		{
			fn.Op = ( state, args, _ ) =>
			{
				var (ss, sid, sc) = (state.Scopes, state.ScopeID, state.Scope);
				state.EnterCall();
				var scope = new E2Scope();
				state.Scopes = E2ScopeList.Of( state.GlobalScope );
				state.Scopes[1] = scope;
				state.Scope = scope;
				state.ScopeID = 1;
				for ( int i = 0; i < nargs; i++ ) scope.Set( names[i], i < args.Length ? args[i] : null );
				block( state );
				state.LeaveCall();
				(state.Scopes, state.ScopeID, state.Scope) = (ss, sid, sc);
				state.Return = false;
				return state.ReturnVal;
			};
		}

		Isolated( sc =>
		{
			for ( int i = 0; i < paramTypes.Count; i++ )
				sc.DeclVar( paramNames[i], new E2VarData { Type = paramTypes[i], TraceIfUnused = i < node.Parameters.Count ? node.Parameters[i].Name.Trace : trace, Initialized = true } );
			sc.Data.Function = (name.Str!, fn);
			block = CompileStmt( node.Block ) ?? Nop;
			if ( returnType != null )
				Assert( sc.Data.Dead != Dead.No, "This function marked to return '" + node.ReturnType!.Str + "' must return a value", node.ReturnType.Trace );
			return 0;
		} );

		if ( returnType != null )
			Assert( fn.Ret == returnType, "Function " + name.Str + " expects to return type (" + returnType + ") but got type (" + (fn.Ret ?? "void") + ")", trace );
		else returnType = fn.Ret;

		var fullSig = name.Str + "(" + (metaType != null ? metaType + ":" : "") + sig + ")";
		var op = fn.Op;
		if ( !Strict )
			return state =>
			{
				state.Funcs[fullSig] = op;
				state.FuncsRet[fullSig] = returnType;
				return null;
			};
		return null;
	}

	E2Op Include( IncludeNode node )
	{
		var path = node.Path;
		var trace = node.Trace;
		Includes.TryGetValue( path, out var inc );
		Assert( inc != null, "Problem including file '" + path + "'", trace );

		if ( inc!.State == null )
		{
			inc.State = E2Include.InProgress;
			foreach ( var v in inc.DeltaVars ) DeltaVars.Add( v );

			var lastFile = include;
			include = path;
			if ( !IncludeWarnings.ContainsKey( path ) ) IncludeWarnings[path] = new();

			E2Op? script = null;
			E2CompileException? failure = null;
			Isolated( _ =>
			{
				try { script = CompileStmt( inc.Tree ) ?? Nop; }
				catch ( E2CompileException e ) { failure = e; }
				return 0;
			} );

			if ( failure != null )
			{
				var reason = failure.Error.Message;
				if ( !includeError )
				{
					includeError = true;
					Error( "include '" + path + "' -> " + reason, trace );
				}
				else throw failure;
			}
			else
			{
				include = lastFile;
				var nwarnings = IncludeWarnings[path].Count;
				if ( nwarnings != 0 ) Warning( "include '" + path + "' has " + nwarnings + " warning(s).", trace );
			}
			inc.State = script;
		}

		return state =>
		{
			var (ss, sid, sc) = (state.Scopes, state.ScopeID, state.Scope);
			state.EnterCall();
			var scope = new E2Scope();
			state.Scope = scope;
			state.ScopeID = 1;
			state.Scopes = E2ScopeList.Of( state.GlobalScope );
			state.Scopes[1] = scope;
			if ( inc.State is not E2Op script ) throw new InvalidOperationException( "attempt to call a boolean value" );
			script( state );
			state.LeaveCall();
			(state.Scopes, state.ScopeID, state.Scope) = (ss, sid, sc);
			return null;
		};
	}

	E2Op ContinueStmt()
	{
		scope.Data.Dead = Dead.Yes;
		return state => { state.Continue = true; return null; };
	}

	E2Op BreakStmt()
	{
		scope.Data.Dead = Dead.Yes;
		return state => { state.Break = true; return null; };
	}

	E2Op Return( ReturnNode node )
	{
		var trace = node.Trace;
		var fnInfo = scope.ResolveFunction();
		Assert( fnInfo != null, "Cannot use `return` outside of a function", trace );
		scope.Data.Dead = Dead.Ret;

		E2Op? retval = null;
		string? retTy = null;
		if ( node.Expr != null ) (retval, retTy) = CompileExpr( node.Expr );

		var (name, fn) = fnInfo!.Value;
		if ( fn.Ret != null )
			Assert( fn.Ret == retTy, "Function " + name + " expects return type (" + (fn.Ret ?? "void") + ") but was given (" + (retTy ?? "void") + ")", trace );
		else fn.Ret = retTy;

		if ( retTy != null )
			return state => { state.ReturnVal = retval!( state ); state.Return = true; return null; };
		return state => { state.ReturnVal = null; state.Return = true; return null; };
	}

	static void SetGlobal( E2Context state, string var, object? val, bool delta, bool ioTable )
	{
		var g = state.GlobalScope;
		if ( delta ) g.Set( "$" + var, g.Get( var ) );
		g.Set( var, val );
		g.Vclk.Add( var );
		if ( ioTable && val != null )
		{
			if ( g.Lookup!.TryGetValue( val, out var set ) ) set.Add( var );
			else g.Lookup[val] = new HashSet<string> { var };
		}
	}

	E2Op Assignment( AssignmentNode node )
	{
		var trace = node.Trace;
		var (value, valueTy) = CompileExpr( node.Value );

		if ( node.Local != null )
		{
			var varName = node.Targets[0].Ident.Str!;
			scope.Vars.TryGetValue( varName, out var cur );
			AssertW( cur == null, "Do not redeclare existing variable " + varName, trace );
			Assert( cur == null || !cur.Const, "Cannot redeclare constant variable", trace );
			scope.DeclVar( varName, new E2VarData { Initialized = true, TraceIfUnused = node.Targets[0].Ident.Trace, Type = valueTy } );
			return state => { state.Scope.Set( varName, value( state ) ); return null; };
		}

		var stmts = new List<Action<E2Context, object?>>();
		foreach ( var target in node.Targets )
		{
			var var = target.Ident.Str!;
			var indices = new List<Index>( target.Indices );
			var ttrace = target.Trace;

			var existing = scope.LookupVar( var );
			if ( existing != null )
			{
				var exprTy = existing.Type;
				if ( indices.Count > 0 )
				{
					existing.TraceIfUnused = null;
					var setter = indices[^1];
					indices.RemoveAt( indices.Count - 1 );
					var id = existing.Depth;
					Func<E2Context, object?> handle = state => state.Scopes[id]!.Get( var );
					// The container and key of the last intermediate index, for writing a value-type element back.
					Func<E2Context, object?>? parentHandle = null;
					E2Op? parentKey = null;
					string? parentTy = null, parentKeyTy = null;
					OpRef lastGet = default;

					foreach ( var index in indices )
					{
						var (key, keyTy) = CompileExpr( index.Key );
						OpRef op;
						if ( index.Type != null )
						{
							var ty = CheckType( index.Type );
							op = GetOperator( "indexget", new[] { exprTy, keyTy, ty! }, index.Trace );
						}
						else op = GetOperator( "indexget", new[] { exprTy, keyTy }, index.Trace );
						(parentHandle, parentKey, parentTy, parentKeyTy, lastGet) = (handle, key, exprTy, keyTy, op);
						exprTy = op.Ret;
						var prev = handle;
						handle = state => op.Fn( state, new[] { prev( state ), key( state ) }, op.Types );
					}

					var (skey, skeyTy) = CompileExpr( setter.Key );
					OpRef sop;
					if ( setter.Type != null )
					{
						var ty = CheckType( setter.Type );
						Assert( ty == valueTy, "Cannot assign type " + valueTy + " to object expecting " + ty, ttrace );
						sop = GetOperator( "indexset", new[] { exprTy, skeyTy, ty! }, setter.Trace );
					}
					else sop = GetOperator( "indexset", new[] { exprTy, skeyTy, valueTy }, setter.Trace );

					var h = handle;
					if ( ValueTypeContainers.Contains( exprTy ) )
					{
						// Vectors and angles are mutable userdata upstream and indexset changes them in place. Here they
						// are values: the operator returns the changed copy, which goes back where the original was
						// (without marking the variable changed, as upstream's in-place write does not either).
						if ( parentHandle == null )
							stmts.Add( ( state, val ) => state.Scopes[id]!.Set( var, sop.Fn( state, new[] { h( state ), skey( state ), val }, sop.Types ) ) );
						else
						{
							var psig = "op:indexset(" + parentTy + parentKeyTy + exprTy + ")";
							var pset = registry.GetFunction( psig ) ?? throw Err( "No such operator: indexset (" + parentTy + ", " + parentKeyTy + ", " + exprTy + ")", ttrace );
							var (ph, pk, get, ptypes) = (parentHandle, parentKey!, lastGet, new[] { parentTy!, parentKeyTy!, exprTy });
							stmts.Add( ( state, val ) =>
							{
								var container = ph( state );
								var k = pk( state );
								var elem = get.Fn( state, new[] { container, k }, get.Types );
								var changed = sop.Fn( state, new[] { elem, skey( state ), val }, sop.Types );
								pset.Op!( state, new[] { container, k, changed }, ptypes );
							} );
						}
					}
					else stmts.Add( ( state, val ) => sop.Fn( state, new[] { h( state ), skey( state ), val }, sop.Types ) );
				}
				else
				{
					Assert( existing.Type == valueTy, "Cannot assign type (" + valueTy + ") to variable of type (" + existing.Type + ")", ttrace );
					Assert( !existing.Const, "Cannot assign to constant variable " + var, ttrace );
					existing.Initialized = true;

					var id = existing.Depth;
					if ( id == 0 )
					{
						bool delta = DeltaVars.Contains( var ), io = IOTableTypes.Contains( valueTy );
						stmts.Add( ( state, val ) => SetGlobal( state, var, val, delta, io ) );
					}
					else stmts.Add( ( state, val ) => state.Scopes[id]!.Set( var, val ) );
				}
			}
			else
			{
				Assert( indices.Count == 0, "Variable (" + var + ") does not exist", ttrace );
				globalScope.DeclVar( var, new E2VarData { Type = valueTy, Initialized = true, TraceIfUnused = ttrace } );
				bool delta = DeltaVars.Contains( var ), io = IOTableTypes.Contains( valueTy );
				stmts.Add( ( state, val ) => SetGlobal( state, var, val, delta, io ) );
			}
		}

		var all = stmts.ToArray();
		return state =>
		{
			var val = value( state );
			foreach ( var s in all ) s( state, val );
			return null;
		};
	}

	E2Op Const( ConstNode node )
	{
		var name = node.Name.Str!;
		var (expr, exprTy) = CompileExpr( node.Value );
		Assert( !scope.Vars.ContainsKey( name ), "Cannot redeclare existing variable " + name, node.Trace );
		scope.DeclVar( name, new E2VarData { Type = exprTy, Initialized = true, Const = true, TraceIfUnused = node.Name.Trace } );
		return state => { state.Scope.Set( name, expr( state ) ); return null; };
	}

	E2Op? Event( EventNode node )
	{
		var trace = node.Trace;
		AssertW( scope.IsGlobalScope || (include != null && scope.Depth() == 1), "Events cannot be nested inside of statements, they are compile time constructs. This will become a hard error in the future!", trace );

		var name = node.Name.Str!;
		var pars = new List<(string Name, string Type)>();
		foreach ( var param in node.Parameters )
		{
			var type = param.Type != null ? CheckType( param.Type ) : null;
			if ( type == null )
			{
				Warning( "Use of implicit parameter type is deprecated", param.Name.Trace, Fix( param.Name.Str + ":number", param.Name.Trace ) );
				type = "n";
			}
			pars.Add( (param.Name.Str!, type) );
		}

		registry.Events.TryGetValue( name, out var ev );
		Assert( ev != null, "No such event exists: '" + name + "'", trace );
		if ( pars.Count > ev!.Args.Count )
			Error( "Event '" + name + "' does not take arguments (" + string.Join( ", ", pars.Skip( ev.Args.Count ).Select( p => p.Type ) ) + ")", trace );

		for ( int k = 0; k < ev.Args.Count; k++ )
		{
			var arg = ev.Args[k];
			// tostring(arg) of the { placeholder, type } table: an address upstream.
			if ( k >= pars.Count ) Error( "Event '" + name + "' missing argument #" + (k + 1) + " of type table", trace );
			if ( arg.Type != pars[k].Type ) Error( "Mismatched event argument: " + arg.Type + " vs " + pars[k].Type, trace );
		}

		var file = include ?? "__main__";
		if ( RegisteredEvents.TryGetValue( name, out var existing ) && existing.ContainsKey( file ) )
			Error( "You can only register one event callback per file", trace );
		if ( existing == null ) RegisteredEvents[name] = existing = new();

		var block = Isolated( sc =>
		{
			for ( int k = 0; k < ev.Args.Count; k++ )
				sc.DeclVar( pars[k].Name, new E2VarData { Type = ev.Args[k].Type, Initialized = true } );
			return CompileStmt( node.Block ) ?? Nop;
		} );

		var p = pars.ToArray();
		existing[file] = ( state, args ) =>
		{
			var (ss, sid, sc) = (state.Scopes, state.ScopeID, state.Scope);
			var scope = new E2Scope();
			state.Scopes = E2ScopeList.Of( state.GlobalScope );
			state.Scopes[1] = scope;
			state.Scope = scope;
			state.ScopeID = 1;
			for ( int i = 0; i < p.Length; i++ ) scope.Set( p[i].Name, i < args.Length ? args[i] : null );
			block( state );
			(state.Scopes, state.ScopeID, state.Scope) = (ss, sid, sc);
		};
		return null;
	}

	// ---- expressions ----

	(E2Op?, string?) ExprDefault( DefaultNode node )
	{
		var (cond, condTy) = CompileExpr( node.Cond );
		var (expr, exprTy) = CompileExpr( node.Rhs );
		Assert( condTy == exprTy, "Cannot use default (?:) operator with differing types", node.Trace );
		var op = GetOperator( "is", new[] { condTy }, node.Trace );
		return (state =>
		{
			var iff = cond( state );
			return Num( op.Fn( state, new[] { iff }, op.Types ) ) != 0 && Lua.Truthy( iff ) ? iff : expr( state );
		}, condTy);
	}

	(E2Op?, string?) ExprTernary( TernaryNode node )
	{
		var (cond, condTy) = CompileExpr( node.Cond );
		var (iff, iffTy) = CompileExpr( node.IfTrue );
		var (els, elsTy) = CompileExpr( node.IfFalse );
		Assert( iffTy == elsTy, "Cannot use ternary (A ? B : C) operator with differing types", node.Trace );
		var op = GetOperator( "is", new[] { condTy }, node.Trace );
		return (state =>
		{
			if ( Num( op.Fn( state, new[] { cond( state ) }, op.Types ) ) != 0 )
			{
				var v = iff( state );
				if ( Lua.Truthy( v ) ) return v;
			}
			return els( state );
		}, iffTy);
	}

	(E2Op?, string?) ExprLiteral( LiteralNode node )
	{
		var val = node.Value;
		scope.Data.Ops += 0.125;
		if ( val is double[] arr ) return (_ => arr, node.Type);
		return (_ => val, node.Type);
	}

	(E2Op?, string?) ExprIdent( IdentNode node )
	{
		var name = node.Token.Str!;
		var v = scope.LookupVar( name );
		Assert( v != null, "Undefined variable (" + name + ")", node.Trace );
		v!.TraceIfUnused = null;
		AssertW( v.Initialized, "Use of variable [" + name + "] before initialization", node.Trace );
		scope.Data.Ops += 0.25;
		var id = v.Depth;
		return (state => state.Scopes[id]!.Get( name ), v.Type);
	}

	static Node ConstNode( object val, Trace trace ) => val switch
	{
		double d => new LiteralNode( "n", d, trace ),
		string s => new LiteralNode( "s", s, trace ),
		Vec3 v => VecCall( "vec", v.X, v.Y, v.Z, trace ),
		Ang a => VecCall( "ang", a.P, a.Y, a.R, trace ),
		WireEntityRef e => new LiteralNode( "e", e, trace ),
		_ => null!,
	};

	static Node VecCall( string fn, double a, double b, double c, Trace trace )
	{
		var tok = new Token( TokenVariant.String, fn );
		return new CallNode( tok, new() { new LiteralNode( "n", a, trace ), new LiteralNode( "n", b, trace ), new LiteralNode( "n", c, trace ) }, trace );
	}

	(E2Op?, string?) ExprConstant( IdentNode node )
	{
		var name = node.Token.Str!;
		var trace = node.Trace;
		registry.Constants.TryGetValue( name, out var c );
		Assert( c != null, "Invalid constant: " + name, trace );
		var value = c!.Resolve( game );
		switch ( value )
		{
			case double or string or WireEntityRef: return Visit( ConstNode( value, trace ), false );
			case Vec3 when registry.HasFunction( "vec(nnn)" ): return Visit( ConstNode( value, trace ), false );
			case Ang when registry.HasFunction( "ang(nnn)" ): return Visit( ConstNode( value, trace ), false );
			case System.Collections.IList list:
				var outNodes = new List<Node>();
				foreach ( var item in list )
				{
					if ( item is double or string or Vec3 or Ang or WireEntityRef ) outNodes.Add( ConstNode( item, trace ) );
					else Error( "Constant " + name + " has invalid data type", trace );
				}
				return Visit( new CollectionNode( NodeVariant.ExprArray, outNodes.Count == 0 ? null : outNodes, outNodes.Count == 0 ? new() : null, trace ), false );
		}
		throw Err( "Constant " + name + " has invalid data type", trace );
	}

	(E2Op?, string?) ExprArray( CollectionNode node )
	{
		var trace = node.Trace;
		if ( node.Count == 0 ) return (_ => new List<object?>(), "r");
		if ( node.Pairs != null )
		{
			var numbers = new List<(E2Op Key, E2Op Value)>();
			foreach ( var (k, v) in node.Pairs )
			{
				var (key, keyTy) = CompileExpr( k );
				if ( keyTy == "n" )
				{
					var (value, ty) = CompileExpr( v );
					Assert( !BlockedArrayTypes.Contains( ty ), "Cannot use type " + ty + " as array value", v.Trace );
					numbers.Add( (key, value) );
				}
				else Error( "Cannot use type " + keyTy + " as array key", k.Trace );
			}
			var nums = numbers.ToArray();
			return (state =>
			{
				var array = new List<object?>();
				foreach ( var (key, value) in nums )
				{
					TablePerfInc( state );
					var kv = key( state );
					var val = value( state );
					ArraySet( array, kv, val );
				}
				return array;
			}, "r");
		}

		var args = new List<E2Op>();
		foreach ( var arg in node.Values! )
		{
			var (value, ty) = CompileExpr( arg );
			Assert( !BlockedArrayTypes.Contains( ty ), "Cannot use type " + ty + " as array value", trace );
			args.Add( value );
		}
		var a = args.ToArray();
		return (state =>
		{
			var array = new List<object?>( a.Length );
			foreach ( var v in a )
			{
				TablePerfInc( state );
				array.Add( v( state ) );
			}
			return array;
		}, "r");
	}

	/// <summary>array[key] = value for a Lua sequence stored as a list (integer keys >= 1, holes as null).</summary>
	public static void ArraySet( List<object?> array, object? key, object? value )
	{
		if ( key is not double d || d < 1 || d != Math.Floor( d ) || d > 1 << 24 ) return;
		var i = (int)d - 1;
		while ( array.Count <= i ) array.Add( null );
		array[i] = value;
		while ( array.Count > 0 && array[^1] == null ) array.RemoveAt( array.Count - 1 );
	}

	(E2Op?, string?) ExprTable( CollectionNode node )
	{
		if ( node.Count == 0 ) return (_ => new E2Table(), "t");
		if ( node.Pairs != null )
		{
			var strings = new List<(E2Op, E2Op, string)>();
			var numbers = new List<(E2Op, E2Op, string)>();
			var size = node.Pairs.Count;
			foreach ( var (k, v) in node.Pairs )
			{
				var (key, keyTy) = CompileExpr( k );
				var (value, valueTy) = CompileExpr( v );
				if ( keyTy == "s" ) strings.Add( (key, value, valueTy) );
				else if ( keyTy == "n" ) numbers.Add( (key, value, valueTy) );
				else Error( "Cannot use type " + keyTy + " as table key", k.Trace );
			}
			var ss = strings.ToArray();
			var ns = numbers.ToArray();
			return (state =>
			{
				var ret = new E2Table();
				foreach ( var (key, value, vt) in ss )
				{
					TablePerfInc( state );
					var kk = (string)key( state )!;
					var vv = value( state );
					if ( vv != null ) { ret.S[kk] = vv; ret.STypes[kk] = vt; }
					else { ret.S.Remove( kk ); ret.STypes[kk] = vt; }
				}
				foreach ( var (key, value, vt) in ns )
				{
					TablePerfInc( state );
					var kk = Num( key( state ) );
					var vv = value( state );
					if ( vv != null ) { ret.N[kk] = vv; ret.NTypes[kk] = vt; }
					else { ret.N.Remove( kk ); ret.NTypes[kk] = vt; }
				}
				ret.Size = size;
				return ret;
			}, "t");
		}

		var args = new List<(E2Op, string)>();
		foreach ( var arg in node.Values! ) args.Add( CompileExpr( arg ) );
		var a = args.ToArray();
		return (state =>
		{
			var ret = new E2Table();
			for ( int i = 0; i < a.Length; i++ )
			{
				TablePerfInc( state );
				var v = a[i].Item1( state );
				if ( v != null ) ret.N[i + 1] = v;
				ret.NTypes[i + 1] = a[i].Item2;
			}
			ret.Size = a.Length;
			return ret;
		}, "t");
	}

	(E2Op?, string?) ExprFunction( LambdaNode node )
	{
		var trace = node.Trace;
		var fn = new E2FnData();
		var paramNames = new List<string>();
		var paramTypes = new List<string>();
		var nargs = node.Parameters.Count;

		var block = InScope( sc =>
		{
			sc.Data.Function = ("<anonymous>", fn);
			foreach ( var param in node.Parameters )
			{
				Assert( param.Type != null, "Cannot omit parameter type for lambda, annotate with :<type>", param.Name.Trace );
				var t = CheckType( param.Type! );
				Assert( t != null, "Cannot use void as parameter", param.Name.Trace );
				paramNames.Add( param.Name.Str! );
				paramTypes.Add( t! );
				Assert( !param.Variadic, "Variadic lambdas are not supported, use an array instead", param.Name.Trace );
				sc.DeclVar( param.Name.Str!, new E2VarData { Type = t!, Initialized = true, TraceIfUnused = param.Name.Trace } );
			}
			var b = CompileStmt( node.Block ) ?? Nop;
			if ( fn.Ret != null ) Assert( sc.Data.Dead != Dead.No, "Not all codepaths return a value of type '" + fn.Ret + "'", trace );
			return b;
		} );

		var ret = fn.Ret;
		var expectedSig = string.Concat( paramTypes );
		var names = paramNames.ToArray();
		scope.Data.Ops += 25;

		return (state =>
		{
			var after = state.ScopeID + 1;
			var inherited = new E2ScopeList();
			for ( int i = 0; i <= state.ScopeID; i++ ) inherited[i] = state.Scopes[i];
			return new E2Lambda( expectedSig, ret, args =>
			{
				var (ss, sc, sid) = (state.Scopes, state.Scope, state.ScopeID);
				state.Prf += 10;
				state.EnterCall();
				var scope = new E2Scope();
				state.Scopes = inherited;
				state.ScopeID = after;
				state.Scopes[after] = scope;
				state.Scope = scope;
				for ( int i = 0; i < nargs; i++ ) scope.Set( names[i], i < args.Length ? args[i] : null );
				block( state );
				state.LeaveCall();
				(state.ScopeID, state.Scope, state.Scopes) = (sid, sc, ss);
				state.Return = false;
				return state.ReturnVal;
			} );
		}, "f");
	}

	(E2Op?, string?) Infix( BinaryNode node )
	{
		var (lhs, lhsTy) = CompileExpr( node.Lhs );
		var (rhs, rhsTy) = CompileExpr( node.Rhs );
		var op = GetOperator( Lua.Lower( E2Lexicon.OperatorName( node.Op )! ), new[] { lhsTy, rhsTy }, node.Trace );
		return (state => op.Fn( state, new[] { lhs( state ), rhs( state ) }, op.Types ), op.Ret);
	}

	(E2Op?, string?) ExprLogicalOp( BinaryNode node )
	{
		var (lhs, lhsTy) = CompileExpr( node.Lhs );
		var (rhs, rhsTy) = CompileExpr( node.Rhs );
		var opL = GetOperator( "is", new[] { lhsTy }, node.Trace );
		var opR = GetOperator( "is", new[] { rhsTy }, node.Trace );
		Assert( opL.Ret == "n", "Cannot perform logical operation on type " + opL.Ret, node.Trace );
		Assert( opR.Ret == "n", "Cannot perform logical operation on type " + opR.Ret, node.Trace );
		if ( node.Op == Operator.Or )
			return (state => Num( opL.Fn( state, new[] { lhs( state ) }, opL.Types ) ) != 0 || Num( opR.Fn( state, new[] { rhs( state ) }, opR.Types ) ) != 0 ? 1.0 : 0.0, "n");
		return (state => Num( opL.Fn( state, new[] { lhs( state ) }, opL.Types ) ) != 0 && Num( opR.Fn( state, new[] { rhs( state ) }, opR.Types ) ) != 0 ? 1.0 : 0.0, "n");
	}

	(E2Op?, string?) ExprEquals( BinaryNode node )
	{
		var (lhs, lhsTy) = CompileExpr( node.Lhs );
		var (rhs, rhsTy) = CompileExpr( node.Rhs );
		Assert( lhsTy == rhsTy, "Cannot perform equality operation on differing types", node.Trace );
		var op = GetOperator( "eq", new[] { lhsTy, rhsTy }, node.Trace );
		Assert( op.Ret == "n", "Cannot use perform equality operation on type " + lhsTy, node.Trace );
		if ( node.Op == Operator.Eq ) return (state => op.Fn( state, new[] { lhs( state ), rhs( state ) }, op.Types ), "n");
		if ( node.Op == Operator.Neq ) return (state => Num( op.Fn( state, new[] { lhs( state ), rhs( state ) }, op.Types ) ) == 0 ? 1.0 : 0.0, "n");
		return (null, null);
	}

	(E2Op?, string?) ExprUnaryOp( UnaryOpNode node )
	{
		var (exp, ty) = CompileExpr( node.Expr );
		if ( node.Op == Operator.Not )
		{
			var op = GetOperator( "is", new[] { ty }, node.Trace );
			return (state => Num( op.Fn( state, new[] { exp( state ) }, op.Types ) ) == 0 ? 1.0 : 0.0, "n");
		}
		if ( node.Op == Operator.Sub )
		{
			var op = GetOperator( "neg", new[] { ty }, node.Trace );
			return (state => op.Fn( state, new[] { exp( state ) }, op.Types ), op.Ret);
		}
		return (null, null);
	}

	(E2Op?, string?) ExprUnaryWire( UnaryWireNode node )
	{
		var trace = node.Trace;
		var varName = node.Ident.Str!;
		var v = scope.LookupVar( varName );
		Assert( v != null, "Undefined variable (" + varName + ")", trace );
		v!.TraceIfUnused = null;
		AssertW( v.Initialized, "Use of variable [" + varName + "] before initialization", trace );

		switch ( node.Op )
		{
			case Operator.Dlt:
			{
				Warning( "Delta operator ($) is deprecated. Recommended to handle variable differences yourself.", trace );
				Assert( v.Depth == 0, "Delta operator ($) can not be used on temporary variables", trace );
				var sub = GetOperator( "sub", new[] { v.Type, v.Type }, trace );
				var dname = "$" + varName;
				return (state => sub.Fn( state, new[] { state.GlobalScope.Get( varName ), state.GlobalScope.Get( dname ) }, sub.Types ), sub.Ret);
			}
			case Operator.Trg:
				return (state => state.TriggerInput == varName ? 1.0 : 0.0, "n");
			case Operator.Imp:
				if ( inputs.Lookup.ContainsKey( varName ) )
					return (state => state.Entity!.Inputs![varName].Src is { IsValid: true } ? 1.0 : 0.0, "n");
				if ( outputs.Lookup.ContainsKey( varName ) )
					return (state =>
					{
						var tbl = state.Entity!.Outputs![varName].Connected;
						double ret = tbl.Count;
						foreach ( var c in tbl ) if ( !c.Entity.IsValid ) ret--;
						return ret;
					}, "n");
				Error( "Can only use connected (->) operator on inputs or outputs", trace );
				break;
		}
		return (null, null);
	}

	(E2Op?, string?) ExprIndex( IndexNode node )
	{
		var (expr, exprTy) = CompileExpr( node.Expr );
		foreach ( var index in node.Indices )
		{
			var (key, keyTy) = CompileExpr( index.Key );
			OpRef op;
			if ( index.Type != null )
			{
				var ty = CheckType( index.Type );
				op = GetOperator( "indexget", new[] { exprTy, keyTy, ty! }, index.Trace );
			}
			else op = GetOperator( "indexget", new[] { exprTy, keyTy }, index.Trace );
			exprTy = op.Ret;
			var handle = expr;
			expr = state => op.Fn( state, new[] { handle( state ), key( state ) }, op.Types );
		}
		return (expr, exprTy);
	}

	static string? RetOf( E2FnData fn ) => fn.Ret != null && fn.Ret != "" ? fn.Ret : null;

	void CallWarnings( E2FnData fnData, string name, Trace trace, bool usedAsStmt )
	{
		scope.Data.Ops += fnData.Cost;
		AssertW( !(usedAsStmt && fnData.Attrs.Nodiscard), "The return value of this function cannot be discarded", trace );
		if ( fnData.Attrs.Deprecated is { } dep && dep is not false )
			Warning( "Use of deprecated function (" + name + ") " + (dep as string ?? ""), trace );
	}

	static E2Op BuiltinCall( E2FnData fnData, E2Op[] args, string[] types, E2Op? meta )
	{
		if ( fnData.Lazy is { } lazy )
		{
			var largs = meta != null ? new[] { meta }.Concat( args ).ToArray() : args;
			return state => lazy( state, largs, types );
		}
		var fn = fnData.Op!;
		var n = args.Length;
		if ( meta == null )
			return state =>
			{
				var rargs = new object?[n];
				for ( int k = 0; k < n; k++ ) rargs[k] = args[k]( state );
				return fn( state, rargs, types );
			};
		return state =>
		{
			var rargs = new object?[n + 1];
			rargs[0] = meta( state );
			for ( int k = 0; k < n; k++ ) rargs[k + 1] = args[k]( state );
			return fn( state, rargs, types );
		};
	}

	(E2Op?, string?) ExprCall( CallNode node, bool usedAsStmt )
	{
		var trace = node.Trace;
		var name = node.Name;
		var fname = name.Str!;

		if ( fname == "changed" )
		{
			if ( node.Args.Count == 0 ) throw new InvalidOperationException( "attempt to index a nil value" );
			if ( node.Args[0] is IdentNode { Variant: NodeVariant.ExprIdent } id && inputs.Lookup.ContainsKey( id.Token.Str! ) )
				Warning( "Use ~ instead of changed() for inputs", trace, Fix( "~" + id.Token.Str, trace ) );
		}

		var args = new List<E2Op>();
		var types = new List<string>();
		foreach ( var arg in node.Args )
		{
			var (ae, t) = CompileExpr( arg );
			args.Add( ae ); types.Add( t );
		}

		var argSig = string.Concat( types );
		var (fnData, _, _) = GetFunction( fname, types );
		Assert( fnData != null, "No such function: " + fname + "(" + string.Join( ", ", types ) + ")", name.Trace );
		CallWarnings( fnData!, fname, trace, usedAsStmt );
		if ( fnData!.Attrs.Noreturn ) scope.Data.Dead = Dead.Yes;

		var a = args.ToArray();
		var ty = types.ToArray();
		var n = a.Length;
		var ret = RetOf( fnData );

		E2FnData? userFunction = UserFunctions.TryGetValue( fname, out var ov ) ? ov.GetValueOrDefault( argSig ) : null;
		if ( userFunction != null )
		{
			if ( Strict )
				return (state =>
				{
					var rargs = new object?[n];
					for ( int k = 0; k < n; k++ ) rargs[k] = a[k]( state );
					return userFunction.Op!( state, rargs, ty );
				}, ret);
			var fullSig = fname + "(" + argSig + ")";
			return (state =>
			{
				var rargs = new object?[n];
				for ( int k = 0; k < n; k++ ) rargs[k] = a[k]( state );
				if ( state.Funcs.TryGetValue( fullSig, out var f ) ) return f( state, rargs, ty );
				throw state.ForceThrow( "No such function defined at runtime: " + fullSig );
			}, ret);
		}
		return (BuiltinCall( fnData, a, ty, null ), ret);
	}

	(E2Op?, string?) ExprMethodCall( MethodCallNode node, bool usedAsStmt )
	{
		var trace = node.Trace;
		var name = node.Method;
		var fname = name.Str!;
		var args = new List<E2Op>();
		var types = new List<string>();
		foreach ( var arg in node.Args )
		{
			var (ae, t) = CompileExpr( arg );
			args.Add( ae ); types.Add( t );
		}
		var argSig = string.Concat( types );
		var (meta, metaType) = CompileExpr( node.Expr );

		var (fnData, _, _) = GetFunction( fname, types, metaType );
		Assert( fnData != null, "No such method: " + (metaType ?? "void") + ":" + fname + "(" + string.Join( ", ", types ) + ")", name.Trace );
		CallWarnings( fnData!, fname, trace, usedAsStmt );

		var a = args.ToArray();
		var ty = types.ToArray();
		var n = a.Length;

		E2FnData? userMethod = UserMethods.TryGetValue( metaType, out var byName ) && byName.TryGetValue( fname, out var ov ) ? ov.GetValueOrDefault( argSig ) : null;
		if ( userMethod != null )
		{
			var ret = RetOf( fnData! );
			if ( Strict )
				return (state =>
				{
					var rargs = new object?[n + 1];
					rargs[0] = meta( state );
					for ( int k = 0; k < n; k++ ) rargs[k + 1] = a[k]( state );
					return userMethod.Op!( state, rargs, ty );
				}, ret);
			var fullSig = fname + "(" + metaType + ":" + argSig + ")";
			return (state =>
			{
				var rargs = new object?[n + 1];
				rargs[0] = meta( state );
				for ( int k = 0; k < n; k++ ) rargs[k + 1] = a[k]( state );
				if ( state.Funcs.TryGetValue( fullSig, out var f ) ) return f( state, rargs, ty );
				throw state.ForceThrow( "No such method defined at runtime: " + fullSig );
			}, ret);
		}
		// Builtin methods return fn_data.ret as is ("" for void, which then passes as a value type).
		return (BuiltinCall( fnData!, a, ty, meta ), fnData!.Ret);
	}

	static E2RuntimeException MismatchRet( E2Context state, string? r, string? retType ) =>
		state.ForceThrow( "Mismatching return types. Got " + (r ?? "void") + ", expected " + (retType ?? "void") );

	(E2Op?, string?) ExprDynCall( DynCallNode node )
	{
		var trace = node.Trace;
		var (expr, exprTy) = CompileExpr( node.Expr );
		var args = new List<E2Op>();
		var argTypes = new List<string>();
		foreach ( var arg in node.Args )
		{
			var (a, t) = CompileExpr( arg );
			args.Add( a ); argTypes.Add( t );
		}
		var retType = node.ReturnType != null ? CheckType( node.ReturnType ) : null;
		var a0 = args.ToArray();
		var nargs = a0.Length;

		if ( exprTy == "s" )
		{
			Warning( "String calls are deprecated. Use lambdas instead. This will be an error on @strict in the future.", trace );
			scope.Data.Ops += 25;
			var typeSig = string.Concat( argTypes );
			var argSig = "(" + typeSig + ")";
			var metaArgSig = argTypes.Count >= 1 ? "(" + argTypes[0] + ":" + string.Concat( argTypes.Skip( 1 ) ) + ")" : "()";
			var reg = registry;
			// One arg_types table per call site, as upstream's upvalue (changed() keys its state by it).
			var types = argTypes.ToArray();

			return (state =>
			{
				var rargs = new object?[nargs];
				for ( int k = 0; k < nargs; k++ ) rargs[k] = a0[k]( state );

				var fnName = (string)expr( state )!;
				string sig = fnName + argSig, metaSig = fnName + metaArgSig;

				if ( state.Funcs.TryGetValue( sig, out var fn ) || state.Funcs.TryGetValue( metaSig, out fn ) )
				{
					var r = state.FuncsRet.GetValueOrDefault( sig ) ?? state.FuncsRet.GetValueOrDefault( metaSig );
					if ( r != retType && !(retType == null || r == "") ) throw MismatchRet( state, r, retType );
					return fn( state, rargs, types );
				}

				var b = reg.GetFunction( sig ) ?? reg.GetFunction( metaSig );
				if ( b != null )
				{
					var r = b.Ret;
					if ( r != retType && !(retType == null || r == "") ) throw MismatchRet( state, r, retType );
					return CallBuiltin( state, b, rargs, types );
				}

				for ( int i = nargs; i >= 0; i-- )
				{
					var prefix = Lua.Sub( typeSig, 1, i );
					var varsig = fnName + "(" + prefix + "...)";
					var vb = reg.GetFunction( varsig );
					if ( vb != null )
					{
						var r = vb.Ret;
						if ( r != retType && !(retType == null && r == "") ) throw MismatchRet( state, r, retType );
						if ( !vb.Attrs.Legacy && varsig == "array(...)" )
						{
							var rl = rargs.ToList();
							var tl = types.ToList();
							int j = 0;
							while ( j < tl.Count )
							{
								var ty = tl[j];
								if ( BlockedArrayTypes.Contains( ty ) )
								{
									rl.RemoveAt( j ); tl.RemoveAt( j );
									throw state.ForceThrow( "Cannot use type " + ty + " for argument #" + (j + 1) + " in stringcall array creation" );
								}
								j++;
							}
						}
						return CallBuiltin( state, vb, rargs, types );
					}

					if ( state.Funcs.TryGetValue( fnName + "(" + prefix + "..r)", out var rf ) )
					{
						foreach ( var ty in types )
							if ( BlockedArrayTypes.Contains( ty ) ) throw state.ForceThrow( "Cannot pass array into variadic array function" );
						return rf( state, rargs, types );
					}
					if ( state.Funcs.TryGetValue( fnName + "(" + prefix + "..t)", out var tf ) ) return tf( state, rargs, types );
				}

				throw state.ForceThrow( "No such function: " + fnName + argSig );
			}, retType);
		}
		if ( exprTy == "f" )
		{
			var sig = string.Concat( argTypes );
			var lname = node.Expr is IdentNode idn ? idn.Token.Str : null;
			return (state =>
			{
				var f = expr( state ) as E2Lambda;
				if ( f == null ) throw state.ForceThrow( "An uninitialized lambda (" + (lname ?? "unknown") + ") was called" );
				if ( f.ArgSig != sig ) throw state.ForceThrow( "Incorrect arguments passed to lambda, expected (" + f.ArgSig + ") got (" + sig + ")" );
				if ( f.Ret != retType ) throw state.ForceThrow( "Expected type " + (retType ?? "void") + " from lambda, got " + (f.Ret ?? "void") );
				var rargs = new object?[nargs];
				for ( int k = 0; k < nargs; k++ ) rargs[k] = a0[k]( state );
				return f.Fn( rargs );
			}, retType);
		}
		throw Err( "Cannot call type of " + exprTy, trace );
	}

	/// <summary>Calls a builtin from a string call with already evaluated arguments.</summary>
	static object? CallBuiltin( E2Context state, E2Function fn, object?[] rargs, string[] types )
	{
		if ( fn.Lazy != null )
		{
			var ops = rargs.Select( v => (E2Op)(_ => v) ).ToArray();
			return fn.Lazy( state, ops, types );
		}
		return fn.Op!( state, rargs, types );
	}
}
