using System;
using Oathx.Core;
using Oathx.Entity;
using System.Diagnostics;

namespace Other { public class HomeHeroEntity : XEntity {} }
class HomeHeroEntity : XEntity {}
class Parent : IEvent {}
sealed class HomeFacilityOpened : Parent {}
sealed class Second : Parent {}
struct ValueEvent : IEvent {}
class Module : XEventModule
{
    public int hits;
    public override bool OnActive(){Subscribe<HomeFacilityOpened>(x=>hits++);return true;}
    public override void OnDetive(){UnsubscribeAll();}
}
class Probe
{
    const int N=100000;
    static object sink;
    static bool flag;
    static long Measure(string name, Action action)
    {
        for(int i=0;i<2000;i++) action();
        long start=Stopwatch.GetTimestamp(), before=GC.GetAllocatedBytesForCurrentThread();
        for(int i=0;i<N;i++) action();
        long bytes=GC.GetAllocatedBytesForCurrentThread()-before;
        double ns=(Stopwatch.GetTimestamp()-start)*1e9/Stopwatch.Frequency/N;
        Console.WriteLine($"{name},{bytes},{ns:F2}");
        return bytes;
    }
    static void Check(bool valid){if(!valid)throw new Exception("compatibility");}
    static void Throws<T>(Action action) where T:Exception
    {
        try{action();}catch(T){return;}
        throw new Exception("expected "+typeof(T).Name);
    }
    static void Main(string[] args)
    {
        var manager=XEntityManager.GetSingleton();
        var first=manager.CreateEntity<HomeHeroEntity>();
        Check(manager.TryGetEntity("HomeHeroEntity",out var found)&&ReferenceEquals(first,found));
        Throws<ArgumentException>(()=>manager.CreateEntity<Other.HomeHeroEntity>());
        Throws<InvalidCastException>(()=>manager.QueryEntity<Other.HomeHeroEntity>());
        var dispatcher=new XEventDispatcher();
        var module=dispatcher.Load<Module>();
        var evt=new HomeFacilityOpened();
        IEvent poly=evt;
        Parent parent=evt;
        var other=new Second();
        dispatcher.DispatchEvent(parent);
        dispatcher.DispatchEvent(poly);
        dispatcher.DispatchEvent(other);
        Check(module.hits==2 && !module.HasEvent(other));
        Throws<NullReferenceException>(()=>module.HasEvent<IEvent>(null));
        var key=typeof(HomeHeroEntity).Name;
        Measure("Type.Name.entity",()=>sink=typeof(HomeHeroEntity).Name);
        Measure("GetType",()=>sink=evt.GetType());
        Measure("GetType.Name.event",()=>sink=evt.GetType().Name);
        Measure("dictionary",()=>sink=manager.GetEntitys()[key]);
        long hot=Measure("QueryEntity",()=>sink=manager.QueryEntity<HomeHeroEntity>());
        hot+=Measure("HasEvent",()=>flag=module.HasEvent(evt));
        hot+=Measure("HasEvent.miss",()=>flag=module.HasEvent(other));
        hot+=Measure("HasEvent.interface",()=>flag=module.HasEvent(poly));
        hot+=Measure("HasEvent.value",()=>flag=module.HasEvent(new ValueEvent()));
        hot+=Measure("Trigger",()=>flag=module.Trigger(evt));
        hot+=Measure("Dispatch",()=>dispatcher.DispatchEvent(evt));
        hot+=Measure("Dispatch.parent",()=>dispatcher.DispatchEvent(parent));
        hot+=Measure("Dispatch.interface",()=>dispatcher.DispatchEvent(poly));
        Check(module.hits==2+4*(2000+N));
        int normal=0;
        int token=module.Subscribe<HomeFacilityOpened>(x=>normal++);
        dispatcher.DispatchEvent(evt);
        Check(module.Unsubscribe<HomeFacilityOpened>(token));
        dispatcher.DispatchEvent(evt);
        Check(normal==1);
        int calls=0,id=0;
        id=module.Subscribe<HomeFacilityOpened>(x=>{calls++;module.Unsubscribe<HomeFacilityOpened>(id);});
        try { dispatcher.DispatchEvent(evt); }
        catch(InvalidOperationException) { Console.WriteLine("KNOWN callback self-unsubscribe modifies the active list"); }
        Check(calls==1);
        dispatcher.Unload<Module>();
        dispatcher.Update(0);
        var next=dispatcher.Load<Module>();
        dispatcher.DispatchEvent(evt);
        Check(!ReferenceEquals(module,next)&&next.hits==1);
        manager.RemoveEntity(first);
        Throws<NullReferenceException>(()=>manager.QueryEntity<HomeHeroEntity>());
        var second=manager.CreateEntity<HomeHeroEntity>();
        Check(!ReferenceEquals(first,second)&&ReferenceEquals(manager.QueryEntity<HomeHeroEntity>(),second));
        Console.WriteLine("PASS compatibility");
        if(args.Length>0 && args[0]=="zero") Check(hot==0);
    }
}
