# Oathx Expression — rpg3x fixed-point snapshot

Copied from miniwow com.oathx.expression 0.1.0 without modifying the source project. This independent rpg3x snapshot uses Oathx.Battle.Maths.f64 for every Number, numeric literal and operation. Its engine, bytecode cache, explicit Query/Command registry, command tuples, and short-circuit execution are retained.

Construct numeric values with `new ExpressionValue(f64Value)`; `AsNumber()` returns f64. Use `ExpressionFixed.Parse` and `Format` for exact decimal interchange. Numeric literal exponents are bounded to -64..64. Decimal literals truncate toward zero. Addition, subtraction and negation reject raw overflow; multiplication uses arithmetic-shift rounding and division truncates toward zero; both reject result overflow via checked integer arithmetic. Division/modulo by zero fail. No float/double conversion is performed.

Runtime depends only on com.oathx.maths and has no UnityEngine dependency. Package version is 0.2.0; do not overwrite miniwow's double-based callers with this API without migrating them.


Public entry: IExpressionEngine / ExpressionEngine. Compile(source, mode) returns a cached handle; Run(handle, context) executes it. Evaluate permits Query only; Execute and Invoke permit registered Command calls. Contexts belong to their engine and hold instance-local variable values. Existing exact-source/mode cache and unregister/re-register semantics are retained.

GetFunctions() returns detached immutable signatures (name, permission, result and ordered parameter types). Inspect(program, declaredVariableTypes) checks required variables, argument types, operators and result type without executing callbacks. Even branches that may short-circuit at runtime are inspected. This supports AI configuration validation and editor catalogs without running gameplay.

The behavior package supplies expression nodes and blackboard conversion; Battle supplies ActorExpressionBinding. The expression package itself does not depend on either package. Checked multiplication/division currently use BigInteger and can allocate; no zero-allocation arithmetic guarantee is made. Methods with side effects are not transactional; earlier effects are not rolled back if later evaluation fails.
