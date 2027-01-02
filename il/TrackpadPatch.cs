using Mono.Cecil;
using Mono.Cecil.Cil;

// Private Win32-style messages from DAISY's Cocoa event pump.
static class TrackpadPatch
{
    public static void Apply(ModuleDefinition module, string path)
    {
        var ts = module.TypeSystem;
        var editor = module.GetType("Flowgorithm.EditorForm");
        var page = module.GetType("Flowchart/Page");
        var main = module.GetType("Flowgorithm.Main");
        var gui = module.GetType("Flowgorithm.GUI");
        MethodDefinition Method(TypeDefinition type, string name, int count) => type.Methods.Single(method => method.Name == name && method.Parameters.Count == count);
        FieldDefinition Field(string name) => editor.Fields.Single(field => field.Name == name);
        var directory = Path.GetDirectoryName(path)!;
        using var forms = ModuleDefinition.ReadModule(Path.Combine(directory,"System.Windows.Forms.dll"));
        using var primitives = ModuleDefinition.ReadModule(Path.Combine(directory,"System.Windows.Forms.Primitives.dll"));
        var control = forms.GetType("System.Windows.Forms.Control");
        var bounds = module.ImportReference(Method(control,"get_Bounds",0));
        var containsFocus = module.ImportReference(Method(control,"get_ContainsFocus",0));
        var message = primitives.GetType("System.Windows.Forms.Message");
        MethodReference Message(string name, int count) => module.ImportReference(Method(message,name,count));
        var helperPath = Path.Combine(directory,"NativeMenus.dll");
        if (!File.Exists(helperPath)) helperPath = Path.Combine(directory,"..","NativeMenus.dll");
        using var helper = ModuleDefinition.ReadModule(helperPath);
        MethodReference Helper(string name, int count) => module.ImportReference(Method(helper.GetType("TrackpadInput"),name,count));
        var window = Method(page,"get_Window",0);
        var scale = Method(page,"get_Scale",0);
        var program = Method(main,"get_Program",0);
        var update = Method(gui,"UpdateScreenPosition",2);
        var rectangle = window.ReturnType;
        MethodReference Property(TypeReference type,string name) => new MethodReference("get_"+name,ts.Int32,type) { HasThis=true };
        MethodDefinition NewMethod(string name, params TypeReference[] args) {
            var method = new MethodDefinition(name,MethodAttributes.Private | MethodAttributes.HideBySig,ts.Void);
            foreach(var arg in args) method.Parameters.Add(new ParameterDefinition(arg));
            editor.Methods.Add(method); method.Body.InitLocals=true; return method;
        }
        var scroll = NewMethod("DaisyTrackpadScroll",ts.Int64);
        var il = scroll.Body.GetILProcessor(); var rect = new VariableDefinition(rectangle); scroll.Body.Variables.Add(rect);
        il.Emit(OpCodes.Call,program); il.Emit(OpCodes.Callvirt,window); il.Emit(OpCodes.Stloc,rect);
        il.Emit(OpCodes.Ldloca,rect); il.Emit(OpCodes.Call,Property(rectangle,"Left")); il.Emit(OpCodes.Ldarg_1); il.Emit(OpCodes.Conv_I2); il.Emit(OpCodes.Add);
        il.Emit(OpCodes.Ldloca,rect); il.Emit(OpCodes.Call,Property(rectangle,"Top")); il.Emit(OpCodes.Ldarg_1); il.Emit(OpCodes.Ldc_I4,16); il.Emit(OpCodes.Shr); il.Emit(OpCodes.Conv_I2); il.Emit(OpCodes.Sub);
        il.Emit(OpCodes.Call,update); il.Emit(OpCodes.Ret);

        var zoom = NewMethod("DaisyTrackpadZoom",ts.Int32,ts.Int64);
        il=zoom.Body.GetILProcessor();
        var view = new VariableDefinition(bounds.ReturnType); var old = new VariableDefinition(rectangle);
        var oldScale = new VariableDefinition(ts.Int32); var target = new VariableDefinition(ts.Int32);
        var anchor=Helper("Anchor",5); var point=new VariableDefinition(anchor.ReturnType);
        foreach(var variable in new[]{view,old,oldScale,target,point}) zoom.Body.Variables.Add(variable);
        var done=il.Create(OpCodes.Ret); var index=il.Create(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldfld,Field("picFlowchart")); il.Emit(OpCodes.Callvirt,bounds); il.Emit(OpCodes.Stloc,view);
        il.Emit(OpCodes.Ldarg_2); il.Emit(OpCodes.Ldc_I8,-1L); il.Emit(OpCodes.Beq,index);
        il.Emit(OpCodes.Ldloc,view); il.Emit(OpCodes.Ldarg_2); il.Emit(OpCodes.Call,Helper("IsChartPoint",2)); il.Emit(OpCodes.Brfalse,done);
        il.Append(index); il.Emit(OpCodes.Ldfld,Field("fontIndex")); il.Emit(OpCodes.Ldarg_1);
        il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldfld,Field("FontSize")); il.Emit(OpCodes.Ldlen); il.Emit(OpCodes.Conv_I4);
        il.Emit(OpCodes.Call,Helper("ZoomIndex",3)); il.Emit(OpCodes.Stloc,target);
        il.Emit(OpCodes.Ldloc,target); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldfld,Field("fontIndex")); il.Emit(OpCodes.Beq,done);
        il.Emit(OpCodes.Call,program); il.Emit(OpCodes.Callvirt,window); il.Emit(OpCodes.Stloc,old);
        il.Emit(OpCodes.Call,program); il.Emit(OpCodes.Callvirt,scale); il.Emit(OpCodes.Stloc,oldScale);
        il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldloc,target); il.Emit(OpCodes.Call,Method(editor,"zoomTo",1));
        il.Emit(OpCodes.Ldarg_2); il.Emit(OpCodes.Ldc_I8,-1L); il.Emit(OpCodes.Beq,done);
        il.Emit(OpCodes.Ldloc,old); il.Emit(OpCodes.Ldloc,oldScale); il.Emit(OpCodes.Call,program); il.Emit(OpCodes.Callvirt,scale);
        il.Emit(OpCodes.Ldloc,view); il.Emit(OpCodes.Ldarg_2); il.Emit(OpCodes.Call,anchor); il.Emit(OpCodes.Stloc,point);
        il.Emit(OpCodes.Ldloca,point); il.Emit(OpCodes.Call,Property(point.VariableType,"X"));
        il.Emit(OpCodes.Ldloca,point); il.Emit(OpCodes.Call,Property(point.VariableType,"Y")); il.Emit(OpCodes.Call,update); il.Append(done);

        // Publish the chart viewport and zoom table after layout or an ordinary zoom.
        var region = NewMethod("DaisyTrackpadRegion");
        il = region.Body.GetILProcessor();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldfld,Field("picFlowchart"));
        il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldfld,Field("fontIndex"));
        il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldfld,Field("FontSize"));
        il.Emit(OpCodes.Call,Helper("RegisterRegion",4)); il.Emit(OpCodes.Ret);
        foreach (var method in editor.Methods.Where(method => method.Name is "arrangeControls" or "zoomTo" or "Editor_Load"))
        {
            il = method.Body.GetILProcessor();
            foreach (var ret in method.Body.Instructions.Where(instruction => instruction.OpCode == OpCodes.Ret).ToArray())
            {
                ret.OpCode = OpCodes.Ldarg_0;
                var register = il.Create(OpCodes.Call,region);
                il.InsertAfter(ret,register);
                il.InsertAfter(register,il.Create(OpCodes.Ret));
            }
        }

        var proc=Method(editor,"WndProc",1); il=proc.Body.GetILProcessor(); var original=proc.Body.Instructions.First();
        var pointer=new VariableDefinition(ts.IntPtr); proc.Body.Variables.Add(pointer);
        var msg=new VariableDefinition(ts.Int32); proc.Body.Variables.Add(msg);
        var toLong=new MethodReference("ToInt64",ts.Int64,ts.IntPtr){HasThis=true};
        var gesture=il.Create(OpCodes.Ldarg_0); var isZoom=il.Create(OpCodes.Ldarg_0);
        var keyboard=il.Create(OpCodes.Ldc_I8,-1L); var dispatch=il.Create(OpCodes.Call,zoom);
        var finish=il.Create(OpCodes.Ldarg_1); var preview=il.Create(OpCodes.Ldarg_0);
        // Insert into the existing hook before ordinary wheel processing.
        var block = new List<Instruction>();
        void Add(Instruction instruction) => block.Add(instruction);
        void LoadPointer(string getter) { Add(il.Create(OpCodes.Ldarg_1)); Add(il.Create(OpCodes.Call,Message(getter,0))); Add(il.Create(OpCodes.Stloc,pointer)); Add(il.Create(OpCodes.Ldloca,pointer)); Add(il.Create(OpCodes.Call,toLong)); }
        Add(il.Create(OpCodes.Ldarg_1)); Add(il.Create(OpCodes.Call,Message("get_Msg",0))); Add(il.Create(OpCodes.Stloc,msg));
        Add(il.Create(OpCodes.Ldloc,msg)); Add(il.Create(OpCodes.Ldc_I4,0x80e1)); Add(il.Create(OpCodes.Blt,original));
        Add(il.Create(OpCodes.Ldloc,msg)); Add(il.Create(OpCodes.Ldc_I4,0x80e3)); Add(il.Create(OpCodes.Bgt,original));
        Add(il.Create(OpCodes.Ldarg_0)); Add(il.Create(OpCodes.Call,containsFocus));
        var focused=il.Create(OpCodes.Ldloc,msg);
        Add(il.Create(OpCodes.Brtrue,focused));
        Add(il.Create(OpCodes.Ldloc,msg)); Add(il.Create(OpCodes.Ldc_I4,0x80e2)); Add(il.Create(OpCodes.Beq,preview));
        Add(il.Create(OpCodes.Br,original));
        Add(focused); Add(il.Create(OpCodes.Ldc_I4,0x80e1)); Add(il.Create(OpCodes.Bne_Un,isZoom));
        Add(gesture); LoadPointer("get_WParam"); Add(il.Create(OpCodes.Call,scroll)); Add(il.Create(OpCodes.Br,finish));
        Add(isZoom); LoadPointer("get_WParam"); Add(il.Create(OpCodes.Conv_I4));
        Add(il.Create(OpCodes.Ldloc,msg)); Add(il.Create(OpCodes.Ldc_I4,0x80e3)); Add(il.Create(OpCodes.Beq,keyboard));
        LoadPointer("get_LParam"); Add(il.Create(OpCodes.Br,dispatch)); Add(keyboard); Add(dispatch);
        Add(preview); Add(il.Create(OpCodes.Ldarg_0)); Add(il.Create(OpCodes.Ldfld,Field("picFlowchart")));
        Add(il.Create(OpCodes.Call,Helper("FinishPreview",2)));
        Add(finish); Add(il.Create(OpCodes.Ldc_I4_0)); Add(il.Create(OpCodes.Conv_I)); Add(il.Create(OpCodes.Call,Message("set_Result",1))); Add(il.Create(OpCodes.Ret));
        foreach(var instruction in block) il.InsertBefore(original,instruction);
    }
}
