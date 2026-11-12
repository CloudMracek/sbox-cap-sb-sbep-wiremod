using System.Collections.Generic;
using Wire.E2;
using Xunit;
using static Wire.Tests.E2.E2Harness;

namespace Wire.Tests.E2;

/// <summary>base/compiler.lua: compile errors (messages as upstream builds them) and the language constructs at runtime.</summary>
public class CompilerTests
{
	[Theory]
	[InlineData( "X = Foo", "Undefined variable (Foo)" )]
	[InlineData( "X = $Foo", "Undefined variable (Foo)" )]
	[InlineData( "X = foo(1)", "No such function: foo(n)" )]
	[InlineData( "X = abs(\"x\")", "No such function: abs(s)" )]
	[InlineData( "X = abs(1, 2, 3)", "No such function: abs(n, n, n)" )]
	[InlineData( "X = \"x\":foo()", "No such method: s:foo()" )]
	[InlineData( "X = 1\nX = \"a\"", "Cannot assign type (s) to variable of type (n)" )]
	[InlineData( "X = 1 ? 1 : \"a\"", "Cannot use ternary (A ? B : C) operator with differing types" )]
	[InlineData( "X = 1 ?: \"a\"", "Cannot use default (?:) operator with differing types" )]
	[InlineData( "X = 1 == \"a\"", "Cannot perform equality operation on differing types" )]
	[InlineData( "X = 1 - \"a\"", "No such operator: sub (n, s)" )]
	[InlineData( "X = _NOPE", "Invalid constant: _NOPE" )]
	[InlineData( "if (1) { return 1 }", "Cannot use `return` outside of a function" )]
	// parser.lua stitches the trace to self:At(), which is nil when `return <expr>` ends the code: a Lua error upstream
	[InlineData( "return 1", "Internal error, see console for more details" )]
	[InlineData( "function number f() { return \"a\" }", "Function f expects return type (n) but was given (s)" )]
	[InlineData( "function number f(X) { if (X) { return 1 } }", "This function marked to return 'number' must return a value" )]
	[InlineData( "function f() { return }\nX = f()", "Cannot use void in expression position" )]
	[InlineData( "function f(X, X) {}", "Variable 'X' is already used as a parameter" )]
	[InlineData( "@strict\nfunction f() {}\nfunction f() {}", "Cannot override existing function 'f'" )]
	[InlineData( "function f() {}\nfunction number f() { return 1 }", "Cannot override with differing return type" )]
	[InlineData( "function number abs(N) { return N }", "Cannot overwrite existing function: abs(n)" )]
	[InlineData( "const X = 1\nX = 2", "Cannot assign to constant variable X" )]
	[InlineData( "event nope() {}", "No such event exists: 'nope'" )]
	[InlineData( "event removed(A:string) {}", "Mismatched event argument: n vs s" )]
	[InlineData( "event removed(A:number, B:number) {}", "Event 'removed' does not take arguments (n)" )]
	[InlineData( "X = abs()", "No such function: abs()" )]
	[InlineData( "X = exit()", "Cannot use void in expression position" )]
	[InlineData( "F = function(X) { return X }", "Cannot omit parameter type for lambda, annotate with :<type>" )]
	[InlineData( "F = function(X:number) { if (X) { return X } }", "Not all codepaths return a value of type 'n'" )]
	[InlineData( "try {} catch (E:number) {}", "Error type can only be string, for now" )]
	[InlineData( "X = 1\nX()", "Cannot call type of n" )]
	public void CompileErrors( string code, string message )
	{
		var err = CompileError( code );
		Assert.Contains( message, err );
	}

	[Fact]
	public void DiscardedNodiscardResultIsNotAnErrorButVoidIs()
	{
		// abs(1) as a statement only warns (nodiscard); the InlineData above checks a void call in expression position.
		Assert.Null( Run( "abs(1)" ) );
	}

	[Fact]
	public void UserFunctions()
	{
		Assert.Equal( 42.0, Num( "f(21)", "function number f(X:number) { return X * 2 }" ) );
		Assert.Equal( "ab", Str( "f(\"a\", \"b\")", "function string f(A:string, B:string) { return A + B }" ) );
		// methods
		Assert.Equal( 3.0, Num( "\"abc\":len2()", "function number string:len2() { return This:length() }" ) );
		// recursion
		Assert.Equal( 120.0, Num( "fact(5)", "function number fact(N) { if (N <= 1) { return 1 } return N * fact(N - 1) }" ) );
		// void function with an early return
		Assert.Equal( 1.0, Num( "G", "@persist G\nfunction g() { G = 1 if (G) { return } G = 2 }\ng()" ) );
	}

	[Fact]
	public void Lambdas()
	{
		Assert.Equal( 3.0, Num( "F(2)[number]", "F = function(X:number) { return X + 1 }" ) );
		// closures capture by reference to the enclosing scope
		Assert.Equal( 10.0, Num( "Mul(5)[number]", "K = 2\nMul = function(X:number) { return X * K }" ) );
		Assert.Equal( "void", Str( "R", "F = function() { }\nF()\nR = \"void\"" ) );
	}

	[Fact]
	public void LambdaWrongReturnTypeIsARuntimeError()
	{
		var err = Run( "F = function() { return 1 }\nX = F()[string]" );
		Assert.NotNull( err );
	}

	[Fact]
	public void TryCatch()
	{
		Assert.Equal( "boom", Str( "S", "S = \"\"\ntry { error(\"boom\") S = \"no\" } catch (E:string) { S = E }" ) );
		Assert.Equal( "ok", Str( "S", "S = \"\"\ntry { S = \"ok\" } catch (E) { S = E }" ) );
		// soft throws (self:throw) are only catchable under @strict; without it the default is returned
		Assert.Equal( "Base out of range", Str( "S", "@strict\nS = \"\"\ntry { X = \"1\":toNumber(1) } catch (E:string) { S = E }" ) );
		// exit() is not an error
		var chip = Ok( "@persist S:string\nS = \"a\"\ntry { exit() } catch (E:string) { S = E }\nS = \"b\"" );
		Assert.Equal( "a", chip.GetVar( "S" ) );
	}

	[Fact]
	public void SwitchFallsThrough()
	{
		const string code = "R = 0\nswitch (N) {\n case 1, R += 1\n case 2, R += 10\n case 3, R += 100 break\n default, R = -1\n}";
		Assert.Equal( 111.0, Num( "R", "N = 1\n" + code ) );
		Assert.Equal( 110.0, Num( "R", "N = 2\n" + code ) );
		Assert.Equal( 100.0, Num( "R", "N = 3\n" + code ) );
		Assert.Equal( -1.0, Num( "R", "N = 4\n" + code ) );
		// default always runs last, after the cases, unless a case broke out (wherever it is written)
		Assert.Equal( 110.0, Num( "R", "R = 0\nswitch (2) { case 1, R += 1 case 2, R += 10 default, R += 100 }" ) );
		Assert.Equal( 1.0, Num( "R", "R = 0\nswitch (9) { default, R += 1 case 1, R += 10 break case 2, R += 100 }" ) );
		// string switch
		Assert.Equal( 2.0, Num( "R", "R = 0\nswitch (\"b\") { case \"a\", R = 1 break case \"b\", R = 2 break }" ) );
	}

	[Fact]
	public void Loops()
	{
		Assert.Equal( 55.0, Num( "R", "R = 0\nfor (I = 1, 10) { R += I }" ) );
		Assert.Equal( 25.0, Num( "R", "R = 0\nfor (I = 1, 10, 2) { R += I }" ) );
		Assert.Equal( 9.0, Num( "R", "R = 0\nfor (I = 10, 1, -1) { if (I == 5) { continue } R++ if (R == 10) { break } }" ) );
		Assert.Equal( 5.0, Num( "R", "R = 0\nwhile (R < 5) { R++ }" ) );
		Assert.Equal( 1.0, Num( "R", "R = 0\ndo { R++ } while (0)" ) );
	}

	[Fact]
	public void IfElseIfElse()
	{
		const string code = "if (N == 1) { R = 10 } elseif (N == 2) { R = 20 } else { R = 30 }";
		Assert.Equal( 10.0, Num( "R", "N = 1\n" + code ) );
		Assert.Equal( 20.0, Num( "R", "N = 2\n" + code ) );
		Assert.Equal( 30.0, Num( "R", "N = 3\n" + code ) );
	}

	[Fact]
	public void LogicalAndOperators()
	{
		// | and & are the logical operators (short-circuiting), || && the same on numbers
		Assert.Equal( 1.0, Num( "0 | 2" ) );
		Assert.Equal( 0.0, Num( "1 & 0" ) );
		Assert.Equal( 1.0, Num( "!0" ) );
		Assert.Equal( 0.0, Num( "!\"a\"" ) );
		Assert.Equal( 1.0, Num( "\"a\" == \"a\"" ) );
		Assert.Equal( 1.0, Num( "1 != 2" ) );
		Assert.Equal( 4.0, Num( "0 ?: 4" ) );
		Assert.Equal( 3.0, Num( "3 ?: 4" ) );
		// short circuit: the right side is not evaluated
		Assert.Equal( 0.0, Num( "G", "@persist G\nfunction number g() { G = 1 return 1 }\nX = 0 & g()" ) );
	}

	[Fact]
	public void CompoundAssignment()
	{
		Assert.Equal( 4.0, Num( "R", "R = 10\nR -= 2\nR *= 2\nR /= 4\nR++\nR--\nR += 0" ) );
		Assert.Equal( "ab", Str( "S", "S = \"a\"\nS += \"b\"" ) );
	}

	[Fact]
	public void Scoping()
	{
		// local shadows inside a block; the global keeps its value
		Assert.Equal( 1.0, Num( "X", "X = 1\nif (1) { local X = 2 }" ) );
		// local inside a function is not visible outside, assignment to a global is
		Assert.Equal( 5.0, Num( "Y", "Y = 0\nfunction f() { local Z = 3 Y = 5 }\nf()" ) );
	}

	[Fact]
	public void StringCalls()
	{
		Assert.Equal( 2.0, Num( "\"abs\"(-2)[number]" ) );
	}

	[Fact]
	public void Events()
	{
		var chip = Ok( "@persist R\nevent removed(Resetting:number) { R = Resetting + 1 }" );
		chip.Destruct();
		Assert.Equal( 2.0, chip.GetVar( "R" ) );
	}

	[Fact]
	public void Include()
	{
		var chip = new E2Chip( new WireWorld() );
		chip.Setup( "@persist R\n#include \"lib\"\nR = twice(4)",
			new Dictionary<string, string> { ["lib"] = "function number twice(N) { return N * 2 }" } );
		Assert.False( chip.HasError, chip.LastError );
		Assert.Equal( 8.0, chip.GetVar( "R" ) );
	}

	[Fact]
	public void IncludeMissingFile()
	{
		var chip = new E2Chip( new WireWorld() );
		chip.Setup( "#include \"nope\"" );
		Assert.True( chip.HasError );
	}

	[Fact]
	public void StackOverflowIsAnError()
	{
		var err = Run( "function f() { f() }\nf()" );
		Assert.NotNull( err );
	}

	[Fact]
	public void RuntimeErrorPosition()
	{
		Assert.Equal( "Runtime error: 'x' at line 3, col 10", Run( "A = 1\nB = 2\nif (1) { error(\"x\") }" ) );
	}

	[Fact]
	public void WireOperatorsAndDirectives()
	{
		// ~ is 0 outside an input trigger; -> on an unconnected input is 0
		Assert.Equal( 0.0, Num( "~In + ->In", "@inputs In" ) );
		Assert.Equal( 0.0, Num( "->Out", "@outputs Out" ) );
		Assert.Equal( 1.0, Num( "R", "#ifdef abs(n)\nR = 1\n#else\nR = 2\n#endif" ) );
		Assert.Equal( 2.0, Num( "R", "#ifdef nope(n)\nR = 1\n#else\nR = 2\n#endif" ) );
		Assert.Equal( 1.0, Num( "R", "@name x\n@model foo\n@autoupdate\n@trigger none\nR = 1" ) );
		Assert.Contains( "Can only use connected (->) operator on inputs or outputs", CompileError( "X = 1\nY = ->X" ) );
		// operators whose libraries are not ported yet resolve like upstream would without them
		Assert.Contains( "No such operator: band (n, n)", CompileError( "X = 1 && 3" ) );
	}

	[Fact]
	public void DeltaAndChanged()
	{
		// $X is the difference since the last execution; first run: X - 0
		Assert.Equal( 7.0, Num( "$X", "@persist X\nX = 7" ) );
	}
}
