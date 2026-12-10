# candidate06 原Inn补货对白透医院缺陷复验 R2

R2-P05原截图现象closed。正式manifest2f9364eef9cef7a978b19e10f417ef105e1676c488091f57e5e2fc89ccfd9b42，run20261209-205836-party-hospital-boundary。原合法输入健康100、Hospital.visits空、Inn实际129/133 NoFood等待。没有制造医院伤员来取消Inn等待掩盖原截图来源。

原源10de42d0c3ce47c6809ba7370557f952，352闭合文件独立SHA零差，349帧26.72秒、MP4 SHAe33fe01ca00d59974ada68c7bf834ba44875daaafa1198e9d6817ea9e3f3e596。720采样/TSV VFR/vflip/禁B帧、无删除等待。先scan全片1图及索引，再inspect19.6–21.3和24.2–26.7两图/索引；23.75唯一完整帧核整个医院是否实际无黑Chat遮挡，不以alpha数值代目视。

实际Main可见原Inn缺餐黑“该补货了”对白；真实进入医院后，从牧师到商品/材料/返回完整区没有世界黑对白，23.75完整帧商品区清楚可见。关闭回Main后原等待对白恢复在当前原英雄挂点。整个前/中/后原件都显示Inn129/133 phaseWaiting/reasonNoFood、Hospital空，表示等待业务没有被取消或改成满健康而消除。对照frame386/TSV12.852706 before、605/23.7545319 inside、663约26.1756172 main；医院现group active/enabled一直true、alpha1→0→1。静态已核HomeScene三实际反馈group数组、Inn/Equipment root组及Canvas/strippedJoystick原bytes不变，结合画面实证才能关闭，不是只凭Hospital组0。

原材料与库存、已付治疗/独立float不因显隐改变；本输入没有治疗所以不据此签恢复浮字。患者Widget独立与Main零秒+125/+5在C05已真实审，C06 UI/经济/Tick完全未变且原模板59record仅ID重建、语义0差；非空尺寸往返后续会再次实看患者。本报告不把C05“医院组隐藏”替代当前Inn原repro，旧C04/C05失败及归属纠正完整保留。

C06当前Console0/有效结束，R独立精确恢复通过。原Main BubbleLayer覆盖缺陷在实际Inn重现范围passed，R2-P05closed。完整UI暂不签，六药横滚详情/未来来源泡锁定/画幅安全区等仍待其实际媒体；功能和恢复归R原件，不由R2操作Unity。
