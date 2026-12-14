using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace Oathx.Battle
{
    /// <summary>Execution policy for fixed simulation steps.</summary>
    public enum BattleThreadMode
    {
        /// <summary>Use the caller for deterministic debugging.</summary>
        SingleThread,

        /// <summary>Run fixed steps on a dedicated worker.</summary>
        MultiThread
    }

    /// <summary>Transfer exclusive world ownership for one bounded batch of fixed steps.</summary>
    public sealed class BattleThread : IDisposable
    {
        /// <summary>Frames and presentation notifications in simulation order.</summary>
        private readonly Queue<(FightFrame frame, Action notify)> output = new Queue<(FightFrame, Action)>();

        /// <summary>Signal a submitted batch or shutdown.</summary>
        private readonly AutoResetEvent wake = new AutoResetEvent(false);

        /// <summary>Release the world to the owner after all writes are visible.</summary>
        private readonly ManualResetEventSlim finished = new ManualResetEventSlim(true);

        /// <summary>Simulation exclusively owned by the worker during a batch.</summary>
        private readonly VirtualWorld world;

        /// <summary>Frame consumer invoked only by the owning thread.</summary>
        private readonly Action<FightFrame> present;

        /// <summary>Absent in single thread mode.</summary>
        private readonly Thread worker;

        /// <summary>Queued operations accepted before the next fixed step.</summary>
        private Queue<Action> inputs = new Queue<Action>();

        /// <summary>Sealed input batch transferred to the worker.</summary>
        private Queue<Action> commands = new Queue<Action>();

        /// <summary>Failure delivered at the next ownership transfer.</summary>
        private ExceptionDispatchInfo failure;

        /// <summary>Number of fixed steps in the current batch.</summary>
        private int steps;

        /// <summary>Whether a completed batch still needs to be consumed.</summary>
        private bool pending;

        /// <summary>Stop after the current batch completes.</summary>
        private volatile bool stopping;

        /// <summary>Notify the host after the complete batch is presented.</summary>
        public event Action<int> completed;

        /// <summary>Whether the owner can consume results without waiting.</summary>
        public bool ready => finished.IsSet;

        /// <summary>Attach to a world before its initial frame is produced.</summary>
        /// <param name="simulation">Fixed step world.</param>
        /// <param name="mode">Scheduling policy.</param>
        /// <param name="apply">Main thread frame handler.</param>
        public BattleThread(VirtualWorld simulation, BattleThreadMode mode, Action<FightFrame> apply)
        {
            world = simulation;
            present = apply;
            if (mode == BattleThreadMode.MultiThread)
            {
                worker = new Thread(Run) { Name = "Oathx.Battle", IsBackground = true };
                worker.Start();
            }

            world.frameProduced += Publish;
        }

        /// <summary>Queue a logic-only input for the next submission.</summary>
        /// <param name="input">Command containing detached values.</param>
        public void SendInput(Action input)
        {
            inputs.Enqueue(input);
        }

        /// <summary>Deliver an event in order with frames, including inline startup and shutdown.</summary>
        /// <param name="notify">Presentation callback.</param>
        public void Dispatch(Action notify)
        {
            if (pending)
                output.Enqueue((null, notify));
            else
                notify();
        }

        /// <summary>Submit exactly the fixed steps authorized by the host clock.</summary>
        /// <param name="count">Positive step count.</param>
        public void Submit(int count)
        {
            if (pending || stopping || count <= 0)
                throw new InvalidOperationException("Invalid simulation submission.");

            steps = count;
            (inputs, commands) = (commands, inputs);
            pending = true;
            finished.Reset();
            if (worker == null)
                Execute();
            else
                wake.Set();
        }

        /// <summary>Consume the last batch once. Poll ready before calling from the rendering loop.</summary>
        /// <returns>Number of completed steps.</returns>
        public int Complete()
        {
            if (!pending)
                return 0;

            if (Thread.CurrentThread == worker)
                throw new InvalidOperationException("A worker cannot consume its own simulation batch.");

            finished.Wait();
            pending = false;
            failure?.Throw();
            while (output.Count > 0)
            {
                var item = output.Dequeue();
                if (item.notify != null)
                    item.notify();
                else
                    present(item.frame);
            }

            completed?.Invoke(steps);

            return steps;
        }

        /// <summary>Finish accepted steps and drop unsubmitted controls belonging to the old input.</summary>
        public void Pause()
        {
            Complete();
            inputs.Clear();
        }

        /// <summary>Transfer immutable frames without executing presentation on the worker.</summary>
        private void Publish(FightFrame frame)
        {
            if (pending)
                output.Enqueue((frame, null));
            else
                present(frame);
        }

        /// <summary>Sleep without spinning when the owner is paused or awaiting presentation.</summary>
        private void Run()
        {
            while (true)
            {
                wake.WaitOne();
                if (stopping)
                    break;

                Execute();
            }
        }

        /// <summary>Run the same ordered command and simulation path in both modes.</summary>
        private void Execute()
        {
            try
            {
                while (commands.Count > 0)
                    commands.Dequeue()();

                for (int i = 0; i < steps; i++)
                    world.Update(world.deltaTime);
            }
            catch (Exception error)
            {
                failure = ExceptionDispatchInfo.Capture(error);
            }
            finally
            {
                finished.Set();
            }
        }

        /// <summary>Join before releasing world resources or synchronization handles.</summary>
        public void Dispose()
        {
            if (stopping)
                return;

            try
            {
                Complete();
            }
            finally
            {
                stopping = true;
                wake.Set();
                worker?.Join();
                world.frameProduced -= Publish;
                wake.Dispose();
                finished.Dispose();
                inputs.Clear();
                commands.Clear();
                output.Clear();
            }
        }
    }
}
