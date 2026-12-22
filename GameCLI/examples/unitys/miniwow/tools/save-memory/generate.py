"""Emit direct typed code for IL2CPP. No serializer or runtime discovery for game saves."""
import json
import re
import sys
from pathlib import Path

data = json.load(sys.stdin)
models = data["types"]
scalar = set(data["enums"] + ["int", "long", "uint", "string", "float", "double", "bool", "byte",
                              "decimal", "ETaskConditionType", "ShopTradeReceipt"])
archive = {"HomeVillageSave": "lastFight", "ExploreRandomEventSave": "assembly",
           "ArenaRecord": "report", "CampaignRecord": "archive"}
root = Path(__file__).resolve().parents[2] / "client/Assets/Scripts/Systems/Home"
pending = ["Dictionary<int, Dictionary<int, int>>", "HomeSnapshot", "HomeVillageSave", "FightReport", "Dictionary<int, BlacksmithAttributes>"]
seen = set()
out = ["using System;", "using System.Collections.Generic;", "using Config;", "",
       "/// <summary>Typed copies and comparisons for local save records. Maintain with tools/save-memory.</summary>",
       "internal static class VillageCopy", "{"]


def simple(t):
    return t.rstrip("?") in scalar


def copy(t, expr):
    if simple(t):
        return expr
    if t.startswith("Config."):
        return f"FightConfigCopy.Row({expr})"
    return f"Copy({expr})"


def same(t, left, right):
    if simple(t) or t.startswith("Config.") or t == "ExploreHuntingSave":
        return f"{left} == {right}"
    return f"Same({left}, {right})"


def properties(t):
    model = models[t]
    rows = properties(model["base"]) if model["base"] else []
    rows.extend((re.sub(r",\s*", ", ", ty), name) for ty, name in model["members"]
                if name not in (archive.get(t), "reportId"))
    if t in archive and not t.endswith("Record"):
        rows.append(("long", "reportId"))
    return rows


while pending:
    t = pending.pop()
    if t in seen or simple(t) or t.startswith("Config."):
        continue
    seen.add(t)
    seq = t.endswith("[]")
    mapping = t.startswith("Dictionary<")
    unique = t.startswith("HashSet<")
    if seq or "<" in t:
        child = t[:-2] if seq else re.sub(r"^(Dictionary<[^,]+, *|List<|HashSet<)", "", t)[:-1]
        if child == t[:-1]:
            raise ValueError(t)
        pending.append(child)
        count = "Length" if seq else "Count"
        if simple(child):
            make = [f"return ({t})source.Clone();" if seq else f"return new {t}(source);"]
        elif mapping:
            make = [f"var copy = new {t}(source.Count);", "foreach (var pair in source)",
                    f"    copy.Add(pair.Key, {copy(child, 'pair.Value')});", "", "return copy;"]
        else:
            make = [f"var copy = new {t}(source.Count);" if not seq else
                    f"var copy = ({t})source.Clone();", f"for (int i = 0; i < source.{count}; i++)",
                    f"    copy.Add({copy(child, 'source[i]')});" if not seq else
                    f"    copy[i] = {copy(child, 'source[i]')};", "", "return copy;"]
        check = [f"if (left.{count} != right.{count})", "    return false;", ""]
        if unique:
            check.append("return left.SetEquals(right);")
        elif mapping:
            check.extend(["foreach (var pair in left)", "{", "    if (!right.TryGetValue(pair.Key, out var value)",
                          f"        || !({same(child, 'pair.Value', 'value')}))", "        return false;",
                          "}", "", "return true;"])
        else:
            check.extend([f"for (int i = 0; i < left.{count}; i++)", "{",
                          f"    if (!({same(child, 'left[i]', 'right[i]')}))",
                          "        return false;", "}", "", "return true;"])
    else:
        rows = properties(t)
        pending.extend(ty for ty, key in rows)
        ctor = "(source.laneId, source.round, source.heroAttacked, source.damage,\n            source.heroHp, source.enemyHp, source.waveId, source.slot)" if t == "FightAction" else ""
        make = [f"var copy = new {t}{ctor}", "{"] + [
            f"    {key} = {copy(ty, 'source.'+key)}," for ty, key in rows] + ["};"]
        if t in ("ArenaRecord", "CampaignRecord"):
            make.extend(["", "copy.RetainArchive(source);"])
        make.extend(["", "return copy;"])
        conditions = [same(ty, "left."+key, "right."+key) for ty, key in rows]
        if t.endswith("Record") and t in archive:
            conditions.append("left.reportId == right.reportId")
        check = ["return " + conditions[0]] + ["    && " + c for c in conditions[1:]]
        check[-1] += ";"
    out.extend(["    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>",
                '    /// <param name="source">Current record or collection.</param>',
                "    /// <returns>An independently editable value, preserving absence.</returns>",
                f"    internal static {t} Copy({t} source)", "    {", "        if (source == null)",
                "            return null;", ""])
    out.extend("        " + row if row else "" for row in make)
    out.extend(["    }", "", "    /// <summary>Compare saved fields without serializing or loading history.</summary>",
                '    /// <param name="left">Committed value.</param>',
                '    /// <param name="right">Proposed value.</param>',
                "    /// <returns>Whether this part needs no storage update.</returns>",
                f"    internal static bool Same({t} left,\n        {t} right)" if len(t) > 29 else f"    internal static bool Same({t} left, {t} right)", "    {",
                "        if (ReferenceEquals(left, right))", "            return true;",
                "        if (left == null || right == null)", "            return false;", ""])
    out.extend("        " + row if row else "" for row in check)
    out.extend(["    }", ""])
out[-1] = "}"
(root / "VillageCopy.cs").write_text("\n".join(out) + "\n", encoding="utf-8")
