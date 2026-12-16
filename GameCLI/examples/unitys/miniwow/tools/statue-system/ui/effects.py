from pathlib import Path
import sys, subprocess
root=Path(__file__).resolve().parents[3]
effect='e_ui_diaoxiang_'
names=[effect+'shengyin_saoguang_'+str(i)+'_'+s for i,s in enumerate(['zs','dz','fs','lr','ms'],1)]
names+=[effect+'xiangqian_0'+str(i) for i in range(1,6)]
names+=['e_ui_xianzudiaoxiang_qianghua_1','e_ui_xianzudiaoxiang_shengpin_1',effect+'fenjie_01','e_ui_shuxing_saoguang_1']
subprocess.run([sys.executable,'tools/prebattle-fidelity/collect-effects.py',*names,
    '--folder','Assets/Data/Widgets/Statue/Effects','--mesh-identity-paths',
    '--bundle-directory','client/Library/GameCLI/Continuous/cache106',
    '--output-root','client/Library/GameCLI/StatueSource/staging',
    '--evidence-prefix','client/Library/GameCLI/StatueSource/fx'],cwd=root,check=True)

