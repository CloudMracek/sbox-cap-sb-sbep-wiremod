-- usage: lua_ext.lua <E2_BASE> <unused>: loads core/init.lua, extpp.lua and every extension file of extloader.lua's e2_include list
-- (Pass1 for all, then Pass2 + run, like e2_include_finalize) into the fake GMod env and dumps what they registered:
-- types, function/operator signatures with return type, cost, argnames, attributes, extension; constants; events.
E2_BASE = arg[1]
local dir = arg[0]:match("^(.*/)") or ""
dofile(dir .. "env.lua")
local G = G
-- GMod additions to the real string table (string methods on string values resolve through it)
function string.Split(s, sep) return G.string.Explode(sep, s) end
function string.StartWith(s, p) return s:sub(1, #p) == p end
function string.EndsWith(s, p) return p == "" or s:sub(-#p) == p end
function string.TrimLeft(s, c) return (s:gsub("^%s+", "")) end
function string.TrimRight(s, c) return (s:gsub("%s+$", "")) end
function string.Left(s, n) return s:sub(1, n) end
function string.Right(s, n) return s:sub(-n) end
function string.StripExtension(s) return (s:gsub("%.[^./]*$", "")) end
function string.GetFileFromFilename(s) return s:match("([^/\\]*)$") end
function string.Implode(sep, t) return table.concat(t, sep) end
G.isfunction = function(x) return type(x) == "function" end
G.istable = function(x) return type(x) == "table" end
G.isstring = function(x) return type(x) == "string" end
G.isnumber = function(x) return type(x) == "number" end
G.isbool = function(x) return type(x) == "boolean" end
G.unpack = unpack
local function sorted(t) local k = {} for a in pairs(t or {}) do k[#k+1] = a end table.sort(k, function(a, b) return tostring(a) < tostring(b) end) return k end
G.file = {Find=function() return {}, {} end, Read=function() return nil end, Exists=function() return false end}
G.include = function() end
loadf("core/init.lua")
G.WireLib.DT = G.WireLib.DT == nil and {} or G.WireLib.DT
loadf("core/extpp.lua")
local f = assert(io.open(E2_BASE .. "core/extloader.lua", "rb")) local src = f:read("*a") f:close()
local list = {}
for name in src:gmatch('\ne2_include%("([^"]+)"%)') do list[#list+1] = name end
G.wire_expression2_reset_extensions()
local dummy = G.Vector()
G.E2Lib.ExtPP.Init()
-- extloader.lua loads core/custom/*.lua (not cl_*) the same way, in file.Find order (alphabetical); the CAP addon adds stargate.lua there
local CAP_CUSTOM = E2_BASE:gsub("wiremod_wire/lua/entities/gmod_wire_expression2/$", "RafaelDeJongh_cap/lua/entities/gmod_wire_expression2/core/custom/")
local customs = {}
for _, dirp in ipairs{E2_BASE .. "core/custom/", CAP_CUSTOM} do
  local p = io.popen('ls "' .. dirp .. '" 2>/dev/null')
  for fname in p:lines() do if fname:match("%.lua$") and fname:sub(1, 3) ~= "cl_" then customs[#customs+1] = {dirp, fname} end end
  p:close()
end
table.sort(customs, function(a, b) return a[2] < b[2] end)
local files = {}
for _, name in ipairs(list) do
  local fh = io.open(E2_BASE .. "core/" .. name, "rb")
  if fh then local c = fh:read("*a") fh:close() G.E2Lib.ExtPP.Pass1(c) files[#files+1] = {name, c} end
end
G.sql = {Query=function() return nil end, SQLStr=function(s) return "'" .. s .. "'" end, LastError=function() return "" end}
G.FCVAR_ARCHIVE = 128 G.FCVAR_REPLICATED = 8192 G.FCVAR_NOTIFY = 256 G.FCVAR_UNLOGGED = 2048 G.FCVAR_SERVER_CAN_EXECUTE = 268435456 G.FCVAR_USERINFO = 512 G.FCVAR_DONTRECORD = 131072
G.TEXFILTER = {NONE = 0, POINT = 1, LINEAR = 2, ANISOTROPIC = 3}
G.math = setmetatable({ease = setmetatable({}, {__index = function() return function(x) return x end end})}, {__index = math})
do local b = {} for k, f in pairs(bit) do b[k] = function(...) local a = {...} for i = 1, select("#", ...) do if type(a[i]) ~= "number" then a[i] = 0 end end return f(unpack(a, 1, select("#", ...))) end end G.bit = b end
if (arg[2] or ""):sub(1, 5) ~= "call:" then G.type = function(x) if x == dummy then return "Vector" end return type(x) end end
G.wire_expression2_PreLoadExtensions()
local errs = {}
-- signatures registered twice: the later file wins, as in the original (reported on stderr as DUP)
do
  local rf, ro = G.registerFunction, G.registerOperator
  local function wrap(orig, fmt)
    return function(name, pars, ...)
      local sig = fmt(name, pars)
      if G.wire_expression2_funcs[sig] then errs[#errs+1] = "DUP " .. sig .. " (was " .. tostring(G.wire_expression2_funcs[sig].extension) .. ", now " .. tostring(G.E2Lib.currentextension) .. ")" end
      return orig(name, pars, ...)
    end
  end
  G.registerFunction = wrap(rf, function(n, p) return n .. "(" .. p .. ")" end)
  G.registerOperator = wrap(ro, function(n, p) return "op:" .. n .. "(" .. p .. ")" end)
end
for _, cf in ipairs(customs) do
  local fh = io.open(cf[1] .. cf[2], "rb") local c = fh:read("*a") fh:close()
  G.E2Lib.ExtPP.Pass1(c)
  files[#files+1] = {"custom/" .. cf[2], c}
end
debug.sethook(function() error(debug.traceback("HANG", 2), 0) end, "", 200000000)
for _, fi in ipairs(files) do
  local name, c = fi[1], fi[2] io.stderr:write("file " .. name .. "\n")
  G.E2Lib.currentextension = (name:match("([^/]+)%.lua$"))
  local pre = G.E2Lib.ExtPP.Pass2(c, "core/" .. name)
  local fn, e
  if not pre then pre = c end
  fn, e = loadstring(glua(pre), "core/" .. name)
  if not fn then errs[#errs+1] = "LOAD " .. name .. ": " .. tostring(e)
  else setfenv(fn, G) local ok, err = pcall(fn) if not ok and not tostring(err):find("EXTENSION_DISABLED") then errs[#errs+1] = "RUN " .. name .. ": " .. tostring(err) end
    G.__e2setcost(nil) end
end
local pok, perr = pcall(G.wire_expression2_CallHook, "postinit") if not pok then errs[#errs+1] = "POSTINIT " .. tostring(perr) end
for _, e in ipairs(errs) do io.stderr:write(e .. "\n") end
if (arg[2] or ""):sub(1, 5) == "call:" then return dofile(dir .. "call_part.lua")(G, arg[2]:sub(6)) end
if arg[2] ~= "x" then return dofile(dir .. "comp_part.lua")(G, sorted, arg[2]) end
local out = {}
for _, k in ipairs(sorted(G.wire_expression_types)) do out[#out+1] = "TYPE " .. k .. " " .. tostring(G.wire_expression_types[k][1]) end
for _, k in ipairs(sorted(G.wire_expression2_funcs)) do
  local v = G.wire_expression2_funcs[k]
  local an = v.argnames and table.concat(v.argnames, ",") or "-"
  local at = {}
  for _, a in ipairs(sorted(v.attributes)) do at[#at+1] = a .. "=" .. tostring(v.attributes[a]) end
  out[#out+1] = string.format("FUNC %s ret=%s cost=%s ext=%s args=%s attrs=%s", k, tostring(v[2]), tostring(v[4]), tostring(v.extension), an, table.concat(at, ","))
end
print(table.concat(out, "\n"))
