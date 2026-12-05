# Systems 原作风格整理

范围：Systems 下 50 个手写 C# 文件；保留任务前已有工作树改动。GamePlugin、生成器、配置表、框架包、预制与存档未因本轮风格任务修改。

主要变更：统一多行英文 XML、代码分组与换行；Login 使用单一顺序请求身份、Try 地址解析，缩小成功回复异常捕获范围；HomeWorld 删除重复错误边界、透传方法和不必要字段；Hero 去除重复等级校验；LocalServer 去除通信层已有线程校验，保持数据库所有权与认证；DataBaseService 删除 GUID 解析后的重复校验。

逐文件审阅见 login-review.md、hero-review.md、server-review.md、fight-home-review.md。Login 独立复核见 login-acceptance.md；其中 Bind 顺序建议经当前 OX007 核对不适用（Bind 不在指定生命周期列表），保留原位置；CopyServer 初始化器换行已修正。

## 验证

- development 来源漂移：559 文件 current。
- CodeVerify oathx-code/11：51 个手写文件（含 GamePlugin），0 error。
- 架构检查：51 文件，0 issue。静态覆盖不等于完整运行证明。
- 19 项本地协议/数据库/存档回归通过：business/results.txt。
- Fight/Home 既有核心27项、Home逻辑42项、状态机28项通过，见 fight-home-review.md。
- Unity完整运行 PASS ALL（unity-result.txt），长距离目标到达160.5,150.5，既有角色档案保持一致；临时探针移除后再次编译通过，Console零错误。

人工检查的 review：CommonText 的可选格式参数；ItemSchema 旧Lua缺省集合/默认加法映射；LoginEntity 的原子配置接收；LoginSystem 对空/晚到协议回复的过滤均有实际语义。GamePlugin 条件编译 review 属于已有代码，本轮不改。未更改检查器以跳过规则。

首轮编译发现摇杆方法重排误带类终止括号，已修复。第一次完整UI探针在长路径阶段调用已删除的私有 Step 方法失败，之前的登录和移动检查通过；已改为调用 LogicWorld.Update 同一路径并完整重跑，保留 unity-first-run.txt 供追溯。

未执行远程服务器联调或Player构建；本轮不涉及打包配置。未提交或推送。
