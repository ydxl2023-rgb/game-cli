using System;
using System.Collections.Generic;

/// <summary>Non-Unity stand-ins retaining the real asynchronous callback contract.</summary>
public sealed class OpenChecks
{
    private int opened;
    private int rejected;
    private bool active = true;

    private sealed class HospitalEntity
    {
        private static readonly object recipes = new object();
        public object ReadServices(object value) => recipes;
        public static implicit operator bool(HospitalEntity value) => value != null;
    }

    private sealed class HomeEntity
    {
        public object village = new object();
        public static implicit operator bool(HomeEntity value) => value != null;
    }

    private sealed class XEntityManager
    {
        public static XEntityManager GetSingleton() => new XEntityManager();
        public T QueryEntity<T>() where T : new() => new T();
    }

    private sealed class UISystem
    {
        public static UISystem GetSingleton() => new UISystem();
        public bool TryGetWidget<T>(out T page)
        {
            page = default;
            return false;
        }
        public void OpenWidget<T>(Action<T> done) where T : new() => done(new T());
    }

    private sealed class UIHospital
    {
        public static List<Action<bool>> requests = new List<Action<bool>>();
        public static bool synchronous;

        public static void Prepare(object shared, Action<bool> callback)
        {
            requests.Add(callback);
            if (synchronous)
                callback(true);
        }
    }

    private bool IsActive() => active;
    private void CompleteNavigation(bool accepted)
    {
        if (!accepted)
            rejected++;
    }
    private void OnHospitalOpened(UIHospital hospital) => opened++;

    // OPEN_METHOD

    public void Verify()
    {
        var callbacks = UIHospital.requests;
        OpenHospital();
        OpenHospital();
        callbacks[0](true);
        if (opened != 0 || rejected != 0)
            throw new Exception("Obsolete request opened the hospital.");
        callbacks[1](true);
        callbacks[1](true);
        if (opened != 1)
            throw new Exception("A valid request must open exactly once.");

        OpenHospital();
        openingRequest = null;
        callbacks[2](true);
        if (opened != 1 || rejected != 0)
            throw new Exception("Cancelled request changed navigation.");

        OpenHospital();
        callbacks[3](false);
        callbacks[3](true);
        if (opened != 1 || rejected != 1)
            throw new Exception("Failure must complete navigation once.");

        OpenHospital();
        active = false;
        callbacks[4](true);
        if (opened != 1 || rejected != 2)
            throw new Exception("Inactive owner accepted a late result.");

        active = true;
        UIHospital.synchronous = true;
        OpenHospital();
        if (opened != 2 || rejected != 2 || openingRequest != null)
            throw new Exception("Synchronous preparation missed the current callback.");
        Console.WriteLine("PASS shared recipe identity, supersession, duplicate, cancel, failure, inactive, sync");
    }
}
