using System;

namespace Wire.Zvm;

public partial class ZvmMachine
{
	// ---- decoded instruction state (ZVM.EmitOperand* of the precompiler) ----
	int opcode;
	readonly int[] rm = new int[3];
	readonly int[] segReg = new int[3];
	readonly double[] imm = new double[3];
	double nextIP, startXEIP;

	/// <summary>Index of the segment register named by a segment byte (ZVM.SegmentLookup); DS when unknown.</summary>
	static int SegmentRegister( double seg )
	{
		int s = (int)seg;
		if ( s >= -17 && s <= -2 ) return s <= -10 ? 1 + (-10 - s) : CS + (-2 - s);
		if ( s >= 1 && s <= 8 ) return CS + s - 1;
		if ( s >= 9 && s <= 16 ) return EAX + s - 9;
		if ( s >= 17 && s <= 48 ) return R0 + s - 17;
		return DS;
	}

	static bool NeedsImmediate( int rmCode ) => rmCode == 0 || rmCode == 25 || (rmCode >= 34 && rmCode <= 50);

	double Fetch( ref double xeip )
	{
		double prev = R[IFLAG];
		R[IFLAG] = 0;
		double v = ReadCell( xeip ) ?? 0;
		R[IFLAG] = prev;
		xeip++;
		nextIP++;
		R[CODEBYTES]++;
		return v;
	}

	bool Intr => R[INTR] == 1;

	double Seg( int k ) => R[segReg[k]];

	protected double Mem( double address ) => ReadCell( address ) ?? 0;

	/// <summary>Reads operand k (1 or 2) as the OperandReadFunctions table does.</summary>
	protected double Rd( int k )
	{
		int c = rm[k];
		double b = imm[k];
		if ( c == 0 ) return b;
		if ( c >= 1 && c <= 8 ) return R[c];
		if ( c >= 9 && c <= 16 ) return R[CS + c - 9];
		if ( c >= 17 && c <= 24 ) return Mem( R[c - 16] + Seg( k ) );
		if ( c == 25 ) return Mem( b + Seg( k ) );
		if ( c >= 26 && c <= 33 ) return R[c - 25] + Seg( k );
		if ( c >= 34 && c <= 41 ) return Mem( R[c - 33] + b );
		if ( c >= 42 && c <= 49 ) return R[c - 41] + b;
		if ( c == 50 ) return b + Seg( k );
		if ( c >= 1000 && c <= 2023 ) return ReadPort( c - 1000 ) ?? 0;
		if ( c >= 2048 && c < 2080 ) return R[R0 + c - 2048];
		if ( c >= 2080 && c < 2112 ) return Mem( R[R0 + c - 2080] + Seg( k ) );
		if ( c >= 2112 && c < 2144 ) return R[R0 + c - 2112] + Seg( k );
		if ( c >= 2144 && c < 2176 ) return Mem( R[R0 + c - 2144] + b );
		if ( c >= 2176 && c < 2208 ) return R[R0 + c - 2176] + b;
		return 0;
	}

	/// <summary>Writes operand k as the OperandWriteFunctions table does; writing CS raises interrupt 13.</summary>
	protected void Wr( int k, double v )
	{
		int c = rm[k];
		double b = imm[k];
		if ( c == 9 ) { Interrupt( 13, 1 ); return; }
		if ( c >= 1 && c <= 8 ) R[c] = v;
		else if ( c >= 10 && c <= 16 ) R[CS + c - 9] = v;
		else if ( c >= 17 && c <= 24 ) WriteCell( R[c - 16] + Seg( k ), v );
		else if ( c == 25 ) WriteCell( b + Seg( k ), v );
		else if ( c >= 34 && c <= 41 ) WriteCell( R[c - 33] + b, v );
		else if ( c >= 1000 && c <= 2023 ) WritePort( c - 1000, v );
		else if ( c >= 2048 && c < 2080 ) R[R0 + c - 2048] = v;
		else if ( c >= 2080 && c < 2112 ) WriteCell( R[R0 + c - 2080] + Seg( k ), v );
		else if ( c >= 2144 && c < 2176 ) WriteCell( R[R0 + c - 2144] + b, v );
	}

	/// <summary>The address an operand designates (ZVM.OperandEffectiveAddress), used by LEA.</summary>
	double EffectiveAddress( int k )
	{
		int c = rm[k];
		double b = imm[k];
		if ( c >= 17 && c <= 24 ) return R[c - 16] + Seg( k );
		if ( c == 25 ) return b + Seg( k );
		if ( c >= 34 && c <= 41 ) return R[c - 33] + b;
		if ( c >= 1000 && c <= 2024 ) return -c + 1000 - 1;
		if ( c >= 2080 && c < 2112 ) return R[R0 + c - 2080] + Seg( k );
		if ( c >= 2144 && c < 2176 ) return R[R0 + c - 2144] + b;
		return 0;
	}

	/// <summary>
	/// Runs one instruction: timer, fetch, decode (variable or fixed size encoding with segment prefixes), execute.
	/// Cycles are accounted in the TMR register (1 per instruction plus every memory access).
	/// </summary>
	public void Step()
	{
		if ( R[BUSLOCK] == 1 ) return;
		TimerLogic();
		R[XEIP] = R[IP] + R[CS];
		R[INTR] = 0;
		if ( !double.IsNaN( R[NIF] ) ) { R[IFLAG] = R[NIF]; R[NIF] = double.NaN; }

		double xeip = R[XEIP];
		startXEIP = xeip;
		nextIP = R[IP];
		R[TMR] += 1;

		double op = Fetch( ref xeip );
		bool negative = op < 0;
		if ( negative ) op = -op;
		bool fixedSize = false;
		if ( (op >= 2000 && op < 4000) || (op >= 12000 && op < 14000) ) { op -= 2000; fixedSize = true; }
		int count = ZvmOpcodes.OperandCount( (int)(op % 1000) );
		double rmWord = 0;
		if ( (negative ? false : count > 0) || fixedSize || (negative) ) rmWord = (count > 0 || fixedSize) ? Fetch( ref xeip ) : 0;

		double d2 = Math.Floor( rmWord / 10000 );
		double d1 = rmWord - d2 * 10000;
		double s1 = -4, s2 = -4;
		if ( op > 1000 )
		{
			if ( op > 10000 )
			{
				s2 = Fetch( ref xeip );
				op -= 10000;
				if ( op > 1000 )
				{
					s1 = Fetch( ref xeip );
					op -= 1000;
					(s1, s2) = (s2, s1);
				}
				else if ( fixedSize ) Fetch( ref xeip );
			}
			else
			{
				s1 = Fetch( ref xeip );
				op -= 1000;
				if ( fixedSize ) Fetch( ref xeip );
			}
		}
		else if ( fixedSize ) { Fetch( ref xeip ); Fetch( ref xeip ); }

		opcode = (int)op;
		int n = negative ? -1 : ZvmOpcodes.OperandCount( opcode );
		R[IP] = nextIP;
		R[XEIP] = startXEIP;
		if ( n < 0 )
		{
			Interrupt( 4, opcode );
			return;
		}
		segReg[1] = SegmentRegister( s1 );
		segReg[2] = SegmentRegister( s2 );
		rm[1] = (int)d1;
		rm[2] = (int)d2;
		imm[1] = imm[2] = 0;
		if ( fixedSize )
		{
			imm[1] = Fetch( ref xeip );
			imm[2] = Fetch( ref xeip );
		}
		else
		{
			if ( n > 0 && NeedsImmediate( rm[1] ) ) imm[1] = Fetch( ref xeip );
			if ( n > 1 && NeedsImmediate( rm[2] ) ) imm[2] = Fetch( ref xeip );
		}
		R[IP] = nextIP;
		Execute( opcode );
	}

	protected virtual void Execute( int op )
	{
		if ( !ExecuteCpu( op ) ) { /* known opcode without behaviour on this processor: no operation, like a missing OpcodeTable entry */ }
	}

	void CondJump( bool cond ) { if ( cond ) Jump( Rd( 1 ) ); }
	void CondCall( bool cond )
	{
		if ( !cond ) return;
		if ( Push( R[IP] ) ) Jump( Rd( 1 ) );
	}
	void RelJump( bool cond ) { if ( cond ) Jump( R[IP] + Rd( 1 ) ); }
	void Loop( int reg )
	{
		R[reg] -= 1;
		if ( R[reg] != 0 ) Jump( Rd( 1 ) );
	}

	/// <summary>Executes a CPU-set opcode; false when the opcode has no implementation here (it then does nothing).</summary>
	protected bool ExecuteCpu( int op )
	{
		double a, b;
		switch ( op )
		{
			case 0: Interrupt( 2, 0 ); break;
			case 1: CondJump( R[CMPR] != 0 ); break;
			case 2: Jump( Rd( 1 ) ); break;
			case 3: CondJump( R[CMPR] > 0 ); break;
			case 4: CondJump( R[CMPR] >= 0 ); break;
			case 5: CondJump( R[CMPR] < 0 ); break;
			case 6: CondJump( R[CMPR] <= 0 ); break;
			case 7: CondJump( R[CMPR] == 0 ); break;
			case 8: R[EAX] = CpuId( Rd( 1 ) ); break;
			case 9: Push( Rd( 1 ) ); break;
			case 10: a = Rd( 1 ); b = Rd( 2 ); Wr( 1, a + b ); break;
			case 11: a = Rd( 1 ); b = Rd( 2 ); Wr( 1, a - b ); break;
			case 12: a = Rd( 1 ); b = Rd( 2 ); Wr( 1, a * b ); break;
			case 13:
				a = Rd( 1 ); b = Rd( 2 );
				if ( Math.Abs( b ) < 1e-12 ) { Interrupt( 3, 0 ); break; }
				Wr( 1, a / b ); break;
			case 14: Wr( 1, Rd( 2 ) ); break;
			case 15: a = Rd( 1 ); b = Rd( 2 ); R[CMPR] = a - b; break;
			case 16:
				b = Rd( 2 );
				Wr( 1, b >= 0 && b < ramSize && Math.Floor( b ) == b ? Memory[(int)b] : 0 ); break;
			case 17:
				a = Math.Floor( Rd( 1 ) ); b = Rd( 2 );
				if ( a >= 0 && a <= 65535 && a < ramSize ) Memory[(int)a] = b;
				break;
			case 18: a = Rd( 1 ); b = Rd( 2 ); Wr( 1, Math.Min( a, b ) ); break;
			case 19: a = Rd( 1 ); b = Rd( 2 ); Wr( 1, Math.Max( a, b ) ); break;
			case 20: Wr( 1, Rd( 1 ) + 1 ); break;
			case 21: Wr( 1, Rd( 1 ) - 1 ); break;
			case 22: Wr( 1, -Rd( 1 ) ); break;
			case 23: Wr( 1, Rand() ); break;
			case 24: Loop( ECX ); break;
			case 25: Loop( EAX ); break;
			case 26: Loop( EBX ); break;
			case 27: Loop( EDX ); break;
			case 28: case 29: break; // SPG/CPG: no paging
			case 30:
				{
					var v = Pop();
					if ( Intr ) break;
					Wr( 1, v ); break;
				}
			case 31:
				if ( Push( R[IP] ) ) Jump( Rd( 1 ) );
				break;
			case 32:
				a = Rd( 1 );
				Wr( 1, R[IPREC] > 32 ? FromBits( ~ToBits( a ) ) : Clamp32( ~(long)(int)(uint)((long)Math.Floor( a ) & 0xFFFFFFFFL) ) );
				break;
			case 33: Wr( 1, Math.Floor( Rd( 1 ) ) ); break;
			case 34: Wr( 1, Math.Floor( Rd( 1 ) + 0.5 ) ); break;
			case 35: a = Rd( 1 ); Wr( 1, a - Math.Floor( a ) ); break;
			case 36:
				a = Rd( 1 );
				if ( Math.Abs( a ) < 1e-12 ) { Interrupt( 3, 1 ); break; }
				Wr( 1, 1 / a ); break;
			case 37: R[HALTPORT] = Math.Floor( Rd( 1 ) ); break;
			case 38: Wr( 1, Rd( 1 ) * 2 ); break;
			case 39: Wr( 1, Rd( 1 ) / 2 ); break;
			case 40:
				{
					var ip = Pop();
					if ( Intr ) break;
					Jump( ip ); break;
				}
			case 41: Iret(); break;
			case 42: R[NIF] = 1; break;
			case 43: R[IFLAG] = 0; break;
			case 44: R[PF] = 1; break;
			case 45: R[PF] = 0; break;
			case 46: break;
			case 47:
				{
					var ip = Pop(); if ( Intr ) break;
					var cs = Pop(); if ( Intr ) break;
					Jump( ip, cs ); break;
				}
			case 48: R[EF] = 1; break;
			case 49: R[EF] = 0; break;
			case 50: a = Rd( 1 ); b = Rd( 2 ); Wr( 1, a > 0 && b > 0 ? 1 : 0 ); break;
			case 51: a = Rd( 1 ); b = Rd( 2 ); Wr( 1, a > 0 || b > 0 ? 1 : 0 ); break;
			case 52: a = Rd( 1 ); b = Rd( 2 ); Wr( 1, (a > 0 && b <= 0) || (a <= 0 && b > 0) ? 1 : 0 ); break;
			case 53: b = Rd( 2 ); Wr( 1, Math.Sin( b ) ); break;
			case 54: b = Rd( 2 ); Wr( 1, Math.Cos( b ) ); break;
			case 55: b = Rd( 2 ); Wr( 1, Math.Tan( b ) ); break;
			case 56: b = Rd( 2 ); Wr( 1, Math.Asin( b ) ); break;
			case 57: b = Rd( 2 ); Wr( 1, Math.Acos( b ) ); break;
			case 58: b = Rd( 2 ); Wr( 1, Math.Atan( b ) ); break;
			case 59:
				a = Rd( 1 ); b = Rd( 2 );
				if ( Math.Abs( b ) < 1e-12 ) { Interrupt( 3, 0 ); break; }
				Wr( 1, a % b ); break;
			case 60:
				a = Rd( 1 ); b = Rd( 2);
				if ( R[IPREC] > 32 ) { R[TMR] += 30; int bi = (int)Math.Floor( b ); R[CMPR] = bi >= 0 && bi < Prec ? (ToBits( a ) >> bi & 1) : 0; }
				else R[CMPR] = (((long)(int)(uint)((long)Math.Floor( a ) & 0xFFFFFFFFL)) & (long)Math.Pow( 2, Math.Floor( b ) )) != 0 ? 1 : 0;
				break;
			case 61:
				a = Rd( 1 ); b = Rd( 2 );
				if ( R[IPREC] > 32 ) { R[TMR] += 20; int bi = (int)Math.Floor( b ); Wr( 1, bi >= 0 && bi < Prec ? FromBits( ToBits( a ) | 1L << bi ) : a ); }
				else Wr( 1, Clamp32( (long)(int)(uint)((long)Math.Floor( a ) & 0xFFFFFFFFL) | (long)Math.Pow( 2, Math.Floor( b ) ) ) );
				break;
			case 62:
				a = Rd( 1 ); b = Rd( 2 );
				if ( R[IPREC] > 32 ) { R[TMR] += 20; int bi = (int)Math.Floor( b ); Wr( 1, bi >= 0 && bi < Prec ? FromBits( ToBits( a ) & ~(1L << bi) ) : a ); }
				else Wr( 1, Clamp32( (long)(int)(uint)((long)Math.Floor( a ) & 0xFFFFFFFFL) & (long)Math.Pow( 2, Math.Floor( b ) ) ) ); // sic: the original masks instead of clearing
				break;
			case 63:
				a = Rd( 1 ); b = Rd( 2 );
				if ( R[IPREC] > 32 ) { R[TMR] += 30; int bi = (int)Math.Floor( b ); Wr( 1, bi >= 0 && bi < Prec ? FromBits( ToBits( a ) ^ 1L << bi ) : a ); }
				else Wr( 1, Clamp32( (long)(int)(uint)((long)Math.Floor( a ) & 0xFFFFFFFFL) ^ (long)Math.Pow( 2, Math.Floor( b ) ) ) );
				break;
			case 64: a = Rd( 1 ); b = Rd( 2 ); Wr( 1, BinOp( 0, a, b ) ); break;
			case 65: a = Rd( 1 ); b = Rd( 2 ); Wr( 1, BinOp( 1, a, b ) ); break;
			case 66: a = Rd( 1 ); b = Rd( 2 ); Wr( 1, BinOp( 2, a, b ) ); break;
			case 67: a = Rd( 1 ); b = Rd( 2 ); Wr( 1, Shift( true, a, b ) ); break;
			case 68: a = Rd( 1 ); b = Rd( 2 ); Wr( 1, Shift( false, a, b ) ); break;
			case 69: a = Rd( 1 ); b = Rd( 2 ); Jump( a, b ); break;
			case 70: ExternalInterrupt( Math.Floor( Rd( 1 ) ) ); break;
			case 71: CondCall( R[CMPR] != 0 ); break;
			case 72: CondCall( true ); break;
			case 73: CondCall( R[CMPR] > 0 ); break;
			case 74: CondCall( R[CMPR] >= 0 ); break;
			case 75: CondCall( R[CMPR] < 0 ); break;
			case 76: CondCall( R[CMPR] <= 0 ); break;
			case 77: CondCall( R[CMPR] == 0 ); break;
			case 78:
				{
					int cnt = (int)Math.Max( 0, Math.Min( 8192, Rd( 1 ) ) );
					for ( int i = 0; i < cnt; i++ )
					{
						var v = ReadCell( R[ESI] ); if ( Intr ) break;
						WriteCell( R[EDI], v ?? 0 ); if ( Intr ) break;
						R[EDI]++; R[ESI]++;
					}
					break;
				}
			case 79:
				{
					int cnt = (int)Math.Max( 0, Math.Min( 8192, Rd( 1 ) ) );
					for ( int i = 0; i < cnt; i++ )
					{
						var v1 = ReadCell( R[ESI] ); if ( Intr ) break;
						var v2 = ReadCell( R[EDI] ); if ( Intr ) break;
						WriteCell( R[EDI], v1 ?? 0 ); if ( Intr ) break;
						WriteCell( R[ESI], v2 ?? 0 ); if ( Intr ) break;
						R[EDI]++; R[ESI]++;
					}
					break;
				}
			case 80: a = Rd( 1 ); b = Rd( 2 ); Wr( 1, Math.Pow( a, b ) ); break;
			case 81: a = Rd( 1 ); b = Rd( 2 ); Wr( 1, b ); Wr( 2, a ); break;
			case 82: b = Rd( 2 ); Wr( 1, Math.Log( b ) ); break;
			case 83: b = Rd( 2 ); Wr( 1, Math.Log10( b ) ); break;
			case 84:
				{
					var v = ReadPort( Rd( 2 ) ) ?? 0;
					if ( Intr ) break;
					Wr( 1, v ); break;
				}
			case 85: a = Rd( 1 ); b = Rd( 2 ); WritePort( a, b ); break;
			case 86: b = Rd( 2 ); Wr( 1, Math.Abs( b ) ); break;
			case 87: b = Rd( 2 ); Wr( 1, b > 0 ? 1 : b < 0 ? -1 : 0 ); break;
			case 88: b = Rd( 2 ); Wr( 1, Math.Exp( b ) ); break;
			case 89:
				a = Rd( 1 ); b = Rd( 2 );
				if ( Push( R[CS] ) && Push( R[IP] ) ) Jump( a, b );
				break;
			case 90: Wr( 1, Math.PI ); break;
			case 91: Wr( 1, Math.E ); break;
			case 92: Interrupt( Rd( 1 ), 0 ); break;
			case 93: R[CMPR] = 0; break; // TPG: no page table, every page is fine
			case 94: Wr( 1, Math.Ceiling( Rd( 1 ) ) ); break;
			case 95: case 96: case 97:
				{
					a = Rd( 1 );
					if ( a >= 0 && a < romSize / 128.0 )
					{
						for ( int t = (int)a * 128; t < (int)a * 128 + 128; t++ )
						{
							if ( op == 95 ) ROM[t] = 0;
							else if ( op == 96 ) ROM[t] = t < ramSize ? Memory[t] : 0;
							else if ( t < ramSize ) Memory[t] = ROM[t];
						}
					}
					else Interrupt( 12, 0 );
					break;
				}
			case 98: Wr( 1, R[TIMER] ); break;
			case 99: R[IDTR] = Rd( 1 ); break;
			case 100:
				{
					a = Rd( 1 );
					double[] v = { R[IP], R[EAX], R[EBX], R[ECX], R[EDX], R[ESI], R[EDI], R[ESP], R[EBP], R[CS], R[SS], R[DS], R[ES], R[GS], R[FS], R[CMPR] };
					for ( int i = 0; i < v.Length; i++ ) { WriteCell( a + i, v[i] ); if ( Intr ) break; }
					break;
				}
			case 101: RelJump( R[CMPR] != 0 ); break;
			case 102: RelJump( true ); break;
			case 103: RelJump( R[CMPR] > 0 ); break;
			case 104: RelJump( R[CMPR] >= 0 ); break;
			case 105: RelJump( R[CMPR] < 0 ); break;
			case 106: RelJump( R[CMPR] <= 0 ); break;
			case 107: RelJump( R[CMPR] == 0 ); break;
			case 108: Wr( 1, 1 - Math.Max( 0, Math.Min( 1, Rd( 1 ) ) ) ); break;
			case 109:
				{
					a = Rd( 1 );
					int[] regs = { -1, EAX, EBX, ECX, EDX, ESI, EDI, ESP, EBP, CS, SS, DS, ES, GS, FS, CMPR };
					for ( int i = 0; i < regs.Length; i++ )
					{
						var v = ReadCell( a + i ) ?? 0;
						if ( Intr ) break;
						if ( regs[i] >= 0 ) R[regs[i]] = v;
					}
					break;
				}
			case 110: ExtRet( false ); break;
			case 111: R[IDLE] = 1; break;
			case 112: break;
			case 113: R[EAX] = R[LADD]; break;
			case 114:
				{
					double[] v = { R[EDI], R[ESI], R[EBP], R[ESP], R[EDX], R[ECX], R[EBX], R[EAX] };
					foreach ( var x in v ) { Push( x ); if ( Intr ) break; }
					break;
				}
			case 115:
				{
					int[] regs = { EAX, EBX, ECX, EDX, -1, EBP, ESI, EDI };
					var vals = new double[8];
					for ( int i = 0; i < 8; i++ ) { vals[i] = Pop(); if ( Intr ) return true; }
					for ( int i = 0; i < 8; i++ ) if ( regs[i] >= 0 ) R[regs[i]] = vals[i];
					break;
				}
			case 116: R[HWDEBUG] = 1; R[DBGSTATE] = 0; break;
			case 117:
				R[ESP] = R[EBP] - 1;
				{ var v = Pop(); if ( Intr ) break; R[EBP] = v; }
				break;
			case 118: R[MF] = 1; break;
			case 119: R[MF] = 0; break;
			case 120:
				{
					b = Rd( 2 );
					int idx = (int)b;
					Wr( 1, idx == b && IsKnownReg( idx ) ? R[idx] : 0 );
					break;
				}
			case 121:
				{
					a = Rd( 1 );
					int idx = (int)a;
					if ( idx != a || !IsKnownReg( idx ) || IsReadOnlyReg( idx ) ) break;
					double v = Rd( 2 );
					if ( idx == IPREC ) v = Math.Floor( Math.Max( 1, Math.Min( 128, v ) ) );
					else if ( idx == BPREC ) v = Math.Max( 1, Math.Min( 128, v ) );
					R[idx] = v;
					if ( idx == IP || idx == CS ) Jump( nextIP, R[CS] );
					break;
				}
			case 122: case 123: case 124: case 131: break; // page flags, runlevels, remapping: no paging here
			case 125: Rd( 2 ); Wr( 1, 0 ); break;
			case 126: Wr( 1, EffectiveAddress( 2 ) ); break;
			case 127: a = Rd( 1 ); b = Rd( 2 ); R[BLOCKSTART] = a; R[BLOCKSIZE] = b; break;
			case 128: a = Rd( 1 ); b = Rd( 2 ); if ( R[CMPR] != 0 ) R[CMPR] = a - b; break;
			case 129: a = Rd( 1 ); b = Rd( 2 ); if ( R[CMPR] == 0 ) R[CMPR] = a - b; break;
			case 130: break; // MSHIFT is marked inoperative in the original
			case 132: b = Rd( 2 ); Wr( 1, Math.Floor( b / 128 ) ); break;
			case 133: b = Rd( 2 ); Wr( 1, ReadFromStack( b ) ); break;
			case 134: a = Rd( 1 ); b = Rd( 2 ); WriteToStack( a, b ); break;
			case 135:
				Push( R[EBP] );
				R[EBP] = R[ESP] + 1;
				R[ESP] -= Rd( 1 );
				break;
			case 136: R[PTBL] = Rd( 1 ); Iret(); break;
			case 137: R[PTBL] = Rd( 1 ); ExtRet( false ); break;
			case 140: ExtRet( true ); break;
			case 141: R[PTBL] = Rd( 1 ); ExtRet( true ); break;
			case 150: a = Rd( 1 ); b = Rd( 2 ); SignalError( MakeErrorCode( a, b ) ); break;
			case 151: SignalError( 0 ); break;
			case 152: R[CMPR] = R[QUOFLAG]; R[QUOFLAG] = 0; break;
			case 153: Wr( 1, R[LASTQUO] ); break;
			default: return ExecuteVector( op );
		}
		return true;
	}

	void Iret()
	{
		if ( R[EF] == 1 )
		{
			var cs = Pop(); if ( Intr ) return;
			var ip = Pop(); if ( Intr ) return;
			Jump( ip, cs );
		}
		else
		{
			var ip = Pop(); if ( Intr ) return;
			Jump( ip );
		}
	}

	void ExtRet( bool allRegisters )
	{
		double v;
		v = Pop(); if ( Intr ) return; // the CS and IP pushed by the interrupt itself
		v = Pop(); if ( Intr ) return;
		if ( allRegisters ) for ( int i = 0; i < 32; i++ ) { v = Pop(); if ( Intr ) return; R[R0 + i] = v; }
		double ip, cmpr, eax, ebx, ecx, edx, ebp, esi, edi, cs, ds, fs, gs, es, ks, ls;
		ip = Pop(); if ( Intr ) return;
		cmpr = Pop(); if ( Intr ) return;
		eax = Pop(); if ( Intr ) return;
		ebx = Pop(); if ( Intr ) return;
		ecx = Pop(); if ( Intr ) return;
		edx = Pop(); if ( Intr ) return;
		ebp = Pop(); if ( Intr ) return;
		Pop(); if ( Intr ) return; // ESP is not restored
		esi = Pop(); if ( Intr ) return;
		edi = Pop(); if ( Intr ) return;
		cs = Pop(); if ( Intr ) return;
		Pop(); if ( Intr ) return; // SS neither
		ds = Pop(); if ( Intr ) return;
		fs = Pop(); if ( Intr ) return;
		gs = Pop(); if ( Intr ) return;
		es = Pop(); if ( Intr ) return;
		ks = Pop(); if ( Intr ) return;
		ls = Pop(); if ( Intr ) return;
		R[CMPR] = cmpr; R[EAX] = eax; R[EBX] = ebx; R[ECX] = ecx; R[EDX] = edx; R[EBP] = ebp; R[ESI] = esi; R[EDI] = edi;
		R[DS] = ds; R[FS] = fs; R[GS] = gs; R[ES] = es; R[KS] = ks; R[LS] = ls;
		Jump( ip, cs );
	}
}
