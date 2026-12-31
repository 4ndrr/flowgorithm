using Mono.Cecil;
using Mono.Cecil.Cil;

// Return to the WinForms message loop between bounded full-speed batches.
static class ExecutionSlices
{
    public static void Apply(ModuleDefinition module)
    {
        var gui = module.GetType("Flowgorithm.GUI");
        var editor = module.GetType("Flowgorithm.EditorForm");
        var execute = gui.Methods.Single(method => method.Name == "execute");
        var fullRun = gui.Methods.Single(method => method.Name == "fullRun");
        var tickCount = new MethodReference("get_TickCount64", module.TypeSystem.Int64,
            new TypeReference("System", "Environment", module, module.TypeSystem.CoreLibrary));
        var deadline = new VariableDefinition(module.TypeSystem.Int64);
        execute.Body.Variables.Add(deadline);
        execute.Body.InitLocals = true;
        var il = execute.Body.GetILProcessor();
        // The prelude refreshes controls and colours. Start the execution
        // budget after that work, so even an expensive repaint cannot reduce
        // every full-speed batch to a single statement.
        var loop = execute.Body.Instructions.Single(instruction => instruction.Operand == fullRun);
        foreach (var instruction in new[] {
            il.Create(OpCodes.Call, tickCount),
            il.Create(OpCodes.Ldc_I8, 50L),
            il.Create(OpCodes.Add),
            il.Create(OpCodes.Stloc, deadline)
        }) il.InsertBefore(loop, instruction);

        var backEdge = execute.Body.Instructions.Single(instruction => instruction.OpCode == OpCodes.Brfalse && instruction.Operand == loop);
        var afterLoop = backEdge.Next;
        backEdge.OpCode = OpCodes.Brtrue;
        backEdge.Operand = afterLoop;
        var cursor = backEdge;
        foreach (var instruction in new[] {
            il.Create(OpCodes.Call, tickCount),
            il.Create(OpCodes.Ldloc, deadline),
            il.Create(OpCodes.Blt, loop)
        }) {
            il.InsertAfter(cursor, instruction);
            cursor = instruction;
        }

        // A variable assignment can request an immediate watch-window
        // refresh. At full speed the batch epilogue already refreshes it.
        // Leave the per-statement updates in single-step and slower modes.
        var watch = execute.Body.Instructions.Single(instruction =>
            instruction.Operand is MethodReference { Name: "NotifyRunState" } &&
            instruction.Previous.Previous.Operand is FieldReference { Name: "VariableWatch" });
        var loadWatch = watch.Previous.Previous;
        var watchField = (FieldReference)loadWatch.Operand;
        loadWatch.OpCode = OpCodes.Call;
        loadWatch.Operand = fullRun;
        il.InsertAfter(loadWatch, il.Create(OpCodes.Brtrue, watch.Next));
        il.InsertAfter(loadWatch.Next, il.Create(OpCodes.Ldsfld, watchField));

        // The interpreter calls Application.DoEvents after every internal
        // operation. A nested Cocoa message loop is expensive, and repeatedly
        // pumping it while a statement is in progress causes reentrancy.
        // Keep a bounded pump for a single unusually expensive statement.
        var program = module.GetType("Stm/Program");
        var statement = program.Methods.Single(method => method.Name == "ExecuteStatement");
        var pumpCall = statement.Body.Instructions.Single(instruction =>
            instruction.Operand is MethodReference { Name: "DoEvents", DeclaringType.Name: "Application" });
        var doEvents = (MethodReference)pumpCall.Operand;
        var nextPump = new FieldDefinition("nextExecutionMessagePump", FieldAttributes.Private | FieldAttributes.Static,
            module.TypeSystem.Int64);
        program.Fields.Add(nextPump);
        var pump = new MethodDefinition("PumpExecutionMessages", MethodAttributes.Private | MethodAttributes.Static,
            module.TypeSystem.Void);
        program.Methods.Add(pump);
        var now = new VariableDefinition(module.TypeSystem.Int64);
        pump.Body.Variables.Add(now);
        pump.Body.InitLocals = true;
        var pumpIL = pump.Body.GetILProcessor();
        var pumpReturn = pumpIL.Create(OpCodes.Ret);
        pumpIL.Emit(OpCodes.Call, tickCount);
        pumpIL.Emit(OpCodes.Stloc, now);
        pumpIL.Emit(OpCodes.Ldloc, now);
        pumpIL.Emit(OpCodes.Ldsfld, nextPump);
        pumpIL.Emit(OpCodes.Blt, pumpReturn);
        pumpIL.Emit(OpCodes.Ldloc, now);
        pumpIL.Emit(OpCodes.Ldc_I8, 50L);
        pumpIL.Emit(OpCodes.Add);
        pumpIL.Emit(OpCodes.Stsfld, nextPump);
        pumpIL.Emit(OpCodes.Call, doEvents);
        pumpIL.Append(pumpReturn);
        pumpCall.Operand = pump;

        // Reuse the editor's existing single-shot execution timer. Schedule
        // only after execution returns to a safe statement boundary.
        var timer = editor.Fields.Single(field => field.Name == "timerExecute");
        var notify = editor.Methods.Single(method => method.Name == "NotifyRunState");
        MethodReference TimerMethod(string name) => notify.Body.Instructions
            .Select(instruction => instruction.Operand)
            .OfType<MethodReference>().First(method => method.Name == name);
        var schedule = new MethodDefinition("ScheduleFullSpeedContinuation",
            MethodAttributes.Assembly | MethodAttributes.HideBySig, module.TypeSystem.Void);
        editor.Methods.Add(schedule);
        il = schedule.Body.GetILProcessor();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldfld, timer);
        il.Emit(OpCodes.Ldc_I4, 1);
        il.Emit(OpCodes.Callvirt, TimerMethod("set_Interval"));
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldfld, timer);
        il.Emit(OpCodes.Callvirt, TimerMethod("Start"));
        il.Emit(OpCodes.Ret);

        var view = module.GetType("Flowgorithm.GUI/WindowFormUI").Fields.Single(field => field.Name == "ViewScreen");
        var editorField = gui.Fields.Single(field => field.Name == "Editor");
        var wait = gui.Fields.Single(field => field.Name == "WaitForInput");
        var continuation = new MethodDefinition("ScheduleFullSpeedContinuationIfNeeded",
            MethodAttributes.Private | MethodAttributes.Static, module.TypeSystem.Void);
        gui.Methods.Add(continuation);
        il = continuation.Body.GetILProcessor();
        var ret = il.Create(OpCodes.Ret);
        var discard = il.Create(OpCodes.Pop);
        il.Emit(OpCodes.Call, fullRun);
        il.Emit(OpCodes.Brfalse, ret);
        il.Emit(OpCodes.Ldsfld, wait);
        il.Emit(OpCodes.Brtrue, ret);
        il.Emit(OpCodes.Ldsfld, editorField);
        il.Emit(OpCodes.Ldfld, view);
        il.Emit(OpCodes.Isinst, editor);
        il.Emit(OpCodes.Dup);
        il.Emit(OpCodes.Brfalse, discard);
        il.Emit(OpCodes.Call, schedule);
        il.Emit(OpCodes.Br, ret);
        il.Append(discard);
        il.Append(ret);

        // Continue is also used after a console input has been submitted.
        // Both entry points must schedule the remainder of an unfinished batch.
        foreach (var method in gui.Methods.Where(method => method.Name is "Run" or "Continue"))
        {
            il = method.Body.GetILProcessor();
            var end = method.Body.Instructions.Last();
            if (end.OpCode != OpCodes.Ret) throw new InvalidDataException("Unexpected execution epilogue.");
            end.OpCode = OpCodes.Call;
            end.Operand = continuation;
            il.InsertAfter(end, il.Create(OpCodes.Ret));
        }
    }
}
