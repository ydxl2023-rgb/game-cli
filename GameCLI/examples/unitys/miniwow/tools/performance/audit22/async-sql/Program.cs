using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using Oathx.Sql;

// Only synthetic data, with ordered state transitions and a unique receipt per commit.
static class Probe
{
    record Job(int Id, string Fault="", int Delay=0);
    record Reply(int Id, long Done, double Commit, Exception Error);
    static readonly string payload = new string('x',4096);
    static long Now() => Stopwatch.GetTimestamp();
    static double Ms(long ticks) => ticks*1000.0/Stopwatch.Frequency;
    static void Check(bool condition,string name)
    {
        if(!condition) throw new InvalidOperationException(name);
    }
    static SqlDatabase Open(string path) => SqlDatabase.Open(path,new SqlOptions {busyTimeoutMilliseconds=100});
    static void Init(string path)
    {
        using var db=Open(path);
        db.Migrate(1,s=>{
            s.Execute("CREATE TABLE head(id INTEGER PRIMARY KEY,seq INTEGER)");
            s.Execute("INSERT INTO head VALUES(1,0)");
            s.Execute("CREATE TABLE receipts(id INTEGER PRIMARY KEY,body TEXT)");
            s.Execute("CREATE TABLE events(id INTEGER PRIMARY KEY, receipt INTEGER REFERENCES receipts(id) DEFERRABLE INITIALLY DEFERRED)");
            s.Execute("CREATE TABLE progress(id INTEGER PRIMARY KEY,n INTEGER)");
            s.Execute("INSERT INTO progress VALUES(1,0)");
        });
    }
    static Reply Apply(SqlDatabase db, Job job)
    {
        long before=db.commitTicks;
        try {
            db.Transaction(s=>{
                int id=job.Id;
                if(s.Execute("UPDATE head SET seq=? WHERE id=1 AND seq=?",id,id-1)!=1)
                    throw new InvalidOperationException("stale");
                s.Execute("INSERT INTO receipts VALUES(?,?)",id,payload);
                if(job.Fault=="throw")throw new InvalidDataException("abort");
                if(job.Fault=="interrupt") Environment.Exit(71);
                if(job.Delay>0)Thread.Sleep(job.Delay);
                s.Execute("INSERT INTO events VALUES(?,?)",id,job.Fault=="fk"?-1:id);
                s.Execute("UPDATE progress SET n=n+1 WHERE id=1");
            });
            if(job.Fault=="after") Environment.Exit(72);
            return new Reply(job.Id,Now(),Ms(db.commitTicks-before),null);
        }catch(Exception error){return new Reply(job.Id,Now(),0,error);}
    }
    static void Verify(string path, int n)
    {
        using var db=Open(path);
        Check((long)db.Scalar("SELECT seq FROM head")==n && (long)db.Scalar("SELECT n FROM progress")==n,"state");
        Check((long)db.Scalar("SELECT count(*) FROM receipts")==n && (long)db.Scalar("SELECT count(*) FROM events")==n,"counts");
        Check((long)db.Scalar("SELECT count(*) FROM receipts r JOIN events e ON r.id=e.id WHERE r.id=e.receipt AND r.id BETWEEN 1 AND ? AND r.body=?",n,payload)==n,"ledger");
    }
    // Single owner, bounded input, completion returned only after the transaction exits.
    sealed class Worker : IDisposable
    {
        readonly BlockingCollection<Job> input=new(8);
        readonly BlockingCollection<Reply> output=new();
        readonly Thread thread;
        public Worker(string path)
        {
            using var ready=new ManualResetEventSlim();
            thread=new Thread(()=>{
                using var db=Open(path);
                ready.Set();
                foreach(var job in input.GetConsumingEnumerable())output.Add(Apply(db,job));
            });
            thread.Start();
            ready.Wait();
        }
        public bool Post(Job value)=>input.TryAdd(value);
        public bool Poll(out Reply reply)=>output.TryTake(out reply);
        public Reply Receive()=>output.TryTake(out var value,30000)?value:throw new TimeoutException();
        public void Drain(){input.CompleteAdding();thread.Join();}
        public void Dispose(){Drain();input.Dispose();output.Dispose();}
    }
    static void Safety(string path)
    {
        Init(path);
        using(var worker=new Worker(path)){
            foreach(var fault in new[]{"throw","fk"}){
                Check(worker.Post(new Job(1,fault)),"enqueue");
                var error=worker.Receive().Error;
                Check(fault=="throw"?error is InvalidDataException:error is SqlException sql && (sql.resultCode&255)==19,"rollback "+fault);
                Verify(path,0);
            }
            using(var blocker=Open(path)){
                blocker.Transaction(s=>{
                    Check(worker.Post(new Job(1)),"busy enqueue");
                    Check(worker.Receive().Error is SqlException busy && (busy.resultCode&255)==5,"busy");
                });
            }
            Verify(path,0);
            for(int i=1;i<=8;i++)Check(worker.Post(new Job(i)),"enqueue");
            worker.Drain();
            for(int i=1;i<=8;i++){
                var result=worker.Receive();
                Check(result.Id==i && result.Error==null,"ordered completion");
            }
        }
        Verify(path,8);
        foreach(string fault in new[]{"interrupt","after"}){
            using var child=Process.Start(new ProcessStartInfo(Environment.ProcessPath){ArgumentList={path,fault},UseShellExecute=false,CreateNoWindow=true});
            child.WaitForExit();
            Check(child.ExitCode==(fault=="interrupt"?71:72),"child exit");
            Verify(path,fault=="interrupt"?8:9);
        }
        using(var worker=new Worker(path)){
            Check(worker.Post(new Job(9)) && worker.Receive().Error?.Message=="stale","duplicate");
        }
        Verify(path,9);
        Console.WriteLine("PASS rollback, deferred FK, busy, FIFO, drain, interrupt, durable before acknowledgement, duplicate");
    }
    static void Measure(string path,bool background,int round,StreamWriter csv)
    {
        Init(path);
        using var worker=background?new Worker(path):null;
        using var db=background?null:Open(path);
        for(int id=1;id<=33;id++){
            var job=new Job(id,"",id>29?50:0);
            long start=Now();
            Reply result;
            long returned;
            if(background){
                Check(worker.Post(job),"full");
                returned=Now();
                result=worker.Receive(); // harness barrier only, one outstanding request
            }else{
                result=Apply(db,job);
                returned=Now();
            }
            long observed=Now();
            if(result.Error!=null)throw result.Error;
            Check(result.Id==id,"completion");
            if(id>1)csv.WriteLine($"{round},{background},{id},{job.Delay},{Ms(returned-start):F6},{Ms(result.Done-start):F6},{Ms(observed-start):F6},{result.Commit:F6}");
        }
        worker?.Drain();
        Verify(path,33);
    }
    // Synthetic 60 Hz update loop, publish only after successful completion.
    static void Frames(string path,bool background,StreamWriter log)
    {
        Init(path);
        using var worker=background?new Worker(path):null;
        using var db=background?null:Open(path);
        int published=0;
        long last=Now();
        for(int i=1;i<=10;i++){
            var job=new Job(i,"",50);
            int updates=0;
            long start=Now();
            double worst=0;
            Reply reply=null;
            if(background)Check(worker.Post(job),"full");
            else reply=Apply(db,job);
            while(true){
                long now=Now();
                if(Ms(now-start)>30000)throw new TimeoutException();
                if(Ms(now-last)<1000.0/60){Thread.SpinWait(100);continue;}
                worst=Math.Max(worst,Ms(now-last));
                last=now;
                if(background && !worker.Poll(out reply)){
                    Check(published==i-1,"early publish");
                    updates++;
                    continue;
                }
                if(reply.Error!=null)throw reply.Error;
                Check(reply.Id==published+1,"sequence");
                published=reply.Id;
                log.WriteLine($"{background},{i},{updates},{worst:F4},{Ms(Now()-start):F4}");
                break;
            }
        }
        worker?.Drain();
        Verify(path,10);
    }
    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        if(args.Length==2){
            using var worker=new Worker(args[0]);
            worker.Post(new Job(9,args[1]));
            worker.Receive();
            throw new Exception("interruption failed");
        }
        string dir=Directory.CreateTempSubdirectory("OathxAsync-").FullName;
        Console.WriteLine(dir);
        Safety(Path.Combine(dir,"safety.db"));
        using var csv=File.CreateText(Path.Combine(dir,"samples.csv"));
        csv.WriteLine("round,worker,id,delayMs,returnMs,doneMs,observedMs,commitMs");
        using var frames=File.CreateText(Path.Combine(dir,"frames.csv"));
        frames.WriteLine("worker,id,updatesBeforeAck,worstIntervalMs,publishedMs");
        foreach(bool bg in new[]{false,true})Frames(Path.Combine(dir,"frame"+bg+".db"),bg,frames);
        int round=0;
        foreach(bool worker in new[]{false,true,true,false}){
            round++;
            Measure(Path.Combine(dir,round+".db"),worker,round,csv);
            Console.WriteLine("PASS round "+round);
        }
    }
}
