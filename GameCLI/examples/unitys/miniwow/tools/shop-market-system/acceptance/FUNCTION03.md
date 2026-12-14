# MW-075 第三轮独立功能签字

**功能通过。** 过期刷新、重新确认、成功清理旧提示和额度耗尽拒绝均有同次原始记录，原档恢复通过。最终 Console 保留 4 条旧域 GC handle 错误，无法从无栈记录确定原因。本签字只覆盖功能，未签 Console 无错或整体交付。

## 冻结与复用

独立重算 client/Library/GameCLI/ShopMarket/candidate03.json 的 SHA256 为 7a13ef20568e2c7eb435a81eb952c389200e1ee373e05adff148658838c031bf。与 candidate02 各 10837 项，除观察器路径及编译产物外仅 ShopSystem.cs、UIMarketShop.cs、cases.py 改变。review03 与 review02 同名观察器源文件散列一致。重算商店及关联实体、配置与检查文件 293 项，均与冻结清单相符。ShopSystem 在收到刷新结果后显示对应结果，成功才广播 HomeVillageChanged。UIMarketShop 打开新确认或收到成功时清空旧反馈。

沿用 FUNCTION02.md 界定的首轮未变功能证据及第二轮自然材料、真实制作、重启、说明页。第二轮 027→028 的小鱼 53→54，MW075/fish-review.json 离线核对记录地区 1 事件 3 增量 1，与上轮独立按全部 18 项库存核算一致。保留原误判记录。刷新反馈改用本轮实测。

## 第三轮复核

原始记录位于 runs/20261214-035944-593337-round3。002 在隔离输入下用已领取的 60101 代替 61431，023 已恢复。未声称自然完成第 14 章。

- 010 世代 1、额度 1。011 声明时钟到下一补货点，自动更新至世代 2。012 旧确认未额外补货或扣费，013 显示“商品已更新，请重新确认”。
- 014 再次请求，016 新确认中无旧提示。017 确认仅消耗 70049 一次，世代 2→3，额度 1→0。未发货，未添加收据，下一自动补货与额度时间均未变。018、019 实际相隔约 1.310 秒，均无旧提示。
- 020 再次刷新仍为世代 3、额度 0，021 显示“免费刷新次数不足”。012、014、020 各自同帧前后全背包、库存账本、限购、收据、任务累计、英雄分户及税款一致。全程钻石 770。

## 恢复与异常

protection.json 的 native、完整命名空间、typed 三组原件和镜像散列均核同。typed-backup.fingerprint 解码与 typed-restored 完全一致。restoration.json 的 exactTyped、exactNamespace 均为真，命名空间摘要匹配保护记录，backupActive 为假，录制进程及清理错误为空，Unity 已停止且未暂停。

024 与 final-console.json 的 entries 完全相同，共 4 条 Release of invalid GC handle，提示句柄来自前一域，未提供脚本栈。已保留并交规范审查，不以恢复成功覆盖 Console 异常。
