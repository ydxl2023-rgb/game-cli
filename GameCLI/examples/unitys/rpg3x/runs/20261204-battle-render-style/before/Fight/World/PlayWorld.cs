using System;
using Oathx.Battle;
using Oathx.Battle.Render;
using Oathx.Core;

/// <summary>Gameplay states registered by the legacy XFightLogic state machine.</summary>
public enum PlayWorldState
{
    /// <summary>No active gameplay state.</summary>
    None = 0,
    /// <summary>Load scene, interface, heroes and presentation dependencies.</summary>
    Load = 1,
    /// <summary>All loading gates completed; prepare to enter play.</summary>
    Ready = 2,
    /// <summary>Advance active gameplay.</summary>
    Fight = 3,
    /// <summary>Gameplay-specific death handling.</summary>
    Dead = 4,
    /// <summary>Gameplay-specific completion handling, distinct from disposal.</summary>
    Over = 6,
    /// <summary>Gameplay-specific reset handling.</summary>
    Reset = 8
}

/// <summary>Application handle combining independent logic and presentation worlds.</summary>
public interface IPlayWorld
{
    /// <summary>Current gameplay state.</summary>
    PlayWorldState state { get; }

    /// <summary>Whether asynchronous resource cleanup is in progress.</summary>
    bool isClosing { get; }

    /// <summary>Whether all owned resources have been released.</summary>
    bool isClosed { get; }

    /// <summary>Installed logic world.</summary>
    ILogicWorld logicWorld { get; }

    /// <summary>Installed presentation world.</summary>
    IRenderWorld renderWorld { get; }

    /// <summary>All required loading gates have completed.</summary>
    event Action ready;

    /// <summary>Asynchronous cleanup has completed.</summary>
    event Action closed;

    /// <summary>Loading or gameplay failed.</summary>
    event Action<Exception> failed;

    /// <summary>Prepare persistent actors and enter Load once.</summary>
    void Start();

    /// <summary>Enter Fight from Ready, as in the legacy Run operation.</summary>
    void Run();

    /// <summary>Advance the active gameplay state.</summary>
    /// <param name="deltaTime">Application frame duration.</param>
    void Update(float deltaTime);

    /// <summary>Leave gameplay and release owned resources independently of gameplay state.</summary>
    void Close();
}

/// <summary>Legacy gameplay state flow with asynchronous disposal kept outside gameplay states.</summary>
public abstract class PlayWorld : XActionStateMachine, IPlayWorld
{
    /// <summary>Whether startup has already been requested.</summary>
    private bool started;

    /// <summary>Active gameplay state, or None before startup and during disposal.</summary>
    public PlayWorldState state
    {
        get
        {
            var current = GetCurrentState();

            return current == null ? PlayWorldState.None : (PlayWorldState)current.state;
        }
    }

    /// <summary>Whether cleanup has started but not finished.</summary>
    public bool isClosing { get; private set; }

    /// <summary>Whether cleanup completed.</summary>
    public bool isClosed { get; private set; }

    /// <summary>Installed logic instance.</summary>
    public ILogicWorld logicWorld { get; protected set; }

    /// <summary>Installed presentation instance.</summary>
    public IRenderWorld renderWorld { get; protected set; }

    /// <summary>Readiness notification.</summary>
    public event Action ready;

    /// <summary>Completed disposal notification.</summary>
    public event Action closed;

    /// <summary>Failure notification.</summary>
    public event Action<Exception> failed;

    /// <summary>Register gameplay states without starting resource loading in the constructor.</summary>
    protected PlayWorld()
    {
        InitStateMachine();
    }

    /// <summary>Prepare actors before entering the legacy Load state.</summary>
    public void Start()
    {
        if (started || isClosing || isClosed)
            throw new InvalidOperationException("A play world can only start once.");
        started = true;
        try
        {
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

    /// <summary>Begin active gameplay only after readiness.</summary>
    public void Run()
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

    /// <summary>Update the current gameplay state while the world is alive.</summary>
    /// <param name="deltaTime">Nonnegative finite application frame duration.</param>
    public void Update(float deltaTime)
    {
        if (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime < 0f)
            throw new ArgumentOutOfRangeException(nameof(deltaTime));
        if (!started || isClosing || isClosed)
            return;
        try
        {
            UpdateMachine(deltaTime);
        }
        catch (Exception error)
        {
            Fail(error);
        }
    }

    /// <summary>Leave the active gameplay state before starting asynchronous cleanup once.</summary>
    public void Close()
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

    /// <summary>Resolve persistent actors before scene loading, as in legacy Start.</summary>
    protected abstract void PrepareActors();

    /// <summary>Start product scene loading.</summary>
    protected abstract void BeginLoad();

    /// <summary>Advance active gameplay and presentation.</summary>
    /// <param name="deltaTime">Application frame duration.</param>
    protected abstract void Advance(float deltaTime);

    /// <summary>Release owned resources without requiring further Update calls.</summary>
    protected abstract void BeginClose();

    /// <summary>Begin the Load phase.</summary>
    protected virtual void OnLoadEnter()
    {
        BeginLoad();
    }

    /// <summary>Wait for the independent worlds without inspecting their loading details.</summary>
    /// <param name="deltaTime">Application frame duration.</param>
    protected virtual void OnLoadUpdate(float deltaTime)
    {
        if (logicWorld?.state == LogicWorldState.Ready && renderWorld?.state == RenderWorldState.Ready)
            SetState(PlayWorldState.Ready);
    }

    /// <summary>Release loading-only presentation when leaving Load.</summary>
    protected virtual void OnLoadExit()
    {
    }

    /// <summary>Publish readiness; derived worlds choose when Run is invoked.</summary>
    protected virtual void OnReadyEnter()
    {
        if (isClosing || isClosed)
        {
            ClearOrBlockState(null);

            return;
        }
        ready?.Invoke();
    }

    /// <summary>Advance ready-state presentation if required by the product.</summary>
    /// <param name="deltaTime">Application frame duration.</param>
    protected virtual void OnReadyUpdate(float deltaTime)
    {
    }

    /// <summary>Release ready-only bindings.</summary>
    protected virtual void OnReadyExit()
    {
    }

    /// <summary>Install gameplay input and events.</summary>
    protected virtual void OnFightEnter()
    {
    }

    /// <summary>Advance active gameplay.</summary>
    /// <param name="deltaTime">Application frame duration.</param>
    protected virtual void OnFightUpdate(float deltaTime)
    {
        Advance(deltaTime);
    }

    /// <summary>Release gameplay input and events without unloading the scene.</summary>
    protected virtual void OnFightExit()
    {
    }

    /// <summary>Product-specific death entry; no death rules are assumed by the base.</summary>
    protected virtual void OnDeadEnter()
    {
    }

    /// <summary>Product-specific death update.</summary>
    /// <param name="deltaTime">Application frame duration.</param>
    protected virtual void OnDeadUpdate(float deltaTime)
    {
    }

    /// <summary>Product-specific death exit.</summary>
    protected virtual void OnDeadExit()
    {
    }

    /// <summary>Product-specific reset entry.</summary>
    protected virtual void OnResetEnter()
    {
    }

    /// <summary>Product-specific reset update.</summary>
    /// <param name="deltaTime">Application frame duration.</param>
    protected virtual void OnResetUpdate(float deltaTime)
    {
    }

    /// <summary>Product-specific reset exit.</summary>
    protected virtual void OnResetExit()
    {
    }

    /// <summary>Product-specific completion entry; this is not scene disposal.</summary>
    protected virtual void OnOverEnter()
    {
    }

    /// <summary>Product-specific completion update.</summary>
    /// <param name="deltaTime">Application frame duration.</param>
    protected virtual void OnOverUpdate(float deltaTime)
    {
    }

    /// <summary>Product-specific completion exit.</summary>
    protected virtual void OnOverExit()
    {
    }

    /// <summary>Complete resource disposal independently of gameplay completion.</summary>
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

    /// <summary>Report a failure and always request resource disposal.</summary>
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
            Close();
        }
    }

    /// <summary>Register the six states and callback triplets from XFightLogic.InitStateMachine.</summary>
    private void InitStateMachine()
    {
        AddState(PlayWorldState.Load, OnLoadEnter, OnLoadUpdate, OnLoadExit);
        AddState(PlayWorldState.Ready, OnReadyEnter, OnReadyUpdate, OnReadyExit);
        AddState(PlayWorldState.Fight, EnterFight, OnFightUpdate, ExitFight);
        AddState(PlayWorldState.Dead, OnDeadEnter, OnDeadUpdate, OnDeadExit);
        AddState(PlayWorldState.Reset, OnResetEnter, OnResetUpdate, OnResetExit);
        AddState(PlayWorldState.Over, OnOverEnter, OnOverUpdate, OnOverExit);
    }

    /// <summary>Start both worlds before enabling product input.</summary>
    private void EnterFight()
    {
        if (isClosing || isClosed)
        {
            ClearOrBlockState(null);

            return;
        }
        if (logicWorld == null || renderWorld == null)
            throw new InvalidOperationException("Gameplay requires both worlds.");
        try
        {
            logicWorld.Run();
            renderWorld.Run();
            OnFightEnter();
        }
        catch
        {
            ExitFight();
            throw;
        }
    }

    /// <summary>Detach product input and suspend both worlds when leaving active gameplay.</summary>
    private void ExitFight()
    {
        try
        {
            OnFightExit();
        }
        finally
        {
            try
            {
                if (logicWorld?.state == LogicWorldState.Running)
                    logicWorld.Pause();
            }
            finally
            {
                if (renderWorld?.state == RenderWorldState.Running)
                    renderWorld.Pause();
            }
        }
    }
}
