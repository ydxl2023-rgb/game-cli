# Widget 开发依赖

框架基线为 GameCLI 提交 a517abfdac1603e0ca00f72e34272e2768056615 中 development/client 的 com.oathx.widget 和 com.oathx.widget.extension。使用相同基线的 UISender、IUIRequest 和 GamePlugin 启动适配器。

页面通过 Bind() 连接当前 VM 的按钮，Active() 处理每次打开的展示，Invalidate(entity) 刷新数据。UI 请求类型放在所属系统的主 UI 中。按钮优先 Send，延迟派发使用 Post。系统订阅请求并操作实体。

完整开发规范：https://github.com/ydxl2023-rgb/game-cli/blob/a517abfdac1603e0ca00f72e34272e2768056615/GameCLI/skills/oathx/development-rules/SKILL.md
