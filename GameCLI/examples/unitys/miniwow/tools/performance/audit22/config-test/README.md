# 配置二进制化专项对照

2026-12-22 用户确认作为 Oathx 框架级评估方向。此次只运行离线原型，正式改造待决定。项目配置与导表工具均未修改。

| 指标 | JSON | 按字段顺序编码的二进制 | 降幅 |
|---|---:|---:|---:|
| 未压缩文件总量 | 54.74 MiB | 11.95 MiB | 78.2% |
| 加载中位数 | 1061.38 ms | 175.87 ms | 83.4% |
| 当前线程累计分配中位数 | 310.80 MiB | 46.88 MiB | 84.9% |

[12 次原始测量](samples.csv)。Unity 2022.3.61f1 随附的 Windows x64 Mono，每次独立进程，JSON、二进制、二进制、JSON 顺序重复三组。两组各 6 次。输入为 Assets/Data/Jsons/Excels 的 143 张表共 102291 行。首次独立校验从项目 JSON 解析的对象生成二进制，逐表读回，两边使用相同 Newtonsoft.Json 再序列化的内容完全相等。每次校验字段类型、唯一性、完整覆盖及行数统计。

沿用 GamePlugin.ReadConfigFiles 的 UTF-8 解码、JsonConvert、Config.IConfigData、GetName、GetData 和 Config.Excel 字段赋值。仅在临时副本把私有 setter 放宽为程序集内可写，供生成的强类型读取器使用。按相同顺序预读文件，计时从字段发现开始，含一次字节复制模拟 TextAsset.bytes、解析、建表和赋值，不含导出、读盘、进程启动和 Unity 资源加载。二进制路径预设字典容量。结果代表整条读取路径差异，不能直接换算为游戏启动收益、常驻内存或压缩包大小。

从 Miniwow 根目录执行 python -B tools/performance/audit22/config-test/run.py D:/mwperf22。脚本会新建隔离目录。正式方案仍需验证版本与字段顺序变化、坏数据拒绝、导表一致性及独立 Player 的冷启动和峰值内存。原型按当前生成代码结构提取字段，不是通用导出器。
