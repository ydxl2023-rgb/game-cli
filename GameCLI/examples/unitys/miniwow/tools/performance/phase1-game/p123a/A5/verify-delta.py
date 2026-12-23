from pathlib import Path
import json,collections
base=Path(__file__).parent
for mode in ['code','architecture']:
    def load(stage):
        data=json.loads((base.parent/f'{stage}-{mode}.json').read_text(encoding='utf-8-sig'))
        print(stage, data.get('status'),data.get('statistics'))
        return collections.Counter((v['file'],v['rule'],v['message']) for v in data.get('issues',[]))
    a=load('A4'); b=load('A5')
    print('extra',b-a,'removed',a-b)
