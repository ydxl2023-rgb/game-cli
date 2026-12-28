const fs=require('node:fs')
const path=require('node:path')
const sp=require('@esotericsoftware/spine-canvas')
const {PNG}=require('pngjs')

function parse(file,loader) {
  const data = /\.json$/i.test(file)
    ? new sp.SkeletonJson(loader).readSkeletonData(JSON.parse(fs.readFileSync(file, 'utf8').replace(/^\uFEFF/, '')))
    : new sp.SkeletonBinary(loader).readSkeletonData(new Uint8Array(fs.readFileSync(file)))
  if (!/^4\.2(?:\.|$)/.test(data.version)) throw Error('需要 Spine 4.2 数据')
  return data
}

function loadAtlas(atlasFile) {
  const atlas=new sp.TextureAtlas(fs.readFileSync(atlasFile,'utf8'))
  if (!atlas.pages.length) throw Error('图集为空')
  const pma=atlas.pages[0].pma
  for (const page of atlas.pages) {
    if (page.pma!==pma) throw Error('图集透明模式不一致')
    if (path.basename(page.name)!==page.name) throw Error('仅支持同目录纹理')
    const pixels=PNG.sync.read(fs.readFileSync(path.resolve(path.dirname(atlasFile),page.name)))
    page.setTexture(new sp.CanvasTexture(pixels))
  }
  return {atlas,pma}
}
function load(file,atlasFile) {
  const {atlas,pma}=loadAtlas(atlasFile)
  return {data:parse(file,new sp.AtlasAttachmentLoader(atlas)),atlas,pma}
}

module.exports={sp,parse,load,loadAtlas}

