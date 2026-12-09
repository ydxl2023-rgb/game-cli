"""Extract existing Home responsibilities without changing their economic commit boundary."""
from migrate import *

S = CLIENT / 'Assets/Scripts'

def read(path):
    return (S / path).read_text(encoding='utf-8-sig')

def write(path, value):
    target = S / path
    target.parent.mkdir(parents=True, exist_ok=True)
    target.write_text(value.rstrip() + '\n', encoding='utf-8', newline='\r\n')

def method(source, name):
    match = re.search(r'^    (?:public|private|internal|protected) [^\n]*\b' + name + r'\(', source, re.M)
    assert match, name
    start = source.rfind('    /// <summary>', 0, match.start())
    pos = source.index('{', match.end())
    depth = 1
    end = pos + 1
    while depth:
        if source[end] == '{': depth += 1
        if source[end] == '}': depth -= 1
        end += 1
    return start, end, source[start:end]

def remove(source, name):
    start, end, value = method(source, name)
    return source[:start] + source[end:].lstrip('\n'), value

# Shared building definitions belong to the existing building domain.
building = read('Systems/Building/BuildingEntity.cs')
start = building.index('/// <summary>Resolved hospital service')
end = building.index('/// <summary>Owns village building levels', start)
service = building[start:end].replace('Resolved hospital service', 'Resolved building service')
service = service.replace('Medicine produced and consumed.', 'Product produced and consumed.')
service = service.replace('Treatment duration', 'Service duration').replace('Recovered health percentage.', 'Configured recovery percentage.')
write('Systems/Building/BuildingService.cs', service)
write('Systems/Building/BuildingEntity.cs', building[:start] + building[end:])

# Hero remains identity/projection. Hospital receives the original treatment rules.
hero = read('Systems/Hero/HeroEntity.cs')
hospital = []
for name in ['RequestTreatment', 'BeginTreatment', 'CompleteTreatment']:
    hero, value = remove(hero, name)
    value = value.replace('internal bool', 'internal static bool')
    value = value.replace('(HomeVillageSave next, BuildingService configuration)', '(HomeVillageSave next, HeroEntity hero, BuildingService configuration)')
    value = value.replace('    /// <param name="configuration">', '    /// <param name="hero">Committed hero projection.</param>\n    /// <param name="configuration">')
    for old, new in [('recovery !=', 'hero.recovery !='), ('configurationId ==', 'hero.configurationId =='), ('gold <', 'hero.gold <'), ('remainingSeconds >', 'hero.remainingSeconds >'), ('100, healthPercent +', '100, hero.healthPercent +')]:
        value = value.replace(old, new)
    hospital.append(value)
hero, first_recruit = remove(hero, 'Recruit')
write('Systems/Hero/HeroEntity.cs', hero)
collection = read('Systems/Hero/HeroCollectionEntity.cs')
collection, activate = remove(collection, 'ActivateReward')
write('Systems/Hero/HeroCollectionEntity.cs', collection)
first_recruit = first_recruit.replace('internal bool Recruit(HomeVillageSave next, Config.VillageSetting configuration)', 'internal static bool RecruitInitial(HomeVillageSave next, Config.VillageSetting configuration)').replace('configurationId != 0', 'next.heroId != 0')
activate = activate.replace('public void ActivateReward', 'public static void ActivateReward')
write('Systems/Recruit/RecruitEntity.Rewards.cs', 'using System;\nusing System.Linq;\n\n/// <summary>Applies original hero grants inside the existing village reward transaction.</summary>\npublic sealed partial class RecruitEntity\n{\n' + first_recruit + '\n\n' + activate + '\n}\n')
recruit = read('Systems/Recruit/RecruitEntity.cs').replace('public sealed class RecruitEntity :', 'public sealed partial class RecruitEntity :')
write('Systems/Recruit/RecruitEntity.cs', recruit)

village = read('Systems/Home/HomeVillageEntity.cs')
village = village.replace('hero.Recruit(next, configuration)', 'RecruitEntity.RecruitInitial(next, configuration)').replace('heroes.ActivateReward(', 'RecruitEntity.ActivateReward(')
for name in ['RequestTreatment','BeginTreatment','CompleteTreatment']:
    village = village.replace('hero.' + name + '(next, service)', 'HospitalEntity.' + name + '(next, hero, service)')
start = village.index('            case HomeVillageAction.Craft:')
end = village.index('            case HomeVillageAction.Heal:', start)
old_craft = village[start:end]
village = village[:start] + '            case HomeVillageAction.Craft:\n                if (!HospitalEntity.Craft(next, buildings, service, configuration))\n                    return false;\n                break;\n' + village[end:]
craft = """    /// <summary>Applies the existing medicine recipe to one detached village candidate.</summary>
    /// <param name="next">Candidate committed by the village aggregate.</param>
    /// <param name="buildings">Current building levels.</param>
    /// <param name="service">Current medicine and material values.</param>
    /// <param name="configuration">Original configured recipe quantities.</param>
    /// <returns>Whether the recipe was accepted.</returns>
    internal static bool Craft(HomeVillageSave next, BuildingEntity buildings, BuildingService service,
        Config.VillageSetting configuration)
    {
        if (buildings.Level(configuration.BuildingID) == 0
            || !next.items.TryGetValue(service.materialId, out long count) || count < configuration.MaterialCost)
            return false;

        next.items[service.materialId] -= configuration.MaterialCost;
        next.items.TryGetValue(service.productId, out long current);
        next.items[service.productId] = checked(current + configuration.OutputCount);
        next.crafts++;

        return true;
    }"""
write('Systems/Hospital/HospitalEntity.cs', 'using System;\nusing Oathx.Entity;\n\n/// <summary>Owns existing medicine and treatment rules without a second wallet or save.</summary>\npublic sealed class HospitalEntity : XEntity\n{\n' + craft + '\n\n' + '\n\n'.join(hospital) + '\n}\n')
write('Systems/Home/HomeVillageEntity.cs', village)

# Observations and automatic starter claim are not world navigation.
world = read('Systems/Home/HomeVillageRuntime.cs')
world, report = remove(world, 'ReportProgress')
write('Systems/Home/HomeVillageRuntime.cs', world)
write('Systems/Task/VillageTaskObservations.cs', 'using Oathx.Core;\nusing Oathx.Entity;\n\n/// <summary>Reports committed village observations through the existing task input contract.</summary>\npublic static class VillageTaskObservations\n{\n' + report + '\n}\n')
for path in (S).rglob('*.cs'):
    old = path.read_text(encoding='utf-8-sig')
    new = old.replace('HomeVillageRuntime.ReportProgress', 'VillageTaskObservations.ReportProgress')
    if new != old: path.write_text(new, encoding='utf-8', newline='\r\n')

# Tax data and candidate rules move to Tax; aggregate commits remain in Home.
dungeon = read('Systems/Home/HomeVillageEntity.Dungeon.cs')
a = dungeon.index('/// <summary>One hero')
b = dungeon.index('/// <summary>Random encounters')
write('Systems/Tax/TaxSave.cs', 'using System.Collections.Generic;\n\n' + dungeon[a:b])
dungeon = dungeon[:a] + dungeon[b:]
for name in ['SubmitHeroTax','ReceiveTax']:
    dungeon, value = remove(dungeon, name)
    # Keep original candidate validation, writes, checked arithmetic and receipt identities.
    rule = value.replace('public bool', 'internal static bool').replace('(int heroId,', '(HomeVillageSave next, int heroId,') if name == 'SubmitHeroTax' else value.replace('public bool', 'internal static bool').replace('(string receiptId, long amount)', '(HomeVillageSave next, string receiptId, long amount, int goldId)')
    rule = rule.replace('    /// <param name="heroId">', '    /// <param name="next">Detached atomic village candidate.</param>\n    /// <param name="heroId">') if name == 'SubmitHeroTax' else rule.replace('    /// <param name="receiptId">', '    /// <param name="next">Detached atomic village candidate.</param>\n    /// <param name="goldId">Configured player currency identity.</param>\n    /// <param name="receiptId">')
    rule = rule.replace('state.tax', 'next.tax').replace('        var next = Snapshot();\n', '').replace('        Commit(next);\n', '')
    rule = rule.replace('        Add(next, configuration.GoldID, amount);', '        next.items.TryGetValue(goldId, out long current);\n        next.items[goldId] = checked(current + amount);')
    globals()[name] = rule
    signature = value[:value.index('    {')]
    args = 'next, heroId, receiptId' if name == 'SubmitHeroTax' else 'next, receiptId, amount, configuration.GoldID'
    thin = signature + '    {\n        var next = Snapshot();\n        if (!TaxEntity.' + name + '(' + args + '))\n            return false;\n\n        Commit(next);\n\n        return true;\n    }'
    dungeon = dungeon.rstrip()[:-1] + thin + '\n}\n'
write('Systems/Home/HomeVillageEntity.Dungeon.cs', dungeon)
write('Systems/Tax/TaxEntity.cs', 'using Oathx.Entity;\n\n/// <summary>Validates and applies tax receipts inside the unique village transaction.</summary>\npublic sealed class TaxEntity : XEntity\n{\n' + SubmitHeroTax + '\n\n' + ReceiveTax + '\n}\n')

# Eligibility belongs to Recruit; following a world point remains Home presentation.
ui = read('Systems/Home/UI/UIHomeRecruitEntry.cs')
a = ui.index('            var step = Config.Excel.recruitStepConfig[steps[index]];')
b = ui.index('            Vector3 point = scene.GetScreenPoint(index);',a)
block = ui[a:b]
method_body = block.replace('            ', '        ').replace('steps[index]', 'stepId').replace('index < 2', 'resident').replace('bubbles[index].gameObject.SetActive(false);\n        \n        continue;', 'return false;')
# Preserve selection/check ordering without exposing scene widgets to the business entity.
method_body = """        var step = Config.Excel.recruitStepConfig[stepId];
        if (resident)
            step = FindStep(step.BuildingID, saved, tasks);

        if (step == null)
            return false;

        bool regular = (RecruitStepKind)step.Kind == RecruitStepKind.Call && saved.recruit.regularCount > 0;
        bool visible = tasks.IsClaimed(step.RequiredTaskID)
            && (regular || !saved.recruit.completed.Contains(step.ID));
        if ((RecruitStepKind)step.Kind == RecruitStepKind.Receive)
        {
            var definition = Config.Excel.recruitHeroConfig[step.HeroID];
            var actor = home.FindActor(definition.ActorID);
            visible &= actor.phase == ActorPhase.Waiting;
        }

        return visible;"""
method_text = '    /// <summary>Computes the existing recruitment interaction eligibility independently of its screen projection.</summary>\n    /// <param name="stepId">Authored interaction configuration.</param>\n    /// <param name="resident">Whether the original resident conversation selects the current step.</param>\n    /// <param name="saved">Detached village data.</param>\n    /// <param name="tasks">Current claimed prerequisites.</param>\n    /// <param name="home">Existing actor identity owner for arrival qualification.</param>\n    /// <returns>Whether the existing world bubble is available.</returns>\n    public bool CanShowWorldEntry(int stepId, bool resident, HomeVillageSave saved,\n        TaskCollectionEntity tasks, HomeEntity home)\n    {\n' + method_body + '\n    }'
recruit = read('Systems/Recruit/RecruitEntity.cs')
# Place the public operation before private methods.
m = re.search(r'^    /// <summary>[^\n]*\n(?:    ///[^\n]*\n)*    private ', recruit, re.M)
pos = m.start() if m else recruit.rfind('}')
recruit = recruit[:pos] + method_text + '\n\n' + recruit[pos:]
write('Systems/Recruit/RecruitEntity.cs', recruit)
ui = ui[:a] + '            bool visible = recruit.CanShowWorldEntry(steps[index], index < 2, saved, tasks, home);\n\n' + ui[b:]
write('Systems/Home/UI/UIHomeRecruitEntry.cs', ui)
print('Extracted Building/Hero/Hospital/Recruit/Tax rules and task observations')
