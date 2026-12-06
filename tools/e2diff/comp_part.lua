-- Compile every file of a list with the original compiler.lua on top of the registry lua_ext.lua just built:
-- preprocessor, tokenizer, parser, compiler as E2Lib.compileScript chains them; dumps diagnostics and what the compiler learned.
return function(G, sorted, listfile)
  loadf("base/compiler.lua")
  local E2Lib = G.E2Lib
  local d = dofile((arg[0]:match("^(.*/)") or "") .. "dumplib.lua")
  local function vars(scope)
    local names = {}
    for k in pairs(scope.vars) do names[#names+1] = k end
    table.sort(names)
    local r = {}
    for _, k in ipairs(names) do local v = scope.vars[k] r[#r+1] = string.format("%s:%s", k, tostring(v.type)) end
    return table.concat(r, ",")
  end
  for path in io.lines(listfile) do
    local f = assert(io.open(path, "rb")) local code = f:read("*a") f:close()
    print("## " .. path)
    local out = {}
    local ppok, dirs, processed, pp = E2Lib.PreProcessor.Execute(code)
    if ppok then
      local ok, toks, tk = E2Lib.Tokenizer.Execute(processed)
      if ok then
        local pok, ast, dvars, incl, p = E2Lib.Parser.Execute(toks)
        if pok then
          local cok, script, inst = E2Lib.Compiler.Execute(ast, dirs, dvars, incl)
          local ws = {} d.msgs(ws, "W", inst.warnings) table.sort(ws) -- unused-variable warnings come out in pairs() order (hash order): compared sorted
          for _, w in ipairs(ws) do out[#out+1] = w end
          if cok then
            out[#out+1] = "OK globals=[" .. vars(inst.global_scope) .. "]"
            local fnames = {}
            for name in pairs(inst.user_functions) do fnames[#fnames+1] = name end
            table.sort(fnames)
            for _, name in ipairs(fnames) do
              local sigs = {}
              for sig, fn in pairs(inst.user_functions[name]) do sigs[#sigs+1] = sig .. "->" .. tostring(fn.ret) end
              table.sort(sigs)
              out[#out+1] = "FN " .. name .. " " .. table.concat(sigs, ";")
            end
            local metas = {}
            for meta in pairs(inst.user_methods) do metas[#metas+1] = meta end
            table.sort(metas)
            for _, meta in ipairs(metas) do
              local names = {}
              for name in pairs(inst.user_methods[meta]) do names[#names+1] = name end
              table.sort(names)
              for _, name in ipairs(names) do
                local sigs = {}
                for sig, fn in pairs(inst.user_methods[meta][name]) do sigs[#sigs+1] = sig .. "->" .. tostring(fn.ret) end
                table.sort(sigs)
                out[#out+1] = "METHOD " .. meta .. ":" .. name .. " " .. table.concat(sigs, ";")
              end
            end
            local ev = {}
            for name in pairs(inst.registered_events) do ev[#ev+1] = name end
            table.sort(ev)
            out[#out+1] = "EVENTS " .. table.concat(ev, ",")
          else
            if type(script) ~= "table" or script.message == nil then script = {message = "NOMSG " .. tostring(script)} end
            -- the original passes the global `trace` (the engine trace library; compiler.lua:2061 has no local of that name): no position exists
            if type(script.trace) == "table" and type(script.trace.start_line) ~= "number" then out[#out+1] = "E " .. d.esc(script.message) .. " @nil" else d.msgs(out, "E", {script}) end
          end
        end
      end
    end
    print(table.concat(out, "\n"))
  end
end
