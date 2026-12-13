using Oathx.Battle;
using Oathx.Battle.Maths;
var actor=new XActor(1,1); var one=f64.One; var log=new List<int>();var ended=0;
var skill=new ActorSkill{skillId=1,ownerActorId=1,level=1,isEnabled=true,timeline=new SkillTimeline(one,new[]{new SkillFrameEvent(f64.Zero,SkillEventKind.Effect,1),new SkillFrameEvent(one/2,SkillEventKind.Hit,2),new SkillFrameEvent(one,SkillEventKind.WarningEnd,3)})};actor.AddSkill(skill);
actor.skillStarted+=x=>log.Add(0);actor.skillEvent+=(id,e)=>log.Add(e.dataId);actor.skillEnded+=(id,c)=>ended++;
if(!actor.TryStartSkill(1,one,out var run)||!log.SequenceEqual(new[]{0,1}))throw new Exception("zero order");actor.Update(one);if(!log.SequenceEqual(new[]{0,1,2,3})||ended!=1)throw new Exception("cross frame");actor.Update(one);if(log.Count!=4)throw new Exception("repeat");
actor.TryStartSkill(1,one*2,out var fast);actor.Update(one/2);if(actor.currentSkillExecution!=null||ended!=2||fast.executionId<=run.executionId)throw new Exception("speed identity");
actor.TryStartSkill(1,one,out _);actor.InterruptSkill();var count=log.Count;actor.Update(one);if(log.Count!=count||ended!=3)throw new Exception("cancel");
actor.skillEvent+=(id,e)=>{if(e.dataId==2)actor.InterruptSkill();};actor.TryStartSkill(1,one,out _);actor.Update(one);if(log.Last()!=2||ended!=4)throw new Exception("reentrant cancel");
Console.WriteLine("PASS zero-time ordering, crossed events, no repeats, speed, identities, cancellation, callback cancellation");


var second=new XActor(2,1);if(second.StartSkillExecution(skill,one,out _))throw new Exception("foreign ownership");
var zero=new ActorSkill{skillId=2,ownerActorId=2,level=1,isEnabled=true,timeline=new SkillTimeline(f64.Zero,new[]{new SkillFrameEvent(f64.Zero,SkillEventKind.Sound,4)})};second.AddSkill(zero);var zeroEvents=0;var zeroEnds=0;second.skillEvent+=(id,e)=>zeroEvents++;second.skillEnded+=(id,c)=>zeroEnds++;second.TryStartSkill(2,one,out _);if(zeroEvents!=1||zeroEnds!=1||second.currentSkillExecution!=null)throw new Exception("zero duration");
var third=new XActor(3,1);var original=new[]{new SkillFrameEvent(one,SkillEventKind.Hit,5)};var seq=new SkillTimeline(one,original);original[0]=new SkillFrameEvent(f64.Zero,SkillEventKind.Sound,9);if(seq.events[0].dataId!=5)throw new Exception("timeline alias");
var three=new ActorSkill{skillId=3,ownerActorId=3,level=1,isEnabled=true,timeline=seq};third.AddSkill(three);var starts=0;var hits=0;third.skillStarted+=execution=>{if(++starts==1){third.InterruptSkill();third.TryStartSkill(3,one,out _);}};third.skillEvent+=(id,e)=>hits++;third.TryStartSkill(3,one,out _);if(third.currentSkillExecution.executionId!=2||hits!=0)throw new Exception("start reentry");third.Update(one);if(hits!=1)throw new Exception("replacement executes once");
Console.WriteLine("PASS ownership, zero-duration completion, immutable copy, cancel-and-restart during started");
