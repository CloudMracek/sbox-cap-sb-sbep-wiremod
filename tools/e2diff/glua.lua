-- GLua -> Lua 5.1 (LuaJIT) source converter, only for running the original Wiremod files under plain LuaJIT in tests:
-- // and /* */ comments, != && || !, and `continue` (as goto to a label placed before the loop's closing end).
-- Line structure is preserved so error lines stay valid. Returns the converted source.
return function(src)
  local out, n, i, len = {}, 0, 1, #src
  local function emit(s) n = n + 1 out[n] = s end
  local stack = {}        -- block frames: {kind=, id=, cont=}
  local pendingLoop = false
  local loopId = 0
  local function top() return stack[#stack] end
  local function nearestLoop() for k = #stack, 1, -1 do if stack[k].kind == "loop" then return stack[k] end if stack[k].kind == "func" then return nil end end end
  while i <= len do
    local c = src:sub(i, i)
    local c2 = src:sub(i, i + 1)
    if c2 == "--" then
      local lb = src:match("^%-%-%[(=*)%[", i)
      if lb then
        local close = "]" .. lb .. "]"
        local e = select(2, src:find(close, i, true)) or len
        emit(src:sub(i, e)) i = e + 1
      else
        local e = src:find("\n", i, true) or (len + 1)
        emit(src:sub(i, e - 1)) i = e
      end
    elseif c2 == "//" then
      local e = src:find("\n", i, true) or (len + 1)
      emit("--" .. src:sub(i + 2, e - 1)) i = e
    elseif c2 == "/*" then
      local e = select(2, src:find("*/", i + 2, true)) or len
      local body = src:sub(i, e)
      emit(body:gsub("[^\n]", ""))   -- keep only the newlines
      i = e + 1
    elseif c == '"' or c == "'" then
      local j = i + 1
      while j <= len do
        local d = src:sub(j, j)
        if d == "\\" then j = j + 2 elseif d == c then break else j = j + 1 end
      end
      emit(src:sub(i, j)) i = j + 1
    elseif c == "[" and src:match("^%[=*%[", i) then
      local lb = src:match("^%[(=*)%[", i)
      local e = select(2, src:find("]" .. lb .. "]", i, true)) or len
      emit(src:sub(i, e)) i = e + 1
    elseif c2 == "!=" then emit("~=") i = i + 2
    elseif c2 == "&&" then emit(" and ") i = i + 2
    elseif c2 == "||" then emit(" or ") i = i + 2
    elseif c == "!" then emit(" not ") i = i + 1
    elseif c:match("[%a_]") then
      local w = src:match("^[%w_]+", i)
      i = i + #w
      if w == "continue" then
        local lp = nearestLoop()
        if lp then lp.cont = true emit("goto __cont" .. lp.id) else emit(w) end
      elseif w == "function" then stack[#stack + 1] = {kind = "func"} emit(w)
      elseif w == "if" then stack[#stack + 1] = {kind = "if"} emit(w)
      elseif w == "while" or w == "for" then pendingLoop = true emit(w)
      elseif w == "do" then
        if pendingLoop then loopId = loopId + 1 stack[#stack + 1] = {kind = "loop", id = loopId} pendingLoop = false
        else stack[#stack + 1] = {kind = "do"} end
        emit(w)
      elseif w == "repeat" then loopId = loopId + 1 stack[#stack + 1] = {kind = "loop", id = loopId, rep = true} emit(w)
      elseif w == "until" then
        local f = table.remove(stack)
        if f and f.cont then emit(" ::__cont" .. f.id .. ":: ") end
        emit(w)
      elseif w == "end" then
        local f = table.remove(stack)
        if f and f.kind == "loop" and f.cont then emit(" ::__cont" .. f.id .. ":: ") end
        emit(w)
      else emit(w) end
    elseif c:match("%d") then
      local w = src:match("^0[xX][%x]+", i) or src:match("^%d*%.?%d+[eE][+-]?%d+", i) or src:match("^%d*%.?%d*", i)
      emit(w) i = i + #w
    else emit(c) i = i + 1 end
  end
  return table.concat(out)
end
