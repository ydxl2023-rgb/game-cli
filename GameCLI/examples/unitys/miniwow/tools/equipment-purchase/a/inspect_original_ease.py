"""Read the retained original FairyGUI enum contract; metadata has no native method bodies."""
from pathlib import Path
import hashlib
import json
import struct

ROOT=Path(__file__).resolve().parents[3]
HERE=Path(__file__).resolve().parent
source=ROOT/'extracted-resources/webdata/Il2CppData/Metadata/global-metadata.dat'
data=source.read_bytes()
assert struct.unpack_from('<II',data)==(0xFAB11BAF,31)
header=struct.unpack_from('<62i',data,8)
tables={i//2:(header[i],header[i+1]) for i in range(0,62,2)}
string_base,string_size=tables[2]
type_base,type_size=tables[19]
image_base,image_size=tables[20]
field_base,field_size=tables[11]
method_base,method_size=tables[5]
defaults_base,defaults_size=tables[7]
values_base,_=tables[8]
def text(index):
    start=string_base+index
    return data[start:data.index(b'\0',start)].decode('utf8')
defaults={}
for i in range(defaults_size//12):
    field,type_index,offset=struct.unpack_from('<3i',data,defaults_base+i*12)
    defaults[field]=(type_index,offset)
records=[]
for i in range(type_size//88):
    row=struct.unpack_from('<16i8H2I',data,type_base+i*88)
    name=text(row[0])
    if name not in ('EaseType','EaseManager','Bounce'):
        continue
    fields=[]
    for j in range(row[18]):
        index=row[8]+j
        field=struct.unpack_from('<3i',data,field_base+index*12)
        entry={'name':text(field[0]),'index':index}
        if index in defaults and defaults[index][1]>=0:
            offset=values_base+defaults[index][1]
            if name=='EaseType':
                # v31 metadata uses compressed signed integers; these enum values fit one byte.
                encoded=data[offset]
                assert encoded<128 and encoded%2==0
                entry['int32Value']=encoded//2
            else:
                entry['float32Value']=struct.unpack_from('<f',data,offset)[0]
        fields.append(entry)
    methods=[]
    for j in range(row[16]):
        method=struct.unpack_from('<7i4H',data,method_base+(row[9]+j)*36)
        methods.append({'name':text(method[0]),'parameterCount':method[-1],'token':hex(method[6])})
    records.append({'index':i,'name':name,'namespace':text(row[1]),'fields':fields,'methods':methods})
result={'source':str(source.relative_to(ROOT)),'sha256':hashlib.sha256(data).hexdigest(),
        'methodBodiesPresent':False,'types':records}
(HERE/'original-ease-contract.json').write_text(json.dumps(result,indent=2),encoding='utf8')
print(json.dumps(result,indent=2))
