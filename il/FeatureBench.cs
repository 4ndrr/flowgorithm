using Mono.Cecil;
using Mono.Cecil.Cil;

// A test-only entry point for the original code generator, print renderer,
// and interpreter controls. Regular engine and stress runs are unchanged.
static class FeatureBench
{
    public static void Emit(ModuleDefinition module, MethodDefinition main,
                            VariableDefinition program, Action<string> say,
                            Action<TypeReference> print)
    {
        var il = main.Body.GetILProcessor();
        var ts = module.TypeSystem;
        MethodDefinition Method(string type, string name, int count = 0) =>
            module.GetType(type).Methods.Single(method => method.Name == name && method.Parameters.Count == count);
        FieldDefinition Field(string type, string name) =>
            module.GetType(type).Fields.Single(field => field.Name == name);
        var environment = new TypeReference("System", "Environment", module, ts.CoreLibrary);
        var getEnv = new MethodReference("GetEnvironmentVariable", ts.String, environment);
        getEnv.Parameters.Add(new ParameterDefinition(ts.String));
        var normal = il.Create(OpCodes.Nop);
        il.Emit(OpCodes.Ldstr,"FLOW_FEATURE_BENCH"); il.Emit(OpCodes.Call,getEnv); il.Emit(OpCodes.Brfalse,normal);

        var generatorType = module.GetType("Flowgorithm.GeneratorTemplate");
        var generator = new VariableDefinition(generatorType);
        var index = new VariableDefinition(ts.Int32);
        var line = new VariableDefinition(module.GetType("Flowgorithm.ColorLine"));
        var pages = new VariableDefinition(new ArrayType(ts.String));
        foreach (var variable in new[] {generator,index,line,pages}) main.Body.Variables.Add(variable);

        // The editor's Python generator, using its original language template.
        il.Emit(OpCodes.Call,Method("Flowgorithm.Templates","get_Python"));
        il.Emit(OpCodes.Newobj,Method("Flowgorithm.GeneratorTemplate",".ctor",1)); il.Emit(OpCodes.Stloc,generator);
        il.Emit(OpCodes.Ldloc,generator); il.Emit(OpCodes.Ldloc,program);
        il.Emit(OpCodes.Ldsfld,Field("Flowgorithm.Main","Translation"));
        il.Emit(OpCodes.Ldstr,""); il.Emit(OpCodes.Ldc_I4_0);
        il.Emit(OpCodes.Callvirt,Method("Flowgorithm.CodeGenerator","Generate",4));
        say("BEGIN PYTHON");
        il.Emit(OpCodes.Ldc_I4_0); il.Emit(OpCodes.Stloc,index);
        var codeCheck = il.Create(OpCodes.Ldloc,index);
        var nextLine = il.Create(OpCodes.Ldloc,generator);
        il.Emit(OpCodes.Br,codeCheck);
        il.Append(nextLine); il.Emit(OpCodes.Ldloc,index); il.Emit(OpCodes.Callvirt,Method("Flowgorithm.ColorCode","get_Item",1));
        il.Emit(OpCodes.Stloc,line);
        il.Emit(OpCodes.Ldloc,line); il.Emit(OpCodes.Ldfld,Field("Flowgorithm.ColorLine","Indent")); print(ts.Int32);
        il.Emit(OpCodes.Ldloc,line); il.Emit(OpCodes.Callvirt,Method("Flowgorithm.ColorLine","get_Text")); print(ts.String);
        il.Emit(OpCodes.Ldloc,index); il.Emit(OpCodes.Ldc_I4_1); il.Emit(OpCodes.Add); il.Emit(OpCodes.Stloc,index);
        il.Append(codeCheck); il.Emit(OpCodes.Ldloc,generator); il.Emit(OpCodes.Callvirt,Method("Flowgorithm.ColorCode","get_Count"));
        il.Emit(OpCodes.Blt,nextLine);
        say("END PYTHON");

        // Use the print path's own function-by-function SVG snapshots.
        // The real editor initializes appScale from its graphics DPI. The
        // windowless engine supplies the forced 2x test scale explicitly.
        il.Emit(OpCodes.Ldc_R8,2.0); il.Emit(OpCodes.Stsfld,Field("Flowgorithm.FormsApp","appScale"));
        il.Emit(OpCodes.Ldloc,program); il.Emit(OpCodes.Callvirt,Method("Stm/Program","GetPrintPages")); il.Emit(OpCodes.Stloc,pages);
        il.Emit(OpCodes.Ldc_I4_0); il.Emit(OpCodes.Stloc,index);
        var pageCheck = il.Create(OpCodes.Ldloc,index);
        var nextPage = il.Create(OpCodes.Nop);
        il.Emit(OpCodes.Br,pageCheck);
        il.Append(nextPage); say("BEGIN PRINT SVG");
        il.Emit(OpCodes.Ldloc,pages); il.Emit(OpCodes.Ldloc,index); il.Emit(OpCodes.Ldelem_Ref); print(ts.String);
        say("END PRINT SVG");
        il.Emit(OpCodes.Ldloc,index); il.Emit(OpCodes.Ldc_I4_1); il.Emit(OpCodes.Add); il.Emit(OpCodes.Stloc,index);
        il.Append(pageCheck); il.Emit(OpCodes.Ldloc,pages); il.Emit(OpCodes.Ldlen); il.Emit(OpCodes.Conv_I4); il.Emit(OpCodes.Blt,nextPage);
        // Step, pause, and stop with the normal interpreter controls.
        il.Emit(OpCodes.Ldloc,program); il.Emit(OpCodes.Callvirt,Method("Stm/Program","ExecuteStatement")); il.Emit(OpCodes.Pop);
        say("Step running"); il.Emit(OpCodes.Ldloc,program); il.Emit(OpCodes.Callvirt,Method("Stm/Program","get_IsRunning")); print(ts.Boolean);
        il.Emit(OpCodes.Ldloc,program); il.Emit(OpCodes.Callvirt,Method("Stm/Program","Pause"));
        say("Paused interpreter retained"); il.Emit(OpCodes.Ldloc,program); il.Emit(OpCodes.Callvirt,Method("Stm/Program","get_IsRunning")); print(ts.Boolean);
        il.Emit(OpCodes.Ldloc,program); il.Emit(OpCodes.Callvirt,Method("Stm/Program","ExecuteStatement")); il.Emit(OpCodes.Pop);
        il.Emit(OpCodes.Ldloc,program); il.Emit(OpCodes.Callvirt,Method("Stm/Program","Stop"));
        say("Stop ended"); il.Emit(OpCodes.Ldloc,program); il.Emit(OpCodes.Callvirt,Method("Stm/Program","get_IsEnded")); print(ts.Boolean);
        if (main.ReturnType.Name != "Void") il.Emit(OpCodes.Ldc_I4_0);
        il.Emit(OpCodes.Ret);
        il.Append(normal);
    }
}
