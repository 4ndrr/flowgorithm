using Mono.Cecil;
using Mono.Cecil.Cil;

// A scroll changes the viewport coordinates, not the geometry of the chart.
// Reuse a completed render only for user-initiated position changes; normal
// drawing retains the original layout and rendering code.
static class ScrollPatch
{
    static MethodDefinition Method(TypeDefinition type, string name, int count) =>
        type.Methods.Single(method => method.Name == name && method.Parameters.Count == count);
    static FieldDefinition Field(TypeDefinition type, string name) =>
        type.Fields.Single(field => field.Name == name);
    static FieldDefinition NewField(TypeDefinition type, string name, TypeReference fieldType)
    {
        var field = new FieldDefinition(name, FieldAttributes.Assembly, fieldType);
        type.Fields.Add(field);
        return field;
    }
    static MethodDefinition NewMethod(TypeDefinition type, string name, TypeReference result, params TypeReference[] args)
    {
        var method = new MethodDefinition(name, MethodAttributes.Assembly | MethodAttributes.HideBySig, result);
        foreach (var arg in args) method.Parameters.Add(new ParameterDefinition(arg));
        type.Methods.Add(method);
        return method;
    }
    static MethodReference RectangleMethod(TypeReference rectangle, string name, TypeReference result, params TypeReference[] args)
    {
        var method = new MethodReference(name, result, rectangle) { HasThis = true };
        foreach (var arg in args) method.Parameters.Add(new ParameterDefinition(arg));
        return method;
    }
    static void Increment(ILProcessor il, FieldDefinition field, Instruction before)
    {
        foreach (var step in new[] { il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Dup),
            il.Create(OpCodes.Ldfld, field), il.Create(OpCodes.Ldc_I8, 1L), il.Create(OpCodes.Add), il.Create(OpCodes.Stfld, field) })
            il.InsertBefore(before, step);
    }
    public static void Apply(ModuleDefinition module)
    {
        var page = module.GetType("Flowchart/Page");
        var program = module.GetType("Stm/Program");
        var canvas = module.GetType("Vector/Canvas");
        var item = module.GetType("Vector/VectorItem");
        var chartItem = module.GetType("Flowchart/ChartItem");
        var ts = module.TypeSystem;
        var window = Field(item, "Window");
        var rectangle = window.FieldType;
        var revision = NewField(canvas, "daisyRegionRevision", ts.Int64);
        var reuse = NewField(canvas, "daisyReuseViewport", ts.Boolean);
        var viewportWidth = NewField(canvas, "daisyViewportWidth", ts.Int32);
        var viewportHeight = NewField(canvas, "daisyViewportHeight", ts.Int32);
        var chart = Field(page, "Chart");
        var image = Field(page, "bufferImage");
        var margin = Field(page, "Margin");
        var valid = NewField(page, "daisyScrollValid", ts.Boolean);
        var renderedChart = NewField(page, "daisyRenderedChart", chart.FieldType);
        var renderedRevision = NewField(page, "daisyRenderedRevision", ts.Int64);
        var renderedMargin = NewField(page, "daisyRenderedMargin", ts.Int32);
        var calc = Method(canvas, "CalculateRegions", 5);
        Increment(calc.Body.GetILProcessor(), revision, calc.Body.Instructions.First());

        // The same function can be used by the export dialog, which also
        // changes its region coordinates. Track this on the canvas itself.
        var shift = NewMethod(canvas, "DaisyShiftViewport", ts.Void, ts.Int32, ts.Int32);
        shift.Body.InitLocals = true;
        var shiftIl = shift.Body.GetILProcessor();
        var index = new VariableDefinition(ts.Int32);
        var child = new VariableDefinition(item);
        var nested = new VariableDefinition(canvas);
        shift.Body.Variables.Add(index); shift.Body.Variables.Add(child); shift.Body.Variables.Add(nested);
        var offset = RectangleMethod(rectangle, "Offset", ts.Void, ts.Int32, ts.Int32);
        var list = Field(canvas, "items");
        var listType = list.FieldType.Resolve();
        var getItem = Method(listType, "get_Item", 1);
        // Count is inherited from ArrayList, and the original Canvas loop
        // already has the reference to its precise runtime method.
        var getCount = calc.Body.Instructions.Select(instruction => instruction.Operand).OfType<MethodReference>()
            .Single(reference => reference.Name == "get_Count");
        shiftIl.Emit(OpCodes.Ldarg_0); shiftIl.Emit(OpCodes.Dup); shiftIl.Emit(OpCodes.Ldfld, revision);
        shiftIl.Emit(OpCodes.Ldc_I8, 1L); shiftIl.Emit(OpCodes.Add); shiftIl.Emit(OpCodes.Stfld, revision);
        shiftIl.Emit(OpCodes.Ldarg_0); shiftIl.Emit(OpCodes.Ldflda, window);
        shiftIl.Emit(OpCodes.Ldarg_1); shiftIl.Emit(OpCodes.Ldarg_2); shiftIl.Emit(OpCodes.Call, offset);
        shiftIl.Emit(OpCodes.Ldc_I4_0); shiftIl.Emit(OpCodes.Stloc, index);
        var check = shiftIl.Create(OpCodes.Ldloc, index);
        var loop = shiftIl.Create(OpCodes.Ldarg_0);
        var primitive = shiftIl.Create(OpCodes.Ldloc, child);
        var advance = shiftIl.Create(OpCodes.Ldloc, index);
        shiftIl.Emit(OpCodes.Br, check);
        shiftIl.Append(loop); shiftIl.Emit(OpCodes.Ldfld, list); shiftIl.Emit(OpCodes.Ldloc, index);
        shiftIl.Emit(OpCodes.Callvirt, getItem); shiftIl.Emit(OpCodes.Stloc, child);
        shiftIl.Emit(OpCodes.Ldloc, child); shiftIl.Emit(OpCodes.Isinst, canvas); shiftIl.Emit(OpCodes.Stloc, nested);
        shiftIl.Emit(OpCodes.Ldloc, nested); shiftIl.Emit(OpCodes.Brfalse, primitive);
        shiftIl.Emit(OpCodes.Ldloc, nested); shiftIl.Emit(OpCodes.Ldarg_1); shiftIl.Emit(OpCodes.Ldarg_2);
        shiftIl.Emit(OpCodes.Call, shift); shiftIl.Emit(OpCodes.Br, advance);
        shiftIl.Append(primitive); shiftIl.Emit(OpCodes.Ldflda, window);
        shiftIl.Emit(OpCodes.Ldarg_1); shiftIl.Emit(OpCodes.Ldarg_2); shiftIl.Emit(OpCodes.Call, offset);
        shiftIl.Append(advance); shiftIl.Emit(OpCodes.Ldc_I4_1); shiftIl.Emit(OpCodes.Add); shiftIl.Emit(OpCodes.Stloc, index);
        shiftIl.Append(check); shiftIl.Emit(OpCodes.Ldarg_0); shiftIl.Emit(OpCodes.Ldfld, list);
        shiftIl.Emit(OpCodes.Callvirt, getCount); shiftIl.Emit(OpCodes.Blt, loop); shiftIl.Emit(OpCodes.Ret);

        var create = Method(canvas, "Create", 2);
        var createIl = create.Body.GetILProcessor();
        var calculation = create.Body.Instructions.Single(instruction => instruction.Operand is MethodReference reference && reference.Name == "CalculateRegions");
        var calculationStart = calculation;
        for (int i = 0; i < 11; i++) calculationStart = calculationStart.Previous;
        if (calculationStart.OpCode != OpCodes.Ldarg_0) throw new InvalidDataException("Unexpected region calculation.");
        foreach (var instruction in new[] {createIl.Create(OpCodes.Ldarg_0), createIl.Create(OpCodes.Ldfld, reuse),
            createIl.Create(OpCodes.Brtrue, calculation.Next)}) createIl.InsertBefore(calculationStart, instruction);

        // A conservative bounds check skips off-screen nested canvases.
        // Keep sorting visible canvases, since a normal layout-only refresh
        // may have rebuilt the child lists without drawing them.
        var draw = Method(canvas, "Draw", 1);
        var drawIl = draw.Body.GetILProcessor();
        var sortCall = draw.Body.Instructions.Single(instruction => instruction.Operand is MethodReference reference && reference.Name == "Sort");
        var sortStart = sortCall.Previous;
        var endDraw = draw.Body.Instructions.Last();
        var padding = new VariableDefinition(ts.Int32);
        draw.Body.Variables.Add(padding); draw.Body.InitLocals = true;
        var guards = new List<Instruction> {
            drawIl.Create(OpCodes.Ldarg_1), drawIl.Create(OpCodes.Ldfld, reuse), drawIl.Create(OpCodes.Brfalse, sortStart),
            drawIl.Create(OpCodes.Ldarg_0), drawIl.Create(OpCodes.Ldarg_1), drawIl.Create(OpCodes.Beq, sortStart),
            drawIl.Create(OpCodes.Ldarg_1), drawIl.Create(OpCodes.Callvirt, Method(canvas, "get_Scale", 0)),
            drawIl.Create(OpCodes.Ldc_I4, 16), drawIl.Create(OpCodes.Mul), drawIl.Create(OpCodes.Stloc, padding)
        };
        foreach (var side in new[] { "Right", "Bottom", "Left", "Top" }) {
            bool far = side == "Right" || side == "Bottom";
            guards.Add(drawIl.Create(OpCodes.Ldarg_0)); guards.Add(drawIl.Create(OpCodes.Ldflda, window));
            guards.Add(drawIl.Create(OpCodes.Call, RectangleMethod(rectangle,"get_"+side,ts.Int32)));
            guards.Add(drawIl.Create(OpCodes.Ldloc, padding)); guards.Add(drawIl.Create(far ? OpCodes.Add : OpCodes.Sub));
            if (far) guards.Add(drawIl.Create(OpCodes.Ldc_I4_0));
            else { guards.Add(drawIl.Create(OpCodes.Ldarg_1)); guards.Add(drawIl.Create(OpCodes.Ldfld, side == "Left" ? viewportWidth : viewportHeight)); }
            guards.Add(drawIl.Create(far ? OpCodes.Blt : OpCodes.Bgt, endDraw));
        }
        guards.Add(drawIl.Create(OpCodes.Br, sortStart));
        foreach (var instruction in guards) drawIl.InsertBefore(sortStart, instruction);

        // Chart changes retain the ordinary redraw path. Mark the geometry
        // valid at the common exit of layout, with or without a new bitmap.
        var redraw = Method(page, "redrawImage", 0);
        var redrawIl = redraw.Body.GetILProcessor();
        var resetUpdating = redraw.Body.Instructions.Single(instruction => instruction.OpCode == OpCodes.Stfld &&
            instruction.Operand == Field(page, "updating") && instruction.Previous.OpCode == OpCodes.Ldc_I4_0);
        var afterRendered = resetUpdating.Previous.Previous;
        var cacheInstructions = new[] {
            redrawIl.Create(OpCodes.Ldarg_0), redrawIl.Create(OpCodes.Ldarg_0), redrawIl.Create(OpCodes.Ldfld, chart), redrawIl.Create(OpCodes.Stfld, renderedChart),
            redrawIl.Create(OpCodes.Ldarg_0), redrawIl.Create(OpCodes.Ldarg_0), redrawIl.Create(OpCodes.Ldfld, chart), redrawIl.Create(OpCodes.Ldfld, revision), redrawIl.Create(OpCodes.Stfld, renderedRevision),
            redrawIl.Create(OpCodes.Ldarg_0), redrawIl.Create(OpCodes.Ldarg_0), redrawIl.Create(OpCodes.Ldfld, margin), redrawIl.Create(OpCodes.Stfld, renderedMargin),
            redrawIl.Create(OpCodes.Ldarg_0), redrawIl.Create(OpCodes.Ldc_I4_1), redrawIl.Create(OpCodes.Stfld, valid)
        };
        // Both actual rendering and layout-only refresh converge here.
        foreach (var instruction in redraw.Body.Instructions.Where(instruction => instruction.Operand == afterRendered).ToArray())
            instruction.Operand = cacheInstructions[0];
        foreach (var instruction in cacheInstructions) redrawIl.InsertBefore(afterRendered, instruction);
        foreach (string name in new[] { "set_Font", "set_TextDirection", "SetStyles", "SetShapes", "Refresh" }) {
            var method = Method(page, name, 1);
            var il = method.Body.GetILProcessor(); var first = method.Body.Instructions.First();
            il.InsertBefore(first, il.Create(OpCodes.Ldarg_0)); il.InsertBefore(first, il.Create(OpCodes.Ldc_I4_0));
            il.InsertBefore(first, il.Create(OpCodes.Stfld, valid));
        }
        var tryScroll = NewMethod(page, "DaisyTryScroll", ts.Boolean, ts.Int32, ts.Int32, ts.Int32, ts.Int32);
        var scrollIl = tryScroll.Body.GetILProcessor();
        var failure = scrollIl.Create(OpCodes.Ldc_I4_0);
        var unchanged = scrollIl.Create(OpCodes.Ldc_I4_1);
        void PageField(FieldDefinition field) { scrollIl.Emit(OpCodes.Ldarg_0); scrollIl.Emit(OpCodes.Ldfld, field); }
        void ChartField(FieldDefinition field) { PageField(chart); scrollIl.Emit(OpCodes.Ldfld, field); }
        void StorePageField(FieldDefinition field, int argument)
        {
            scrollIl.Emit(OpCodes.Ldarg_0); scrollIl.Emit(OpCodes.Ldarg, tryScroll.Parameters[argument - 1]); scrollIl.Emit(OpCodes.Stfld, field);
        }
        PageField(valid); scrollIl.Emit(OpCodes.Brfalse, failure);
        PageField(image); scrollIl.Emit(OpCodes.Brfalse, failure);
        foreach (string fieldName in new[] {"mustRedraw", "updating", "isMouseDown"}) {
            PageField(Field(page, fieldName)); scrollIl.Emit(OpCodes.Brtrue, failure);
        }
        PageField(chart); PageField(renderedChart); scrollIl.Emit(OpCodes.Bne_Un, failure);
        ChartField(revision); PageField(renderedRevision); scrollIl.Emit(OpCodes.Bne_Un, failure);
        PageField(margin); PageField(renderedMargin); scrollIl.Emit(OpCodes.Bne_Un, failure);
        PageField(Field(page, "windowWidth")); scrollIl.Emit(OpCodes.Ldarg_3); scrollIl.Emit(OpCodes.Bne_Un, failure);
        PageField(Field(page, "windowHeight")); scrollIl.Emit(OpCodes.Ldarg, tryScroll.Parameters[3]); scrollIl.Emit(OpCodes.Bne_Un, failure);
        var backColor = Field(page, "BackColor");
        var colorEqual = new MethodReference("op_Equality", ts.Boolean, backColor.FieldType);
        colorEqual.Parameters.Add(new ParameterDefinition(backColor.FieldType)); colorEqual.Parameters.Add(new ParameterDefinition(backColor.FieldType));
        PageField(backColor); ChartField(Field(canvas, "BackColor")); scrollIl.Emit(OpCodes.Call, colorEqual); scrollIl.Emit(OpCodes.Brfalse, failure);
        PageField(chart); scrollIl.Emit(OpCodes.Ldarg_0); scrollIl.Emit(OpCodes.Callvirt, Method(chartItem, "NeedsRedraw", 1)); scrollIl.Emit(OpCodes.Brtrue, failure);
        var left = Field(page, "windowLeft"); var top = Field(page, "windowTop");
        var changed = scrollIl.Create(OpCodes.Ldarg_0);
        PageField(left); scrollIl.Emit(OpCodes.Ldarg_1); scrollIl.Emit(OpCodes.Bne_Un, changed);
        PageField(top); scrollIl.Emit(OpCodes.Ldarg_2); scrollIl.Emit(OpCodes.Beq, unchanged);
        scrollIl.Append(changed); scrollIl.Emit(OpCodes.Ldc_I4_0); scrollIl.Emit(OpCodes.Stfld, valid);
        PageField(chart); PageField(left); scrollIl.Emit(OpCodes.Ldarg_1); scrollIl.Emit(OpCodes.Sub);
        PageField(top); scrollIl.Emit(OpCodes.Ldarg_2); scrollIl.Emit(OpCodes.Sub); scrollIl.Emit(OpCodes.Call, shift);
        StorePageField(left, 1); StorePageField(top, 2);
        PageField(chart); scrollIl.Emit(OpCodes.Ldarg_3); scrollIl.Emit(OpCodes.Ldc_I4_1); scrollIl.Emit(OpCodes.Add); scrollIl.Emit(OpCodes.Stfld, viewportWidth);
        PageField(chart); scrollIl.Emit(OpCodes.Ldarg, tryScroll.Parameters[3]); scrollIl.Emit(OpCodes.Ldc_I4_1); scrollIl.Emit(OpCodes.Add); scrollIl.Emit(OpCodes.Stfld, viewportHeight);
        PageField(chart); scrollIl.Emit(OpCodes.Ldc_I4_1); scrollIl.Emit(OpCodes.Stfld, reuse);
        var tryStart = scrollIl.Create(OpCodes.Ldarg_0); scrollIl.Append(tryStart);
        PageField(chart); scrollIl.Emit(OpCodes.Ldarg_0); scrollIl.Emit(OpCodes.Call, Method(page,"get_Window",0));
        PageField(margin); scrollIl.Emit(OpCodes.Callvirt, create); scrollIl.Emit(OpCodes.Stfld, image);
        var finallyStart = scrollIl.Create(OpCodes.Ldarg_0);
        var success = scrollIl.Create(OpCodes.Ldarg_0);
        scrollIl.Emit(OpCodes.Leave, success);
        scrollIl.Append(finallyStart); scrollIl.Emit(OpCodes.Ldfld, chart); scrollIl.Emit(OpCodes.Ldc_I4_0); scrollIl.Emit(OpCodes.Stfld, reuse); scrollIl.Emit(OpCodes.Endfinally);
        scrollIl.Append(success); ChartField(revision); scrollIl.Emit(OpCodes.Stfld, renderedRevision);
        scrollIl.Emit(OpCodes.Ldarg_0); scrollIl.Emit(OpCodes.Ldc_I4_1); scrollIl.Emit(OpCodes.Stfld, valid);
        scrollIl.Append(unchanged); scrollIl.Emit(OpCodes.Ret);
        scrollIl.Append(failure); scrollIl.Emit(OpCodes.Ret);
        tryScroll.Body.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Finally) {
            TryStart = tryStart, TryEnd = finallyStart, HandlerStart = finallyStart, HandlerEnd = success
        });

        // Keep the program's existing centering/clamping rules. If the cached
        // geometry is invalid, take the usual path which recomputes everything.
        var getImage = Method(page, "get_Image", 0);
        var getBufferedImage = NewMethod(page, "DaisyGetBufferedImage", getImage.ReturnType);
        var bufferedIl = getBufferedImage.Body.GetILProcessor();
        bufferedIl.Emit(OpCodes.Ldarg_0); bufferedIl.Emit(OpCodes.Ldfld, image); bufferedIl.Emit(OpCodes.Ret);
        var scrollViewport = NewMethod(program, "ScrollViewport", getImage.ReturnType, ts.Int32, ts.Int32, ts.Int32, ts.Int32);
        var scrollProgramIl = scrollViewport.Body.GetILProcessor();
        var rect = new VariableDefinition(rectangle); scrollViewport.Body.Variables.Add(rect); scrollViewport.Body.InitLocals = true;
        scrollProgramIl.Emit(OpCodes.Ldarg_0);
        foreach (var parameter in scrollViewport.Parameters) scrollProgramIl.Emit(OpCodes.Ldarg, parameter);
        scrollProgramIl.Emit(OpCodes.Call, Method(program,"GetCenteredRect",4)); scrollProgramIl.Emit(OpCodes.Stloc, rect);
        scrollProgramIl.Emit(OpCodes.Ldarg_0);
        foreach (string property in new[] {"Left","Top","Width","Height"}) {
            scrollProgramIl.Emit(OpCodes.Ldloca, rect); scrollProgramIl.Emit(OpCodes.Call, RectangleMethod(rectangle,"get_"+property,ts.Int32));
        }
        scrollProgramIl.Emit(OpCodes.Call, tryScroll);
        var fallback = scrollProgramIl.Create(OpCodes.Ldarg_0);
        scrollProgramIl.Emit(OpCodes.Brfalse, fallback);
        scrollProgramIl.Emit(OpCodes.Ldarg_0); scrollProgramIl.Emit(OpCodes.Call, getBufferedImage); scrollProgramIl.Emit(OpCodes.Ret);
        scrollProgramIl.Append(fallback);
        foreach (var parameter in scrollViewport.Parameters) scrollProgramIl.Emit(OpCodes.Ldarg, parameter);
        scrollProgramIl.Emit(OpCodes.Call, Method(program,"SetWindow",4)); scrollProgramIl.Emit(OpCodes.Pop);
        scrollProgramIl.Emit(OpCodes.Ldarg_0); scrollProgramIl.Emit(OpCodes.Call, getImage); scrollProgramIl.Emit(OpCodes.Ret);

        var gui = module.GetType("Flowgorithm.GUI");
        var editorUi = module.GetType("Flowgorithm.GUI/EditorUI");
        var scrollTo = NewMethod(editorUi, "DaisyScrollTo", ts.Void, ts.Int32, ts.Int32);
        var uiIl = scrollTo.Body.GetILProcessor();
        scrollTo.Body.InitLocals = true;
        var uiRect = new VariableDefinition(rectangle); scrollTo.Body.Variables.Add(uiRect);
        uiIl.Emit(OpCodes.Ldarg_0); uiIl.Emit(OpCodes.Call, Method(module.GetType("Flowgorithm.Main"),"get_Program",0));
        uiIl.Emit(OpCodes.Dup); uiIl.Emit(OpCodes.Callvirt, Method(page,"get_Window",0)); uiIl.Emit(OpCodes.Stloc, uiRect);
        uiIl.Emit(OpCodes.Ldarg_1); uiIl.Emit(OpCodes.Ldarg_2);
        foreach (string property in new[] {"Width","Height"}) { uiIl.Emit(OpCodes.Ldloca, uiRect); uiIl.Emit(OpCodes.Call, RectangleMethod(rectangle,"get_"+property,ts.Int32)); }
        uiIl.Emit(OpCodes.Callvirt, scrollViewport);
        uiIl.Emit(OpCodes.Call, Method(module.GetType("Flowgorithm.GUI/WindowFormUI"),"ContentUpdated",1)); uiIl.Emit(OpCodes.Ret);
        var position = Method(gui,"UpdateScreenPosition",2);
        position.Body = new MethodBody(position);
        var positionIl = position.Body.GetILProcessor();
        positionIl.Emit(OpCodes.Ldsfld, Field(gui,"Editor")); positionIl.Emit(OpCodes.Ldarg_0); positionIl.Emit(OpCodes.Ldarg_1);
        positionIl.Emit(OpCodes.Callvirt, scrollTo); positionIl.Emit(OpCodes.Ret);

        PatchWheel(module);
    }

    static void PatchWheel(ModuleDefinition module)
    {
        var editor = module.GetType("Flowgorithm.EditorForm");
        var ts = module.TypeSystem;
        var remainder = NewField(editor,"daisyWheelRemainder",ts.Int64);
        var wheel = Method(editor,"Editor_MouseWheel",2);
        var delta = wheel.Body.Instructions.Select(instruction => instruction.Operand).OfType<MethodReference>()
            .Single(reference => reference.Name == "get_Delta");
        var change = wheel.Body.Instructions.Select(instruction => instruction.Operand).OfType<MethodReference>()
            .Single(reference => reference.Name == "get_SmallChange");
        MethodDefinition Movement(string name, string bar, MethodReference smallChange, FieldDefinition carry)
        {
            var movement = NewMethod(editor, name, ts.Int32, ts.Int32);
            var il = movement.Body.GetILProcessor(); var total = new VariableDefinition(ts.Int64);
            movement.Body.Variables.Add(total); movement.Body.InitLocals = true;
            il.Emit(OpCodes.Ldarg_1); il.Emit(OpCodes.Conv_I8); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldfld, Field(editor, bar));
            il.Emit(OpCodes.Callvirt, smallChange); il.Emit(OpCodes.Conv_I8); il.Emit(OpCodes.Mul); il.Emit(OpCodes.Ldc_I8, 2L); il.Emit(OpCodes.Mul);
            il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldfld, carry); il.Emit(OpCodes.Add); il.Emit(OpCodes.Stloc, total);
            il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldloc, total); il.Emit(OpCodes.Ldc_I8, 120L); il.Emit(OpCodes.Rem); il.Emit(OpCodes.Stfld, carry);
            il.Emit(OpCodes.Ldloc, total); il.Emit(OpCodes.Ldc_I8, 120L); il.Emit(OpCodes.Div); il.Emit(OpCodes.Conv_I4); il.Emit(OpCodes.Ret);
            return movement;
        }
        var movement = Movement("DaisyWheelMovement", "vsPositionY", change, remainder);
        // Preserve the original sign-based Ctrl-zoom branch. Scroll using the
        // actual document viewport; scrollbar values can lag during a repaint.
        var horizontalType = module.GetType("Flowgorithm.CustomHorizontalScroll");
        var horizontalMovement = Movement("DaisyHorizontalWheelMovement", "hsPositionX",
            Method(horizontalType,"get_SmallChange",0), NewField(editor,"daisyHorizontalRemainder",ts.Int64));
        var scrollWheel = NewMethod(editor,"DaisyScrollWheel",ts.Void,ts.Int32,ts.Boolean);
        var scrollWheelIl = scrollWheel.Body.GetILProcessor(); scrollWheel.Body.InitLocals = true;
        var windowGetter = Method(module.GetType("Flowchart/Page"),"get_Window",0);
        var wheelRect = new VariableDefinition(windowGetter.ReturnType);
        var pixels = new VariableDefinition(ts.Int32); scrollWheel.Body.Variables.Add(wheelRect); scrollWheel.Body.Variables.Add(pixels);
        scrollWheelIl.Emit(OpCodes.Call,Method(module.GetType("Flowgorithm.Main"),"get_Program",0));
        scrollWheelIl.Emit(OpCodes.Callvirt,windowGetter); scrollWheelIl.Emit(OpCodes.Stloc,wheelRect);
        var vertical = scrollWheelIl.Create(OpCodes.Ldarg_0);
        var done = scrollWheelIl.Create(OpCodes.Ret);
        scrollWheelIl.Emit(OpCodes.Ldarg_2); scrollWheelIl.Emit(OpCodes.Brfalse,vertical);
        scrollWheelIl.Emit(OpCodes.Ldarg_0); scrollWheelIl.Emit(OpCodes.Ldarg_1); scrollWheelIl.Emit(OpCodes.Call,horizontalMovement); scrollWheelIl.Emit(OpCodes.Stloc,pixels);
        scrollWheelIl.Emit(OpCodes.Ldloc,pixels); scrollWheelIl.Emit(OpCodes.Brfalse,done);
        scrollWheelIl.Emit(OpCodes.Ldloca,wheelRect); scrollWheelIl.Emit(OpCodes.Call,RectangleMethod(wheelRect.VariableType,"get_Left",ts.Int32));
        scrollWheelIl.Emit(OpCodes.Ldloc,pixels); scrollWheelIl.Emit(OpCodes.Add);
        scrollWheelIl.Emit(OpCodes.Ldloca,wheelRect); scrollWheelIl.Emit(OpCodes.Call,RectangleMethod(wheelRect.VariableType,"get_Top",ts.Int32));
        var update = Method(module.GetType("Flowgorithm.GUI"),"UpdateScreenPosition",2);
        scrollWheelIl.Emit(OpCodes.Call,update); scrollWheelIl.Emit(OpCodes.Ret);
        scrollWheelIl.Append(vertical); scrollWheelIl.Emit(OpCodes.Ldarg_1); scrollWheelIl.Emit(OpCodes.Call,movement); scrollWheelIl.Emit(OpCodes.Stloc,pixels);
        scrollWheelIl.Emit(OpCodes.Ldloc,pixels); scrollWheelIl.Emit(OpCodes.Brfalse,done);
        scrollWheelIl.Emit(OpCodes.Ldloca,wheelRect); scrollWheelIl.Emit(OpCodes.Call,RectangleMethod(wheelRect.VariableType,"get_Left",ts.Int32));
        scrollWheelIl.Emit(OpCodes.Ldloca,wheelRect); scrollWheelIl.Emit(OpCodes.Call,RectangleMethod(wheelRect.VariableType,"get_Top",ts.Int32));
        scrollWheelIl.Emit(OpCodes.Ldloc,pixels); scrollWheelIl.Emit(OpCodes.Sub); scrollWheelIl.Emit(OpCodes.Call,update); scrollWheelIl.Append(done);
        var wheelIl = wheel.Body.GetILProcessor();
        var scrollStart = wheel.Body.Instructions.Single(instruction => instruction.Operand is FieldReference reference && reference.Name == "hsPositionX").Previous;
        var scrollEnd = wheel.Body.Instructions.Single(instruction => instruction.Operand is MethodReference reference && reference.Name == "UpdateScreenPosition");
        var scrollReturn = scrollEnd.Next;
        for (var instruction = scrollStart.Next; instruction != scrollReturn;) {
            var next = instruction.Next; wheelIl.Remove(instruction); instruction = next;
        }
        scrollStart.OpCode = OpCodes.Ldarg_0;
        foreach (var instruction in new[] { wheelIl.Create(OpCodes.Ldarg_2), wheelIl.Create(OpCodes.Callvirt,delta), wheelIl.Create(OpCodes.Ldc_I4_0), wheelIl.Create(OpCodes.Call,scrollWheel) })
            wheelIl.InsertBefore(scrollReturn,instruction);

        // Cocoa trackpads also generate horizontal deltas. WinForms has no
        // horizontal MouseWheel event, so handle its standard window message
        // in the editor form and retain the base WndProc for other messages.
        var directory = Path.GetDirectoryName(module.FileName)!;
        using var forms = ModuleDefinition.ReadModule(Path.Combine(directory, "System.Windows.Forms.dll"));
        using var primitives = ModuleDefinition.ReadModule(Path.Combine(directory, "System.Windows.Forms.Primitives.dll"));
        var baseProc = module.ImportReference(Method(forms.GetType("System.Windows.Forms.Form"),"WndProc",1));
        var messageType = primitives.GetType("System.Windows.Forms.Message");
        var msg = module.ImportReference(Method(messageType,"get_Msg",0));
        var wparam = module.ImportReference(Method(messageType,"get_WParam",0));
        var result = module.ImportReference(Method(messageType,"set_Result",1));
        var containsFocus = module.ImportReference(Method(forms.GetType("System.Windows.Forms.Control"),"get_ContainsFocus",0));
        var toInt64 = new MethodReference("ToInt64", ts.Int64, ts.IntPtr) { HasThis = true };
        var proc = new MethodDefinition("WndProc", MethodAttributes.Family | MethodAttributes.Virtual | MethodAttributes.HideBySig, ts.Void);
        proc.Parameters.Add(new ParameterDefinition(baseProc.Parameters[0].ParameterType));
        proc.Overrides.Add(baseProc); editor.Methods.Add(proc); proc.Body.InitLocals = true;
        var pointer = new VariableDefinition(ts.IntPtr); proc.Body.Variables.Add(pointer);
        var procIl = proc.Body.GetILProcessor(); var baseCall = procIl.Create(OpCodes.Ldarg_0);
        procIl.Emit(OpCodes.Ldarg_1); procIl.Emit(OpCodes.Call, msg); procIl.Emit(OpCodes.Ldc_I4, 0x20e); procIl.Emit(OpCodes.Bne_Un, baseCall);
        procIl.Emit(OpCodes.Ldarg_0); procIl.Emit(OpCodes.Call, containsFocus); procIl.Emit(OpCodes.Brfalse, baseCall);
        procIl.Emit(OpCodes.Ldarg_0); procIl.Emit(OpCodes.Ldarg_1); procIl.Emit(OpCodes.Call,wparam); procIl.Emit(OpCodes.Stloc,pointer);
        procIl.Emit(OpCodes.Ldloca,pointer); procIl.Emit(OpCodes.Call,toInt64); procIl.Emit(OpCodes.Ldc_I4,16); procIl.Emit(OpCodes.Shr); procIl.Emit(OpCodes.Conv_I2);
        procIl.Emit(OpCodes.Ldc_I4_1); procIl.Emit(OpCodes.Call,scrollWheel);
        procIl.Emit(OpCodes.Ldarg_1); procIl.Emit(OpCodes.Ldc_I4_0); procIl.Emit(OpCodes.Conv_I); procIl.Emit(OpCodes.Call,result); procIl.Emit(OpCodes.Ret);
        procIl.Append(baseCall); procIl.Emit(OpCodes.Ldarg_1); procIl.Emit(OpCodes.Call,baseProc); procIl.Emit(OpCodes.Ret);
    }
}
