# FixPointCS 本地依赖

上游为 https://github.com/XMunkki/FixPointCS，固定提交为 a852f05b428a942f8dc274ee516a893ae224e0d4，使用 MIT 许可证。

- FixPointCS/ 保存上游的 Fixed32、Fixed64、FixedUtil 核心算法，命名空间为 FixPointCS。
- Types/ 保存适配到 Oathx 战斗代码的高层类型，命名空间为 Oathx.Battle.Maths。
- f32、f64 是标量类型。F32Vector2D/3D/4D 是 16.16 向量。F64Vector2D/3D/4D 是 32.32 向量，F64Quat 是 32.32 四元数。
- LICENSE.txt、README.md、functions.md 为上游许可及说明。
- UPSTREAM.json 的路径记录是上游原路径，便于升级时核对。实际本地路径和类型名称已按项目语义适配。

核心算法文件保留原始字节并通过 Git blob 校验。高层类型从上游 Examples/FixMath 迁入本地 Types 后统一改名。上游版权注释和 MIT 许可保留，适配只改变文件路径、命名空间和类型名称。文件现提取到 com.oathx.maths 包，由 oathx.maths.asmdef 编译，无 UnityEngine 依赖；Battle 与 Pathfinder 共用同一份类型。为保持业务源码兼容，保留 Oathx.Battle.Maths 命名空间。

2026-12-02 在 Unity 2022.3.62f2 中编译成功，Console 错误为 0。GameCLI 原始报告位于 runs/20261202-fixpointcs-import。代码风格检查将上游源码的命名和注释差异报为 error，全部位于此依赖目录。架构检查为 incomplete，原因是 Fixed32、Fixed64、FixedUtil 保留上游 C++/Java 转译条件分支。编译结果验证的是当前 C# 分支。
