using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

var file=Path.GetFullPath(args[0]);
if(!file.StartsWith(@"D:\mwasync23a\A") || !file.EndsWith(@"\Managed\Assembly-CSharp.dll")) throw new Exception(file);
var resolver=new DefaultAssemblyResolver();
resolver.AddSearchDirectory(Path.GetDirectoryName(file));
using var asm=AssemblyDefinition.ReadAssembly(file,new ReaderParameters { InMemory=true, AssemblyResolver=resolver });
var mod=asm.MainModule;
var trace=mod.GetType("StartupTrace");
var log=trace.Methods.Single(x=>x.Name=="Read");
int n=0;
using var w=new StreamWriter(args[1]);
w.WriteLine("site\ttable\tmethod");
foreach(var method in mod.GetTypes().SelectMany(t=>t.Methods).Where(m=>m.HasBody).ToArray())
{
    foreach(var op in method.Body.Instructions)
    {
        if(op.Operand is not FieldReference field || field.DeclaringType.FullName!="Config.Excel")continue;
        if(op.OpCode==OpCodes.Stsfld)continue;
        if(op.OpCode!=OpCodes.Ldsfld)throw new Exception(op.ToString());
        var getter=new MethodDefinition("Fetch"+n,MethodAttributes.Static|MethodAttributes.Assembly,field.FieldType);
        trace.Methods.Add(getter);
        var il=getter.Body.GetILProcessor();
        il.Emit(OpCodes.Ldc_I4,n);
        il.Emit(OpCodes.Call,log);
        il.Emit(OpCodes.Ldsfld,field);
        il.Emit(OpCodes.Ret);
        w.WriteLine($"{n}\t{field.Name}\t{method.FullName}");
        op.OpCode=OpCodes.Call;
        op.Operand=getter;
        n++;
    }
}
if(n<100)throw new Exception("Missing sites");
Console.WriteLine(n);
asm.Write(file+".tmp");
File.Move(file+".tmp",file,true);
