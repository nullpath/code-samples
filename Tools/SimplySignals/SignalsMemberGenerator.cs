using Mono.Cecil.Cil;
using Mono.Cecil;

namespace SimplySignals.IL
{
    internal static class SignalsMemberGenerator
    {
        internal static void GenerateClassStructure(this SignalMemberInstruction signalInstruction, ModuleDefinition module)
        {
            foreach (SignalMemberDefinition member in signalInstruction.MemberDefinitions)
            {
                member.ConstructorMethod.InsertRegistrationCall(module, member.SourceMethod, member.RegistryMethod);
                member.DestructorMethod.InsertRegistrationCall(module, member.SourceMethod, member.UnRegistryMethod);
            }
        }

        static void InsertRegistrationCall(this MethodDefinition target, ModuleDefinition module, MethodDefinition sourceMethod, MethodReference registryMethod)
        {
            ILProcessor il = target.Body.GetILProcessor();
            Instruction first = il.Body.Instructions[0];

            MethodReference delegateConstructor = module.GetDelegateConstructor(sourceMethod.ReturnType, sourceMethod.Parameters);
            Instruction newFirst = il.Create(sourceMethod.IsStatic ? OpCodes.Ldnull : OpCodes.Ldarg_0);

            il.InsertBefore(first, newFirst);
            il.InsertBefore(first, il.Create(OpCodes.Ldftn, sourceMethod));
            il.InsertBefore(first, il.Create(OpCodes.Newobj, delegateConstructor));
            il.InsertBefore(first, il.Create(OpCodes.Call, registryMethod));

            foreach (ExceptionHandler handler in target.Body.ExceptionHandlers)
            {
                if (handler.HandlerType == ExceptionHandlerType.Finally && handler.TryStart == first)
                    handler.TryStart = newFirst;
            }
        }
    }
}