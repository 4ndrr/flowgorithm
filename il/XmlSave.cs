using Mono.Cecil;
using Mono.Cecil.Cil;

// The XML writer originally concatenates the entire accumulated body for each
// child. Keep its exact formatting and escaping, but append children linearly.
static class XmlSave
{
    public static void Apply(ModuleDefinition module)
    {
        var node = module.GetType("SimpleXML.Node");
        var method = node.Methods.Single(item => item.Name == "ToString" && item.Parameters.Count == 1);
        var code = method.Body.Instructions;
        var child = code.Single(instruction => instruction.Operand is MethodReference reference &&
            reference.Name == "ToString" && reference.DeclaringType.FullName == node.FullName &&
            reference.Parameters.Count == 1);
        var append = child.Next;
        var store = append.Next;
        var loop = code.Single(instruction => instruction.OpCode == OpCodes.Blt_S &&
            instruction.Operand is Instruction target && target.OpCode == OpCodes.Ldloc_1);
        var load = (Instruction)loop.Operand;
        var entryJump = load.Previous;
        var headerStore = entryJump.Previous.Previous.Previous;
        if (append.Operand is not MethodReference concat || concat.Name != "Concat" ||
            concat.Parameters.Count != 2 || store.OpCode != OpCodes.Stloc_1 ||
            headerStore.OpCode != OpCodes.Stloc_1 || entryJump.OpCode != OpCodes.Br_S ||
            loop.Next.OpCode != OpCodes.Ldc_I4_5)
            throw new InvalidDataException("Unexpected XML child serialization loop.");

        var builderType = new TypeReference("System.Text", "StringBuilder", module, module.TypeSystem.CoreLibrary);
        var constructor = new MethodReference(".ctor", module.TypeSystem.Void, builderType) { HasThis = true };
        constructor.Parameters.Add(new ParameterDefinition(module.TypeSystem.String));
        var appendString = new MethodReference("Append", builderType, builderType) { HasThis = true };
        appendString.Parameters.Add(new ParameterDefinition(module.TypeSystem.String));
        var finish = new MethodReference("ToString", module.TypeSystem.String, builderType) { HasThis = true };
        var builder = new VariableDefinition(builderType);
        method.Body.Variables.Add(builder);
        method.Body.InitLocals = true;
        var il = method.Body.GetILProcessor();
        il.InsertAfter(headerStore, il.Create(OpCodes.Ldloc_1));
        il.InsertAfter(headerStore.Next, il.Create(OpCodes.Newobj, constructor));
        il.InsertAfter(headerStore.Next.Next, il.Create(OpCodes.Stloc, builder));
        load.OpCode = OpCodes.Ldloc;
        load.Operand = builder;
        append.OpCode = OpCodes.Callvirt;
        append.Operand = appendString;
        store.OpCode = OpCodes.Pop;
        var closingTag = loop.Next;
        il.InsertBefore(closingTag, il.Create(OpCodes.Ldloc, builder));
        il.InsertBefore(closingTag, il.Create(OpCodes.Callvirt, finish));
        il.InsertBefore(closingTag, il.Create(OpCodes.Stloc_1));
    }
}
