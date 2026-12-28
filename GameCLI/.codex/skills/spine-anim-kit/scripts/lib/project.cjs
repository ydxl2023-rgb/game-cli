const fs = require('node:fs');
const path = require('node:path');

function object(value, key) {
  if (!value || typeof value !== 'object' || Array.isArray(value)) {
    throw Error(key + ' 必须是对象');
  }
}

function string(value, key) {
  if (typeof value !== 'string' || !value.trim()) throw Error(key + ' 必须是非空字符串');
}

function list(value, key) {
  if (!Array.isArray(value)) throw Error(key + ' 必须是数组');
  value.forEach((entry, i) => string(entry, key + '[' + i + ']'));
}

function validate(project) {
  object(project, '项目配置');
  const { id, character, animations } = project;
  string(id, 'id');
  if (!/^[a-z0-9]+(?:-[a-z0-9]+)*$/.test(id) || /^(con|prn|aux|nul|com\d|lpt\d)$/.test(id)) {
    throw Error('id 请使用小写英文、数字和单连字符，避开系统保留名');
  }
  for (const key of ['request', 'type', 'style']) string(project[key], key);
  object(character, 'character');
  string(character.name, 'character.name');
  for (const key of ['gender', 'class', 'theme', 'personality', 'appearance', 'outfit', 'weapon', 'description']) {
    if (key in character) string(character[key], 'character.' + key);
  }
  if ('colors' in character) list(character.colors, 'character.colors');
  object(animations, 'animations');
  string(animations.scope, 'animations.scope');
  if ('required' in animations) animations.required=targets(animations);
  list(animations.suggested, 'animations.suggested');
  for (const key of ['features', 'sources', 'deliverables']) list(project[key], key);
  if (!project.deliverables.length) throw Error('deliverables 至少需要一项交付物');
}

function init(project, id) {
  object(project, '项目配置');
  if (id !== undefined && 'id' in project && project.id !== id) {
    throw Error('--project 与配置 id 不一致');
  }
  if (!('id' in project)) project.id = id;
  validate(project);
  const dir = path.resolve('output', 'spine-anim-kit', project.id);
  const file = path.join(dir, 'project.json');
  fs.mkdirSync(dir, { recursive: true });
  if (fs.lstatSync(dir).isSymbolicLink()) throw Error('项目目录不能是链接');
  try {
    fs.writeFileSync(file, JSON.stringify(project, null, 2) + '\n', { flag: 'wx' });
  } catch (error) {
    if (error.code === 'EEXIST') throw Error('项目已存在，未覆盖 ' + file);
    throw error;
  }
  return file;
}

// 动作清单可在已验收绑定上追加。旧项目仍按原摘要回读，其余字段始终参与校验。
function artContext(project,ref,previous){
  const {hash}=require('./library.cjs');
  const {layers,equipment,...artProject}=project;
  if(project.animations?.scope==="reference-all"&&project.animations.artScope){
    artProject.animations={...project.animations,scope:project.animations.artScope};
    delete artProject.animations.artScope;
  }
  const full=hash(JSON.stringify([artProject,ref]));
  if(previous===full)return full;
  const animations={...artProject.animations};
  delete animations.required;
  return hash(JSON.stringify([{...artProject,animations},ref]));
}
function targets(animations){
  const names=animations?.required===undefined?[]:animations.required;
  list(names,'animations.required');
  const seen=new Map();
  for(const raw of names){
    const name=raw.trim(),key=name.toLowerCase();
    if(!/^[\p{L}\p{N}_-][\p{L}\p{N}_.-]*$/u.test(name)||name.endsWith('.')||/^(con|prn|aux|nul|com\d|lpt\d)(\.|$)/i.test(name))
      throw Error('animations.required 动作名无效 '+name);
    if(seen.has(key)&&seen.get(key)!==name)throw Error('动作名大小写冲突 '+name);
    seen.set(key,name);
  }
  return [...seen.values()];
}
function expand(project,names){
  const a=project.animations;
  const required=targets({required:names});
  if(!required.length)throw Error('当前主参考没有动作');
  const missing=targets(a).filter(n=>!required.includes(n));
  if(missing.length)throw Error('主参考缺少原定动作 '+missing.join(', '));
  if(a.scope!=='reference-all'){a.artScope=a.scope;a.scope='reference-all'}
  a.required=required;
  return required;
}
module.exports={init,targets,artContext,expand};
