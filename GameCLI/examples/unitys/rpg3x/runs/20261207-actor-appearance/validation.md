# 验证记录

- Unity 2022.3.62f2 编译成功，最终错误控制台 0。
- unity-result.txt：Home 登录、角色实例/控制器/附件、蒙皮、摇杆运动、退出、加载取消、失败恢复、重进 PASS ALL。
- avatar-result.txt：装备覆盖与卸装回退、分离配置快照、同/不同外观并发、容量1缓存淘汰、实例独立、动态蒙皮、取消、缺资源报告、缓存及实例共享Mesh最终释放 PASS ALL。
- appearance.png：两套实际装备网格的近景验证；poses.txt记录武器路径与动作状态，早期失败阶段的记录保留用于说明修复过程。
- code-verify.json：客户端本轮涉及的10个文件无error，保留GamePlugin既有未激活预处理分支review。Player配置加载仍未打包，本轮不宣称Player验收。
- architecture-verify.json：无issue。
- avatar-package-code-verify.json：旧XAvatarSystem整文件存在130项既有规范/人工检查提示，未为本任务重写整包；本轮修改区域未检出error，Renderer节点查找是模型装配，不是UI引用查找。
- git diff --check：本轮涉及角色、Home和Avatar包范围通过。
- 资源闭包与独立审查见../20261207-avatar-resource-audit。审查发现的缓存模板跨yield和生成Mesh生命周期问题均已修复，并完成专项运行验证。

三个 *.cs.txt 是已移除的Editor临时探针/导入工具，按需恢复到Assets/Editor后asset refresh即可使用对应Library请求标记。不得将旧工程设为写入目标。
