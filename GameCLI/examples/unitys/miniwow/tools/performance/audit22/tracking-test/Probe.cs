using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Serialization;
using Oathx.Core;
using Oathx.Core.Sdk;

internal sealed class Probe : ITrackingAPI
{
    private int calls;
    public bool Login(Action<bool,string> done) { calls++; return true; }
    public bool Track(string name, Dictionary<string,object> properties, Action<bool> done) { calls++; return true; }
    public bool PlayAD(string type,string action,string id,string code,string message,Action<bool,string> done)
    { calls++; return true; }

    private static void Check(bool ok,string name)
    {
        if (!ok) throw new Exception(name);
        Console.WriteLine("PASS " + name);
    }

    public static void Main()
    {
        var config=(XAppConfigure)FormatterServices.GetUninitializedObject(typeof(XAppConfigure));
        var tracking=XAppTracking.GetSingleton();
        var spy=new Probe();
        tracking.Configure(config);
        tracking.RegisterAPI(spy);
        tracking.Track("enabled");
        Check(spy.calls==1,"legacy default");
        config.disableTracking=true;
        config.appId="test";
        var app=(XApp)FormatterServices.GetUninitializedObject(typeof(XApp));
        var flags=BindingFlags.NonPublic|BindingFlags.Instance;
        typeof(XApp).GetField("conf",flags).SetValue(app,config);
        typeof(XApp).GetMethod("InitAppTracking",flags).Invoke(app,null);
        tracking.RegisterAPI(spy);
        Check(((List<ITrackingAPI>)typeof(XAppTracking).GetField("apis",flags).GetValue(tracking)).Count==0,"disabled startup and late registration");
        int rejected=0;
        Action<bool,string> done=(ok,message)=>{if (!ok) rejected++;};
        tracking.Login(done);
        tracking.Track("x",null,ok=>done(ok,null));
        tracking.Track(TrackingEvent.RunAssembly,null,ok=>done(ok,null));
        tracking.PlayAD("x","y","z","","",done);
        tracking.PlayAD((ADType)0,(ADActionType)0,"z",complete:done);
        Check(spy.calls==1 && rejected==5,"no dispatch and exactly one refusal per call");
        var api=new InternalTrackingAPI(config);
        Check(!api.Login(null) && !api.Track("x") && !api.Track(TrackingEvent.DoUpdate)
            && !api.PlayAD("x","y","z","","",null),"direct built-in adapter");
        config.disableTracking=false;
        tracking.Configure(config);
        tracking.RegisterAPI(spy);
        tracking.Login(null);
        tracking.Track(TrackingEvent.CheckAppVersion);
        tracking.PlayAD("x","y","z","","",null);
        Check(spy.calls==4,"enabled dispatch after reconfiguration");
    }
}
