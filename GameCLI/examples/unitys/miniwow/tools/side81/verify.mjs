import {verifyCode,collectCode,analyzeCode} from '../../../../../integrations/codex/server/verify-code.mjs'
import {readFile,writeFile} from 'node:fs/promises'
import {resolve} from 'node:path'
process.env.GAMECLI_CODE_VERIFY_DLL=resolve('../../../clis/code-verify/bin/Release/net8.0/CodeVerify.dll')
const identity=async()=>({...JSON.parse(await readFile('client/ProjectSettings/GameCLIProject.json')),path:resolve('client')})
const report=await verifyCode({projectId:(await identity()).projectId},{unityBindings:{requireBinding:identity}})
await writeFile('client/Library/GameCLI/Side81/code.json',JSON.stringify(report))
console.log(report.status,report.evidenceDirectory,report.issues.filter(x=>x.severity==='error').slice(0,8))
const arch=await analyzeCode((await collectCode(resolve('client'),undefined,true)).files,'architecture')
await writeFile('client/Library/GameCLI/Side81/architecture.json',JSON.stringify(arch))
console.log(arch.issues.map(i=>i.rule))
