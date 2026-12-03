# HeroCalling 原资源与机制

本次仅为开发补证。没有操作Unity、写入Assets、修改产品C#/配置/预制或给产品签收。解析器为UnityPy及既有FGUI reader；资源恢复到research/downloaded-bundles，全部native数据与依赖导出在本目录。原反编译C#与固定版本public FairyGUI reader区分记录，后者不能冒称原native方法体。

## 原页面与卡片

[fgui-calling.json](fgui-calling.json)由原Hero v7包`59b8019f…`重新解析，包含控制器、gear、relations和transition。HeroCallingPage `ui://e31fc1kbp8ksbk34g7`为720×1560；bg是GGraph，alpha .8，in transition .625秒到.9；实际bg点击直接关闭Calling，OnHide再开结果。页面3卡`hero_0/1/2`引用CallingHero `p8ksbk34g9`，221×409，anchor坐标(131,899)/(360,899)/(587,899)，pivot(.5,.78,true)。count控制器0表示3卡，1为非3卡；原业务列表数量决定，不自行把未使用布局当成本章新增需求。

CallingHero使用BodyIcon **GLoader静态图**，不是CallMain的FightModel Spine。quality控制器0～4；gray0/1对背景`zhaomu_bg_6`和heroIcon执行白色→(125,125,125,255)变暗。bgGraph(110,374)、qualityGraph(110,322)均为100×100、中心pivot。heroIcon为212×238，位置(4,154)，scale .7，pivot(.5,.5,false)，fill=None、center/bottom、autoSize=false。

三个原tbhero：143/127/139均HeroQuality Epic=2。loader的源图尺寸143=248×284，127/139=330×292，**fill=None不会压缩进212×238**。原PNG是atlas packed crop，不是完整透明画布；[body-icon-provenance.json](body-icon-provenance.json)已核对指定atlas逐像素并提供[补边原图](body-icons-padded)。143 offset(30,9)、packed218×238；127 offset(51,0)、packed246×260；139 offset(78,15)、packed185×242。补边只把原像素复制到original_size透明画布，无缩放、重绘。

相对卡片左上、FGUI原720设计坐标（x右/y下）的最终图像矩形如下；统一×1.5为1080设计，尚需保持原父级relations与产品安全区适配。

|英雄|完整透明画布rect x/y/w/h|实际packed有色crop rect x/y/w/h|
|---|---|---|
|143|(23.2,157.5,173.6,198.8)|(44.2,163.8,152.6,166.6)|
|127|(-5.5,151.9,231,204.4)|(30.2,151.9,172.2,182)|
|139|(-5.5,151.9,231,204.4)|(49.1,162.4,129.5,169.4)|

推导：pivotAsAnchor=false使loader中心保持(110,273)，scale .7后的loader框左上(35.8,189.7)。GLoader原sourceWidth/Height为FGUI item完整尺寸，center/bottom偏移为((212-imageW)/2,238-imageH)，然后整体乘.7。完整卡左上为anchor减(110.5,319.02)。使用补边图时不要再叠加trim偏移。[mechanism-evidence.json](mechanism-evidence.json)保留输入、计算和public reader快照SHA。

## 六类原特效

六bundle都按同版`DefaultPackage_106.202611191278.bytes` SHA eaa96b988119465bf172a0527f3317897e44348f53c03c4461aefb1d831996c7精确查名，从原CDN取回并核对长度、MD5与fileCRC。完整URL、headers、UnityCRC、SHA见[bundle-downloads.json](bundle-downloads.json)。共同materials/models/textures已是同版验证分包；额外取得unityshaders，见[dependency-bundle-downloads.json](dependency-bundle-downloads.json)。

|prefab|根GameObject PathID|节点/粒子|原duration/loop|
|---|---|---|---|
|e_zhaomu_beiguang_2|6240527002729744101|3/3|2/1/2秒，全部loop|
|e_zhaomu_dengguang_1|7499897251506108850|6/5|根2秒；星1、其余2秒，全部nonloop|
|e_zhaomu_choukaguang_1|1368884420748237465|4/4|2/2/1/2秒，全部loop|
|e_zhaomu_baokai_1|-3421152581053112679|10/10|根2秒，子1.1/2/.25/1等，全部nonloop|
|e_zhaomu_chouzhongguang_2|6950142486177121979|3/3|2/1/3秒，全部loop|
|e_zhaomu_dibuguanghuan_1|-3265139185505183907|1/1|8秒loop|

根与各子节点只有Transform/ParticleSystem/ParticleSystemRenderer，没有AnimationClip/Animator/Spine；效果时长不能冒称为动画片时长。完整Initial/Emission/Shape/Renderer/曲线、局部变换与PPtr见[effect-inventory.json](effect-inventory.json)。闭包为27GameObject/Transform、26ParticleSystem/Renderer、14Material、2Mesh、17Texture2D、1原UberShader，未解析外部引用0；内建Unity mesh明确列为builtin，不伪造本地文件。两网格均Cylinder001但PathID不同，应按PathID保留，不能同名覆盖。dependencies有PathID命名原始数据、OBJ及PNG。

原EffectBehaviour.Initialize检查所有粒子loop，任何loop即整体loop。非loop maxTime按每粒子startDelayMultiplier+max(startLifetime.constantMax,constantMin)+duration取最大；不是只用根duration。UIUtils.ShowUIEffect复用/更换同一GGraph的GoWrapper，替换前Dispose旧effect；底环局部pos=(0,0,100)，其他默认zero rot/pos、scaleOne。不能堆叠同一Graph的灯/抽卡光/爆开而不释放。

## 原时序与相机换算

原UIHeroCallingView在OnShow保存服务器已提交结果、三候选；每卡先装BodyIcon、quality=2、gray=0和beiguang_2。await dengguang_1加载后，DoLooping先等2秒，原6快圈（18步）按`0.6*Lerp(1,.12,1-(1-i/18)^5)`间隔加速；第一步立即执行。再1慢圈加targetIndex2，循环0～5共6步，用`.072+(1.08-.072)*(i/5)^2`间隔减速，最终落139。再等1秒换baokai，再1秒将qualityGraph换chouzhongguang_2、bgGraph装底环，等3秒关闭Calling。对本三候选总时序约12.205814678秒（不包含首次灯光异步加载时间）；逐步绝对时间见mechanism-evidence.json。OnHide Kill sequence并Destroy效果，然后打开结果；点击背景是表现跳过，不是另一次抽取或发奖。

原StageCamera序列化在data.unity3d中已解析为level0 GameObject4/Camera13 ortho5，Mono20通过PPtr解析为FairyGUI.StageCamera（globalgamemanagers.assets1029），原文件SHA再次核对一致。尾01000000与constantSize=true吻合；固定public StageCamera constantSize路径保持DefaultCameraSize5，但原native方法体未恢复。UIUtils实际源码`unitsPerPixel=ortho*2/1560`支持原156像素/世界单位；1080设计×1.5为234。isolated RT需按实际像素和Camera投影换算；不要把其与SkeletonGraphic.referencePixelsPerUnit再重复乘。证据快照在source-evidence及mechanism-evidence.json。

开发可复用既有collect-effects/MiniwowOpeningEffectsSetup，在正式导入阶段选择以上6个name。本研究未执行该导入，也未运行效果、验证shader还原或替产品验收。
