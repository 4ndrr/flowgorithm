using Mono.Cecil;
using Mono.Cecil.Cil;

// Avoid constructing independent measurement-only GDI resources for every
// chart item. Real painting and image export retain their private contexts.
static class LoadMemoryPatch
{
    public static void Apply(ModuleDefinition module, string path)
    {
        var canvas = module.GetType("Vector/Canvas");
        var vector = module.GetType("Vector");
        var graphics = canvas.Fields.Single(field => field.Name == "graphics");
        var helperPath = Path.Combine(Path.GetDirectoryName(path)!, "NativeMenus.dll");
        if (!File.Exists(helperPath)) helperPath = Path.Combine(Path.GetDirectoryName(helperPath)!, "..", "NativeMenus.dll");
        using var helper = ModuleDefinition.ReadModule(helperPath);
        var measurements = helper.GetType("ChartMeasurements");
        MethodReference Helper(string name) => module.ImportReference(measurements.Methods.Single(method => method.Name == name));
        var constructor = canvas.Methods.Single(method => method.IsConstructor && !method.HasParameters);
        var newFont = constructor.Body.Instructions.Single(instruction => instruction.OpCode == OpCodes.Newobj &&
            instruction.Operand is MethodReference reference && reference.DeclaringType.FullName == "System.Drawing.Font");
        var size = newFont.Previous;
        var family = size.Previous;
        if (size.OpCode != OpCodes.Ldc_R4 || (float)size.Operand != 12 ||
            family.Operand is not MethodReference { Name: "get_GenericSansSerif" })
            throw new InvalidDataException("Unexpected default canvas font.");
        foreach (var instruction in new[] {family,size}) { instruction.OpCode = OpCodes.Nop; instruction.Operand = null; }
        newFont.OpCode = OpCodes.Call; newFont.Operand = Helper("DefaultFont");

        var defaults = canvas.Methods.Single(method => method.Name == "setDefaults");
        var bitmap = defaults.Body.Instructions.Single(instruction => instruction.OpCode == OpCodes.Newobj &&
            instruction.Operand is MethodReference reference && reference.DeclaringType.FullName == "System.Drawing.Bitmap");
        var fromImage = bitmap.Next;
        var bitmapConstructor = (MethodReference)bitmap.Operand;
        var graphicsConstructor = (MethodReference)fromImage.Operand;
        var width = bitmap.Previous.Previous;
        var height = bitmap.Previous;
        if (width.OpCode != OpCodes.Ldc_I4_1 || height.OpCode != OpCodes.Ldc_I4_1 ||
            graphicsConstructor.Name != "FromImage" || fromImage.Next.Operand != graphics)
            throw new InvalidDataException("Unexpected canvas measurement surface.");
        width.OpCode = OpCodes.Ldnull; width.Operand = null;
        foreach (var instruction in new[] {height,bitmap,fromImage}) { instruction.OpCode = OpCodes.Nop; instruction.Operand = null; }

        // Lazily create a private context if a caller actually asks to draw
        // into a canvas that has not been assigned a drawing surface yet.
        // Create() and Paint() already assign the output/borrowed graphics.
        var getGraphics = canvas.Methods.Single(method => method.Name == "get_Graphics");
        getGraphics.Body = new MethodBody(getGraphics);
        var il = getGraphics.Body.GetILProcessor(); var done = il.Create(OpCodes.Ret);
        il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldfld,graphics); il.Emit(OpCodes.Dup); il.Emit(OpCodes.Brtrue,done);
        il.Emit(OpCodes.Pop); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldc_I4_1); il.Emit(OpCodes.Ldc_I4_1);
        il.Emit(OpCodes.Newobj,bitmapConstructor); il.Emit(OpCodes.Call,graphicsConstructor); il.Emit(OpCodes.Stfld,graphics);
        il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldfld,graphics); il.Append(done);
        foreach (var method in canvas.Methods.Where(method => method.Name is "setDefaults" or "set_Font" or "set_UnitsPerChar" or "MeasureUnits" or "PixelsToUnits")) {
            var reads = method.Body.Instructions.Where(instruction => instruction.OpCode == OpCodes.Ldfld && instruction.Operand == graphics).ToArray();
            il = method.Body.GetILProcessor();
            foreach (var read in reads) il.InsertAfter(read,il.Create(OpCodes.Call,Helper("MeasurementGraphics")));
        }
        var measure = vector.Methods.Single(method => method.Name == "MeasurePixels");
        var measureCall = measure.Body.Instructions.Single(instruction => instruction.Operand is MethodReference reference && reference.Name == "MeasureText");
        measureCall.Operand = Helper("MeasureCanvas");
        var labelMeasure = module.GetType("Stm/SmartString").Methods.Single(method => method.Name == "measureText");
        var labelCall = labelMeasure.Body.Instructions.Single(instruction => instruction.Operand is MethodReference reference && reference.Name == "MeasureText");
        labelCall.Operand = Helper("MeasureLabel");
    }
}
