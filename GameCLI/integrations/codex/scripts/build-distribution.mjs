import {cp,mkdir,readdir,readFile,writeFile,lstat} from 'node:fs/promises';
import {resolve,join,relative,basename,dirname} from 'node:path';
import {fileURLToPath} from 'node:url';
import {execFileSync} from 'node:child_process';
import {exportLibrary,sha256} from './distribution-db.mjs';

const studio=resolve(fileURLToPath(new URL('../',import.meta.url))), gamecli=resolve(studio,'../..');
const [output,bridge,legacyCli]=process.argv.slice(2);
if(!output||!bridge||!legacyCli) throw Error('Usage: node scripts/build-distribution.mjs OUTPUT UNITY_BRIDGE_DIRECTORY LEGACY_CLI_DIRECTORY');
const dest=resolve(output);
await mkdir(dirname(dest),{recursive:true});
await mkdir(dest,{recursive:false}); // Never overwrite an existing release.
const excluded=new Set(['.git','.svn','.data','.env.database','bin','obj','Library','Temp','endpoint.json','pipe-access.json']);
async function copy(source,target) {
  await cp(source,target,{recursive:true,filter:async path=>{
    if(excluded.has(basename(path)))return false;
    if((await lstat(path)).isSymbolicLink())throw Error('Release cannot include symlinks: '+path);
    return true;
  }});
}
// Rebuild the browser bundle and both CLI clients from the current working tree.
execFileSync(process.execPath,[join(studio,'scripts/build.mjs')],{cwd:studio,stdio:'inherit'});
for(const name of ['unity-cli','code-verify']) execFileSync('dotnet',['build',join(gamecli,'clis',name,name==='unity-cli'?'UnityCLI.csproj':'CodeVerify.csproj'),'-c','Release'],{stdio:'inherit'});
const packagedStudio=join(dest,'GameCLI/integrations/codex');
for(const name of ['server','shared','ui','dist','cli','node_modules','plugin'])await copy(join(studio,name),join(packagedStudio,name));
for(const name of ['package.json','package-lock.json','gamecli.cmd'])await copy(join(studio,name),join(packagedStudio,name));
for(const name of ['distribution-db.mjs','register-codex.ps1'])await copy(join(studio,'scripts',name),join(packagedStudio,'scripts',name));
for(const name of ['skills','AGENTS.md'])await copy(join(gamecli,name),join(dest,'GameCLI',name));
for(const name of ['unity-cli','code-verify'])await copy(join(gamecli,'clis',name),join(dest,'GameCLI/clis',name));
await copy(resolve(bridge),join(dest,'unity/com.oathx.unitycli'));
const packageRoot=join(gamecli,'examples/unitys/development/client/LocalPackages');
for(const name of await readdir(packageRoot)) if(name.startsWith('com.oathx.')||name.startsWith('com.unity.ai.navigation'))await copy(join(packageRoot,name),join(dest,'unity',name));
await copy(join(gamecli,'clis/unity-cli/UnityEditor/Editor'),join(dest,'unity-importer'));
const referenceAssets=join(gamecli,'examples/unitys/development/client/Assets');
for(const path of ['Plugins/DOTween','Plugins/DOTween.meta','Plugins/LitJson.dll','Plugins/LitJson.dll.meta','WidgetGenerator.dll','WidgetGenerator.dll.meta'])await copy(join(referenceAssets,path),join(dest,'unity-assets',path));
const referenceManifest=JSON.parse(await readFile(join(gamecli,'examples/unitys/development/client/Packages/manifest.json'),'utf8'));
const registry={};
for(const key of ['com.unity.render-pipelines.universal','com.unity.ugui','com.unity.textmeshpro','com.unity.2d.sprite']) {
  if(!referenceManifest.dependencies[key])throw Error('Missing reference dependency: '+key);
  registry[key]=referenceManifest.dependencies[key];
}
await writeFile(join(dest,'unity-registry.json'),JSON.stringify(registry,null,2));
await mkdir(join(dest,'tools/legacy-unity-cli'),{recursive:true});
for(const file of await readdir(resolve(legacyCli))) if(/\.(exe|dll|deps\.json|runtimeconfig\.json)$/.test(file))await cp(join(legacyCli,file),join(dest,'tools/legacy-unity-cli',file));
await mkdir(join(dest,'tools/unity-cli'),{recursive:true});
await mkdir(join(dest,'tools/code-verify'),{recursive:true});
for(const file of await readdir(join(gamecli,'clis/code-verify/bin/Release/net8.0')))if(/\.(exe|dll|json)$/.test(file))await cp(join(gamecli,'clis/code-verify/bin/Release/net8.0',file),join(dest,'tools/code-verify',file));
for(const file of await readdir(join(gamecli,'clis/unity-cli/bin/Release/net8.0')))if(/\.(exe|dll|deps\.json|runtimeconfig\.json)$/.test(file))await cp(join(gamecli,'clis/unity-cli/bin/Release/net8.0',file),join(dest,'tools/unity-cli',file));
await copy(join(gamecli,'clis/unity-cli/Plugins/UguiPlugin/read-template.mjs'),join(dest,'tools/unity-cli/Plugins/UguiPlugin/read-template.mjs'));
await mkdir(join(dest,'runtime'),{recursive:true});
await cp(process.execPath,join(dest,'runtime/node.exe'));
await cp(join(process.execPath,'../LICENSE'),join(dest,'runtime/NODE-LICENSE.txt')).catch(error=>{if(error.code!=='ENOENT')throw error;});
for(const name of await readdir(join(gamecli,'distribution')))if(name!=='test')await copy(join(gamecli,'distribution',name),join(dest,name));
const counts=await exportLibrary(join(dest,'library'));
const files=[];
async function inventory(dir) {
  for(const name of (await readdir(dir)).sort()) {
    const path=join(dir,name),stat=await lstat(path);
    if(stat.isDirectory())await inventory(path);
    else files.push({path:relative(dest,path).replaceAll('\\','/'),size:stat.size,sha256:sha256(await readFile(path))});
  }
}
await inventory(dest);
const manifest={format:'gamecli-distribution/1',createdAt:new Date().toISOString(),platform:'win32-x64',node:process.version,dotnetSdk:execFileSync('dotnet',['--version'],{encoding:'utf8'}).trim(),unity:'2022.3.62f2',commit:execFileSync('git',['rev-parse','HEAD'],{cwd:gamecli,encoding:'utf8'}).trim(),workingTreeSnapshot:true,counts,files};
await writeFile(join(dest,'release.json'),JSON.stringify(manifest,null,2));
console.log(JSON.stringify({output:dest,...counts,files:files.length}));
