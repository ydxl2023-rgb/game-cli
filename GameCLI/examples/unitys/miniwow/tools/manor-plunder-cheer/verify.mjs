import {readFile} from 'node:fs/promises';
import {resolve} from 'node:path';
import {verifyCode} from '../../../../../integrations/codex/server/verify-code.mjs';
import {verifyArchitecture} from '../../../../../integrations/codex/server/verify-architecture.mjs';
const path=resolve("client");
const stamp=Date.now();
process.env.GAMECLI_CODE_VERIFY_DLL=resolve("../../../clis/code-verify/bin/Release/net8.0/CodeVerify.dll");
const identity=async()=>JSON.parse(await readFile(path+"/ProjectSettings/GameCLIProject.json","utf8"));
const {projectId,unityProjectId}=await identity();
const local={unityBindings:{async requireBinding(id){
 const current=await identity();
 if(id!==current.projectId||current.unityProjectId!==unityProjectId)throw Error('Identity mismatch');
 return {...current,path};
}}};
for(const system of process.argv.slice(2)){
 const output=path+"/Library/GameCLI/ManorPlunderCheer/check-"+stamp+"-"+system+".json";
 await (system==='architecture'?verifyArchitecture:verifyCode)({projectId,system:system==='all'?undefined:system,output},local);
 const r=JSON.parse(await readFile(output));
 console.log(system,r.status,r.issues.filter(i=>i.severity==='error'||i.rule==='OXA001').slice(0,12));
}

