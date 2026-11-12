using Wire.E2;
using Xunit;
using static Wire.Tests.E2.E2Harness;

namespace Wire.Tests.E2;

/// <summary>core/matrix.lua; expectations derived by hand. Matrices are row-major.</summary>
public class MatrixLibTests
{
	const string Prelude = "@persist A2:matrix2 A3:matrix A4:matrix4\n"
		+ "A2 = matrix2(1, 2, 3, 4)\nA3 = matrix(1, 2, 3, 4, 5, 6, 7, 8, 9)\n"
		+ "A4 = matrix4(1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16)";

	static double[] Seq( int n ) { var r = new double[n]; for ( int i = 0; i < n; i++ ) r[i] = i + 1; return r; }
	static readonly double[] I2 = { 1, 0, 0, 1 }, I3 = { 1, 0, 0, 0, 1, 0, 0, 0, 1 }, I4 = { 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1 };

	/// <summary>(signature, result type, expression, expected table)</summary>
	public static readonly TheoryData<string, string, string, double[]> TableCases = new()
	{
		// 2x2
		{ "matrix2 matrix2()", "matrix2", "matrix2()", new double[4] },
		{ "matrix2 matrix2(vector2 rv1, vector2 rv2)", "matrix2", "matrix2(vec2(1, 2), vec2(3, 4))", new double[] { 1, 3, 2, 4 } },
		{ "matrix2 rowMatrix2(vector2 rv1, vector2 rv2)", "matrix2", "rowMatrix2(vec2(1, 2), vec2(3, 4))", Seq( 4 ) },
		{ "matrix2 matrix2(rv1, rv2, rv3, rv4)", "matrix2", "matrix2(1, 2, 3, 4)", Seq( 4 ) },
		{ "matrix2 identity2()", "matrix2", "identity2()", I2 },
		{ "matrix2 operator_neg(matrix2 rv1)", "matrix2", "-A2", new double[] { -1, -2, -3, -4 } },
		{ "matrix2 operator+(matrix2 rv1, matrix2 rv2)", "matrix2", "A2 + A2", new double[] { 2, 4, 6, 8 } },
		{ "matrix2 operator-(matrix2 rv1, matrix2 rv2)", "matrix2", "A2 - identity2()", new double[] { 0, 2, 3, 3 } },
		{ "matrix2 operator*(rv1, matrix2 rv2)", "matrix2", "2 * A2", new double[] { 2, 4, 6, 8 } },
		{ "matrix2 operator*(matrix2 rv1, rv2)", "matrix2", "A2 * 2", new double[] { 2, 4, 6, 8 } },
		{ "vector2 operator*(matrix2 rv1, vector2 rv2)", "vector2", "A2 * vec2(1, 1)", new double[] { 3, 7 } },
		{ "matrix2 operator*(matrix2 rv1, matrix2 rv2)", "matrix2", "A2 * A2", new double[] { 7, 10, 15, 22 } },
		{ "matrix2 operator/(matrix2 rv1, rv2)", "matrix2", "A2 / 2", new double[] { 0.5, 1, 1.5, 2 } },
		{ "matrix2 operator^(matrix2 rv1, rv2)", "matrix2", "A2 ^ -1", new double[] { -2, 1, 1.5, -0.5 } },
		{ "matrix2 operator^(matrix2 rv1, rv2)", "matrix2", "matrix2(1, 2, 2, 4) ^ -1", new double[4] },
		{ "matrix2 operator^(matrix2 rv1, rv2)", "matrix2", "A2 ^ 0", I2 },
		{ "matrix2 operator^(matrix2 rv1, rv2)", "matrix2", "A2 ^ 1", Seq( 4 ) },
		{ "matrix2 operator^(matrix2 rv1, rv2)", "matrix2", "A2 ^ 2", new double[] { 7, 10, 15, 22 } },
		{ "matrix2 operator^(matrix2 rv1, rv2)", "matrix2", "A2 ^ 3", new double[4] },
		{ "vector2 matrix2:row(rv2)", "vector2", "A2:row(2)", new double[] { 3, 4 } },
		{ "vector2 matrix2:row(rv2)", "vector2", "A2:row(-5)", new double[] { 1, 2 } },
		{ "vector2 matrix2:row(rv2)", "vector2", "A2:row(1.7)", new double[] { 1, 2 } },
		{ "vector2 matrix2:column(rv2)", "vector2", "A2:column(9)", new double[] { 2, 4 } },
		{ "matrix2 matrix2:setRow(rv2, rv3, rv4)", "matrix2", "A2:setRow(1, 9, 8)", new double[] { 9, 8, 3, 4 } },
		{ "matrix2 matrix2:setRow(rv2, vector2 rv3)", "matrix2", "A2:setRow(2, vec2(9, 8))", new double[] { 1, 2, 9, 8 } },
		{ "matrix2 matrix2:setColumn(rv2, rv3, rv4)", "matrix2", "A2:setColumn(2, 9, 8)", new double[] { 1, 9, 3, 8 } },
		{ "matrix2 matrix2:setColumn(rv2, vector2 rv3)", "matrix2", "A2:setColumn(1, vec2(9, 8))", new double[] { 9, 2, 8, 4 } },
		{ "matrix2 matrix2:swapRows()", "matrix2", "A2:swapRows()", new double[] { 3, 4, 1, 2 } },
		{ "matrix2 matrix2:swapColumns()", "matrix2", "A2:swapColumns()", new double[] { 2, 1, 4, 3 } },
		// k = i + (j - 1) * 2
		{ "matrix2 matrix2:setElement(rv2, rv3, rv4)", "matrix2", "A2:setElement(2, 1, 9)", new double[] { 1, 9, 3, 4 } },
		{ "matrix2 matrix2:swapElements(rv2, rv3, rv4, rv5)", "matrix2", "A2:swapElements(1, 1, 2, 2)", new double[] { 4, 2, 3, 1 } },
		{ "matrix2 matrix2:swapElements(rv2, rv3, rv4, rv5)", "matrix2", "A2:swapElements(3, 1, 1, 1)", new double[] { 3, 2, 1, 4 } },
		// clamped to 3: key 7 is outside the table, so slot 1 receives nil (read as 0 here)
		{ "matrix2 matrix2:swapElements(rv2, rv3, rv4, rv5)", "matrix2", "A2:swapElements(3, 3, 1, 1)", new double[] { 0, 2, 3, 4 } },
		{ "vector2 diagonal(matrix2 rv1)", "vector2", "diagonal(A2)", new double[] { 1, 4 } },
		{ "matrix2 transpose(matrix2 rv1)", "matrix2", "transpose(A2)", new double[] { 1, 3, 2, 4 } },
		{ "matrix2 adj(matrix2 rv1)", "matrix2", "adj(A2)", new double[] { 4, -2, -3, 1 } },

		// 3x3
		{ "matrix matrix()", "matrix", "matrix()", new double[9] },
		{ "matrix matrix(vector rv1, vector rv2, vector rv3)", "matrix", "matrix(vec(1, 2, 3), vec(4, 5, 6), vec(7, 8, 9))", new double[] { 1, 4, 7, 2, 5, 8, 3, 6, 9 } },
		{ "matrix rowMatrix(vector rv1, vector rv2, vector rv3)", "matrix", "rowMatrix(vec(1, 2, 3), vec(4, 5, 6), vec(7, 8, 9))", Seq( 9 ) },
		{ "matrix matrix(rv1, rv2, rv3, rv4, rv5, rv6, rv7, rv8, rv9)", "matrix", "matrix(1, 2, 3, 4, 5, 6, 7, 8, 9)", Seq( 9 ) },
		{ "matrix matrix(matrix2 rv1)", "matrix", "matrix(A2)", new double[] { 1, 2, 0, 3, 4, 0, 0, 0, 0 } },
		{ "matrix identity()", "matrix", "identity()", I3 },
		{ "matrix operator_neg(matrix rv1)", "matrix", "-identity()", new double[] { -1, 0, 0, 0, -1, 0, 0, 0, -1 } },
		{ "matrix operator+(matrix rv1, matrix rv2)", "matrix", "A3 + identity()", new double[] { 2, 2, 3, 4, 6, 6, 7, 8, 10 } },
		{ "matrix operator-(matrix rv1, matrix rv2)", "matrix", "A3 - identity()", new double[] { 0, 2, 3, 4, 4, 6, 7, 8, 8 } },
		{ "matrix operator*(rv1, matrix rv2)", "matrix", "3 * identity()", new double[] { 3, 0, 0, 0, 3, 0, 0, 0, 3 } },
		{ "matrix operator*(matrix rv1, rv2)", "matrix", "identity() * 3", new double[] { 3, 0, 0, 0, 3, 0, 0, 0, 3 } },
		{ "matrix operator*(matrix rv1, matrix rv2)", "matrix", "A3 * A3", new double[] { 30, 36, 42, 66, 81, 96, 102, 126, 150 } },
		{ "matrix operator/(matrix rv1, rv2)", "matrix", "identity() / 4", new double[] { 0.25, 0, 0, 0, 0.25, 0, 0, 0, 0.25 } },
		{ "matrix operator^(matrix rv1, rv2)", "matrix", "matrix(2, 0, 0, 0, 4, 0, 0, 0, 8) ^ -1", new double[] { 0.5, 0, 0, 0, 0.25, 0, 0, 0, 0.125 } },
		{ "matrix operator^(matrix rv1, rv2)", "matrix", "A3 ^ -1", new double[9] },
		{ "matrix operator^(matrix rv1, rv2)", "matrix", "A3 ^ 0", I3 },
		{ "matrix operator^(matrix rv1, rv2)", "matrix", "A3 ^ 1", Seq( 9 ) },
		{ "matrix operator^(matrix rv1, rv2)", "matrix", "A3 ^ 2", new double[] { 30, 36, 42, 66, 81, 96, 102, 126, 150 } },
		{ "matrix operator^(matrix rv1, rv2)", "matrix", "A3 ^ 2.5", new double[9] },
		{ "matrix matrix:setRow(rv2, rv3, rv4, rv5)", "matrix", "A3:setRow(2, 0, 0, 0)", new double[] { 1, 2, 3, 0, 0, 0, 7, 8, 9 } },
		{ "matrix matrix:setRow(rv2, vector rv3)", "matrix", "A3:setRow(7, vec())", new double[] { 1, 2, 3, 4, 5, 6, 0, 0, 0 } },
		{ "matrix matrix:setColumn(rv2, rv3, rv4, rv5)", "matrix", "A3:setColumn(1, 0, 0, 0)", new double[] { 0, 2, 3, 0, 5, 6, 0, 8, 9 } },
		{ "matrix matrix:setColumn(rv2, vector rv3)", "matrix", "A3:setColumn(2, vec())", new double[] { 1, 0, 3, 4, 0, 6, 7, 0, 9 } },
		// the 4x4 body (matrix.lua:1174) replaced the 3x3 one
		{ "matrix matrix:swapRows(rv2, rv3)", "matrix", "A3:swapRows(1, 2)", new double[] { 5, 6, 7, 8, 1, 2, 3, 4, 9 } },
		{ "matrix matrix:swapRows(rv2, rv3)", "matrix", "A3:swapRows(2, 2)", Seq( 9 ) },
		{ "matrix matrix:swapRows(rv2, rv3)", "matrix", "A3:swapRows(3, 1)", new double[] { 9, 0, 0, 0, 5, 6, 7, 8, 1 } },
		{ "matrix matrix:swapColumns(rv2, rv3)", "matrix", "A3:swapColumns(1, 3)", new double[] { 3, 2, 1, 6, 5, 4, 9, 8, 7 } },
		{ "matrix matrix:swapColumns(rv2, rv3)", "matrix", "A3:swapColumns(2, 1)", new double[] { 2, 1, 3, 5, 4, 6, 8, 7, 9 } },
		{ "matrix matrix:swapColumns(rv2, rv3)", "matrix", "A3:swapColumns(3, 2)", new double[] { 1, 3, 2, 4, 6, 5, 7, 9, 8 } },
		{ "matrix matrix:setElement(rv2, rv3, rv4)", "matrix", "A3:setElement(1, 2, 0)", new double[] { 1, 2, 3, 0, 5, 6, 7, 8, 9 } },
		{ "matrix matrix:swapElements(rv2, rv3, rv4, rv5)", "matrix", "A3:swapElements(1, 1, 3, 3)", new double[] { 9, 2, 3, 4, 5, 6, 7, 8, 1 } },
		// {rv2[1], this[4], this[7], this[2], rv2[2], ...}: the off-diagonal part comes out transposed
		{ "matrix matrix:setDiagonal(vector rv2)", "matrix", "A3:setDiagonal(vec())", new double[] { 0, 4, 7, 2, 0, 8, 3, 6, 0 } },
		{ "matrix matrix:setDiagonal(rv2, rv3, rv4)", "matrix", "A3:setDiagonal(0, 0, 0)", new double[] { 0, 4, 7, 2, 0, 8, 3, 6, 0 } },
		{ "matrix transpose(matrix rv1)", "matrix", "transpose(A3)", new double[] { 1, 4, 7, 2, 5, 8, 3, 6, 9 } },
		{ "matrix adj(matrix rv1)", "matrix", "adj(A3)", new double[] { -3, 6, -3, 6, -12, 6, -3, 6, -3 } },
		{ "matrix matrix(entity rv1)", "matrix", "matrix(E)", new double[9] },
		{ "matrix mRotation(vector rv1, rv2)", "matrix", "mRotation(vec(), 45)", new double[9] },

		// 4x4
		{ "matrix4 matrix4()", "matrix4", "matrix4()", new double[16] },
		{ "matrix4 matrix4(vector4 rv1, vector4 rv2, vector4 rv3, vector4 rv4)", "matrix4", "matrix4(vec4(1, 2, 3, 4), vec4(5, 6, 7, 8), vec4(9, 10, 11, 12), vec4(13, 14, 15, 16))", new double[] { 1, 5, 9, 13, 2, 6, 10, 14, 3, 7, 11, 15, 4, 8, 12, 16 } },
		{ "matrix4 rowMatrix4(vector4 rv1, vector4 rv2, vector4 rv3, vector4 rv4)", "matrix4", "rowMatrix4(vec4(1, 2, 3, 4), vec4(5, 6, 7, 8), vec4(9, 10, 11, 12), vec4(13, 14, 15, 16))", Seq( 16 ) },
		{ "matrix4 matrix4(rv1, rv2, rv3, rv4, rv5, rv6, rv7, rv8, rv9, rv10, rv11, rv12, rv13, rv14, rv15, rv16)", "matrix4", "matrix4(1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16)", Seq( 16 ) },
		{ "matrix4 matrix4(matrix2 rv1)", "matrix4", "matrix4(A2)", new double[] { 1, 2, 0, 0, 3, 4, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 } },
		{ "matrix4 matrix4(matrix2 rv1, matrix2 rv2, matrix2 rv3, matrix2 rv4)", "matrix4", "matrix4(A2, identity2(), -A2, matrix2())", new double[] { 1, 2, 1, 0, 3, 4, 0, 1, -1, -2, 0, 0, -3, -4, 0, 0 } },
		{ "matrix4 matrix4(matrix rv1)", "matrix4", "matrix4(A3)", new double[] { 1, 2, 3, 0, 4, 5, 6, 0, 7, 8, 9, 0, 0, 0, 0, 0 } },
		{ "matrix4 identity4()", "matrix4", "identity4()", I4 },
		{ "matrix4 operator_neg(matrix4 rv1)", "matrix4", "-identity4()", new double[] { -1, 0, 0, 0, 0, -1, 0, 0, 0, 0, -1, 0, 0, 0, 0, -1 } },
		{ "matrix4 operator+(matrix4 rv1, matrix4 rv2)", "matrix4", "identity4() + identity4()", new double[] { 2, 0, 0, 0, 0, 2, 0, 0, 0, 0, 2, 0, 0, 0, 0, 2 } },
		{ "matrix4 operator-(matrix4 rv1, matrix4 rv2)", "matrix4", "A4 - A4", new double[16] },
		{ "matrix4 operator*(rv1, matrix4 rv2)", "matrix4", "2 * identity4()", new double[] { 2, 0, 0, 0, 0, 2, 0, 0, 0, 0, 2, 0, 0, 0, 0, 2 } },
		{ "matrix4 operator*(matrix4 rv1, rv2)", "matrix4", "identity4() * 2", new double[] { 2, 0, 0, 0, 0, 2, 0, 0, 0, 0, 2, 0, 0, 0, 0, 2 } },
		{ "vector4 operator*(matrix4 rv1, vector4 rv2)", "vector4", "A4 * vec4(1, 0, 0, 1)", new double[] { 5, 13, 21, 29 } },
		{ "matrix4 operator*(matrix4 lhs, matrix4 rhs)", "matrix4", "A4 * identity4()", Seq( 16 ) },
		{ "matrix4 operator*(matrix4 lhs, matrix4 rhs)", "vector4", "(A4 * A4):row(1)", new double[] { 90, 100, 110, 120 } },
		{ "matrix4 operator/(matrix4 rv1, rv2)", "matrix4", "identity4() / 2", new double[] { 0.5, 0, 0, 0, 0, 0.5, 0, 0, 0, 0, 0.5, 0, 0, 0, 0, 0.5 } },
		{ "matrix4 operator^(matrix4 lhs, rhs)", "matrix4", "A4 ^ 0", I4 },
		{ "matrix4 operator^(matrix4 lhs, rhs)", "matrix4", "A4 ^ 1", Seq( 16 ) },
		{ "matrix4 operator^(matrix4 lhs, rhs)", "matrix4", "(identity4() * 2) ^ 2", new double[] { 4, 0, 0, 0, 0, 4, 0, 0, 0, 0, 4, 0, 0, 0, 0, 4 } },
		// the inverse4 branch is commented out upstream
		{ "matrix4 operator^(matrix4 lhs, rhs)", "matrix4", "identity4() ^ -1", new double[16] },
		{ "vector4 matrix4:row(rv2)", "vector4", "A4:row(2)", new double[] { 5, 6, 7, 8 } },
		{ "vector4 matrix4:row(rv2)", "vector4", "A4:row(9)", new double[] { 13, 14, 15, 16 } },
		{ "vector4 matrix4:column(rv2)", "vector4", "A4:column(2)", new double[] { 2, 6, 10, 14 } },
		{ "matrix4 matrix4:setRow(rv2, rv3, rv4, rv5, rv6)", "matrix4", "identity4():setRow(1, 1, 2, 3, 4)", new double[] { 1, 2, 3, 4, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1 } },
		{ "matrix4 matrix4:setRow(rv2, vector4 rv3)", "matrix4", "identity4():setRow(4, vec4(1, 2, 3, 4))", new double[] { 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 1, 2, 3, 4 } },
		{ "matrix4 matrix4:setColumn(rv2, rv3, rv4, rv5, rv6)", "matrix4", "identity4():setColumn(4, 1, 2, 3, 4)", new double[] { 1, 0, 0, 1, 0, 1, 0, 2, 0, 0, 1, 3, 0, 0, 0, 4 } },
		{ "matrix4 matrix4:setColumn(rv2, vector4 rv3)", "matrix4", "identity4():setColumn(0, vec4(1, 2, 3, 4))", new double[] { 1, 0, 0, 0, 2, 1, 0, 0, 3, 0, 1, 0, 4, 0, 0, 1 } },
		{ "matrix4 matrix4:swapColumns(rv2, rv3)", "matrix4", "A4:swapColumns(1, 4)", new double[] { 4, 2, 3, 1, 8, 6, 7, 5, 12, 10, 11, 9, 16, 14, 15, 13 } },
		{ "matrix4 matrix4:swapColumns(rv2, rv3)", "matrix4", "A4:swapColumns(3, 2)", new double[] { 1, 3, 2, 4, 5, 7, 6, 8, 9, 11, 10, 12, 13, 15, 14, 16 } },
		{ "matrix4 matrix4:setElement(rv2, rv3, rv4)", "matrix4", "A4:setElement(4, 4, 0)", new double[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 0 } },
		{ "matrix4 matrix4:swapElements(rv2, rv3, rv4, rv5)", "matrix4", "A4:swapElements(1, 1, 4, 4)", new double[] { 16, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 1 } },
		{ "matrix4 matrix4:setDiagonal(vector4 rv2)", "matrix4", "A4:setDiagonal(vec4())", new double[] { 0, 2, 3, 4, 5, 0, 7, 8, 9, 10, 0, 12, 13, 14, 15, 0 } },
		{ "matrix4 matrix4:setDiagonal(rv2, rv3, rv4, rv5)", "matrix4", "A4:setDiagonal(0, 0, 0, 0)", new double[] { 0, 2, 3, 4, 5, 0, 7, 8, 9, 10, 0, 12, 13, 14, 15, 0 } },
		{ "vector4 diagonal(matrix4 rv1)", "vector4", "diagonal(A4)", new double[] { 1, 6, 11, 16 } },
		{ "matrix4 transpose(matrix4 rv1)", "matrix4", "transpose(A4)", new double[] { 1, 5, 9, 13, 2, 6, 10, 14, 3, 7, 11, 15, 4, 8, 12, 16 } },
		{ "matrix4 inverseA(matrix4 rv1)", "matrix4", "inverseA(A4)", new double[] { 1, 5, 9, -152, 2, 6, 10, -176, 3, 7, 11, -200, 0, 0, 0, 1 } },
		{ "matrix4 matrix4(entity rv1)", "matrix4", "matrix4(E)", new double[16] },
		{ "matrix4 matrix4(angle ang)", "matrix4", "matrix4(ang())", I4 },
		{ "matrix4 matrix4(angle ang, vector pos)", "matrix4", "matrix4(ang(), vec(1, 2, 3))", new double[] { 1, 0, 0, 1, 0, 1, 0, 2, 0, 0, 1, 3, 0, 0, 0, 1 } },
		{ "matrix matrix4:rotationMatrix()", "matrix", "A4:rotationMatrix()", new double[] { 1, 2, 3, 5, 6, 7, 9, 10, 11 } },
	};

	[Theory]
	[MemberData( nameof( TableCases ) )]
	public void Tables( string signature, string type, string expr, double[] expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, (double[])Persist( type, expr, "@inputs E:entity\n" + Prelude )! );
	}

	/// <summary>Float frames (angle vectors, cos of the truncated pi), to 1e-6.</summary>
	public static readonly TheoryData<string, string, string, double[]> ApproxCases = new()
	{
		{ "matrix matrix(angle ang)", "matrix", "matrix(ang(0, 90, 0))", new double[] { 0, -1, 0, 1, 0, 0, 0, 0, 1 } },
		{ "matrix matrix(angle ang)", "matrix", "matrix(ang(90, 0, 0))", new double[] { 0, 0, 1, 0, 1, 0, -1, 0, 0 } },
		{ "matrix mRotation(vector rv1, rv2)", "matrix", "mRotation(vec(0, 0, 2), 90)", new double[] { 0, -1, 0, 1, 0, 0, 0, 0, 1 } },
		{ "matrix mRotation(vector rv1, rv2)", "matrix", "mRotation(vec(1, 0, 0), 90)", new double[] { 1, 0, 0, 0, 0, -1, 0, 1, 0 } },
		{ "matrix4 matrix4(angle ang)", "matrix4", "matrix4(ang(0, 90, 0))", new double[] { 0, -1, 0, 0, 1, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1 } },
		{ "matrix4 matrix4(angle ang, vector pos)", "matrix4", "matrix4(ang(0, 90, 0), vec(5, 6, 7))", new double[] { 0, -1, 0, 5, 1, 0, 0, 6, 0, 0, 1, 7, 0, 0, 0, 1 } },
	};

	[Theory]
	[MemberData( nameof( ApproxCases ) )]
	public void ApproxTables( string signature, string type, string expr, double[] expected )
	{
		Assert.NotNull( signature );
		var got = (double[])Persist( type, expr, Prelude )!;
		Assert.Equal( expected.Length, got.Length );
		for ( int i = 0; i < got.Length; i++ ) Assert.Equal( expected[i], got[i], 1e-6 );
	}

	public static readonly TheoryData<string, string, double> Cases = new()
	{
		{ "number operator_is(matrix2 this)", "matrix2(0, 0, 0, 5) ? 1 : 2", 2 },
		{ "number operator_is(matrix2 this)", "matrix2(0, 1, 0, 0) ? 1 : 2", 1 },
		{ "number operator==(matrix2 rv1, matrix2 rv2)", "A2 == matrix2(1, 2, 3, 4)", 1 },
		{ "number operator==(matrix2 rv1, matrix2 rv2)", "A2 == identity2()", 0 },
		{ "number matrix2:element(rv2, rv3)", "A2:element(1, 2)", 3 },
		{ "number matrix2:element(rv2, rv3)", "A2:element(2, 1)", 2 },
		{ "number det(matrix2 rv1)", "det(A2)", -2 },
		{ "number operator_is(matrix this)", "matrix() ? 1 : 2", 2 },
		{ "number operator_is(matrix this)", "matrix(0, 0, 0, 0, 0, 0, 0, 0, -1) ? 1 : 2", 1 },
		{ "number operator==(matrix rv1, matrix rv2)", "A3 == matrix(1, 2, 3, 4, 5, 6, 7, 8, 9)", 1 },
		{ "number operator==(matrix rv1, matrix rv2)", "A3 != identity()", 1 },
		{ "number matrix:element(rv2, rv3)", "A3:element(1, 2)", 4 },
		{ "number matrix:element(rv2, rv3)", "A3:element(3, 1)", 3 },
		{ "number trace(matrix rv1)", "trace(A3)", 15 },
		{ "number det(matrix rv1)", "det(A3)", 0 },
		{ "number det(matrix rv1)", "det(matrix(2, 0, 0, 0, 4, 0, 0, 0, 8))", 64 },
		{ "number operator_is(matrix4 this)", "matrix4() ? 1 : 2", 2 },
		{ "number operator_is(matrix4 this)", "identity4() ? 1 : 2", 1 },
		{ "number operator==(matrix4 rv1, matrix4 rv2)", "A4 == transpose(transpose(A4))", 1 },
		{ "number operator==(matrix4 rv1, matrix4 rv2)", "A4 == identity4()", 0 },
		{ "number matrix4:element(rv2, rv3)", "A4:element(2, 3)", 10 },
		{ "number trace(matrix4 rv1)", "trace(A4)", 34 },
		{ "angle matrix:toAngle()", "matrix(ang(10, 20, 30)):toAngle():pitch()", 10 },
		{ "angle matrix:toAngle()", "matrix(ang(10, 20, 30)):toAngle():yaw()", 20 },
		{ "angle matrix:toAngle()", "matrix(ang(10, 20, 30)):toAngle():roll()", 30 },
		{ "angle matrix4:toAngle()", "matrix4(ang(-10, 120, 30)):toAngle():pitch()", -10 },
		{ "angle matrix4:toAngle()", "matrix4(ang(-10, 120, 30)):toAngle():yaw()", 120 },
		{ "angle matrix4:toAngle()", "matrix4(ang(-10, 120, 30)):toAngle():roll()", 30 },
	};

	[Theory]
	[MemberData( nameof( Cases ) )]
	public void Numbers( string signature, string expr, double expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, Num( expr, Prelude ), 1e-4 );
	}

	public static readonly TheoryData<string, string, string> StrCases = new()
	{
		{ "vector operator*(matrix rv1, vector rv2)", "toString(A3 * vec(1, 0, 0))", "vec(1,4,7)" },
		{ "vector operator*(matrix rv1, vector rv2)", "toString(A3 * vec(1, 1, 1))", "vec(6,15,24)" },
		{ "vector matrix:row(rv2)", "toString(A3:row(2))", "vec(4,5,6)" },
		{ "vector matrix:row(rv2)", "toString(A3:row(-1))", "vec(1,2,3)" },
		// k = NaN: Vector(nil, nil, nil)
		{ "vector matrix:row(rv2)", "toString(A3:row(0 / 0))", "vec(0,0,0)" },
		{ "vector matrix:column(rv2)", "toString(A3:column(3))", "vec(3,6,9)" },
		{ "vector diagonal(matrix rv1)", "toString(diagonal(A3))", "vec(1,5,9)" },
		{ "vector matrix:x()", "toString(A3:x())", "vec(1,4,7)" },
		{ "vector matrix:y()", "toString(A3:y())", "vec(2,5,8)" },
		{ "vector matrix:z()", "toString(A3:z())", "vec(3,6,9)" },
		{ "vector matrix4:x()", "toString(A4:x())", "vec(1,5,9)" },
		{ "vector matrix4:y()", "toString(A4:y())", "vec(2,6,10)" },
		{ "vector matrix4:z()", "toString(A4:z())", "vec(3,7,11)" },
		{ "vector matrix4:pos()", "toString(A4:pos())", "vec(4,8,12)" },
	};

	[Theory]
	[MemberData( nameof( StrCases ) )]
	public void Strings( string signature, string expr, string expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, Str( expr, Prelude ) );
	}

	/// <summary>Both index nil globals (rv2 / rv) that are not parameters.</summary>
	[Theory]
	[InlineData( "matrix2 matrix2(matrix rv1)", "matrix2(identity())", "matrix.lua:75: attempt to index global 'rv2' (a nil value)" )]
	[InlineData( "number trace(matrix2 rv1)", "trace(identity2())", "matrix.lua:322: attempt to index global 'rv' (a nil value)" )]
	[InlineData( "matrix matrix:setRow(rv2, rv3, rv4, rv5)", "identity():setRow(0 / 0, 1, 2, 3)", "matrix.lua:589: table index is NaN" )]
	[InlineData( "matrix4 matrix4:setElement(rv2, rv3, rv4)", "identity4():setElement(1, 0 / 0, 3)", "matrix.lua:1289: table index is NaN" )]
	[InlineData( "matrix2 matrix2:setColumn(rv2, rv3, rv4)", "identity2():setColumn(0 / 0, 1, 2)", "matrix.lua:227: table index is NaN" )]
	public void LuaErrors( string signature, string expr, string error )
	{
		Assert.NotNull( signature );
		Assert.Contains( error, Run( "X = " + expr ) );
	}

	[Fact]
	public void EntityFrames()
	{
		var prop = new FakeEntity( 10, "prop_physics" ) { Pos = new Vec3( 1, 2, 3 ) };
		var chip = new E2Chip( new WireWorld { Game = new FakeWorld() } );
		chip.Setup( "@inputs E:entity\n@persist M:matrix M4:matrix4\nM = matrix(E)\nM4 = matrix4(E)" );
		Assert.False( chip.HasError, chip.LastError );
		WireLib.TriggerInput( chip, "E", new WireEntityRef( prop ) );
		Assert.Equal( I3, (double[])chip.GetVar( "M" )! );
		Assert.Equal( new double[] { 1, 0, 0, 1, 0, 1, 0, 2, 0, 0, 1, 3, 0, 0, 0, 1 }, (double[])chip.GetVar( "M4" )! );
	}

	[Fact]
	public void PersistedMatricesAreCopies() => Assert.Equal( Seq( 9 ), Persist( "matrix", "A3", Prelude ) );
}
