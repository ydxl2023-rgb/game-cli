/** Re-evaluate the known Unity branches with the unchanged GameCLI architecture analyzer. */
import {collectCode,analyzeCode} from '../../../../../integrations/codex/server/verify-code.mjs';
import {createHash} from 'node:crypto';
import {writeFile,readFile} from 'node:fs/promises';
import {resolve} from 'node:path';
import assert from 'node:assert/strict';

process.env.GAMECLI_CODE_VERIFY_DLL=resolve('../../../clis/code-verify/bin/Release/net8.0/CodeVerify.dll');
const base=resolve('client');
const scope=await collectCode(base,undefined,true);
const hash=s=>createHash('sha256').update(s).digest('hex');
const expected=new Set((await analyzeCode(scope.files,'architecture')).issues.map(i=>{
    assert.equal(i.rule,'OXA_CONDITIONAL');
    return i.file;
}));
assert.equal(expected.size,10);
const report={analyzer:hash(await readFile(process.env.GAMECLI_CODE_VERIFY_DLL)),source:hash(JSON.stringify(scope.files)),profiles:[]};
for(const symbols of [[],['UNITY_EDITOR'],['DEVELOPMENT_BUILD'],['UNITY_EDITOR','MINIWOW_OFFLINE'],['MINIWOW_OFFLINE']]){
    const changes=[];
    const files=scope.files.map(f=>{
        const stack=[];
        let enabled=true;
        let count=0;
        const content=f.content.split('\n').map(line=>{
            const directive=line.trim();
            if(/^#(if|elif)\b/.test(directive)){
                const condition=directive.slice(directive.indexOf(' ')+1);
                assert(/^[!A-Z_]+( (?:&&|\|\|) [!A-Z_]+)*$/.test(condition),condition);
                const test=condition.split(' || ').some(group=>group.split(' && ').every(term=>{
                    const key=term.replace(/^!/,'');
                    assert(['UNITY_EDITOR','MINIWOW_OFFLINE','DEVELOPMENT_BUILD'].includes(key),key);
                    return symbols.includes(key)!==term.startsWith('!');
                }));
                if(directive.startsWith('#elif')){
                    const top=stack.at(-1);
                    assert(top&&!top.other);
                    enabled=top.parent&&!top.test&&test;
                    top.test ||= test;
                }else{
                    stack.push({parent:enabled,test});
                    enabled=enabled&&test;
                    count++;
                }
            }else if(directive==='#else'){
                const top=stack.at(-1);
                assert(top&&!top.other);
                top.other=true;
                enabled=top.parent&&!top.test;
            }else if(directive==='#endif'){
                enabled=stack.pop().parent;
            }else{
                assert(!/^#(elif|else|endif|define|undef)\b/.test(directive),directive);
                if(enabled)return line;
            }
            return line.endsWith('\r')?'\r':'';
        }).join('\n');
        assert.equal(stack.length,0);
        if(count)changes.push({file:f.path,guards:count,original:hash(f.content),projected:hash(content)});
        return {...f,content};
    });
    for(const name of expected)assert(changes.some(x=>x.file===name),name);
    const result=await analyzeCode(files,'architecture');
    report.profiles.push({symbols,changes,...result});
    console.log(symbols,result.statistics,changes.length,result.issues.slice(0,4));
}
assert.deepEqual(await collectCode(base,undefined,true),scope);
await writeFile(process.argv[2] ?? 'client/Library/GameCLI/RelicSystem/symbols.json',JSON.stringify(report,null,2),{flag:'wx'});
for(const p of report.profiles)assert(p.statistics.systems>0&&p.issues.length===0);
