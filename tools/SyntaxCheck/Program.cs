// Syntax-only C# check for the Unity sources (no Unity needed). It does NOT resolve types or Unity APIs,
// so a pass means "parses cleanly", not "compiles in Unity".
using System;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

internal static class Program
{
    private static int Main(string[] args)
    {
        string root = args.Length > 0 ? args[0] : ".";
        var options = new CSharpParseOptions(LanguageVersion.Latest, preprocessorSymbols: new[] { "UNITY_EDITOR", "UNITY_ANDROID", "UNITY_2022_3_OR_NEWER", "UNITY_6000_0_OR_NEWER" });
        var files = Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories).OrderBy(f => f).ToArray();
        int errors = 0;
        foreach (var file in files)
        {
            var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(file), options, file);
            foreach (var d in tree.GetDiagnostics().Where(x => x.Severity == DiagnosticSeverity.Error))
            {
                errors++;
                Console.WriteLine($"{d.Location.GetLineSpan()}: {d.Id}: {d.GetMessage()}");
            }
        }
        Console.WriteLine($"Parsed {files.Length} C# files, {errors} syntax error(s).");
        return errors == 0 ? 0 : 1;
    }
}
