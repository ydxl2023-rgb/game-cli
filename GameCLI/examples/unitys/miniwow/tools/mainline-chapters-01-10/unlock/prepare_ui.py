"""Recover the original feature dialog inputs without entering Unity or writing source workbooks."""
import argparse
import datetime
import hashlib
import json
from pathlib import Path
import sys
import time

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
CLIENT = ROOT / 'client'
WORK = CLIENT / 'Library/GameCLI/MW054'
sys.path.insert(0, str(ROOT/'tools/first-battle/fidelity/exact'))
import decode_ui
from opening.audit_original_ui import package


def digest(file):
    return hashlib.sha256(file.read_bytes()).hexdigest()


def collect():
    main = decode_ui.load_package('main')
    common = decode_ui.load_package('common')
    def component(pid, name):
        return decode_ui.component(next(i for i in decode_ui.ITEMS[pid].values() if i['name'] == name))

    page = component(main, 'FeatureUnlockPage')
    item = component(main, 'FunctionLabel_2')
    blur = component(common, 'BlurBlackBG')
    children = page['children']
    assert children[8]['template'] == 'ui://' + main + item['id']
    assert children[8]['listLayout']['columnGap'] == 38
    assert item['width'] == 172 and item['height'] == 185
    assert len(page['transitions']) == 1 and page['transitions'][0]['name'] == 'in'
    assert all(t['kind'] in (2,4) and t.get('ease',5) in (5,25,26) for t in page['transitions'][0]['items'])
    images = {}
    archive = ROOT/'extracted-resources/assets/data/ui/atlas/common/common_fui.bytes'
    commons = {r['name']:r for r in package(archive, [])['images']}
    def add(key, folder, feature=0):
        path = ROOT / 'extracted-resources/fairygui' / folder / (key+'.png')
        record = json.loads(path.with_suffix('.json').read_bytes())
        sprite = record['sprite']
        assert not sprite['rotated'] and record['crop_orientation'] == 'upright'
        size = sprite['original_size']
        border = [0]*4
        if not feature:
            node = commons[key]
            assert size == [node['width'],node['height']]
            if 'scale9Grid' in node:
                x,y,w,h=node['scale9Grid']
                border=[x,size[1]-y-h,size[0]-x-w,y]
        images[key] = dict(feature=feature, source=path.relative_to(ROOT).as_posix(), sha256=digest(path),
                           size=size, offset=sprite['offset'], border=border,
                           target='Assets/Data/Widgets/Home/Unlock/'+path.name)
    for node in children+item['children']:
        if node['kind']==0:
            add(node['sourceName'],'Common/images')
    features = json.loads((HERE/'features.json').read_bytes())['sheets'][0]['rows']
    source = {row['ID']['value']:row for row in json.loads((ROOT/'research/config-study/tables/tbfeatureunlock.json').read_bytes())}
    for row in features:
        key = source[row['ID']]['Icon'].split('/')[-1]
        add(key,'FunctionIcon/FunctionIcon',row['ID'])
        assert images[key]['target'] == row['IconPath'] and images[key]['size'] == [86,92]
    assert len(images)==13 and len(features)==6
    return dict(page=page, item=item, blur=blur, images=images)


def install():
    identity=json.loads((CLIENT/'ProjectSettings/GameCLIProject.json').read_bytes())
    assert identity['projectId']=='p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3'
    assert identity['unityProjectId']=='83c29c9f-21c1-4597-9691-6707ca146fa7'
    run = WORK / datetime.datetime.now().strftime('feature-ui-%Y%m%d-%H%M%S')
    run.mkdir(parents=True)
    request=WORK/'feature-unlock.request'
    print(run,flush=True)
    for dry in (True,False):
        result=run/('dry.json' if dry else 'apply.json')
        stage=run/'stage.json'
        payload=dict(dryRun=dry,resultPath=str(result))
        stage.write_text(json.dumps(payload),encoding='utf8')
        stage.rename(request)
        for _ in range(900):
            if result.exists() and result.stat().st_size:
                break
            time.sleep(.2)
        else:
            if request.exists() and json.loads(request.read_bytes())==payload:
                request.unlink()
            raise TimeoutError(result)
        reply=json.loads(result.read_bytes())
        assert reply['ok'] and reply['dryRun']==dry and reply['assets']==13,reply
        if not dry:
            assert reply['metadata']['ok'] and reply['preview']['ok'] and reply['guid']
        print(result,flush=True)


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--apply',action='store_true')
    args=parser.parse_args()
    inputs=collect()
    path=HERE/'ui.json'
    if args.apply:
        assert json.loads(json.dumps(inputs))==json.loads(path.read_bytes())
        install()
    else:
        path.write_text(json.dumps(inputs,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
        print(path)
