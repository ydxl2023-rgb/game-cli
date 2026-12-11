# Original result and reveal audit

2026-12-04, A self-review, not independent UI acceptance. Original methods UIHeroCallResultView.OnShow and UIHeroCallingView.OnShow/OnHide were read directly.

- HeroId: authoritative pendingCall, no user-chosen hero; NameText/BodyIcon now dynamic for127/139/143 using installed source portraits.
- Profession: corrected fixed139Mage skin through new ResultTradeIcon. Common/HeroTrade itemkzmrbk34jg controller trade page0(default)=CommonIcon itemo6gobk349v/zhiye_01(Tank127), index3 page4=itemo6gobk349y/zhiye_04(Mage139), index4 page5=itemo6gobk349z/zhiye_05(Healer143). Exact commonicon_fui parsed now, not inferred from filename. All are already installed Common/Icons.
- Quality: all supported candidates source HeroQualityEpic=2; existing same skin and quality light2 valid for all three. No new rarity supported.
- Stars: all sourceInitStar1 and star groupCostValue15; no star-up implemented/authorized, so native one-star result and source progress threshold remain valid for all three.
- Fragments: pendingCallFragments is this draw amount; ResultFragmentText becomes +amount only if >0, separate from actual inventory/15; ChipIconPath points to the actual hero item31127/31139/31143. No fragments on new acquisition.
- Reveal: serialized original heroIds143/127/139 already contains all supported outcomes; Play uses Array.IndexOf(actualHeroId), so all targets work without rebuilding cards. Slowdown length follows actual target index; source OnHide/Skip release the existing particle stage. No result transaction in animation.
- Pending/restart: result identity, newHero/fragment amount and random state saved before presentation, close leaves pending, ResultClose acknowledgement only clears pending. Old139pending with absent token defaults to empty token and remains acknowledgeable.
- Main candidates: all three native names/models/professions source-backed, fixed approved pool displayed; no refresh or level progress claimed. 20:20:20 is explicitly approved local rule.
- API correction: target CommonText.Get accepts only int, unlike an assumption in the first patch; fixed fragment format to string.Format(CommonText.Get(id),value). This was a development compile error discovered by M and corrected before R handoff.

M must regenerate Metadata for the appended VM fields and retain existing controls, then compile+Console and R real-pointer/UI review; this audit does not substitute for U1-U6.
