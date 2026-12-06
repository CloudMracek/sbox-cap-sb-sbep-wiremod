-- Runtime differential, Lua side: calls the original registered function bodies (wire_expression2_funcs[sig][3]) the way compiler.lua calls them
-- (plain functions: fn(state, args, types); legacy ones and legacy operators: the largs table of closures; non-legacy operators: fn(state, lhs, rhs))
-- on the cases of gen_cases.py. Prints: sig TAB args-before TAB OK|ERR TAB result TAB args-after (same format as E2Dump call).
return function(G, casefile)
  local dummy = G.Vector()
  local function numfmt(x)
    if type(x) ~= "number" then return "!" .. type(x) end
    if x ~= x then return "nan" end
    if x == math.huge then return "inf" elseif x == -math.huge then return "-inf" end
    return (string.format("%.11e", x):gsub("e([+-])(%d)$", "e%10%2"))
  end
  local function hex(s) return "x" .. (s:gsub(".", function(c) return string.format("%02x", c:byte()) end)) end
  local type = G.type -- GMod's: reports Vector/Angle
  local function fmt(ty, v)
    if ty == "n" then return type(v) == "number" and numfmt(v) or "!" .. type(v) end
    if ty == "s" then return type(v) == "string" and hex(v) or "!" .. type(v) end
    if ty == "v" then return type(v) == "Vector" and ("v[" .. numfmt(v.x) .. "," .. numfmt(v.y) .. "," .. numfmt(v.z) .. "]") or "!" .. type(v) end
    if ty == "a" then return type(v) == "Angle" and ("a[" .. numfmt(v.p) .. "," .. numfmt(v.y) .. "," .. numfmt(v.r) .. "]") or "!" .. type(v) end
    if ty == "r" then
      if type(v) ~= "table" then return "!" .. type(v) end
      local o = {}
      local top = table.maxn(v)
      if top > 10000 then return "r[too long: " .. top .. "]" end
      for i = 1, top do
        local e = v[i]
        o[i] = type(e) == "number" and "n" .. numfmt(e) or type(e) == "string" and "s" .. hex(e):sub(2) or "?" .. (type(e) == "table" and not getmetatable(e) and "table" or type(e))
      end
      return "r[" .. table.concat(o, ",") .. "]"
    end
    if type(v) ~= "table" then return "!" .. type(v) end
    local o = {}
    if table.maxn(v) > 10000 then return "[too long]" end
    for i = 1, table.maxn(v) do o[i] = type(v[i]) == "number" and numfmt(v[i]) or "?" .. type(v[i]) end
    return "[" .. table.concat(o, ",") .. "]"
  end
  local function tokens(p)
    local r, i = {}, 1
    while i <= #p do
      if p:sub(i, i) == "x" then r[#r+1] = p:sub(i, i + 2) i = i + 3 else r[#r+1] = p:sub(i, i) i = i + 1 end
    end
    return r
  end
  local function parse(a)
    local c = a:sub(1, 1)
    local function nums(t) local o = {} for x in t:gmatch("[^,]+") do o[#o+1] = tonumber(x) end return o end
    if c == "x" then return (a:sub(2):gsub("..", function(h) return string.char(tonumber(h, 16)) end)) end
    if c == "v" then local n = nums(a:sub(3, -2)) return G.Vector(n[1], n[2], n[3]) end
    if c == "a" then local n = nums(a:sub(3, -2)) return G.Angle(n[1], n[2], n[3]) end
    if c == "[" then return nums(a:sub(2, -2)) end
    if c == "r" then
      local o = {}
      for item in a:sub(3, -2):gmatch("[^,]+") do
        o[#o+1] = item:sub(1, 1) == "s" and (item:sub(2):gsub("..", function(h) return string.char(tonumber(h, 16)) end)) or tonumber(item:sub(2))
      end
      return o
    end
    return tonumber(a)
  end
  local function newself()
    local s = {Scope = {vclk = {}}, Scopes = {}, ScopeID = 0, GlobalScope = {vclk = {}}, prf = 0, prfcount = 0, prfbench = 0, time = 0, data = {}, strfunc_cache = {}, entity = dummy, player = dummy, uid = 0}
    -- RuntimeContextBuilder:build(): without @strict throw(msg, default) returns default; with it (E2DIFF_STRICT=1) it raises; forceThrow always raises
    s.forceThrow = function(_, msg) error(G.E2Lib.Debug.Error.new(msg, nil, {catchable = true}), 2) end
    if os.getenv("E2DIFF_STRICT") == "1" then s.strict = true s.throw = s.forceThrow else s.strict = false s.throw = function(_, _msg, v) return v end end
    return setmetatable(s, {__index = function() return dummy end})
  end
  debug.sethook() -- the load-time HANG guard of lua_ext.lua; each case gets its own below
  local out = {}
  for line in io.lines(casefile) do
    local sig, argstr = line:match("^(.-)\t(.*)$")
    if sig then
      local fn = G.wire_expression2_funcs[sig]
      if not fn then error("no such sig [" .. sig .. "]") end
      local ps = sig:match("%((.*)%)$")
      local this, rest = ps:match("^(.-):(.*)$")
      local types = tokens((this or "") .. (rest or ps))
      local raw = {} for a in (argstr .. ";"):gmatch("(.-);") do raw[#raw+1] = a end
      if #types == 0 then raw = {} end
      local args = {} for i, a in ipairs(raw) do args[i] = parse(a) end
      local self = newself()
      pcall(G.wire_expression2_CallHook, "construct", self) -- what E2 chip creation and an execution run before a body is reached
      pcall(G.wire_expression2_CallHook, "preexecute", self)
      local ok, res
      debug.sethook(function() error("HANG", 0) end, "", 20000000)
      local isop = sig:sub(1, 3) == "op:"
      local legacy = fn.attributes and fn.attributes.legacy
      if legacy then
        local largs = {[1] = {}, [#args + 2] = types}
        for i = 1, #args do local v = args[i] largs[i + 1] = {[1] = function() return v end} end
        ok, res = pcall(fn[3], self, largs, types)
      elseif isop then ok, res = pcall(fn[3], self, unpack(args, 1, #args))
      else ok, res = pcall(fn[3], self, args, types) end
      debug.sethook()
      local ret = fn[2]
      local after = {} for i = 1, #args do after[i] = fmt(types[i], args[i]) end
      local before = {} for i, a in ipairs(raw) do before[i] = a end
      out[#out+1] = table.concat({sig, argstr, ok and "OK" or "ERR", ok and ((ret == "" or ret == nil) and "void" or fmt(ret, res)) or (type(res) == "table" and res.message or tostring(res)):gsub("^[^\n]-:%d+: ", ""):gsub("\n.*", ""), table.concat(after, ";")}, "\t")
    end
  end
  print(table.concat(out, "\n"))
end
