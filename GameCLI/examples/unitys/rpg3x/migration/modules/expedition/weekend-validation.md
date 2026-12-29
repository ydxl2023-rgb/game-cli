# 隔离环境验证摘录

采样来自 Unity Editor 的逻辑帧回调。distance 为村长与当时最近存活敌人的距离，safe 为牧师到同一敌人的距离，ranged 对应法师，healDistance 为牧师到村长的距离。序号是采样顺序，采样间隔受编辑器帧率影响。

## finalplay

无天赋加成的冲锋与切关。正式首关在采样 110 次后才记录 transition，此时正在交战。其余关卡使用快速清怪。

```text
trial=False
gap=3.5 allowed=False
gap=4 allowed=True
gap=17.5 allowed=True
gap=18 allowed=True
gap=18.5 allowed=False
0 distance=8.38152688741684 stun=False alert=0 cast= healer= safe=10.3077640458941 hp=283
23 distance=5.08784421533346 stun=False alert=1 cast=11008 healer=15001 safe=10.3077640458941 hp=283
26 distance=0.442750284215435 stun=True alert=1 cast=11008 healer=15001 safe=9.84885762631893 hp=283
31 distance=0.442750284215435 stun=True alert=1 cast=11008 healer=15001 safe=9.84885762631893 hp=283
transition alert=1 range=12
room=1 guards=8 hud=远征 · 第1关  剩余8
transition alert=0 range=12
room=2 guards=10 hud=第1关 麦田南门 · 已通 远征 · 第2关 晚钟镇  剩余10
transition alert=0 range=14
room=3 guards=10 hud=第2关 晚钟镇 · 已通 远征 · 第3关 老松锯木场  剩余10
transition alert=0 range=12
room=4 guards=10 hud=第3关 老松锯木场 · 已通 远征 · 第4关 鸦栖哨塔  剩余10
transition alert=0 range=14
room=5 guards=13 hud=第4关 鸦栖哨塔 · 已通 远征 · 第5关 灰水桥  剩余13
transition alert=0 range=16
room=6 guards=10 hud=第5关 灰水桥 · 已通 远征 · 第6关 东渡货栈  剩余10
transition alert=0 range=12
room=7 guards=10 hud=第6关 东渡货栈 · 已通 远征 · 第7关 霍恩金矿  剩余10
transition alert=0 range=12
room=8 guards=10 hud=第7关 霍恩金矿 · 已通 远征 · 第8关 赤炉工坊  剩余10
transition alert=0 range=12
room=9 guards=10 hud=第8关 赤炉工坊 · 已通 远征 · 第9关 断旗营地  剩余10
transition alert=0 range=14
room=10 guards=17 hud=第9关 断旗营地 · 已通 远征 · 第10关 黑棘堡  剩余17
complete=10 status=第10关 黑棘堡 · 已通
trial=True
transition alert=0 range=12
room=1 guards=10 hud=试炼 · 第1关  剩余10
transition alert=0 range=12
room=2 guards=10 hud=第1关 麦田南门 · 已通 试炼 · 第2关 晚钟镇  剩余10
transition alert=0 range=14
room=3 guards=10 hud=第2关 晚钟镇 · 已通 试炼 · 第3关 老松锯木场  剩余10
transition alert=0 range=12
room=4 guards=10 hud=第3关 老松锯木场 · 已通 试炼 · 第4关 鸦栖哨塔  剩余10
transition alert=0 range=14
room=5 guards=13 hud=第4关 鸦栖哨塔 · 已通 试炼 · 第5关 灰水桥  剩余13
transition alert=0 range=16
room=6 guards=10 hud=第5关 灰水桥 · 已通 试炼 · 第6关 东渡货栈  剩余10
transition alert=0 range=12
room=7 guards=10 hud=第6关 东渡货栈 · 已通 试炼 · 第7关 霍恩金矿  剩余10
transition alert=0 range=12
room=8 guards=10 hud=第7关 霍恩金矿 · 已通 试炼 · 第8关 赤炉工坊  剩余10
transition alert=0 range=12
room=9 guards=10 hud=第8关 赤炉工坊 · 已通 试炼 · 第9关 断旗营地  剩余10
transition alert=0 range=14
room=10 guards=17 hud=第9关 断旗营地 · 已通 试炼 · 第10关 黑棘堡  剩余17
complete=10 status=第10关 黑棘堡 · 已通
end
```

## rescue

干预仇恨并调用救援评估。

```text
rescue=True skill=11008 cd=10 dist=5.70534593239427
27 distance=0.637458505574614 stun=True alert=1 cast=11008 healer=15001 safe=9.56946033239365 hp=283
28 distance=0.637458505574614 stun=True alert=1 cast=11008 healer=15001 safe=9.56946033239365 hp=283
61 distance=0.637458505574614 stun=False alert=1 cast= healer=15005 safe=6.24206434562802 hp=174
end
```

## caster

隔离库解锁法师后组队。

```text
24 mage=14001 ranged=9.61041122674942 healDistance=6.03712594881654 distance=4.19370651990175 alert=1 cast=11008 healer=15001 safe=10.2156741395593 hp=174
53 mage=14002 ranged=8.24584867805243 healDistance=7.37988031283021 distance=1.83132131304592 alert=1 cast= healer= safe=8.96613449603319 hp=170
92 mage=14003 ranged=8.84918542951345 healDistance=6.88058673217893 distance=2.00140038132668 alert=1 cast= healer= safe=8.76050083339214 hp=219
```

## rear

近身压力测试。人为移动牧师，随后降低战士血量测试治疗。

```text
placed=(18.25, 0, 10.25)
33 mage=14001 ranged=9.2195446267724 healDistance=0.406509799417108 distance=0.442750284215435 alert=1 cast=11008 healer= safe=0.499999998137355 hp=283
45 mage= ranged=7.56191398575902 healDistance=1.83477490115911 distance=0.442750284215435 alert=1 cast= healer= safe=2.0833333414048 hp=266
55 mage=14002 ranged=7.31362373009324 healDistance=3.32025086507201 distance=0.442750284215435 alert=1 cast= healer= safe=3.58333325944841 hp=266
65 mage=14002 ranged=7.36537390574813 healDistance=3.73494400270283 distance=0.499999992083758 alert=1 cast= healer=15001 safe=4.03654828295112 hp=266
86 mage=14003 ranged=9.19621110707521 healDistance=3.73494400270283 distance=2.562295621261 alert=1 cast= healer=15005 safe=5.70087666064501 hp=125
```

## checkmap

章节源文件在 Unity 中构建。

```text
2 PASS 10
3 PASS 10
```
