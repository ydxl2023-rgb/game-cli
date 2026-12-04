# 世界代码目录

当前结构：

```text
Systems/
  World/
    PlayWorld.cs
    Home/
      HomeWorld.cs
      HomeLogicWorld.cs
      HomeRenderWorld.cs
      HomeCamera.cs
      HomeSceneBindings.cs
      MasterActorFactory.cs
  Home/
    HomeSystem.cs
    HomeEntity.cs
```

删除无使用者的 IPlayWorld；PlayWorld 直接继承 XActionStateMachine，HomeWorld 继承 PlayWorld，既有成员、状态与生命周期保持。未来世界放 World/<世界名>/，共用基类留在 World 根目录。逻辑及渲染通用库仍在 Fight/Battle、Fight/Render。

8 个脚本通过 AssetDatabase.MoveAsset 迁移，逐文件比较 GUID 相等；新目录由 AssetDatabase.CreateFolder 创建，空的 Fight/World 由 AssetDatabase 删除。不手写 meta，不重建场景或预制。原 HomeSystem/HomeEntity 留在业务系统目录，World/Home 管理世界实现。

验证与归档：runs/20261204-world-layout。新测试副本使用当前路径，历史 runs 保留当时路径与结果，不重写旧证据。28项生命周期、27项核心逻辑、42项Home逻辑检查通过；CodeVerify覆盖51个手写文件，代码/架构零错误。运行结果见 unity-result.txt；移动脚本、GUID证据与临时探针归档于同目录。

后续公共摇杆抽取：HomeJoystick已改为Systems/Common/UI/UIJoystick.cs，公共预制为Assets/Data/Widgets/Common/Micros/Joystick.prefab，不属于单个世界目录。
