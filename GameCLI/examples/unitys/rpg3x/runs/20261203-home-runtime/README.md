# Home 可操作角色与本地战斗运行时（2026-12-03）

## 完成范围

登录进入 Home 后，HomeSystem 等待 HomeWorld 完成角色与运行时初始化才发布 HomeReady。HomeWorld 创建独立 XFightSystem/IFightRuntime、PathfinderService 和 XFightRenderer，加载或首次创建本地默认 HeroEntity，注册 Actor 并安装 AIMaster。默认英雄与出生点、阵营、帧率来自 propConst.xlsx 的 CONST_HOME_RUNTIME；本轮仅注册角色身份并使用 HeroEntity 的模板移动速度，尚未完成全部属性、技能和装备效果向 Actor 的转换。

移动链路：点击/键盘 → 当前 Actor.input → AIMaster 目的地 → 定点 A* 导航 → FightInput 位移 → IFightRuntime 帧 → XFightRenderer → Unity 动画/相机。每次逻辑帧使用同一 f64 步长，Unity 坐标只在输入和表现边界转换。Home 本地调度将单帧积压限制在 0.25 秒，不宣称网络锁步或回滚。

## 操作

- 点击地面移动；桌面 WASD/方向键按摄像机方向移动。
- 拖动画面保留平移；滚轮和双指手势保留缩放；短触地面作为目的地输入。
- 切换 Actor.SetInput 后不再调用已释放的旧输入；切换时停止旧导航，松键/停止在安全格边界完成当前段。
- 离开 Home 释放角色、Input、导航与视图；再次进入创建一个新运行时。

手机触控代码已接入，未做真机触控验收。当前没有屏幕摇杆、攻击、伤害、敌人、自动战斗逻辑或完整养成 UI。

## 原始资源与导航

- Boy01.fbx、Idle/Walk FBX 和四张 Albedo 来自旧 RPG3X Art/Heros/Boy01；依原 prefab 启用状态及真实材质 GUID 链复原，不修改模型形状。遵循用户既定原作风格，覆盖默认 Ranch 建模风格；没有新造替代角色。
- HomeGrid 来自既有 original-nav-triangulation.json 的 Unity XYZ 数据，高度减 35 对齐已批准场景；365×366、0.5 米、58966 个可走格，边界侵蚀一格。运行时使用 com.oathx.pathfinder 标准 A*，不调用 Unity NavMesh。
- 配置出生点映射到 (-23.75, 0.161392212, 14.25) 格中心。角色可见模型高度约 1.82451 米。
- Home.unity 仅增加 47 行 HomeRuntimeBindings 组件根节点，原场景几何/布局/相机序列化未修改。相机运行时跟随角色位移，保留原角度与投影。
- Assets/Editor/HomeAssetsSetup.cs 为可复现作者工具。Build 生成目标资产，Bind 只绑定现有 Home；拒绝覆盖打开且未保存的 Home。模型生成使用 PreviewScene。

## 验证

- unity-result.txt：真实 App/Login 按钮路由进入 Home，单一 Actor、移动、相机跟随、越界拒绝、Input 移除/替换、退出清理、重进、新运行时身份、错误出生点清理与恢复均通过。
- home-runtime.png：1080×1920 实际 Home 相机渲染；已检查原角色材质与待机动画。电脑操作工具还验证了实际点击地面后的角色移动；短键盘按键输入已发送，未据此声称完成长按/真机验收。
- ../20261203-home-input/results.txt：10 项输入所有权与生命周期测试；behavior-results.txt 为原行为树回归。
- code-report.json / architecture-report.json：20 个修改及相关生产文件，0 errors；3 条旧参数判空 review，架构 0 issues。全项目报告另存 project-*.json。
- assets-report.json：模型可见尺寸与导航网格、最近出生点。
- 源导入首轮发现内部材质名 lambert3 与 prefab 材质名不同，已按 mesh→material→texture GUID 修正。临时探针一次 marker 读取与写入竞争报 IOException，重试后验收完成；探针已归档移除，不进入产品运行。

英雄存档使用现有 StorageKey 的 HomeSystem/HeroEntity/heroId 命名及英雄配置 ID，在 Application.persistentDataPath 下保存本地档案，不声称在线账号接入。完整 Hero→Actor 战斗属性转换、战斗技能/BUFF/伤害以及 Player 配置打包另行实施。
