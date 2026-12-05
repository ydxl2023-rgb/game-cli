-- Read the published v0 client tables using the same Lua 5.1 number and key semantics.
local root, output = arg[1], assert(io.open(arg[2], "wb"))
local function loadfileat(path) dofile(root .. "/" .. path .. ".lua") end
loadfileat("common/define")
loadfileat("common/define_enum_const")
loadfileat("common/define_attr_const")
for _, name in ipairs({"attr","buff","character","const","item","language","local","play_mode","scene","system"}) do
    loadfileat("client/define_" .. name)
end
local function quote(s)
    return '"' .. s:gsub('[%z\1-\31\\"]', function(c)
        if c == '"' or c == '\\' then return '\\' .. c end
        return string.format('\\u%04x', c:byte())
    end) .. '"'
end
local function json(v)
    if type(v) == "string" then return quote(v) end
    if type(v) == "number" then return string.format("%.17g", v) end
    if type(v) ~= "table" then return tostring(v) end
    local fields, array, count = {}, true, 0
    for k in pairs(v) do
        count = count + 1
        if type(k) ~= "number" or k < 1 or k % 1 ~= 0 then array = false end
    end
    if array and #v == count then
        for i = 1,count do fields[i] = json(v[i]) end
        return "[" .. table.concat(fields,",") .. "]"
    end
    for k,value in pairs(v) do table.insert(fields, quote(tostring(k)) .. ":" .. json(value)) end
    table.sort(fields)
    return "{" .. table.concat(fields,",") .. "}"
end
for i = 3,#arg do
    local name = arg[i]
    local file = name:gsub("(%l)(%u)", "%1_%2"):lower()
    loadfileat("client/prop_" .. file)
    local prefix = "prop" .. name
    local keys, rows = resmng[prefix .. "Key"], resmng[prefix .. "Data"]
    for id,row in pairs(rows) do
        local data = {}
        for key,idx in pairs(keys) do data[key] = row[idx] end
        output:write(json({name,id,data}), "\n")
    end
    output:write(json({name,"fields",keys}), "\n")
end
for _,lang in ipairs({"cn","en","kr","cntc"}) do
    loadfileat("client/prop_lang_" .. lang)
    for id,value in pairs(resmng.propLang) do output:write(json({"Text",id,lang,value}), "\n") end
end
output:close()
local source = os.getenv("RPG3X_XLS_CHECK")
if source then
    local mismatches, checked = 0, 0
    local langs = {}
    for _,lang in ipairs({"cn","en","kr","cntc"}) do
        loadfileat("client/prop_lang_" .. lang)
        langs[lang:upper()] = resmng.propLang
    end
    resmng.check = function(name,id,row)
        local keys = resmng["prop" .. name .. "Key"] or {CN=true, EN=true, KR=true, CNTC=true}
        for field,index in pairs(keys) do
            if field ~= "ID" then
                local expected
                if name == "LegacyLanguage" then expected = langs[field][id]
                else expected = resmng["prop" .. name .. "Data"][id][index] end
                checked = checked + 1
                local actual = row[field]
                if json(expected) ~= json(actual) then
                    mismatches = mismatches + 1
                    if mismatches <= 20 then print(name,id,field,json(expected),json(actual)) end
                end
            end
        end
    end
    setfenv(assert(loadfile(source)),resmng)()
    print("Fields checked",checked,"differences",mismatches)
end
