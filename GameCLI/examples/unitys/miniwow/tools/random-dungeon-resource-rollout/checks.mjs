import {collectCode,collectStyleCode,collectAssetNaming,analyzeCode} from '../../../../../integrations/codex/server/verify-code.mjs';
import {writeFile} from 'node:fs/promises';
import {resolve} from 'node:path';
process.env.GAMECLI_CODE_VERIFY_DLL=resolve('../../../clis/code-verify/bin/Release/net8.0/CodeVerify.dll');
const base=resolve('client');
for (const [name,scope] of [['style',await collectStyleCode(base)],['naming',await collectAssetNaming(base)],['architecture',await collectCode(base,undefined,true)]]) {
  const result=await analyzeCode(scope.files,name==='style'?undefined:name);
  await writeFile('client/Library/GameCLI/MW073/'+name+'.json',JSON.stringify(result,null,2));
  const errors=result.issues.filter(i=>i.severity==='error');
  console.log(name, result.statistics, result.issues.length,errors.length,errors.slice(0,3));
}
