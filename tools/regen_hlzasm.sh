#!/bin/bash
# Regenerates src/Wire.Core/Wiremod/Hlzasm/Hc*.cs and ModeZcpu.cs from the Lua sources with tools/lua2cs.py.
set -e
cd "$(dirname "$0")/.."
L=sources/wiremod_wire/lua/wire/client
O=src/Wire.Core/Wiremod/Hlzasm
for f in compiler:HcCompiler opcodes:HcOpcodes tokenizer:HcTokenizer preprocess:HcPreprocess codetree:HcCodetree output:HcOutput syntax:HcSyntax expression:HcExpression optimize:HcOptimize; do
  n=${f%%:*}; c=${f##*:}
  python3 tools/lua2cs.py $L/hlzasm/hc_$n.lua $c wire/client/hlzasm/hc_$n.lua > $O/$c.cs
done
python3 tools/lua2cs.py $L/text_editor/modes/zcpu.lua ModeZcpu wire/client/text_editor/modes/zcpu.lua > $O/ModeZcpu.cs
