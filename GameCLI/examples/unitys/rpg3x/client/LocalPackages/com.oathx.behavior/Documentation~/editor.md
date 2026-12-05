# Behavior Editor

菜单：Window → Oathx → Behavior Tree。

New 创建一个等待一秒的单体树；Open JSON 打开 AI 或人工创建的同格式文件。Add node 添加节点，端口拖拽连线，Delete 删除，节点可移动。点击节点后右侧可设为根节点，并编辑参数和 children 顺序；children 数组顺序就是执行优先级。重建视图后的右侧为全树 JSON，可修改 treeId、domain、blackboard。

Apply node/document JSON 将文本改动应用到草稿，支持 Unity Undo/Redo。Validate 验证运行契约并定位首个错误节点。Save 只保存合法树；外部文件变化时拒绝覆盖，必须重新打开。保存使用临时文件与替换操作。Auto layout 按树深度和 children 顺序排布，循环和未连接草稿也可安全观察。

业务可通过窗口的 catalog.RegisterLeaf 注册叶节点 schema。观察入口 Observe(label, tree)，传 null 取消；下拉菜单选择实例，按需每150ms读取该实例快照，显示节点色彩、黑板和错误。绑定与调度由宿主负责，窗口不推进战斗时间。实例必须对应当前打开的树定义才能正确按节点 ID 映射。

Wait 和业务 schema 参数提供基础字段，$key 表示黑板引用；Vector 使用高级 JSON 的 value/x、y、z 三轴。子节点顺序可使用 Up 按钮调整，Document / Blackboard 返回全文编辑。JSON 属性面板用于高级参数和黑板，便于与开发 AI 对照；不包含复杂类型表单或运行中修改树。未保存草稿关闭窗口会丢弃，关闭前请保存。

