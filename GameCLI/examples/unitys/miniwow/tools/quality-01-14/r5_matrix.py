"""Overlay only observed states. Old coverage records remain immutable."""
import csv, pathlib, collections
d=pathlib.Path(__file__).resolve().parent
with (d/'batch-coverage.csv').open(encoding='utf-8-sig') as f:
    rows=list(csv.DictReader(f))
fields=list(rows[0])
table={x[fields[2]]:x for x in rows}
def mark(name,ref,columns):
    if name not in table:
        row={k:'缺证' for k in fields}
        row.update(dict(zip(fields,['0','专项样本',name,''])))
        table[name]=row
        rows.append(row)
    row=table[name]
    for col in ['证据',*columns.split()]:
        old=row[col]
        row[col]=ref if old in ('缺证','') else old+' / '+ref
sizes='1920 2160 2340 2400 安全区'
panel='首次 稳定 操作前后 弹窗遮罩 过渡 关闭 返回 重入 '
mark('UIHome','5D','稳定 过渡 返回 重入 '+sizes)
mark('UIHomeBuildingEntries','5D','稳定 过渡 '+sizes)
mark('主城服务队列','5D','稳定 缺料 过渡 '+sizes)
mark('主城服务队列','5I','正常 缺料 操作前后 1920')
mark('UIHospital','5H/5I','首次 正常 稳定 关闭 返回 过渡 操作前后 1920')
mark('UIInn','5I','首次 正常 稳定 关闭 返回 过渡 操作前后 1920')
mark('UIRecruitCall','5D','首次 正常 稳定 关闭 返回 过渡 操作前后 重入 '+sizes)
mark('招募候选详情','5D',panel+sizes)
mark('招募技能说明','5D',panel+sizes)
mark('招募技能说明','5L','滚动 操作前后 稳定 关闭 1920')
mark('技能关键词说明','5D',panel+'1920')
mark('UIBlacksmith','5S/5H/5I','稳定 操作前后 关闭 返回 过渡 1920')
mark('UIBlacksmithConfirm','5S','稳定 操作前后 关闭 返回 1920')
mark('治疗中预约','5H','稳定 操作前后 返回 过渡 1920')
mark('用餐中预约','5I','稳定 操作前后 返回 过渡 1920')
with (d/'r5-coverage.csv').open('w',encoding='utf-8-sig',newline='') as f:
    w=csv.DictWriter(f,fields)
    w.writeheader()
    w.writerows(rows)
print(len(rows),collections.Counter((row[fields[0]],row[fields[1]]) for row in rows))






