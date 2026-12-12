# 第 3 整轮 Q01–04 独立静态复核

主候选 whole-r03/manifest.json SHA256 481aa40376e80cca2411ce40ada2dc8724d752ed80e20a99e057c49917355a80。附件 Q-R03-readback.json SHA256 7138fad157292eabfb98c6793329aed2e37f6170d571d52ad9298f9bde5f97a3。独立复算清单 8948 项、5 程序集、15 份正式检查散列，均与现场文件一致。仅文件只读复核，无 Unity 或 CLI 调用。

与 whole-r02 518cc153 同路径集合。仅 4 源与外层 UIFight.prefab 字节变化，另两份 Assembly-CSharp 与 Editor 程序集变化。四源与本目录 four-source.json 和 SOURCE-REVIEW.md 所审完全一致。参考索引仍有 559 中 196 项漂移，采用此前实际方法、重载与同字节源复核，未刷新基线。

- Q01 正式规范及人工复核通过。oathx-code/13 的 319 源、6303 成员有对应清单实物，6303 成员有文档。9 条 review 与第 2 轮逐条相同，沿用 ../whole-fix01-code-review/Q-R02-independent.md 的人工结论，增量按 SOURCE-REVIEW.md 的四源检查。
- Q02 架构通过。383 文件、14 系统，正式源哈希匹配、零问题。四处改动限定于战斗显示、状态展示顺序及有效生命周期，未改变数据、结算和所有权边界。
- Q03 静态通过。状态按来源和存活插入顺序更新、删除及解绑，HUD 复用既有表面、动画和生命展示，原 Metadata 与框架未变。动态仍需原第 21 项真实输入、刷新恢复与同源顺序，31、32 的死亡淡出、复活和真实后继轨道旧回调清理等运行证据。
- Q04 正式编译、静态资源及检查时刻 Console 通过。compile 等待完成且 isCompiling=false。2026-12-12 13:08:35.6404460Z 的 error 查询 0 条。复用未变化的原生资产、配置及前轮有效证据。该查询不覆盖接下来的运行时错误和清理。

## 六个引用

8 份 modify 均成功，包括两次设置长度 3 与六次 RectTransform 赋值。独立按保存的 UIFight 文件解析 stageBackings 对应 Surface1–3 的 StagePlate1–3。laneShades 通过外层三个 stripped 引用指向同一嵌套实例 5079976666830382219、原 GUID 2b18267b8f886a34d86d5955b76ddaf8 的源 Shade0–2。逐一核源 RectTransform 和 GameObject 名，与 recursive 中三组 LaneOverlays/LaneOverlayN/LaneEndN/ShadeN 路径一致。内存剔除两个数组和三个 stripped 块，字节散列完全复现上轮原文件。UIBattlePassage 及全部 meta 未变化。

recursive 记录 1054 节点、2994 组件、818 引用，零缺脚本与缺引用。该记录没有展开这两个数组，六项结论依据写入回执和保存文件的逐项解析。未声称获得运行中实例数组读数。

动态按原定 12、21、26、31、32、37、38 复验，含首帧时间门禁、长短标题与背景、安全区、真实触控和结束层遮挡。仅签上述静态部分，独立功能、动态媒体、运行时 Console、恢复与最终三签待实际证据。
