from report import *
import struct
def compute(tag):
    path=root/tag
    f,_=analyze(path)
    outfile=here/'data'/tag
    index=pd.read_csv('D:/mwperf22/rewritten/map.tsv',sep='\t',names=['id','file','line','class','method']).set_index('id')
    index['label']=index['class']+'.'+index.method
    trace=path/'calls.bin'
    with trace.open('rb') as src:freq=struct.unpack('<q',src.read(8))[0]
    a=np.memmap(trace,dtype='i4,i4,i8,i8,i8,i8',mode='r',offset=8)
    frame_ids=np.where(a['f0']<=0)[0]
    print(tag,len(a),len(frame_ids),freq,len(f),flush=True)
    def rank(start,end,prefix):
        arr=a[frame_ids[start-1]:frame_ids[end] if end<len(frame_ids) else len(a)]
        data=pd.DataFrame({'id':arr['f0'],'parent':arr['f1'],'us':arr['f2']*(1000000/freq),'selfUs':arr['f3']*(1000000/freq),'B':arr['f4'],'selfB':arr['f5']})
        data['frame']=(-data.id.clip(upper=0)).cummax()
        data=data[data.id>0]
        n=end-start+1
        tm=f.iloc[start:end+1].ms.sum()/1000
        g=data.groupby('id')
        result=g.agg(calls=('id','size'),totalUs=('us','sum'),selfUs=('selfUs','sum'),maxUs=('us','max'),meanUs=('us','mean'),selfB=('selfB','sum'),totalB=('B','sum'),meanB=('B','mean'))
        for q in [.5,.95,.99]:result[f'p{int(q*100)}Us']=g.us.quantile(q)
        result['selfBcall']=result.selfB/result.calls
        result['callsFrame']=result.calls/n
        result['callsSec']=result.calls/tm
        for key in ['selfB','selfUs','totalUs']:
            result[key+'Frame']=result[key]/n
            result[key+'Sec']=result[key]/tm
            result[key+'Pct']=100*result[key]/result[key].sum()
        parents=data.groupby(['id','parent']).size().reset_index(name='hits').sort_values('hits',ascending=False)
        parents['caller']=parents.parent.map(index.label).fillna('Unity/未插桩')
        parents.to_csv(outfile/(prefix+'parents.csv'),index=False)
        result=result.join(index).join(parents.drop_duplicates('id').set_index('id')[['caller','hits']])
        print(prefix,n,round(tm,2),result.selfB.sum(),f.iloc[start:end+1].alloc.sum(),flush=True)
        for name,key in [('gc','selfB'),('cpu','selfUs')]:
            ranks=result.sort_values(key,ascending=False)
            ranks.to_csv(outfile/(prefix+name+'.csv'),float_format='%.5f')
            print(ranks[['label',key]].head(5))
    rank(1,len(frame_ids)-1,'')
    ix=f[f.cmd=='wait'].groupby('step').last().index[-1]
    w=f[f.step==ix].frame
    rank(int(w.min())+2,int(w.max())-2,'idle')
if __name__=='__main__':compute(sys.argv[1])
