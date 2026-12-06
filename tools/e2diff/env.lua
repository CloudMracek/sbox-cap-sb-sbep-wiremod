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
G.CLIENT=false G.SERVER=true
local base = E2_BASE
function loadf(path)
  local f = assert(loadfile(base..path)); setfenv(f, G); return f()
end
loadf("base/debug.lua") loadf("core/e2lib.lua")
loadf("base/tokenizer.lua") loadf("base/parser.lua") loadf("base/preprocessor.lua")
