-- AST dumper in the shared format (see E2Dump/Program.cs)
local d = ...
local E2Lib = G.E2Lib
local Parser = E2Lib.Parser
local Node, Token = Parser.Node, E2Lib.Tokenizer.Token
local Trace = E2Lib.Debug.Trace
local NV = Parser.Variant
local ops = {[NV.CompoundArithmetic]=2, [NV.ExprLogicalOp]=2, [NV.ExprBinaryOp]=2, [NV.ExprComparison]=2, [NV.ExprEquals]=2,
  [NV.ExprBitShift]=2, [NV.ExprArithmetic]=2, [NV.ExprUnaryOp]=1, [NV.ExprUnaryWire]=1}
local arity = {[NV.For]=5, [NV.Foreach]=6, [NV.Try]=4, [NV.Switch]=3, [NV.ExprDynCall]=3, [NV.Function]=5, [NV.While]=3, [NV.ExprLiteral]=2}
local dump
local function tbl(t, n)
  if t.name ~= nil and t.variadic ~= nil then -- Parameter
    local keys = {}
    for k in pairs(t) do keys[#keys+1] = k end table.sort(keys)
    local r = {}
    for _, k in ipairs(keys) do r[#r+1] = k .. "=" .. dump(t[k]) end
    return "{" .. table.concat(r, ", ") .. "}"
  end
  local max = n or 0
  if not n then for k in pairs(t) do if type(k) == "number" and k > max then max = k end end end
  local r = {}
  for i = 1, max do r[#r+1] = dump(t[i]) end
  return "{" .. table.concat(r, ", ") .. "}"
end
function dump(x, n)
  if x == nil then return "nil" end
  local ty = type(x)
  if ty == "boolean" then return tostring(x)
  elseif ty == "number" then return d.num(x)
  elseif ty == "string" then return '"' .. d.esc(x) .. '"' end
  local mt = getmetatable(x)
  if mt == Token then return "<" .. d.tok(x) .. ">"
  elseif mt == Trace then return "@" .. d.tr(x)
  elseif mt == Node then
    local data = x.data
    local o = ops[x.variant]
    if o then
      local c = {} for k, v in pairs(data) do c[k] = v end
      c[o] = "op:" .. (E2Lib.OperatorNames[c[o]] or "?")
      data = c
    end
    local body
    if type(data) == "table" and getmetatable(data) == nil then body = tbl(data, arity[x.variant]) else body = dump(data) end
    return "(" .. x:instr() .. " @" .. d.tr(x.trace) .. " " .. body .. ")"
  else return tbl(x, n) end
end
-- ops are strings "op:.." which dump would quote; patch for readability
local rawdump = dump
dump = function(x, n) local s = rawdump(x, n) return (s:gsub('"op:([^"]*)"', "op:%1")) end

return dump
