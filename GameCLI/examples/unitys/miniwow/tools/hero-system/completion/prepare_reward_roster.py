"""Prepare existing UnityCLI Excel plans for the reward heroes. Does not edit workbooks.

World positions are offline town placements, independent of recruitment probabilities.
The additional ranger uses the original skill projection and measured display height.
"""
import argparse
import json
from pathlib import Path

from openpyxl import load_workbook
from prepare_playback_config import (PRODUCT, exported, hero_speed, new_play, original,
                                     play_fields, projectile)


def prepare(output, manifest=None, height=None, position=None):
    sheets = []
    heroes = original('hero')
    placements = {152: (16, -24.4, 35.3, -5.33), 153: (17, -25.6, 35.3, -5.33)}
    if manifest:
        placements = {135: (18, *position)}

    def add(file, name, rows):
        file = 'prop' + file + '.xlsx'
        book = load_workbook(PRODUCT / 'config' / file, read_only=True)
        fields = {cell.value for cell in book[name][2] if cell.value}
        book.close()
        existing = exported(name)
        for row in rows:
            assert row.keys() <= fields and (row['ID'] in existing or row.keys() == fields), name
        sheets.append(dict(file=file, sheet=name, fields=[], rows=rows))

    world, dispatch, ready = [], [], []
    for identity, (actor, x, y, z) in placements.items():
        assert all(k == identity or v['ActorID'] != actor for k, v in exported('RecruitHero').items())
        model = heroes[identity]['Model'][0].split('/')[0]
        path = f'Assets/Data/Scenes/FirstBattle/{model}/Skeleton.asset'
        world.append(dict(ID=identity, ActorID=actor, Model=model, SkeletonPath=path,
                          StartX=x, StartY=y, StartZ=z, EndX=x, EndY=y, EndZ=z))
        dispatch.append(dict(ID=identity, ActorID=actor, ReturnX=x, ReturnY=y, ReturnZ=z))
        ready.append(dict(ID=identity, WorldReady=True, BattleReady=True))
    add('Recruit', 'RecruitHero', world)
    add('ExploreDispatch', 'ExploreDispatchHero', dispatch)

    if manifest:
        evidence = json.loads(manifest.read_bytes())
        portrait = next(p for p in evidence['consumerPortraits'] if p['heroId'] == 135)
        assert portrait['body'] == exported('BlacksmithHero')[135]['BodyIconPath']
        add('Blacksmith', 'BlacksmithHero', [dict(ID=135, HeadIconPath=portrait['raw'],
                                                    HeadFramePath=portrait['frame'])])
        hero = heroes[135]
        skills = original('herostarmaptoskilllist')[135]['StarMapToSkillList'][str(hero['InitStar'])]
        active = original('heroskill')[skills[0]]
        assert len(skills) == 1 and active['SkillType']['value'] == 1
        play = original('skillplay')[active['PlayId']]
        assert play in evidence['plays'] and play['FireBullet']
        cast = new_play(play, exported('FightSkill'))
        cast.update(play_fields(play))
        # Both source records have identical timelines, including the initial muzzle flash.
        basic = original('skillplay')[hero['AttackPlayId']]
        assert dict(basic, ID=play['ID']) == play
        cast['CastDelay'] = cast['SourceCastDelay']
        if height is not None:
            assert height > 0
            add('Fight', 'FightPlay', [cast])
            add('Fight', 'FightProjectile', [projectile(play)])
            add('Fight', 'FightModelSkill', [dict(ID=135, SkillIDs=skills, BasicSkillID=0, InitialBuffIDs=[])])
            row = {k: False if isinstance(v, bool) else 0 for k, v in exported('FightModel')[137].items()}
            row.update(ID=135, AttackPlayID=hero['AttackPlayId'], SkillPlayID=play['ID'],
                       SkillID=active['ID'], SkillRounds=active['CD'], InitialSkillRound=active['InitCD'],
                       TradeType=hero['TradeType']['value'], Column=hero['Column'], Level=1,
                       RebirthPlayID=hero['RebirthPlayId'], DisplayHeight=height,
                       Speed=hero_speed(list(original('herolevel').values()), hero))
            add('Fight', 'FightModel', [row])
        else:
            ready[0].pop('BattleReady')

    add('Hero', 'HeroResource', ready)
    output.write_text(json.dumps(dict(sheets=sheets), indent=2), encoding='utf8')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('output', type=Path)
    parser.add_argument('--manifest', type=Path)
    parser.add_argument('--height', type=float)
    parser.add_argument('--position', type=float, nargs=3, default=(-26.8, 35.3, -5.33))
    args = parser.parse_args()
    prepare(args.output, args.manifest, args.height, args.position)
