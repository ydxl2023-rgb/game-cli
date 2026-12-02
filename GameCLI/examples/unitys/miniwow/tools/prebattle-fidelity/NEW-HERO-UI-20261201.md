# 获得加伦页面复原

问题：原实现只有召唤背景、粒子和小尺寸角色，遗漏原 NewHeroPage 的整个英雄信息层。

依据：用户本轮原作截图；`UINewHeroView.Refresh/OnRenderSkillItem/RefreshStarList`；Hero/NewHeroPage、NewHeroSkill、Common/CommonSkill、HeroStar。原组件尺寸及来源哈希记录在 `newhero-source.json`、`newhero-common.json`。

原英雄125配置：石盾加伦、优秀、初始一星、盾战；推荐技能1250101/1250102/1250103，对应沉重打击、坚韧之心、身强体壮。当前首次获得页面按该初始状态展示1级、2星解锁、3星解锁，不模拟升级、解锁或战斗规则。

- 原 common_title_14 标题卷轴、card_2_0 品质牌、common_icon_10 星、zhiye_01 职业图标。
- 原 skill_bg_2、10016 技能图、common_icon_16 锁、common_title_20 等级条，保留原三列结构。
- 文案新增CommonText数字ID30045～30053，经Excel/e2cs正式导出；运行时从语言表读取。固定首个英雄的显示引用由编辑器序列化绑定，不在运行时查找对象。
- 原720×1560信息层按等比缩放适配1080×1920并水平居中；保持已有召唤光圈与角色脚底位置，将角色高度从190调整到380设计单位以对齐参考图。
- 保留全屏点击关闭，以及关闭后牧师对白/黑屏过渡。信息图形不拦截关闭点击。
- 此页当前服务首个加伦的招募剧情；不宣称已经完成任意英雄通用获得界面。战力增长横幅仍属于前一轮未完成项。

制作：`build-details.py` → `install-details.ps1`，正式UGUI与Animator CLI并原生Prefab绑定。资源用途/源与目标哈希见 `newhero-resource-ledger.json`；没有重新绘制原作图标。

代码检查本轮2文件0 error；development 559文件current。运行验收及截图随后追加。

最终验收：`opening-runtime.json` passed=True，Console 0 error；检查点 Library/OpeningQA/prebattle-user-20261201-104627.json 已恢复并停止Play。最终真实招募截图 `recruit-received-runtime.png`，可见任务完成卷轴、英雄信息和三项技能。关闭按钮raycast点击后，牧师对白、黑屏叙事、医院修复均通过。品质牌保持原图236×94比例；关闭提示及技能等级使用原正文类字体。
