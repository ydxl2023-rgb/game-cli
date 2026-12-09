# MW-024 原传送门程序与战前战后画面独立只读审查

本轮未启动 Unity Play、未操作注册表或存档、未修改交付代码与资源。复查目标是 dev-source-portal-1 录制和开始本轮时的 SourcePortal.shader、已导入材质、布局输入。开发随后可能继续修订，以下缺陷须对新候选复验。综合状态 failed（存在可复现视觉与时序差异），不替代 native-round1/native-boundary1 的功能结果。

## Shader 原程序与材质

passed。独立从 fxshader.shader.json 的 compressedBlob 用 LZ4 解压 803220 字节，经 UnityPy ShaderProgram 解析 199 条记录。原 Shader 名 Zombie/Effect/UberParticleShader，AssetBundle ID 6343347784163577601 与门材质引用一致。12 份材质的关键词精确命中程序1、11、36、104、107、119，原始程序字节与开发保存的六份 GLSL 全部一致。Default-ParticleSystem 属于另一 Shader，未强制套入本移植。

人工逐段比较确认：主旋转初始角乘0.0174520072再加时间乘角速度；主UV先做原ST，再加frac(time*Ani.zw)；MASKALPHACHANNEL/MASKTWOALPHACHANNEL 的原变体实际选红通道，否则选alpha；对应遮罩色通道参与相乘；_IsGenerateAlpha在主图原alpha和red间选择；_MaskPower乘RGB；Blend/Cull/ZWrite/ZTest/Stencil状态与源ParsedForm一致。没有发现这六个选中变体的公式性错误。GLSL ES100到CG/HLSL的平台精度、采样和光栅差异仍不能靠静态阅读证明逐像素相等。

独立只读解析现存12份Unity材质，比较Shader GUID、有效关键词、renderQueue、声明属性内原floats/colors、各非空原纹理GUID、scale/offset，全部通过（浮点序列化容差1e-6）。见 shader-source-recomputed.json、material-checks.json。

## 字体、头像与运行画面

passed 源码对应。StartGame.InitializeUI明确设defaultFont=FangZhengLanTing；Gather/Result职业、等级及MapName/n99未显式指定其它字体，应取默认。两种实际字体文件与提取原字体逐字节SHA256一致。当前制作代码将这些节点改为方正兰亭；新录制职业笔画已明显接近原片。GatherHead.n43原图尺寸57×57、偏移(4,4)，当前空头像已按此修正，原来的约62像素外轮廓缩小到与原片接近。三个等级1均可见。GatherTeam.join每0.125秒启动下一子项in的来源已核对。

使用录制原帧生成 dev-contact.jpg、gather-paired.jpg、result-paired.jpg，原始源帧为720×1600；记录共1442帧，末帧73.48587秒。该录制可见地图、详情、集结、传送、三路、结果和回城。复用历史原片252/306截图，未重新提取全片。

## 交回开发的具体缺陷

1. 战前首队战力图标当前约x73–101，原片约x89–118，向左约16px；实际文字508居中位置差别较小，主要是图标到文字间距。原GatherTeam.n49对powerTxt有Left_Left关系，powerTxt自动尺寸且pivot=0.5。不能只放作者x51而忽略运行时文本尺寸。原始阈值与窗口见geometry.json。初次口头报告的方向曾读反，已经纠正，本报告以720原图核对为准。
2. GatherHead.in的ease=5，FairyGUI EaseType中5是QuadOut；当前HeadEntranceScale/headEase/bounceEase使用CubicOut。底板n51 y1560→982/.533333的ease也是5；当前也为CubicOut。team0/1/2在延时后展开为ease26 BackOut，当前对应。
3. TaskFinishTips.in的图标/文字淡入和淡出为ease5 QuadOut，当前TickOutcome使用线性进度。卷轴2.25秒后.25秒内由.55缩到.44为ease25 BackIn，当前线性。曲线仍须对原包具体FairyGUI版本再核定；本轮下载的EaseType/EaseManager来源为FairyGUI-unity master，只作枚举映射佐证，未假称其是原包完整反编译。
4. 原片集结顶栏为“点击英雄编辑队伍 剩余：3次”，新录制仍是“成员集结完成，准备出发”。这既是文案差异，也涉及实际编辑次数/操作规则，不能只替文字伪造。
5. 新门已比旧同心环表现柔和，但单帧中仍有不同形态和亮度；原片与当前粒子相位、shader时间未锁定，不能由单帧阈值断言世界位置偏移。结果卡底部装饰花纹当前显著，原片更淡；须进一步核对底卡纹理、九宫格和尺寸，而非仅调色掩盖。

## 证据边界

胜负、手领400、重复领取、旧档、A/B/A、真实重进与长动作暂停的先前独立结果分别在native-round1与native-boundary1。此轮没有重新运行这些功能，不能将之前通过外推为新候选整体验收。原村庄49841f5a727cf0ffe56ae3693dec06ed仍未恢复，现存已知夹具保护不等于原档恢复。
