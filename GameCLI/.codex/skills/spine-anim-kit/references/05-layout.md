# 05 排版与生成拆件

使用已验收的原画和同版设计。Agent 看图逐件扩写，工具合成整版请求，Agent 用 ImageGen 生成，叠图复核后择优归档。仅有排版草图时禁止生图。无须用户填写零件说明。

## 一次准备完整请求

对照原画、设计图和 design.json，为每个常态和替换件的 id 分别填写 brief.parts。先描述可见证据，再根据视觉骨段、遮挡及动作推断隐藏面。不要用零件名或通用风格句重复填充。style 写本角色配色、线宽、明暗和透视。details 按原图像素给出需要放大核对的局部 [左,上,宽,高]，优先握持、五官和复杂接口。局部拼图来自同张原画，不增加源分辨率。

复杂件按自身结构写清数量、根部连接、弯曲方向、近远顺序和隐藏面。左右手分别描述手背或掌心朝向、拇指根部和扣指侧、四指自掌骨卷曲的方向、腕口和握柄空间，手套与甲片也要交代指节。按透视写明哪些指端不可见，避免多指、错侧、粘连、悬空或为凑数量增画凸块。拆出武器时保留手部握持形状。

以下展示一个条目。实际传入全表，可同时传 guides 与 designSHA256。从项目根目录运行。

```powershell
$cli = '.codex/skills/spine-anim-kit/scripts/cli.cjs'
$id = 'astral-mage'
$brief = @{
  style = '赤茶发、橄榄绿金边法袍，深棕粗轮廓，硬边色块，画左近侧略宽'
  details = @(@{name='握杖接触'; box=@(500,420,130,120)})
  parts = @{
    palm = @{
      shape = '腕从左伸入，向右展开为无指掌垫'
      look = '暖杏肤色，掌下浅桃阴影'
      keep = '腕宽与斜握方向'
      complete = '腕根延入袖内，补齐杖后被遮住的掌肉'
      exclude = '指缝、前指、杖杆和袖口'
    }
  }
}
@{brief=$brief} | ConvertTo-Json -Depth 16 | node $cli layout prepare --project $id --input -
```

工具检查五项说明是否齐全，按实际排版写入框号、目标范围、归属、补绘、骨段方向与运动要求。内容准确性由 Agent 看图核实。可选的 `layout build` 仅供试排，无需先跑。

## 生成与交付

```powershell
$layout = Get-Content "output/spine-anim-kit/$id/layout/layout.json" -Raw | ConvertFrom-Json
$request = $layout.requests[0]
$request.images.file
$request.prompt
```

逐页查看 requests 中的全部参考图和整段提示词。下文所列问题须在调用前修正。用 ImageGen 将 prompt 原样提交，referenced_image_paths 依次传 images.file 中的编号底稿、原画、局部拼图（如有），transparent_background 设为 true。每页一次，不得删减逐件说明。若修改要求，先更新 brief 并重新 prepare。

将 $pngPath 设为候选图路径。先对照，最后登记。双版都对照完成后再登记任一页。

```powershell
node $cli compare 05 --project $id --request $request.key --result $pngPath
```

打开返回的 path 和候选原图。沿用第 03 步的半透明叠图，整张画布对齐，保留每件偏移。aspectChange 非零时注意宽高比变化。青色仅底稿，红色仅生成。先查 empty 和低 IoU 框，沿相反两侧的青红边核查位移，再看接口和轮廓。IoU 统计目标框向外扩半个间距内，设计轮廓与生成图实色区（Alpha ≥ 128）的交集面积占并集的比例。邻件跨框可能干扰统计，细眉轻移和补绘袖口也会降低分数，不设通过线。

回看原图核对漏件、粘连、串色、搭接、分指、眼眉、纹样、辅助线残留和透明背景。失败时保留依据，修正输入并重新 prepare、生成、对照。相同请求可直接换候选图复查，不改归档。将具体观察记入 $review，仅登记选定的图。归档后省略 --result 可复查，单版还可省略 --request。

```powershell
node $cli layout prepare --project $id --request $request.key --result $pngPath --notes $review
```

交付 layout/generated.png（双版按页编号）和 layout/layout.json。保留请求引用的原画、引导图及局部缓存。登记检查请求和参考图哈希、PNG 透明像素及非空内容，已有交付不覆盖。框数符合不能证明可回装，第 06 步起再切割和拼装验证。

## 归档后返修

只有已登记结果需要重做时才加 `--revise`。同版默认复用轮廓和逐件扩写，也可用 `--input` 调整要求。未登记的候选直接重新生成或 prepare。

```powershell
node $cli layout prepare --project $id --revise
```

第 04 步有变化时，命令会返回当前设计摘要并暂停。对照设计复核受影响的轮廓、搭接和逐件说明，提交完整的 `{designSHA256, guides, brief}`，沿用下文的管道写法并加 `--revise`。无自定义轮廓时 guides 传空对象。不要只替换摘要。

返修前检查旧文件和新请求。成功后 history 指向 `layout/history/001/` 等编号目录，保存原始 layout.json、该版引导图和已登记的生成图。查旧图按该目录内的文件名读取，JSON 中的绝对路径保留当时的提交记录。重新读取当前 layout.json 的 requests，按正常流程生图、对照、登记。返修本身不调用生图。

## 排版依据

- 常态件与替换件各占一格。程序按原画像素范围和相关骨段端点估算完整尺寸。对落在区域内的推断关节，初稿用区域短边的 16% 作圆形搭接半径。持物件沿用杆形，避免握点凸起。不能由可见区域推断的部分由 Agent 补轮廓。
- 在方、横、竖画布上按面积、高度和宽度排序试排，用二分查找统一倍率，不旋转或镜像。比较单版与按面积平衡、最大件单列的双版方案。达到目标时优先单版，页数相同优先最低倍率较高的方案。属于启发式选择。
- 默认格间距 24 px，四边至少留一半间距。细节指标取目标框面积平方根和短边三倍的较小值，目标 96 px。小件最多额外等比放大三倍。整版基础倍率目标为 900 除以原画高度，上限 1。指标仅用于排版，不能保证生成清晰度。若 meetsTarget 为 false，查看最小件和限制画布的长件，调整后重排。
- 可加 `--canvas 1536x1536`、`--gap 32`、`--min-detail 112`。未指定时沿用上次设置，`--canvas auto` 恢复候选画布。画布是参考图像素尺寸，不能推断生成工具一定输出相同尺寸。

## 参考图核对

打开项目下 layout/guide.png，双版时看 guide-1.png 和 guide-2.png。对照原画与设计图，逐件核对方向、尺寸、左右透视、轮廓、搭接、装饰连续性和有无邻件污染。蓝框和编号与该页提示词逐条对应，只用于引导。

初稿以 region 为底，遮去前方已知区域，取剩余可见部分的主要颜色提示补绘。原画局部仅作外观依据，不能直接交付。无可见信息和未指定的替换件可能显示为灰色占位。命令返回的 review 列出尚未指定完整轮廓的编号。即使为空也必须看图。

按需在 guides 中按零件或替换件编号修正。坐标始终是原画像素，路径为闭合 SVG 路径，可含多个子路径。整件轮廓包含隐藏面。按可见边缘、相邻关节和参考动作估计缺失体积，不以简单放大代替补全。

| 字段 | 用法 |
|---|---|
| outline | 完整轮廓，决定尺寸与方向。仅在区域无法准确表达轮廓时补写。 |
| visible | 省略时排除前方零件。路径表示只在该范围内引用原画。true 使用轮廓内整块原画，须确认无污染。false 只放底色轮廓，适合全遮挡件或未出现的表情。 |
| fill | 用 #RRGGBB 指定缺失区域的引导底色。 |
| reason | 可选，记录特殊估算依据。 |

以下仅演示输入格式，不能照抄位置。传回完整 guides 表，避免遗失同版其他修订。设计版本改变后先复核，再以新 designSHA256 提交。不要直接把新版本号贴到未复核的旧轮廓上。

```powershell
$layout = Get-Content "output/spine-anim-kit/$id/layout/layout.json" -Raw | ConvertFrom-Json -AsHashtable
$layout.guides['neck'] = @{
  outline = 'M100 140 Q120 120 140 140 L140 190 L100 190 Z'
  visible = $false
  fill = '#efae91'
  reason = '领口遮挡，补到下颏内侧'
}
@{ designSHA256=$layout.designSHA256; guides=$layout.guides; brief=$layout.brief } |
  ConvertTo-Json -Depth 16 | node $cli layout prepare --project $id --input -
```

也可用 `--input 文件路径`。省略输入时读取现有记录重建。替换件默认不套用常态纹理。握持处分别核对掌底、前指和连续杖杆。确认眼睛与闭眼分开，脸和后发排除独立五官，袖根与腕口不会带入相邻手指。结构归属错误回第 04 步。

## 数据交接

items 的 box 为完整件在原图坐标中的左上角和宽高，ports 保留有关关节。sheets 的 placements 记录目标框 target、原图到画布的倍率 scale 和逆倍率 restore。局部点映射为 target 左上角加上相对 box 左上角的偏移乘 scale。利用率按目标矩形面积计算。图中平色和局部照片只描述待绘区域，实际切件及回装必须使用后续生成并筛选的素材。
