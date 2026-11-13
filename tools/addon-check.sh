#!/usr/bin/env bash
# Compiles the S&box addon against the dedicated server DLLs + the compiled Sandbox gamemode, then runs
# S&box's own whitelist check (SB500). Engine-side codegen ([Sync]/RPC rewriting) is NOT covered here.
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)
cd "$root"
tools/sync-core.sh >/dev/null
sb=build/sandbox-check
if [ ! -f $sb/bin/Debug/net10.0/package.facepunch.sandbox.dll ]; then
	[ -d $sb/gen ] || (cd $sb && dotnet ../../tools/razorgen/bin/Debug/net10.0/razorgen.dll ../../sources/Facepunch_sandbox/Code gen Sandbox)
	(cd $sb && dotnet build -v q --nologo >/dev/null) || { echo "ADDON CHECK: Sandbox gamemode failed to build"; exit 1; }
fi
cd build/addon-check
dotnet ../../tools/razorgen/bin/Debug/net10.0/razorgen.dll ../../sbox/Code gen gmodwire >/dev/null
sed -i -e '/^#pragma checksum/d' -e 's|^\(\s*\)#line [0-9]* ".*"$|\1#line hidden|' gen/*.g.cs
out=$(dotnet build -v q --nologo 2>&1) || { echo "$out" | grep -E ' error ' | sort -u | head -20; echo "ADDON CHECK: compile failed"; exit 1; }
[ -f refs.txt ] || dotnet msbuild -nologo -t:FindReferenceAssembliesForReferences -getItem:ReferencePathWithRefAssemblies 2>/dev/null \
	| python3 -I -c 'import json,sys; [print(i["Identity"]) for i in json.load(sys.stdin)["Items"]["ReferencePathWithRefAssemblies"]]' > refs.txt
acc=../../tools/accesscheck/bin/Debug/net10.0/accesscheck.dll
[ -f $acc ] || dotnet build -v q --nologo ../../tools/accesscheck >/dev/null
if ! dotnet $acc refs.txt ../../sbox/Code gen obj/Debug/net10.0/AddonCheck.GlobalUsings.g.cs > /tmp/accesscheck.out; then
	grep -v 'access violations' /tmp/accesscheck.out | head -20; echo "ADDON CHECK: $(tail -1 /tmp/accesscheck.out)"; exit 1
fi
echo "addon: compiles, $(tail -1 /tmp/accesscheck.out)"
