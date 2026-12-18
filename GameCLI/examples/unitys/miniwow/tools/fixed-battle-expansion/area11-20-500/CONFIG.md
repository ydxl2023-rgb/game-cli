# 正式源表和验证

从产品目录运行。按 input.py --source-only、ASSETS.md 离线步骤、config.py --apply、tools/town/export-scene-config.ps1、config.py --verify --staged、config.py --verify、input.py 的顺序处理。Python 使用 -X utf8，官方导表设置 DOTNET_ROLL_FORWARD=Major。写入命令仅用于未扩展基线，已交付版本仅执行验证。

- propRecruit 追加 BattleEntry 500。propFight 追加规则 500、路线 1500、共享波次 1500、模型和技能映射各 4000、播放 28、结算 400，复用结算 100。
- propCommonText 追加 410。官方 propLanguage 从 9498 到 9516，按旧键筛选后顺序和值不变。工具 tools/recruit/verify.py 将按地区原表推导的精确集合扩到 20 区。
- 三份工作簿经 openpyxl 暂存并回读。首次保存的旧 FightModel 两处双精度尾数变化已用 --precision 从 before 原件重写，逐格相等，再经官方导表。precision-diff.json 为空表示两次 bytes 的 SHA256 未变。未手写生成文件。
- 正式固定战 304 → 804，随机 223 未变。11 份旧配置逐项复核。逻辑工具读取正式程序集和所有 Excel 数据，使用隔离链的已部署英雄及实际属性。check_logic.py 对照原始怪物、技能、关卡、胜路、各波名单、奖励与实发空集。战斗尝试 ID 参与随机状态，重新运行的动作数可能不同。
