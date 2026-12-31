using Mono.Cecil;
using Mono.Cecil.Cil;

// Use Flowgorithm's own SVG renderer for a snapshot of every function.
static class NativePrintPatch
{
    public static void Apply(ModuleDefinition module, string path)
    {
        var program = module.GetType("Stm/Program");
        var page = module.GetType("Flowchart/Page");
        var chartItem = module.GetType("Flowchart/ChartItem");
        var canvas = module.GetType("Vector/Canvas");
        var function = module.GetType("Stm/Function");
        var main = module.GetType("Flowgorithm.Main");
        var forms = module.GetType("Flowgorithm.FormsApp");
        var editor = module.GetType("Flowgorithm.EditorForm");
        MethodDefinition Method(TypeDefinition type, string name) => type.Methods.Single(method => method.Name == name);
        FieldDefinition Field(TypeDefinition type, string name) => type.Fields.Single(field => field.Name == name);
        var serialize = program.Methods.Single(method => method.Name == "toXML" && method.Parameters[0].ParameterType == function);
        var deserialize = Method(program, "fromXMLFunction");
        var result = module.GetType("Stm/Program/FunctionConvertResult");
        var printPage = new MethodDefinition("CreatePrintSVG", MethodAttributes.Private | MethodAttributes.HideBySig, module.TypeSystem.String);
        printPage.Parameters.Add(new ParameterDefinition(module.TypeSystem.Int32));
        program.Methods.Add(printPage);
        var clone = new VariableDefinition(program);
        var converted = new VariableDefinition(result);
        printPage.Body.Variables.Add(clone);
        printPage.Body.Variables.Add(converted);
        printPage.Body.InitLocals = true;
        var il = printPage.Body.GetILProcessor();
        il.Emit(OpCodes.Newobj, program.Methods.Single(method => method.IsConstructor && !method.IsStatic && !method.HasParameters));
        il.Emit(OpCodes.Stloc, clone);
        il.Emit(OpCodes.Ldloc, clone);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldarg_1);
        il.Emit(OpCodes.Call, program.Methods.Single(method => method.Name == "Function" && method.Parameters[0].ParameterType.MetadataType == MetadataType.Int32));
        il.Emit(OpCodes.Ldc_I4, (int)Field(module.GetType("Stm/FileVersion"), "Current").Constant);
        il.Emit(OpCodes.Call, serialize);
        il.Emit(OpCodes.Call, deserialize);
        il.Emit(OpCodes.Stloc, converted);
        var success = il.Create(OpCodes.Ldloc, clone);
        il.Emit(OpCodes.Ldloc, converted);
        il.Emit(OpCodes.Ldfld, Field(result, "Success"));
        il.Emit(OpCodes.Brtrue, success);
        var exception = new MethodReference(".ctor", module.TypeSystem.Void,
            new TypeReference("System", "InvalidOperationException", module, module.TypeSystem.CoreLibrary)) { HasThis = true };
        exception.Parameters.Add(new ParameterDefinition(module.TypeSystem.String));
        il.Emit(OpCodes.Ldloc, converted);
        il.Emit(OpCodes.Ldfld, Field(result, "ErrorText"));
        il.Emit(OpCodes.Newobj, exception);
        il.Emit(OpCodes.Throw);
        il.Append(success);
        il.Emit(OpCodes.Ldloc, converted);
        il.Emit(OpCodes.Ldfld, Field(result, "Function"));
        il.Emit(OpCodes.Stfld, Field(page, "Chart"));
        il.Emit(OpCodes.Ldloc, clone);
        il.Emit(OpCodes.Ldc_R8, 32.0);
        il.Emit(OpCodes.Call, forms.Methods.Single(method => method.Name == "FontGUI" && method.Parameters.Count == 1 && method.Parameters[0].ParameterType.MetadataType == MetadataType.Double));
        il.Emit(OpCodes.Callvirt, Method(page, "set_Font"));
        il.Emit(OpCodes.Ldloc, clone);
        il.Emit(OpCodes.Ldc_I4_1);
        il.Emit(OpCodes.Stfld, Field(page, "Margin"));
        il.Emit(OpCodes.Ldloc, clone);
        foreach (var name in new[] { "ChartStyle", "ColorScheme", "Translation" }) il.Emit(OpCodes.Ldsfld, Field(main, name));
        il.Emit(OpCodes.Call, Method(main, "SetupProgram"));
        il.Emit(OpCodes.Ldloc, clone);
        il.Emit(OpCodes.Ldfld, Field(page, "Chart"));
        il.Emit(OpCodes.Ldloc, clone);
        il.Emit(OpCodes.Call, Method(page, "get_UnitsPerChar"));
        il.Emit(OpCodes.Callvirt, Method(canvas, "set_UnitsPerChar"));
        il.Emit(OpCodes.Ldloc, clone);
        il.Emit(OpCodes.Ldfld, Field(page, "Chart"));
        il.Emit(OpCodes.Ldloc, clone);
        il.Emit(OpCodes.Callvirt, Method(chartItem, "Update"));
        il.Emit(OpCodes.Ldloc, clone);
        il.Emit(OpCodes.Ldfld, Field(page, "Chart"));
        il.Emit(OpCodes.Ldstr, "Created by Flowgorithm 4.5");
        il.Emit(OpCodes.Ldloc, clone);
        il.Emit(OpCodes.Ldfld, Field(page, "BackColor"));
        il.Emit(OpCodes.Ldloc, clone);
        il.Emit(OpCodes.Ldfld, Field(page, "Margin"));
        il.Emit(OpCodes.Callvirt, canvas.Methods.Single(method => method.Name == "CreateSVG" && method.Parameters.Count == 3));
        il.Emit(OpCodes.Ret);

        var pages = new MethodDefinition("GetPrintPages", MethodAttributes.Assembly | MethodAttributes.HideBySig, new ArrayType(module.TypeSystem.String));
        program.Methods.Add(pages);
        var array = new VariableDefinition(pages.ReturnType);
        var index = new VariableDefinition(module.TypeSystem.Int32);
        pages.Body.Variables.Add(array);
        pages.Body.Variables.Add(index);
        pages.Body.InitLocals = true;
        il = pages.Body.GetILProcessor();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Call, Method(program, "get_FunctionCount"));
        il.Emit(OpCodes.Newarr, module.TypeSystem.String);
        il.Emit(OpCodes.Stloc, array);
        il.Emit(OpCodes.Ldc_I4_0);
        il.Emit(OpCodes.Stloc, index);
        var check = il.Create(OpCodes.Ldloc, index);
        var body = il.Create(OpCodes.Ldloc, array);
        il.Emit(OpCodes.Br, check);
        il.Append(body);
        il.Emit(OpCodes.Ldloc, index);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldloc, index);
        il.Emit(OpCodes.Call, printPage);
        il.Emit(OpCodes.Stelem_Ref);
        il.Emit(OpCodes.Ldloc, index);
        il.Emit(OpCodes.Ldc_I4_1);
        il.Emit(OpCodes.Add);
        il.Emit(OpCodes.Stloc, index);
        il.Append(check);
        il.Emit(OpCodes.Ldloc, array);
        il.Emit(OpCodes.Ldlen);
        il.Emit(OpCodes.Conv_I4);
        il.Emit(OpCodes.Blt, body);
        il.Emit(OpCodes.Ldloc, array);
        il.Emit(OpCodes.Ret);

        var helperPath = Path.Combine(Path.GetDirectoryName(path)!, "NativeMenus.dll");
        if (!File.Exists(helperPath)) helperPath = Path.Combine(Path.GetDirectoryName(helperPath)!, "..", "NativeMenus.dll");
        using var helper = ModuleDefinition.ReadModule(helperPath);
        var show = module.ImportReference(Method(helper.GetType("NativeMenus"), "PrintCharts"));
        var print = Method(editor, "print");
        var footer = print.Body.Instructions.Single(instruction => instruction.OpCode == OpCodes.Ldstr && (string)instruction.Operand == "Printed");
        var cancel = print.Body.Instructions.Single(instruction => instruction.OpCode == OpCodes.Ldstr && (string)instruction.Operand == "Print Cancelled");
        var original = print.Body.Instructions.TakeWhile(instruction => instruction != footer).ToArray();
        il = print.Body.GetILProcessor();
        foreach (var instruction in original) il.Remove(instruction);
        foreach (var instruction in new[] {
            il.Create(OpCodes.Ldsfld, Field(forms, "FilePathProgram")),
            il.Create(OpCodes.Call, Method(forms, "GetBaseFileName")),
            il.Create(OpCodes.Call, Method(main, "get_Program")),
            il.Create(OpCodes.Callvirt, pages),
            il.Create(OpCodes.Call, show),
            il.Create(OpCodes.Brfalse, cancel)
        }) il.InsertBefore(footer, instruction);
    }
}
