# Direct movement runtime verification

Public entry points: PathfinderService.MoveAgent(id, direction, deltaTime) and StopAgentImmediately(id). Direction uses normalized XZ components and the registered movement speed. Zero direction cancels old navigation without displacement. No destination or A* search is created by direct movement.

Movement sweeps at most one-quarter cell per substep, rejects blocked cell boundaries, corner cutting, out-of-bounds positions and excessive height steps. If the diagonal step is blocked, the larger available axis is tried first, then the other axis; only one component is consumed per substep, so sliding cannot increase the speed budget. Crowd reservations of other actors remain blocking. The grid is a cell-occupancy approximation, not continuous mesh/capsule collision.

Immediate stop preserves the current point and updates its containing cell. Reentering path mode moves to the current cell center at the normal speed before following the route; it never teleports there. Direct XZ speed is independent of sampled terrain Y. Caller serializes service calls and owns the deltaTime budget (do not request several full-budget moves for one actor in the same logical frame).

15 direct-movement assertions passed: diagonal speed, off-center direction change, large-delta wall sweep, wall sliding, bounds, zero-search invariant, immediate stop, both mode transitions, dynamic blocking, other actor reservations, blocked diagonal corners, step limit, and stop during an existing segment. Previous continuous-segment tests and original Crowd/Smoothing tests passed. Three changed production files have zero CodeVerify issues.
