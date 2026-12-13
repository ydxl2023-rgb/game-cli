using System;
using System.Collections.Generic;

namespace Oathx.Core
{
    /// <summary>
    /// Invoked when a state enters or leaves the stack.
    /// </summary>
    /// <returns>Whether entry was accepted or exit cleanup completed.</returns>
    public delegate bool ActionStateNormal();

    /// <summary>
    /// State callbacks and their entered lifetime.
    /// </summary>
    public class ActionState
    {
        /// <summary>
        /// Unique enum identity.
        /// </summary>
        public Enum state
        { get; set; }

        /// <summary>
        /// Whether entry completed and this stack entry has not left.
        /// </summary>
        public bool enterFlag
        { get; set; }

        /// <summary>
        /// Optional entry callback.
        /// </summary>
        public ActionStateNormal enter
        { get; set; }

        /// <summary>
        /// Optional update callback for the top entry.
        /// </summary>
        public ActionStateUpdate update
        { get; set; }

        /// <summary>
        /// Optional exit callback.
        /// </summary>
        public ActionStateNormal leave
        { get; set; }
    }

    /// <summary>
    /// Reports the current state after a transition.
    /// </summary>
    /// <param name="state">Current stack entry.</param>
    public delegate void ActionStateChanged(ActionState state);

    /// <summary>
    /// Advances the active state.
    /// </summary>
    /// <param name="deltaTime">Elapsed time supplied by the owner.</param>
    /// <returns>Whether the update was handled.</returns>
    public delegate bool ActionStateUpdate(float deltaTime);

    /// <summary>
    /// Owner-driven state stack with no Unity component dependency.
    /// </summary>
    public class XActionStateMachine
    {
        /// <summary>
        /// Optional current-state notification.
        /// </summary>
        public ActionStateChanged notifyChanged;

        /// <summary>
        /// Entered states, with the current state at the end.
        /// </summary>
        protected List<ActionState> stateList = new List<ActionState>();

        /// <summary>
        /// Registered callbacks indexed by enum value and enum type.
        /// </summary>
        protected Dictionary<Enum, ActionState> stateMap = new Dictionary<Enum, ActionState>();

        /// <summary>
        /// Register a state; repeated registration retains its existing callbacks.
        /// </summary>
        /// <param name="state">Unique enum value.</param>
        /// <param name="onEnter">Optional entry callback.</param>
        /// <param name="onUpdate">Optional update callback.</param>
        /// <param name="onLeave">Optional exit callback.</param>
        public void AddState(Enum state, ActionStateNormal onEnter,
            ActionStateUpdate onUpdate = null, ActionStateNormal onLeave = null)
        {
            if (!stateMap.ContainsKey(state))
                stateMap.Add(state, new ActionState
                {
                    state = state,
                    enter = onEnter,
                    update = onUpdate,
                    leave = onLeave
                });
        }

        /// <summary>
        /// Check registration.
        /// </summary>
        /// <param name="state">Enum value.</param>
        /// <returns>Whether callbacks are registered.</returns>
        public bool IsExist(Enum state)
        {
            return stateMap.ContainsKey(state);
        }

        /// <summary>
        /// Compare the current state by enum value, including its enum type.
        /// </summary>
        /// <param name="state">Candidate enum value.</param>
        /// <returns>Whether the candidate is current.</returns>
        public bool IsCurrent(Enum state)
        {
            var current = GetCurrentState();

            return current != null && Equals(current.state, state);
        }

        /// <summary>
        /// Push an unstacked registered state and complete its entry callback.
        /// </summary>
        /// <param name="state">State to enter.</param>
        /// <returns>Whether the state was pushed.</returns>
        public bool PushState(Enum state)
        {
            if (!stateMap.TryGetValue(state, out var next) || stateList.Contains(next))
                return false;
            stateList.Add(next);
            next.enterFlag = false;
            try
            {
                if (next.enter != null && !next.enter())
                {
                    stateList.Remove(next);
                    next.enterFlag = false;

                    return false;
                }
            }
            catch
            {
                stateList.Remove(next);
                next.enterFlag = false;
                throw;
            }
            // Entry may synchronously replace or remove itself.
            if (stateList.Contains(next))
                next.enterFlag = true;
            if (ReferenceEquals(GetCurrentState(), next))
                notifyChanged?.Invoke(next);

            return true;
        }

        /// <summary>
        /// Replace the state change observer.
        /// </summary>
        /// <param name="changed">Optional observer.</param>
        public void SetStateChanged(ActionStateChanged changed)
        {
            notifyChanged = changed;
        }

        /// <summary>
        /// Remove the top entry before invoking its exit callback.
        /// </summary>
        /// <returns>Whether a state was removed and its exit completed.</returns>
        public bool PopState()
        {
            var current = GetCurrentState();
            if (current == null)
                return false;
            stateList.RemoveAt(stateList.Count - 1);
            current.enterFlag = false;
            bool completed = current.leave == null || current.leave();
            var resumed = GetCurrentState();
            if (resumed != null)
                notifyChanged?.Invoke(resumed);

            return completed;
        }

        /// <summary>
        /// Read the current stack entry.
        /// </summary>
        /// <returns>Current state, or null for an empty stack.</returns>
        public ActionState GetCurrentState()
        {
            if (stateList.Count == 0)
                return null;

            return stateList[stateList.Count - 1];
        }

        /// <summary>
        /// Replace the stack unless the requested state is already current.
        /// </summary>
        /// <param name="state">Registered target state.</param>
        /// <returns>Whether a transition was requested.</returns>
        public bool SetState(Enum state)
        {
            if (!stateMap.ContainsKey(state) || IsCurrent(state))
                return false;
            if (!ClearOrBlockState(null))
                return false;

            return PushState(state);
        }

        /// <summary>
        /// Remove all existing entries except the selected state, if any.
        /// </summary>
        /// <param name="state">State to retain, or null to clear all entries.</param>
        /// <returns>Whether all exit callbacks completed, including an empty stack.</returns>
        public bool ClearOrBlockState(Enum state)
        {
            bool completed = true;
            var snapshot = stateList.ToArray();
            for (int index = snapshot.Length - 1; index >= 0; index--)
            {
                var current = snapshot[index];
                if (Equals(current.state, state) || !stateList.Remove(current))
                    continue;
                current.enterFlag = false;
                if (current.leave != null && !current.leave())
                    completed = false;
            }

            return completed;
        }

        /// <summary>
        /// Advance only a current state whose entry callback completed.
        /// </summary>
        /// <param name="deltaTime">Elapsed duration supplied by the owner.</param>
        /// <returns>The update result, or false when there is no entered state.</returns>
        public bool UpdateMachine(float deltaTime)
        {
            var current = GetCurrentState();
            if (current == null || !current.enterFlag)
                return false;

            return current.update == null || current.update(deltaTime);
        }

        /// <summary>
        /// Resolve a registered state.
        /// </summary>
        /// <param name="state">Registered enum value.</param>
        /// <returns>Registered callbacks.</returns>
        protected ActionState GetState(Enum state)
        {
            if (!stateMap.TryGetValue(state, out var result))
                throw new NullReferenceException(state.ToString());

            return result;
        }

    }
}
