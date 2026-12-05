# Continuous grid-segment movement acceptance

GridAIAgent now exposes an internal distance-budget advance that returns unused distance. GridCrowd computes speed * deltaTime once per agent/tick, carries the remainder through approved/reserved segments, and spends one shared search budget across initial and mid-tick replanning. This removes separate arrival/start idle ticks without increasing travel speed.

Swept segment bounding boxes remain reserved until the end of the tick. Later agents cannot cross cells traversed earlier in that tick. This is deliberately conservative; it does not provide continuous geometric steering or eliminate congestion. Large deltaTime can increase segment/reservation work; no new large-crowd performance guarantee is claimed.

Run dotnet run --project RuntimeTests.csproj in this directory. Tests cover 100 consecutive ticks across ten cells, large-delta six-cell traversal, mid-edge redirection, stop-after-reserved-edge semantics, opposing agents and shared search budget. Existing CrowdTests and SmoothingTests also passed, including 12-agent 600-tick deterministic separation, diagonal conflicts, dynamic invalidation, narrow corridors and fair search scheduling. CodeVerify reports no issues in the two changed production files.
