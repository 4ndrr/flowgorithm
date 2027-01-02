using Mono.Cecil;
using Mono.Cecil.Cil;
static class Fix {
 public static void ApplyFlowgorithm(ModuleDefinition m, string path) {
  // The XML lexer turns Peek() == -1 into NUL. Culture-sensitive prefix
  // matching ignores this character, so a final ">" with no trailing
  // newline can cause an infinite read loop at end-of-file.
  // XML punctuation is literal ASCII; match the prefix ordinally.
  var lookup=m.GetType("SimpleXML.FileReader/TokenLookupList");
  var count=lookup.Methods.Single(x=>x.Name=="CountThatStartWith");
  var startsWith=count.Body.Instructions.Single(i=>i.Operand is MethodReference {
      Name:"StartsWith", DeclaringType.Name:"String", Parameters.Count:2
  });
  if(startsWith.Previous.OpCode!=OpCodes.Ldc_I4_3)
      throw new InvalidDataException("Unexpected XML token matching implementation.");
  startsWith.Previous.OpCode=OpCodes.Ldc_I4_5; // StringComparison.OrdinalIgnoreCase
  // The original redraw calls Page.Image twice; each call updates the chart.
  // Reuse the image obtained by the null check for the PictureBox refresh.
  var redraw=m.GetType("Flowgorithm.EditorForm").Methods.Single(x=>x.Name=="redraw");
  var reads=redraw.Body.Instructions.Where(i=>i.Operand is MethodReference {
      Name:"get_Image", DeclaringType.FullName:"Flowchart/Page"
  }).ToArray();
  if(reads.Length!=2 || reads[1].Previous.Operand is not MethodReference {Name:"get_Program"})
      throw new InvalidDataException("Unexpected chart redraw implementation.");
  var buffer=new VariableDefinition(((MethodReference)reads[0].Operand).ReturnType);
  redraw.Body.Variables.Add(buffer);
  redraw.Body.InitLocals=true;
  var redrawIL=redraw.Body.GetILProcessor();
  redrawIL.InsertAfter(reads[0],redrawIL.Create(OpCodes.Stloc,buffer));
  redrawIL.InsertAfter(reads[0].Next,redrawIL.Create(OpCodes.Ldloc,buffer));
  reads[1].Previous.OpCode=OpCodes.Nop; reads[1].Previous.Operand=null;
  reads[1].OpCode=OpCodes.Ldloc; reads[1].Operand=buffer;
  LoadMemoryPatch.Apply(m, path);
  XmlSave.Apply(m);
  ScrollPatch.Apply(m);
  TrackpadPatch.Apply(m, path);
  FinderOpen.Apply(m, path);
  NativeMenuPatch.Apply(m, path);
  ExecutionSlices.Apply(m);
  NativePrintPatch.Apply(m, path);
  m.Write(path+".patched");
  File.Move(path+".patched",path,true);
 }
 public static void Apply(ModuleDefinition m, string path) {
  // NativeAOT Module.FullyQualifiedName is "<Unknown>". Use the existing netfix
  // assembly location that points at the original executable with its version resource.
  var app=m.GetType("System.Windows.Forms.Application");
  var code=app.Methods.Single(x=>x.Name=="GetAppFileVersionInfo").Body.Instructions;
  var loc=code.Single(i=>i.Operand is MethodReference r && r.Name=="get_Location" && r.DeclaringType.Name=="AssemblyCompat");
  var fq=code.Single(i=>i.Operand is MethodReference r && r.Name=="get_FullyQualifiedName");
  if(fq.Previous.Operand is not MethodReference {Name:"get_Module"}) throw new InvalidDataException();
  fq.Previous.Operand=loc.Previous.Operand;
  fq.OpCode=loc.OpCode; fq.Operand=loc.Operand;
  // netfix replaced the Span overload by the Windows-path string overload.
  // Obtain the extension with PathCompat first, then convert it to a span.
  // The host Path.GetExtension(span) treats a Windows backslash as part of a
  // filename, so a period in a directory could truncate a selected save path.
  var process=m.GetType("System.Windows.Forms.FileDialog").Methods.Single(x=>x.Name=="ProcessFileNames");
  var ext=process.Body.Instructions.Single(i=>i.Operand is MethodReference { Name:"GetExtension", DeclaringType.Name:"PathCompat" });
  if(ext.Previous.Operand is not MethodReference {Name:"AsSpan"} span) throw new InvalidDataException();
  ext.Previous.Operand=ext.Operand;
  ext.Operand=span;
  // Log the original exception before WinForms creates any diagnostic UI.
  var ctx=app.NestedTypes.Single(t=>t.Name=="ThreadContext");
  var method=ctx.Methods.Single(x=>x.Name=="OnThreadException");
  var il=method.Body.GetILProcessor();
  var first=method.Body.Instructions.First();
  var writer=new TypeReference("System.IO","TextWriter",m,m.TypeSystem.CoreLibrary);
  var consoleRef=m.AssemblyReferences.FirstOrDefault(x=>x.Name=="System.Console");
  if(consoleRef==null){
   consoleRef=AssemblyNameReference.Parse("System.Console, Version=8.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a");
   m.AssemblyReferences.Add(consoleRef);
  }
  var console=new TypeReference("System","Console",m,consoleRef);
  var error=new MethodReference("get_Error",writer,console);
  var write=new MethodReference("WriteLine",m.TypeSystem.Void,writer){HasThis=true};
  write.Parameters.Add(new ParameterDefinition(m.TypeSystem.Object));
  var end=il.Create(OpCodes.Leave,first);
  var start=il.Create(OpCodes.Call,error);
  var handle=il.Create(OpCodes.Pop);
  foreach(var i in new[]{start,il.Create(OpCodes.Ldarg_1),il.Create(OpCodes.Callvirt,write),end,handle,il.Create(OpCodes.Leave,first)}) il.InsertBefore(first,i);
  method.Body.ExceptionHandlers.Insert(0,new ExceptionHandler(ExceptionHandlerType.Catch){
   TryStart=start,TryEnd=handle,HandlerStart=handle,HandlerEnd=first,CatchType=method.Parameters[0].ParameterType});
  m.Write(path+".patched");
  File.Move(path+".patched",path,true);
 }
}
