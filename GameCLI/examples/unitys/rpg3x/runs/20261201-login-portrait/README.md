# 登录UI竖屏修正

用户最新要求覆盖上一轮横屏设计：1080×1920竖屏。保留旧图、Logo浮动、登录Button和服务器Dropdown，不新增入口。

本轮同时修改：Login prefab全部主控件的真实RectTransform、背景完整UV、Logo原动画位置、场景CanvasScaler参考分辨率、Player默认宽高与Portrait方向（关闭横向旋转）、Rpg3xIntegration的Configure/SetGameView默认值、UIStudio revision9。不是仅修改Game View截图尺寸。

背景完整显示旧1080×1920图；Logo恢复旧920×259比例及顶部位置；登录按钮保留易点击的340×110尺寸，置于底部区域；服务器选择在其上方，下拉向上展开保持屏内；反馈提示位于底部安全留白。

复建输入input.json已包含最终RectTransform。prepare.py是初次转换，之后fix-rects.py补齐旧显式矩形覆盖，复建必须使用最终input.json或依次执行两脚本。CLI ugui先dry-run再生成，之后bind.ps1恢复原生Dropdown/Toggle及VM；脚本不可直接重复Add到已有组件。

旧runs/20261201-login-legacy-ui为横版历史证据，当前以本目录及独立验收为准。业务数据与登录服务范围不变。本轮仅为竖屏UI修正。

最终独立验收通过：原生1080×1920完整背景无黑边，登录/下拉展开/滚轮末项选择/外部关闭可操作，5个CanvasScaler与Player Portrait设置一致。编译/Console零错误；221份冻结交付哈希未变；探针已删除，结束于Edit模式。见 [报告](acceptance/report.md)、[竖屏效果](acceptance/closed.png)。通用比较器的2项原生Dropdown射线限制及35项未覆盖仍保留原始状态，不等同Player构建或真机验证。
