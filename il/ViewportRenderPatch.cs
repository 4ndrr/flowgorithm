using Mono.Cecil;
using Mono.Cecil.Cil;

// Keep absolute drawing bounds after layout. During scrolling, translate and
// draw only the visible children. Large containers use a vertical interval
// index in the existing managed helper assembly.
static class ViewportRenderPatch
{
    static MethodDefinition Method(TypeDefinition type, string name, int count) =>
        type.Methods.Single(method => method.Name == name && method.Parameters.Count == count);
    static FieldDefinition Field(TypeDefinition type, string name) =>
        type.Fields.Single(field => field.Name == name);
    static FieldDefinition NewField(TypeDefinition type, string name, TypeReference fieldType)
    {
        var field = new FieldDefinition(name, FieldAttributes.Assembly, fieldType);
        type.Fields.Add(field); return field;
    }
    static MethodDefinition NewMethod(TypeDefinition type, string name, TypeReference result, params TypeReference[] args)
    {
        var method = new MethodDefinition(name, MethodAttributes.Assembly | MethodAttributes.HideBySig, result);
        foreach (var arg in args) method.Parameters.Add(new ParameterDefinition(arg));
        type.Methods.Add(method); return method;
    }
    static MethodReference RectMethod(TypeReference rectangle, string name, TypeReference result, params TypeReference[] args)
    {
        var method = new MethodReference(name, result, rectangle) { HasThis = true };
        foreach (var arg in args) method.Parameters.Add(new ParameterDefinition(arg));
        return method;
    }
    public static void Apply(ModuleDefinition module, FieldDefinition reuse, FieldDefinition viewport)
    {
        var canvas = module.GetType("Vector/Canvas");
        var item = module.GetType("Vector/VectorItem");
        var ts = module.TypeSystem;
        var window = Field(item,"Window");
        var rect = window.FieldType;
        var absolute = NewField(item,"daisyAbsoluteWindow",rect);
        var helperPath = Path.Combine(Path.GetDirectoryName(module.FileName)!, "NativeMenus.dll");
        if (!File.Exists(helperPath)) helperPath = Path.Combine(Path.GetDirectoryName(helperPath)!, "..", "NativeMenus.dll");
        using var helper = ModuleDefinition.ReadModule(helperPath);
        var helperType = helper.GetType("ViewportIndex");
        var indexType = module.ImportReference(helperType);
        MethodReference Helper(string name, int count) => module.ImportReference(Method(helperType,name,count));
        var query = Helper("Query",2);
        var translate = Helper("Translate",3);
        var intersects = Helper("Intersects",3);
        var indexField = NewField(canvas,"daisyViewportIndex",indexType);
        var orderValid = NewField(canvas,"daisyViewportOrderValid",ts.Boolean);
        var calc = Method(canvas,"CalculateRegions",5);
        var itemCalc = Method(item,"CalculateRegions",5);
        var itemIl = itemCalc.Body.GetILProcessor();
        var end = itemCalc.Body.Instructions.Last();
        // Window already includes the negative viewport origin. Remove it
        // to retain the precise absolute drawing rectangle, including margins.
        foreach (var instruction in new[] {
            itemIl.Create(OpCodes.Ldarg_0), itemIl.Create(OpCodes.Ldarg_0), itemIl.Create(OpCodes.Ldfld,window),
            itemIl.Create(OpCodes.Ldarg_1), itemIl.Create(OpCodes.Neg), itemIl.Create(OpCodes.Ldarg_2), itemIl.Create(OpCodes.Neg),
            itemIl.Create(OpCodes.Call,translate), itemIl.Create(OpCodes.Stfld,absolute)
        }) itemIl.InsertBefore(end,instruction);
        foreach (var method in new[] {calc,Method(canvas,"Clear",0),Method(canvas,"Add",1)}) {
            var il = method.Body.GetILProcessor(); var first = method.Body.Instructions.First();
            foreach (var instruction in new[] {il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldnull),il.Create(OpCodes.Stfld,indexField),
                il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldc_I4_0),il.Create(OpCodes.Stfld,orderValid)}) il.InsertBefore(first,instruction);
        }
        var list = Field(canvas,"items");
        var getItem = Method(list.FieldType.Resolve(),"get_Item",1);
        var getCount = calc.Body.Instructions.Select(instruction => instruction.Operand).OfType<MethodReference>()
            .Single(reference => reference.Name == "get_Count");
        var draw = Method(canvas,"Draw",1);
        var drawItem = Method(item,"Draw",1);
        var sort = Method(canvas,"Sort",0);
        var left = RectMethod(rect,"get_Left",ts.Int32);
        var top = RectMethod(rect,"get_Top",ts.Int32);
        var visible = NewMethod(canvas,"DaisyDrawVisibleChild",ts.Void,item,canvas,rect,ts.Int32);
        var vi = visible.Body.GetILProcessor(); var done = vi.Create(OpCodes.Ret);
        vi.Emit(OpCodes.Ldarg_1); vi.Emit(OpCodes.Ldfld,absolute);
        vi.Emit(OpCodes.Ldarg_3); vi.Emit(OpCodes.Ldarg,visible.Parameters[3]); vi.Emit(OpCodes.Call,intersects); vi.Emit(OpCodes.Brfalse,done);
        vi.Emit(OpCodes.Ldarg_1); vi.Emit(OpCodes.Ldarg_1); vi.Emit(OpCodes.Ldfld,absolute);
        vi.Emit(OpCodes.Ldarga,visible.Parameters[2]); vi.Emit(OpCodes.Call,left); vi.Emit(OpCodes.Neg);
        vi.Emit(OpCodes.Ldarga,visible.Parameters[2]); vi.Emit(OpCodes.Call,top); vi.Emit(OpCodes.Neg);
        vi.Emit(OpCodes.Call,translate); vi.Emit(OpCodes.Stfld,window);
        vi.Emit(OpCodes.Ldarg_1); vi.Emit(OpCodes.Ldarg_2); vi.Emit(OpCodes.Callvirt,drawItem); vi.Append(done);

        var indexedDraw = NewMethod(canvas,"DaisyDrawViewport",ts.Void,canvas);
        var ilDraw = indexedDraw.Body.GetILProcessor(); indexedDraw.Body.InitLocals = true;
        var view = new VariableDefinition(rect);
        var padding = new VariableDefinition(ts.Int32);
        var count = new VariableDefinition(ts.Int32);
        var cursor = new VariableDefinition(ts.Int32);
        var bounds = new VariableDefinition(new ArrayType(rect));
        var indices = new VariableDefinition(new ArrayType(ts.Int32));
        foreach (var variable in new[] {view,padding,count,cursor,bounds,indices}) indexedDraw.Body.Variables.Add(variable);
        ilDraw.Emit(OpCodes.Ldarg_1); ilDraw.Emit(OpCodes.Ldfld,viewport); ilDraw.Emit(OpCodes.Stloc,view);
        ilDraw.Emit(OpCodes.Ldarg_1); ilDraw.Emit(OpCodes.Callvirt,Method(canvas,"get_Scale",0));
        ilDraw.Emit(OpCodes.Ldc_I4,16); ilDraw.Emit(OpCodes.Mul); ilDraw.Emit(OpCodes.Stloc,padding);
        // The root and every visible child use the same absolute origin.
        ilDraw.Emit(OpCodes.Ldarg_0); ilDraw.Emit(OpCodes.Ldarg_0); ilDraw.Emit(OpCodes.Ldfld,absolute);
        ilDraw.Emit(OpCodes.Ldloca,view); ilDraw.Emit(OpCodes.Call,left); ilDraw.Emit(OpCodes.Neg);
        ilDraw.Emit(OpCodes.Ldloca,view); ilDraw.Emit(OpCodes.Call,top); ilDraw.Emit(OpCodes.Neg);
        ilDraw.Emit(OpCodes.Call,translate); ilDraw.Emit(OpCodes.Stfld,window);
        var haveOrder = ilDraw.Create(OpCodes.Ldarg_0);
        ilDraw.Emit(OpCodes.Ldarg_0); ilDraw.Emit(OpCodes.Ldfld,orderValid); ilDraw.Emit(OpCodes.Brtrue,haveOrder);
        ilDraw.Emit(OpCodes.Ldarg_0); ilDraw.Emit(OpCodes.Call,sort);
        ilDraw.Emit(OpCodes.Ldarg_0); ilDraw.Emit(OpCodes.Ldc_I4_1); ilDraw.Emit(OpCodes.Stfld,orderValid);
        ilDraw.Append(haveOrder); ilDraw.Emit(OpCodes.Ldfld,list); ilDraw.Emit(OpCodes.Callvirt,getCount); ilDraw.Emit(OpCodes.Stloc,count);
        var small = ilDraw.Create(OpCodes.Ldc_I4_0);
        ilDraw.Emit(OpCodes.Ldloc,count); ilDraw.Emit(OpCodes.Ldc_I4,64); ilDraw.Emit(OpCodes.Blt,small);
        var queryStart = ilDraw.Create(OpCodes.Ldarg_0);
        ilDraw.Emit(OpCodes.Ldarg_0); ilDraw.Emit(OpCodes.Ldfld,indexField); ilDraw.Emit(OpCodes.Brtrue,queryStart);
        ilDraw.Emit(OpCodes.Ldloc,count); ilDraw.Emit(OpCodes.Newarr,rect); ilDraw.Emit(OpCodes.Stloc,bounds);
        ilDraw.Emit(OpCodes.Ldc_I4_0); ilDraw.Emit(OpCodes.Stloc,cursor);
        var collectCheck = ilDraw.Create(OpCodes.Ldloc,cursor);
        var collectLoop = ilDraw.Create(OpCodes.Ldloc,bounds);
        ilDraw.Emit(OpCodes.Br,collectCheck);
        ilDraw.Append(collectLoop); ilDraw.Emit(OpCodes.Ldloc,cursor);
        ilDraw.Emit(OpCodes.Ldarg_0); ilDraw.Emit(OpCodes.Ldfld,list); ilDraw.Emit(OpCodes.Ldloc,cursor);
        ilDraw.Emit(OpCodes.Callvirt,getItem); ilDraw.Emit(OpCodes.Ldfld,absolute); ilDraw.Emit(OpCodes.Stelem_Any,rect);
        ilDraw.Emit(OpCodes.Ldloc,cursor); ilDraw.Emit(OpCodes.Ldc_I4_1); ilDraw.Emit(OpCodes.Add); ilDraw.Emit(OpCodes.Stloc,cursor);
        ilDraw.Append(collectCheck); ilDraw.Emit(OpCodes.Ldloc,count); ilDraw.Emit(OpCodes.Blt,collectLoop);
        ilDraw.Emit(OpCodes.Ldarg_0); ilDraw.Emit(OpCodes.Ldloc,bounds); ilDraw.Emit(OpCodes.Newobj,Helper(".ctor",1)); ilDraw.Emit(OpCodes.Stfld,indexField);
        ilDraw.Append(queryStart); ilDraw.Emit(OpCodes.Ldfld,indexField); ilDraw.Emit(OpCodes.Ldloc,view); ilDraw.Emit(OpCodes.Ldloc,padding);
        ilDraw.Emit(OpCodes.Callvirt,query); ilDraw.Emit(OpCodes.Stloc,indices);
        ilDraw.Emit(OpCodes.Ldc_I4_0); ilDraw.Emit(OpCodes.Stloc,cursor);
        var indexCheck = ilDraw.Create(OpCodes.Ldloc,cursor);
        var indexLoop = ilDraw.Create(OpCodes.Ldarg_0);
        ilDraw.Emit(OpCodes.Br,indexCheck);
        ilDraw.Append(indexLoop); ilDraw.Emit(OpCodes.Ldarg_0); ilDraw.Emit(OpCodes.Ldfld,list);
        ilDraw.Emit(OpCodes.Ldloc,indices); ilDraw.Emit(OpCodes.Ldloc,cursor); ilDraw.Emit(OpCodes.Ldelem_I4); ilDraw.Emit(OpCodes.Callvirt,getItem);
        ilDraw.Emit(OpCodes.Ldarg_1); ilDraw.Emit(OpCodes.Ldloc,view); ilDraw.Emit(OpCodes.Ldloc,padding); ilDraw.Emit(OpCodes.Call,visible);
        ilDraw.Emit(OpCodes.Ldloc,cursor); ilDraw.Emit(OpCodes.Ldc_I4_1); ilDraw.Emit(OpCodes.Add); ilDraw.Emit(OpCodes.Stloc,cursor);
        ilDraw.Append(indexCheck); ilDraw.Emit(OpCodes.Ldloc,indices); ilDraw.Emit(OpCodes.Ldlen); ilDraw.Emit(OpCodes.Conv_I4); ilDraw.Emit(OpCodes.Blt,indexLoop);
        ilDraw.Emit(OpCodes.Ret);
        ilDraw.Append(small); ilDraw.Emit(OpCodes.Stloc,cursor);
        var smallCheck = ilDraw.Create(OpCodes.Ldloc,cursor); var smallLoop = ilDraw.Create(OpCodes.Ldarg_0);
        ilDraw.Emit(OpCodes.Br,smallCheck);
        ilDraw.Append(smallLoop); ilDraw.Emit(OpCodes.Ldarg_0); ilDraw.Emit(OpCodes.Ldfld,list); ilDraw.Emit(OpCodes.Ldloc,cursor); ilDraw.Emit(OpCodes.Callvirt,getItem);
        ilDraw.Emit(OpCodes.Ldarg_1); ilDraw.Emit(OpCodes.Ldloc,view); ilDraw.Emit(OpCodes.Ldloc,padding); ilDraw.Emit(OpCodes.Call,visible);
        ilDraw.Emit(OpCodes.Ldloc,cursor); ilDraw.Emit(OpCodes.Ldc_I4_1); ilDraw.Emit(OpCodes.Add); ilDraw.Emit(OpCodes.Stloc,cursor);
        ilDraw.Append(smallCheck); ilDraw.Emit(OpCodes.Ldloc,count); ilDraw.Emit(OpCodes.Blt,smallLoop); ilDraw.Emit(OpCodes.Ret);
        var drawIl = draw.Body.GetILProcessor(); var drawFirst = draw.Body.Instructions.First();
        foreach (var instruction in new[] {drawIl.Create(OpCodes.Ldarg_1),drawIl.Create(OpCodes.Ldfld,reuse),drawIl.Create(OpCodes.Brfalse,drawFirst),
            drawIl.Create(OpCodes.Ldarg_0),drawIl.Create(OpCodes.Ldarg_1),drawIl.Create(OpCodes.Call,indexedDraw),drawIl.Create(OpCodes.Ret)})
            drawIl.InsertBefore(drawFirst,instruction);

        // Execution's auto-scroll is the one consumer of WindowArea outside
        // drawing. Use the absolute bounds even for an off-screen statement.
        MethodDefinition absoluteArea = null;
        foreach (string typeName in new[] {"Statement","ForLoop","Function","IfBranch","WhileLoop","DoLoop"}) {
            var type = module.GetType("Stm/"+typeName);
            var original = Method(type,"get_WindowArea",0);
            var method = new MethodDefinition("DaisyAbsoluteWindowArea", original.Attributes & ~MethodAttributes.SpecialName, rect);
            type.Methods.Add(method);
            var body = method.Body.GetILProcessor();
            foreach (var instruction in original.Body.Instructions) {
                if (instruction.OpCode == OpCodes.Ldfld && instruction.Operand is FieldReference field)
                    body.Emit(OpCodes.Ldfld,field.Name == "Window" && field.DeclaringType.FullName == item.FullName ? absolute : field);
                else if (instruction.OpCode == OpCodes.Ldarg_0 || instruction.OpCode == OpCodes.Ret) body.Emit(instruction.OpCode);
                else throw new InvalidDataException("Unexpected statement window bounds.");
            }
            if (absoluteArea == null) absoluteArea = method;
        }
        var current = Method(module.GetType("Stm/Program"),"SetWindowCurrentStatement",1);
        var areaCall = current.Body.Instructions.Single(instruction => instruction.Operand is MethodReference reference && reference.Name == "get_WindowArea");
        areaCall.Operand = absoluteArea ?? throw new InvalidDataException("Missing statement window bounds.");
        // Preserve the rest of the original method, which converts its result
        // from viewport-relative to absolute, by compensating for that origin.
        var currentIl = current.Body.GetILProcessor();
        var rawArea = new VariableDefinition(rect); var currentViewport = new VariableDefinition(rect);
        current.Body.Variables.Add(rawArea); current.Body.Variables.Add(currentViewport); current.Body.InitLocals = true;
        var afterArea = areaCall.Next;
        var getWindow = Method(module.GetType("Flowchart/Page"),"get_Window",0);
        foreach (var instruction in new[] {currentIl.Create(OpCodes.Stloc,rawArea),currentIl.Create(OpCodes.Ldarg_0),currentIl.Create(OpCodes.Call,getWindow),
            currentIl.Create(OpCodes.Stloc,currentViewport),currentIl.Create(OpCodes.Ldloc,rawArea),
            currentIl.Create(OpCodes.Ldloca,currentViewport),currentIl.Create(OpCodes.Call,left),currentIl.Create(OpCodes.Neg),
            currentIl.Create(OpCodes.Ldloca,currentViewport),currentIl.Create(OpCodes.Call,top),currentIl.Create(OpCodes.Neg),currentIl.Create(OpCodes.Call,translate)})
            currentIl.InsertBefore(afterArea,instruction);
    }
}
