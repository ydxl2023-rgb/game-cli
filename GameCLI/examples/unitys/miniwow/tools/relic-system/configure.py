"""Build the numeric relic workbook once and check every exported value on later exports."""
import argparse
import json
from collections import defaultdict
from pathlib import Path

import openpyxl
from check import ROOT, table, check, index

SOURCE = ROOT / "config/propRelic.xlsx"


def projection():
    sheets = defaultdict(list)
    gate, = [f for f in table("featureunlock") if f["ID"]["value"] == 1024]
    gates = {g["Type"]["name"]:g["Value"] for g in gate["UnlockNeedCondition"]}
    setting, = table("global")
    reset = setting["RelicLevelResetConsumption"]
    sheets["RelicSetting"].append(dict(ID=1024, RequiredTask=gates["ChapterTask"],
        RequiredDay=gates["ServerDay"], FreeLimit=setting["RelicFreeMax"], ResetItem=reset["Id"],
        ResetCost=reset["Num"], ResetSeconds=setting["RelicLevelResetCooldown"],
        FragmentAmount=1, MaterialAmount=1, ConvertCost=1, ConvertAmount=1))
    definitions = index(table("relic"), "ID")
    conversions = {}
    for row in table("relicmaterialconvert"):
        for key in row["RelicIds"]:
            if key in conversions:
                raise ValueError(key)
            conversions[key] = row["ID"]
    for pool in table("explorationpack"):
        tiers = pool["RelicProb"]
        stones = pool["StoneProb"]
        unlock = pool["UnlockCondition"]
        sheets["RelicPool"].append(dict(ID=pool["Id"], TicketID=pool["CostID"], Price=pool["CostNum"],
            RequiredDay=max(gates["ServerDay"], unlock["Value"] if unlock else 0),
            Qualities=[row["Quality"]["value"] for row in tiers],
            WholeWeights=[row["FullRate"] for row in tiers], FragmentWeights=[row["FragRate"] for row in tiers],
            MaterialIDs=[row["Id"] for row in stones], MaterialWeights=[row["Num"] for row in stones]))
        for group in tiers:
            for drop in group["Relics"]:
                key = drop["DropID"]
                relic = definitions[key]
                fragment = relic["FragNum"]
                sheets["RelicDefinition"].append(dict(ID=key, PoolID=pool["Id"], Weight=drop["Num"],
                    Quality=relic["Quality"]["value"], FragmentID=fragment["Id"], Synthesis=fragment["Num"],
                    MaxLevel=relic["MaxLv"], MaxStar=relic["MaxStar"], ConvertID=conversions[key],
                    NameTextID=7900000 + key, FragmentNameTextID=7900000 + fragment["Id"],
                    ConvertNameTextID=7900000 + conversions[key]))
    effects = set()

    def attributes(values):
        ids = [v["AttributeID"] for v in values]
        effects.update(ids)
        return dict(AttributeIDs=ids, AttributeValues=[v["AttributeValue"] for v in values])

    def amounts(prefix, values):
        return {prefix+"IDs":[v["Id"] for v in values], prefix+"Amounts":[v["Num"] for v in values]}

    for row in table("reliclevelup"):
        sheets["RelicLevel"].append(dict(ID=row["ID"], Level=row["ResonanceLevel"],
            RequiredMap=row["RelicLevelUpCondition"]["Value"], **amounts("Cost", row["LevelUpConsumption"]),
            **amounts("Refund", row["Revert"]), **attributes(row["PassiveEffectBonus"])))
    for row in table("relicstarup"):
        sheets["RelicStar"].append(dict(ID=row["ID"], Star=row["StarTier"],
            **amounts("Cost", row["StarUpConsumption"]), **attributes(row["StarEffects"])))
    for row in table("relicset"):
        gate = row["UnlockCondition"]
        sheets["RelicSet"].append(dict(ID=row["ID"], Members=row["NeedRelic"],
            RequiredDay=gate["Value"] if gate else 1, NameTextID=7900000 + row["ID"]))
        for star, values in row["UnlockStarAttribute"].items():
            sheets["RelicSetEffect"].append(dict(ID=row["ID"]*1000+int(star), SetID=row["ID"],
                Star=int(star), **attributes(values)))
    catalog = index(table("attribute"), "ID")
    common = {v["AttributeType"]["value"]:k for k,v in catalog.items()
              if 4100 <= k < 4200 and v["Trade"]["value"] == 999}
    equipment = json.loads((ROOT/"client/Assets/Data/Jsons/Excels/BlacksmithAttributeConfig.bytes").read_bytes())
    for r in equipment["data"].values():
        key = r["ID"]
        if catalog[key]["Trade"]["value"] == 999 and 4100 <= key < 4200:
            check(catalog[key]["AttributeType"]["value"], r["TypeID"], key)
            common[r["TypeID"]] = key
    for key in sorted(effects):
        row = catalog[key]
        kind = row["AttributeType"]["value"]
        sheets["RelicAttribute"].append(dict(ID=key, Trade=row["Trade"]["value"],
            TypeID=kind, CommonID=common.get(kind, 0)))
    for row in table("crafting"):
        if row["ID"] in (190001, 190002, 190007):
            raw = row["RawMaterial"]
            sheets["RelicCraft"].append(dict(ID=row["ID"], CostIDs=[x["Id"] for x in raw],
                CostAmounts=[x["Num"] for x in raw]))
    check(len(sheets["RelicCraft"]), 3, "material recipes")
    for name, rows in sheets.items():
        index(rows, "ID")
    return sheets


def cell(value):
    if isinstance(value, list):
        return "{" + ",".join(map(str, value)) + "}" if value else None
    return value


def create(sheets, destination=SOURCE):
    book = openpyxl.Workbook()
    book.remove(book.active)
    for name, rows in sheets.items():
        sheet = book.create_sheet(name)
        sheet.append(list(rows[0]))
        sheet.append(list(rows[0]))
        sheet.append(["List<int>" if isinstance(v, list) else "int" for v in rows[0].values()])
        for row in rows:
            sheet.append([cell(value) for value in row.values()])
        sheet.freeze_panes = "B4"
    with destination.open("xb") as output:
        book.save(output)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--create", action="store_true")
    parser.add_argument("--verify", type=Path)
    args = parser.parse_args()
    sheets = projection()
    if args.create:
        create(sheets)
    if args.verify:
        for name, rows in sheets.items():
            data = json.loads((args.verify/"json"/(name+"Config.bytes")).read_bytes())["data"]
            check(len(data), len(rows), name)
            for row in rows:
                check(data[str(row["ID"])], row, (name, row["ID"]))
        from labels import verify
        def generated(name):
            data = json.loads((args.verify/"json"/(name+"Config.bytes")).read_bytes())["data"]
            return {int(k):v for k,v in data.items()}
        verify(generated("CommonText"), generated("Language"))
    print({key:len(rows) for key, rows in sheets.items()})
