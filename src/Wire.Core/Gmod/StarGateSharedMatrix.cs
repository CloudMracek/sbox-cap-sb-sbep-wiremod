using System;
using System.Collections.Generic;

namespace Wire.Gmod;

/// <summary>
/// lua/stargate/shared/matrix.lua (aVoN, Linear algebra Matrix Class v.0.1): the global MMatrix table. "if(MMatrix == nil) then" guards the whole file (defined once).
/// GAPS: Lua metatable operators become C# operators (__add +, __sub -, __mul *, __div /, __unm -, __eq ==, __call Multiply, __pow Pow: C# has no ^ for a class, so
/// A^13 is Pow(13) and A^"t" is Pow("t")); the global vars t and T (= "TRANSPOSE") are the strings Pow(string) accepts; error() is an Exception; a Lua Vector is a Vec3.
/// </summary>
public sealed class MMatrix
{
	// ################# USAGE
	// A = MMatrix:New(3,2, 1,2, 3,4, 5,6);  or  A = MMatrix(3,2, 1,2, 3,4, 5,6);
	// The first two parameters define the size. First stands for lines, second for columns
	// ADD = A+B; SUB = A-B; MUL = A*B (Alias: A:Mul(B), A(B)); MUL_NUMBER = 5*A; MUL_VECTOR = A*Vector(1,2,3) - Needs A to be a nX3 Matrix
	// UNARY_MINUS = -A; POW = A^13 (A:Pow(13)); TRACE = A:Trace(); TRANSPOSE = A:Transpose() (Trans, A^"t"); DETERMINANT = A:Determinant() (Det)
	// INVERT = A:Invert() (A^-1, Inv); ADJUGATE = A:Adjugate() (Adj); STROKE = A:Stroke(line,column)
	// ROTATION_MATRIX = MMatrix.RotationMatrix(vector [Vector/MMatrix],angle [float]); EULER_ROTATION_MATRIX = MMatrix.EulerRotationMatrix(pitch,yaw,roll)

	public int[] size = new int[2]; // t.size = {m or 0,n or 0}; the Lua's size[1], size[2]
	public double[][] matrix = Array.Empty<double[]>(); // matrix[line][column], zero based here (the Lua's [line][column] is 1 based)

	// ################# Matrix constructor @aVoN
	public MMatrix( int? m = null, int? n = null, params double[] args )
	{
		size = new[] { m ?? 0, n ?? 0 };
		matrix = new double[m ?? 0][];
		var index = 0;
		for ( var line = 0; line < (m ?? 0); line++ )
		{
			matrix[line] = new double[n ?? 0];
			for ( var column = 0; column < (n ?? 0); column++ )
			{
				matrix[line][column] = index < args.Length ? args[index] : 0; // Arg are the arguments, feeded after MMatrix:New(m,n,...) in the ...
				index = index + 1;
			}
		}
	}
	public static MMatrix New( int? m = null, int? n = null, params double[] args ) => new( m, n, args );

	// __add, __sub, __mul, __div, __unm, __eq, __call
	public static MMatrix operator +( MMatrix a, MMatrix b ) => a.Add( b )!;
	public static MMatrix operator -( MMatrix a, MMatrix b ) => a.Sub( b )!;
	public static MMatrix operator *( MMatrix a, MMatrix b ) => (MMatrix)a.Multiply( b )!;
	public static MMatrix operator *( MMatrix a, double b ) => (MMatrix)a.Multiply( b )!;
	public static MMatrix operator *( double a, MMatrix b ) => (MMatrix)b.Multiply( a )!;
	/// <summary>matrix * Vector: a Vector when the product has 3 lines (the Lua returns an MMatrix otherwise: use <see cref="Multiply(Vec3)"/>).</summary>
	public static Vec3 operator *( MMatrix a, Vec3 v ) => (Vec3)a.Multiply( v )!;
	public static MMatrix operator /( MMatrix a, double b ) => a.Divide( b )!;
	public static MMatrix operator -( MMatrix a ) => (MMatrix)a.Multiply( -1.0 )!; // self.__unm = function() return self:Multiply(-1) end
	// Check if a matrix is the same - DOES NOT CHECK FOR SIMILARITY!
	public static bool operator ==( MMatrix? m1, MMatrix? m2 )
	{
		if ( !(__IsMatrix( m1 ) || __IsMatrix( m2 )) ) return false;
		if ( m1 is null || m2 is null ) return false; // m2.size on a nil is a Lua error; false here
		if ( !(m1.size[0] == m2.size[0] && m1.size[1] == m2.size[1]) ) return false;
		for ( var line = 0; line < m1.size[0]; line++ )
		{
			for ( var column = 0; column < m1.size[1]; column++ )
			{
				if ( m1.matrix[line][column] != m2.matrix[line][column] ) return false;
			}
		}
		return true;
	}
	public static bool operator !=( MMatrix? m1, MMatrix? m2 ) => !(m1 == m2);
	public override bool Equals( object? o ) => o is MMatrix m && this == m;
	public override int GetHashCode() => size[0] * 31 + size[1];

	// ################# Copies a matrix and returns a new one @aVoN
	public MMatrix Copy()
	{
		var args = new List<double>();
		for ( var line = 0; line < size[0]; line++ )
		{
			for ( var column = 0; column < size[1]; column++ )
			{
				args.Add( matrix[line][column] );
			}
		}
		return New( size[0], size[1], args.ToArray() );
	}

	// ################# Adds a matrix to another @aVoN
	//http://en.wikipedia.org/wiki/Matrix_addition
	public MMatrix? Add( MMatrix? m )
	{
		if ( !(this != null && matrix != null) ) { __error( 0, "MMatrix.Add", "MMatrix", this ); return null; }
		if ( !(m is not null && m.matrix != null) ) { __error( 0, "MMatrix.Add", "MMatrix", m ); return null; }
		return __AddAndSubstract( m, 1 );
	}

	// ################# Subtracts a matrix from another @aVoN
	//http://en.wikipedia.org/wiki/Matrix_addition
	public MMatrix? Sub( MMatrix? m )
	{
		if ( !__IsMatrix( this ) ) { __error( 0, "MMatrix.Sub", "MMatrix", this ); return null; }
		if ( !__IsMatrix( m ) ) { __error( 0, "MMatrix.Sub", "MMatrix", m ); return null; }
		return __AddAndSubstract( m!, -1 );
	}

	// #################  For internal usage only - Handles add and substract in one function @aVoN
	MMatrix __AddAndSubstract( MMatrix m, double sign )
	{
		var args = new List<double>();
		for ( var line = 0; line < size[0]; line++ )
		{
			for ( var column = 0; column < size[1]; column++ )
			{
				args.Add( matrix[line][column] + sign * m.matrix[line][column] );
			}
		}
		return New( m.size[0], m.size[1], args.ToArray() );
	}

	// #################  For internal usage only - Is it a valid Matrix? @aVoN
	public static bool __IsMatrix( object? m )
	{
		if ( m is MMatrix mm && mm.matrix != null ) return true;
		return false;
	}

	// ################# Multiply a matrix @aVoN
	//http://en.wikipedia.org/wiki/Matrix_multiplication
	/// <summary>MMatrix:Multiply(m) with m a number, a Vector (Vec3) or an MMatrix: the result is an MMatrix, or a Vec3 for a 3 line product with a Vector.</summary>
	public object? Multiply( object? m )
	{
		if ( __IsMatrix( this ) ) // First argument is a Matrix
		{
			if ( m is double or int or float ) // Numerical multiply
			{
				var n = Convert.ToDouble( m );
				var args = new List<double>();
				for ( var line = 0; line < size[0]; line++ )
				{
					for ( var column = 0; column < size[1]; column++ )
					{
						args.Add( matrix[line][column] * n );
					}
				}
				return New( size[0], size[1], args.ToArray() );
			}
			else if ( m is Vec3 v ) // Gmod 10 vector does only know 3D vectors
			{
				if ( size[1] == 3 )
				{
					var new_vector = new double[size[0]];
					for ( var line = 0; line < size[0]; line++ )
					{
						new_vector[line] = matrix[line][0] * v.X + matrix[line][1] * v.Y + matrix[line][2] * v.Z;
					}
					if ( new_vector.Length == 3 ) // It's a 3D vector
					{
						return new Vec3( new_vector[0], new_vector[1], new_vector[2] );
					}
					else // It's dimension is either greater or smaller than 3, so create a new matrix object
					{
						return New( size[0], 1, new_vector );
					}
				}
				__error( 2, 1, "MMatrix.Multiply", 3, size[1] ); // Column count isn't 3 for the matrix (a GM9 vector always is a 3D vector)
			}
			else if ( __IsMatrix( m ) ) // It's a matrix - Either perform a Matrix or Dyadic product (http://en.wikipedia.org/wiki/Dyadic_product)
			{
				var mm = (MMatrix)m!;
				if ( size[1] == mm.size[0] )
				{
					var args = new List<double>();
					for ( var line = 0; line < size[0]; line++ )
					{
						for ( var your_column = 0; your_column < mm.size[1]; your_column++ )
						{
							double value = 0;
							for ( var my_column = 0; my_column < size[1]; my_column++ )
							{
								value = value + matrix[line][my_column] * mm.matrix[my_column][your_column];
							}
							args.Add( value );
						}
					}
					return New( size[0], mm.size[1], args.ToArray() );
				}
				__error( 1, 2, "MMatrix.Multiply", size[1], mm.size[0] ); // Line count does not match
				return null;
			}
			__error( 0, 2, "MMatrix.Multiply", "MMatrix/number/Vector", this ); // No valid datatype for multiply
			return null;
		}
		__error( 0, 1, "MMatrix.Multiply", "MMatrix/number/Vector", this ); // No valid datatype for multiply
		return null;
	}
	public object? Mul( object? m ) => Multiply( m ); // MMatrix.Mul = MMatrix.Multiply
	public object? Call( object? m ) => Multiply( m ); // self.__call = function(t,M) return t:Multiply(M) end
	public Vec3 Multiply( Vec3 m ) => (Vec3)Multiply( (object)m )!;
	/// <summary>The "Second argument is a Matrix" branch: number * matrix is MMatrix.Multiply(m, number).</summary>
	public static object? Multiply( double self, MMatrix m ) => Multiply( m, self );
	static object? Multiply( MMatrix a, double n ) => a.Multiply( (object)n );

	// ################# Divide a matrix @aVoN
	public MMatrix? Divide( double m )
	{
		if ( m == 0 )
		{
			__error( -1, "MMatrix.Divide: Chuck Norris module not implemented - Can't devide by zero" ); // We need to fix this soon!!!
			return null;
		}
		return (MMatrix?)Multiply( 1 / m );
	}
	public MMatrix? Div( double m ) => Divide( m ); // MMatrix.Div = MMatrix.Divide

	// ################# Pow's a matrix @aVoN
	//http://en.wikipedia.org/wiki/Matrix_exponential
	// Define some global vars for tranpose
	// if(not t) then t = "TRANSPOSE" end; if(not T) then T = "TRANSPOSE" end;
	public MMatrix? Pow( double n )
	{
		if ( size[0] == size[1] ) // can only pow quadratic matrices
		{
			if ( n == 1 ) // M^1 = nothing changed - Return self
			{
				return this;
			}
			else if ( n == -1 ) // Inver the matrix
			{
				return Invert();
			}
			else if ( n == 0 ) // Return a unitary matrix
			{
				var args = new List<double>();
				for ( var line = 0; line < size[0]; line++ )
				{
					for ( var column = 0; column < size[1]; column++ )
					{
						double num = 0;
						if ( line == column )
						{
							num = 1;
						}
						args.Add( num );
					}
				}
				return New( size[0], size[1], args.ToArray() );
			}
			else if ( n > 0 && Math.Ceiling( n ) == n ) // Only possible to pow a matrix by integers
			{
				var new_matrix = Copy(); // We first need a copy of the matrix
				for ( var i = 1; i <= n - 1; i++ )
				{
					new_matrix = new_matrix * this;
				}
				return new_matrix;
			}
			else if ( n < -1 )
			{
				__error( -1, "MMatrix.Pow: you can't pow a matrix with values less than -1" );
			}
			__error( -1, "MMatrix.Pow: argument #2 for power must be an integer. Got float" );
			return null;
		}
		__error( -1, "MMatrix.Pow: can only power quadratic matrices" );
		return null;
	}
	/// <summary>A^"t" / A^t / A^T (the global t and T are "TRANSPOSE"): Transpose.</summary>
	public MMatrix? Pow( string n )
	{
		if ( n == "t" || n == "T" || n == "TRANSPOSE" ) // Transpose matrix - But it's better to use MMatrix:Transpose() instead
		{
			return Transpose();
		}
		__error( 0, 2, "MMatrix.Pow", "number", n );
		return null;
	}

	// ################# Calculates the trace of a Matrix @aVoN
	public double? Trace()
	{
		if ( size[0] != size[1] ) { __error( -1, "MMatrix.Trace: can only calc the trace of a quadratic matrix" ); return null; }
		double trace = 0;
		for ( var line = 0; line < size[0]; line++ )
		{
			trace = trace + matrix[line][line];
		}
		return trace;
	}

	// ################# Inverts a matrix @aVoN
	//http://en.wikipedia.org/wiki/Inverse_matrix
	public MMatrix? Invert()
	{
		if ( size[0] != size[1] ) { __error( -1, "MMatrix.Invert: can't invert - matrix not quadratic" ); }
		// To be honest, the Gauss-Jordan algorythm is faster .But I prefere the algo with the adjungated matrix, which seems to be easier to implement
		var det = Determinant();
		if ( det != 0 ) // It can be inverted
		{
			return Adjugate() / det!.Value;
		}
		__error( -1, "MMatrix.Invert: Can't invert matrix - Has not full rank" );
		return null;
	}

	// ################# Transposes a quadractic matrix @aVoN
	//http://en.wikipedia.org/wiki/Transpose
	public MMatrix? Transpose()
	{
		if ( size[0] != size[1] ) { __error( -1, "MMatrix.Transpose: can only transpose quadratic matrices" ); return null; }
		var args = new List<double>();
		for ( var line = 0; line < size[0]; line++ )
		{
			for ( var column = 0; column < size[1]; column++ )
			{
				args.Add( matrix[column][line] );
			}
		}
		return New( size[0], size[1], args.ToArray() );
	}

	// ################# Adjugates a matrix @aVoN
	// http://en.wikipedia.org/wiki/Adjugate
	public MMatrix Adjugate()
	{
		var args = new List<double>();
		for ( var line = 1; line <= size[0]; line++ )
		{
			for ( var column = 1; column <= size[1]; column++ )
			{
				double sgn = 1;
				if ( (line + column) % 2 == 1 ) sgn = -1;
				args.Add( sgn * Stroke( line, column ).Determinant()!.Value );
			}
		}
		return New( size[0], size[1], args.ToArray() ).Transpose()!;
	}

	// ################# Determinant of a matrix @aVoN
	//http://en.wikipedia.org/wiki/Determinant
	public double? Determinant()
	{
		if ( size[0] != size[1] ) { __error( -1, "MMatrix.Determinant: can only calc the determinant of a quadratic matrix" ); return null; }
		if ( size[0] == 1 )
		{
			return matrix[0][0];
		}
		else if ( size[0] == 2 )
		{
			return matrix[0][0] * matrix[1][1] - matrix[0][1] * matrix[1][0];
		}
		else
		{
			// For any greater matrices, we are using the Laplace-Algorythm with stroken matrices until we reached a 2x2 matrix
			double determinant = 0;
			for ( var line = 1; line <= size[0]; line++ )
			{
				double sgn = 1; // Signum of the position where we are currently developing the determinant by line
				if ( line % 2 == 0 ) sgn = -1;
				determinant = determinant + matrix[line - 1][0] * sgn * (Stroke( line, 1 ).Determinant()!.Value);
			}
			return determinant;
		}
	}

	// ################# Creates a stroken Matrix - When ll or cc is nil or 0, either the line and/or collumn isn't stroken @aVoN
	// ll and cc are the 1 based line and column numbers of the Lua
	public MMatrix Stroke( int? ll = null, int? cc = null )
	{
		var args = new List<double>();
		for ( var line = 1; line <= size[0]; line++ )
		{
			for ( var column = 1; column <= size[1]; column++ )
			{
				if ( ll != line && cc != column )
				{
					args.Add( matrix[line - 1][column - 1] );
				}
			}
		}
		if ( ll != null && ll != 0 && ll <= size[0] ) ll = 1;
		if ( cc != null && cc != 0 && cc <= size[1] ) cc = 1;
		return New( size[0] - (ll ?? 0), size[1] - (cc ?? 0), args.ToArray() );
	}

	// #################  Error handler @aVoN
	/// <summary>MMatrix.__error(-1, str): a custom message.</summary>
	public static void __error( int msg, string data ) => throw new Exception( msg == -1 ? data : "Unknown error in MMatrix object" );
	/// <summary>MMatrix.__error(0, {arg, fn, expected, got}) datatype mismatch.</summary>
	public static void __error( int msg, string fn, string expected, object? got ) => __error( msg, 1, fn, expected, got );
	public static void __error( int msg, int arg, string fn, string expected, object? got )
	{
		string str = "Unknown error in MMatrix object";
		if ( msg == 0 ) // Datatype mismatch
		{
			str = "bad argument #" + arg + " to '" + fn + "' (" + expected + " expected, got " + (got == null ? "nil" : got is MMatrix ? "table" : got is Vec3 ? "Vector" : got is string ? "string" : "number") + ")";
		}
		throw new Exception( str );
	}
	/// <summary>MMatrix.__error(1/2, {arg, fn, expected, got}): line (1) or column (2) mismatch.</summary>
	public static void __error( int msg, int arg, string fn, int expected, int got )
	{
		string str = "Unknown error in MMatrix object";
		if ( msg == 1 ) // Line mismatch
		{
			str = "line count do no match for argument #" + arg + " in '" + fn + "' (" + expected + " expected, got " + got + ")";
		}
		else if ( msg == 2 ) // Column mismatch
		{
			str = "column count do no match for argument #" + arg + " in '" + fn + "' (" + expected + " expected, got " + got + ")";
		}
		throw new Exception( str );
	}

	// ################# Creates a 3D rotation matrix around a given Axis and angle @aVoN
	public static MMatrix RotationMatrix( Vec3 vector, double angle ) => RotationMatrix( new[] { vector.X, vector.Y, vector.Z }, angle ); // Gmod10 Vector input
	public static MMatrix RotationMatrix( MMatrix vector, double angle )
	{
		// A Matrix with a linecount of 3 and column count of 1 == Vector
		if ( !(vector.size[0] == 3 && vector.size[1] == 1) ) { __error( -1, "MMatrix.RotationMatrix: Got invalid MMatrix object. (expected 3x1, got " + vector.size[0] + "x" + vector.size[1] + ")" ); }
		return RotationMatrix( new[] { vector.matrix[0][0], vector.matrix[1][0], vector.matrix[2][0] }, angle );
	}
	static MMatrix RotationMatrix( double[] a, double angle )
	{
		// Quick reference, to keep the code clear
		var rad = angle * Math.PI / 180; // Angle in radiant
		// To save perfromances, we aren't calculation the sinus and cosinus all the time again
		var c = Math.Cos( rad );
		var s = Math.Sin( rad );
		// Regulary rotation matrix
		return New( 3, 3,
			// Line 1
			(c + (1 - c) * Math.Pow( a[0], 2 )),
			((1 - c) * a[0] * a[1] - s * a[2]),
			((1 - c) * a[0] * a[2] + s * a[1]),
			// Line 2
			((1 - c) * a[1] * a[0] + s * a[2]),
			(c + (1 - c) * Math.Pow( a[1], 2 )),
			((1 - c) * a[1] * a[2] - s * a[0]),
			// Line 3
			((1 - c) * a[0] * a[2] - s * a[1]),
			((1 - c) * a[2] * a[1] + s * a[0]),
			(c + (1 - c) * Math.Pow( a[2], 2 ))
		);
	}

	// ################# 3D Euler Rotation matrix @aVoN
	public static MMatrix EulerRotationMatrix( double pitch, double yaw, double roll )
	{
		//######### Yaw
		var z = New( 3, 1, 0, 0, 1 );
		var M = RotationMatrix( z, yaw );
		//######### Pitch
		var y = M * New( 3, 1, 0, 1, 0 );
		M = RotationMatrix( y, pitch ) * M;
		//######### Roll
		var x = M * New( 3, 1, 1, 0, 0 );
		M = RotationMatrix( x, roll ) * M;
		return M;
	}

	// ################# ALIASES for Quick-Reference
	public double? Det() => Determinant(); // MMatrix.Det = MMatrix.Determinant
	public MMatrix Adj() => Adjugate(); // MMatrix.Adj = MMatrix.Adjugate
	public MMatrix? Trans() => Transpose(); // MMatrix.Trans = MMatrix.Transpose
	public MMatrix? Inv() => Invert(); // MMatrix.Inv = MMatrix.Invert
}
