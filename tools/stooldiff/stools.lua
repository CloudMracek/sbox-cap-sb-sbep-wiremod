-- Reference side of the stool differential test: loads wire/stools/*.lua (and weapons/gmod_tool/stools) with a stub WireToolSetup that
-- applies tool_loader.lua's field rules and dumps what a stool declares: mode, names, class, category, limit, linking, ClientConVar and the
-- values of TOOL:GetConVars() over the convar defaults. Line format: tool key=value ...
local dir, listf = arg[1], arg[2]
SERVER, CLIENT = true, false
local auto = {}
setmetatable(auto, {__index = function(t, k) return auto end, __call = function() return auto end, __concat = function(a, b) return "" end,
  __add = function() return 0 end, __sub = function() return 0 end, __mul = function() return 0 end, __div = function() return 0 end, __lt = function() return false end, __le = function() return false end, __len = function() return 0 end})
setmetatable(_G, {__index = function(t, k) return auto end})
function math.Clamp(v, lo, hi) return math.min(math.max(v, lo), hi) end
function math.Round(v, d) local m = 10 ^ (d or 0) return math.floor(v * m + 0.5) / m end
local function isauto(v) return v == auto end

local out = {}
local cat, multi, TOOLS = nil, nil, {}
local ToolMeta = {}
ToolMeta.__index = ToolMeta
function ToolMeta:GetClientNumber(n, d) return tonumber(self.ClientConVar[n]) or d or 0 end
function ToolMeta:GetClientInfo(n) local v = self.ClientConVar[n] if v == nil then return "" end return tostring(v) end
function ToolMeta:GetClientBool(n, d) return (tonumber(self.ClientConVar[n]) or d or 0) ~= 0 end
function ToolMeta:GetOwner() return auto end
function ToolMeta:GetSWEP() return auto end
function ToolMeta:CreateConVars() end
rawset(_G, "TOOL", nil)
WireToolSetup = {}
function WireToolSetup.setCategory(c, ...) cat = c multi = #{...} > 0 and {...} or nil end
function WireToolSetup.setToolMenuIcon() end
function WireToolSetup.close() TOOLS[#TOOLS+1] = rawget(_G, "TOOL") rawset(_G, "TOOL", nil) end
function WireToolSetup.open(m, name, cls, make, plural)
  if rawget(_G, "TOOL") then WireToolSetup.close() end
  rawset(_G, "TOOL", setmetatable({Mode = "wire_" .. m, short_name = m, Category = cat, Wire_MultiCategories = multi, Name = name, PluralName = plural, WireClass = cls, ClientConVar = {}}, ToolMeta))
end
function WireToolSetup.BaseLang() end
function WireToolSetup.SetupMax(i, n) local T = TOOL T.MaxLimitName = n or T.WireClass:sub(6) .. "s" T.MaxLimit = i end
function WireToolSetup.SetupLinking(single, name) local T = TOOL T.SingleLink = single T.LinkedName = name or "entity" end
WireToolHelpers = auto
ModelPlug_AddToCPanel_Multi = function() end

local function fmt(v)
  if type(v) == "number" then return string.format("%.14g", v) elseif type(v) == "string" then return string.format("%q", v)
  elseif type(v) == "boolean" then return tostring(v) elseif v == nil then return "nil" end
  return "?"
end

local function dump()
  if rawget(_G, "TOOL") then WireToolSetup.close() end
  for _, T in ipairs(TOOLS) do
    local o = {}
    local keys = {}
    for k in pairs(T.ClientConVar) do keys[#keys+1] = k end
    table.sort(keys)
    local cv = {}
    for _, k in ipairs(keys) do cv[#cv+1] = k .. "=" .. fmt(tostring(T.ClientConVar[k])) end
    local mc = ""
    if T.Wire_MultiCategories then mc = table.concat(T.Wire_MultiCategories, ",") end
    local gc = "-"
    if T.GetConVars then
      local res = {pcall(T.GetConVars, T)}
      if not res[1] then gc = "ERR" else
        local vs = {}
        for i = 2, table.maxn(res) do local v = res[i] vs[#vs+1] = isauto(v) and "?" or fmt(v) end
        table.sort(vs)
        gc = table.concat(vs, ";")
      end
    end
    print(T.Mode, "name=" .. fmt(T.Name), "plural=" .. fmt(T.PluralName), "class=" .. fmt(T.WireClass), "cat=" .. fmt(T.Category), "multi=" .. mc,
      "limit=" .. fmt(T.MaxLimitName), "max=" .. fmt(T.MaxLimit), "single=" .. fmt(T.SingleLink), "linked=" .. fmt(T.LinkedName),
      "cvars=" .. table.concat(cv, ","), "get=" .. gc)
  end
  TOOLS = {}
end

local function preprocess(src)
  src = src:gsub("%-%-%[=*%[.-%]=*%]", function(m) return "" end):gsub("/%*.-%*/", ""):gsub("([\n%s])//[^\n]*", "%1"):gsub("!=", "~="):gsub("([^%w_])continue([^%w_])", "%1goto continue%2")
  return src
end
for name in io.lines(listf) do
  local f = io.open(dir .. "/" .. name, "rb")
  local src = f:read("*a") f:close()
  local fn, err = loadstring(preprocess(src), name)
  if not fn then print(name, "LOADERR", err) else
    local ok, e = pcall(fn)
    if not ok then print(name, "RUNERR", tostring(e):sub(1, 120)) end
    dump()
  end
end
