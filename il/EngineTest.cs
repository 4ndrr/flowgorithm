using Mono.Cecil;
using Mono.Cecil.Cil;
static class EngineTest {
 public static void Build(ModuleDefinition m, string output){
    var main=m.EntryPoint;
    Console.WriteLine(main);
    main.Body=new MethodBody(main){InitLocals=true};
    var il=main.Body.GetILProcessor();
    MethodDefinition fn(string type, string name, int count=0)=>m.GetType(type).Methods.Single(x=>x.Name==name && x.Parameters.Count==count);
    FieldDefinition field(string type,string name)=>m.GetType(type).Fields.Single(x=>x.Name==name);
    var con=new TypeReference("System","Console",m,AssemblyNameReference.Parse("System.Console, Version=8.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a"));
    m.AssemblyReferences.Add((AssemblyNameReference)con.Scope);
    void print(TypeReference type){
      var w=new MethodReference("WriteLine",m.TypeSystem.Void,con);
      w.Parameters.Add(new ParameterDefinition(type));
      il.Emit(OpCodes.Call,w);
    }
    void say(string s){il.Emit(OpCodes.Ldstr,s);print(m.TypeSystem.String);}
    var program=new VariableDefinition(m.GetType("Stm/Program"));main.Body.Variables.Add(program);
    var n=new VariableDefinition(m.TypeSystem.Int32);main.Body.Variables.Add(n);
    const string P="Stm/Program";
    void file(string name,string path){
        say(name+" "+path);il.Emit(OpCodes.Ldloc,program);
        il.Emit(OpCodes.Ldstr,path);il.Emit(OpCodes.Callvirt,fn(P,name,1));
        il.Emit(OpCodes.Dup);il.Emit(OpCodes.Ldfld,field("Stm/OpenSaveResult","Success"));print(m.TypeSystem.Boolean);
        il.Emit(OpCodes.Ldfld,field("Stm/OpenSaveResult","ErrorText"));print(m.TypeSystem.String);
    }
    void create(){
      il.Emit(OpCodes.Call,fn("Flowgorithm.Main","Setup"));
      il.Emit(OpCodes.Call,fn("Flowgorithm.Main","get_Program"));
      il.Emit(OpCodes.Stloc,program);
    }
    create();
    LoadBench.Emit(m, main, program, say, print);
    file("Open","Somtest.fprg");
    FeatureBench.Emit(m, main, program, say, print);
    ScrollBench.Emit(m, main, program, say, print);
    file("Save","Roundtrip.fprg");
    create();file("Open","Roundtrip.fprg");
    say("ExecuteStatement");il.Emit(OpCodes.Ldc_I4,1000000);il.Emit(OpCodes.Stloc,n);
    var loop=il.Create(OpCodes.Ldloc,program);
    var done=il.Create(OpCodes.Nop);
    il.Append(loop);il.Emit(OpCodes.Callvirt,fn(P,"ExecuteStatement"));
    il.Emit(OpCodes.Ldfld,field(P+"/ExecuteResult","Status"));il.Emit(OpCodes.Callvirt,fn("Exp/Status/Data","get_IsError"));il.Emit(OpCodes.Brtrue,done);
    il.Emit(OpCodes.Ldloc,program);il.Emit(OpCodes.Callvirt,fn(P,"get_IsEnded"));il.Emit(OpCodes.Brtrue,done);
    il.Emit(OpCodes.Ldloc,n);il.Emit(OpCodes.Ldc_I4_1);il.Emit(OpCodes.Sub);il.Emit(OpCodes.Dup);il.Emit(OpCodes.Stloc,n);il.Emit(OpCodes.Brtrue,loop);
    il.Append(done);
    say("Ended");il.Emit(OpCodes.Ldloc,program);il.Emit(OpCodes.Callvirt,fn(P,"get_IsEnded"));print(m.TypeSystem.Boolean);
    say("Output");il.Emit(OpCodes.Ldloc,program);il.Emit(OpCodes.Callvirt,fn(P,"get_Output"));
    il.Emit(OpCodes.Callvirt,fn("Exp/Stream","Dequeue"));il.Emit(OpCodes.Ldfld,field("Exp/Stream/Item","Text"));print(m.TypeSystem.String);
    // Separate test copy. Run the exact managed filename validator without a window.
    using var forms=ModuleDefinition.ReadModule("obj/fixed/System.Windows.Forms.dll");
    MethodReference formMethod(string cls,string name) => m.ImportReference(forms.GetType("System.Windows.Forms."+cls).Methods.Single(x=>x.Name==name));
    var ctor=formMethod("OpenFileDialog",".ctor");
    var files=new VariableDefinition(new ArrayType(m.TypeSystem.String));main.Body.Variables.Add(files);
    il.Emit(OpCodes.Ldc_I4_1);il.Emit(OpCodes.Newarr,m.TypeSystem.String);il.Emit(OpCodes.Stloc,files);
    il.Emit(OpCodes.Ldloc,files);il.Emit(OpCodes.Ldc_I4_0);il.Emit(OpCodes.Ldstr,@"C:\daisy\Somtest");il.Emit(OpCodes.Stelem_Ref);
    say("ProcessFileNames");
    il.Emit(OpCodes.Newobj,ctor);
    il.Emit(OpCodes.Dup);il.Emit(OpCodes.Ldstr,"fprg");il.Emit(OpCodes.Callvirt,formMethod("FileDialog","set_DefaultExt"));
    il.Emit(OpCodes.Dup);il.Emit(OpCodes.Ldstr,"Flowgorithm (*.fprg)|*.fprg");il.Emit(OpCodes.Callvirt,formMethod("FileDialog","set_Filter"));
    il.Emit(OpCodes.Ldloc,files);il.Emit(OpCodes.Call,formMethod("FileDialog","ProcessFileNames"));print(m.TypeSystem.Boolean);
    il.Emit(OpCodes.Ldloc,files);il.Emit(OpCodes.Ldc_I4_0);il.Emit(OpCodes.Ldelem_Ref);print(m.TypeSystem.String);
    // A filename without an extension under a dotted Windows directory must
    // retain the directory and filename when WinForms appends .fprg.
    say("ProcessDottedSaveName");
    il.Emit(OpCodes.Ldloc,files);il.Emit(OpCodes.Ldc_I4_0);il.Emit(OpCodes.Ldstr,@"C:\daisy\Folder.with.dot\New file");il.Emit(OpCodes.Stelem_Ref);
    il.Emit(OpCodes.Newobj,formMethod("SaveFileDialog",".ctor"));
    il.Emit(OpCodes.Dup);il.Emit(OpCodes.Ldstr,"fprg");il.Emit(OpCodes.Callvirt,formMethod("FileDialog","set_DefaultExt"));
    il.Emit(OpCodes.Dup);il.Emit(OpCodes.Ldstr,"Flowgorithm (*.fprg)|*.fprg");il.Emit(OpCodes.Callvirt,formMethod("FileDialog","set_Filter"));
    il.Emit(OpCodes.Dup);il.Emit(OpCodes.Ldc_I4_0);il.Emit(OpCodes.Callvirt,formMethod("FileDialog","set_CheckPathExists"));
    il.Emit(OpCodes.Ldloc,files);il.Emit(OpCodes.Call,formMethod("FileDialog","ProcessFileNames"));print(m.TypeSystem.Boolean);
    il.Emit(OpCodes.Ldloc,files);il.Emit(OpCodes.Ldc_I4_0);il.Emit(OpCodes.Ldelem_Ref);print(m.TypeSystem.String);
    // No Cocoa panel in the test. The test-specific user32 object supplies
    // file selections to the Win32 path that the unmodified editor uses.
    foreach(var cls in new[]{"OpenFileDialog","SaveFileDialog"}){
       say(cls);
       var run=formMethod("FileDialog","RunDialogOld");
       var hwnd=new VariableDefinition(run.Parameters[0].ParameterType);
       main.Body.Variables.Add(hwnd);
       il.Emit(OpCodes.Newobj,formMethod(cls,".ctor"));
       il.Emit(OpCodes.Dup);il.Emit(OpCodes.Ldstr,"fprg");il.Emit(OpCodes.Callvirt,formMethod("FileDialog","set_DefaultExt"));
       il.Emit(OpCodes.Dup);il.Emit(OpCodes.Ldstr,"Flowgorithm (*.fprg)|*.fprg");il.Emit(OpCodes.Callvirt,formMethod("FileDialog","set_Filter"));
       il.Emit(OpCodes.Dup);il.Emit(OpCodes.Ldloc,hwnd);il.Emit(OpCodes.Call,run);print(m.TypeSystem.Boolean);
       il.Emit(OpCodes.Callvirt,formMethod("FileDialog","get_FileName"));print(m.TypeSystem.String);
    }
    say("Diagram");
    using var drawing=ModuleDefinition.ReadModule("obj/fixed/System.Drawing.Common.dll");
    var save=m.ImportReference(drawing.GetType("System.Drawing.Image").Methods.Single(x=>x.Name=="Save" && x.Parameters.Count==2 && x.Parameters[0].ParameterType.Name=="String" && x.Parameters[1].ParameterType.Name=="ImageFormat"));
    var png=m.ImportReference(drawing.GetType("System.Drawing.Imaging.ImageFormat").Methods.Single(x=>x.Name=="get_Png"));
    var environment=new TypeReference("System","Environment",m,m.TypeSystem.CoreLibrary);
    var getEnv=new MethodReference("GetEnvironmentVariable",m.TypeSystem.String,environment);
    getEnv.Parameters.Add(new ParameterDefinition(m.TypeSystem.String));
    var fullImage=il.Create(OpCodes.Nop);
    var finish=il.Create(OpCodes.Nop);
    il.Emit(OpCodes.Ldstr,"FLOW_STRESS_VIEWPORT");
    il.Emit(OpCodes.Call,getEnv);
    il.Emit(OpCodes.Brfalse,fullImage);
    var height=new VariableDefinition(m.TypeSystem.Int32);
    main.Body.Variables.Add(height);
    const string page="Flowchart/Page";
    foreach(var position in new[]{"top","middle","bottom","return"}){
      say("Viewport "+position);
      il.Emit(OpCodes.Ldloc,program);
      il.Emit(OpCodes.Ldc_I4_0);
      if(position=="middle" || position=="bottom"){
        il.Emit(OpCodes.Ldloc,height);
        il.Emit(OpCodes.Ldc_I4,800);
        il.Emit(OpCodes.Sub);
        if(position=="middle"){il.Emit(OpCodes.Ldc_I4_2);il.Emit(OpCodes.Div);}
      } else il.Emit(OpCodes.Ldc_I4_0);
      il.Emit(OpCodes.Ldc_I4,1000);
      il.Emit(OpCodes.Ldc_I4,800);
      il.Emit(OpCodes.Callvirt,fn(page,"SetWindow",4));il.Emit(OpCodes.Pop);
      il.Emit(OpCodes.Ldloc,program);
      il.Emit(OpCodes.Callvirt,fn(page,"get_Image"));
      il.Emit(OpCodes.Ldstr,position+".png");il.Emit(OpCodes.Call,png);il.Emit(OpCodes.Callvirt,save);
      if(position=="top"){
        say("Chart height");
        il.Emit(OpCodes.Ldloc,program);il.Emit(OpCodes.Callvirt,fn(page,"get_TotalHeight"));
        il.Emit(OpCodes.Dup);il.Emit(OpCodes.Stloc,height);print(m.TypeSystem.Int32);
      }
    }
    il.Emit(OpCodes.Br,finish);
    il.Append(fullImage);
    il.Emit(OpCodes.Ldloc,program);
    il.Emit(OpCodes.Callvirt,fn("Flowchart/Page","Create"));
    il.Emit(OpCodes.Ldstr,"Somtest.png");il.Emit(OpCodes.Call,png);il.Emit(OpCodes.Callvirt,save);
    il.Append(finish);
    if(main.ReturnType.Name!="Void")il.Emit(OpCodes.Ldc_I4_0);
    il.Emit(OpCodes.Ret);m.Write(output);
 }
}
