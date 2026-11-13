using System;

namespace Wire.Zvm;

/// <summary>
/// The Zyelios virtual machine (ZVM) shared by ZCPU, ZGPU and ZSPU: registers, memory, ports, interrupts, timers and the CPU
/// instruction set. The Lua original compiles blocks of 24 instructions into Lua source and runs them with CompileString;
/// that is not allowed in S&amp;box, so this is a plain decode-and-execute interpreter, one instruction per <see cref="Step"/>.
/// Not ported: paging (PCAP/MF page flags, remap, trap, override, runlevels) and the privileged-request interrupt,
/// the quota-overrun resume of long block operations and the hardware debugger registers - they are stored but have no effect.
/// </summary>
public partial class ZvmMachine
{
	// ---- internal register indices (ZVM.InternalRegister) ----
	public const int IP = 0, EAX = 1, EBX = 2, ECX = 3, EDX = 4, ESI = 5, EDI = 6, ESP = 7, EBP = 8, ESZ = 9;
	public const int CS = 16, SS = 17, DS = 18, ES = 19, GS = 20, FS = 21, KS = 22, LS = 23;
	public const int IDTR = 24, CMPR = 25, XEIP = 26, LADD = 27, LINT = 28, TMR = 29, TIMER = 30, CPAGE = 31;
	public const int IFLAG = 32, PF = 33, EF = 34, NIF = 35, MF = 36, PTBL = 37, PTBE = 38, PCAP = 39, RQCAP = 40, PPAGE = 41, MEMRQ = 42;
	public const int RAMSIZE = 43, EXTERNAL = 44, BUSLOCK = 45, IDLE = 46, INTR = 47, SERIALNO = 48, CODEBYTES = 49;
	public const int BPREC = 50, IPREC = 51, NIDT = 52, BLOCKSTART = 53, BLOCKSIZE = 54, VMODE = 55, XTRL = 56, HALTPORT = 57;
	public const int HWDEBUG = 58, DBGSTATE = 59, DBGADDR = 60, CRL = 61, TIMERDT = 62, MEMADDR = 63;
	public const int TIMERMODE = 64, TIMERRATE = 65, TIMERPREVTIME = 66, TIMERADDRESS = 67, TIMERPREVMODE = 68;
	public const int LASTQUO = 69, QUOFLAG = 70, PREQOP1 = 71, PREQOP2 = 72, PREQRETURN = 73, PREQHANDLED = 74;
	public const int R0 = 96;

	/// <summary>The register file, addressed by the indices above (CPUGET/CPUSET use the same numbers).</summary>
	public readonly double[] R = new double[128];

	public double[] Memory = Array.Empty<double>();
	public double[] ROM = Array.Empty<double>();
	int ramSize = 65536, romSize = 65536;
	public int RAMSize { get => ramSize; set { ramSize = Math.Max( 0, value ); R[RAMSIZE] = ramSize; } }
	public int ROMSize { get => romSize; set => romSize = Math.Max( 0, value ); }

	public double CpuVersion = 1000;
	/// <summary>0: ZCPU, 1: ZGPU, 2: ZSPU</summary>
	public int CpuType;
	public double SerialNo { get => R[SERIALNO]; set => R[SERIALNO] = value; }

	public double MemoryReadCycles = 5, MemoryWriteCycles = 5, ExternalReadCycles = 15, ExternalWriteCycles = 15;

	/// <summary>Interrupts raised since the last <see cref="Reset"/> as (number, parameter); newest last. For tests and diagnostics.</summary>
	public readonly System.Collections.Generic.List<(int No, double Param)> InterruptLog = new();
	public bool LogInterrupts;

	// Convenience views
	public double this[int reg] { get => R[reg]; set => R[reg] = value; }
	public bool Idle { get => R[IDLE] != 0; set => R[IDLE] = value ? 1 : 0; }

	readonly Random rng = new( 1234 );

	public ZvmMachine()
	{
		RAMSize = 65536;
		ROMSize = 65536;
		Reset();
	}

	// ---- host hooks ----
	/// <summary>Error output changed (SignalError); the entity wires this to its Error output.</summary>
	public virtual void SignalError( double errorCode ) { }
	/// <summary>The machine shut itself down (an interrupt it cannot handle, or STOP).</summary>
	public virtual void SignalShutdown() { }

	/// <summary>Read from beyond the internal RAM (address &gt;= 0: memory bus; address &lt; 0: IO bus at -address-1).</summary>
	public virtual double? ExternalRead( double address )
	{
		if ( address >= 0 ) { Interrupt( 7, address ); return null; }
		return 0;
	}

	public virtual bool ExternalWrite( double address, double value )
	{
		if ( address >= 0 ) { Interrupt( 7, address ); return false; }
		return true;
	}

	public virtual void WritePort( double port, double value ) => WriteCell( -port - 1, value );
	public virtual double? ReadPort( double port ) => ReadCell( -port - 1 );

	// ---- reset ----
	public virtual void Reset()
	{
		Array.Clear( R, 0, R.Length );
		double serial = R[SERIALNO];
		R[RAMSIZE] = ramSize;
		R[ESP] = Math.Max( 0, ramSize - 1 );
		R[ESZ] = Math.Max( 0, ramSize - 1 );
		R[NIDT] = 256;
		R[IFLAG] = 1;
		R[NIF] = double.NaN;
		R[BPREC] = 48;
		R[IPREC] = 48;
		R[VMODE] = 2;
		R[TIMERADDRESS] = 32;
		R[XTRL] = 1;
		if ( Memory.Length != ramSize ) Memory = new double[ramSize]; else Array.Clear( Memory, 0, Memory.Length );
		if ( ROM.Length != romSize ) { var n = new double[romSize]; Array.Copy( ROM, n, Math.Min( ROM.Length, romSize ) ); ROM = n; }
		InterruptLog.Clear();
		R[INTR] = 1;
		// Restore ROM to memory
		for ( int a = 0; a < Math.Min( romSize, ramSize ); a++ ) if ( ROM[a] != 0 ) Memory[a] = ROM[a];
		R[INTR] = 0;
		R[SERIALNO] = serial;
		ResetExtra();
	}

	/// <summary>Hook for the GPU/SPU variants to clear their own state on Reset.</summary>
	protected virtual void ResetExtra() { }

	// ---- memory ----
	static bool IsValidAddress( double n ) => !double.IsNaN( n ) && Math.Floor( n ) == n && n >= -140737488355327 && n <= 140737488355328;

	/// <summary>VM:ReadCell. Null is nil (bus locked, invalid address, failed external read).</summary>
	public double? ReadCell( double address )
	{
		if ( R[BUSLOCK] == 1 ) return null;
		R[TMR] += MemoryReadCycles;
		if ( !IsValidAddress( address ) ) { Interrupt( 15, address ); return null; }
		if ( address >= 0 && address < ramSize ) return Memory[(int)address];
		R[TMR] += ExternalReadCycles;
		return ExternalRead( address );
	}

	/// <summary>VM:WriteCell</summary>
	public bool WriteCell( double address, double value )
	{
		if ( R[BUSLOCK] == 1 ) return false;
		R[TMR] += MemoryWriteCycles;
		if ( !IsValidAddress( address ) ) { Interrupt( 15, address ); return false; }
		if ( address >= 0 && address < ramSize ) { Memory[(int)address] = value; return true; }
		R[TMR] += ExternalWriteCycles;
		return ExternalWrite( address, value );
	}

	public bool Push( double value )
	{
		if ( R[BUSLOCK] == 1 ) return false;
		WriteCell( R[ESP] + R[SS], value );
		R[ESP] -= 1;
		if ( R[ESP] < 0 )
		{
			R[ESP] = 0;
			Interrupt( 6, R[ESP] );
			return false;
		}
		return true;
	}

	public double Pop()
	{
		if ( R[BUSLOCK] == 1 ) return 0;
		R[ESP] += 1;
		if ( R[ESP] > R[ESZ] )
		{
			R[ESP] = R[ESZ];
			Interrupt( 6, R[ESP] );
			return 0;
		}
		var v = ReadCell( R[ESP] + R[SS] );
		if ( v.HasValue ) return v.Value;
		Interrupt( 6, R[ESP] );
		return 0;
	}

	public void WriteToStack( double index, double value )
	{
		if ( R[BUSLOCK] == 1 ) return;
		if ( index > R[ESZ] || index < 0 ) { Interrupt( 6, index ); return; }
		WriteCell( R[SS] + index, value );
	}

	public double ReadFromStack( double index )
	{
		if ( R[BUSLOCK] == 1 ) return 0;
		if ( index > R[ESZ] || index < 0 ) { Interrupt( 6, index ); return 0; }
		var v = ReadCell( R[SS] + index );
		if ( v.HasValue ) return v.Value;
		Interrupt( 6, index );
		return 0;
	}

	public void Jump( double newIP, double? newCS = null )
	{
		R[IP] = newIP;
		if ( newCS.HasValue ) R[CS] = newCS.Value;
	}

	/// <summary>Writes a block of words into memory without cycle accounting or interrupts (loading a program).</summary>
	public void Load( int address, params double[] words )
	{
		for ( int i = 0; i < words.Length; i++ ) if ( address + i >= 0 && address + i < ramSize ) Memory[address + i] = words[i];
	}

	// ---- interrupts ----
	public static double MakeErrorCode( double code, double param )
		=> code + param * Math.Pow( 10, Math.Floor( -Math.Log10( Math.Abs( param ) + 1e-12 ) - 1 ) );

	public void ExternalInterrupt( double interruptNo )
	{
		if ( R[IFLAG] == 1
			&& Push( R[LS] ) && Push( R[KS] ) && Push( R[ES] ) && Push( R[GS] ) && Push( R[FS] ) && Push( R[DS] ) && Push( R[SS] ) && Push( R[CS] )
			&& Push( R[EDI] ) && Push( R[ESI] ) && Push( R[ESP] ) && Push( R[EBP] ) && Push( R[EDX] ) && Push( R[ECX] ) && Push( R[EBX] ) && Push( R[EAX] )
			&& Push( R[CMPR] ) && Push( R[IP] ) )
			Interrupt( interruptNo, 0, true );
	}

	static bool Bit( double flags, int n ) => ((long)Math.Floor( flags ) >> n & 1) != 0;

	/// <summary>VM:Interrupt(no, parameter, isExternal, cascade)</summary>
	public void Interrupt( double interruptNo, double? parameter = null, bool isExternal = false, bool cascade = false )
	{
		if ( !cascade && R[INTR] == 1 ) return;
		R[INTR] = 1;
		R[LINT] = interruptNo;
		R[LADD] = parameter ?? R[XEIP];
		if ( LogInterrupts ) InterruptLog.Add( ((int)interruptNo, R[LADD]) );
		SignalError( MakeErrorCode( interruptNo, R[LADD] ) );
		if ( R[IFLAG] == 1 )
		{
			if ( R[EF] == 1 )
			{
				if ( interruptNo < 0 || interruptNo > 255 ) { if ( !cascade ) Interrupt( 13, 3, false, true ); return; }
				if ( interruptNo > R[NIDT] - 1 )
				{
					if ( interruptNo == 0 ) Reset();
					if ( interruptNo == 1 ) SignalShutdown();
					return;
				}
				double off = R[IDTR] + interruptNo * 4;
				R[BUSLOCK] = 0;
				R[IFLAG] = 0;
				R[INTR] = 0;
				double ip = ReadCell( off + 0 ) ?? 0, cs = ReadCell( off + 1 ) ?? 0, newPtb = ReadCell( off + 2 ) ?? 0, flags = ReadCell( off + 3 ) ?? 0;
				R[IFLAG] = 1;
				if ( R[INTR] == 1 ) { if ( !cascade ) Interrupt( 13, 2, false, true ); return; }
				R[INTR] = 1;
				R[BUSLOCK] = 1;
				if ( isExternal && !Bit( flags, 6 ) ) { if ( !cascade ) Interrupt( 13, 4, false, true ); return; }
				if ( Bit( flags, 5 ) )
				{
					R[BUSLOCK] = 0;
					if ( Bit( flags, 9 ) ) for ( int i = 31; i >= 0; i-- ) Push( R[R0 + i] );
					R[IFLAG] = 0;
					R[INTR] = 0;
					Push( R[IP] );
					Push( R[CS] );
					R[IFLAG] = 1;
					if ( R[INTR] == 1 ) { if ( !cascade ) Interrupt( 13, 6, false, true ); return; }
					R[INTR] = 1;
					R[IFLAG] = 0;
					R[INTR] = 0;
					if ( !Bit( flags, 4 ) ) Jump( ip, cs ); else Jump( ip );
					R[IFLAG] = 1;
					if ( R[INTR] == 1 ) { if ( !cascade ) Interrupt( 13, 7, false, true ); return; }
					R[INTR] = 1;
					if ( Bit( flags, 3 ) ) R[CMPR] = 1;
				}
				else
				{
					if ( interruptNo == 0 ) Reset();
					if ( interruptNo == 1 ) SignalShutdown();
					if ( Bit( flags, 3 ) ) R[CMPR] = 1;
				}
				if ( Bit( flags, 7 ) ) R[PTBL] = newPtb;
				else if ( Bit( flags, 8 ) ) R[PTBE] = newPtb;
			}
			else if ( R[PF] == 1 )
			{
				if ( interruptNo < 0 || interruptNo > 255 ) { if ( !cascade ) Interrupt( 13, 3, false, true ); return; }
				if ( ramSize < 512 ) { if ( !cascade ) Interrupt( 13, 5, false, true ); return; }
				double off = R[IDTR] + interruptNo * 2;
				if ( off > ramSize - 2 ) off = ramSize - 2;
				if ( off < 0 ) off = 0;
				double handler = Memory[(int)off];
				double hflags = Memory[(int)Math.Min( ramSize - 1, Math.Max( 0, handler + 1 ) )];
				if ( hflags == 32 || hflags == 96 )
				{
					R[BUSLOCK] = 0;
					R[IFLAG] = 0;
					R[INTR] = 0;
					if ( interruptNo == 4 || interruptNo == 7 || interruptNo == 9 || interruptNo == 10 ) Push( R[LADD] );
					if ( interruptNo == 4 || interruptNo == 31 ) Push( R[LINT] );
					if ( Push( R[IP] ) && Push( R[XEIP] ) ) Jump( handler );
					R[IFLAG] = 1;
					if ( R[INTR] == 1 ) { if ( !cascade ) Interrupt( 13, 6, false, true ); return; }
					R[INTR] = 1;
					R[CMPR] = 0;
					R[BUSLOCK] = 1;
				}
				else
				{
					if ( interruptNo == 1 ) SignalShutdown();
					R[CMPR] = 1;
				}
			}
			else
			{
				if ( interruptNo < 0 || interruptNo > 255 || interruptNo > R[NIDT] - 1 ) return;
				if ( interruptNo == 0 ) { Reset(); return; }
				if ( interruptNo != 31 ) SignalShutdown();
			}
		}
		R[BUSLOCK] = 0;
	}

	// ---- timer ----
	void TimerLogic()
	{
		if ( R[TIMERMODE] != R[TIMERPREVMODE] )
		{
			if ( R[TIMERMODE] == 1 ) R[TIMERPREVTIME] = R[TIMER];
			else if ( R[TIMERMODE] == 2 ) R[TIMERPREVTIME] = R[TMR];
			R[TIMERPREVMODE] = R[TIMERMODE];
		}
		if ( R[TIMERMODE] == 1 )
		{
			if ( R[TIMER] - R[TIMERPREVTIME] >= R[TIMERRATE] ) { ExternalInterrupt( Math.Floor( R[TIMERADDRESS] ) ); R[TIMERPREVTIME] = R[TIMER]; }
		}
		else if ( R[TIMERMODE] == 2 )
		{
			if ( R[TMR] - R[TIMERPREVTIME] >= R[TIMERRATE] ) { ExternalInterrupt( Math.Floor( R[TIMERADDRESS] ) ); R[TIMERPREVTIME] = R[TMR]; }
		}
	}

	public double CpuId( double index ) => index switch
	{
		0 => CpuVersion,
		1 => ramSize,
		2 => CpuType,
		3 => romSize,
		_ => 0,
	};

	// ---- integer emulation (IPREC) ----
	int Prec => (int)Math.Max( 1, Math.Min( 62, R[IPREC] ) );

	/// <summary>VM:IntegerToBinary as a two's complement bit pattern of IPREC bits.</summary>
	long ToBits( double n )
	{
		long v = (long)Math.Floor( double.IsNaN( n ) ? 0 : Math.Max( -9.2e18, Math.Min( 9.2e18, n ) ) );
		int p = Prec;
		return v & ((1L << p) - 1);
	}

	double FromBits( long bits )
	{
		int p = Prec;
		bits &= (1L << p) - 1;
		return (bits >> (p - 1) & 1) != 0 ? bits - (1L << p) : bits;
	}

	double Clamp32( double v )
	{
		// bit.* in LuaJIT works on signed 32-bit numbers; ClampBinaryToIPREC then masks to IPREC.
		int p = (int)R[IPREC];
		long bits = (long)(int)(uint)((long)Math.Floor( v ) & 0xFFFFFFFFL);
		long masked = bits & ((1L << Math.Min(p, 32)) - 1);
		if ( p < 32 && (masked & (1L << (p - 1))) != 0 ) return masked - (1L << p);
		return masked;
	}

	double BinOp( int which, double a, double b )
	{
		if ( R[IPREC] > 32 )
		{
			R[TMR] += 30;
			long x = ToBits( a ), y = ToBits( b );
			long r = which switch { 0 => x & y, 1 => x | y, 2 => x ^ y, _ => 0 };
			return FromBits( r );
		}
		long ia = (long)(int)(uint)((long)Math.Floor( a ) & 0xFFFFFFFFL), ib = (long)(int)(uint)((long)Math.Floor( b ) & 0xFFFFFFFFL);
		long ir = which switch { 0 => ia & ib, 1 => ia | ib, _ => ia ^ ib };
		return Clamp32( ir );
	}

	double Shift( bool left, double a, double cnt )
	{
		int c = (int)Math.Floor( cnt );
		if ( R[IPREC] > 32 )
		{
			R[TMR] += 30;
			if ( c < 0 || c >= Prec ) return left ? FromBits( 0 ) : 0;
			long x = ToBits( a );
			return FromBits( left ? x << c : x >> c );
		}
		long ia = (long)(int)(uint)((long)Math.Floor( a ) & 0xFFFFFFFFL);
		long r = left ? (c >= 0 && c < 32 ? (long)((uint)ia << c) : 0) : (c >= 0 && c < 32 ? (long)((uint)ia >> c) : 0);
		return Clamp32( r );
	}

	// ---- flat register access used by CPUGET/CPUSET ----
	static bool IsReadOnlyReg( int i ) => i is 26 or 31 or 41 or 43 or 48 or 49 or 62;
	static bool IsKnownReg( int i ) => (i >= 0 && i <= 9) || (i >= 16 && i <= 74) || (i >= 96 && i <= 127);

	protected double Rand() => rng.NextDouble();
}
