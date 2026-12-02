# 加伦开始治疗时打开医院

## 触发和归属

HospitalSystem 接收 HospitalPatientArrived，HomeVillageEntity.BeginHealing() 成功后打开医院。只在实际治疗开始时触发，不在开始寻路时提前打开。手动进入医院与自动打开复用 OpenHospital；系统之间继续通过事件交互。

## 治疗表现

UIHomeHospital 显示患者 Spine、脚下绿色进度条和剩余秒数，直接读取实体 remainingSeconds 与配置 service.seconds。角色位置及比例在正式医院预制中保存；进度条复用现有原作资源。关闭医院不终止治疗，重新打开仍显示当前治疗状态。

## 验收

运行 tools/prebattle-fidelity/verify-patient.ps1，使用隔离存档和真实患者到达流程。patient-acceptance.json 记录通过：自动打开、角色及倒计时可见、药剂从 10 减至 9、英雄金币从 500 减至 450；重复到达不重复消费；关闭页面后恢复至满生命。Unity Console 错误为 0。

代码检查 oathx-code/9 无 error。人工复核的 UI 查找仅位于 Editor 预制构建和验收代码，业务 UI 引用已序列化。

测试结束恢复 patient-user-20261201-113423.json 并退出 Play。本次验证针对治疗触发及患者表现，不代表医院全部界面已与原作逐像素一致。
