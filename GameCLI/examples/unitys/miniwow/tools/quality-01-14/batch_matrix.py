"""Overlay only observed states. Old coverage records remain immutable."""
import csv, pathlib, collections
d=pathlib.Path(__file__).resolve().parent
with (d/'final-coverage.csv').open(encoding='utf-8-sig') as f:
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
mark('UIRecruitCall','3D','首次 稳定 操作前后 弹窗遮罩 过渡 正常 关闭 '+sizes)
mark('招募候选详情','3D',panel+'正常 '+sizes)
mark('UIHospital','3H','稳定 操作前后 缺料 关闭 返回 1920')
mark('主城服务队列','3H','稳定 操作前后 缺料 正常 过渡 1920')
mark('UIHome','3W/3S','稳定 操作前后 返回 重入 1920')
mark('地图随机事件','3W','稳定 操作前后 关闭 返回 重入 1920')
mark('UIBattleEntry','3W','稳定 操作前后 '+sizes)
mark('UIBlacksmith','3S','稳定 操作前后 滚动 正常 关闭 重入 '+sizes)
mark('UIBlacksmithConfirm','3S',panel+'缺料 '+sizes)
mark('交易取消','3S','稳定 操作前后 关闭 返回 重入 '+sizes)
mark('UIDailyTask','3W','稳定 操作前后 弹窗遮罩 关闭 '+sizes)
mark('每日箱预览','3W',panel+'锁定 '+sizes)
mark('UIDailyTask','3A','首次 稳定 操作前后 已领 1920')
mark('UIHospital','4H','稳定 操作前后 缺料 关闭 返回 1920')
mark('主城服务队列','4H','稳定 操作前后 缺料 正常 过渡 1920')
mark('治疗中预约','4H','稳定 操作前后 过渡 正常 关闭 返回 1920')
mark('UIDailyTask','4W','稳定 操作前后 弹窗遮罩 关闭 重入 '+sizes)
mark('每日积分说明','4W','首次 稳定 操作前后 弹窗遮罩 关闭 1920')
mark('每日箱预览','4W',panel+'锁定 '+sizes)
mark('地图随机事件','4W','稳定 操作前后 关闭 返回 重入 1920')
mark('UIBattleEntry','4W','稳定 操作前后 '+sizes)
mark('UIRecruitCall','4D','首次 稳定 操作前后 弹窗遮罩 过渡 正常 关闭 返回 重入 '+sizes)
mark('招募候选详情','4D',panel+'正常 '+sizes)
mark('招募技能说明','4D',panel+'正常 '+sizes)
mark('UIBlacksmith','4S','稳定 操作前后 关闭 重入 正常 1920')
mark('UIBlacksmithConfirm','4S',panel.replace('重入 ','')+'缺料 1920')
mark('预约选人','4S','稳定 操作前后 关闭 正常 1920')
mark('普通招募结果','4D','稳定 操作前后 关闭 1920')
mark('UIInn','4I','稳定 操作前后 缺料 关闭 返回 1920')
table['UIInn']['覆盖层级']='专项样本'
mark('主城服务队列','4I','稳定 操作前后 缺料 正常 过渡 1920')
mark('用餐中预约','4I','稳定 操作前后 过渡 正常 关闭 返回 1920')
mark('UIBlacksmithConfirm','4E','稳定 操作前后 弹窗遮罩 关闭 返回 重入 1920')
mark('交易取消','4E','稳定 操作前后 关闭 返回 重入 1920')
with (d/'batch-coverage.csv').open('w',encoding='utf-8-sig',newline='') as f:
    w=csv.DictWriter(f,fields)
    w.writeheader()
    w.writerows(rows)
print(len(rows),collections.Counter((row[fields[0]],row[fields[1]]) for row in rows))





