using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace OpenRace;

internal static class LedAssemblyPatch
{
    private const string LedType =
        "Race_Hub_Scripts.SimSportsDevices.DataObjects.HumanInterfaceObjects.HIO_LED";

    internal static void Apply(ModuleDefinition module)
    {
        // Cecil can resolve enum constants in other Unity DLLs while writing this
        // module. The launcher can start RaceHub with a different working directory.
        string? assemblyDirectory = Path.GetDirectoryName(module.FileName);
        if (!string.IsNullOrEmpty(assemblyDirectory) && module.AssemblyResolver is BaseAssemblyResolver resolver)
            resolver.AddSearchDirectory(assemblyDirectory);

        TypeDefinition service = module.GetType(RaceHubHook.WheelServiceType)
            ?? throw new InvalidOperationException("RaceHub wheel service was not found.");
        FieldDefinition wheel = service.Fields.Single(field => field.Name == "_steeringWheel");
        MethodDefinition send = service.Methods.Single(method =>
            method.Name == "SetAllLedColorsOnWheel" && !method.HasParameters);
        var instructions = send.Body.Instructions;
        Instruction setColor = instructions.Single(instruction =>
            instruction.Operand is MethodReference call && call.Name == "SetColor" &&
            call.DeclaringType.FullName == LedType && call.Parameters.Count == 1);
        Instruction loopExit = instructions.Single(instruction =>
            (instruction.OpCode.Code == Code.Blt || instruction.OpCode.Code == Code.Blt_S) &&
            instruction.Offset > setColor.Offset && instruction.Operand is Instruction loopStart &&
            loopStart.Offset < setColor.Offset && instruction.Previous.Operand is MethodReference count &&
            count.Name == "get_Count" && count.DeclaringType is GenericInstanceType list &&
            list.GenericArguments.Count == 1 && list.GenericArguments[0].FullName == LedType);

        // Resolve Action<object> directly in the target metadata. Importing it through Mono
        // reflection can read Assembly.CodeBase, which fails on some Windows paths.
        var actionDefinition = new TypeReference("System", "Action`1", module, module.TypeSystem.CoreLibrary);
        var argument = new GenericParameter("T", actionDefinition);
        actionDefinition.GenericParameters.Add(argument);
        var action = new GenericInstanceType(actionDefinition);
        action.GenericArguments.Add(module.TypeSystem.Object);
        var invoke = new MethodReference("Invoke", module.TypeSystem.Void, action) { HasThis = true };
        invoke.Parameters.Add(new ParameterDefinition(argument));

        var callback = new FieldDefinition(RaceHubHook.CallbackField, FieldAttributes.Private | FieldAttributes.Static, action);
        service.Fields.Add(callback);

        // On loop completion the wheel holds RaceHub's colors. Apply any overrides before
        // the original code reads those LED colors and encodes the USB packet.
        ILProcessor il = send.Body.GetILProcessor();
        Instruction resume = loopExit.Next;
        Instruction loadWheel = il.Create(OpCodes.Ldarg_0);
        Instruction[] hook =
        {
            il.Create(OpCodes.Ldsfld, callback),
            il.Create(OpCodes.Dup),
            il.Create(OpCodes.Brtrue_S, loadWheel),
            il.Create(OpCodes.Pop),
            il.Create(OpCodes.Br_S, resume),
            loadWheel,
            il.Create(OpCodes.Ldfld, wheel),
            il.Create(OpCodes.Callvirt, invoke)
        };
        foreach (Instruction instruction in hook)
            il.InsertBefore(resume, instruction);
    }
}
