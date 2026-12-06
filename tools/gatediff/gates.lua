-- Reference side of the gate differential test: runs the ORIGINAL wire/gates/*.lua (LuaJIT via lupa) on a fixed input set and
-- prints one line per gate and input tuple. tools/gatediff/GateDump does the same on src/Wire.Core/Gates; run.sh compares.
-- arg[1] = the wire/gates directory, arg[2] = file list (one name per line, in load order)
local dummy = {}
setmetatable(dummy, {__index=function() return dummy end, __call=function() return dummy end})
-- vec0 / ang0 are never defined in the original files (nil in GMod)
local G = setmetatable({}, {__index=function(t,k) local v=_G[k]; if v~=nil then return v end if k=="vec0" or k=="ang0" or k=="Ent" then return nil end return dummy end})
G._G = G
G.CLIENT=false G.SERVER=true
G.AddCSLuaFile=function() end
-- GMod's additions to math / string / table (the ones the gate files use)
local gmath = setmetatable({
  Clamp=function(v,a,b) return math.min(math.max(v,a),b) end,
  Round=function(v,d) d=d or 0 local m=10^d return math.floor(v*m+0.5)/m end,
  Truncate=function(v,d) d=d or 0 local m=10^d return (v>=0 and math.floor(v*m) or math.ceil(v*m))/m end,
  Approach=function(c,t,i) local d=t-c if d>0 then return math.min(c+i,t) elseif d<0 then return math.max(c-i,t) end return t end,
  NormalizeAngle=function(a) return (a+180)%360-180 end,
  AngleDifference=function(a,b) local diff=((a-b)+180)%360-180 if diff<180 then return diff end return diff-360 end,
  Rand=function(a,b) return a end, random=function() return 0.5 end,
  BinToInt=function(s) return tonumber(s,2) end,
  IntToBin=function(n) local s="" while n>0 do s=(n%2)..s n=math.floor(n/2) end return s end,
  fmod=math.fmod,
}, {__index=math})
gmath.Rand=function(a,b) return a end
G.math = gmath
G.string = setmetatable({
  Explode=function(sep,s) if sep=="" then local t={} for i=1,#s do t[i]=s:sub(i,i) end return t end local r,i={},1 while true do local a,b=s:find(sep,i,true) if not a then r[#r+1]=s:sub(i) break end r[#r+1]=s:sub(i,a-1) i=b+1 end return r end,
  Trim=function(s) return (s:gsub("^%s*(.-)%s*$","%1")) end,
  Replace=function(str,a,b) local start,n=1,0 while true do local pos=string.find(str,a,start,true) if pos==nil then break end str=string.sub(str,1,pos-1)..b..string.sub(str,pos+#a) start=pos+#b n=n+1 if n>1000 then error("loop") end end return str end,
  Left=function(s,n) return s:sub(1,n) end, Right=function(s,n) return s:sub(-n) end,
  StartWith=function(s,p) return s:sub(1,#p)==p end, EndsWith=function(s,p) return p=="" or s:sub(-#p)==p end,
  ToTable=function(s) local t={} for i=1,#s do t[i]=s:sub(i,i) end return t end,
  Split=function(s,sep) return G.string.Explode(sep,s) end,
}, {__index=string})
G.table = setmetatable({Count=function(t) local n=0 for _ in pairs(t) do n=n+1 end return n end,
  Merge=function(a,b) for k,v in pairs(b) do a[k]=v end return a end, Copy=function(t) local r={} for k,v in pairs(t) do r[k]=v end return r end,
  HasValue=function(t,v) for _,x in pairs(t) do if x==v then return true end end return false end}, {__index=table})
G.bit = bit
G.CurTime = function() return 0 end
G.RealTime = G.CurTime
G.SysTime = G.CurTime
-- GMod: function IsValid(object) if not object then return false end local isvalid = object.IsValid if not isvalid then return false end return isvalid(object) end
G.IsValid = function(x)
  if not x then return false end
  if type(x) == "number" or x == true then error("attempt to index local 'object' (a " .. type(x) .. " value)") end
  if type(x) == "table" and rawget(x, "_mock") then return rawget(x, "_valid") end
  return false
end
G.print = function() end
G.Msg = G.print G.MsgN = G.print

-- Vector / Angle as the gates use them (double precision; GMod's are float32)
local Vmt, Amt = {}, {}
Vmt.__index = function(t, k)
  if k == "x" or k == 1 then return rawget(t, "_x") elseif k == "y" or k == 2 then return rawget(t, "_y") elseif k == "z" or k == 3 then return rawget(t, "_z") end
  return Vmt[k]
end
Vmt.__newindex = function(t, k, v) if k == "x" then rawset(t, "_x", v) elseif k == "y" then rawset(t, "_y", v) elseif k == "z" then rawset(t, "_z", v) end end
local function Vector(x, y, z) return setmetatable({_x = x or 0, _y = y or 0, _z = z or 0}, Vmt) end
local function isvector(v) return getmetatable(v) == Vmt end
Vmt.__add = function(a, b) return Vector(a.x + b.x, a.y + b.y, a.z + b.z) end
Vmt.__sub = function(a, b) return Vector(a.x - b.x, a.y - b.y, a.z - b.z) end
Vmt.__unm = function(a) return Vector(-a.x, -a.y, -a.z) end
Vmt.__mul = function(a, b)
  if type(a) == "number" then return Vector(a * b.x, a * b.y, a * b.z) end
  if type(b) == "number" then return Vector(a.x * b, a.y * b, a.z * b) end
  return Vector(a.x * b.x, a.y * b.y, a.z * b.z)
end
Vmt.__div = function(a, b) return Vector(a.x / b, a.y / b, a.z / b) end
Vmt.__eq = function(a, b) return a.x == b.x and a.y == b.y and a.z == b.z end
Vmt.__tostring = function(a) return string.format("%f %f %f", a.x, a.y, a.z) end
function Vmt.Length(a) return math.sqrt(a.x * a.x + a.y * a.y + a.z * a.z) end
function Vmt.LengthSqr(a) return a.x * a.x + a.y * a.y + a.z * a.z end
function Vmt.Dot(a, b) return a.x * b.x + a.y * b.y + a.z * b.z end
function Vmt.Cross(a, b) return Vector(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x) end
function Vmt.Distance(a, b) return (a - b):Length() end
function Vmt.GetNormalized(a) local l = a:Length() if l == 0 then return Vector(0, 0, 0) end return Vector(a.x / l, a.y / l, a.z / l) end
Vmt.GetNormal = Vmt.GetNormalized
function Vmt.Normalize(a) local n = a:GetNormalized() a.x, a.y, a.z = n.x, n.y, n.z end
function Vmt.Angle(a)
  local yaw, pitch
  if a.y == 0 and a.x == 0 then yaw = 0 pitch = a.z > 0 and 270 or 90
  else
    yaw = math.atan2(a.y, a.x) * 180 / math.pi if yaw < 0 then yaw = yaw + 360 end
    pitch = math.atan2(-a.z, math.sqrt(a.x * a.x + a.y * a.y)) * 180 / math.pi if pitch < 0 then pitch = pitch + 360 end
  end
  return Angle(pitch, yaw, 0)
end
Amt.__index = function(t, k)
  if k == "p" or k == "pitch" or k == 1 then return rawget(t, "_p") elseif k == "y" or k == "yaw" or k == 2 then return rawget(t, "_y") elseif k == "r" or k == "roll" or k == 3 then return rawget(t, "_r") end
  return Amt[k]
end
Amt.__newindex = function(t, k, v) if k == "p" or k == "pitch" then rawset(t, "_p", v) elseif k == "y" or k == "yaw" then rawset(t, "_y", v) elseif k == "r" or k == "roll" then rawset(t, "_r", v) end end
function Angle(p, y, r) return setmetatable({_p = p or 0, _y = y or 0, _r = r or 0}, Amt) end
local function isangle(v) return getmetatable(v) == Amt end
Amt.__add = function(a, b) return Angle(a.p + b.p, a.y + b.y, a.r + b.r) end
Amt.__sub = function(a, b) return Angle(a.p - b.p, a.y - b.y, a.r - b.r) end
Amt.__unm = function(a) return Angle(-a.p, -a.y, -a.r) end
Amt.__mul = function(a, b) if type(a) == "number" then a, b = b, a end return Angle(a.p * b, a.y * b, a.r * b) end
Amt.__div = function(a, b) return Angle(a.p / b, a.y / b, a.r / b) end
Amt.__eq = function(a, b) return a.p == b.p and a.y == b.y and a.r == b.r end
Amt.__tostring = function(a) return string.format("%.3f %.3f %.3f", a.p, a.y, a.r) end
local function basis(a)
  local d = math.pi / 180
  local sp, cp, sy, cy, sr, cr = math.sin(a.p * d), math.cos(a.p * d), math.sin(a.y * d), math.cos(a.y * d), math.sin(a.r * d), math.cos(a.r * d)
  local f = Vector(cp * cy, cp * sy, -sp)
  local r = Vector(-1 * sr * sp * cy + -1 * cr * -sy, -1 * sr * sp * sy + -1 * cr * cy, -1 * sr * cp)
  local u = Vector(cr * sp * cy + -sr * -sy, cr * sp * sy + -sr * cy, cr * cp)
  return f, r, u
end
function Amt.Forward(a) local f = basis(a) return f end
function Amt.Right(a) local _, r = basis(a) return r end
function Amt.Up(a) local _, _, u = basis(a) return u end
function Amt.Normalize(a) a.p = math.NormalizeAngle(a.p) a.y = math.NormalizeAngle(a.y) a.r = math.NormalizeAngle(a.r) end
function Vmt.Rotate(v, a) local f, r, u = basis(a) local x, y, z = v.x, v.y, v.z
  v.x, v.y, v.z = f.x * x - r.x * y + u.x * z, f.y * x - r.y * y + u.y * z, f.z * x - r.z * y + u.z * z end
G.Vector, G.Angle, G.isvector, G.isangle = Vector, Angle, isvector, isangle
-- GMod's type(): "Vector" / "Angle" / "Entity" / "Player" for userdata
G.type = function(v)
  if isvector(v) then return "Vector" elseif isangle(v) then return "Angle" end
  if type(v) == "table" and rawget(v, "_mock") then return rawget(v, "_player") and "Player" or "Entity" end
  return type(v)
end
G.WireLib = setmetatable({}, {__index=function() return dummy end})
G.WireLib.clampForce = function(v) return v end
-- the real WireLib.Trim / WireLib.UnitConv / WireLib.ConvertUnit, cut out of the original files
do
  local function slice(file, a, b)
    local i = 0 local out = {}
    for l in io.lines(file) do i = i + 1 if i >= a and i <= b then out[#out+1] = l end end
    return table.concat(out, "\n")
  end
  local root = arg[1] .. "/../"
  local src = "local string_byte, string_sub = string.byte, string.sub\n" .. slice(root .. "wireshared.lua", 81, 114) .. "\n" .. slice(root .. "server/wirelib.lua", 230, 306)
  local f = assert(loadstring(src, "@wirelib-slice")); setfenv(f, G); f()
end

-- Entity mock: every method answers with a value derived from its name and the entity id; GateDump/Program.cs derives the same values
-- from the return types of IGameEntity. A name missing here is a method the C# interface lacks or the Lua gate calls beyond it.
local function nameHash(name) local h = 0 for i = 1, #name do h = h + name:byte(i) end return h end
local mk = {
  num  = function(h) return (h % 13) * 0.75 + 0.5 end,
  int  = function(h) return h % 5 end,
  bool = function(h) return h % 2 == 0 end,
  str  = function(h) return "s" .. (h % 97) end,
  vec  = function(h) return Vector(h % 7, h % 5 - 2, h % 3 + 1) end,
  ang  = function(h) return Angle(h % 90, h % 180, h % 30) end,
  color = function(h) return {r = h % 256, g = (h * 3) % 256, b = (h * 7) % 256, a = 255} end,
}
local ET = {
  Health="num", WaterLevel="num", BoundingRadius="num", GetSkin="num",
  GetMoveType="int", LookupAttachment="int", EntIndex="int",
  IsNPC="bool", IsVehicle="bool", IsWorld="bool", IsWeapon="bool", IsPlayerHolding="bool", IsOnGround="bool", IsOnFire="bool",
  GetClass="class", GetModel="str", GetMaterial="str",
  GetPos="vec", GetForward="vec", GetRight="vec", GetUp="vec", GetVelocity="vec", EyePos="vec",
  LocalToWorld="vecarg", WorldToLocal="vecarg", GetAngles="ang", LocalToWorldAngles="angarg", WorldToLocalAngles="angarg", GetColor="color",
}
-- what only a Player has (the mock with id 2 is one)
local PL = { Armor="num", Frags="num", Deaths="num", TimeConnected="num", Team="int", InVehicle="bool", Crouching="bool", Alive="bool", Nick="str", SteamID="str", GetAimVector="vec" }
local PT = { GetPos="vec", GetAngles="ang", GetVelocity="vec", GetAngleVelocity="vec", IsMoveable="bool", GetMass="num", GetMassCenter="vec", GetInertia="vec", IsMotionEnabled="bool", LocalToWorld="vecarg", WorldToLocal="vecarg" }
local function mockval(ty, name, id, a)
  local h = nameHash(name) + id
  if ty == "false" then return false end
  if ty == "class" then return "prop_physics" end
  if ty == "vecarg" then return a + mk.vec(h) end
  if ty == "angarg" then return a + mk.ang(h) end
  return mk[ty](h)
end
local phys_of
local function mkmock(id, valid, isplayer)
  local M = {_mock = true, _valid = valid, _id = id, _player = isplayer}
  return setmetatable(M, {__tostring = function() return valid and "ENT" or "[NULL Entity]" end, __index = function(t, k)
    if k == "IsValid" then return function() return valid end end
    if k == "GetPhysicsObject" then return function() return phys_of(id) end end
    if k == "GetChildren" or (isplayer and k == "GetWeapons") then return function() return {} end end
    if k == "GetAttachments" or k == "GetAttachment" then return function() return nil end end
    -- GMod answers the NULL entity, never nil
    if k == "GetDriver" or (isplayer and (k == "GetVehicle" or k == "GetActiveWeapon")) then return function() return G.NULL end end
    if k == "SetColor" then return function() end end
    if k == "IsPlayer" then return function() return isplayer == true end end
    local ty = ET[k] or (isplayer and PL[k])
    if not ty then return nil end
    if k == "EntIndex" then return function() return id end end
    return function(self, a) return mockval(ty, k, id, a) end
  end})
end
function phys_of(id)
  local P = {_mock = true, _valid = true}
  return setmetatable(P, {__index = function(t, k)
    if k == "IsValid" then return function() return true end end
    if k == "ApplyForceCenter" or k == "ApplyForceOffset" or k:sub(1, 3) == "Set" then return function() end end
    local ty = PT[k]
    if not ty then return nil end
    return function(self, a) return mockval(ty, k, id, a) end
  end})
end
local ents = {mkmock(1, true, false), mkmock(2, true, true), mkmock(0, false, false)}
G.NULL = ents[3]
G.Entity = function() return G.NULL end
G.WireLib.GetOwner = function() return G.NULL end
G.team = {GetName = function() return "" end}
G.WireLib.CanPhysgun = function() return false end
G.WireLib.CanTool = function() return false end


local store, order, cur = {}, {}, "DEFAULT"
G.GateActions = setmetatable({}, {
  __call = function(t, s) cur = s or "DEFAULT" end,
  __newindex = function(t, k, v) if not v.group then v.group = cur end if not store[k] then order[#order+1] = k end store[k] = v end,
  __index = function(t, k) return store[k] end,
})

local dir, listf = arg[1], arg[2]
for name in io.lines(listf) do
  -- GMod's Lua accepts !, !=, && and ||; the plain LuaJIT does not
  local fh = assert(io.open(dir .. "/" .. name, "rb")); local src = fh:read("*a"); fh:close()
  src = src:gsub("!=", "~="):gsub("&&", " and "):gsub("||", " or "):gsub("!([%a_(])", "not %1")
  local f = assert(loadstring(src, "@" .. name)); setfenv(f, G)
  local ok, err = pcall(f)
  if not ok then print("LOADERR " .. name .. " " .. tostring(err)) end
end


local nums = {0, 1, -1, 0.5, 2, 3, -2.5, 10, 100, -7.25, 1e10, 1e-5, 255, 65536}
local vecs = {Vector(0,0,0), Vector(1,0,0), Vector(1,2,3), Vector(-1,-2.5,4), Vector(10,0,-10), Vector(0.5,0.5,0.5), Vector(3,4,0)}
local angs = {Angle(0,0,0), Angle(90,0,0), Angle(0,90,0), Angle(10,20,30), Angle(-45,180,-90), Angle(0,270,45)}
local arrs = {{}, {1,2,3}, {"a","bc"}, {Vector(1,2,3), Vector(0,0,0)}, {Angle(1,2,3)}, {ents[1], ents[3]}}
local strs = {"", "a", "abc", "Hello World", "123", "A,b,C", "  x "}
local function fmt(v)
  local t = type(v)
  if v == nil then return "nil" end
  if t == "number" then return tostring(v) end
  if t == "string" then return string.format("%q", v) end
  if t == "boolean" then return tostring(v) end
  if isvector(v) then return "V(" .. tostring(v.x) .. "," .. tostring(v.y) .. "," .. tostring(v.z) .. ")" end
  if isangle(v) then return "A(" .. tostring(v.p) .. "," .. tostring(v.y) .. "," .. tostring(v.r) .. ")" end
  if t == "table" and rawget(v, "_mock") then return rawget(v, "_valid") and ("E" .. rawget(v, "_id")) or "nil" end
  if t == "table" and v ~= dummy then
    local ks = {} for k in pairs(v) do ks[#ks+1] = k end
    table.sort(ks, function(a, b) return tostring(a) < tostring(b) end)
    local o = {} for _, k in ipairs(ks) do o[#o+1] = tostring(k) .. "=" .. fmt(v[k]) end
    return "{" .. table.concat(o, ",") .. "}"
  end
  return "?"
end
local function types_of(gate)
  local ts = {}
  for i, inp in ipairs(gate.inputs) do
    local t = (gate.inputtypes and gate.inputtypes[i]) or inp:match(":(%w+)$") or "NORMAL"
    ts[i] = t
  end
  return ts
end
local function tuples(ts)
  local pools = {}
  for i, t in ipairs(ts) do
    if t == "NORMAL" then pools[i] = nums elseif t == "STRING" then pools[i] = strs elseif t == "VECTOR" then pools[i] = vecs elseif t == "ANGLE" then pools[i] = angs elseif t == "ENTITY" then pools[i] = ents elseif t == "ARRAY" then pools[i] = arrs else return nil end
  end
  local n, out = #ts, {}
  if n == 0 then return {{}} end
  if n == 1 then for _, a in ipairs(pools[1]) do out[#out+1] = {a} end return out end
  if n == 2 then for _, a in ipairs(pools[1]) do for _, b in ipairs(pools[2]) do out[#out+1] = {a, b} end end return out end
  for i = 1, 60 do
    local tp = {}
    for j = 1, n do local p = pools[j] tp[j] = p[(i * 7 + j * 3) % #p + 1] end
    out[#out+1] = tp
  end
  return out
end

table.sort(order)
for _, key in ipairs(order) do
  local gate = store[key]
  local ts = types_of(gate)
  local tps = tuples(ts)
  if not tps then
    print(key .. " SKIP " .. table.concat(ts, ","))
  else
    local state = {GetPlayer = function() return G.NULL end}
    if gate.reset then pcall(gate.reset, state) end
    for _, a0 in ipairs(tps) do
      local a = {}
      for i = 1, #a0 do local x = a0[i] a[i] = (type(x) == "table" and (isvector(x) or isangle(x))) and setmetatable({_p=x._p,_y=x._y,_r=x._r,_x=x._x,_z=x._z}, getmetatable(x)) or x end
      local line = key .. " " .. fmt(a[1])
      for i = 2, #a do line = line .. "," .. fmt(a[i]) end
      local res
      if gate.output then
        res = {pcall(gate.output, state, unpack(a, 1, #ts))}
        if not res[1] then res = {"ERR"} end
      else res = {"NOOUT"} end
      local o = {}
      if res[1] == "ERR" or res[1] == "NOOUT" then o[1] = res[1] else
        local n = gate.outputs and #gate.outputs or 1
        for i = 2, math.max(n + 1, 2) do o[#o+1] = fmt(res[i]) end
      end
      local lab = "-"
      if gate.label then
        local outv
        if gate.outputs then outv = {} for i, nm in ipairs(gate.outputs) do outv[nm] = res[i+1] end else outv = res[2] end
        local ok, l = pcall(gate.label, outv, unpack(a, 1, #ts))
        lab = ok and fmt(l) or "ERR"
      end
      print(line .. " => " .. table.concat(o, ";") .. " | " .. lab)
    end
  end
end
