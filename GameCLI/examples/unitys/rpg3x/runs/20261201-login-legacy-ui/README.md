# 旧登录 UI 横版迁移

需求：以 v0 登录页为产品UI依据，保持新工程1920×1080横版；删除旧页没有的按钮。

来源：旧 `UILogin.lua`、`Resources/Widgets/UILogin.prefab`。真实交互只有登录与服务器Dropdown。原始资源路径和SHA256见 assets.json，prefab只读结构见 legacy-prefab.json。

当前页面使用原始背景、Logo、绿色按钮、下拉底图及选项底图5张图片；背景保持比例以cover居中裁切到横屏，Logo和下方服务器/登录控件居中重排。Logo使用旧3秒浮动动画曲线，只平移曲线位置以适应横版锚点。

删除公告、用户中心、注销、修复、协议、适龄提示、退出、好友入口和独立服务器弹窗；对应VM字段、事件订阅、ServerSelect prefab以及6个子页/列表UI和VM源码已删除。历史runs中的冻结来源仅为审计存档，不属于当前运行UI。

当前只保留1个登录Button与1个Dropdown（展开后为原生Toggle选项，不新增业务按钮）。当前配置目录的12条演示服务器、持久选择及维护禁用规则保持；未迁移真实认证/本地档案和战斗。点击登录仍显示已有未接服务提示，无伪成功。提示只在需要反馈时出现。旧BGM不属于本轮UI布局/按钮变更，未迁移。

主VM保留enterClick/canEnter/message三字段；Dropdown为UILogin私有序列化引用，Bind添加监听、Unref移除，选项ID为实体快照映射，选择通过ReqLoginSelectServer交System与Entity处理。没有运行时Find绑定。

工具链：prepare.py读取旧原图并构建16节点输入，animation.py提取旧曲线，CLI ugui预检后正式生成，再执行bind.ps1安装Dropdown/ScrollRect/Toggle及Metadata。生成器将Image默认设为不可射线命中，所以bind.ps1显式开启下拉底图和选项底图的raycastTarget。绑定脚本仅用于新生成的prefab，不重复对已有组件执行Add。

UIStudio已保存为revision7，根ID沿用T1T1Login0，保留Launch连接，旧Login子节点与动画已替换；root源码包对应当前3个主脚本与5张素材引用。Studio静态节点不原生表达Dropdown，实际原生组件/回调以Unity prefab及bind.ps1为准。未修改标准模板。

自测曾遇到Unity不在前台时frame1不推进：临时验证探针开启Application.runInBackground后正常完成真实启动，没有直接调用业务Startup。此临时设置不写入产品；最终探针需移除。

检查：architecture.json通过；code.json保留检查器不认识Bind生命周期导致的顺序命中和既有人工review。独立运行验收证据见acceptance目录，首次下拉无命中失败证据保留，修复后重新冻结复验。


横版下拉列表采用向上展开，保证完整位于屏幕内；首次向下展开出屏问题已修复，原始失败与复验分别保留。

最终独立验收：本次横版UI功能通过，5张原图哈希一致，真实下拉展开/滚动末项/选区/保存重启/维护禁用/外部关闭和生命周期均通过。两个已发现缺陷已修复复验。详见 [验收报告](acceptance/report.md)。Studio revision7 的通用比较仍原始failed：仅剩比较器不支持原生Dropdown/Toggle的2项射线差异，35项未覆盖保留，未改工具掩盖。197份冻结交付哈希无变化；双方探针已删除，Unity Edit状态，最终Console零错误。截图见 acceptance/final-login.png 与 acceptance/final-dropdown.png。
