using Mono.Cecil;
using Mono.Cecil.Cil;

// DAISY's GDI+ image storage lives outside the managed heap. Tell the GC
// about large bitmaps so replacing chart buffers does not accumulate native
// allocations while the small managed wrappers wait for finalization.
static class ImageMemoryPressure
{
    public static void Apply(ModuleDefinition module, string path)
    {
        var image = module.GetType("System.Drawing.Image");
        var pressure = new FieldDefinition("daisyNativeBytes", FieldAttributes.Private, module.TypeSystem.Int64);
        image.Fields.Add(pressure);
        var gcType = image.Methods.Single(method => method.Name == "Dispose" && method.Parameters.Count == 0)
            .Body.Instructions.Select(instruction => instruction.Operand).OfType<MethodReference>()
            .Single(method => method.Name == "SuppressFinalize").DeclaringType;

        MethodReference GCMethod(string name)
        {
            var method = new MethodReference(name, module.TypeSystem.Void, gcType);
            method.Parameters.Add(new ParameterDefinition(module.TypeSystem.Int64));
            return method;
        }

        var account = new MethodDefinition("AccountNativeBitmap", MethodAttributes.Private,
            module.TypeSystem.Void);
        image.Methods.Add(account);
        account.Body.InitLocals = true;
        var bytes = new VariableDefinition(module.TypeSystem.Int64);
        account.Body.Variables.Add(bytes);
        var il = account.Body.GetILProcessor();
        var done = il.Create(OpCodes.Ret);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldfld, pressure);
        il.Emit(OpCodes.Brtrue, done);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Call, image.Methods.Single(method => method.Name == "get_Width"));
        il.Emit(OpCodes.Conv_I8);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Call, image.Methods.Single(method => method.Name == "get_Height"));
        il.Emit(OpCodes.Conv_I8);
        il.Emit(OpCodes.Mul);
        il.Emit(OpCodes.Ldc_I4_4);
        il.Emit(OpCodes.Conv_I8);
        il.Emit(OpCodes.Mul);
        il.Emit(OpCodes.Stloc, bytes);
        // Small icons do not warrant the extra GC bookkeeping.
        il.Emit(OpCodes.Ldloc, bytes);
        il.Emit(OpCodes.Ldc_I8, 262144L);
        il.Emit(OpCodes.Blt, done);
        il.Emit(OpCodes.Ldloc, bytes);
        il.Emit(OpCodes.Call, GCMethod("AddMemoryPressure"));
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldloc, bytes);
        il.Emit(OpCodes.Stfld, pressure);
        il.Append(done);

        var release = new MethodDefinition("ReleaseNativeBitmapPressure", MethodAttributes.Private,
            module.TypeSystem.Void);
        image.Methods.Add(release);
        il = release.Body.GetILProcessor();
        done = il.Create(OpCodes.Ret);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldfld, pressure);
        il.Emit(OpCodes.Brfalse, done);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldfld, pressure);
        il.Emit(OpCodes.Call, GCMethod("RemoveMemoryPressure"));
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldc_I4_0);
        il.Emit(OpCodes.Conv_I8);
        il.Emit(OpCodes.Stfld, pressure);
        il.Append(done);

        var set = image.Methods.Single(method => method.Name == "SetNativeImage");
        var finish = set.Body.Instructions.Last();
        if (finish.OpCode != OpCodes.Ret) throw new InvalidDataException("Unexpected image initialization.");
        il = set.Body.GetILProcessor();
        il.InsertBefore(finish, il.Create(OpCodes.Ldarg_0));
        il.InsertBefore(finish, il.Create(OpCodes.Call, account));

        // The existing finally clears the owned native handle for both manual
        // disposal and finalization. Balance the GC accounting in that path.
        var dispose = image.Methods.Single(method => method.Name == "Dispose" && method.Parameters.Count == 1);
        var endFinally = dispose.Body.Instructions.Single(instruction => instruction.OpCode == OpCodes.Endfinally);
        il = dispose.Body.GetILProcessor();
        il.InsertBefore(endFinally, il.Create(OpCodes.Ldarg_0));
        il.InsertBefore(endFinally, il.Create(OpCodes.Call, release));
        module.Write(path + ".patched");
        File.Move(path + ".patched", path, true);
    }
}
