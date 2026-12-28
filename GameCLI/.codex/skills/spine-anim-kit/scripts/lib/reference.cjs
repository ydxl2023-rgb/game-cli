const fs = require('node:fs');
const path = require('node:path');
const { parseArgs } = require('node:util');
const { library, inside, read, model, hash, save, exists } = require('./library.cjs');
const { version, classify } = require('./tags.cjs');
const { conditions } = require('./schema.cjs');

function query(rows, opt) {
  const terms = conditions(opt.tag || []);
  const fields = read(inside(library, 'tags.json'));
  const candidates = [];
  const counts = { 匹配: 0, 未标注: 0, 待复核: 0, 不匹配: 0 };
  for (const h of rows) {
    const id = model(h);
    const actions = Object.keys(h.动作秒数);
    if (opt.class && h.职业.toLowerCase() !== opt.class.toLowerCase()) continue;
    if (opt.name && !h.名称.includes(opt.name)) continue;
    if (opt.action && !actions.includes(opt.action)) continue;
    const status = classify(h, fields[id] || {}, terms);
    counts[status.状态]++;
    if (status.状态 !== '不匹配') candidates.push({
      id, name: h.名称, profession: h.职业, actions, ...status
    });
  }
  candidates.sort((a,b) => Number(b.状态 === '匹配') - Number(a.状态 === '匹配'));
  return { counts, candidates };
}

function select(rows, id) {
  const hero = rows.find(h => model(h) === id);
  if (!hero) throw Error('未找到参考模型 ' + (id || '请提供编号'));
  return { ...hero, 资源: hero.资源.map(item => {
    const file = inside(library, item.路径);
    if (hash(fs.readFileSync(file)) !== item.SHA256) throw Error('参考资源与索引不符 ' + item.路径);
    return { ...item, 路径: file };
  }) };
}

function preview(rows, opt) {
  if (!opt.ids) throw Error('缺少 --ids');
  const ids = [...new Set(opt.ids.split(',').map(x => x.trim()))];
  const heroes = ids.map(id => select(rows, id));
  const action = opt.action || 'idle';
  const key = hash(JSON.stringify([1, ids, heroes.map(h => h.资源版本), action, opt.scene]));
  const file = inside('.', 'output/spine-anim-kit/.cache/' + key + '.png');
  if (!exists(file)) save(file, require('./preview.cjs').preview(heroes, { action, scene: opt.scene }).png);
  return { file, ids, action };
}

function inspect(rows, opt) {
  if (!/^[a-z0-9]+(?:-[a-z0-9]+)*$/.test(opt.project || '')) throw Error('请指定有效的 --project');
  const root = inside('.', 'output/spine-anim-kit/' + opt.project);
  const config = inside(root, 'project.json');
  const project=exists(config)?read(config):null;
  if (project?.id !== opt.project) throw Error('请先用 init 初始化对应项目');
  const {required=[],suggested=[]}=project.animations??{};
  for(const list of [required,suggested]){
    if(!Array.isArray(list)||list.some(s=>typeof s!=='string'||!s.trim()))throw Error('动作名须为非空字符串数组');
  }
  if(opt.scope!==undefined&&opt.scope!=='reference-all')throw Error('仅支持 --scope reference-all');
  const all=opt.scope==='reference-all'||project.animations.scope==='reference-all';
  let targets=[...new Set(required.map(s=>s.trim()))];
  const json=inside(root,'reference/reference.json'),png=inside(root,'reference/overview.png');
  let report=exists(json)?read(json):null;
  if(all){
    const existing=report?.references.find(r=>r.role==='main');
    const reuse=!opt.main&&existing;
    if(reuse&&Object.keys(opt).some(k=>!['project','scope'].includes(k)))throw Error('更换参考参数需指定 --main');
    const h=select(rows,opt.main??existing?.id);
    const {data}=require('./preview.cjs').source(h,opt.scene??(reuse?existing.scene:undefined));
    const names=data.animations.map(a=>a.name);
    targets=require('./project.cjs').expand(project,names);
    if(reuse){
      if(report.project!==project.id||h.资源版本!==existing.version||hash(fs.readFileSync(png))!==report.overviewSHA256||
        names.length!==Object.keys(existing.animations).length||
        names.some(n=>existing.animations[n]!==data.findAnimation(n).duration))throw Error('主参考版本变化，请重新 inspect --main');
      if(!existing.capabilities){
        existing.capabilities=require('./capabilities.cjs').analyze(data,require('./overview.cjs').drivers);
        save(json,JSON.stringify(report,null,2)+'\n');
      }
      const content=JSON.stringify(project,null,2)+'\n';
      if(content!==fs.readFileSync(config,'utf8'))save(config,content);
      return {json,png,required:targets,scene:existing.scene,review:report.review};
    }
  }
  const structural=suggested.filter(s=>/^(jump|evade|collect|mining|fish|fishing_\d+|runaway)$/.test(s));
  if (opt.aux && opt.main === opt.aux) throw Error('主辅参考不能相同');
  if (!opt.aux && (opt.gap || opt['aux-scene'])) throw Error('请指定 --aux');
  const height = opt.height === undefined ? null : Number(opt.height);
  if (height !== null && (!Number.isInteger(height) || height <= 0)) throw Error('--height 应为正整数');
  const heroes = [select(rows, opt.main)];
  if (opt.aux) heroes.push(select(rows, opt.aux));
  const scenes = [opt.scene, opt['aux-scene']].slice(0, heroes.length);
  const selection=[3, heroes.map(h => [model(h),h.资源版本]), scenes, height];
  if(targets.length||structural.length)selection.push(targets,structural);
  const key = hash(JSON.stringify(selection));



  const same = report?.key === key;
  if (!same || !exists(png) || hash(fs.readFileSync(png)) !== report.overviewSHA256) {
    const result = require('./overview.cjs').build(heroes, scenes, height, [...targets,...structural]);
    save(png, result.png);
    report = { project: opt.project, key, overviewSHA256: hash(result.png),
      references: result.references, review: same ? report.review : {} };
  }

  for (const field of ['reason','gap','notes']) if (opt[field]) report.review[field] = opt[field];
  const content = JSON.stringify(report, null, 2) + '\n';
  if (!same || fs.readFileSync(json,'utf8') !== content) save(json, content);
  if(all)save(config,JSON.stringify(project,null,2)+'\n');
  return {json,png,required:targets,references:report.references.map(({id,name,scene,animations,motion})=>{
    const shown=motion.map(m=>m.name);
    const missing=targets.filter(n=>!Object.hasOwn(animations,n));
    const overflow=targets.filter(n=>n!=='idle'&&!missing.includes(n)&&!shown.includes(n));
    return {id,name,scene,shown,missing,overflow};
  }),review:report.review};
}

function run(command, args) {
  const names = { query: ['class','name','action','tag'], preview: ['ids','action','scene'],
    inspect: ['project','scope','main','aux','reason','gap','notes','height','scene','aux-scene'] };
  const options = Object.fromEntries(names[command].map(name => [name,{type:'string', multiple:name==='tag'}]));
  const { values } = parseArgs({ args, options });
  const rows = catalog();
  return {query,preview,inspect}[command](rows,values);
}
function catalog() {
  return read(inside(library, 'index.json')).角色.map(h => ({ ...h, 资源版本: version(h) }));
}
module.exports = { run, catalog, select };
