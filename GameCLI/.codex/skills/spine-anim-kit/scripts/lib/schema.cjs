const {read} = require('./library.cjs')
const file = require.resolve('../../references/tag-schema.json')
const schema = read(file)
const text = v=>typeof v==='string' && v.trim().length>0
const token = v=>text(v) && !/[=\s]/.test(v)

function checkDefinition(name,d) {
  if (!d || typeof d!=='object' || Array.isArray(d) ||
      Object.keys(d).some(k=>!['分类','选择','判断','可选值'].includes(k)))
    throw Error('请提供单个维度的定义 '+name)
  const values = d.可选值
  if (!token(name) || name in Object.prototype || !text(d.分类) || !text(d.判断) ||
      !['单选','多选'].includes(d.选择) || !Array.isArray(values) || !values.length ||
      values.some(v=>!token(v)) || new Set(values).size!==values.length)
    throw Error('标签字典定义不完整或重复 '+name)
}
for (const [name,d] of Object.entries(schema)) checkDefinition(name,d)

function describe(name) {
  if (!Object.hasOwn(schema,name)) throw Error('未定义的标签维度 '+name+'，请用 references/tag-schema.json 查看')
  return {维度:name,...schema[name]}
}
function validate(name,values) {
  const d = describe(name)
  if (!Array.isArray(values) || values.length!==new Set(values).size)
    throw Error(name+' 必须是无重复值的数组')
  if (d.选择==='单选' && values.length>1) throw Error(name+' 为单选维度')
  for (const v of values) {
    if (d.可选值.includes(v)) continue
    throw Error('非法标签 '+name+'='+String(v)+'，可选值 '+d.可选值.join('、'))
  }
}
function checkHair(labels) {
  const styles = labels.发型 || []
  if (labels.发长?.includes('光头') && styles.length) throw Error('光头不能同时标注发型')
  if (styles.includes('马尾') && styles.includes('双马尾')) throw Error('马尾和双马尾不能同时选择')
}
function conditions(terms) {
  const groups = new Map()
  for (const term of terms) {
    const parts = term.split('=')
    if (parts.length!==2 || !parts.every(Boolean)) throw Error('标签应写成 维度=值')
    const [name,value] = parts
    if (!groups.has(name)) groups.set(name,[])
    groups.get(name).push(value)
  }
  for (const [name,values] of groups) validate(name,values)
  checkHair(Object.fromEntries(groups))
  return groups
}
module.exports={schema,describe,validate,conditions,checkHair}


