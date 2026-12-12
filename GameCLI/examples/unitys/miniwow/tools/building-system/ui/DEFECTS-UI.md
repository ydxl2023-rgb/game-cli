# UI repair records

| Defect | Developer change | Status and required R retest |
|---|---|---|
| D067-R01: unbuilt forges replaced original operation flow with full shop | Removed unbuilt shop routing; restored four original operation bubbles and original real-navigation/five-coin/.75s pre-commit flow; separate source type-three callable confirmation; no extra nearby entry or duplicate hospital bubble | Offline implementation complete. Native authors/imports/Metadata, actual runtime, source visual equivalence and independent R sign-off remain required. Shared Home and hospital changes belong to root |
| D067-R02: missing definition threw, missing intermediate rows were silent | Consume entity status first; safe title lookup; explicit TEXT_BUILDING_CONFIGURATION_MISSING for missing definition/current/next | Offline implementation complete. Independent R must execute all three missing-row cases and verify unchanged ledger |
| Developer source-study correction | Removed unsupported claim of OnTriggerStay→OpenBuilding. Source TriggerEnter hides entrance while opBubble visible; no natural second unbuilt entrance proved | Shared Enter must remain built-only. Explicit type-three API is retained; task/legacy call sites require root review as product routing |
| Actual framework diagnostic: unsupported CommonText overload and VList LINQ inference | Actual one-argument Get plus string.Format; typed indexer comparison and typed result foreach | Source style passes; parent reruns full source/real-assembly diagnostic, then formal Unity compile |

No independent acceptance signature is provided by the implementing agent. No save, Unity session, source Excel, Git commit, push or publish was performed here.
