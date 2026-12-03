using System;
using Oathx.Expression;
using System.Collections.Generic;
using System.Runtime.Serialization;
using Oathx.Battle.Maths;

namespace Oathx.Behavior
{
    /// <summary>Defines BehaviorStatus values.</summary>
    public enum BehaviorStatus
    {
        /// <summary>Idle state.</summary>
        Idle,

        /// <summary>Running state.</summary>
        Running,

        /// <summary>Success state.</summary>
        Success,

        /// <summary>Failure state.</summary>
        Failure,

        /// <summary>Aborted state.</summary>
        Aborted,

        /// <summary>Error state.</summary>
        Error,
    }

    /// <summary>Defines BehaviorDomain values.</summary>
    public enum BehaviorDomain
    {
        /// <summary>Actor state.</summary>
        Actor,

        /// <summary>Group state.</summary>
        Group,
    }

    /// <summary>Defines BehaviorNodeKind values.</summary>
    public enum BehaviorNodeKind
    {
        /// <summary>Sequence state.</summary>
        Sequence,

        /// <summary>Selector state.</summary>
        Selector,

        /// <summary>ReactiveSelector state.</summary>
        ReactiveSelector,

        /// <summary>Condition state.</summary>
        Condition,

        /// <summary>Action state.</summary>
        Action,

        /// <summary>Wait state.</summary>
        Wait,

        /// <summary>Inverter state.</summary>
        Inverter,

        /// <summary>Evaluate a pure boolean expression.</summary>
        ExpressionCondition,

        /// <summary>Execute registered methods or calculate a blackboard value.</summary>
        ExpressionAction,
    }

    /// <summary>Defines BehaviorExitReason values.</summary>
    public enum BehaviorExitReason
    {
        /// <summary>Success state.</summary>
        Success,

        /// <summary>Failure state.</summary>
        Failure,

        /// <summary>Aborted state.</summary>
        Aborted,

        /// <summary>Error state.</summary>
        Error,
    }

    /// <summary>Defines BehaviorValueKind values.</summary>
    public enum BehaviorValueKind
    {
        /// <summary>Boolean state.</summary>
        Boolean,

        /// <summary>Integer state.</summary>
        Integer,

        /// <summary>Fixed state.</summary>
        Fixed,

        /// <summary>Vector state.</summary>
        Vector,
    }

    /// <summary>Serializable BehaviorValue data; runtime instances copy supplied data.</summary>
    [DataContract]
    public sealed class BehaviorValue
    {
        /// <summary>Stores kind in this data record.</summary>
        [DataMember(IsRequired = true)]
        public BehaviorValueKind kind
        { get; set; }

        /// <summary>Stores value in this data record.</summary>
        [DataMember(IsRequired = true)]
        public string value
        { get; set; } = "0";

        /// <summary>Stores y in this data record.</summary>
        [DataMember]
        public string y
        { get; set; } = "0";

        /// <summary>Stores z in this data record.</summary>
        [DataMember]
        public string z
        { get; set; } = "0";

    }
    /// <summary>Serializable BehaviorParameter data; runtime instances copy supplied data.</summary>
    [DataContract]
    public sealed class BehaviorParameter
    {
        /// <summary>Stores name in this data record.</summary>
        [DataMember(IsRequired = true)]
        public string name
        { get; set; }

        /// <summary>Stores key in this data record.</summary>
        [DataMember]
        public string key
        { get; set; }

        /// <summary>Stores literal in this data record.</summary>
        [DataMember]
        public BehaviorValue literal
        { get; set; }

    }
    /// <summary>Serializable BehaviorVariable data; runtime instances copy supplied data.</summary>
    [DataContract]
    public sealed class BehaviorVariable
    {
        /// <summary>Stores key in this data record.</summary>
        [DataMember(IsRequired = true)]
        public string key
        { get; set; }

        /// <summary>Stores initial in this data record.</summary>
        [DataMember(IsRequired = true)]
        public BehaviorValue initial
        { get; set; }

    }
    /// <summary>Serializable BehaviorNodeDefinition data; runtime instances copy supplied data.</summary>
    [DataContract]
    public sealed class BehaviorNodeDefinition
    {
        /// <summary>Expression source for expression nodes.</summary>
        [DataMember]
        public string expression
        { get; set; }

        /// <summary>Optional declared blackboard destination for an expression action.</summary>
        [DataMember]
        public string resultKey
        { get; set; }

        /// <summary>Stores id in this data record.</summary>
        [DataMember(IsRequired = true)]
        public string id
        { get; set; }

        /// <summary>Stores kind in this data record.</summary>
        [DataMember(IsRequired = true)]
        public BehaviorNodeKind kind
        { get; set; }

        /// <summary>Stores type in this data record.</summary>
        [DataMember]
        public string type
        { get; set; }

        /// <summary>Stores children in this data record.</summary>
        [DataMember(IsRequired = true)]
        public List<string> children
        { get; set; } = new List<string>();

        /// <summary>Stores parameters in this data record.</summary>
        [DataMember(IsRequired = true)]
        public List<BehaviorParameter> parameters
        { get; set; } = new List<BehaviorParameter>();

        /// <summary>Stores x in this data record.</summary>
        [DataMember]
        public float x
        { get; set; }

        /// <summary>Stores y in this data record.</summary>
        [DataMember]
        public float y
        { get; set; }

    }
    /// <summary>Serializable BehaviorDefinition data; runtime instances copy supplied data.</summary>
    [DataContract]
    public sealed class BehaviorDefinition
    {
        /// <summary>Stores schemaVersion in this data record.</summary>
        [DataMember(IsRequired = true)]
        public int schemaVersion
        { get; set; } = 1;

        /// <summary>Stores treeId in this data record.</summary>
        [DataMember(IsRequired = true)]
        public string treeId
        { get; set; }

        /// <summary>Stores domain in this data record.</summary>
        [DataMember(IsRequired = true)]
        public BehaviorDomain domain
        { get; set; }

        /// <summary>Stores rootId in this data record.</summary>
        [DataMember(IsRequired = true)]
        public string rootId
        { get; set; }

        /// <summary>Stores nodes in this data record.</summary>
        [DataMember(IsRequired = true)]
        public List<BehaviorNodeDefinition> nodes
        { get; set; } = new List<BehaviorNodeDefinition>();

        /// <summary>Stores blackboard in this data record.</summary>
        [DataMember(IsRequired = true)]
        public List<BehaviorVariable> blackboard
        { get; set; } = new List<BehaviorVariable>();

    }
    /// <summary>Detached BehaviorDiagnostic data.</summary>
    public sealed class BehaviorDiagnostic
    {
        /// <summary>Stores code in this data record.</summary>
        public string code
        { get; set; }

        /// <summary>Stores nodeId in this data record.</summary>
        public string nodeId
        { get; set; }

        /// <summary>Stores parameterPath in this data record.</summary>
        public string parameterPath
        { get; set; }

        /// <summary>Stores message in this data record.</summary>
        public string message
        { get; set; }

    }
    /// <summary>Detached BehaviorNodeSnapshot data.</summary>
    public sealed class BehaviorNodeSnapshot
    {
        /// <summary>Stores nodeId in this data record.</summary>
        public string nodeId
        { get; set; }

        /// <summary>Stores status in this data record.</summary>
        public BehaviorStatus status
        { get; set; }

    }
    /// <summary>Detached BehaviorSnapshot data.</summary>
    public sealed class BehaviorSnapshot
    {
        /// <summary>Stable identity of the executed definition.</summary>
        public string treeId
        { get; set; }

        /// <summary>Execution domain of the definition.</summary>
        public BehaviorDomain domain
        { get; set; }

        /// <summary>Stores status in this data record.</summary>
        public BehaviorStatus status
        { get; set; }

        /// <summary>Stores error in this data record.</summary>
        public string error
        { get; set; }

        /// <summary>Stores nodes in this data record.</summary>
        public List<BehaviorNodeSnapshot> nodes
        { get; set; }

        /// <summary>Stores blackboard in this data record.</summary>
        public List<BehaviorVariable> blackboard
        { get; set; }

    }
    /// <summary>Typed instance-local values accessed through detached copies.</summary>
    public interface IBehaviorBlackboard
    {
        /// <summary>Read a detached declared value.</summary>
        /// <param name="key">Declared key.</param>
        /// <param name="value">Copied value when present.</param>
        /// <returns>Whether the key exists.</returns>
        bool TryGetValue(string key, out BehaviorValue value);

        /// <summary>Write a validated value of the declared type.</summary>
        /// <param name="key">Declared key.</param>
        /// <param name="value">New value copied on success.</param>
        /// <returns>Whether the key and value are valid.</returns>
        bool TrySetValue(string key, BehaviorValue value);
    }

    /// <summary>Independent deterministic execution and blackboard handle.</summary>
    public interface IBehaviorTree : IBehaviorBlackboard
    {
        /// <summary>Current root state, retained until reset.</summary>
        BehaviorStatus status
        { get; }

        /// <summary>Advance once with nonnegative simulation time.</summary>
        /// <param name="deltaTime">Fixed simulation seconds.</param>
        /// <returns>Current root state.</returns>
        BehaviorStatus Update(f64 deltaTime);

        /// <summary>Abort active work once and retain the stopped state.</summary>
        void Stop();

        /// <summary>Abort active work and reset execution while preserving blackboard values.</summary>
        void Reset();

        /// <summary>Capture detached observation data on demand.</summary>
        /// <returns>Node states and copied blackboard values.</returns>
        BehaviorSnapshot GetSnapshot();
    }

    /// <summary>One per-instance leaf action with explicit cleanup.</summary>
    public interface IBehaviorAction
    {
        /// <summary>Begin an activation.</summary>
        void Enter();

        /// <summary>Advance the active action.</summary>
        /// <param name="deltaTime">Fixed simulation seconds.</param>
        /// <returns>Running, Success or Failure.</returns>
        BehaviorStatus Update(f64 deltaTime);

        /// <summary>Release this activation exactly once.</summary>
        /// <param name="reason">Completion or cancellation reason.</param>
        void Exit(BehaviorExitReason reason);
    }

    /// <summary>Read-only predicate without gameplay side effects.</summary>
    public interface IBehaviorCondition
    {
        /// <summary>Test current bound state.</summary>
        /// <returns>Whether the condition is satisfied.</returns>
        bool Evaluate();
    }

    /// <summary>Creates an engine whose registered methods target this instance's subject.</summary>
    public interface IBehaviorExpressionBinding : IBehaviorBinding
    {
        /// <summary>Create a new engine; never share mutable contexts between tree instances.</summary>
        /// <returns>Subject-bound expression engine.</returns>
        IExpressionEngine CreateExpressionEngine();
    }

    /// <summary>Creates unique handlers bound to one actor or group.</summary>
    public interface IBehaviorBinding
    {
        /// <summary>Create a new handler; do not reuse it across nodes or trees.</summary>
        /// <param name="node">Detached action definition.</param>
        /// <param name="blackboard">Instance-local values.</param>
        /// <returns>New action handler.</returns>
        IBehaviorAction CreateAction(BehaviorNodeDefinition node, IBehaviorBlackboard blackboard);

        /// <summary>Create a new condition bound to this instance.</summary>
        /// <param name="node">Detached condition definition.</param>
        /// <param name="blackboard">Instance-local values.</param>
        /// <returns>New condition handler.</returns>
        IBehaviorCondition CreateCondition(BehaviorNodeDefinition node, IBehaviorBlackboard blackboard);
    }

    /// <summary>Declares one parameter accepted by a registered business leaf.</summary>
    public sealed class BehaviorParameterDescriptor
    {
        /// <summary>Stable parameter name.</summary>
        public string name
        { get; set; }

        /// <summary>Required value type.</summary>
        public BehaviorValueKind kind
        { get; set; }

        /// <summary>Whether omission is invalid.</summary>
        public bool required
        { get; set; } = true;
    }

    /// <summary>Machine-readable capability contract for an explicitly registered leaf.</summary>
    public sealed class BehaviorLeafDescriptor
    {
        /// <summary>Stable business type identifier.</summary>
        public string type
        { get; set; }

        /// <summary>Action or Condition.</summary>
        public BehaviorNodeKind kind
        { get; set; }

        /// <summary>Allowed domain; null allows both domains.</summary>
        public BehaviorDomain? domain
        { get; set; }

        /// <summary>Human and AI readable responsibility.</summary>
        public string description
        { get; set; }

        /// <summary>Declared parameters; undeclared parameters are rejected.</summary>
        public List<BehaviorParameterDescriptor> parameters
        { get; set; } = new List<BehaviorParameterDescriptor>();
    }
}
