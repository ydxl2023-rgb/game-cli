# Morale input follow-up while final19 is frozen

This is readonly source research outside the frozen candidate. No Unity, configuration, asset or frozen file was changed. Independent acceptance still owns the Editor.

The original purple secondary bar represents Morale, labelled勇气inTbTotalAttribute, rather than a value derived from current health. Actual `zfoocs/BattleCharacterMeta.cs` declares separate `morale` and `maxMorale` integers. `BattleCharacterMetaRegistration.Read` reads both from the response buffer, and `BattleUtility.CharacterMetaToData` copies them into the Morale attribute. The reviewed actual attribute-change converter also copies afterMeta.morale/maxMorale during level-up updates. `UIBattleCharacterAttr` consumes that current/maximum pair and animates changes for0.1UI seconds.

The inspected config inputs do not supply the missing recorded current/maximum pair:

- `tbattribute.json` maps4102toMorale; it identifies the attribute, not a battle's current value.
- `tbglobal.json.AttributeShowList` listsMoraleamong displayed attributes; the inspected entry is a display list, not an initial100%grant.
- Heroes125/129/133`MaxAttribute` entries contain4100/4107/4101, without4102. This observation does not prove every server-side source of maximum morale is absent; it does establish that those inspected hero rows cannot justify substituting health or inventing a max/current value.
- `tbtotalattribute.json` describesMoraleas勇气and provides display metadata. Description/icon/type is not a recorded battle state.
- A bounded decompiled HotUpdate search finds the protocol decoder constructingBattleCharacterMeta; no local first-stage response initializer supplying the missing pair was found in that search. Extracted MonoScript descriptors namedBattleData/GroupBattleResponse are type descriptors, not response packets or method bodies.

Reference imagery can establish visible fill at a specific sampled time. A full purple bar at one frame alone does not recover absolute morale/maxMorale, changes between actions, or a report-wide trajectory. Final19 therefore keeps the original gray background and does not fabricate a purple progression. This remains a concrete battle appearance difference and must not be described as fully restored.

The active objective's pre/post visual checks and full first-stage functional acceptance continue independently. This missing input is neither hidden by successful win/reward tests nor used to stop the source-backed work that remains possible.
