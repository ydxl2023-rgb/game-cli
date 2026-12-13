using System;
using Oathx.Core;
enum S { A, B, C }
class Program
{
    static int checks;
    static void Check(bool value, string name)
    {
        if (!value) throw new Exception(name);
        checks++;
        Console.WriteLine("PASS " + name);
    }
    static void Main()
    {
        var m = new XActionStateMachine();
        int updates = 0, leaves = 0, notifications = 0;
        m.SetStateChanged(_ => notifications++);
        m.AddState(S.A, () => true, dt => { updates++; return false; }, () => { leaves++; return true; });
        m.AddState(S.B, () => false);
        Check(!m.UpdateMachine(.1f), "empty update returns false");
        Check(m.SetState(S.A) && m.GetCurrentState().enterFlag, "accepted entry activates state");
        Check(!m.UpdateMachine(.1f) && updates == 1 && m.IsCurrent(S.A), "update result returned without implicit transition");
        Check(!m.PushState(S.B) && m.IsCurrent(S.A) && notifications == 1, "rejected push preserves existing stack and suppresses notification");
        Check(!m.SetState(S.B) && leaves == 1 && m.GetCurrentState() == null, "rejected replacement does not restore exited resources");
        Check(m.ClearOrBlockState(null) && !m.PopState(), "empty clear succeeds and empty pop returns false");
        var exits = new XActionStateMachine();
        int top = 0, bottom = 0;
        exits.AddState(S.A, null, null, () => { bottom++; return true; });
        exits.AddState(S.B, null, null, () => { top++; return false; });
        exits.AddState(S.C, null);
        exits.PushState(S.A); exits.PushState(S.B);
        Check(!exits.SetState(S.C) && top == 1 && bottom == 1 && exits.GetCurrentState() == null, "failed exit drains stack and blocks next entry");
        exits.PushState(S.B);
        Check(!exits.PopState() && exits.GetCurrentState() == null, "pop reports failed cleanup without restoring state");
        var nested = new XActionStateMachine();
        nested.AddState(S.A, () => nested.SetState(S.B));
        nested.AddState(S.B, null);
        Check(nested.SetState(S.A) && nested.IsCurrent(S.B) && nested.GetCurrentState().enterFlag, "reentrant entry preserves actual current state");
        Check(nested.UpdateMachine(.1f), "missing update callback succeeds");
        nested.ClearOrBlockState(null);
        nested.AddState(S.C, () => { nested.ClearOrBlockState(null); return false; });
        Check(!nested.SetState(S.C) && nested.GetCurrentState() == null, "entry cancellation remains closed");
        var throwing = new XActionStateMachine();
        throwing.AddState(S.A, () => throw new Exception("expected"));
        try { throwing.SetState(S.A); } catch (Exception) { }
        Check(throwing.GetCurrentState() == null, "exception removes incomplete entry");
        var reexit = new XActionStateMachine();
        reexit.AddState(S.A, null, null, () => reexit.ClearOrBlockState(null));
        reexit.SetState(S.A);
        Check(reexit.PopState() && reexit.GetCurrentState() == null, "reentrant cleanup does not repeat exit");
        Console.WriteLine("PASS ALL " + checks);
    }
}
