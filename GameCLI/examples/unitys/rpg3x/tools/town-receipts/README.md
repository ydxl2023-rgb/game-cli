# 小镇停刷与伐木场收款回归

用 Unity Editor 的登录页跑一次隔离测试。测试入口在 TownReceiptProbe.cs，运行前临时放入 client/Assets/Editor。退出播放后向标记文件写入 remove，由 AssetDatabase 删除临时脚本和 meta。

两个 SQLite 一致副本放在 client/Library/TownReceiptTests，仅用测试角色的本地数据，不能提交数据库。使用与登录页相同的账号。样例副本在本机 Library 内，其他环境需按下列条件准备。

- baseline.sqlite3 使用版本 51，已完成首次远征、伐木场建设和雇工。村长存活，英雄 6 和 7 均可出征，起点在伐木场外。第 2 次来访是待收信的普通木材订单，库存可售至少三份。测试时从游戏分钟 31360 起结算两次来访。
- live.sqlite3 使用版本 52，普通订单已付款。校验历史付款不会再次发放。

在产品根创建 runs/20261230-migration-town-receipts。进入播放前在上述 Library 目录的 request 文件写入 verify。探针在登录页复制副本，绑定独立的 HTTP 和 TCP 本地会话，验证付款、重登、重复请求与村长阵亡，再进入第一关、验证刷怪入口、返村并寻路到伐木场。检查该目录下的 verify.txt 以 DONE 结束，检查截图与 Unity 控制台，停止播放后移除探针并重新编译。
