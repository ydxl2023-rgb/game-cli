"""Reuse the current review compiler and Chapter pointer for the seven real reward buttons."""
from pathlib import Path
import sys,shutil
here=Path(__file__).resolve().parent
root=here.parents[2]
sys.path.insert(0,str(root/'tools/hero-system/acceptance'))
import compile_observer as compiler
compiler.CACHE=root/'client/Library/GameCLI/MW036'
compiler.HERE=compiler.CACHE/(sys.argv[1]+'-sources')
compiler.HERE.mkdir(exist_ok=False)
shutil.copyfile(here/'FirstRechargeObserver.cs',compiler.HERE/'FirstRechargeObserver.cs')
s=(root/'tools/task-dialogue-guide-foundation/acceptance/Chapter076Observer.cs').read_text(encoding='utf-8-sig')
s=s.replace('if(name=="PreviewClose")','if(name=="PreviewClose" || button.GetComponentInParent<UIFirstRecharge>() && (name=="CloseClick" || name=="StatueClose" || name=="BubbleDismissClick" || name=="LinkDismissClick"))')
s=s.replace('if (id!=0 && name=="MaterialClick")','''if (id>0 && name=="InspectClick" && button.GetComponentInParent<UIFirstRecharge>())
            {
                var slot=button.GetComponentInParent<UIChapterTaskReward>();
                if(!slot || slot.transform.GetSiblingIndex()!=id-1)continue;
            }
            else if (id!=0 && name=="MaterialClick")''')
s=s.replace('rect.rect.width*.12f','rect.rect.width*.04f').replace('rect.rect.height*.12f','rect.rect.height*.04f')
s=s.replace('var scroll=page.GetComponentsInChildren<ScrollRect>().Single(x=>x.name==name);','var scroll=Object.FindObjectOfType<UIFirstRecharge>().GetComponentsInChildren<ScrollRect>().Where(x=>x.viewport && x.content).OrderByDescending(x=>x.content.rect.height-x.viewport.rect.height).First();')
observer=compiler.HERE/'FirstRechargeObserver.cs'
links=(root/'tools/hero-system/completion/acceptance/CompletionReviewObserver.cs').read_text(encoding='utf-8-sig')
observer.write_text('using System.Reflection; using System.Collections; using UnityEngine.EventSystems;\n'+observer.read_text().rstrip()[:-1]+links[links.index('public static string Links()'):links.index('/// <summary>Tests a real text point')]+'}',encoding='utf8')
(compiler.HERE/'Chapter076Observer.cs').write_text(s,encoding='utf-8')
compiler.build(sys.argv[1])

