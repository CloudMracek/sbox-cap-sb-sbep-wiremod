#!/usr/bin/env python3
"""Delete the typed WireTool class of every tool that has a translated src/Wire.Core/Wiremod/Stools file, and its registry entry."""
import re, glob, os, sys
root = os.path.join(os.path.dirname(__file__), '..', '..', 'src', 'Wire.Core')
names = set()
for f in glob.glob(os.path.join(root, 'Wiremod', 'Stools', 'WireStool*.cs')):
    if f.endswith('WireStools.cs'): continue
    m = re.search(r'WireToolSetup\.open\(\s*"([^"]+)"', open(f).read())
    if m: names.add(m.group(1))
removed = []
for f in glob.glob(os.path.join(root, 'Tools', '*.cs')):
    s = open(f).read(); o = s
    for m in list(re.finditer(r'((?:[ \t]*///[^\n]*\n)*)[ \t]*public (?:sealed |abstract )?class (\w+) : \w+\s*\n\{', s)):
        pass
    out = []; i = 0
    pat = re.compile(r'((?:[ \t]*///[^\n]*\n)*)[ \t]*public (?:sealed )?class (\w+) : \w+\s*\n\{\n(.*?)\n\}\n', re.S)
    def rep(m):
        tn = re.search(r'ToolName => "([^"]+)"', m.group(3))
        if tn and tn.group(1) in names:
            removed.append((m.group(2), tn.group(1)))
            return ''
        return m.group(0)
    s = pat.sub(rep, s)
    if s != o: open(f, 'w').write(s)
for f in glob.glob(os.path.join(root, 'Tools', '*.cs')):
    s = open(f).read(); o = s
    for cls, _ in removed:
        s = re.sub(r'\(\) => new %s\(\),?[ \t]*' % cls, '', s)
    s = re.sub(r'\n[ \t]*\n(?=[ \t]*\};)', '\n', s)
    if s != o: open(f, 'w').write(s)
print(len(removed), 'removed;', len(names), 'tools translated')
missing = names - {t for _, t in removed}
print('no typed class found for:', sorted(missing))
