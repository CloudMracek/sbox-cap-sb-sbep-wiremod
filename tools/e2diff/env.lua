-- Loads the original Wiremod E2 base files (debug, e2lib, tokenizer, parser, preprocessor) into a permissive
-- fake GMod environment, only to run them as the reference in differential tests against src/Wire.Core/E2.
-- Needs LuaJIT with the E2 sources in sources/wiremod_wire (tools/fetch-sources.sh); see run.sh.
local dummy = {}
setmetatable(dummy, {__index=function() return dummy end, __call=function() return dummy end})
G = setmetatable({}, {__index=function(t,k) local v=_G[k]; if v~=nil then return v end return dummy end})
G._G = G
G.AddCSLuaFile=function() end
G.table = setmetatable({Merge=function(a,b) for k,v in pairs(b) do a[k]=v end return a end, Count=function(t) return #t end}, {__index=table})
G.string = setmetatable({
  Explode=function(sep,s) local r,i={},1 while true do local a,b=s:find(sep,i,true) if not a then r[#r+1]=s:sub(i) break end r[#r+1]=s:sub(i,a-1) i=b+1 end return r end,
  Trim=function(s) return (s:gsub("^%s*(.-)%s*$","%1")) end}, {__index=string})
G.debug = setmetatable({Trace=function() end}, {__index=debug}) -- GMod's debug.Trace, used by E2Lib.errorHandler
G.print = function() end
G.CLIENT=false G.SERVER=true
G.SysTime = os.clock
G.IsValid = function(x) return x ~= nil and x ~= false and x ~= dummy end
-- the registry stand-in of Wire.Tests/E2/FakeRegistry.cs
G.wire_expression_types = {}
for k, v in pairs{NORMAL="n", STRING="s", ENTITY="e", VECTOR="v", VECTOR2="xv2", VECTOR4="xv4", ANGLE="a", TABLE="t", ARRAY="r",
  QUATERNION="q", COMPLEX="c", MATRIX="m", MATRIX2="xm2", MATRIX4="xm4", WIRELINK="xwl", RANGER="xrd", BONE="b", DAMAGE="xdm",
  EFFECT="xef", GTABLE="xgt", EGPOBJECT="xeo", USERCMD="xuc", MOVEDATA="xmv", FUNCTION="f", COLLISION="xcd"} do G.wire_expression_types[k] = {v} end
G.wire_expression2_funcs = {["print(...)"]=true, ["pos(e:)"]=true, ["entity()"]=true}
G.util = setmetatable({IsValidModel=function() return false end}, {__index=function() return dummy end})
G.string.Replace = function(s, a, b) local r, i = {}, 1 while true do local x, y = s:find(a, i, true) if not x then r[#r+1] = s:sub(i) break end r[#r+1] = s:sub(i, x-1) r[#r+1] = b i = y + 1 end return table.concat(r) end
local base = E2_BASE
function loadf(path)
  local f = assert(loadfile(base..path)); setfenv(f, G); return f()
end
-- WireLib.Trim/TrimLeft/TrimRight are taken from the original wireshared.lua
do
  local f = assert(io.open(E2_BASE .. "../../wire/wireshared.lua", "rb")) local src = f:read("*a") f:close()
  local a = src:find("function WireLib.Trim(", 1, true)
  local b = src:find("\nend\n", src:find("function WireLib.TrimRight(", 1, true), true)
  local env = setmetatable({WireLib={}, string_byte=string.byte, string_sub=string.sub, string=G.string}, {__index=_G})
  local chunk = assert(loadstring(src:sub(a, b + 4)))
  setfenv(chunk, env) chunk()
  G.WireLib = setmetatable(env.WireLib, {__index=function() return dummy end})
end
loadf("base/debug.lua") loadf("core/e2lib.lua")
loadf("base/tokenizer.lua") loadf("base/parser.lua") loadf("base/preprocessor.lua")
