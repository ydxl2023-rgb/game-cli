"""Two real level recipes on one catalogue. No grants or confirm action."""
import json, sys, time
from pathlib import Path
import last_cases
from last_cases import r, f, b, service_case

class Formula(r.Cases):
    def exercise(self):
        with self.segment('switch-formula'):
            self.open_store(60016)
            _,before=self.mark('catalog')
            for recipe in (110111,110011,110111):
                self.pointer('SelectClick',owner='UIBlacksmithEntry',identity=recipe)
                self.pointer('CancelClick',owner='UIBlacksmithConfirm',click=False)
                time.sleep(.9)
                self.pointer('CancelClick',owner='UIBlacksmithConfirm')
            _,after=self.mark('cancel-both')
            assert all(before[k]==after[k] for k in ('blacksmith','items','receipts','heroGoldById'))
            self.press(r.equip.FORGE,'CloseClick')
            self.home()

cases={'swap':(Formula,'sign')}

if __name__=='__main__':
    label,action,*args=sys.argv[1:]
    assert __debug__ and label.isalnum()
    manifest=r.ROOT/(label+'.json')
    record=r.reviewed(label)
    record['batch']={p.name:r.digest(p) for p in map(Path,[__file__,last_cases.__file__,b.__file__,b.review.__file__,f.__file__,service_case.__file__])}
    if action=='seal':
        with manifest.open('x') as log:json.dump(record,log,indent=2)
        print(record['core'],r.digest(manifest))
    else:
        assert action in cases and args==[r.digest(manifest),'--execute'] and record==r.read(manifest)
        case,src=cases[action]
        mode='quality-'+label+'-'+action
        assert not (r.ROOT/mode).exists()
        r.execute(case,mode,label+'New',*r.original(src))
        run,=(r.ROOT/mode).iterdir()
        r.checked_restore(run)
        assert r.read(run/'actual-input.json')['sha256']==r.original(src)[1]




