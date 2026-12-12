"""Prepare exact declared atlas sprites, original padding and image scaling fields for settlement authoring."""
from pathlib import Path
import hashlib
import json
import sys
from PIL import Image

HERE = Path(__file__).resolve().parent
SOURCE = Path('D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow')
sys.path.insert(0, str(SOURCE / 'tools'))
from fairy_catalog import Reader, parse


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def extensions(path):
    reader = Reader(path.read_bytes())
    reader.read('I'); reader.read('I'); assert not reader.read('B')
    reader.string(); reader.string(); reader.pos += 20
    start = reader.pos
    reader.seek(start,4)
    reader.strings = [reader.string() for _ in range(reader.read('I'))]
    if reader.seek(start,5):
        for _ in range(reader.read('I')):
            index = reader.read('H'); reader.strings[index] = reader.string(reader.read('I'))
    reader.seek(start,1)
    result = {}
    for _ in range(reader.read('H')):
        length = reader.read('I'); end = reader.pos + length
        kind = reader.read('B'); identity = reader.s()
        reader.s(); reader.s(); reader.s(); reader.read('B'); reader.read('i'); reader.read('i')
        if kind == 0:
            option = reader.read('B')
            grid = [reader.read('i') for _ in range(4)] if option==1 else None
            tile = reader.read('i') if option==1 else 0
            result[identity] = {'scaleOption':option,'scale9Grid':grid,'tileGridIndice':tile,'smoothing':bool(reader.read('B'))}
        reader.pos = end
    return result


def walk(value):
    yield value
    if isinstance(value,dict):
        for item in value.values(): yield from walk(item)
    if isinstance(value,list):
        for item in value: yield from walk(item)


def main():
    source = json.loads((HERE/'settlement-ui-source.json').read_text(encoding='utf8'))
    required = set()
    for value in walk(source['components']):
        if isinstance(value,str) and value.startswith('ui://'):
            required.add((value[5:13],value[13:]))
        if isinstance(value,dict) and value.get('source') and value.get('package'):
            required.add((value['package'],value['source']))
    for item in source['imageItems']:
        if item['name'] in ['Function_4','Function_42','Function_51','Function_52','fight_bg_17','fight_bg_20','fight_bg_20_0']:
            required.add((item['package'],item['id']))
    prepared = HERE/'prepared-settlement'; prepared.mkdir(exist_ok=True)
    imports = []
    names = set()
    for package_id,info in source['packages'].items():
        package = info['name'].lower()
        root = HERE/'recovery' if package=='dungeon' else SOURCE
        path = root/f'extracted-resources/assets/data/ui/atlas/{package}/{package}_fui.bytes'
        assert digest(path)==info['sha256']
        data = parse(path)
        items = {item['id']:item for item in data['items']}
        extension = extensions(path)
        for sprite in data['sprites']:
            identity = sprite['item_id']
            if (package_id,identity) not in required: continue
            item = items[identity]
            assert item['name'] not in names, 'Destination image-name collision: '+item['name']
            names.add(item['name'])
            atlas = items[sprite['atlas_id']]
            atlas_path = path.parent/(package+'_'+Path(atlas['file']).stem+'.png')
            if not atlas_path.exists():
                candidates=list(path.parent.glob('*'+Path(atlas['file']).stem+'.png'))
                assert len(candidates)==1,(atlas_path,candidates)
                atlas_path=candidates[0]
            x,y,w,h=sprite['rect']
            crop=Image.open(atlas_path).convert('RGBA').crop((x,y,x+w,y+h))
            if sprite['rotated']: crop=crop.transpose(Image.Transpose.ROTATE_90)
            image=Image.new('RGBA',tuple(sprite['original_size']))
            image.alpha_composite(crop,tuple(sprite['offset']))
            output=prepared/(item['name']+'.png'); image.save(output)
            imports.append({'package':package_id,'itemId':identity,'name':item['name'],
                            'source':str(atlas_path),'sourceSha256':digest(atlas_path),
                            'packageSha256':digest(path),'sprite':sprite,'extension':extension.get(identity),
                            'output':str(output),'outputSha256':digest(output),
                            'destination':'Assets/Data/Widgets/Battle/Settlement/'+output.name})
    portrait=SOURCE/'extracted-resources/assets/data/ui/fullbody/conversation_hero_20029.png'
    target=prepared/'Conversation_hero_20029.png'; target.write_bytes(portrait.read_bytes())
    imports.append({'package':'FullBody','itemId':'Conversation_hero_20029','name':'Conversation_hero_20029',
                    'source':str(portrait),'sourceSha256':digest(portrait),'output':str(target),'outputSha256':digest(target),
                    'destination':'Assets/Data/Widgets/Battle/Settlement/'+target.name})
    (HERE/'settlement-image-imports.json').write_text(json.dumps(imports,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
    print(json.dumps({'imports':len(imports),'source':'Exact declared atlas rect/rotation/offset/scale9; no Unity writes'}))


if __name__=='__main__': main()
