"""Build native import inputs and staged Excel plans for the two new level-one pool heroes."""
import json
import subprocess
from recover import BASE, ROOT, WORK, native, sys
from prepare_playback_config import original, exported, hero_speed, new_play, projectile, play_fields
import prepare_consumer_bindings as portraits

ids = (137, 141)
heroes = original('hero')
plays = original('skillplay')
skills = original('heroskill')
levels = list(original('herolevel').values())
mappings = original('herostarmaptoskilllist')
art = json.loads((ROOT/'tools/hero-system/ui/hero-assets.json').read_bytes())
image = 'Assets/Data/Widgets/Hero/Images/'
input_path = WORK/'representative-resources.json'
folder = WORK/'recovery/research/downloaded-bundles'
def save(path, obj):
    path.write_text(json.dumps(obj, ensure_ascii=False, indent=2)+'\n',encoding='utf8')

def stage():
    report = dict(models=[], businessRepresentatives=list(ids), deployment=[], installedCastMappings=[],
                  audioImports=[], recruitEffectImports={'assets':[]}, reusedEffects={})
    selected = set()
    for identity in ids:
        hero = heroes[identity]
        name = hero['FightModel'][0].split('/')[0]
        bundle = next(folder.glob('assets_data_spines_' + name + '_*.bundle'))
        row = native.native(bundle, 'assets/data/spines/' + hero['FightModel'][0] + '.prefab')
        source = WORK/'recovery/extracted-resources/assets/data/spines'/name
        scale = source/(name+'_skeletondata.asset.json')
        row.update(name=name, heroId=identity, column=hero['Column'], imports=[],
                   skeletonScale=json.loads(scale.read_bytes())['scale'], skeletonSourceSha256=native.digest(scale))
        for suffix in ['.png','.atlas.txt','.skel.bytes']:
            path = source/(name+suffix)
            row['imports'].append(dict(source=str(path),sha256=native.digest(path),
                destination='Assets/Data/Scenes/FirstBattle/'+name+'/'+path.name))
        report['models'].append(row)
        q = hero['HeroQuality']['value']
        report['deployment'].append(dict(heroId=identity,body=image+hero['BodyIcon'].split('/')[-1]+'.png',
            half=image+hero['HalfIcon'].split('/')[-1]+'.png',frame=image+art['cards'][q]+'.png',
            ribbon=image+art['ribbons'][q]+'.png'))
        selected.add(hero['AttackPlayId'])
        for star in mappings[identity]['StarMapToSkillList'].values():
            selected.update(skills[k]['PlayId'] for k in star if skills[k]['PlayId'])
    names=set()
    for i in sorted(selected):
        p=plays[i]
        names.update(c['Name'] for c in p['Particles'])
        if p['HitParticle']: names.add(p['HitParticle']['Name'])
        if p['BulletParam']: names.add(p['BulletParam']['Particle'])
        for s in p['Sounds']:
            key=s['Name']
            path='Assets/Data/Widgets/Battle/Sounds/'+key+'.wav'
            if not any(r['key']==key for r in report['audioImports']):
                report['audioImports'].append(dict(key=key,source=str(ROOT/'client'/path),destination=path,
                    sha256=native.digest(ROOT/'client'/path)))
    report['plays']=[plays[k] for k in sorted(selected) if k not in exported('FightPlay')]
    report['particles']=sorted(names)
    dest = 'Assets/Data/Widgets/Battle/RecoveredSkills/'
    missing=[]
    for name in sorted(names):
        dst=dest+name.split('/')[-1]+'.prefab'
        if (ROOT/'client'/dst).exists():
            report['reusedEffects'][name]=dict(path=dst,sha256=native.digest(ROOT/'client'/dst))
        else: missing.append(name)
    if missing:
        subprocess.run([sys.executable,'-B','-X','utf8',str(ROOT/'tools/prebattle-fidelity/collect-effects.py'),
            *missing,'--folder',dest.rstrip('/'),'--mesh-identity-paths','--bundle-directory',str(folder),
            '--output-root', str(WORK/'staging'), '--evidence-prefix',str(WORK/'effects')],check=True)
        report['effectImports']=json.loads((WORK/'effects-imports.json').read_bytes())
        for r in report['effectImports']['assets']:
            r['source']=str(WORK/'staging/client'/r['destination'])
    else:
        save(WORK/'effects-source.json',[])
        report['effectImports']=dict(assets=[])
    save(WORK/'recruit-source.json',[])
    for field,file in [('effectSource','effects-source.json'),('recruitEffectSource','recruit-source.json')]:
        report[field]=str(WORK/file)
        report[field+'Sha256']=native.digest(WORK/file)
    save(input_path, report)
    portraits.HERE=WORK
    portraits.WORK=WORK/'portraits'
    portraits.main()
    report=json.loads(input_path.read_bytes())
    for row in report['models']+[report['effectImports'],report]:
        for r in row.get('imports',row.get('assets',row.get('consumerImports',[]))):
            dst=ROOT/'client'/r['destination']
            assert native.digest(native.Path(r['source']))==r['sha256'] and (not dst.exists() or native.digest(dst)==r['sha256']),dst
    for row in report['deployment']:
        for name in ('half','body','frame','ribbon'):
            assert (ROOT/'client'/row[name]).exists(),row
    print('Native inputs',input_path)
if __name__=='__main__': stage()


