using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;
class Program
{
 static int checks;
 static void Check(bool value,string label) { if(!value)throw new Exception(label); checks++; Console.WriteLine("PASS "+label); }
 static HomeLogicWorld Create(){var walk=new bool[64*64];Array.Fill(walk,true);return new HomeLogicWorld(new GridMap(64,64,f64.One,F64Vector3D.Zero,walk,new f64[walk.Length],f64.One,true),1,1,1,F64Vector3D.FromFloat(10.5f,0,10.5f),f64.FromInt(4),f64.Ratio(1,30));}
 static void Throws(Action action,string label){try{action();}catch(InvalidOperationException){Check(true,label);return;}throw new Exception(label);}
 static string Replay(){using var w=Create();var frames=new List<FightFrame>();w.frameProduced+=frames.Add;Throws(()=>w.Update(w.deltaTime),"step before start rejected");w.Start();Check(frames.Count==2&&frames[0].tick==0&&frames[1].tick==1,"startup emits ordered initial and spawn pose");Throws(w.Start,"double start rejected");var nav=(PathfinderService)typeof(HomeLogicWorld).GetField("navigation",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(w);int searches=nav.totalSearches;w.SetMoveDirection(F64Vector3D.FromFloat(1,0,0));for(int i=0;i<30;i++)w.Update(w.deltaTime);Check(nav.totalSearches==searches,"manual movement does not search");Check(w.position.X>f64.FromInt(14),"manual position advances");w.StopMove();w.Update(w.deltaTime);var stopped=w.position;for(int i=0;i<3;i++)w.Update(w.deltaTime);Check(w.position.Equals(stopped),"release stops without grid finish");long tick=w.currentTick;bool rejected=false;try{w.Update(f64.One);}catch(ArgumentException){rejected=true;}Check(rejected&&w.currentTick==tick&&w.position.Equals(stopped),"invalid dt leaves tick and position unchanged");Check(w.RequestMove(F64Vector3D.FromFloat(30.5f,0,30.5f)),"click route accepted");w.Update(w.deltaTime);w.actor.SetInput(new AIMaster(w.actor));stopped=w.position;w.Update(w.deltaTime);Check(w.position.Equals(stopped),"input replacement stops prior route");string result=string.Join(";",frames.Select(f=>f.tick+":"+string.Join(",",f.commands.Select(c=>c.op+"/"+c.actorId+"/"+c.x.Raw+"/"+c.z.Raw))));w.Dispose();Check(frames.Last().commands.Any(c=>c.op==RenderOp.Despawn),"dispose emits despawn");int count=frames.Count;w.Dispose();Check(frames.Count==count,"dispose idempotent");Throws(()=>w.Update(w.deltaTime),"disposed update rejected");Check(frames.Select((f,i)=>f.tick==i).All(v=>v),"all output ticks contiguous");return result;}
 static void Main(){Check(Replay()==Replay(),"identical inputs reproduce command stream");var commands=new[]{RenderCommand.CreateLocomotion(1,f64.One)};var frame=new FightFrame(1,0,commands);commands[0]=RenderCommand.CreatePose(2,F64Vector3D.Zero,F64Vector3D.Zero);Check(frame.commands[0].actorId==1&&frame.commands[0].op==RenderOp.Locomotion,"FightFrame copies caller array");Console.WriteLine("PASS ALL "+checks);}
}

