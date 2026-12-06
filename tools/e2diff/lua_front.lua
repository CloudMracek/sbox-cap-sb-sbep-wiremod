-- usage: lua_front.lua <E2_BASE> <file list>: preprocessor, tokenizer, parser as E2Lib.compileScript chains them
E2_BASE = arg[1]
local dir = arg[0]:match("^(.*/)") or ""
dofile(dir .. "env.lua")
local d = dofile(dir .. "dumplib.lua")
local dump = loadfile(dir .. "astdump.lua")(d)
local E2Lib = G.E2Lib
local function sorted(t) local k = {} for a in pairs(t or {}) do k[#k+1] = a end table.sort(k) return k end
local function io_(name, io)
  local out = {}
  local names, types = {}, {}
  for i, v in ipairs(io[1]) do names[i] = v end
  for i = 1, #io[1] do types[i] = io[2][i] or "nil" end
  out[#out+1] = string.format("D %s names=[%s] types=[%s]", name, table.concat(names, ","), table.concat(types, ","))
  local desc = {}
  for _, k in ipairs(sorted(io[4])) do desc[#desc+1] = tostring(k) .. "=" .. d.esc(tostring(io[4][k])) end
  out[#out+1] = string.format("D %s desc=[%s]", name, table.concat(desc, ","))
  local lk = {}
  for _, k in ipairs(sorted(io[3])) do lk[#lk+1] = k .. "=" .. io[3][k] end
  out[#out+1] = string.format("D %s lookup=[%s]", name, table.concat(lk, ","))
  local tr = {}
  for _, k in ipairs(sorted(io[5])) do tr[#tr+1] = k .. "=" .. d.tr(io[5][k]) end
  out[#out+1] = string.format("D %s traces=[%s]", name, table.concat(tr, ","))
  return out
end
for path in io.lines(arg[2]) do
  local f = assert(io.open(path, "rb")) local code = f:read("*a") f:close()
  print("## " .. path)
  local out = {}
  local ppok, dirs, processed, pp = E2Lib.PreProcessor.Execute(code)
  d.msgs(out, "W", pp.warnings)
  if not ppok then d.msgs(out, "E", dirs)
  else
    out[#out+1] = string.format("D name=%s model=%s strict=%s autoupdate=%s trigger=%s [%s]", dump(dirs.name), dump(dirs.model),
      tostring(dirs.strict or false), tostring(dirs.autoupdate or false), tostring(dirs.trigger[1]), table.concat(sorted(dirs.trigger[2]), ","))
    for _, n in ipairs{"inputs", "outputs", "persist"} do for _, l in ipairs(io_(n, dirs[n])) do out[#out+1] = l end end
    out[#out+1] = "CODE " .. d.esc(processed)
    local ok, toks, tk = E2Lib.Tokenizer.Execute(processed)
    d.msgs(out, "W", tk.warnings)
    if not ok then d.msgs(out, "E", toks)
    else
      local pok, ast, dvars, incl, p = E2Lib.Parser.Execute(toks)
      d.msgs(out, "W", p.warnings)
      if pok then
        out[#out+1] = "AST " .. dump(ast)
        out[#out+1] = "DELTA " .. table.concat(sorted(dvars), ",")
        out[#out+1] = "INCLUDE " .. table.concat(incl, ",")
      else
        if type(ast) ~= "table" or ast.message == nil then io.stderr:write("NOMSG " .. path .. " " .. tostring(ast) .. "\n") ast = {message = "NOMSG " .. tostring(ast)} end
        d.msgs(out, "E", {ast})
      end
    end
  end
  print(table.concat(out, "\n"))
end
