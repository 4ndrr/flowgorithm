using Mono.Cecil;
using Mono.Cecil.Cil;

// A separate engine entry-point branch measures the same viewport operations
// that the editor uses, independently of opening, execution and PNG export.
static class ScrollBench
{
    public static void Emit(ModuleDefinition module, MethodDefinition main,
                            VariableDefinition program, Action<string> say,
                            Action<TypeReference> print)
    {
        var il = main.Body.GetILProcessor();
        var environment = new TypeReference("System", "Environment", module, module.TypeSystem.CoreLibrary);
        var getEnv = new MethodReference("GetEnvironmentVariable", module.TypeSystem.String, environment);
        getEnv.Parameters.Add(new ParameterDefinition(module.TypeSystem.String));
        var tick = new MethodReference("get_TickCount64", module.TypeSystem.Int64, environment);
        var normal = il.Create(OpCodes.Nop);
        il.Emit(OpCodes.Ldstr, "FLOW_SCROLL_BENCH");
        il.Emit(OpCodes.Call, getEnv);
        il.Emit(OpCodes.Brfalse, normal);

        var pageType = module.GetType("Flowchart/Page");
        var programType = module.GetType("Stm/Program");
        MethodDefinition Method(TypeDefinition type, string name, int count) =>
            type.Methods.Single(method => method.Name == name && method.Parameters.Count == count);
        var setWindow = Method(programType, "SetWindow", 4);
        var getImage = Method(pageType, "get_Image", 0);
        var scroll = programType.Methods.SingleOrDefault(method => method.Name == "ScrollViewport" && method.Parameters.Count == 4);
        var height = new VariableDefinition(module.TypeSystem.Int32);
        var start = new VariableDefinition(module.TypeSystem.Int64);
        var image = new VariableDefinition(getImage.ReturnType);
        main.Body.Variables.Add(height); main.Body.Variables.Add(start); main.Body.Variables.Add(image);

        using var drawing = ModuleDefinition.ReadModule("obj/fixed/System.Drawing.Common.dll");
        var save = module.ImportReference(drawing.GetType("System.Drawing.Image").Methods.Single(method =>
            method.Name == "Save" && method.Parameters.Count == 2 && method.Parameters[0].ParameterType.Name == "String" && method.Parameters[1].ParameterType.Name == "ImageFormat"));
        var png = module.ImportReference(drawing.GetType("System.Drawing.Imaging.ImageFormat").Methods.Single(method => method.Name == "get_Png"));
        void Move(int section, int offset, bool initial = false)
        {
            il.Emit(OpCodes.Ldloc, program);
            il.Emit(OpCodes.Ldc_I4_0);
            if (section == 0) il.Emit(OpCodes.Ldc_I4, offset);
            else {
                il.Emit(OpCodes.Ldloc, height); il.Emit(OpCodes.Ldc_I4, 800); il.Emit(OpCodes.Sub);
                if (section == 1) { il.Emit(OpCodes.Ldc_I4_2); il.Emit(OpCodes.Div); }
                il.Emit(OpCodes.Ldc_I4, offset); il.Emit(OpCodes.Add);
            }
            il.Emit(OpCodes.Ldc_I4, 1000); il.Emit(OpCodes.Ldc_I4, 800);
            if (scroll != null && !initial) il.Emit(OpCodes.Callvirt, scroll);
            else {
                il.Emit(OpCodes.Callvirt, setWindow); il.Emit(OpCodes.Pop);
                il.Emit(OpCodes.Ldloc, program); il.Emit(OpCodes.Callvirt, getImage);
            }
            il.Emit(OpCodes.Stloc, image);
        }
        void Save(string name)
        {
            il.Emit(OpCodes.Ldloc, image); il.Emit(OpCodes.Ldstr, name + ".png");
            il.Emit(OpCodes.Call, png); il.Emit(OpCodes.Callvirt, save);
        }
        say("Initial viewport");
        // The first paint establishes total chart width; centre again using those bounds.
        Move(0, 0, true); Move(0, 0, true); Save("initial");
        il.Emit(OpCodes.Ldloc, program); il.Emit(OpCodes.Callvirt, Method(pageType, "get_TotalHeight", 0));
        il.Emit(OpCodes.Stloc, height);
        say("Chart height"); il.Emit(OpCodes.Ldloc, height); print(module.TypeSystem.Int32);
        var cacheValid = pageType.Fields.SingleOrDefault(field => field.Name == "daisyScrollValid");
        if (cacheValid != null) {
            say("Scroll cache valid"); il.Emit(OpCodes.Ldloc, program); il.Emit(OpCodes.Ldfld,cacheValid); print(module.TypeSystem.Boolean);
            say("Needs redraw"); il.Emit(OpCodes.Ldloc, program); il.Emit(OpCodes.Callvirt, Method(pageType,"get_NeedsRedraw",0)); print(module.TypeSystem.Boolean);
        }
        // Sample adjacent scrolls near the start, middle and end. Save a frame
        // only after its timing has been recorded, then return to the start.
        int frame = 0;
        foreach (int section in new[] {0, 1, 2}) {
            for (int step = 0; step < 8; step++) {
                say("Scroll frame " + ++frame);
                il.Emit(OpCodes.Call, tick); il.Emit(OpCodes.Stloc, start);
                Move(section, section == 2 ? -(7 - step) * 47 : (step + 1) * 47);
                il.Emit(OpCodes.Call, tick); il.Emit(OpCodes.Ldloc, start); il.Emit(OpCodes.Sub); print(module.TypeSystem.Int64);
                if (step == 7) Save(section == 0 ? "near-top" : section == 1 ? "middle" : "bottom");
            }
        }
        say("Scroll frame " + ++frame);
        il.Emit(OpCodes.Call, tick); il.Emit(OpCodes.Stloc, start);
        Move(0, 0);
        il.Emit(OpCodes.Call, tick); il.Emit(OpCodes.Ldloc, start); il.Emit(OpCodes.Sub); print(module.TypeSystem.Int64);
        Save("return");
        // A forced full redraw must match the fast scroll, including the
        // chart items resolved by hit testing at multiple viewport positions.
        Move(1, 111); Save("before-refresh");
        var find = Method(pageType, "Find", 2);
        var foundItem = module.GetType("Flowchart/FindResult").Fields.Single(field => field.Name == "Item");
        var probes = new List<(int X, int Y, VariableDefinition Item)>();
        var hits = new VariableDefinition(module.TypeSystem.Int32);
        main.Body.Variables.Add(hits);
        void Find(int x, int y)
        {
            il.Emit(OpCodes.Ldloc, program); il.Emit(OpCodes.Ldc_I4, x); il.Emit(OpCodes.Ldc_I4, y);
            il.Emit(OpCodes.Callvirt, find); il.Emit(OpCodes.Ldfld, foundItem);
        }
        foreach (int x in new[] {450, 500, 550}) foreach (int y in new[] {30, 80, 130, 180, 230, 280, 330, 380, 430, 480, 530, 580, 630, 680, 730, 780}) {
            var hit = new VariableDefinition(foundItem.FieldType); main.Body.Variables.Add(hit);
            Find(x, y); il.Emit(OpCodes.Stloc, hit); probes.Add((x, y, hit));
            var noHit = il.Create(OpCodes.Nop);
            il.Emit(OpCodes.Ldloc, hit); il.Emit(OpCodes.Brfalse, noHit);
            il.Emit(OpCodes.Ldloc, hits); il.Emit(OpCodes.Ldc_I4_1); il.Emit(OpCodes.Add); il.Emit(OpCodes.Stloc, hits);
            il.Append(noHit);
        }
        il.Emit(OpCodes.Ldloc, program); il.Emit(OpCodes.Ldc_I4_1);
        il.Emit(OpCodes.Callvirt, Method(pageType, "Refresh", 1));
        il.Emit(OpCodes.Ldloc, program); il.Emit(OpCodes.Callvirt, getImage); il.Emit(OpCodes.Stloc, image);
        Save("after-refresh");
        var mismatch = il.Create(OpCodes.Ldc_I4_0);
        var checkedHits = il.Create(OpCodes.Nop);
        say("Hit count"); il.Emit(OpCodes.Ldloc, hits); print(module.TypeSystem.Int32);
        say("Hit test identical");
        foreach (var probe in probes) {
            Find(probe.X, probe.Y); il.Emit(OpCodes.Ldloc, probe.Item); il.Emit(OpCodes.Bne_Un, mismatch);
        }
        il.Emit(OpCodes.Ldloc, hits); il.Emit(OpCodes.Ldc_I4_0); il.Emit(OpCodes.Cgt); il.Emit(OpCodes.Br, checkedHits);
        il.Append(mismatch); il.Append(checkedHits); print(module.TypeSystem.Boolean);
        // A running program's current statement can be outside an indexed
        // viewport. Auto-scroll must use its updated absolute bounds.
        Move(0, 0);
        il.Emit(OpCodes.Ldloc, program); il.Emit(OpCodes.Callvirt, Method(programType,"ExecuteStatement",0)); il.Emit(OpCodes.Pop);
        Move(2, -47); Move(2, 0);
        il.Emit(OpCodes.Ldloc, program); il.Emit(OpCodes.Ldc_I4,30);
        il.Emit(OpCodes.Callvirt, Method(programType,"SetWindowCurrentStatement",1)); il.Emit(OpCodes.Pop);
        var getWindow = Method(pageType,"get_Window",0);
        var autoWindow = new VariableDefinition(getWindow.ReturnType); main.Body.Variables.Add(autoWindow);
        var top = new MethodReference("get_Top",module.TypeSystem.Int32,getWindow.ReturnType) { HasThis = true };
        say("Execution auto-scroll returned near start");
        il.Emit(OpCodes.Ldloc,program); il.Emit(OpCodes.Callvirt,getWindow); il.Emit(OpCodes.Stloc,autoWindow);
        il.Emit(OpCodes.Ldloca,autoWindow); il.Emit(OpCodes.Call,top); il.Emit(OpCodes.Ldc_I4,1000); il.Emit(OpCodes.Clt);
        print(module.TypeSystem.Boolean);
        say("Scroll benchmark complete");
        if (main.ReturnType.Name != "Void") il.Emit(OpCodes.Ldc_I4_0);
        il.Emit(OpCodes.Ret);
        il.Append(normal);
    }
}
