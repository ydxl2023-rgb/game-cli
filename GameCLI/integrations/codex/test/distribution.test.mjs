import test from 'node:test';
import assert from 'node:assert/strict';
import {mkdtemp,mkdir,writeFile,rm} from 'node:fs/promises';
import {tmpdir} from 'node:os';
import {join} from 'node:path';
import {collectHashes,sha256,importLibrary} from '../scripts/distribution-db.mjs';

test('release finds assets inside nested archived materials JSON without treating paths as hashes',()=>{
  const hash=sha256('image');
  assert.deepEqual([...collectHashes({scripts:[{content:JSON.stringify({files:[{assetId:hash}]})}],image:hash,path:'Assets/Image.png'})],[hash]);
});
test('release rejects corrupted blob before opening the target database',async()=>{
  const dir=await mkdtemp(join(tmpdir(),'gamecli-release-test-'));
  let connected=false;
  try{
    await mkdir(join(dir,'blobs'));
    const id=sha256('original');
    await writeFile(join(dir,'blobs',id),'tampered');
    await writeFile(join(dir,'library.json'),JSON.stringify({format:'gamecli-library/1',assets:[{id}],configurations:[]}));
    await assert.rejects(importLibrary(dir,'local',async()=>{connected=true;}),/Invalid library blob/);
    assert.equal(connected,false);
  }finally{await rm(dir,{recursive:true,force:true});}
});
test('release rejects a path traversal asset before connecting',async()=>{
  const dir=await mkdtemp(join(tmpdir(),'gamecli-release-test-'));
  try{
    await writeFile(join(dir,'library.json'),JSON.stringify({format:'gamecli-library/1',assets:[{id:'../secret'}],configurations:[]}));
    await assert.rejects(importLibrary(dir,'local',async()=>{throw Error('must not connect');}),/Invalid library blob/);
  }finally{await rm(dir,{recursive:true,force:true});}
});
