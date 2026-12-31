using Mono.Cecil;
using Mono.Cecil.Cil;

// Keep the editor's MenuStrip and handlers alive while its native mirror
// supplies the visible menu bar and dispatches the same item click events.
static class NativeMenuPatch
{
    public static void Apply(ModuleDefinition module, string path)
    {
        var editor = module.GetType("Flowgorithm.EditorForm");
        var helperPath = Path.Combine(Path.GetDirectoryName(path)!, "NativeMenus.dll");
        if (!File.Exists(helperPath)) helperPath = Path.Combine(Path.GetDirectoryName(helperPath)!, "..", "NativeMenus.dll");
        using var helper = ModuleDefinition.ReadModule(helperPath);
        var nativeMenus = helper.GetType("NativeMenus");
        MethodReference Method(string name) => module.ImportReference(nativeMenus.Methods.Single(method => method.Name == name));
        var source = editor.Fields.Single(field => field.Name == "menuMain");
        var arrange = editor.Methods.Single(method => method.Name == "arrangeControls");
        var bottom = arrange.Body.Instructions.Single(instruction => instruction.Operand is MethodReference {
            Name: "get_Bottom"
        } && instruction.Previous.Operand is FieldReference { Name: "menuMain" });
        bottom.OpCode = OpCodes.Call;
        bottom.Operand = Method("MenuBottom");

        // The real editor has completed initialization and localized its
        // menu before the native menu is installed. Relayout immediately.
        var load = editor.Methods.Single(method => method.Name == "Editor_Load");
        var il = load.Body.GetILProcessor();
        var end = load.Body.Instructions.Last();
        if (end.OpCode != OpCodes.Ret) throw new InvalidDataException("Unexpected editor load epilogue.");
        var install = Method("Install");
        var actionConstructor = new MethodReference(".ctor", module.TypeSystem.Void, install.Parameters[2].ParameterType) { HasThis = true };
        actionConstructor.Parameters.Add(new ParameterDefinition(module.TypeSystem.Object));
        actionConstructor.Parameters.Add(new ParameterDefinition(module.TypeSystem.IntPtr));
        foreach (var instruction in new[] {
            il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldfld, source),
            il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldftn, arrange), il.Create(OpCodes.Newobj, actionConstructor),
            il.Create(OpCodes.Call, install)
        }) il.InsertBefore(end, instruction);

        // The existing UI timer can process a queued native menu selection.
        var tick = editor.Methods.Single(method => method.Name == "PollFinderDocument");
        il = tick.Body.GetILProcessor();
        il.InsertBefore(tick.Body.Instructions.First(), il.Create(OpCodes.Call, Method("Poll")));

        // Synchronize after the application changes labels, enabled/checked
        // status or its settings. Keep branch targets to the original returns.
        foreach (var method in editor.Methods.Where(method => method.Name is "RefreshControls" or "ApplySettings"))
        {
            il = method.Body.GetILProcessor();
            foreach (var ret in method.Body.Instructions.Where(instruction => instruction.OpCode == OpCodes.Ret).ToArray())
            {
                ret.OpCode = OpCodes.Call;
                ret.Operand = Method("Refresh");
                il.InsertAfter(ret, il.Create(OpCodes.Ret));
            }
        }
    }
}
