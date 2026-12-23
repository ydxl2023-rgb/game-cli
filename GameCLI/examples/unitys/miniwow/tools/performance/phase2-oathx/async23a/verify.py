from pathlib import Path
import windows,json,hashlib,zipfile,csv
import pandas as pd
root=windows.root
a=windows.a
w=Path('D:/mwasync23a')
def sha(f):
    with f.open('rb') as fp:return hashlib.file_digest(fp,'sha256').hexdigest()
tags=['sync1','sync2','sync3','sync4','single1','single2','single3','slowsafe']
def check():
    assert len(set(sha(root/t/'values.tsv') for t in tags))==1
    assert len(set(sha(root/t/'steps.tsv') for t in tags[:-1]))==1
    vals=pd.read_csv(root/'sync1/values.tsv',sep='\t',header=None)
    assert len(vals)==143 and vals[0].nunique()==143 and vals[1].sum()==102291
    rows=pd.DataFrame([windows.read(tag) for tag in tags])
    delay=rows[rows.tag=='slowsafe'].iloc[0]
    assert int(delay.reads)>0 and not int(delay.early)
    assert int(delay.earlyLogin)==0 and delay.workerMs>4000
    sites=pd.read_csv(a/'sites.tsv',sep='\t')
    assert sites.table.nunique()==143 and len(sites)==1388
    print('first access',sites.loc[int(delay['first'])].to_dict())
    fault=(root/'failcfg/startup.tsv').read_text().splitlines()
    assert fault[1].endswith('False') and all(x.split()[1]=='0' for x in fault[3:] if x.split()[0] in ('login','entities','systems','installed','ready'))
    assert int(fault[-1].split()[1])>0 and int(fault[1].split()[3])==0
    for tag in tags+['failretry']:
        p=root/tag
        notes=(p/'notes.tsv').read_text('utf-8-sig')
        assert 'FAIL' not in notes and '1080x1920\t5\t1\tFalse\tFalse' in notes
        assert json.loads((p/'provenance.json').read_bytes())['source_sha256']=='7ca1b0071c681e95d7a79cfb157aabdeecdb8f8a103ca5706cc3f7e4698cdf55'
        if tag=='failretry':continue
        log=(p/'game.log').read_text(errors='replace').replace('/','\\')
        assert str(p/'miniwow.db') in log and not any(x in log for x in ['Exception:','MINIWOW_CONFIG_LOAD_FAILED'])
        assert 'check Login\tTrue' in notes and 'check Home\tTrue' in notes
        v=json.loads((p/'verified.json').read_bytes())
        assert v['isolated'] and v['integrity']=='ok'
    rows.to_csv(a/'windows.csv',index=False)
    print(rows[['tag','ms','toLogin','copy','workerMs','publish','maxFrame','midP95','midMax','firstMs','last','gt50','heapPeak','monoPeak','focus','osMatches','draw']].round(2).to_string(index=False))
def archive():
    dest=a/'raw'
    dest.mkdir()
    for tag in tags+['failretry','failcfg']:
        p=root/tag
        with zipfile.ZipFile(dest/(tag+'.zip'),'x',zipfile.ZIP_DEFLATED) as f:
            for k in ['game.log','startup.tsv','values.tsv','verified.json','provenance.json','steps.tsv','notes.tsv','frames.bin','system.csv','launch.json']:
                if (p/k).is_file():f.write(p/k,k)
        with zipfile.ZipFile(dest/(tag+'.zip')) as f:assert f.testzip() is None
    guards=list(a.glob('*before.json'))+list(a.glob('*after.json'))+[a/'final.json']
    assert len(guards)==23 and all(json.loads(f.read_bytes())['match'] for f in guards)
    with (a/'hashes.csv').open('x',newline='') as fp:
        out=csv.writer(fp)
        out.writerow(['file','sha256'])
        for mode in ['B1','B6','A3','A4']:
            for k in ['Audit.exe','GamePlugin.cs','AuditProbe.cs','Audit_Data/Managed/Assembly-CSharp.dll','Audit_Data/app.info','Audit_Data/boot.config','Audit_Data/StreamingAssets/miniwow_config']:
                out.writerow([mode+'/'+k,sha(w/mode/k)])
        for f in dest.glob('*.zip'):out.writerow(['raw/'+f.name,sha(f)])
    print('guards',len(guards))
if __name__=='__main__':check()
