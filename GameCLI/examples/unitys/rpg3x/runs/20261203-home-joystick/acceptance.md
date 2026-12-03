# Home joystick independent review

Result: accepted within the tested Unity Editor scope.

Read-only review covered HomeJoystick, HomeWorld and HomeCamera. The reviewer did not modify production code or operate Unity. Runtime evidence supplied by the implementation owner was checked in unity-result.txt, whose final result is PASS ALL.

Verified mechanisms:
- Single-pointer ownership persists outside the pad; unrelated pointer releases do not cancel the owner.
- Dead-zone and release reset directional state; pressedChanged submits stop on both capture and release, including gestures shorter than one simulation tick.
- Input replacement clears held joystick and stale world-pointer state, and stops old navigation.
- Camera region guards prevent joystick presses from becoming camera gestures before EventSystem updates.
- Destination-cell deduplication prevents repeated directional requests from resetting crowd planning every tick.
- Home-only smoothPaths=false bounds stop-after-segment behavior to adjacent grid segments; shared pathfinder defaults remain unchanged.
- Unsubscribe precedes Cancel during teardown; scene cleanup and reentry avoid duplicate joystick instances.

Evidence includes movement, camera isolation, outside release, safe stop, input replacement, disable/focus cancellation, sub-tick cancellation, exit and reentry. Real OS pointer click hit-testing was observed by the implementation owner; continuous real OS drag was not established because automation sampled only endpoint down/up. Programmatic pointer-event/runtime tests are not presented as physical-device drag validation. Player builds and mobile hardware are outside this acceptance.
