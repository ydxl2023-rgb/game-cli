# Performance and AI acceptance

See the sample README for reproduction and test methodology. baseline.json and large.json are the actual Unity Editor reports; baseline-initial.json is the diagnostic first run that exposed an unsupported allocation counter returning zero. Final reports correctly mark this measurement unavailable.

AgentTests: five standalone fixed-point movement cases passed (zero delta, multiple segments, arrival, invalid start and same-point route). patrol-results.txt confirms 32 actual Play Mode agents, a completed route and 31 still moving. Code and architecture checks report zero issues for the pathfinder package scope. The original Level0 scene and terrain were not edited. The sample scene was generated using EditorSceneManager.SaveScene, not manual YAML.

PerformanceRunProbe.cs is the exact temporary test automation source, retained outside Assets. Its two modes select 128 or500 grid dimensions before Play; the probe was removed from Assets after validation. preview.png is the actual GameView capture. Final compile completed after cleanup. These results establish a reproducible baseline, not a concurrency capacity guarantee.
