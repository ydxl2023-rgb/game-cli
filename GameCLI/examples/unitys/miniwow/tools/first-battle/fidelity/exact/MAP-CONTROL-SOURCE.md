# Original map footer control correction

The final3 independent review confirmed an oversized/low return arrow and a smaller/differently styled region-switch button. The previous entrance authoring divided every scale curve by its final value. That erased the map-specific0.7/0.85 scales while the two controls had inconsistent hand-authored sizes. This was an implementation error, not a missing-resource limitation.

Read actual ExploreMapPage children and animation tracks, GComponent.ConstructFromResource/Setup_AfterAdd, BackButton/CommonButtonBig root blocks and the CommonButtonBig title font/color gears. Source image and controller records remain under exact/map-controls-instance-source.json, map-switch-font-gear.json, map-switch-controller-source.json and map-switch-color-gear.json. These records read original package bytes without changing the product account.

- BackButton root116×96, pivot(.5,.5,false). Map instance xy(2,1441), scale0.7; parent design1560high and Bottom_Bottom relation. Native bottom anchor preserves71source pixels from the unscaled center to the bottom. At720×1600 its center is(60,1529), rendered size81.2×67.2.
- CommonButtonBig root280×111, pivot(.5,.5,false). Map instance xy(220,1425), scale0.85; horizontal center and bottom relations. Bottom distance79.5, center(360,1520.5), rendered size238×94.35.
- CommonButtonBig.line has homePageType0, so the first page0 is selected. The map instance overrides color only (page2), not line. The font gear selects46 for line0 and36 for line1. The title at pivot-anchor(139,50), size210×62 uses HanYiJingKai. After parent0.85 scale,46 becomes39.1source pixels. Color gear page2 selects white and outline(125,18,18), thickness2 before parent scaling.
- The red background loader page2 resolves ui://g1d8o2bxq2mybk3408, the existing common_button_4.png. Its exact280×111sprite has no trimming. No replacement art or tint was introduced.

MiniwowBattleMapSetup now restores these original unscaled rectangles, bottom/center anchors and source text gear values. Native clips consume actual source scale values directly. This preserves the original pivot behavior during BackOut entry and the original final scale. GatherHeroPage.btnBack has no0.7instance scale and was not changed.

Compilation and authored prefab inspection remain distinct from runtime visual acceptance. Development map-controls-record.py exercises two actual map open/close cycles with original frames/timestamps and hardened finally Restore. Independent follow-up must measure the live controls and inspect their entrance, not infer visible success from this source record.
