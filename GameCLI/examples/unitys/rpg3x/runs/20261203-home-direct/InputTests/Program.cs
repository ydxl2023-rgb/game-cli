using System;
using Oathx.Battle;
using Oathx.Battle.Maths;
class Program
{
    static int checks;
    static void Check(bool value, string name)
    {
        if (!value) throw new Exception(name);
        checks++;
        Console.WriteLine("PASS " + name);
    }
    static void Reject(Action action, string name)
    {
        bool rejected = false;
        try { action(); } catch (ObjectDisposedException) { rejected = true; }
        Check(rejected, name);
    }
    static void Main()
    {
        var actor = new XActor(1, 0);
        var input = new AIMaster(actor);
        var direction = F64Vector3D.FromRaw(f64.One.Raw, f64.Two.Raw, f64.One.Raw);
        input.SetMoveDirection(direction);
        for (int i = 0; i < 3; i++)
        {
            Check(input.TryGetMoveDirection(out var held) && held.RawX == direction.RawX
                && held.RawY == 0 && held.RawZ == direction.RawZ, "persistent planar direction " + i);
            input.Update(f64.Ratio(1, 30));
        }
        Check(!input.TryTakeDestination(out _) && !input.TryTakeStop(), "direction excludes other intent");
        input.SetDestination(direction);
        Check(!input.TryGetMoveDirection(out var inactive) && inactive.RawX == 0, "destination clears direction");
        Check(input.TryTakeDestination(out var target) && target.RawY == direction.RawY
            && !input.TryTakeDestination(out _), "destination consumed once");
        input.SetDestination(direction);
        input.SetMoveDirection(direction);
        Check(!input.TryTakeDestination(out _) && input.TryGetMoveDirection(out _), "direction replaces destination");
        input.StopMove();
        Check(!input.TryGetMoveDirection(out _) && !input.TryTakeDestination(out _)
            && input.TryTakeStop() && !input.TryTakeStop(), "stop clears movement and consumes once");
        input.StopMove();
        input.SetMoveDirection(direction);
        Check(!input.TryTakeStop(), "new direction cancels stop");
        input.Reset();
        Check(!input.TryGetMoveDirection(out _) && !input.TryTakeStop() && !input.TryTakeDestination(out _), "reset clears all");
        input.SetMoveDirection(F64Vector3D.Zero);
        Check(input.TryGetMoveDirection(out var zero) && zero.RawX == 0 && zero.RawZ == 0, "zero holds direct ownership");
        input.SetMoveDirection(direction);
        input.Dispose();
        input.Dispose();
        Check(!input.TryGetMoveDirection(out _) && !input.TryTakeDestination(out _) && !input.TryTakeStop(), "dispose clears all");
        Reject(() => input.SetMoveDirection(direction), "disposed direction rejected");
        Reject(() => input.SetDestination(direction), "disposed destination rejected");
        Reject(() => input.StopMove(), "disposed stop rejected");
        Reject(() => input.Update(f64.One), "disposed update rejected");
        Console.WriteLine("Assertions=" + checks);
    }
}
