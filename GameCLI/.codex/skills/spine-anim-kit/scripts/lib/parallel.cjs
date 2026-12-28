const {Worker,parentPort,workerData}=require('node:worker_threads');
const os=require('node:os');
const assert=require('node:assert/strict');

// 每个线程只载入一次 Spine 运行时。由主线程按原清单顺序合并，不共享可变骨架。
async function run(meta,jobs,local){
  const cap=Math.min(8,os.availableParallelism()-1,Math.floor(os.freemem()/1024**3)-1);
  const count=Math.min(cap,jobs.length);
  if(count<2)return {workers:1,results:jobs.map(local)};
  const pool=[],results=[];
  let next=0;
  try{
    await Promise.all(Array.from({length:count},()=>new Promise((resolve,reject)=>{
      const w=new Worker(__filename,{workerData:meta});
      pool.push(w);
      let i;
      function send(){
        if(next===jobs.length)return resolve();
        i=next++;w.postMessage(jobs[i]);
      }
      w.on('error',reject);
      w.on('exit',code=>reject(Error('检查线程提前结束 '+code)));
      w.on('message',value=>{results[i]=value;send()});
      send();
    })));
    return {workers:count,results};
  }finally{await Promise.all(pool.map(w=>w.terminate()))}
}
async function start(){
  const {project,signature,stage}=workerData;
  const suite=require('./suite.cjs'),x=suite.current(await suite.open(project));
  assert.equal(x.signature,signature,'检查期间项目发生变化');
  if(stage===14){
    const {inspect}=require('./suite-check.cjs');
    parentPort.on('message',name=>parentPort.postMessage(inspect(x,name)));
  }else{
    const {audit}=require('./delivery-check.cjs');
    const runtime=require('./runtime42.cjs').load(x.file('delivery/character.json'),x.file('delivery/character.atlas'));
    const clips=require('./library.cjs').read(x.out('review.json')).rows.map(report=>({
      name:report.action,loop:report.loop,source:report.stamp,duration:report.duration,report}));
    parentPort.on('message',batch=>parentPort.postMessage(audit(x.ctx,runtime,clips,x.rig,[],batch)));
  }
}
if(require.main===module&&parentPort)start().catch(e=>{throw e});
module.exports={run};
