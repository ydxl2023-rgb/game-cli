# candidate03 独立复验中退回

SHA `05d055d34a5d68120a47c5768e72bdbafaa9120854fc53fe64e9fc4471276093`，5691文件。R02已独立重新inspect原生kuosan.m_Mesh并核对两个OBJ原字节，确认修复；证据candidate-diff-audit.json、R02-native-inspection.json。

已通过：calling-normal-01实际完整24步、12.451秒（原12.2058秒+帧调度）及HUD恢复；reveal-01的真实skip、Return登录中断、完整Stop恢复、加载取消/重复关开、81001不足、已有139拒绝、真实5/15碎片。各组同一事务只扣一次/获得139一次，调用重复业务请求不改变台账，结果显示和ACK分开，效果相机/RT释放，原档恢复和冻结检查通过。原始CLI与scoped-result保留，不扩大成全项签收。

R03 / P2 / H02：1080×1920全屏下CloseClick minY=-12.3000259，maxY88.49998；source按钮116×96，scale .7×1.5的121.8×100.8尺寸正确，但baseline top1831.5使底部超屏12.3。原图alpha覆盖全尺寸，实际截图与放大底部crop确认箭头尖端/黑边被截。模拟安全区同样低于底64安全边。原01按钮曾在屏内。

R04 / P2 / H02：只展示诊断确认2400全屏的主招募内容外框底部约2043，而bottom footer顶部约2283，中间约240px露出3D世界形成断带。2160/2340的图也呈逐渐增大的间隙。中心固定高背景与bottom footer移动差异造成；不是上部明确保留的原3D世界透景。

完整记录见[R03-R04-layout-defects.json](R03-R04-layout-defects.json)。viewports-01首组在R03中断；call-layout-diagnostic-01用一个受保护实际60219未付费档依次取得4高度×全屏/模拟安全区8张真截图，无招募事务。所有失败证据保留。未修产品或冻结基准；用户native SHA f815e6…恢复一致，5691文件无漂移，Console0，最终两Play旗false。Unity已明确交还开发修复04。

其余适配组、完整第二章新候选续玩和首章Home事件兼容尚未完成，不因准备了脚本而标passed。B01仍incomplete，不继续长查视频。
