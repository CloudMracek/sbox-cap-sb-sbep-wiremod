using System;
using System.Collections.Generic;
using System.Text;
using Wire;

namespace Wire.Zvm;

/// <summary>A draw or sound instruction a ZGPU/ZSPU program executed. Op is the mnemonic; Args are the operand values (pointers stay pointers) unless noted.</summary>
public sealed record ZvmCommand( string Op, double[] Args, string? Text = null );

/// <summary>Shared pieces of the ZGPU and ZSPU: the chip's RAM is the device memory; registers reset without clearing it.</summary>
public abstract class ZvmChipMachine : ZvmMachine
{
	public const int CellReset = 65534, CellClk = 65535, CellFrequency = 65527;

	protected ZvmChipMachine( int type, int ramSize )
	{
		CpuType = type;
		RAMSize = ramSize;
		ROMSize = 0;
		Reset();
	}

	public override void Reset()
	{
		var keep = Memory;
		var copy = new double[keep.Length];
		Array.Copy( keep, copy, keep.Length );
		base.Reset();
		if ( Memory.Length == copy.Length ) Array.Copy( copy, Memory, copy.Length );
	}

	public string ReadString( double address )
	{
		var sb = new StringBuilder();
		for ( int i = 0; i < 8192; i++ )
		{
			var v = ReadCell( address + i );
			if ( v == null || v.Value == 0 ) break;
			sb.Append( (char)(int)v.Value );
		}
		return sb.ToString();
	}

	public bool ShutDown;
	public override void SignalShutdown() => ShutDown = true;
	protected override void ResetExtra() => ShutDown = false;
}

/// <summary>
/// ZGPU: executes a program each frame from the entry point until DEXIT and records the draw commands (Frame).
/// Rasterisation itself is left to the host; the vertex/3D pipeline opcodes are recorded generically, not rendered.
/// </summary>
public sealed class GpuMachine : ZvmChipMachine
{
	public List<ZvmCommand> Frame = new();
	public bool FrameDone;
	public double EntryPoint, FrameDt = 1.0 / 30;
	public double ScreenWidth = 512, ScreenHeight = 512;

	public GpuMachine( int ramSize ) : base( 1, ramSize ) { }

	protected override void Execute( int op )
	{
		if ( op < 200 || op > 309 ) { base.Execute( op ); return; }
		ZvmOpcodes.TryByCode( op, out var info );
		double a, b;
		switch ( op )
		{
			case 201: FrameDone = true; return;
			case 232: ScreenWidth = Rd( 1 ); ScreenHeight = Rd( 2 ); Add( "DSCRSIZE", ScreenWidth, ScreenHeight ); return;
			case 243: EntryPoint = Rd( 2 ); return;
			case 274: Wr( 1, FrameDt ); return;
			case 294: Wr( 1, Rd( 2 ) * FrameDt ); return;
			case 202: Add( "DCLR" ); return;
			case 214: Frame.Add( new( "DCLRSCR", ReadVec( Rd( 1 ), 4 ) ) ); return;
			case 215: Frame.Add( new( "DCOLOR", ReadVec( Rd( 1 ), 4 ) ) ); return;
			case 217: Add( "DSETFONT", Math.Max( 0, Math.Min( 7, Math.Floor( Rd( 1 ) ) ) ) ); return;
			case 218: case 277: Add( info.Mnemonic, Rd( 1 ) ); return;
			case 219: Frame.Add( new( "DMOVE", ReadVec( Rd( 1 ), 2 ) ) ); return;
			case 220:
				{
					a = Rd( 1 ); b = Math.Floor( Rd( 2 ) );
					var pts = new List<double>();
					for ( int i = 0; i < b && i < 4096; i++ ) pts.AddRange( ReadVec( a + i * 2, 2 ) );
					Frame.Add( new( "DVXPOLY", pts.ToArray() ) ); return;
				}
			case 225: case 227: case 228: case 229: case 234:
				{
					var p1 = ReadVec( Rd( 1 ), 2 ); var p2 = ReadVec( Rd( 2 ), 2 );
					Frame.Add( new( info.Mnemonic, new[] { p1[0], p1[1], p2[0], p2[1] } ) ); return;
				}
			case 226:
				{
					var p1 = ReadVec( Rd( 1 ), 2 );
					Frame.Add( new( "DCIRCLE", new[] { p1[0], p1[1], Rd( 2 ) } ) ); return;
				}
			case 238:
				{
					var p1 = ReadVec( Rd( 1 ), 2 ); var c = ReadVec( Rd( 2 ), 4 );
					Frame.Add( new( "DPIXEL", new[] { p1[0], p1[1], c[0], c[1], c[2], c[3] } ) ); return;
				}
			case 240:
				{
					var p1 = ReadVec( Rd( 1 ), 2 );
					Frame.Add( new( "DWRITE", new[] { p1[0], p1[1] }, ReadString( Rd( 2 ) ) ) ); return;
				}
			case 241: case 247:
				{
					var p1 = ReadVec( Rd( 1 ), 2 );
					Frame.Add( new( info.Mnemonic, new[] { p1[0], p1[1], op == 241 ? Math.Floor( Rd( 2 ) ) : Rd( 2 ) } ) ); return;
				}
			case 242:
				{
					var p1 = ReadVec( Rd( 1 ), 2 );
					Frame.Add( new( "DWRITEF", new[] { p1[0], p1[1], Rd( 2 ) } ) ); return;
				}
		}
		if ( info.Mnemonic == null ) return; // an undefined opcode of the range: no-op
		var args = new double[info.Operands];
		if ( info.Operands > 0 ) args[0] = Rd( 1 );
		if ( info.Operands > 1 ) args[1] = Rd( 2 );
		Frame.Add( new( info.Mnemonic, args ) );
	}

	void Add( string op, params double[] args ) => Frame.Add( new( op, args ) );

	public void RunFrame( int cycles )
	{
		Frame = new List<ZvmCommand>();
		FrameDone = false;
		R[IP] = EntryPoint;
		R[INTR] = 0;
		while ( cycles > 0 && !FrameDone && !ShutDown )
		{
			double before = R[TMR];
			Step();
			cycles -= (int)Math.Max( 1, R[TMR] - before );
		}
	}
}

/// <summary>One ZSPU sound channel.</summary>
public sealed class SpuChannel
{
	public IGameSound? Sound;
	public int Wave = -1;
	public double Volume = 1, Pitch = 1, LoopMode;
	public double[] Adsr = { 0, 0, 1, 0 };
	public int AdsrStage;
	public bool Playing;
}

/// <summary>
/// ZSPU: an asynchronous program that drives 32 sound channels. Channel commands are applied to host sounds created
/// through <see cref="SoundFactory"/> and logged; the ADSR envelope and LFO modulation are stored but not synthesised.
/// </summary>
public sealed class SpuMachine : ZvmChipMachine
{
	public const int MaxChannels = 32;
	public readonly SpuChannel[] Channels = new SpuChannel[MaxChannels];
	public readonly Dictionary<int, string> Waves = new();
	public readonly List<ZvmCommand> Log = new();
	public Func<string, IGameSound?>? SoundFactory;

	public SpuMachine( int ramSize ) : base( 2, ramSize ) { for ( int i = 0; i < MaxChannels; i++ ) Channels[i] = new SpuChannel(); }

	protected override void ResetExtra()
	{
		base.ResetExtra();
		if ( Channels[0] == null ) return; // the base constructor resets before the channels exist
		foreach ( var c in Channels ) { c.Sound?.Stop(); c.Sound = null; c.Wave = -1; c.Volume = 1; c.Pitch = 1; c.LoopMode = 0; c.AdsrStage = 0; c.Playing = false; }
		Waves.Clear();
	}

	SpuChannel? Chan( double x )
	{
		int c = (int)Math.Floor( x );
		return c >= 0 && c < MaxChannels ? Channels[c] : null;
	}

	protected override void Execute( int op )
	{
		if ( op < 320 || op > 339 ) { base.Execute( op ); return; }
		SpuChannel? ch;
		switch ( op )
		{
			case 320:
				{
					double x = Math.Floor( Rd( 1 ) );
					Log.Add( new( "CHRESET", new[] { x } ) );
					for ( int i = 0; i < MaxChannels; i++ )
						if ( x == -1 || x == i ) { var c = Channels[i]; c.Sound?.Stop(); c.Sound = null; c.Wave = -1; c.Playing = false; c.AdsrStage = 0; c.Volume = 1; c.Pitch = 1; }
					return;
				}
			case 321:
				ch = Chan( Rd( 1 ) );
				Log.Add( new( "CHSTART", new[] { Math.Floor( Rd( 1 ) ) } ) );
				if ( ch?.Sound != null ) { ch.Sound.ChangeVolume( ch.Volume, 0 ); ch.Sound.ChangePitch( Math.Max( 0, Math.Min( 255, ch.Pitch * 100 ) ), 0 ); ch.Sound.Play(); ch.Playing = true; ch.AdsrStage = 1; }
				return;
			case 322:
				ch = Chan( Rd( 1 ) );
				Log.Add( new( "CHSTOP", new[] { Math.Floor( Rd( 1 ) ) } ) );
				if ( ch != null ) { ch.Sound?.Stop(); ch.Playing = false; ch.AdsrStage = 0; }
				return;
			case 323: case 324:
				ch = Chan( Rd( 1 ) );
				Log.Add( new( op == 323 ? "CHTRIGGER" : "CHRELEASE", new[] { Math.Floor( Rd( 1 ) ) } ) );
				if ( ch != null ) ch.AdsrStage = op == 323 ? 1 : 4;
				return;
			case 330:
				{
					int wave = (int)Math.Floor( Rd( 1 ) );
					var name = ReadString( Rd( 2 ) );
					Log.Add( new( "WSET", new double[] { wave }, name ) );
					if ( wave >= 0 && wave < 8192 ) Waves[wave] = name;
					return;
				}
			case 331:
				{
					ch = Chan( Rd( 1 ) );
					int wave = (int)Math.Floor( Rd( 2 ) );
					Log.Add( new( "CHWAVE", new[] { Math.Floor( Rd( 1 ) ), (double)wave } ) );
					if ( ch != null && Waves.TryGetValue( wave, out var path ) )
					{
						ch.Sound?.Stop();
						ch.Wave = wave;
						ch.Sound = SoundFactory?.Invoke( path );
						ch.Playing = false;
					}
					return;
				}
			case 332:
				ch = Chan( Rd( 1 ) ); Log.Add( new( "CHLOOP", new[] { Math.Floor( Rd( 1 ) ), Rd( 2 ) } ) );
				if ( ch != null ) ch.LoopMode = Rd( 2 );
				return;
			case 333:
				{
					ch = Chan( Rd( 1 ) ); double x = Math.Max( 0, Math.Min( 1, Rd( 2 ) ));
					Log.Add( new( "CHVOLUME", new[] { Math.Floor( Rd( 1 ) ), x } ) );
					if ( ch != null ) { ch.Volume = x; ch.Sound?.ChangeVolume( x, 0 ); }
					return;
				}
			case 334:
				{
					ch = Chan( Rd( 1 ) ); double x = Rd( 2 );
					Log.Add( new( "CHPITCH", new[] { Math.Floor( Rd( 1 ) ), x } ) );
					if ( ch != null ) { ch.Pitch = x; ch.Sound?.ChangePitch( Math.Max( 0, Math.Min( 255, x * 100 ) ), 0 ); }
					return;
				}
			case 338:
				ch = Chan( Rd( 1 ) );
				{
					var v = ReadVec( Rd( 2 ), 4 );
					Log.Add( new( "CHADSR", new[] { Math.Floor( Rd( 1 ) ), v[0], v[1], v[2], v[3] } ) );
					if ( ch != null ) ch.Adsr = v;
				}
				return;
			case 339: Wr( 1, 0 ); return; // WLEN: sound length is not known to the host
			default: return; // CHMODT/A/F and reserved: no-ops, as in the original
		}
	}

	public void Run( int cycles )
	{
		R[INTR] = 0;
		while ( cycles > 0 && !ShutDown )
		{
			double before = R[TMR];
			Step();
			cycles -= (int)Math.Max( 1, R[TMR] - before );
		}
	}
}
