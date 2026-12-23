"""Measure per-address ownership after repeat cycles and logout without collecting asset payloads."""
from details import *
folder=root/'advanced'
a=events(folder)
print(a[a.cmd=='count'][['time','step','objects','cache','refs']])
records=[]
for step in a[a.cmd=='count'].step:
    source=folder/f'cache{step}.tsv'
    tab=pd.read_csv(source,sep='\t',names=['path','refs','type','instance'])
    assert not tab.path.duplicated().any()
    assert tab.refs.sum()==a[a.step==step].refs.iloc[0]
    tab['step']=step
    records.append(tab)
opened=a[(a.cmd=='check Hero') & (a.found=='True')]
closed=a[(a.cmd=='check Hero') & (a.found=='False')]
assert len(opened)==4 and len(closed)==4
df=pd.concat(records)
matrix=df.pivot(index=['path','type'],columns='step',values='refs').fillna(0).astype(int)
one,second,third,fourth=[s+1 for s in closed.step]
matrix['growth']=matrix[fourth]-matrix[one]
matrix['ids']=df.groupby(['path','type']).instance.nunique()
matrix['even']=(matrix[second]-matrix[one]==matrix[third]-matrix[second])&(matrix[third]-matrix[second]==matrix[fourth]-matrix[third])
matrix=matrix.sort_values('growth',ascending=False)
out=here/'data/advanced'
matrix.to_csv(out/'refs.csv',encoding='utf-8-sig')
print(matrix[['growth','ids','even']].head(8))
print('growth',matrix.growth.sum(),'keys',len(matrix[matrix.growth>0]),'stable ids',len(matrix[matrix.ids==1]),'even',sum(matrix.even))
print(matrix[matrix.growth>0].groupby('type').growth.agg(['size','sum']))
print(matrix[matrix.growth>0].growth.value_counts().head(10))
