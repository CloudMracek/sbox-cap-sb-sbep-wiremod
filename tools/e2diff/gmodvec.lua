-- A Lua model of GMod's Vector and Angle (engine userdata, not in sources/), used only by the call differential (call_part.lua) so that
-- extension bodies that touch vectors can run under LuaJIT. Documented behaviour of the engine methods the extensions use; each addition
-- is made when a body needs it. type() answers "Vector"/"Angle" for these tables, as in GMod.
return function(G)
  local rawtype = type
  -- GMod's Vector and Angle store 32-bit floats
  local ffi = require("ffi")
  local f32buf = ffi.new("float[1]")
  local function f32(x) f32buf[0] = x return f32buf[0] end
  local VM, AM = {}, {}
  local V, A = {}, {}
  VM.__index = function(t, k) if k == 1 then return t.x elseif k == 2 then return t.y elseif k == 3 then return t.z end return V[k] end
  VM.__newindex = function(t, k, v) if k == 1 then k = "x" elseif k == 2 then k = "y" elseif k == 3 then k = "z" end if k == "x" or k == "y" or k == "z" then v = f32(v) end rawset(t, k, v) end
  AM.__index = function(t, k) if k == "pitch" then return t.p elseif k == "yaw" then return t.y elseif k == "roll" then return t.r elseif k == 1 then return t.p elseif k == 2 then return t.y elseif k == 3 then return t.r end return A[k] end
  AM.__newindex = function(t, k, v) if k == "pitch" then k = "p" elseif k == "yaw" then k = "y" elseif k == "roll" then k = "r" elseif k == 1 then k = "p" elseif k == 2 then k = "y" elseif k == 3 then k = "r" end if k == "p" or k == "y" or k == "r" then v = f32(v) end rawset(t, k, v) end
  local function Vector(x, y, z)
    if rawtype(x) == "table" and getmetatable(x) == VM then return setmetatable({x = x.x, y = x.y, z = x.z}, VM) end
    return setmetatable({x = f32(x or 0), y = f32(y or 0), z = f32(z or 0)}, VM)
  end
  local function Angle(p, y, r)
    if rawtype(p) == "table" and getmetatable(p) == AM then return setmetatable({p = p.p, y = p.y, r = p.r}, AM) end
    return setmetatable({p = f32(p or 0), y = f32(y or 0), r = f32(r or 0)}, AM)
  end
  VM.__add = function(a, b) return Vector(a.x + b.x, a.y + b.y, a.z + b.z) end
  VM.__sub = function(a, b) return Vector(a.x - b.x, a.y - b.y, a.z - b.z) end
  VM.__unm = function(a) return Vector(-a.x, -a.y, -a.z) end
  VM.__mul = function(a, b)
    if rawtype(a) == "number" then return Vector(a * b.x, a * b.y, a * b.z) end
    if rawtype(b) == "number" then return Vector(a.x * b, a.y * b, a.z * b) end
    return Vector(a.x * b.x, a.y * b.y, a.z * b.z)
  end
  VM.__div = function(a, b) return Vector(a.x / b, a.y / b, a.z / b) end
  VM.__eq = function(a, b) return a.x == b.x and a.y == b.y and a.z == b.z end
  VM.__tostring = function(a) return a.x .. " " .. a.y .. " " .. a.z end
  AM.__add = function(a, b) return Angle(a.p + b.p, a.y + b.y, a.r + b.r) end
  AM.__sub = function(a, b) return Angle(a.p - b.p, a.y - b.y, a.r - b.r) end
  AM.__unm = function(a) return Angle(-a.p, -a.y, -a.r) end
  AM.__mul = function(a, b)
    if rawtype(a) == "number" then return Angle(a * b.p, a * b.y, a * b.r) end
    if rawtype(b) == "number" then return Angle(a.p * b, a.y * b, a.r * b) end
    return Angle(a.p * b.p, a.y * b.y, a.r * b.r)
  end
  AM.__div = function(a, b) return Angle(a.p / b, a.y / b, a.r / b) end
  AM.__eq = function(a, b) return a.p == b.p and a.y == b.y and a.r == b.r end
  AM.__tostring = function(a) return a.p .. " " .. a.y .. " " .. a.r end
  function V:Dot(o) return self.x * o.x + self.y * o.y + self.z * o.z end
  function V:Cross(o) return Vector(self.y * o.z - self.z * o.y, self.z * o.x - self.x * o.z, self.x * o.y - self.y * o.x) end
  function V:LengthSqr() return self.x * self.x + self.y * self.y + self.z * self.z end
  function V:Length() return math.sqrt(self:LengthSqr()) end
  function V:Length2DSqr() return self.x * self.x + self.y * self.y end
  function V:Length2D() return math.sqrt(self:Length2DSqr()) end
  function V:Distance(o) return (self - o):Length() end
  function V:DistToSqr(o) return (self - o):LengthSqr() end
  function V:GetNormalized() local l = self:Length() if l == 0 then return Vector(0, 0, 0) end return Vector(self.x / l, self.y / l, self.z / l) end
  V.GetNormal = V.GetNormalized
  function V:Normalize() local l = self:Length() if l == 0 then self.x, self.y, self.z = 0, 0, 0 else self.x, self.y, self.z = self.x / l, self.y / l, self.z / l end end
  function V:IsZero() return self.x == 0 and self.y == 0 and self.z == 0 end
  function V:Zero() self.x, self.y, self.z = 0, 0, 0 end
  function V:Set(o) self.x, self.y, self.z = o.x, o.y, o.z end
  function V:Add(o) self.x, self.y, self.z = self.x + o.x, self.y + o.y, self.z + o.z end
  function V:Sub(o) self.x, self.y, self.z = self.x - o.x, self.y - o.y, self.z - o.z end
  function V:Mul(n) self.x, self.y, self.z = self.x * n, self.y * n, self.z * n end
  function V:Div(n) self.x, self.y, self.z = self.x / n, self.y / n, self.z / n end
  function V:Unpack() return self.x, self.y, self.z end
  function V:Angle()
    local x, y, z = self.x, self.y, self.z
    if y == 0 and x == 0 then return Angle(z > 0 and 270 or (z < 0 and 90 or 0), 0, 0) end
    local yaw = math.deg(math.atan2(y, x))
    local tmp = math.sqrt(x * x + y * y)
    return Angle(math.deg(math.atan2(-z, tmp)), yaw, 0)
  end
  function A:Forward()
    local p, y = math.rad(self.p), math.rad(self.y)
    return Vector(math.cos(p) * math.cos(y), math.cos(p) * math.sin(y), -math.sin(p))
  end
  function A:Right()
    local p, y, r = math.rad(self.p), math.rad(self.y), math.rad(self.r)
    local sp, cp, sy, cy, sr, cr = math.sin(p), math.cos(p), math.sin(y), math.cos(y), math.sin(r), math.cos(r)
    return Vector(-1 * sr * sp * cy + -1 * cr * -sy, -1 * sr * sp * sy + -1 * cr * cy, -1 * sr * cp)
  end
  function A:Up()
    local p, y, r = math.rad(self.p), math.rad(self.y), math.rad(self.r)
    local sp, cp, sy, cy, sr, cr = math.sin(p), math.cos(p), math.sin(y), math.cos(y), math.sin(r), math.cos(r)
    return Vector(cr * sp * cy + -sr * -sy, cr * sp * sy + -sr * cy, cr * cp)
  end
  local function norm(a) a = a % 360 if a > 180 then a = a - 360 end return a end
  function A:Normalize() self.p, self.y, self.r = norm(self.p), norm(self.y), norm(self.r) end
  function A:IsZero() return self.p == 0 and self.y == 0 and self.r == 0 end
  function A:Zero() self.p, self.y, self.r = 0, 0, 0 end
  function A:Set(o) self.p, self.y, self.r = o.p, o.y, o.r end
  function A:Unpack() return self.p, self.y, self.r end
  G.Vector, G.Angle = Vector, Angle
  local perm = G.__permissive_dummy_probe -- env.lua's catch-all dummy: the original harness reports it as a Vector
  G.type = function(x)
    if x == perm then return "Vector" end
    if rawtype(x) == "table" then local mt = getmetatable(x) if mt == VM then return "Vector" elseif mt == AM then return "Angle" end end
    return rawtype(x)
  end
  G.isvector = function(x) return getmetatable(x) == VM end
  G.isangle = function(x) return getmetatable(x) == AM end
  G.VectorMeta, G.AngleMeta = VM, AM
  function V:Rotate(a) -- Vector:Rotate(Angle): the engine rotates by the angle's basis (VectorRotate)
    local f, r, u = a:Forward(), a:Right(), a:Up()
    local x, y, z = self.x, self.y, self.z
    self.x, self.y, self.z = f.x * x - r.x * y + u.x * z, f.y * x - r.y * y + u.y * z, f.z * x - r.z * y + u.z * z
  end
  function V:ToColor() return {r = self.x, g = self.y, b = self.z, a = 255} end
  function A:RotateAroundAxis(axis, deg)
    local ax = axis:GetNormalized()
    local th = math.rad(deg)
    local c, sn = math.cos(th), math.sin(th)
    local function rot(v) return v * c + ax:Cross(v) * sn + ax * (ax:Dot(v) * (1 - c)) end
    local f, r, u = rot(self:Forward()), rot(self:Right()), rot(self:Up())
    local ang = f:Angle()
    local rr = ang:Right() local uu = ang:Up()
    local roll = math.deg(math.atan2(r:Dot(uu), r:Dot(rr)))
    self.p, self.y, self.r = ang.p, ang.y, roll
    return self
  end
  -- GMod's lua/includes/extensions/math.lua and table.lua (Lua, not in sources/), written from their documented behaviour
  local m = G.math
  function m.Clamp(n, lo, hi) return math.min(math.max(n, lo), hi) end
  function m.Round(n, idp) local mult = 10 ^ (idp or 0) return math.floor(n * mult + 0.5) / mult end
  function m.Truncate(n, p) p = p or 0 local f = 10 ^ p return n >= 0 and math.floor(n * f) / f or math.ceil(n * f) / f end
  function m.Approach(cur, target, inc) inc = math.abs(inc) if cur < target then return math.min(cur + inc, target) elseif cur > target then return math.max(cur - inc, target) end return target end
  function m.NormalizeAngle(a) return (a + 180) % 360 - 180 end
  function m.Remap(v, a, b, c, d) return c + (((v - a) / (b - a)) * (d - c)) end
  function m.Dist(x1, y1, x2, y2) return math.sqrt((x2 - x1) ^ 2 + (y2 - y1) ^ 2) end
  function m.IsNearlyEqual(a, b, tol) tol = tol or 0.001 return math.abs(a - b) <= tol end
  m.Rand = function(lo, hi) return lo + (hi - lo) * math.random() end
  local T = G.table
  function T.Copy(t, lookup)
    if t == nil then return nil end
    local c = {}
    setmetatable(c, getmetatable(t))
    for i, v in pairs(t) do
      if type(v) ~= "table" then c[i] = v else lookup = lookup or {} lookup[t] = c if lookup[v] then c[i] = lookup[v] else c[i] = T.Copy(v, lookup) end end
    end
    return c
  end
  function T.Empty(t) for k in pairs(t) do t[k] = nil end end
  function T.Count(t) local n = 0 for _ in pairs(t) do n = n + 1 end return n end
  function T.IsEmpty(t) return next(t) == nil end
end
