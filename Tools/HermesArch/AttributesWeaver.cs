using Unity.CompilationPipeline.Common.ILPostProcessing;
using Mono.Cecil.Cil;
using System.Linq;
using Mono.Cecil;
using System.IO;

namespace Plugins.HermesArch.IL
{
    public class AttributesWeaver : ILPostProcessor
    {
        public override ILPostProcessor GetInstance()
        {
            return this;
        }

        public override bool WillProcess(ICompiledAssembly compiledAssembly)
        {
            return compiledAssembly.Name == Constants.BaseAssembly || 
                   compiledAssembly.References.Any(reference => reference.Contains(Constants.HermesAssembly));
        }
        
        public override ILPostProcessResult Process(ICompiledAssembly compiledAssembly)
        {
            using HermesAssemblyResolver resolver = new (compiledAssembly);

            AssemblyDefinition assembly = CreateAssembly(compiledAssembly, resolver);
            
            ModuleDefinition module = assembly.MainModule;
            EncapsulateFields(module);
            
            TypeDefinition bootstrapper = GetBootstrapper(module);
            if (bootstrapper == null)
            {
                return CloseProcess(assembly);
            }

            MethodDefinition bootstrapperMethod = GetOrCreateMethod(bootstrapper, module, Constants.BootstrapperMethodName);
            MethodDefinition initializeMethod = GetOrCreateMethod(bootstrapper, module, Constants.InitializeMethodName);
            MethodDefinition injectionMethod = GetOrCreateMethod(bootstrapper, module, Constants.InjectionMethodName);

            WeaveBootstrapConnections(bootstrapperMethod, initializeMethod, injectionMethod);
            WeaveInitializeMethod(initializeMethod, bootstrapper, module);

            TypeDefinition[] definitions = FindDefinitions(new TypeDefinitionInfo
            {
                CompiledAssembly = compiledAssembly,
                Resolver = resolver,
                Namespaces = new[] { Constants.ResourcesNamespace, Constants.BootstrapArchitectNamespace }
            });
            
            if (definitions[0] == null || definitions[1] == null)
                return CloseProcess(assembly);
            
            TypeDefinition resourcesDefinition = definitions[0];
            TypeDefinition bootstrapArchitectDefinition = definitions[1];

            MethodReference resourcesLoadMethod = module.ImportReference(
                resourcesDefinition!.Methods.First(m => 
                    m.Name == Constants.ResourcesLoadMethod && 
                    m.Parameters.Count == 1 &&
                    m.HasGenericParameters));
            
            MethodReference resourcesLoadByNameMethod = module.ImportReference(
                bootstrapArchitectDefinition!.Methods.First(m => 
                    m.Name == Constants.GetResourcesByName && 
                    m.Parameters.Count == 1 &&
                    m.HasGenericParameters));
            
            MethodReference resourcesLoadByTypeNameMethod = module.ImportReference(
                bootstrapArchitectDefinition!.Methods.First(m => 
                    m.Name == Constants.GetResourcesByTypeName && 
                    m.Parameters.Count == 1 &&
                    m.HasGenericParameters));
            
            MethodReference getSceneReferencesMethod = module.ImportReference(
                bootstrapArchitectDefinition!.Methods.First(m =>
                    m.Name == Constants.GetSceneReferencesMethod &&
                    m.Parameters.Count == 4 &&
                    m.HasGenericParameters));

            MethodReference getDontDestroyOnLoadSceneReferencesMethod = module.ImportReference(
                bootstrapArchitectDefinition!.Methods.First(m =>
                    m.Name == Constants.GetDontDestroyOnLoadSceneReferencesMethod &&
                    m.Parameters.Count == 4 &&
                    m.HasGenericParameters));

            MethodReference firstOrDefaultMethod = module.ImportReference(
                bootstrapArchitectDefinition!.Methods.First(m =>
                    m.Name == Constants.FirstOrDefaultMethod &&
                    m.Parameters.Count == 1 &&
                    m.HasGenericParameters));

            ILProcessor imIl = injectionMethod.Body.GetILProcessor();
            Instruction imFirst = injectionMethod.Body.Instructions.First();
            
            foreach (FieldDefinition field in bootstrapper.Fields)
            {
                TypeDefinition fieldType = field.FieldType.Resolve();

                if (fieldType == null) continue;

#region Self Injecting In Game Logic

                foreach (CustomAttribute attribute in field.CustomAttributes)
                {
                    WeavingContext ctx = new()
                    {
                        Il = imIl,
                        First = imFirst,
                        Module = module,
                        Field = field
                    };
                    
                    switch (attribute.AttributeType.Name)
                    {
                        case Constants.FromResourcesAttribute:
                        {
                            string name = attribute.ConstructorArguments.Count > 0 ? attribute.ConstructorArguments[0].Value?.ToString() : null;
                            string path = attribute.ConstructorArguments.Count > 1 ? attribute.ConstructorArguments[1].Value?.ToString() : null;

                            string finalName = name ?? ctx.Field.FieldType.Name;
                                
                            if (path != null)
                                WeaveFromResourcesAttribute(ctx, resourcesLoadMethod, $"{path}/{finalName}", true);
                            else if (name != null)
                                WeaveFromResourcesAttribute(ctx, resourcesLoadByNameMethod, finalName, true);
                            else
                                WeaveFromResourcesAttribute(ctx, resourcesLoadByTypeNameMethod, finalName, true);
                        }
                            break;

                        case Constants.FromSceneAttribute:
                            WeaveSceneQuery(ctx, attribute, getSceneReferencesMethod, firstOrDefaultMethod, true);
                            break;
                        
                        case Constants.FromDDOLAttribute:
                            WeaveSceneQuery(ctx, attribute, getDontDestroyOnLoadSceneReferencesMethod, firstOrDefaultMethod, true);
                            break;
                    }
                }

#endregion

                bool hasInitialize = fieldType.CustomAttributes.Any(a => a.AttributeType.Name == Constants.InitializeAttributeName);
                if (!hasInitialize) continue;
                
                foreach (FieldDefinition classField in fieldType.Fields)
                {
                    foreach (CustomAttribute attribute in classField.CustomAttributes)
                    {
                        WeavingContext ctx = new()
                        {
                            Il = imIl,
                            First = imFirst,
                            Module = module,
                            Field = field,
                            ClassField = classField
                        };

                        switch (attribute.AttributeType.Name)
                        {
                            case Constants.FromBootAttribute:
                                WeaveFromBootAttribute(ctx, bootstrapper);
                                break;

                            case Constants.FromResourcesAttribute:
                            {
                                string name = attribute.ConstructorArguments.Count > 0 ? attribute.ConstructorArguments[0].Value?.ToString() : null;
                                string path = attribute.ConstructorArguments.Count > 1 ? attribute.ConstructorArguments[1].Value?.ToString() : null;

                                string finalName = name ?? ctx.ClassField.FieldType.Name;
                                
                                if (path != null)
                                    WeaveFromResourcesAttribute(ctx, resourcesLoadMethod, $"{path}/{finalName}");
                                else if (name != null)
                                    WeaveFromResourcesAttribute(ctx, resourcesLoadByNameMethod, finalName);
                                else
                                    WeaveFromResourcesAttribute(ctx, resourcesLoadByTypeNameMethod, finalName);
                            }
                                break;

                            case Constants.FromSceneAttribute:
                                WeaveSceneQuery(ctx, attribute, getSceneReferencesMethod, firstOrDefaultMethod);
                                break;

                            case Constants.FromDDOLAttribute:
                                WeaveSceneQuery(ctx, attribute, getDontDestroyOnLoadSceneReferencesMethod, firstOrDefaultMethod);
                                break;
                        }
                    }
                }
            }

            return CloseProcess(assembly);
        }
        
        void WeaveBootstrapConnections(MethodDefinition bootstrapperMethod, params MethodDefinition[] methods)
        {
            ILProcessor bmIl = bootstrapperMethod.Body.GetILProcessor();
            Instruction bmFirst = bootstrapperMethod.Body.Instructions.First();

            foreach (MethodDefinition method in methods)
            {
                bmIl.InsertBefore(bmFirst, bmIl.Create(OpCodes.Ldarg_0));
                bmIl.InsertBefore(bmFirst, bmIl.Create(OpCodes.Callvirt, method));
            }
        }
        
        void WeaveFromBootAttribute(WeavingContext ctx, TypeDefinition bootstrapper)
        {
            FieldDefinition matchingField = bootstrapper.Fields
                .FirstOrDefault(f => f.FieldType.FullName == ctx.ClassField.FieldType.FullName);

            if (matchingField == null) return;

            FieldReference classFieldRef = ctx.Module.ImportReference(ctx.ClassField);
            FieldReference matchingFieldRef = ctx.Module.ImportReference(matchingField);
            FieldReference fieldRef = ctx.Module.ImportReference(ctx.Field);

            ctx.Il.InsertBefore(ctx.First, ctx.Il.Create(OpCodes.Ldarg_0));
            ctx.Il.InsertBefore(ctx.First, ctx.Il.Create(OpCodes.Ldfld, fieldRef));
            ctx.Il.InsertBefore(ctx.First, ctx.Il.Create(OpCodes.Ldarg_0));
            ctx.Il.InsertBefore(ctx.First, ctx.Il.Create(OpCodes.Ldfld, matchingFieldRef));
            ctx.Il.InsertBefore(ctx.First, ctx.Il.Create(OpCodes.Stfld, classFieldRef));
        }

        void WeaveFromResourcesAttribute(WeavingContext ctx, MethodReference loadMethod, string resourcesName, bool selfInjecting = false)
        {
            FieldDefinition genericFieldType = selfInjecting ? ctx.Field : ctx.ClassField;
            
            GenericInstanceMethod genericLoad = new(loadMethod);
            genericLoad.GenericArguments.Add(ctx.Module.ImportReference(genericFieldType.FieldType));

            FieldReference fieldRef = ctx.Module.ImportReference(ctx.Field);
            FieldReference targetFieldRef = selfInjecting ? fieldRef : ctx.Module.ImportReference(ctx.ClassField);
            
            ctx.Il.InsertBefore(ctx.First, ctx.Il.Create(OpCodes.Ldarg_0));
            
            if (!selfInjecting)
                ctx.Il.InsertBefore(ctx.First, ctx.Il.Create(OpCodes.Ldfld, fieldRef));
            
            ctx.Il.InsertBefore(ctx.First, ctx.Il.Create(OpCodes.Ldstr, resourcesName));
            ctx.Il.InsertBefore(ctx.First, ctx.Il.Create(OpCodes.Call, genericLoad));
            ctx.Il.InsertBefore(ctx.First, ctx.Il.Create(OpCodes.Stfld, targetFieldRef));
        }
        

        void WeaveSceneQuery(WeavingContext ctx, CustomAttribute attribute, MethodReference arrayMethod, MethodReference firstOrDefaultMethod, bool selfInjecting = false)
        {
            string objectName = attribute.ConstructorArguments.Count > 0 ? attribute.ConstructorArguments[0].Value?.ToString() : null;
            string tagName = attribute.ConstructorArguments.Count > 1 ? attribute.ConstructorArguments[1].Value?.ToString() : null;
            string layerName = attribute.ConstructorArguments.Count > 2 ? attribute.ConstructorArguments[2].Value?.ToString() : null;
            int layerIndex = attribute.ConstructorArguments.Count > 3 ? (int)attribute.ConstructorArguments[3].Value : -1;

            FieldDefinition genericFieldType = selfInjecting ? ctx.Field : ctx.ClassField;
            
            bool isArray = genericFieldType.FieldType is ArrayType;
            TypeReference elementType = isArray
                ? ((ArrayType)genericFieldType.FieldType).ElementType
                : genericFieldType.FieldType;

            GenericInstanceMethod genericArrayMethod = new(arrayMethod);
            genericArrayMethod.GenericArguments.Add(ctx.Module.ImportReference(elementType));

            FieldReference fieldRef = ctx.Module.ImportReference(ctx.Field);
            
            ctx.Il.InsertBefore(ctx.First, ctx.Il.Create(OpCodes.Ldarg_0));
            if (!selfInjecting)
                ctx.Il.InsertBefore(ctx.First, ctx.Il.Create(OpCodes.Ldfld, fieldRef));
            
            ctx.Il.InsertBefore(ctx.First, objectName != null ? ctx.Il.Create(OpCodes.Ldstr, objectName) : ctx.Il.Create(OpCodes.Ldnull));
            ctx.Il.InsertBefore(ctx.First, tagName != null ? ctx.Il.Create(OpCodes.Ldstr, tagName) : ctx.Il.Create(OpCodes.Ldnull));
            ctx.Il.InsertBefore(ctx.First, layerName != null ? ctx.Il.Create(OpCodes.Ldstr, layerName) : ctx.Il.Create(OpCodes.Ldnull));
            ctx.Il.InsertBefore(ctx.First, ctx.Il.Create(OpCodes.Ldc_I4, layerIndex));
            
            ctx.Il.InsertBefore(ctx.First, ctx.Il.Create(OpCodes.Call, genericArrayMethod));
            
            if (!isArray)
            {
                GenericInstanceMethod genericFirstOrDefault = new(firstOrDefaultMethod);
                genericFirstOrDefault.GenericArguments.Add(ctx.Module.ImportReference(elementType));
                ctx.Il.InsertBefore(ctx.First, ctx.Il.Create(OpCodes.Call, genericFirstOrDefault));
            }

            FieldReference targetFieldRef = selfInjecting ? fieldRef : ctx.Module.ImportReference(ctx.ClassField);
            ctx.Il.InsertBefore(ctx.First, ctx.Il.Create(OpCodes.Stfld, targetFieldRef));
        }

        void WeaveInitializeMethod(MethodDefinition initializeMethod, TypeDefinition bootstrapper, ModuleDefinition module)
        {
            ILProcessor il = initializeMethod.Body.GetILProcessor();
            Instruction ilFirst = initializeMethod.Body.Instructions.First();
            
            foreach (FieldDefinition field in bootstrapper.Fields)
            {
                TypeDefinition fieldType = field.FieldType.Resolve();

                if (fieldType == null) continue;

                bool hasInitialize = fieldType.CustomAttributes
                    .Any(a => a.AttributeType.Name == Constants.InitializeAttributeName);
        
                if (!hasInitialize) continue;
                
                MethodDefinition ctor = fieldType.Methods.FirstOrDefault(m => m.IsConstructor && !m.HasParameters);
                if (ctor == null) continue;

                MethodReference ctorRef = module.ImportReference(ctor);
                FieldReference fieldRef = module.ImportReference(field);

                
                il.InsertBefore(ilFirst, il.Create(OpCodes.Ldarg_0));
                il.InsertBefore(ilFirst, il.Create(OpCodes.Newobj, ctorRef));
                il.InsertBefore(ilFirst, il.Create(OpCodes.Stfld, fieldRef));
            }
        }
        
        AssemblyDefinition CreateAssembly(ICompiledAssembly compiledAssembly, IAssemblyResolver resolver)
        {
            MemoryStream peIn = new(compiledAssembly.InMemoryAssembly.PeData);
            MemoryStream pdbIn = new(compiledAssembly.InMemoryAssembly.PdbData);
            
            AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(peIn, new ReaderParameters
            {
                AssemblyResolver = resolver,
                ReadingMode = ReadingMode.Immediate,
                ReadSymbols = true,
                SymbolStream = pdbIn,
                SymbolReaderProvider = new PortablePdbReaderProvider()
            });
            
            return assembly;
        }

        MethodDefinition GetOrCreateMethod(TypeDefinition targetClass, ModuleDefinition module, string methodName, MethodAttributes attributes = MethodAttributes.Public | MethodAttributes.HideBySig)
        {
            MethodDefinition methodDefinition = targetClass.Methods
                .FirstOrDefault(m => m.Name == methodName);

            if (methodDefinition == null)
            {
                methodDefinition = new MethodDefinition(methodName, attributes, module.TypeSystem.Void);
                methodDefinition.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));

                targetClass.Methods.Add(methodDefinition);
            }

            return methodDefinition;
        }

        /// <summary>
        /// Encapsulates all fields marked with HermesFieldAttribute to public
        /// </summary>
        /// <param name="module"></param>
        void EncapsulateFields(ModuleDefinition module)
        {
            foreach (TypeDefinition type in module.Types)
            {
                foreach (FieldDefinition field in type.Fields)
                {
                    bool hasHermesAttr = field.CustomAttributes
                        .Any(a => Constants.HermesFieldAttributes.Contains(a.AttributeType.Name));
                
                    if (!hasHermesAttr) continue;
                    
                    field.IsPrivate = false;
                    field.IsPublic = true;
                }
            }
        }

        ILPostProcessResult CloseProcess(AssemblyDefinition assembly)
        {
            MemoryStream peOut = new ();
            MemoryStream pdbOut = new ();
            
            assembly.Write(peOut, new WriterParameters
            {
                WriteSymbols = true,
                SymbolWriterProvider = new PortablePdbWriterProvider(),
                SymbolStream = pdbOut,
            });
            
            return new ILPostProcessResult(
                new InMemoryAssembly(peOut.ToArray(), pdbOut.ToArray()));
        }
        
        TypeDefinition GetBootstrapper(ModuleDefinition module)
        {
            return module.Types
                .FirstOrDefault(t => t.Interfaces
                    .Any(i => i.InterfaceType.Name == Constants.GameBootstrapperInterface));
        }
        
        TypeDefinition[] FindDefinitions(TypeDefinitionInfo info)
        {
            TypeDefinition[] definitions = new TypeDefinition[info.Namespaces.Length];
            
            foreach (string reference in info.CompiledAssembly.References)
            {
                AssemblyDefinition refAssembly = info.Resolver.Resolve(
                    AssemblyNameReference.Parse(
                        Path.GetFileNameWithoutExtension(reference)));
    
                if (refAssembly == null) continue;

                foreach (TypeDefinition typeDefinition in refAssembly.MainModule.Types)
                {
                    for (int i = 0; i < info.Namespaces.Length; i++)
                    {
                        string targetNamespace = info.Namespaces[i]; 
                        if (targetNamespace == null) continue;
                        
                        if (typeDefinition.FullName == targetNamespace)
                        {
                            definitions[i] = typeDefinition;
                            info.Namespaces[i] = null;
                            break;
                        }
                    }
                }

                if (info.Namespaces.All(d => d == null))
                    break;
            }

            return definitions;
        }
    }
}