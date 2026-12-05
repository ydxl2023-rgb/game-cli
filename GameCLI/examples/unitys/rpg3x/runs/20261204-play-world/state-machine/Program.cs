using System;
using Oathx.Core;
enum S{A,B,C}
class Program{
static void Check(bool v){if(!v)throw new Exception("state assertion");}
static void Main(){var m=new XActionStateMachine();int updates=0;int leaves=0;m.AddState(S.A,null,d=>updates++,()=>leaves++);m.AddState(S.B,null);Check(m.SetState(S.A));Check(m.IsCurrent(S.A));Check(!m.SetState(S.A));m.UpdateMachine(.1f);Check(updates==1);var a=m.GetCurrentState();Check(m.PushState(S.B));Check(!m.PushState(S.A));m.PopState();Check(m.IsCurrent(S.A));m.PopState();Check(leaves==1&&!a.enterFlag&&m.GetCurrentState()==null);m.PopState();Check(!m.ClearOrBlockState(null));m.AddState(S.C,()=>m.SetState(S.B));m.SetState(S.C);Check(m.IsCurrent(S.B)&&m.GetCurrentState().enterFlag);m.UpdateMachine(.1f);m.ClearOrBlockState(null);m.SetState(S.A);m.PushState(S.B);Check(m.ClearOrBlockState(S.A));Check(m.IsCurrent(S.A));Console.WriteLine("PASS: Add/Set/enum value equality/Update/Push/Pop/empty Pop/clear flags/retained state/reentrant Enter");}}
