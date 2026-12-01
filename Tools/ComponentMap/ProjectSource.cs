using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace QuietGrove.ComponentMap
{
    /// <summary>
    /// 스크립트 루트의 게임 코드(테스트 제외)를 한 컴파일로 묶는다.
    /// Unity와 패키지 DLL을 참조로 붙여 게임 코드의 타입을 정확히 해석한다.
    /// </summary>
    public sealed class ProjectSource
    {
        private const string SCRIPT_ROOT = "Project/Assets/Scripts";
        private const string TESTS_FOLDER = "Tests";
        private const string PROJECT_PREFIX = "QuietGrove";

        private ProjectSource(string scriptRoot, CSharpCompilation compilation, List<string> warnings)
        {
            ScriptRoot = scriptRoot;
            Compilation = compilation;
            Warnings = warnings;
        }

        public string ScriptRoot { get; }

        public CSharpCompilation Compilation { get; }

        public List<string> Warnings { get; }

        public static ProjectSource Load(string repositoryRoot)
        {
            List<string> warnings = new List<string>();
            string scriptRoot = Path.Combine(repositoryRoot, SCRIPT_ROOT);
            CSharpParseOptions parseOptions = new CSharpParseOptions(LanguageVersion.CSharp9, preprocessorSymbols: new[] { "UNITY_EDITOR" });

            List<SyntaxTree> trees = new List<SyntaxTree>();
            foreach (string path in Directory.EnumerateFiles(scriptRoot, "*.cs", SearchOption.AllDirectories))
            {
                string relativePath = GetRelativePath(scriptRoot, path);
                if (relativePath.StartsWith(TESTS_FOLDER + "/", StringComparison.Ordinal))
                {
                    continue;
                }

                trees.Add(CSharpSyntaxTree.ParseText(File.ReadAllText(path), parseOptions, path));
            }

            List<MetadataReference> references = LoadReferences(repositoryRoot, warnings);
            CSharpCompilation compilation = CSharpCompilation.Create(
                "QuietGrove.ComponentMap.Source",
                trees,
                references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));

            int errorCount = compilation.GetDiagnostics().Count(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
            if (errorCount > 0)
            {
                warnings.Add($"게임 코드를 해석하는 중 컴파일 오류 {errorCount}개. 해석하지 못한 곳은 표에서 빠진다.");
            }

            return new ProjectSource(scriptRoot, compilation, warnings);
        }

        /// <summary>
        /// 스크립트 루트 아래의 상대 경로를 '/' 구분자로 돌려준다.
        /// </summary>
        public static string GetRelativePath(string scriptRoot, string path)
        {
            return Path.GetRelativePath(scriptRoot, path).Replace('\\', '/');
        }

        private static List<MetadataReference> LoadReferences(string repositoryRoot, List<string> warnings)
        {
            List<string> paths = new List<string>();

            string trustedAssemblies = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES");
            paths.AddRange(trustedAssemblies.Split(Path.PathSeparator));

            string managedFolder = FindUnityManagedFolder(repositoryRoot);
            if (managedFolder == null)
            {
                warnings.Add("Unity 에디터 설치 폴더를 찾지 못해 UnityEngine 참조 없이 해석한다.");
            }
            else
            {
                paths.AddRange(Directory.EnumerateFiles(Path.Combine(managedFolder, "UnityEngine"), "*.dll"));
                string editorDll = Path.Combine(managedFolder, "UnityEditor.dll");
                if (File.Exists(editorDll))
                {
                    paths.Add(editorDll);
                }
            }

            string scriptAssemblies = Path.Combine(repositoryRoot, "Project/Library/ScriptAssemblies");
            if (Directory.Exists(scriptAssemblies))
            {
                foreach (string path in Directory.EnumerateFiles(scriptAssemblies, "*.dll"))
                {
                    if (!Path.GetFileName(path).StartsWith(PROJECT_PREFIX, StringComparison.Ordinal))
                    {
                        paths.Add(path);
                    }
                }
            }
            else
            {
                warnings.Add("Project/Library/ScriptAssemblies가 없어 패키지 참조 없이 해석한다. 에디터로 한 번 연 뒤 실행한다.");
            }

            foreach (string path in Directory.EnumerateFiles(Path.Combine(repositoryRoot, "Project/Assets"), "*.dll", SearchOption.AllDirectories))
            {
                if (!Path.GetFileName(path).StartsWith(PROJECT_PREFIX, StringComparison.Ordinal))
                {
                    paths.Add(path);
                }
            }

            List<MetadataReference> references = new List<MetadataReference>();
            HashSet<string> seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string path in paths)
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path) || !seenNames.Add(Path.GetFileName(path)))
                {
                    continue;
                }

                references.Add(MetadataReference.CreateFromFile(path));
            }

            return references;
        }

        private static string FindUnityManagedFolder(string repositoryRoot)
        {
            string versionFile = Path.Combine(repositoryRoot, "Project/ProjectSettings/ProjectVersion.txt");
            if (!File.Exists(versionFile))
            {
                return null;
            }

            string versionLine = File.ReadLines(versionFile).FirstOrDefault(line => line.StartsWith("m_EditorVersion:", StringComparison.Ordinal));
            if (versionLine == null)
            {
                return null;
            }

            string version = versionLine.Substring("m_EditorVersion:".Length).Trim();
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Unity/Hub/Editor", version, "Editor/Data/Managed");
            return Directory.Exists(folder) ? folder : null;
        }
    }
}
