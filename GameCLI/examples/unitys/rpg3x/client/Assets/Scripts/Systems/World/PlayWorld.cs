using System;
using Oathx.Battle;
using Oathx.Battle.Render;
using Oathx.Core;

/// <summary>
/// Gameplay states registered by the legacy XFightLogic state machine.
/// </summary>
public enum PlayWorldState
{
    /// <summary>
    /// No active gameplay state.
    /// </summary>
    None = 0,

    /// <summary>
    /// Load scene, interface, heroes and presentation dependencies.
    /// </summary>
    Load = 1,

    /// <summary>
    /// All loading gates completed; prepare to enter play.
    /// </summary>
    Ready = 2,

    /// <summary>
    /// Advance active gameplay.
    /// </summary>
    Fight = 3,

    /// <summary>
    /// Gameplay-specific death handling.
    /// </summary>
    Dead = 4,

    /// <summary>
    /// Gameplay-specific completion handling, distinct from disposal.
    /// </summary>
    Over = 6,

    /// <summary>
    /// Gameplay-specific reset handling.
    /// </summary>
    Reset = 8
}

/// <summary>
/// Legacy gameplay state flow with asynchronous disposal kept outside gameplay states.
/// </summary>
public abstract class PlayWorld : XActionStateMachine
{
    /// <summary>
    /// Configuration supplied by the world owner.
    /// </summary>
    protected WorldConfigure configure
    { get; private set; }

    /// <summary>
    /// Active gameplay state, or None before startup and during disposal.
    /// </summary>
    public PlayWorldState state
    {
        get
        {
            var current = GetCurrentState();

            return current == null ? PlayWorldState.None : (PlayWorldState)current.state;
        }
    }

    /// <summary>
    /// Whether cleanup has started but not finished.
    /// </summary>
    public bool isClosing
    { get; private set; }

    /// <summary>
    /// Whether cleanup completed.
    /// </summary>
    public bool isClosed
    { get; private set; }

    /// <summary>Fixed-step scheduler owned by this play session.</summary>
    protected BattleThread battleThread { get; set; }

    /// <summary>Installed simulation, accessible at completed frame boundaries.</summary>
    private VirtualWorld simulation;

    /// <summary>Return the simulation to synchronous callers after consuming outstanding frames.</summary>
    public VirtualWorld virtualWorld
    {
        get
        {
            battleThread?.Complete();

            return simulation;
        }
        protected set => simulation = value;
    }

    /// <summary>
    /// Installed presentation instance.
    /// </summary>
    public DisplayWorld displayWorld
    { get; protected set; }

    /// <summary>
    /// Readiness notification.
    /// </summary>
    public event Action ready;

    /// <summary>
    /// Completed disposal notification.
    /// </summary>
    public event Action closed;

    /// <summary>
    /// Failure notification.
    /// </summary>
    public event Action<Exception> failed;

    /// <summary>
    /// Register gameplay states without starting resource loading in the constructor.
    /// </summary>
    protected PlayWorld()
    {
        InitStateMachine();
    }

    /// <summary>
    /// Prepare actors before entering the legacy Load state.
    /// </summary>
    /// <param name="configuration">World configuration supplied by the caller.</param>
    public virtual void Startup(WorldConfigure configuration)
    {
        if (state != PlayWorldState.None || isClosing || isClosed)
            throw new InvalidOperationException("A play world can only start once.");

        try
        {
            configure = configuration;
            PrepareActors();
            if (isClosing || isClosed)
                return;

            SetState(PlayWorldState.Load);
        }
        catch (Exception error)
        {
            Fail(error);
        }
    }

    /// <summary>
    /// Begin active gameplay only after readiness.
    /// </summary>
    public virtual void Run()
    {
        if (isClosing || isClosed || state != PlayWorldState.Ready)
            throw new InvalidOperationException("Gameplay requires a ready world.");

        try
        {
            SetState(PlayWorldState.Fight);
        }
        catch (Exception error)
        {
            Fail(error);
        }
    }

    /// <summary>
    /// Update the current gameplay state while the world is alive.
    /// </summary>
    /// <param name="deltaTime">Nonnegative finite application frame duration.</param>
    /// <returns>Whether the current state handled the update.</returns>
    public virtual bool Update(float deltaTime)
    {
        if (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime < 0f)
            throw new ArgumentOutOfRangeException(nameof(deltaTime));

        if (state == PlayWorldState.None || isClosing || isClosed)
            return false;

        try
        {
            return UpdateMachine(deltaTime);
        }
        catch (Exception error)
        {
            Fail(error);

            return false;
        }
    }

    /// <summary>
    /// Leave the active gameplay state before starting asynchronous cleanup once.
    /// </summary>
    public virtual void Shutdown()
    {
        if (isClosing || isClosed)
            return;

        isClosing = true;
        try
        {
            ClearOrBlockState(null);
        }
        finally
        {
            try
            {
                BeginClose();
            }
            catch (Exception error)
            {
                failed?.Invoke(error);
            }
        }
    }

    /// <summary>
    /// Resolve persistent actors before scene loading, as in legacy Start.
    /// </summary>
    protected abstract void PrepareActors();

    /// <summary>
    /// Start product scene loading.
    /// </summary>
    protected abstract void BeginLoad();

    /// <summary>
    /// Advance active gameplay and presentation.
    /// </summary>
    /// <param name="deltaTime">Application frame duration.</param>
    protected abstract void Advance(float deltaTime);

    /// <summary>
    /// Release owned resources without requiring further Update calls.
    /// </summary>
    protected abstract void BeginClose();

    /// <summary>
    /// Begin the Load phase.
    /// </summary>
    /// <returns>Whether the state callback completed.</returns>
    protected virtual bool OnLoadEnter()
    {
        BeginLoad();

        return true;
    }

    /// <summary>
    /// Wait for the independent worlds without inspecting their loading details.
    /// </summary>
    /// <param name="deltaTime">Application frame duration.</param>
    /// <returns>Whether the state callback completed.</returns>
    protected virtual bool OnLoadUpdate(float deltaTime)
    {
        if (virtualWorld?.state == VirtualWorldState.Ready && displayWorld?.state == DisplayWorldState.Ready)
            return SetState(PlayWorldState.Ready);

        return true;
    }

    /// <summary>
    /// Release loading-only presentation when leaving Load.
    /// </summary>
    /// <returns>Whether the state callback completed.</returns>
    protected virtual bool OnLoadExit()
    {
        return true;
    }

    /// <summary>
    /// Publish readiness; derived worlds choose when Run is invoked.
    /// </summary>
    /// <returns>Whether the state callback completed.</returns>
    protected virtual bool OnReadyEnter()
    {
        if (isClosing || isClosed)
            return false;

        ready?.Invoke();

        return true;
    }

    /// <summary>
    /// Advance ready-state presentation if required by the product.
    /// </summary>
    /// <param name="deltaTime">Application frame duration.</param>
    /// <returns>Whether the state callback completed.</returns>
    protected virtual bool OnReadyUpdate(float deltaTime)
    {
        return true;
    }

    /// <summary>
    /// Release ready-only bindings.
    /// </summary>
    /// <returns>Whether the state callback completed.</returns>
    protected virtual bool OnReadyExit()
    {
        return true;
    }

    /// <summary>
    /// Install gameplay input and events.
    /// </summary>
    /// <returns>Whether the state callback completed.</returns>
    protected virtual bool OnFightEnter()
    {
        return true;
    }

    /// <summary>
    /// Advance active gameplay.
    /// </summary>
    /// <param name="deltaTime">Application frame duration.</param>
    /// <returns>Whether the state callback completed.</returns>
    protected virtual bool OnFightUpdate(float deltaTime)
    {
        Advance(deltaTime);

        return true;
    }

    /// <summary>
    /// Release gameplay input and events without unloading the scene.
    /// </summary>
    /// <returns>Whether the state callback completed.</returns>
    protected virtual bool OnFightExit()
    {
        return true;
    }

    /// <summary>
    /// Product-specific death entry; no death rules are assumed by the base.
    /// </summary>
    /// <returns>Whether the state callback completed.</returns>
    protected virtual bool OnDeadEnter()
    {
        return true;
    }

    /// <summary>
    /// Product-specific death update.
    /// </summary>
    /// <param name="deltaTime">Application frame duration.</param>
    /// <returns>Whether the state callback completed.</returns>
    protected virtual bool OnDeadUpdate(float deltaTime)
    {
        return true;
    }

    /// <summary>
    /// Product-specific death exit.
    /// </summary>
    /// <returns>Whether the state callback completed.</returns>
    protected virtual bool OnDeadExit()
    {
        return true;
    }

    /// <summary>
    /// Product-specific reset entry.
    /// </summary>
    /// <returns>Whether the state callback completed.</returns>
    protected virtual bool OnResetEnter()
    {
        return true;
    }

    /// <summary>
    /// Product-specific reset update.
    /// </summary>
    /// <param name="deltaTime">Application frame duration.</param>
    /// <returns>Whether the state callback completed.</returns>
    protected virtual bool OnResetUpdate(float deltaTime)
    {
        return true;
    }

    /// <summary>
    /// Product-specific reset exit.
    /// </summary>
    /// <returns>Whether the state callback completed.</returns>
    protected virtual bool OnResetExit()
    {
        return true;
    }

    /// <summary>
    /// Product-specific completion entry; this is not scene disposal.
    /// </summary>
    /// <returns>Whether the state callback completed.</returns>
    protected virtual bool OnOverEnter()
    {
        return true;
    }

    /// <summary>
    /// Product-specific completion update.
    /// </summary>
    /// <param name="deltaTime">Application frame duration.</param>
    /// <returns>Whether the state callback completed.</returns>
    protected virtual bool OnOverUpdate(float deltaTime)
    {
        return true;
    }

    /// <summary>
    /// Product-specific completion exit.
    /// </summary>
    /// <returns>Whether the state callback completed.</returns>
    protected virtual bool OnOverExit()
    {
        return true;
    }

    /// <summary>
    /// Complete resource disposal independently of gameplay completion.
    /// </summary>
    protected void CompleteClose()
    {
        if (!isClosing)
            return;

        isClosing = false;
        isClosed = true;
        try
        {
            closed?.Invoke();
        }
        finally
        {
            ready = null;
            failed = null;
            closed = null;
        }
    }

    /// <summary>
    /// Report a failure and always request resource disposal.
    /// </summary>
    /// <param name="error">Failure cause.</param>
    protected void Fail(Exception error)
    {
        if (isClosing || isClosed)
            return;

        try
        {
            failed?.Invoke(error);
        }
        finally
        {
            Shutdown();
        }
    }

    /// <summary>
    /// Register the six states and callback triplets from XFightLogic.InitStateMachine.
    /// </summary>
    private void InitStateMachine()
    {
        AddState(PlayWorldState.Load, OnLoadEnter, OnLoadUpdate, OnLoadExit);
        AddState(PlayWorldState.Ready, OnReadyEnter, OnReadyUpdate, OnReadyExit);
        AddState(PlayWorldState.Fight, EnterFight, OnFightUpdate, ExitFight);
        AddState(PlayWorldState.Dead, OnDeadEnter, OnDeadUpdate, OnDeadExit);
        AddState(PlayWorldState.Reset, OnResetEnter, OnResetUpdate, OnResetExit);
        AddState(PlayWorldState.Over, OnOverEnter, OnOverUpdate, OnOverExit);
    }

    /// <summary>
    /// Start both worlds before enabling product input.
    /// </summary>
    /// <returns>Whether the state callback completed.</returns>
    private bool EnterFight()
    {
        if (isClosing || isClosed)
            return false;
        if (virtualWorld == null || displayWorld == null)
            throw new InvalidOperationException("Gameplay requires both worlds.");

        try
        {
            virtualWorld.Run();
            displayWorld.Run();
            if (!OnFightEnter())
            {
                ExitFight();

                return false;
            }

            return true;
        }
        catch
        {
            ExitFight();
            throw;
        }
    }

    /// <summary>
    /// Detach product input and suspend both worlds when leaving active gameplay.
    /// </summary>
    /// <returns>Whether the state callback completed.</returns>
    private bool ExitFight()
    {
        try
        {
            return OnFightExit();
        }
        finally
        {
            try
            {
                if (virtualWorld?.state == VirtualWorldState.Running)
                    virtualWorld.Pause();
            }
            finally
            {
                if (displayWorld?.state == DisplayWorldState.Running)
                    displayWorld.Pause();
            }
        }
    }
}
