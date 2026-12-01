using System.Collections.Generic;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Signals.SourceGenerator;

internal static class SignalsSourceView
{
    internal static void GenerateSignalSource(this SourceProductionContext ctx, SignalSymbolGroup symbolGroup)
    {
        ctx.GenerateFieldsClass(symbolGroup);
        ctx.GenerateRegisterClass(symbolGroup);
        ctx.GenerateClass(symbolGroup);
        ctx.GenerateAttributes(symbolGroup);
    }

    static void GenerateClass(this SourceProductionContext ctx, SignalSymbolGroup symbolGroup)
    {
        StringBuilder sb = new();
        sb.AppendLine($"namespace {Constants.SignalsNamespace}");
        sb.AppendLine("{");
        sb.AppendLine($"public static partial class {symbolGroup.ClassName}");
        sb.AppendLine("{");

        foreach (var symbol in symbolGroup.Interfaces)
        {
            foreach (var member in symbol.GetMembers())
            {
                if (member is not IMethodSymbol method) continue;

                string parameters = "";
                string arguments = "";
                foreach (var p in method.Parameters)
                {
                    if (parameters != "") parameters += ", ";
                    parameters += $"{p.Type.ToDisplayString()} {p.Name}";

                    if (arguments != "") arguments += ", ";
                    arguments += p.Name;
                }

                string returnType = method.ReturnType.ToDisplayString();
                string fieldName = GetFieldName(method);

                sb.AppendLine($"    public static {returnType} {method.Name}({parameters})");
                sb.AppendLine("    {");
                sb.AppendLine(returnType == "void"
                    ? $"        {fieldName}?.Invoke({arguments});"
                    : $"        return {fieldName} == null ? default : {fieldName}.Invoke({arguments});");
                sb.AppendLine("    }");
            }
        }

        sb.AppendLine("}");
        sb.AppendLine("}");

        SourceText targetSourceText = SourceText.From(sb.ToString().Format(), Encoding.UTF8);
        ctx.AddSource($"{symbolGroup.ClassName}.g.cs", targetSourceText);
    }

    static void GenerateFieldsClass(this SourceProductionContext ctx, SignalSymbolGroup symbolGroup)
    {
        StringBuilder sb = new();
        sb.AppendLine("using System;");
        sb.AppendLine("");
        sb.AppendLine($"namespace {Constants.SignalsNamespace}");
        sb.AppendLine("{");
        sb.AppendLine($"public static partial class {symbolGroup.ClassName}");
        sb.AppendLine("{");

        foreach (var symbol in symbolGroup.Interfaces)
        {
            foreach (var member in symbol.GetMembers())
            {
                if (member is not IMethodSymbol method) continue;

                sb.AppendLine($"    static {GetDelegateType(method)} {GetFieldName(method)};");
            }
        }

        sb.AppendLine("}");
        sb.AppendLine("}");

        SourceText targetSourceText = SourceText.From(sb.ToString().Format(), Encoding.UTF8);
        ctx.AddSource($"{symbolGroup.ClassName}Core.g.cs", targetSourceText);
    }

    static void GenerateRegisterClass(this SourceProductionContext ctx, SignalSymbolGroup symbolGroup)
    {
        StringBuilder sb = new();
        sb.AppendLine("using System;");
        sb.AppendLine("using System.ComponentModel;");
        sb.AppendLine("");
        sb.AppendLine($"namespace {Constants.SignalsNamespace}");
        sb.AppendLine("{");
        sb.AppendLine($"public static partial class {symbolGroup.ClassName}");
        sb.AppendLine("{");

        foreach (var symbol in symbolGroup.Interfaces)
        {
            foreach (var member in symbol.GetMembers())
            {
                if (member is not IMethodSymbol method) continue;

                string fieldName = GetFieldName(method);
                string delegateType = GetDelegateType(method);
                string paramName = method.Name.LowerFirst();

                sb.AppendLine("    [EditorBrowsable(EditorBrowsableState.Never)]");
                sb.AppendLine($"    public static void {method.Name}Register({delegateType} {paramName})");
                sb.AppendLine("    {");
                sb.AppendLine($"        {fieldName} += {paramName};");
                sb.AppendLine("    }");
                sb.AppendLine("");
                sb.AppendLine("    [EditorBrowsable(EditorBrowsableState.Never)]");
                sb.AppendLine($"    public static void {method.Name}Unregister({delegateType} {paramName})");
                sb.AppendLine("    {");
                sb.AppendLine($"        {fieldName} -= {paramName};");
                sb.AppendLine("    }");
            }
        }

        sb.AppendLine("}");
        sb.AppendLine("}");

        SourceText targetSourceText = SourceText.From(sb.ToString().Format(), Encoding.UTF8);
        ctx.AddSource($"{symbolGroup.ClassName}Register.g.cs", targetSourceText);
    }

    static string GetFieldName(IMethodSymbol method)
    {
        string fieldName = "_" + method.Name.LowerFirst();

        foreach (var p in method.Parameters)
            fieldName += p.Type.Name.UpperFirst();

        if (method.ReturnType.SpecialType != SpecialType.System_Void)
            fieldName += method.ReturnType.Name.UpperFirst();

        return fieldName;
    }

    static string GetDelegateType(IMethodSymbol method)
    {
        string returnType = method.ReturnType.ToDisplayString();

        List<string> paramTypes = new();
        foreach (var p in method.Parameters)
            paramTypes.Add(p.Type.ToDisplayString());

        if (returnType == "void")
            return paramTypes.Count > 0 ? $"Action<{string.Join(", ", paramTypes)}>" : "Action";

        paramTypes.Add(returnType);
        return $"Func<{string.Join(", ", paramTypes)}>";
    }



    /// <summary>
    /// Generates the attributes that are used to mark methods as signals.
    /// </summary>
    /// <param name="ctx"></param>
    /// <param name="symbolGroup"></param>
    static void GenerateAttributes(this SourceProductionContext ctx, SignalSymbolGroup symbolGroup)
    {
        HashSet<string> attributes = new();
        
        StringBuilder sb = new();
        sb.AppendLine("using UnityEngine.Scripting;");
        sb.AppendLine("using System;");
        sb.AppendLine("");
        sb.AppendLine($"namespace {Constants.SignalsNamespace}");
        sb.AppendLine("{");
        sb.AppendLine("[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]");
        sb.AppendLine($"public class {Constants.SignalsMethodAttributeName} : PreserveAttribute " + "{" + "}");
        sb.AppendLine("");

        foreach (var symbol in symbolGroup.Interfaces)
        {
            foreach (var member in symbol.GetMembers())
            {
                if (member is not IMethodSymbol method) continue;
                if (!attributes.Add(method.Name)) continue;

                List<string> parameterDescriptions = new();
                foreach (var p in method.Parameters)
                    parameterDescriptions.Add($"{p.Type.ToDisplayString()} {p.Name}");

                string parametersSummary = parameterDescriptions.Count > 0
                    ? string.Join(", ", parameterDescriptions)
                    : "none";

                sb.AppendLine("/// <summary>");
                sb.AppendLine($"/// Type: {method.ReturnType.Name}<br/>");
                sb.AppendLine($"/// Parameters ({method.Parameters.Length}): {parametersSummary}");
                sb.AppendLine("/// </summary>");
                sb.AppendLine("[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]");
                sb.AppendLine($"public class {method.Name}Attribute : {Constants.SignalsMethodAttributeName} " + "{" + "}");
                sb.AppendLine("");
            }
        }

        sb.AppendLine("}");

        SourceText targetSourceText = SourceText.From(sb.ToString().Format(), Encoding.UTF8);
        ctx.AddSource($"{Constants.AttributesClass}.g.cs", targetSourceText);
    }
}