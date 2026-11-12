using System;
using System.Text;

namespace Wire.E2.Lib;

/// <summary>
/// util.CRC / util.MD5 / util.SHA1 / util.SHA256 over byte strings (one char per byte), written out by hand
/// (System.Security.Cryptography is not available in the sandbox). Digests are lowercase hex; CRC is the
/// unsigned CRC-32 in decimal.
/// </summary>
public static class Hashes
{
	static byte[] Bytes( string s )
	{
		var b = new byte[s.Length];
		for ( int i = 0; i < s.Length; i++ ) b[i] = (byte)s[i];
		return b;
	}

	static string Hex( byte[] d )
	{
		var sb = new StringBuilder( d.Length * 2 );
		foreach ( var x in d ) sb.Append( "0123456789abcdef"[x >> 4] ).Append( "0123456789abcdef"[x & 15] );
		return sb.ToString();
	}

	static uint[]? crcTable;

	public static uint Crc32( string s )
	{
		var table = crcTable;
		if ( table == null )
		{
			table = new uint[256];
			for ( uint n = 0; n < 256; n++ )
			{
				uint c = n;
				for ( int k = 0; k < 8; k++ ) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
				table[n] = c;
			}
			crcTable = table;
		}
		uint crc = 0xFFFFFFFFu;
		foreach ( char ch in s ) crc = table[(crc ^ (byte)ch) & 0xFF] ^ (crc >> 8);
		return crc ^ 0xFFFFFFFFu;
	}

	/// <summary>util.CRC(text)</summary>
	public static string Crc( string s ) => Crc32( s ).ToString( System.Globalization.CultureInfo.InvariantCulture );

	/// <summary>Merkle-Damgard padding: 0x80, zeros, then the bit length (big or little endian).</summary>
	static byte[] Pad( byte[] msg, bool bigEndian )
	{
		long bitLen = (long)msg.Length * 8;
		int padded = ((msg.Length + 8) / 64 + 1) * 64;
		var buf = new byte[padded];
		Array.Copy( msg, buf, msg.Length );
		buf[msg.Length] = 0x80;
		for ( int i = 0; i < 8; i++ )
			buf[bigEndian ? padded - 1 - i : padded - 8 + i] = (byte)(bitLen >> (8 * i));
		return buf;
	}

	static uint Rol( uint x, int n ) => (x << n) | (x >> (32 - n));
	static uint Ror( uint x, int n ) => (x >> n) | (x << (32 - n));

	static readonly int[] Md5S =
	{
		7, 12, 17, 22, 7, 12, 17, 22, 7, 12, 17, 22, 7, 12, 17, 22,
		5, 9, 14, 20, 5, 9, 14, 20, 5, 9, 14, 20, 5, 9, 14, 20,
		4, 11, 16, 23, 4, 11, 16, 23, 4, 11, 16, 23, 4, 11, 16, 23,
		6, 10, 15, 21, 6, 10, 15, 21, 6, 10, 15, 21, 6, 10, 15, 21,
	};

	static uint[]? md5K;

	public static string Md5( string s )
	{
		var k = md5K;
		if ( k == null )
		{
			k = new uint[64];
			for ( int i = 0; i < 64; i++ ) k[i] = (uint)(long)Math.Floor( Math.Abs( Math.Sin( i + 1 ) ) * 4294967296.0 );
			md5K = k;
		}
		var buf = Pad( Bytes( s ), false );
		uint a0 = 0x67452301, b0 = 0xefcdab89, c0 = 0x98badcfe, d0 = 0x10325476;
		var m = new uint[16];
		for ( int off = 0; off < buf.Length; off += 64 )
		{
			for ( int i = 0; i < 16; i++ )
				m[i] = (uint)(buf[off + i * 4] | buf[off + i * 4 + 1] << 8 | buf[off + i * 4 + 2] << 16 | buf[off + i * 4 + 3] << 24);
			uint a = a0, b = b0, c = c0, d = d0;
			for ( int i = 0; i < 64; i++ )
			{
				uint f; int g;
				if ( i < 16 ) { f = (b & c) | (~b & d); g = i; }
				else if ( i < 32 ) { f = (d & b) | (~d & c); g = (5 * i + 1) % 16; }
				else if ( i < 48 ) { f = b ^ c ^ d; g = (3 * i + 5) % 16; }
				else { f = c ^ (b | ~d); g = (7 * i) % 16; }
				f = f + a + k[i] + m[g];
				a = d; d = c; c = b;
				b = b + Rol( f, Md5S[i] );
			}
			a0 += a; b0 += b; c0 += c; d0 += d;
		}
		var outb = new byte[16];
		uint[] h = { a0, b0, c0, d0 };
		for ( int i = 0; i < 4; i++ )
			for ( int j = 0; j < 4; j++ ) outb[i * 4 + j] = (byte)(h[i] >> (8 * j));
		return Hex( outb );
	}

	static byte[] BigEndian( uint[] h )
	{
		var o = new byte[h.Length * 4];
		for ( int i = 0; i < h.Length; i++ )
			for ( int j = 0; j < 4; j++ ) o[i * 4 + j] = (byte)(h[i] >> (24 - 8 * j));
		return o;
	}

	public static string Sha1( string s )
	{
		var buf = Pad( Bytes( s ), true );
		uint[] h = { 0x67452301, 0xEFCDAB89, 0x98BADCFE, 0x10325476, 0xC3D2E1F0 };
		var w = new uint[80];
		for ( int off = 0; off < buf.Length; off += 64 )
		{
			for ( int i = 0; i < 16; i++ )
				w[i] = (uint)(buf[off + i * 4] << 24 | buf[off + i * 4 + 1] << 16 | buf[off + i * 4 + 2] << 8 | buf[off + i * 4 + 3]);
			for ( int i = 16; i < 80; i++ ) w[i] = Rol( w[i - 3] ^ w[i - 8] ^ w[i - 14] ^ w[i - 16], 1 );
			uint a = h[0], b = h[1], c = h[2], d = h[3], e = h[4];
			for ( int i = 0; i < 80; i++ )
			{
				uint f, k;
				if ( i < 20 ) { f = (b & c) | (~b & d); k = 0x5A827999; }
				else if ( i < 40 ) { f = b ^ c ^ d; k = 0x6ED9EBA1; }
				else if ( i < 60 ) { f = (b & c) | (b & d) | (c & d); k = 0x8F1BBCDC; }
				else { f = b ^ c ^ d; k = 0xCA62C1D6; }
				uint temp = Rol( a, 5 ) + f + e + k + w[i];
				e = d; d = c; c = Rol( b, 30 ); b = a; a = temp;
			}
			h[0] += a; h[1] += b; h[2] += c; h[3] += d; h[4] += e;
		}
		return Hex( BigEndian( h ) );
	}

	static readonly uint[] Sha256K =
	{
		0x428a2f98, 0x71374491, 0xb5c0fbcf, 0xe9b5dba5, 0x3956c25b, 0x59f111f1, 0x923f82a4, 0xab1c5ed5,
		0xd807aa98, 0x12835b01, 0x243185be, 0x550c7dc3, 0x72be5d74, 0x80deb1fe, 0x9bdc06a7, 0xc19bf174,
		0xe49b69c1, 0xefbe4786, 0x0fc19dc6, 0x240ca1cc, 0x2de92c6f, 0x4a7484aa, 0x5cb0a9dc, 0x76f988da,
		0x983e5152, 0xa831c66d, 0xb00327c8, 0xbf597fc7, 0xc6e00bf3, 0xd5a79147, 0x06ca6351, 0x14292967,
		0x27b70a85, 0x2e1b2138, 0x4d2c6dfc, 0x53380d13, 0x650a7354, 0x766a0abb, 0x81c2c92e, 0x92722c85,
		0xa2bfe8a1, 0xa81a664b, 0xc24b8b70, 0xc76c51a3, 0xd192e819, 0xd6990624, 0xf40e3585, 0x106aa070,
		0x19a4c116, 0x1e376c08, 0x2748774c, 0x34b0bcb5, 0x391c0cb3, 0x4ed8aa4a, 0x5b9cca4f, 0x682e6ff3,
		0x748f82ee, 0x78a5636f, 0x84c87814, 0x8cc70208, 0x90befffa, 0xa4506ceb, 0xbef9a3f7, 0xc67178f2,
	};

	public static string Sha256( string s )
	{
		var buf = Pad( Bytes( s ), true );
		uint[] h = { 0x6a09e667, 0xbb67ae85, 0x3c6ef372, 0xa54ff53a, 0x510e527f, 0x9b05688c, 0x1f83d9ab, 0x5be0cd19 };
		var w = new uint[64];
		for ( int off = 0; off < buf.Length; off += 64 )
		{
			for ( int i = 0; i < 16; i++ )
				w[i] = (uint)(buf[off + i * 4] << 24 | buf[off + i * 4 + 1] << 16 | buf[off + i * 4 + 2] << 8 | buf[off + i * 4 + 3]);
			for ( int i = 16; i < 64; i++ )
			{
				uint s0 = Ror( w[i - 15], 7 ) ^ Ror( w[i - 15], 18 ) ^ (w[i - 15] >> 3);
				uint s1 = Ror( w[i - 2], 17 ) ^ Ror( w[i - 2], 19 ) ^ (w[i - 2] >> 10);
				w[i] = w[i - 16] + s0 + w[i - 7] + s1;
			}
			uint a = h[0], b = h[1], c = h[2], d = h[3], e = h[4], f = h[5], g = h[6], hh = h[7];
			for ( int i = 0; i < 64; i++ )
			{
				uint S1 = Ror( e, 6 ) ^ Ror( e, 11 ) ^ Ror( e, 25 );
				uint ch = (e & f) ^ (~e & g);
				uint t1 = hh + S1 + ch + Sha256K[i] + w[i];
				uint S0 = Ror( a, 2 ) ^ Ror( a, 13 ) ^ Ror( a, 22 );
				uint maj = (a & b) ^ (a & c) ^ (b & c);
				uint t2 = S0 + maj;
				hh = g; g = f; f = e; e = d + t1; d = c; c = b; b = a; a = t1 + t2;
			}
			h[0] += a; h[1] += b; h[2] += c; h[3] += d; h[4] += e; h[5] += f; h[6] += g; h[7] += hh;
		}
		return Hex( BigEndian( h ) );
	}
}
