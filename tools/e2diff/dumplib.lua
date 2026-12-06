-- Common dump format; the C# side (E2Dump) prints the same lines.
local E2Lib = G.E2Lib
local V = E2Lib.Tokenizer.Variant
local function esc(s) return (s:gsub("[^%w%p ]", function(c) return string.format("\\x%02x", c:byte()) end)) end
local function tr(t) if not t then return "nil" end if not (t.start_line and t.start_col and t.end_line and t.end_col) then return string.format("partial(%s,%s,%s,%s)", tostring(t.start_line), tostring(t.start_col), tostring(t.end_line), tostring(t.end_col)) end return string.format("%d:%d-%d:%d", t.start_line, t.start_col, t.end_line, t.end_col) end
local function num(n) if n ~= n then return "nan" elseif n == math.huge then return "inf" elseif n == -math.huge then return "-inf" end return string.format("%.17g", n) end
local function tokval(tok)
  local v, val = tok.variant, tok.value
  if v == V.Operator then return E2Lib.OperatorNames[val] or "unknown?!"
  elseif v == V.Keyword then return E2Lib.KeywordNames[val] or "unknown?!"
  elseif v == V.Grammar then return E2Lib.GrammarNames[val] or "unknown?!"
  elseif type(val) == "number" then return num(val)
  elseif type(val) == "boolean" then return tostring(val)
  elseif type(val) == "string" then return '"' .. esc(val) .. '"'
  else return tostring(val) end
end
local function tok(t) return string.format("%s %s ws=%s @%s", E2Lib.Tokenizer.VariantLookup[t.variant], tokval(t), tostring(t.whitespaced), tr(t.trace)) end
local function qf(q)
  if not q then return "" end
  local r = {}
  for _, f in ipairs(q) do r[#r+1] = string.format("[%s -> %s]", tr(f.at), esc(f.replace)) end
  return " qf=" .. table.concat(r)
end
local function msgs(out, kind, list)
  for _, m in ipairs(list or {}) do out[#out+1] = string.format("%s %s @%s%s", kind, esc(m.message), tr(m.trace), qf(m.quick_fix)) end
end
return {esc=esc, tr=tr, num=num, tok=tok, tokval=tokval, msgs=msgs}
