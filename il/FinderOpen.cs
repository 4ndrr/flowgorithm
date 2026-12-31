using Mono.Cecil;
using Mono.Cecil.Cil;

// Connect the Cocoa document queue to the editor's normal, single-document open workflow.
static class FinderOpen
{
    public static void Apply(ModuleDefinition module, string path)
    {
        var editor = module.GetType("Flowgorithm.EditorForm");
        var gui = module.GetType("Flowgorithm.GUI");
        using var forms = ModuleDefinition.ReadModule(
            Path.Combine(Path.GetDirectoryName(path)!, "System.Windows.Forms.dll"));
        var timerType = forms.GetType("System.Windows.Forms.Timer");
        var controlType = forms.GetType("System.Windows.Forms.Control");

        MethodDefinition EditorMethod(string name, int count) =>
            editor.Methods.Single(method => method.Name == name && method.Parameters.Count == count);
        MethodReference TimerMethod(string name, int count) =>
            module.ImportReference(timerType.Methods.Single(method =>
                method.Name == name && method.Parameters.Count == count));

        var nativeModule = module.ModuleReferences.FirstOrDefault(reference =>
            reference.Name.Equals("user32.dll", StringComparison.OrdinalIgnoreCase));
        if (nativeModule == null)
        {
            nativeModule = new ModuleReference("user32.dll");
            module.ModuleReferences.Add(nativeModule);
        }

        var take = new MethodDefinition("DaisyTakeOpenFile",
            MethodAttributes.Private | MethodAttributes.Static | MethodAttributes.PInvokeImpl |
            MethodAttributes.HideBySig, module.TypeSystem.IntPtr);
        take.Parameters.Add(new ParameterDefinition("editor", ParameterAttributes.None, module.TypeSystem.IntPtr));
        take.PInvokeInfo = new PInvokeInfo(PInvokeAttributes.CallConvWinapi | PInvokeAttributes.NoMangle,
            "DaisyTakeOpenFile", nativeModule);
        take.ImplAttributes = MethodImplAttributes.PreserveSig;
        editor.Methods.Add(take);

        var opening = new FieldDefinition("finderOpenInProgress", FieldAttributes.Private, module.TypeSystem.Boolean);
        editor.Fields.Add(opening);
        var handler = new MethodDefinition("PollFinderDocument",
            MethodAttributes.Private | MethodAttributes.HideBySig, module.TypeSystem.Void);
        handler.Parameters.Add(new ParameterDefinition("sender", ParameterAttributes.None, module.TypeSystem.Object));
        handler.Parameters.Add(new ParameterDefinition("args", ParameterAttributes.None,
            new TypeReference("System", "EventArgs", module, module.TypeSystem.CoreLibrary)));
        editor.Methods.Add(handler);
        handler.Body.InitLocals = true;
        var pointer = new VariableDefinition(module.TypeSystem.IntPtr);
        handler.Body.Variables.Add(pointer);
        var marshal = new TypeReference("System.Runtime.InteropServices", "Marshal",
            module, module.TypeSystem.CoreLibrary);
        var toString = new MethodReference("PtrToStringUni", module.TypeSystem.String, marshal);
        toString.Parameters.Add(new ParameterDefinition(module.TypeSystem.IntPtr));
        var getHandle = module.ImportReference(controlType.Methods.Single(method => method.Name == "get_Handle"));

        var il = handler.Body.GetILProcessor();
        var done = il.Create(OpCodes.Ret);
        var proceed = il.Create(OpCodes.Ldarg_0);
        var finallyStart = il.Create(OpCodes.Ldarg_0);
        var tryStart = il.Create(OpCodes.Call, gui.Methods.Single(method =>
            method.Name == "Halt" && method.Parameters.Count == 0));

        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldfld, opening);
        il.Emit(OpCodes.Brtrue, done);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldfld, editor.Fields.Single(field => field.Name == "isBusyLevel"));
        il.Emit(OpCodes.Brtrue, done);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Call, EditorMethod("get_isWorking", 0));
        il.Emit(OpCodes.Brtrue, done);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Callvirt, getHandle);
        il.Emit(OpCodes.Call, take);
        il.Emit(OpCodes.Stloc, pointer);
        il.Emit(OpCodes.Ldloc, pointer);
        il.Emit(OpCodes.Brfalse, done);

        // Modal prompts can pump messages. Prevent nested document opens, and
        // use the same unsaved-changes confirmation as File > Open.
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldc_I4_1);
        il.Emit(OpCodes.Stfld, opening);
        il.Append(tryStart);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Call, EditorMethod("askToProceedIfNeeded", 0));
        il.Emit(OpCodes.Brtrue, proceed);
        il.Emit(OpCodes.Leave, done);
        il.Append(proceed);
        il.Emit(OpCodes.Ldloc, pointer);
        il.Emit(OpCodes.Call, toString);
        il.Emit(OpCodes.Call, EditorMethod("OpenPath", 1));
        il.Emit(OpCodes.Pop);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Call, EditorMethod("arrangeControls", 0));
        il.Emit(OpCodes.Leave, done);
        il.Append(finallyStart);
        il.Emit(OpCodes.Ldc_I4_0);
        il.Emit(OpCodes.Stfld, opening);
        il.Emit(OpCodes.Endfinally);
        il.Append(done);
        handler.Body.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Finally)
        {
            TryStart = tryStart,
            TryEnd = finallyStart,
            HandlerStart = finallyStart,
            HandlerEnd = done
        });

        // Use the form's component container so the timer is disposed with
        // the editor. Start only after the normal startup initialization.
        var eventHandler = EditorMethod("InitializeComponent", 0).Body.Instructions
            .Select(instruction => instruction.Operand)
            .OfType<MethodReference>()
            .First(method => method.Name == ".ctor" && method.DeclaringType.FullName == "System.EventHandler");
        var load = EditorMethod("Editor_Load", 2);
        var loadIL = load.Body.GetILProcessor();
        var end = load.Body.Instructions.Last();
        if (end.OpCode != OpCodes.Ret)
            throw new InvalidDataException("Unexpected end of editor initialization.");
        foreach (var instruction in new[]
        {
            loadIL.Create(OpCodes.Ldarg_0),
            loadIL.Create(OpCodes.Ldfld, editor.Fields.Single(field => field.Name == "components")),
            loadIL.Create(OpCodes.Newobj, TimerMethod(".ctor", 1)),
            loadIL.Create(OpCodes.Dup),
            loadIL.Create(OpCodes.Ldc_I4, 200),
            loadIL.Create(OpCodes.Callvirt, TimerMethod("set_Interval", 1)),
            loadIL.Create(OpCodes.Dup),
            loadIL.Create(OpCodes.Ldarg_0),
            loadIL.Create(OpCodes.Ldftn, handler),
            loadIL.Create(OpCodes.Newobj, eventHandler),
            loadIL.Create(OpCodes.Callvirt, TimerMethod("add_Tick", 1)),
            loadIL.Create(OpCodes.Callvirt, TimerMethod("Start", 0))
        })
            loadIL.InsertBefore(end, instruction);
    }
}
