using System;

namespace Wire.Cap.ArthurMantle;

/// <summary>
/// lua/entities/arthur_mantle/cl_data.lua: not Lua but a binary file. cl_init.lua reads it with file.Read("entities/arthur_mantle/cl_data.lua","LUA") and
/// util.Decompress()es it, so the bytes are carried unchanged (2444 bytes, base64 here; the LZMA of util.Compress, a string of pieces separated by "|\n|").
/// </summary>
public static class ArthurMantleClData
{
	public const string Path = "entities/arthur_mantle/cl_data.lua";

	/// <summary>file.Read(Path, "LUA"): the bytes of the file.</summary>
	public static byte[] Read() => Convert.FromBase64String( Base64 );

	const string Base64 =
		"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" +
		"gkhCNiuUdV4C8R9S0wA=";
}
