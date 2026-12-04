using System;
using System.Collections.Generic;

namespace Wire;

/// <summary>
/// util.Compress / util.Decompress: Source's LZMA container (id "LZMA", actual size, lzma size, 5 property bytes, then the raw
/// range-coded stream without an end marker). The decoder reads any lc/lp/pb; the encoder writes lc=3 lp=0 pb=2 with a hash-chain
/// match finder (no repeat matches), which every LZMA decoder reads.
/// </summary>
public static class Lzma
{
	const int NumStates = 12, PosStatesMax = 16, EndPosModelIndex = 14, NumFullDistances = 128, NumAlignBits = 4, MatchMinLen = 2, MatchMaxLen = 273;
	const int HeaderSize = 17;

	// ---- shared model ----

	sealed class LenModel
	{
		public readonly ushort[] Choice = New( 2 );
		public readonly ushort[][] Low = new ushort[PosStatesMax][], Mid = new ushort[PosStatesMax][];
		public readonly ushort[] High = new ushort[256];

		public LenModel()
		{
			for ( int i = 0; i < PosStatesMax; i++ ) { Low[i] = New( 8 ); Mid[i] = New( 8 ); }
			Array.Fill( High, (ushort)1024 );
		}
	}

	static ushort[] New( int n ) { var a = new ushort[n]; Array.Fill( a, (ushort)1024 ); return a; }

	sealed class Model
	{
		public readonly int Lc, Lp, Pb;
		public readonly ushort[] Literal;
		public readonly ushort[] IsMatch = New( NumStates << 4 ), IsRep = New( NumStates ), IsRepG0 = New( NumStates ), IsRepG1 = New( NumStates ),
			IsRepG2 = New( NumStates ), IsRep0Long = New( NumStates << 4 );
		public readonly ushort[][] PosSlot = new ushort[4][];
		public readonly ushort[] PosDecoders = New( 1 + NumFullDistances - EndPosModelIndex ), Align = New( 1 << NumAlignBits );
		public readonly LenModel Len = new(), RepLen = new();

		public Model( int lc, int lp, int pb )
		{
			Lc = lc; Lp = lp; Pb = pb;
			Literal = New( 0x300 << (lc + lp) );
			for ( int i = 0; i < 4; i++ ) PosSlot[i] = New( 64 );
		}
	}

	// ---- decoder ----

	sealed class RangeDecoder
	{
		readonly byte[] buf; int pos; uint range = 0xFFFFFFFF, code;

		public RangeDecoder( byte[] b, int start )
		{
			buf = b; pos = start;
			if ( Next() != 0 ) throw new FormatException();
			for ( int i = 0; i < 4; i++ ) code = (code << 8) | Next();
			if ( code == range ) throw new FormatException();
		}

		byte Next() => pos < buf.Length ? buf[pos++] : throw new FormatException();

		void Normalize() { if ( range < (1u << 24) ) { range <<= 8; code = (code << 8) | Next(); } }

		public uint Direct( int n )
		{
			uint res = 0;
			do
			{
				range >>= 1; code -= range;
				uint t = 0 - (code >> 31);
				code += range & t;
				if ( code == range ) throw new FormatException();
				Normalize();
				res = (res << 1) + t + 1;
			} while ( --n != 0 );
			return res;
		}

		public int Bit( ushort[] probs, int i )
		{
			uint v = probs[i], bound = (range >> 11) * v;
			int sym;
			if ( code < bound ) { v += (2048 - v) >> 5; range = bound; sym = 0; }
			else { v -= v >> 5; code -= bound; range -= bound; sym = 1; }
			probs[i] = (ushort)v;
			Normalize();
			return sym;
		}

		public int Tree( ushort[] probs, int offset, int bits )
		{
			int m = 1;
			for ( int i = 0; i < bits; i++ ) m = (m << 1) + Bit( probs, offset + m );
			return m - (1 << bits);
		}

		public int TreeReverse( ushort[] probs, int offset, int bits )
		{
			int m = 1, sym = 0;
			for ( int i = 0; i < bits; i++ ) { int b = Bit( probs, offset + m ); m = (m << 1) + b; sym |= b << i; }
			return sym;
		}
	}

	/// <summary>Decompresses a Source LZMA container, or returns null when it is not a valid one.</summary>
	public static byte[]? Decompress( byte[] data )
	{
		try { return DecompressChecked( data ); }
		catch ( FormatException ) { return null; }
	}

	/// <summary>
	/// Decompresses an LZMA "alone" stream (5 property bytes, an 8 byte size, the range coded stream: what the util.Compress of GMod makes and the
	/// arthur_mantle cl_data.lua holds), or returns null when it is not a valid one.
	/// </summary>
	public static byte[]? DecompressAlone( byte[] data )
	{
		try
		{
			if ( data.Length < 13 ) return null;
			int d = data[0];
			if ( d >= 9 * 5 * 5 ) return null;
			int lc = d % 9; d /= 9; int lp = d % 5, pb = d / 5;
			var size = BitConverter.ToUInt64( data, 5 );
			if ( size > 1 << 28 ) return null;
			return Raw( data, 13, (int)size, lc, lp, pb );
		}
		catch ( Exception e ) when ( e is FormatException or IndexOutOfRangeException or ArgumentException or InvalidOperationException ) { return null; }
	}

	static byte[] DecompressChecked( byte[] data )
	{
		if ( data.Length < HeaderSize || data[0] != 'L' || data[1] != 'Z' || data[2] != 'M' || data[3] != 'A' ) throw new FormatException();
		uint actual = BitConverter.ToUInt32( data, 4 );
		uint lzmaSize = BitConverter.ToUInt32( data, 8 );
		if ( lzmaSize > data.Length - HeaderSize ) throw new FormatException();
		int d = data[12];
		if ( d >= 9 * 5 * 5 ) throw new FormatException();
		int lc = d % 9; d /= 9; int lp = d % 5, pb = d / 5;
		if ( actual > 1 << 28 ) throw new FormatException();
		return Raw( data, HeaderSize, (int)actual, lc, lp, pb );
	}

	static byte[] Raw( byte[] src, int start, int size, int lc, int lp, int pb )
	{
		var m = new Model( lc, lp, pb );
		var rc = new RangeDecoder( src, start );
		var outp = new byte[size];
		int pos = 0, state = 0, rep0 = 0, rep1 = 0, rep2 = 0, rep3 = 0;
		int pbMask = (1 << pb) - 1, lpMask = (1 << lp) - 1;

		int DecLen( LenModel l, int posState )
		{
			if ( rc.Bit( l.Choice, 0 ) == 0 ) return rc.Tree( l.Low[posState], 0, 3 );
			if ( rc.Bit( l.Choice, 1 ) == 0 ) return 8 + rc.Tree( l.Mid[posState], 0, 3 );
			return 16 + rc.Tree( l.High, 0, 8 );
		}

		while ( pos < size )
		{
			int posState = pos & pbMask;
			if ( rc.Bit( m.IsMatch, (state << 4) + posState ) == 0 )
			{
				int prev = pos > 0 ? outp[pos - 1] : 0;
				int off = 0x300 * (((pos & lpMask) << lc) + (prev >> (8 - lc)));
				int sym = 1;
				if ( state >= 7 )
				{
					if ( rep0 + 1 > pos ) throw new FormatException();
					int mb = outp[pos - rep0 - 1];
					do
					{
						int matchBit = (mb >> 7) & 1; mb <<= 1;
						int bit = rc.Bit( m.Literal, off + ((1 + matchBit) << 8) + sym );
						sym = (sym << 1) | bit;
						if ( matchBit != bit ) break;
					} while ( sym < 0x100 );
				}
				while ( sym < 0x100 ) sym = (sym << 1) | rc.Bit( m.Literal, off + sym );
				outp[pos++] = (byte)sym;
				state = state < 4 ? 0 : state < 10 ? state - 3 : state - 6;
				continue;
			}

			int len;
			if ( rc.Bit( m.IsRep, state ) != 0 )
			{
				if ( pos == 0 ) throw new FormatException();
				if ( rc.Bit( m.IsRepG0, state ) == 0 )
				{
					if ( rc.Bit( m.IsRep0Long, (state << 4) + posState ) == 0 )
					{
						state = state < 7 ? 9 : 11;
						if ( rep0 + 1 > pos ) throw new FormatException();
						outp[pos] = outp[pos - rep0 - 1]; pos++;
						continue;
					}
				}
				else
				{
					int dist;
					if ( rc.Bit( m.IsRepG1, state ) == 0 ) dist = rep1;
					else
					{
						if ( rc.Bit( m.IsRepG2, state ) == 0 ) dist = rep2;
						else { dist = rep3; rep3 = rep2; }
						rep2 = rep1;
					}
					rep1 = rep0; rep0 = dist;
				}
				len = DecLen( m.RepLen, posState );
				state = state < 7 ? 8 : 11;
			}
			else
			{
				rep3 = rep2; rep2 = rep1; rep1 = rep0;
				len = DecLen( m.Len, posState );
				state = state < 7 ? 7 : 10;
				int lenState = Math.Min( len, 3 );
				int slot = rc.Tree( m.PosSlot[lenState], 0, 6 );
				if ( slot < 4 ) rep0 = slot;
				else
				{
					int numDirect = (slot >> 1) - 1;
					int dist = (2 | (slot & 1)) << numDirect;
					if ( slot < EndPosModelIndex ) dist += rc.TreeReverse( m.PosDecoders, dist - slot, numDirect );
					else
					{
						dist += (int)(rc.Direct( numDirect - NumAlignBits ) << NumAlignBits);
						dist += rc.TreeReverse( m.Align, 0, NumAlignBits );
					}
					rep0 = dist;
					if ( rep0 == -1 ) break;
				}
			}

			len += MatchMinLen;
			if ( rep0 + 1 > pos ) throw new FormatException();
			if ( len > size - pos ) throw new FormatException();
			for ( int i = 0; i < len; i++ ) { outp[pos] = outp[pos - rep0 - 1]; pos++; }
		}
		return outp;
	}

	// ---- encoder ----

	sealed class RangeEncoder
	{
		public readonly List<byte> Out = new();
		ulong low; uint range = 0xFFFFFFFF; byte cache; long cacheSize = 1;

		void ShiftLow()
		{
			if ( (uint)low < 0xFF000000u || (low >> 32) != 0 )
			{
				byte temp = cache;
				do { Out.Add( (byte)(temp + (byte)(low >> 32)) ); temp = 0xFF; } while ( --cacheSize != 0 );
				cache = (byte)(low >> 24);
			}
			cacheSize++;
			low = (low & 0x00FFFFFF) << 8;
		}

		public void Bit( ushort[] probs, int i, int bit )
		{
			uint v = probs[i], bound = (range >> 11) * v;
			if ( bit == 0 ) { range = bound; v += (2048 - v) >> 5; }
			else { low += bound; range -= bound; v -= v >> 5; }
			probs[i] = (ushort)v;
			while ( range < (1u << 24) ) { range <<= 8; ShiftLow(); }
		}

		public void Direct( uint value, int bits )
		{
			for ( int i = bits - 1; i >= 0; i-- )
			{
				range >>= 1;
				if ( ((value >> i) & 1) != 0 ) low += range;
				while ( range < (1u << 24) ) { range <<= 8; ShiftLow(); }
			}
		}

		public void Tree( ushort[] probs, int offset, int bits, int sym )
		{
			int m = 1;
			for ( int i = bits - 1; i >= 0; i-- ) { int b = (sym >> i) & 1; Bit( probs, offset + m, b ); m = (m << 1) | b; }
		}

		public void TreeReverse( ushort[] probs, int offset, int bits, int sym )
		{
			int m = 1;
			for ( int i = 0; i < bits; i++ ) { int b = sym & 1; sym >>= 1; Bit( probs, offset + m, b ); m = (m << 1) | b; }
		}

		public void Flush() { for ( int i = 0; i < 5; i++ ) ShiftLow(); }
	}

	static void EncLen( RangeEncoder rc, LenModel l, int posState, int len )
	{
		var ch = l.Choice;
		if ( len < 8 ) { rc.Bit( ch, 0, 0 ); rc.Tree( l.Low[posState], 0, 3, len ); return; }
		rc.Bit( ch, 0, 1 );
		if ( len < 16 ) { rc.Bit( ch, 1, 0 ); rc.Tree( l.Mid[posState], 0, 3, len - 8 ); return; }
		rc.Bit( ch, 1, 1 );
		rc.Tree( l.High, 0, 8, len - 16 );
	}

	/// <summary>Compresses into Source's LZMA container.</summary>
	public static byte[] Compress( byte[] input )
	{
		const int lc = 3, lp = 0, pb = 2, dictSize = 1 << 16;
		var m = new Model( lc, lp, pb );
		var rc = new RangeEncoder();
		int n = input.Length, pos = 0, state = 0, rep0 = 0;
		var head = new Dictionary<int, int>();
		int pbMask = (1 << pb) - 1;

		int Hash( int p ) => input[p] | (input[p + 1] << 8) | (input[p + 2] << 16);

		while ( pos < n )
		{
			int posState = pos & pbMask;
			int bestLen = 0, bestDist = 0;
			if ( pos + 3 <= n && head.TryGetValue( Hash( pos ), out int cand ) && pos - cand <= dictSize )
			{
				int max = Math.Min( MatchMaxLen, n - pos ), l = 0;
				while ( l < max && input[cand + l] == input[pos + l] ) l++;
				if ( l >= 3 ) { bestLen = l; bestDist = pos - cand - 1; }
			}

			int adv = bestLen > 0 ? bestLen : 1;
			if ( bestLen == 0 )
			{
				rc.Bit( m.IsMatch, (state << 4) + posState, 0 );
				int prev = pos > 0 ? input[pos - 1] : 0;
				int off = 0x300 * (((pos & 0) << lc) + (prev >> (8 - lc)));
				int b = input[pos], sym = 1;
				bool matched = state >= 7;
				int mb = matched ? input[pos - rep0 - 1] : 0;
				for ( int i = 7; i >= 0; i-- )
				{
					int bit = (b >> i) & 1;
					if ( matched )
					{
						int matchBit = (mb >> i) & 1;
						rc.Bit( m.Literal, off + ((1 + matchBit) << 8) + sym, bit );
						if ( matchBit != bit ) matched = false;
					}
					else rc.Bit( m.Literal, off + sym, bit );
					sym = (sym << 1) | bit;
				}
				state = state < 4 ? 0 : state < 10 ? state - 3 : state - 6;
			}
			else
			{
				rc.Bit( m.IsMatch, (state << 4) + posState, 1 );
				rc.Bit( m.IsRep, state, 0 );
				EncLen( rc, m.Len, posState, bestLen - MatchMinLen );
				int lenState = Math.Min( bestLen - MatchMinLen, 3 );
				int dist = bestDist, slot;
				if ( dist < 4 ) slot = dist;
				else { int nb = 31 - System.Numerics.BitOperations.LeadingZeroCount( (uint)dist ); slot = (nb << 1) | ((dist >> (nb - 1)) & 1); }
				rc.Tree( m.PosSlot[lenState], 0, 6, slot );
				if ( slot >= 4 )
				{
					int footer = (slot >> 1) - 1;
					int baseDist = (2 | (slot & 1)) << footer;
					int reduced = dist - baseDist;
					if ( slot < EndPosModelIndex ) rc.TreeReverse( m.PosDecoders, baseDist - slot, footer, reduced );
					else
					{
						rc.Direct( (uint)(reduced >> NumAlignBits), footer - NumAlignBits );
						rc.TreeReverse( m.Align, 0, NumAlignBits, reduced & ((1 << NumAlignBits) - 1) );
					}
				}
				rep0 = dist;
				state = state < 7 ? 7 : 10;
			}

			for ( int i = 0; i < adv; i++ ) { if ( pos + 3 <= n ) head[Hash( pos )] = pos; pos++; }
		}
		rc.Flush();

		var body = rc.Out;
		var res = new byte[HeaderSize + body.Count];
		res[0] = (byte)'L'; res[1] = (byte)'Z'; res[2] = (byte)'M'; res[3] = (byte)'A';
		BitConverter.TryWriteBytes( new Span<byte>( res, 4, 4 ), (uint)n );
		BitConverter.TryWriteBytes( new Span<byte>( res, 8, 4 ), (uint)body.Count );
		res[12] = (byte)(lc + 9 * (lp + 5 * pb));
		BitConverter.TryWriteBytes( new Span<byte>( res, 13, 4 ), (uint)dictSize );
		body.CopyTo( res, HeaderSize );
		return res;
	}
}
