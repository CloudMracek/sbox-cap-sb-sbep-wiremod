using System;
using System.Collections.Generic;

namespace Wire.E2;

/// <summary>Parser.Variant (NodeVariant in base/parser.lua). Names and values match upstream.</summary>
public enum NodeVariant
{
	Block = 1,

	// Statements
	/// <summary>`if (1) {} elseif (1) {} else {}`</summary>
	If = 2,
	/// <summary>`while (1) {}`, `do {} while(1)`</summary>
	While = 3,
	/// <summary>`for (I = 1, 2, 3) {}`</summary>
	For = 4,
	/// <summary>`foreach(K, V = T) {}`</summary>
	Foreach = 5,
	Break = 6,
	Continue = 7,
	Return = 8,
	Increment = 9,
	Decrement = 10,
	/// <summary>`+=`, `-=`, `*=`, `/=`</summary>
	CompoundArithmetic = 11,
	/// <summary>`X = Y[2, number] = Z[2] = 5` or `local X = 5`</summary>
	Assignment = 12,
	/// <summary>`const X = 5`</summary>
	Const = 13,
	Switch = 14,
	/// <summary>`function test() {}`</summary>
	Function = 15,
	/// <summary>`#include "file"`</summary>
	Include = 16,
	/// <summary>`try {} catch (Err) {}`</summary>
	Try = 17,

	// Compile time constructs
	/// <summary>`event tick() {}`</summary>
	Event = 18,

	// Expressions
	/// <summary>`X ? Y : Z`</summary>
	ExprTernary = 19,
	/// <summary>`X ?: Y`</summary>
	ExprDefault = 20,
	/// <summary>`|` `&amp;` (yes, flipped upstream)</summary>
	ExprLogicalOp = 21,
	/// <summary>`||` `&amp;&amp;` `^^`</summary>
	ExprBinaryOp = 22,
	/// <summary>`&gt;` `&lt;` `&gt;=` `&lt;=`</summary>
	ExprComparison = 23,
	/// <summary>`==` `!=`</summary>
	ExprEquals = 24,
	/// <summary>`&gt;&gt;` `&lt;&lt;`</summary>
	ExprBitShift = 25,
	/// <summary>`+` `-` `*` `/` `^` `%`</summary>
	ExprArithmetic = 26,
	/// <summary>`-` `+` `!`</summary>
	ExprUnaryOp = 27,
	/// <summary>`&lt;EXPR&gt;:call()`</summary>
	ExprMethodCall = 28,
	/// <summary>`&lt;EXPR&gt;[&lt;EXPR&gt;, &lt;type&gt;?]`</summary>
	ExprIndex = 29,
	/// <summary>`(&lt;EXPR&gt;)`; never produced by the parser (groups return the inner node).</summary>
	ExprGrouped = 30,
	/// <summary>`call()`</summary>
	ExprCall = 31,
	/// <summary>`Var()`</summary>
	ExprDynCall = 32,
	/// <summary>`~Var` `$Var` `->Var`</summary>
	ExprUnaryWire = 33,
	/// <summary>`array(1, 2, 3)` or `array(1 = 2, 2 = 3)`</summary>
	ExprArray = 34,
	/// <summary>`table(1, 2, 3)` or `table(1 = 2, "test" = 3)`</summary>
	ExprTable = 35,
	/// <summary>`function() {}`</summary>
	ExprFunction = 36,
	/// <summary>`"test"` `5e2` `4.023` `4j`</summary>
	ExprLiteral = 37,
	/// <summary>`Variable`</summary>
	ExprIdent = 38,
	/// <summary>`_FOO`</summary>
	ExprConstant = 39,
}

/// <summary>
/// Parser.Node. Upstream keeps a positional `data` table per variant; each subclass names those slots
/// (the doc comment on each gives the upstream index).
/// </summary>
public abstract class Node
{
	public NodeVariant Variant { get; }
	public Trace Trace { get; }
	protected Node( NodeVariant variant, Trace trace ) { Variant = variant; Trace = trace; }

	/// <summary>Node:isExpr()</summary>
	public bool IsExpr => Variant >= NodeVariant.ExprTernary;

	/// <summary>Node:instr()</summary>
	public string Instr => Variant.ToString();

	public override string ToString() => $"Node {{ variant = {Variant}, trace = {Trace} }}";
}

/// <summary>Block: data = Node[]</summary>
public sealed class BlockNode : Node
{
	public List<Node> Stmts { get; }
	public BlockNode( List<Node> stmts, Trace trace ) : base( NodeVariant.Block, trace ) => Stmts = stmts;
}

/// <summary>If: data = { {cond, block}, ..., {nil, else_block}? }</summary>
public sealed class IfNode : Node
{
	public List<(Node? Cond, BlockNode Block)> Chain { get; }
	public IfNode( List<(Node? Cond, BlockNode Block)> chain, Trace trace ) : base( NodeVariant.If, trace ) => Chain = chain;
}

/// <summary>While: data = { cond, block, is_do_while }</summary>
public sealed class WhileNode : Node
{
	public Node Cond { get; }
	public BlockNode Block { get; }
	public bool IsDoWhile { get; }
	public WhileNode( Node cond, BlockNode block, bool isDoWhile, Trace trace ) : base( NodeVariant.While, trace ) { Cond = cond; Block = block; IsDoWhile = isDoWhile; }
}

/// <summary>For: data = { var, start, stop, step?, block }</summary>
public sealed class ForNode : Node
{
	public Token Var { get; }
	public Node Start { get; }
	public Node Stop { get; }
	public Node? Step { get; }
	public BlockNode Block { get; }
	public ForNode( Token var, Node start, Node stop, Node? step, BlockNode block, Trace trace ) : base( NodeVariant.For, trace ) { Var = var; Start = start; Stop = stop; Step = step; Block = block; }
}

/// <summary>Foreach: data = { key, key_type?, value, value_type, table, block }</summary>
public sealed class ForeachNode : Node
{
	public Token Key { get; }
	public Token? KeyType { get; }
	public Token Value { get; }
	public Token ValueType { get; }
	public Node Table { get; }
	public BlockNode Block { get; }
	public ForeachNode( Token key, Token? keyType, Token value, Token valueType, Node table, BlockNode block, Trace trace ) : base( NodeVariant.Foreach, trace )
	{
		Key = key; KeyType = keyType; Value = value; ValueType = valueType; Table = table; Block = block;
	}
}

/// <summary>Break / Continue: data = nil</summary>
public sealed class SimpleNode : Node
{
	public SimpleNode( NodeVariant variant, Trace trace ) : base( variant, trace ) { }
}

/// <summary>Return: data = expr or nil</summary>
public sealed class ReturnNode : Node
{
	public Node? Expr { get; }
	public ReturnNode( Node? expr, Trace trace ) : base( NodeVariant.Return, trace ) => Expr = expr;
}

/// <summary>Increment / Decrement: data = var token</summary>
public sealed class IncDecNode : Node
{
	public Token Var { get; }
	public IncDecNode( NodeVariant variant, Token var, Trace trace ) : base( variant, trace ) => Var = var;
}

/// <summary>CompoundArithmetic: data = { var, op (Add/Sub/Mul/Div), expr }</summary>
public sealed class CompoundArithmeticNode : Node
{
	public Token Var { get; }
	public Operator Op { get; }
	public Node Expr { get; }
	public CompoundArithmeticNode( Token var, Operator op, Node expr, Trace trace ) : base( NodeVariant.CompoundArithmetic, trace ) { Var = var; Op = op; Expr = expr; }
}

/// <summary>An index: { expr, type token?, trace }</summary>
public sealed record Index( Node Key, Token? Type, Trace Trace );

/// <summary>An assignment target: { ident, indices, trace }</summary>
public sealed record AssignTarget( Token Ident, List<Index> Indices, Trace Trace );

/// <summary>Assignment: data = { is_local (the local/let token or nil), targets, value }</summary>
public sealed class AssignmentNode : Node
{
	public Token? Local { get; }
	public List<AssignTarget> Targets { get; }
	public Node Value { get; }
	public AssignmentNode( Token? local, List<AssignTarget> targets, Node value, Trace trace ) : base( NodeVariant.Assignment, trace ) { Local = local; Targets = targets; Value = value; }
}

/// <summary>Const: data = { name, value }</summary>
public sealed class ConstNode : Node
{
	public Token Name { get; }
	public Node Value { get; }
	public ConstNode( Token name, Node value, Trace trace ) : base( NodeVariant.Const, trace ) { Name = name; Value = value; }
}

/// <summary>Switch: data = { expr, { {case_expr, block}... }, default_block? }</summary>
public sealed class SwitchNode : Node
{
	public Node Expr { get; }
	public List<(Node Expr, BlockNode Block)> Cases { get; }
	public BlockNode? Default { get; }
	public SwitchNode( Node expr, List<(Node Expr, BlockNode Block)> cases, BlockNode? @default, Trace trace ) : base( NodeVariant.Switch, trace ) { Expr = expr; Cases = cases; Default = @default; }
}

/// <summary>A parameter: { name, type? (nil for the default, number), variadic }</summary>
public sealed record Parameter( Token Name, Token? Type, bool Variadic );

/// <summary>Function: data = { return_type?, meta_type?, name, parameters, block }</summary>
public sealed class FunctionNode : Node
{
	public Token? ReturnType { get; }
	public Token? MetaType { get; }
	public Token Name { get; }
	public List<Parameter> Parameters { get; }
	public BlockNode Block { get; }
	public FunctionNode( Token? returnType, Token? metaType, Token name, List<Parameter> parameters, BlockNode block, Trace trace ) : base( NodeVariant.Function, trace )
	{
		ReturnType = returnType; MetaType = metaType; Name = name; Parameters = parameters; Block = block;
	}
}

/// <summary>Include: data = path</summary>
public sealed class IncludeNode : Node
{
	public string Path { get; }
	public IncludeNode( string path, Trace trace ) : base( NodeVariant.Include, trace ) => Path = path;
}

/// <summary>Try: data = { try_block, err_ident, err_type?, catch_block }</summary>
public sealed class TryNode : Node
{
	public BlockNode TryBlock { get; }
	public Token ErrIdent { get; }
	public Token? ErrType { get; }
	public BlockNode CatchBlock { get; }
	public TryNode( BlockNode tryBlock, Token errIdent, Token? errType, BlockNode catchBlock, Trace trace ) : base( NodeVariant.Try, trace )
	{
		TryBlock = tryBlock; ErrIdent = errIdent; ErrType = errType; CatchBlock = catchBlock;
	}
}

/// <summary>Event: data = { name, parameters, block }</summary>
public sealed class EventNode : Node
{
	public Token Name { get; }
	public List<Parameter> Parameters { get; }
	public BlockNode Block { get; }
	public EventNode( Token name, List<Parameter> parameters, BlockNode block, Trace trace ) : base( NodeVariant.Event, trace ) { Name = name; Parameters = parameters; Block = block; }
}

/// <summary>ExprTernary: data = { cond, if_true, if_false }</summary>
public sealed class TernaryNode : Node
{
	public Node Cond { get; }
	public Node IfTrue { get; }
	public Node IfFalse { get; }
	public TernaryNode( Node cond, Node ifTrue, Node ifFalse, Trace trace ) : base( NodeVariant.ExprTernary, trace ) { Cond = cond; IfTrue = ifTrue; IfFalse = ifFalse; }
}

/// <summary>ExprDefault: data = { cond, rhs }</summary>
public sealed class DefaultNode : Node
{
	public Node Cond { get; }
	public Node Rhs { get; }
	public DefaultNode( Node cond, Node rhs, Trace trace ) : base( NodeVariant.ExprDefault, trace ) { Cond = cond; Rhs = rhs; }
}

/// <summary>ExprLogicalOp / ExprBinaryOp / ExprComparison / ExprEquals / ExprBitShift / ExprArithmetic: data = { lhs, op, rhs }</summary>
public sealed class BinaryNode : Node
{
	public Node Lhs { get; }
	public Operator Op { get; }
	public Node Rhs { get; }
	public BinaryNode( NodeVariant variant, Node lhs, Operator op, Node rhs, Trace trace ) : base( variant, trace ) { Lhs = lhs; Op = op; Rhs = rhs; }
}

/// <summary>ExprUnaryOp: data = { op (Sub/Not), expr }</summary>
public sealed class UnaryOpNode : Node
{
	public Operator Op { get; }
	public Node Expr { get; }
	public UnaryOpNode( Operator op, Node expr, Trace trace ) : base( NodeVariant.ExprUnaryOp, trace ) { Op = op; Expr = expr; }
}

/// <summary>ExprMethodCall: data = { expr, method name token, args }</summary>
public sealed class MethodCallNode : Node
{
	public Node Expr { get; }
	public Token Method { get; }
	public List<Node> Args { get; }
	public MethodCallNode( Node expr, Token method, List<Node> args, Trace trace ) : base( NodeVariant.ExprMethodCall, trace ) { Expr = expr; Method = method; Args = args; }
}

/// <summary>ExprIndex: data = { expr, indices }</summary>
public sealed class IndexNode : Node
{
	public Node Expr { get; }
	public List<Index> Indices { get; }
	public IndexNode( Node expr, List<Index> indices, Trace trace ) : base( NodeVariant.ExprIndex, trace ) { Expr = expr; Indices = indices; }
}

/// <summary>ExprCall: data = { fn name token, args }</summary>
public sealed class CallNode : Node
{
	public Token Name { get; }
	public List<Node> Args { get; }
	public CallNode( Token name, List<Node> args, Trace trace ) : base( NodeVariant.ExprCall, trace ) { Name = name; Args = args; }
}

/// <summary>ExprDynCall: data = { expr, args, return type token? }</summary>
public sealed class DynCallNode : Node
{
	public Node Expr { get; }
	public List<Node> Args { get; }
	public Token? ReturnType { get; }
	public DynCallNode( Node expr, List<Node> args, Token? returnType, Trace trace ) : base( NodeVariant.ExprDynCall, trace ) { Expr = expr; Args = args; ReturnType = returnType; }
}

/// <summary>ExprUnaryWire: data = { op (Trg/Dlt/Imp), ident }</summary>
public sealed class UnaryWireNode : Node
{
	public Operator Op { get; }
	public Token Ident { get; }
	public UnaryWireNode( Operator op, Token ident, Trace trace ) : base( NodeVariant.ExprUnaryWire, trace ) { Op = op; Ident = ident; }
}

/// <summary>
/// ExprArray / ExprTable: data = Node[] (positional) or { {key, value}... } (key-value). Exactly one of
/// <see cref="Values"/> / <see cref="Pairs"/> is set; `array()` comes out as an empty key-value list as upstream.
/// </summary>
public sealed class CollectionNode : Node
{
	public List<Node>? Values { get; }
	public List<(Node Key, Node Value)>? Pairs { get; }
	public int Count => Values?.Count ?? Pairs!.Count;
	public CollectionNode( NodeVariant variant, List<Node>? values, List<(Node Key, Node Value)>? pairs, Trace trace ) : base( variant, trace ) { Values = values; Pairs = pairs; }
}

/// <summary>ExprFunction: data = { parameters, block }</summary>
public sealed class LambdaNode : Node
{
	public List<Parameter> Parameters { get; }
	public BlockNode Block { get; }
	public LambdaNode( List<Parameter> parameters, BlockNode block, Trace trace ) : base( NodeVariant.ExprFunction, trace ) { Parameters = parameters; Block = block; }
}

/// <summary>
/// ExprLiteral: data = { type, value }: "n" double, "s" string, "c" double[2] {0, im}, "q" double[4].
/// </summary>
public sealed class LiteralNode : Node
{
	public string Type { get; }
	public object Value { get; }
	public LiteralNode( string type, object value, Trace trace ) : base( NodeVariant.ExprLiteral, trace ) { Type = type; Value = value; }
}

/// <summary>ExprIdent / ExprConstant: data = the token</summary>
public sealed class IdentNode : Node
{
	public Token Token { get; }
	public IdentNode( NodeVariant variant, Token token, Trace trace ) : base( variant, trace ) => Token = token;
}
