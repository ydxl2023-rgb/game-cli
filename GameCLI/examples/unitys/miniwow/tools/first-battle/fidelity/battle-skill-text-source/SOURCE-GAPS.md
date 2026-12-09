# Original SkillName and BattleText_Buff gaps

Offline source study while acceptance_final4 exclusively operates final13 Unity. No delivery/Assets/config change is made by this study. These are next-delta implementation inputs, not runtime acceptance.

Actual decoded CommonBattle v7 data is in source.json. Original package SHAde96d5cf8f60495de5767e2f79447224108d1c3698ea82cd2755d5ce72dea91c. Both components exist locally. They must not remain a uniform TextMesh rise justified by missing assets.

| Mechanism | Original | Current final13 |
|---|---|---|
| Skill trigger | BattleCharacterEntity.DoAction calls ShowSkillName when attackType==Skill, before constructing the attack sequence | AdvanceAction waits until CastDelay; Toby is0.6seconds late and Garen0.15seconds late relative to action start |
| Skill position | Text.position+(0,.2,0), captured once, no random jitter | Actor origin+1.45world units, universal mount |
| Skill component | SkillName root30x30, original expl_bg_34 background169x32 at(-69,-1); title at(-34,0),98x26,pivot(.5,.5,false) | One TextMesh with no original backing |
| Skill font | HanYiJingKai18,white,black2pixel outline,autoBoth,2pixel gutters each side | Default TextMesh font, one fixed character-size/font-size setup |
| Skill transition | Only title alpha0→1 in.208333,hold.333333,fade.208333; total.75seconds, static position, no scale track | Rise.65world/sec and remove.68seconds, multiplied by battle speed |
| Buff trigger and position | AddBuff obtains real cfg.ShowId_Ref and calls ShowBuffText(hitPoints[1].position,cfg); index1 is actual hit_2, no jitter | Caster==self visual branch, actor+.95world; report has no explicit buff-add metadata |
| Buff component | BattleText_Buff root30x30,title100x34,anchor pivot(.5,.5,true),XY15,15; HanYiJingKai24,black2outline,UBB enabled | Same old TextMesh rise |
| Buff type | Debuff controller0/page1=255,43,43; beneficial controller1/page2=79,236,24 | Color.green without original controller/font/outline |
| Buff transition0 | Total1.25s; alpha fade-in.375/fade-out.875→1.25; scale0→1 viaBackOut26 in.166667,then1→.7 in.166667; Y-1→-50 early,hold,then-50→-88; Xdisabled retains authored15 | Same uniform movement/lifetime as other text |

Source BattleText_Buff also has a second1.458333transition t1; ShowTextComponent explicitly plays transition0, so do not select t1 because it resembles damage animation.

Position/pivot details for implementation:

* SkillName has no XY animation. Native title resize after immediate time0Seek retains its original center; do not subsequently reset logicalXY with dynamicwidth/2 as needed for animated numeric XY. Its background is not a child of the animated title opacity and must remain independent through the component lifetime.
* Buff has XY tracks with xEnabled=false. Preserve authoredX15 rather than applying track.x=0. Root projection uses source hit_2. For Kai the actual recovered root-space hit_2 is(0,.5,0), while Text is(0,1.4,0). Do not inherit skeletal mesh normalization or use the numeric Text+jitter path for these labels.
* Keep the existing page/FIFO/owner mechanisms from final13 and unscaled UI clock. Original SkillName/Buff share ShowComponent/ShowTextComponent guards and completion-pool ownership. They are additional source styles, not a new UI manager.

Configuration evidence:

* Exact original source skills:1250101沉重打击→play2002501;1290101瞬影连击→play2002901;1330101整装速射→play2003301;8000001怒火连斩→play8000001.
* Original129010101buff is beneficial,ShowId1023; display1023is连击率提升,Colorempty/Size0(no override),IconBuffIcon/buff_23. Current local rule records the self-skill outcome but not original buff actions. Presenting its source-style label can be an explicit local-rule display adaptation; do not claim complete original buff lifecycle/stack/expiry mechanics.
* Current CommonText309120/309123/309124 already include angle brackets,309104boss name does not. Original ShowSkillName uniformly wraps the localized raw name with`<...>`. Normalize source Excel/language inputs through the normal export chain before applying one common source format; do not double-wrap hero names or keep the boss omission.
* read_names.py follows actual CfgHeroSkill/CfgBuffShow/CfgLanguage/Trigger/Target constructor order and current minimal LubanReader integer/string contract. It consumes each actual table completely and saves native-names.json with hashes. Windows terminal output without Python-Xutf8 can obscure Chinese; actual historical JSON and byte tables both retain correct text. No false corrupted-resource diagnosis is retained.

Implementation remains pending until explicit Unity handback. Required validation includes original artwork/font/layout/alpha and correct no-rise SkillName; before/afterCastDelay event evidence; Buff BackOut/XY-disabledX/tint/source hit_2; source dynamic-font versus target UGUI metrics/gutters; source component lifetime at1x/2x; ownership/late callback cleanup; unchanged v2 numbers; code/architecture/compile; protected saves; independent scoped review. Overall attack/hit/VFX and movement-sampler limits remain open.
