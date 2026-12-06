#!/usr/bin/env python3
"""Rewrites Wiremod/Stools/WireStools.cs: the translated stool files present in the directory, in the table order (ls of lua/wire/stools)."""
import os, re
root = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../..')
lua = sorted(f[:-4] for f in os.listdir(os.path.join(root, 'sources/wiremod_wire/lua/wire/stools')) if f.endswith('.lua'))
d = os.path.join(root, 'src/Wire.Core/Wiremod/Stools')
def camel(n): return ''.join(p[:1].upper() + p[1:] for p in n.split('_'))
present = []
for n in lua:
    if os.path.exists(os.path.join(d, 'WireStool' + camel(n) + '.cs')): present.append('WireStool' + camel(n))
body = ''.join(f'\t\t{c}.Load,\n' for c in present)
open(os.path.join(d, 'WireStools.cs'), 'w').write('''using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire;

/// <summary>
/// The stool files of lua/wire/stools translated whole (one WireStool*.cs per Lua file, in the table order of docs/wiremod-parity.md; tools/stooldiff/gen_registry.py
/// rewrites this list). Each Load() is the file level of its Lua file: it runs WireToolSetup.open ... close and returns the TOOL. The toolgun host calls it
/// once per toolgun (every toolgun owns its TOOL, as GMod builds one per SWEP). ToolRegistry takes these before the typed WireTool classes
/// of Tools/*.cs, which are deleted as their file lands here.
/// </summary>
public static class WireStools
{
	/// <summary>The file run on the server for the TOOL, and in the CLIENT realm for its Information and language strings (the typed host shows the help of the toolgun).</summary>
	static Func<WireToolObj> Both( Func<WireToolObj> load ) => () =>
	{
		var tool = load();
		WireToolSetup.ForceClient = true;
		try
		{
			var client = load();
			tool.Information = client.Information;
			foreach ( var kv in client.Lang ) tool.Lang[kv.Key] = kv.Value;
			tool.Wire_ToolMenuIcon = client.Wire_ToolMenuIcon;
		}
		finally { WireToolSetup.ForceClient = false; }
		ToolLinkAdapters.Apply( tool );
		return tool;
	};

	public static Func<WireToolObj>[] All => Raw.Select( Both ).ToArray();

	static readonly Func<WireToolObj>[] Raw =
	{
''' + body + '''	};
}
''')
print(len(present))
