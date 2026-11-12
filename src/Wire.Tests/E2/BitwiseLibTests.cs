using Xunit;
using static Wire.Tests.E2.E2Harness;

namespace Wire.Tests.E2;

/// <summary>
/// core/bitwise.lua, run as E2 code. LuaJIT's bit library: arguments go through bit.tobit (round to nearest,
/// wrap modulo 2^32), results are signed 32-bit, shift counts are taken modulo 32.
/// </summary>
public class BitwiseLibTests
{
	public static readonly TheoryData<string, string, double> Cases = new()
	{
		{ "number bAnd(a, b)", "bAnd(12, 10)", 8 },
		{ "number bAnd(a, b)", "bAnd(-1, 4294967295)", -1 },
		{ "number bOr(a, b)", "bOr(12, 10)", 14 },
		// 2^31 wraps to -2^31
		{ "number bOr(a, b)", "bOr(2 ^ 31, 0)", -2147483648 },
		{ "number bXor(a, b)", "bXor(12, 10)", 6 },
		{ "number bShar(a, b)", "bShar(-16, 2)", -4 },
		{ "number bShr(a, b)", "bShr(-16, 28)", 15 },
		{ "number bShr(a, b)", "bShr(16, 34)", 4 },
		{ "number bShl(a, b)", "bShl(1, 31)", -2147483648 },
		{ "number bShl(a, b)", "bShl(3, 33)", 6 },
		{ "number bRol(a, b)", "bRol(-2147483647, 1)", 3 },
		{ "number bRor(a, b)", "bRor(3, 1)", -2147483647 },
		{ "number bRor(a, b)", "bRor(5, 0)", 5 },
		{ "number bSwap(n)", "bSwap(0x12345678)", 0x78563412 },
		{ "number bSwap(n)", "bSwap(255)", -16777216 },
		{ "number bToBit(n)", "bToBit(2 ^ 32 + 5)", 5 },
		// tobit rounds half to even
		{ "number bToBit(n)", "bToBit(2.5)", 2 },
		{ "number bToBit(n)", "bToBit(3.5)", 4 },
		{ "number bToBit(n)", "bToBit(-1.5)", -2 },
		{ "number bNot(n)", "bNot(0)", -1 },
		{ "number bNot(n)", "bNot(5)", -6 },
		{ "number bNot(n, bits)", "bNot(5, 4)", 10 },
		{ "number bNot(n, bits)", "bNot(5, 32)", -6 },
		{ "number bNot(n, bits)", "bNot(5, 0)", -6 },
		// plain arithmetic: not truncated to an integer
		{ "number bNot(n, bits)", "bNot(1.5, 3)", 5.5 },
		{ "number operator_band(a, b)", "0b011 && 0b110", 2 },
		{ "number operator_bor(a, b)", "0b011 || 0b100", 7 },
		{ "number operator_bxor(a, b)", "0b011 ^^ 0b110", 5 },
		{ "number operator_bshr(a, b)", "-1 >> 28", 15 },
		{ "number operator_bshl(a, b)", "3 << 2", 12 },
	};

	[Theory]
	[MemberData( nameof( Cases ) )]
	public void Evaluates( string signature, string expr, double expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, Num( expr ) );
	}

	public static readonly TheoryData<string, string, string> StrCases = new()
	{
		{ "string bToHex(n)", "bToHex(255)", "000000ff" },
		{ "string bToHex(n)", "bToHex(-1)", "ffffffff" },
		{ "string bToHex(n, chars)", "bToHex(255, 4)", "00ff" },
		{ "string bToHex(n, chars)", "bToHex(48879, -4)", "BEEF" },
		{ "string bToHex(n, chars)", "bToHex(-1, 12)", "ffffffff" },
		{ "string bToHex(n, chars)", "bToHex(4660, 2)", "34" },
		{ "string bToHex(n, chars)", "bToHex(1, 0)", "" },
	};

	[Theory]
	[MemberData( nameof( StrCases ) )]
	public void Formats( string signature, string expr, string expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, Str( expr ) );
	}
}
