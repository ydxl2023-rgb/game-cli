# 公共摇杆

组件：Assets/Scripts/Systems/Common/UI/UIJoystick.cs
预制：Assets/Data/Widgets/Common/Micros/Joystick.prefab

UIJoystick 只负责指针捕获、死区、方向归一化、手柄显示和释放通知。没有 Home、角色、相机或战斗库依赖，也没有共享静态输入状态。HomeWorld/HomeRenderWorld 消费公共类型；后续战斗复用同一预制及组件，实例生命周期由所属渲染世界持有。

|接口|用途|
|---|---|
|axis|摇杆局部坐标方向，长度0至1；世界自行转换到相机/场景方向|
|pressed|当前是否捕获指针|
|pressedChanged|按下/释放通知，包括短于一帧的手势|
|Cancel()|释放输入并让手柄回中|
|BlocksPointer(id, screenPosition)|供世界判断该指针是否被摇杆占用|

禁用和失焦清空输入，第二根手指不抢占当前指针。无需另建IJoystick、继承基类或为每个世界复制实现。Unity事件接口回调签名保持void。

脚本、预制及图片使用AssetDatabase移动保留GUID；序列化字段pad/handle/deadZone未变。现有HomeJoystickSetup仅是Home安装工具，已使用公共组件/预制路径，不自动执行重建。

验证见runs/20261204-common-joystick：代码/架构检查、Unity编译、运行时输入边界、两个实例隔离、Home移动/动画及退出清理。

脚本改名后曾出现Unity已加载预制缓存丢失pad引用，而源预制仍保留原fileID；强制重新导入公共预制及Home场景后，编辑器SerializedObject确认pad/handle有效（reimport.txt）。首次按尺寸排查未解决，原始失败结果保留在runs；未改输入算法或在运行时追加查找/补引用逻辑。
