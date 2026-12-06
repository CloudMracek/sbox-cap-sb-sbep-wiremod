#!/usr/bin/env python3
"""fill.py <Name> <file with parts separated by a line '=====': the C# for each //@@HAND block in build/stooltodo/WireStool<Name>.cs, in order> [usings]
Writes src/Wire.Core/Wiremod/Stools/WireStool<Name>.cs (the draft stays in build/)."""
import re, sys, os
name, parts_file = sys.argv[1], sys.argv[2]
root = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
src = open(os.path.join(root, 'build/stooltodo/WireStool%s.cs' % name)).read().split('\n')
parts = open(parts_file).read().strip('\n').split('\n=====\n')
out, i, k = [], 0, 0
while i < len(src):
    m = re.match(r'(\s*)//@@HAND', src[i])
    if m:
        ind = m.group(1)
        i += 1
        while i < len(src) and re.match(r'\s*//   ', src[i]): i += 1
        for l in parts[k].split('\n'): out.append(ind + l if l.strip() else '')
        k += 1
        continue
    out.append(src[i]); i += 1
assert k == len(parts), 'hand blocks %d, parts %d' % (k, len(parts))
text = '\n'.join(out)
text = text.replace('using Wire.Gmod;', 'using Wire.Entities;\nusing Wire.Gmod;\nusing Wire.Tools;', 1)
open(os.path.join(root, 'src/Wire.Core/Wiremod/Stools/WireStool%s.cs' % name), 'w').write(text)
print('wrote', name)
