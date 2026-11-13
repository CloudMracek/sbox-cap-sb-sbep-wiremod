using System.Collections.Generic;
using System.Linq;
using Wire.E2;
using Xunit;
using static Wire.Tests.E2.E2Harness;

namespace Wire.Tests.E2;

/// <summary>core/core.lua, run as E2 code on a chip. Expectations are worked out by hand from the Lua source.</summary>
public class CoreLibTests
{
	/// <summary>Values a freshly spawned chip sees during its first execution.</summary>
	public static readonly TheoryData<string, string, double> FirstRun = new()
	{
		{ "number first()", "first()", 1 },
		{ "number duped()", "duped()", 0 },
		{ "number inputClk()", "inputClk()", 0 },
		{ "number last()", "last()", 0 },
		{ "number dupefinished()", "dupefinished()", 0 },
		{ "number removing()", "removing()", 0 },
		{ "number isStrict()", "isStrict()", 0 },
		// prfbench is the running average of earlier executions: none yet.
		{ "number ops()", "ops()", 0 },
		{ "number entity:ops()", "Ent:ops()", 0 },
		{ "number cpuUsage()", "cpuUsage()", 0 },
		{ "number entity:cpuUsage()", "Ent:cpuUsage()", 0 },
		{ "number totalCpuUsage()", "totalCpuUsage()", 0 },
		{ "number entity:totalCpuUsage()", "Ent:totalCpuUsage()", 0 },
		{ "number perf()", "perf()", 1 },
		{ "number perf(number n)", "perf(50)", 1 },
		{ "number perf(number n)", "perf(0)", 0 },
		{ "number softQuota()", "softQuota()", 10000 },
		{ "number hardQuota()", "hardQuota()", 100000 },
		{ "number timeQuota()", "timeQuota()", -0.001 },
	};

	[Theory]
	[MemberData( nameof( FirstRun ) )]
	public void FirstExecution( string signature, string expr, double expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, Num( expr, "@persist Ent:entity" ) );
	}

	[Fact]
	public void InputClkName() => Assert.Equal( "", Str( "inputClkName()" ) );

	[Fact]
	public void IsStrictUnderStrict() => Assert.Equal( 1.0, Num( "isStrict()", "@strict" ) );

	[Fact]
	public void QuotaCounters()
	{
		// signatures: "number opcounter()" "number minquota()" "number maxquota()"
		var chip = Ok( "@persist Ops Min Max\nOps = opcounter()\nMin = minquota()\nMax = maxquota()" );
		double ops = (double)chip.GetVar( "Ops" )!, min = (double)chip.GetVar( "Min" )!, max = (double)chip.GetVar( "Max" )!;
		Assert.True( ops > 0 && ops == System.Math.Ceiling( ops ), "opcounter " + ops );
		// minquota = floor(softquota - prf), maxquota = floor(min(tickquota - prf, hardquota - prfcount - prf + softquota))
		Assert.InRange( min, 10000 - 50, 10000 - 1 );
		Assert.Equal( System.Math.Floor( min ), min );
		Assert.InRange( max, 25000 - 50, 25000 - 1 );
	}

	[Fact]
	public void PerfFallsWithUsage()
	{
		// perf(n) is 0 once prf passes n% of the soft quota.
		var chip = Ok( "@persist A B\nA = perf(1)\nwhile (perf(1)) { B++ }" );
		Assert.Equal( 1.0, chip.GetVar( "A" ) );
		Assert.True( (double)chip.GetVar( "B" )! > 0 );
	}

	[Fact]
	public void Exit()
	{
		// "void exit()"
		var chip = Ok( "@persist A\nA = 1\nexit()\nA = 2" );
		Assert.Equal( 1.0, chip.GetVar( "A" ) );
	}

	[Fact]
	public void ResetOnFirstExecutionOnlyExits()
	{
		// "void reset()": during first() it behaves like exit()
		var chip = Ok( "@persist A\nA = 1\nreset()\nA = 2" );
		Assert.Equal( 1.0, chip.GetVar( "A" ) );
	}

	[Fact]
	public void RunOnLast()
	{
		// "void runOnLast(activate)"
		var chip = Ok( "runOnLast(1)" );
		Assert.Equal( true, chip.Context!.Data["runOnLast"] );
		chip = Ok( "runOnLast(0)" );
		Assert.Equal( false, chip.Context!.Data["runOnLast"] );
	}

	[Theory]
	[InlineData( "void error( string reason )", "error(\"boom\")", "boom" )]
	[InlineData( "void assert(condition)", "assert(0)", "assert failed" )]
	[InlineData( "void assert(condition, string reason)", "assert(0, \"nope\")", "nope" )]
	public void HardErrors( string signature, string code, string message )
	{
		Assert.NotNull( signature );
		Assert.Equal( "Runtime error: '" + message + "' at line 1, col 1", Run( code ) );
	}

	[Theory]
	[InlineData( "assert(1)" )]
	[InlineData( "assert(1, \"x\")" )]
	[InlineData( "assertSoft(1)" )]
	[InlineData( "assertSoft(0)" )]
	[InlineData( "assertSoft(0, \"x\")" )]
	public void PassesWithoutStrict( string code ) => Assert.Null( Run( code ) );

	[Theory]
	[InlineData( "void assertSoft(condition)", "assertSoft(0)", "assert failed" )]
	[InlineData( "void assertSoft(condition, string reason)", "assertSoft(0, \"soft\")", "soft" )]
	public void SoftAssertsThrowUnderStrict( string signature, string code, string message )
	{
		Assert.NotNull( signature );
		Assert.Equal( "Runtime error: '" + message + "' at line 2, col 1", StrictError( code ) );
	}

	[Fact]
	public void ErrorIsCatchable()
	{
		var chip = Ok( "@persist S:string\ntry { error(\"boom\") } catch (E:string) { S = E }" );
		Assert.Equal( "boom", chip.GetVar( "S" ) );
	}

	[Fact]
	public void ErrorOnChipSetsLastError()
	{
		var chip = Chip( "error(\"boom\")" );
		Assert.True( chip.HasError );
		Assert.Contains( "boom", chip.LastError );
	}

	[Fact]
	public void Select()
	{
		Assert.Equal( 6.0, Num( "select(2, 5, 6, 7)" ) );
		Assert.Equal( 5.0, Num( "select(-3, 5, 6, 7)" ) );
		Assert.Equal( 7.0, Num( "select(9, 5, 6, 7)" ) );
		Assert.Equal( "b", Str( "select(2.7, \"a\", \"b\")" ) );
	}

	[Fact]
	public void TickQuota()
	{
		var err = Run( "while (1) {}" );
		Assert.NotNull( err );
		Assert.StartsWith( "tick quota exceeded", err );

		var chip = Chip( "while (1) {}" );
		Assert.True( chip.HasError );
		Assert.Contains( "tick quota exceeded", chip.LastError );
	}

	[Fact]
	public void OperatorIs() => Assert.Equal( 2.0, Num( "Z ? 1 : 2", "Z = 0" ) ); // "number operator_is(number this)"

	[Fact]
	public void EverySignatureHasATestRow()
	{
		// Every e2function header the libraries register must appear (as a string literal) in a test, so the
		// parity sync can mark it tested. Collected from the theory data of the library test classes.
		var registered = E2Registry.Standard.Funcs.Values.Select( f => f.Header ).Where( h => h != null ).ToHashSet();
		var mentioned = new HashSet<string?>();
		foreach ( var data in new IEnumerable<object[]>[]
		{
			FirstRun, EgpLibTests.Cases, EgpLibTests.ObjCases, NumberLibTests.Cases, NumberLibTests.StringCases,
			StringLibTests.NumCases, StringLibTests.StrCases, StringLibTests.ArrCases,
			BitwiseLibTests.Cases, BitwiseLibTests.StrCases,
			VectorLibTests.Cases, VectorLibTests.ApproxCases, VectorLibTests.VecCases, VectorLibTests.VecApproxCases,
			VectorLibTests.AngCases, VectorLibTests.StrCases, VectorLibTests.OtherSignatures,
			AngleLibTests.Cases, AngleLibTests.AngCases, AngleLibTests.AngApproxCases, AngleLibTests.VecCases, AngleLibTests.StrCases,
			Vector2LibTests.Cases, Vector2LibTests.V2Cases, Vector2LibTests.V4Cases, Vector2LibTests.StrCases, Vector2LibTests.OtherSignatures,
			ArrayLibTests.Cases, ArrayLibTests.StrCases,
			TableLibTests.Cases, TableLibTests.StrCases,
			ColorLibTests.Cases, UnitConvLibTests.Cases, ComplexLibTests.StrCases, ComplexLibTests.Cases,
			QuaternionLibTests.StrCases, QuaternionLibTests.Cases,
			MatrixLibTests.TableCases, MatrixLibTests.ApproxCases, MatrixLibTests.Cases, MatrixLibTests.StrCases,
			GlobalVarsLibTests.Cases, GlobalVarsLibTests.StrCases,
			SteamIdConvLibTests.StrCases, FunctionsLibTests.StrCases, DebugLibTests.Cases,
			SerializationLibTests.StrCases, SerializationLibTests.Cases,
			TimerLibTests.Cases, TimerLibTests.Errors,
			SignalLibTests.Cases, SignalLibTests.StrCases,
			DataSignalLibTests.Cases, DataSignalLibTests.StrCases,
			GameTickLibTests.Cases, EntityLibTests.Cases, SelfAwareLibTests.Cases, PlayerLibTests.Cases,
			WeaponLibTests.Cases, NpcLibTests.Cases, ServerInfoLibTests.Cases, FindLibTests.Cases, RangerLibTests.Cases, BoneLibTests.Cases, PropLibTests.Cases, PropExtraLibTests.Cases, ConstraintCoreLibTests.Cases, WiringLibTests.Cases, EffectsLibTests.Cases, ConstraintLibTests.Cases,  DamageLibTests.Cases,  ChatLibTests.Cases,  ConsoleLibTests.Cases,  WirelinkLibTests.Cases,  CompatLibTests.Cases,  SoundLibTests.Cases,  RemoteLibTests.Cases,  HttpLibTests.Cases,  FilesLibTests.Cases,  HologramLibTests.Cases, StargateLibTests.Cases,
		} )
			foreach ( var row in data ) mentioned.Add( (string)row[0] );

		// Covered by [Fact]s / [InlineData] in these files rather than by the theory data above.
		mentioned.UnionWith( new[]
		{
			"string inputClkName()", "number opcounter()", "number minquota()", "number maxquota()",
			"void exit()", "void reset()", "void runOnLast(activate)",
			"void error( string reason )", "void assert(condition)", "void assert(condition, string reason)",
			"void assertSoft(condition)", "void assertSoft(condition, string reason)",
			"vector2 frexp(number n)", "number random()", "number random(number n)", "number random(number low, number high)",
			"number randint(number n)", "number randint(number a, number b)",
			"table string:gmatch(string pattern)", "table string:gmatch(string pattern, position)",
			"string array:id()",
			"string table:id()", "void printTable( table tbl )",
			"complex log(complex base, complex z)", "complex log(number base, complex z)", "complex log2(complex z)", "complex log10(complex z)",
			"number operator==(complex lhs, number rhs)", "number operator==(number lhs, complex rhs)",
			"matrix matrix(quaternion q)",
			"matrix2 matrix2(matrix rv1)", "number trace(matrix2 rv1)",
		} );

		var missing = registered.Where( h => !mentioned.Contains( h ) ).OrderBy( h => h ).ToList();
		Assert.True( missing.Count == 0, "untested: " + string.Join( "; ", missing ) );
	}
}
