using Mono.Cecil;
using Mono.Cecil.Cil;

// Measure document parsing/initialization and the first viewport independently.
// This entry point exists only in the separate test engine.
static class LoadBench
{
    public static void Emit(ModuleDefinition module, MethodDefinition main,
                            VariableDefinition program, Action<string> say,
                            Action<TypeReference> print)
    {
        var il = main.Body.GetILProcessor();
        var ts = module.TypeSystem;
        var environment = new TypeReference("System", "Environment", module, ts.CoreLibrary);
        var env = new MethodReference("GetEnvironmentVariable", ts.String, environment);
        env.Parameters.Add(new ParameterDefinition(ts.String));
        var tick = new MethodReference("get_TickCount64", ts.Int64, environment);
        MethodDefinition Method(string type, string name, int count) =>
            module.GetType(type).Methods.Single(method => method.Name == name && method.Parameters.Count == count);
        var normal = il.Create(OpCodes.Nop);
        il.Emit(OpCodes.Ldstr,"FLOW_LOAD_BENCH"); il.Emit(OpCodes.Call,env); il.Emit(OpCodes.Brfalse,normal);
        var start = new VariableDefinition(ts.Int64); main.Body.Variables.Add(start);
        void Start() { il.Emit(OpCodes.Call,tick); il.Emit(OpCodes.Stloc,start); }
        void Stop(string label) { say(label); il.Emit(OpCodes.Call,tick); il.Emit(OpCodes.Ldloc,start); il.Emit(OpCodes.Sub); print(ts.Int64); }
        Start();
        il.Emit(OpCodes.Ldloc,program); il.Emit(OpCodes.Ldstr,"Somtest.fprg");
        il.Emit(OpCodes.Callvirt,Method("Stm/Program","Open",1));
        il.Emit(OpCodes.Ldfld,module.GetType("Stm/OpenSaveResult").Fields.Single(field => field.Name == "Success"));
        print(ts.Boolean); Stop("Open milliseconds");
        var getImage = Method("Flowchart/Page","get_Image",0);
        var image = new VariableDefinition(getImage.ReturnType); main.Body.Variables.Add(image);
        Start();
        for (int pass = 0; pass < 2; pass++) {
            il.Emit(OpCodes.Ldloc,program); il.Emit(OpCodes.Ldc_I4_0); il.Emit(OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Ldc_I4,1000); il.Emit(OpCodes.Ldc_I4,800);
            il.Emit(OpCodes.Callvirt,Method("Stm/Program","SetWindow",4)); il.Emit(OpCodes.Pop);
            il.Emit(OpCodes.Ldloc,program); il.Emit(OpCodes.Callvirt,getImage); il.Emit(OpCodes.Stloc,image);
        }
        Stop("First viewport milliseconds");
        using var drawing=ModuleDefinition.ReadModule("obj/fixed/System.Drawing.Common.dll");
        var save=module.ImportReference(drawing.GetType("System.Drawing.Image").Methods.Single(method =>
            method.Name == "Save" && method.Parameters.Count == 2 && method.Parameters[0].ParameterType.Name == "String" && method.Parameters[1].ParameterType.Name == "ImageFormat"));
        var png=module.ImportReference(drawing.GetType("System.Drawing.Imaging.ImageFormat").Methods.Single(method => method.Name == "get_Png"));
        il.Emit(OpCodes.Ldloc,image); il.Emit(OpCodes.Ldstr,"viewport.png"); il.Emit(OpCodes.Call,png); il.Emit(OpCodes.Callvirt,save);
        say("Load benchmark complete");
        if (main.ReturnType.Name != "Void") il.Emit(OpCodes.Ldc_I4_0);
        il.Emit(OpCodes.Ret); il.Append(normal);
    }
}
