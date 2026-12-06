-- usage: luajit lua_tokens.lua <E2_BASE> <list of files, one per line> > out
E2_BASE = arg[1]
local dir = arg[0]:match("^(.*/)") or ""
dofile(dir .. "env.lua")
local d = dofile(dir .. "dumplib.lua")
local E2Lib = G.E2Lib
for path in io.lines(arg[2]) do
  local f = assert(io.open(path, "rb")) local code = f:read("*a") f:close()
  print("## " .. path)
  local out = {}
  local ok, toks, tk = E2Lib.Tokenizer.Execute(code)
  if ok then for _, t in ipairs(toks) do out[#out+1] = "T " .. d.tok(t) end
  else for _, e in ipairs(toks) do out[#out+1] = string.format("E %s @%s", d.esc(e.message), d.tr(e.trace)) end end
  d.msgs(out, "W", tk.warnings)
  print(table.concat(out, "\n"))
end
