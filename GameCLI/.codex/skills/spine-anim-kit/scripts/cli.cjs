const { readFileSync } = require('node:fs');
const { join } = require('node:path');
const { parseArgs } = require('node:util');

const usage = `用法：
  node scripts/cli.cjs steps
  node scripts/cli.cjs compare 03|04|05|06|07|08|09|10|11|13|14|15 --project ID [旧版 13、14 用 --action 动作名 或 --all] [14 可用 --loop true|false] [14、15 可用 --status approved|rejected --notes 目检结论] [05 可用 --request 请求标识 --result 生成图]
  node scripts/cli.cjs deliver --project ID
  node scripts/cli.cjs test --project ID [--input JSON文件或-]
  node scripts/cli.cjs action analyze|build|status --project ID
  node scripts/cli.cjs compare 14 --project ID [--input 目检结论.json]
  node scripts/cli.cjs action analyze|build --project ID (--action 动作名 [--input JSON文件或-] 或 --all)
  node scripts/cli.cjs deform --project ID [--input JSON文件或-]
  node scripts/cli.cjs bind --project ID
  node scripts/cli.cjs trial --project ID [--input JSON文件或-]
  node scripts/cli.cjs assemble --project ID [--input JSON文件或-]
  node scripts/cli.cjs cut --project ID [--input JSON文件或-] [--threshold 42] [--border 3]
  node scripts/cli.cjs query [--class Mage] [--name 关键词] [--action skill] [--tag 武器=法杖]
  node scripts/cli.cjs preview --ids 20039,20046 [--action idle] [--scene Town]
  node scripts/cli.cjs inspect --project ID [--scope reference-all] --main 20039 [--aux 20046] [--reason 主参考理由] [--gap 辅参考用途] [--notes 观察结论] [--height 像素] [--scene 场景] [--aux-scene 场景]
  node scripts/cli.cjs art reference --project ID [--role main|aux] [--action idle] [--time 0] [--size 1024] [--padding 4]
  node scripts/cli.cjs art compare --project ID --image 原画路径 [--input JSON文件或-] [--height 像素] [--size 1024] [--action idle] [--time 0] [--padding 4]
  node scripts/cli.cjs art compare --project ID --status approved|rejected --notes 视觉结论
  node scripts/cli.cjs design analyze --project ID [--region x,y,w,h] [--measure x1,y1,x2,y2]
  node scripts/cli.cjs design build --project ID [--input JSON文件或-]
  node scripts/cli.cjs layout build --project ID [--input JSON文件或-] [--canvas 宽x高] [--min-detail 96] [--gap 24]
  node scripts/cli.cjs layout prepare --project ID [--input JSON文件或-] [--revise]
  node scripts/cli.cjs layout compare --project ID [--request 请求标识] [--result 生成图]
  node scripts/cli.cjs layout prepare --project ID --result 生成图 --request 请求标识 --notes 观察结论
  node scripts/cli.cjs init [--project ID] [--input JSON文件]
省略 --input 时从标准输入读取 UTF-8 JSON。默认使用配置中的 id。
项目输出到当前工作目录下的 output/spine-anim-kit/<id>/project.json。`;

async function main([command, ...args]) {
  if (!command || ['--help', '-h'].includes(command) || args.includes('--help')) {
    console.log(usage);
  } else if (command === 'steps') {
    process.stdout.write(readFileSync(join(__dirname, '../references/workflow.md'), 'utf8'));
  } else if (['query', 'preview', 'inspect'].includes(command)) {
    console.log(JSON.stringify(require('./lib/reference.cjs').run(command, args), null, 2));
  } else if (((command==='action'&&['analyze','build','status'].includes(args[0]))||(command==='compare'&&['13','14'].includes(args[0])))&&!args.includes('--action')&&!args.includes('--all')&&!args.includes('--legacy')){
    console.log(JSON.stringify(await require('./lib/suite.cjs').run(args),null,2));
  } else if ((command==='action'&&args[0]==='status')||(['action','compare'].includes(command)&&args.includes('--all'))){
    const op=args.shift();args=args.filter(a=>a!=='--legacy');
    if(!(command==='action'?['analyze','build','status']:['13','14']).includes(op))throw Error('此命令不支持批量');
    console.log(JSON.stringify(await require('./lib/batch.cjs').run(op,args),null,2));
  } else if (command === 'action') {
    console.log(JSON.stringify(await require(args[0]==='build'?'./lib/motion.cjs':'./lib/action.cjs').run(args),null,2));
  } else if (command === 'compare') {
    const step=args.shift();
    const moduleName=new Map([['03','art'],['04','design'],['05','layout'],['06','cut'],['07','assemble'],['08','trial'],['09','bind'],['10','deform'],['11','test'],['13','motion'],['14','review'],['15','deliver']]).get(step);
    if(!moduleName)throw Error('请选择 compare 03、04、05、06、07、08、09、10、11、13、14 或 15');
    const result=await require('./lib/'+moduleName+'.cjs').run([step==='03'?'show':'compare',...args]);
    console.log(JSON.stringify(result,null,2));
  } else if (command === 'deliver' || command === 'assemble' || command === 'trial' || command === 'bind' || command === 'deform' || command === 'test') {
    console.log(JSON.stringify(await require('./lib/'+command+'.cjs').run([command,...args]),null,2));
  } else if (command === 'cut') {
    console.log(JSON.stringify(await require('./lib/cut.cjs').run(['cut',...args]),null,2));
  } else if (command === 'layout') {
    console.log(JSON.stringify(await require('./lib/layout.cjs').run(args),null,2));
  } else if (command === 'design') {
    console.log(JSON.stringify(await require('./lib/design.cjs').run(args), null, 2));
  } else if (command === 'art') {
    console.log(JSON.stringify(await require('./lib/art.cjs').run(args), null, 2));
  } else if (command === 'init') {
    const { values } = parseArgs({ args, options: {
      project: { type: 'string' }, input: { type: 'string' }
    } });
    if (values.input === undefined && process.stdin.isTTY) {
      throw Error('请通过管道传入项目 JSON 或使用 --input 指定文件。');
    }
    const raw = readFileSync(values.input ?? 0, 'utf8').replace(/^\uFEFF/, '');
    let config;
    try { config = JSON.parse(raw); }
    catch (error) { throw Error('项目 JSON 无效，' + error.message); }
    console.log(require('./lib/project.cjs').init(config, values.project));
  } else {
    throw Error(usage);
  }
}

main(process.argv.slice(2)).catch(error => {
  console.error(error.message);
  process.exitCode = 1;
});
