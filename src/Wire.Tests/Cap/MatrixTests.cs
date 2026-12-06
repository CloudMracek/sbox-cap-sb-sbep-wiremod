using System;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests;

public class MatrixTests
{
	[Fact]
	public void DeterminantInverseAdjugate()
	{
		var A = MMatrix.New( 3, 3, 2, 0, 1, 1, 3, 2, 1, 1, 2 );
		Assert.Equal( 6.0, A.Determinant() );
		var I = A * A.Invert()!;
		for ( var i = 0; i < 3; i++ )
			for ( var j = 0; j < 3; j++ )
				Assert.True( Math.Abs( I.matrix[i][j] - (i == j ? 1 : 0) ) < 1e-9 );
		Assert.Equal( A.Pow( -1 )!.matrix[0][0], A.Invert()!.matrix[0][0] );
		Assert.Equal( A.Transpose()!.matrix[0][1], A.matrix[1][0] );
		Assert.Equal( 7.0, A.Trace() );
	}

	[Fact]
	public void MultiplyAndPow()
	{
		var A = MMatrix.New( 2, 2, 1, 1, 0, 1 );
		Assert.Equal( 3.0, A.Pow( 3 )!.matrix[0][1] );
		Assert.True( A.Pow( 0 )! == MMatrix.New( 2, 2, 1, 0, 0, 1 ) );
		Assert.True( -A == A * -1.0 );
		var M = MMatrix.New( 2, 3, 1, 2, 3, 4, 5, 6 );
		var r = M.Multiply( (object)new Vec3( 1, 0, 0 ) );
		Assert.IsType<MMatrix>( r );
		Assert.Throws<Exception>( () => A.Divide( 0 ) );
		Assert.Throws<Exception>( () => MMatrix.New( 2, 3 ).Determinant() );
	}

	[Fact]
	public void RotationMatrixTurnsVectors()
	{
		var R = MMatrix.RotationMatrix( new Vec3( 0, 0, 1 ), 90 );
		var v = R * new Vec3( 1, 0, 0 );
		Assert.True( Math.Abs( v.X ) < 1e-9 && Math.Abs( v.Y - 1 ) < 1e-9 );
		var E = MMatrix.EulerRotationMatrix( 0, 90, 0 );
		Assert.True( Math.Abs( (E * new Vec3( 1, 0, 0 )).Y - 1 ) < 1e-9 );
	}
}
