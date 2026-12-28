const {validate} = require('./schema.cjs')
const {hash} = require('./library.cjs')
const version = h => hash(JSON.stringify(h.资源.map(a=>[a.路径,a.SHA256]).sort()))
function classify(h,fields,conditions) {
  const status = {标签:{},待复核:[],未标注:[]}
  for (const [name,field] of Object.entries(fields)) {
    validate(name,field.值)
    if (typeof field.依据!=='string'||!field.依据.trim()) throw Error('标签缺少依据 '+name)
    if (field.版本!==h.资源版本) status.待复核.push(name)
    else status.标签[name] = field.值
  }
  let mismatch = false
  for (const [name,values] of conditions) {
    if (!Object.hasOwn(status.标签,name)) {
      if (!status.待复核.includes(name)) status.未标注.push(name)
    } else {
      const absent = values.filter(v=>!status.标签[name].includes(v))
      // 旧记录只能排除标注时已检查过的选项。
      if (absent.some(v=>fields[name].已核选项?.includes(v))) mismatch = true
      else if (absent.length) status.待复核.push(name)
    }
  }
  const review = status.待复核.some(name=>conditions.has(name))
  status.状态 = mismatch ? '不匹配' : review ? '待复核' : status.未标注.length ? '未标注' : '匹配'
  return status
}
module.exports={version,classify}

