# Oathx Maths

Shared pure C# fixed-point maths, extracted from the RPG3X Battle assembly so Battle and Pathfinder use the same types without a dependency cycle.

- Assembly: `oathx.maths`, no UnityEngine reference.
- Existing public namespace: `Oathx.Battle.Maths`, retained for source compatibility.
- Scalars: `f32` (Q16.16), `f64` (Q32.32).
- Vectors: F32Vector2D/3D/4D and F64Vector2D/3D/4D; quaternion: F64Quat.
- Upstream source and MIT license are preserved under Runtime/fp. See Runtime/fp/IMPORT.md and LICENSE.txt.

This extraction changes assembly ownership, not the numeric algorithms. Consumers with asmdefs must reference `oathx.maths` explicitly. Existing namespaces are not evidence that this package depends on the Battle assembly.
