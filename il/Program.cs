using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Text.RegularExpressions;
var res=new DefaultAssemblyResolver(); res.AddSearchDirectory(Path.GetDirectoryName(args[0]));
if (args[1]=="--fix" || args[1]=="--engine") foreach(var dir in File.ReadLines(Path.GetDirectoryName(args[0])+".refs").Select(Path.GetDirectoryName).Distinct())res.AddSearchDirectory(dir);
var m=ModuleDefinition.ReadModule(args[0],new ReaderParameters{AssemblyResolver=res});
if(args[1]=="--engine"){EngineTest.Build(m,args[2]);return;}
if(args[1]=="--scan"){
foreach(var t in m.GetTypes()) foreach(var a in t.Methods.Where(x=>x.HasBody))
 foreach(var i in a.Body.Instructions.Where(x=>x.Operand is MethodReference r && r.DeclaringType.Name=="PathCompat"))
 if(i.Previous?.Operand is MethodReference pm && pm.ReturnType.Name!="String") Console.WriteLine($"{a.Name} {i.Previous} {i}");
return;
}
if(args[1]=="--fix"){ Fix.Apply(m,args[0]); return; }
if(args[1]=="--flow-fix"){ Fix.ApplyFlowgorithm(m,args[0]); return; }
if(args[1]=="--image-fix"){ ImageMemoryPressure.Apply(m,args[0]); return; }
Console.WriteLine(m.Assembly.Name);
foreach(var t in m.GetTypes().Where(t=>Regex.IsMatch(t.FullName,args[1]))){
 Console.WriteLine($"{t.FullName} pack={t.PackingSize} {t.ClassSize}");
 foreach(var f in t.Fields.Where(f=>f.HasConstant && args.Length>3)) Console.WriteLine($"{f.Name}={f.Constant}");
 foreach(var a in t.Methods.Where(a=>Regex.IsMatch(a.Name,args[2]) && a.HasBody)){
 Console.WriteLine(a);
 foreach(var i in a.Body.Instructions)Console.WriteLine(i);
 }}
