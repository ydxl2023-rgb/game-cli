# 编队轮廓节点（2026-12-03）

统一入口PathfinderService.GetFormationContour：定点世界中心、格中心、整数坐标及Unity Vector3适配，配置FormationOptions，返回只读FormationNode快照。内部FormationContour不对外暴露。

支持Circle、Star、Triangle、Trapezoid。圆等角，多边形保全部顶点，再稳定细分最长间隔，近似均匀。参数、方向、最少节点、尺寸边界详见包README。Star内径限制保证凹五角星；checked中心叠加避免溢出。节点保留原几何位置与独立导航投影，越界/阻挡/同格节点保留数量和索引，无自动挪动、分配或移动角色。

验证：
- GeometryTests：形状数量、圆半径、顶点、旋转、确定性、最少节点、尺寸/中心溢出通过。
- ServiceTests：四形状各20槽位、固定顺序/旋转、几何Y与烘焙Y分离、只读快照、动态阻挡、同格/越界标记与重载通过；shapes.json为实际输出，formation-contours.png由其绘制。
- 独立ReviewTests：四形状最小尺寸4096点均唯一；只读/旧快照/溢出/凸十边形拒绝通过。review.md记录边界。
- Unity真实Vector3：四形状共80槽位，角色从一个槽位注册后到达另一槽位，非法坐标拒绝通过。
- 代码及架构检查0问题；最终编译和Console检查见记录。

Walkable不代表可达/预约空闲，sharesCell须由编队分配处理；角色目标仍为格中心。未实现区域填充或角色匹配算法。本轮不改现有寻路/移动算法。development漂移检查559文件无变化，临时Unity探针已移出Assets，未提交推送。
