"""Prepare the representative's explicit world binding through the existing Excel CLI.

Actor identity and town placement are product authoring, not original server rules.
No business C# branch is generated. Native navigation remains an acceptance check.
"""
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
TABLES = ROOT / 'client/Assets/Data/Jsons/Excels'


def table(name):
    return json.loads((TABLES / (name + 'Config.bytes')).read_bytes())['data']


def main():
    hero_id = 145
    recruit = table('RecruitHero')
    row = dict(recruit[str(hero_id)])
    assert row['ActorID'] == 0, 'Already bound: review the existing world placement before rerunning.'
    row.update(ActorID=max(value['ActorID'] for value in recruit.values()) + 1,
               Model='hero_20045', SkeletonPath='Assets/Data/Scenes/FirstBattle/hero_20045/Skeleton.asset',
               StartX=-22.0, StartY=35.3, StartZ=-5.33, EndX=-22.0, EndY=35.3, EndZ=-5.33)
    fields = [(key, 'string' if key in ('Model', 'SkeletonPath') else
               'float' if key.startswith(('Start', 'End')) else 'int') for key in row]
    dispatch = dict(ID=hero_id, ActorID=row['ActorID'],
                    ReturnX=row['EndX'], ReturnY=row['EndY'], ReturnZ=row['EndZ'])
    plan = dict(schema='miniwow-hero-completion/1', sheets=[
        dict(file='propRecruit.xlsx', sheet='RecruitHero', fields=fields, rows=[row]),
        dict(file='propExploreDispatch.xlsx', sheet='ExploreDispatchHero',
             fields=[(key, 'float' if key.startswith('Return') else 'int') for key in dispatch], rows=[dispatch])])
    output = ROOT / 'client/Library/GameCLI/HeroSystem/completion/world-plan.json'
    output.write_text(json.dumps(plan, ensure_ascii=False, indent=2), encoding='utf8')
    print(json.dumps(dict(output=str(output), heroId=hero_id, actorId=row['ActorID'])))


if __name__ == '__main__':
    main()
