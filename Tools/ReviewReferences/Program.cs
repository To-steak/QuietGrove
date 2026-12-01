using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.CodeAnalysis;
using QuietGrove.ComponentMap;

namespace QuietGrove.ReviewReferences
{
    /// <summary>
    /// 리뷰 에이전트가 바뀐 코드를 쓰는 곳을 의미 모델로 찾는 도구. 결과는 표준 출력의 JSON 하나다.
    /// 사용법:
    ///   dotnet run --no-build --project Tools/ReviewReferences -- diff --base 커밋 --commit 커밋 [--files 경로...]
    ///   dotnet run --no-build --project Tools/ReviewReferences -- refs --at 경로:줄 --name 이름
    /// </summary>
    public static class Program
    {
        private const int EXIT_SUCCESS = 0;
        private const int EXIT_USAGE_ERROR = 1;
        private const int EXIT_SYMBOL_NOT_FOUND = 2;
        private const int MAX_CHANGED_SYMBOLS = 500;
        private const string USAGE = "사용법: diff --base 커밋 --commit 커밋 [--files 경로...] | refs --at 경로:줄 --name 이름";

        private static readonly JsonSerializerOptions JSON_OPTIONS = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            WriteIndented = true,
        };

        public static int Main(string[] args)
        {
            Console.OutputEncoding = new UTF8Encoding(false);
            if (args.Length == 0)
            {
                return WriteError(USAGE, null, EXIT_USAGE_ERROR);
            }

            string repositoryRoot = FindRepositoryRoot(Directory.GetCurrentDirectory());
            if (repositoryRoot == null)
            {
                return WriteError("저장소 루트(CLAUDE.md와 Project/가 있는 폴더)를 찾지 못했다. 저장소 안에서 실행한다.", null, EXIT_USAGE_ERROR);
            }

            try
            {
                switch (args[0])
                {
                    case "diff":
                        return RunDiff(repositoryRoot, args);
                    case "refs":
                        return RunReferences(repositoryRoot, args);
                    default:
                        return WriteError(USAGE, null, EXIT_USAGE_ERROR);
                }
            }
            catch (InvalidOperationException exception)
            {
                return WriteError(exception.Message, null, EXIT_USAGE_ERROR);
            }
        }

        private static int RunDiff(string repositoryRoot, string[] args)
        {
            string baseCommit = ReadOption(args, "--base");
            string commit = ReadOption(args, "--commit");
            if (baseCommit == null || commit == null)
            {
                return WriteError("diff에는 --base와 --commit이 있어야 한다. " + USAGE, null, EXIT_USAGE_ERROR);
            }

            List<string> files = ReadListOption(args, "--files");
            List<string> deletedFiles = new List<string>();
            List<ChangedHunk> hunks = DiffReader.Read(repositoryRoot, baseCommit, commit, files, deletedFiles);

            ProjectSource source = ProjectSource.Load(repositoryRoot);
            SymbolLocator locator = new SymbolLocator(repositoryRoot, source);
            List<string> skippedFiles = new List<string>();
            List<ChangedSymbol> changedSymbols = ChangedSymbolCollector.Collect(locator, hunks, skippedFiles);

            ReferenceFinder finder = new ReferenceFinder(locator);
            List<SymbolReport> reports = new List<SymbolReport>();
            List<string> truncatedSymbols = new List<string>();
            int referenceCount = 0;
            foreach (ChangedSymbol changed in changedSymbols)
            {
                if (reports.Count >= MAX_CHANGED_SYMBOLS)
                {
                    truncatedSymbols.Add(SymbolLocator.FormatSymbol(changed.Symbol));
                    continue;
                }

                SymbolReport report = CreateReport(locator, finder, changed.Symbol, changed.IsSignatureChanged);
                referenceCount += report.References.Count;
                reports.Add(report);
            }

            DiffReport diffReport = new DiffReport
            {
                Base = baseCommit,
                Commit = commit,
                Changed = reports,
                TruncatedSymbols = truncatedSymbols.Count > 0 ? truncatedSymbols : null,
                DeletedFiles = deletedFiles,
                SkippedFiles = skippedFiles,
                Warnings = source.Warnings,
                Summary = new ReportSummary
                {
                    ChangedCount = changedSymbols.Count,
                    ReferenceCount = referenceCount,
                    Truncated = truncatedSymbols.Count > 0,
                },
            };
            Console.WriteLine(JsonSerializer.Serialize(diffReport, JSON_OPTIONS));
            return EXIT_SUCCESS;
        }

        private static int RunReferences(string repositoryRoot, string[] args)
        {
            string at = ReadOption(args, "--at");
            string name = ReadOption(args, "--name");
            int separatorIndex = at == null ? -1 : at.LastIndexOf(':');
            if (name == null || separatorIndex <= 0 || !int.TryParse(at.Substring(separatorIndex + 1), out int line))
            {
                return WriteError("refs에는 --at 경로:줄(줄은 1부터)과 --name이 있어야 한다. " + USAGE, null, EXIT_USAGE_ERROR);
            }

            ProjectSource source = ProjectSource.Load(repositoryRoot);
            SymbolLocator locator = new SymbolLocator(repositoryRoot, source);
            string path = at.Substring(0, separatorIndex);
            string relativePath = Path.IsPathRooted(path) ? locator.GetRelativePath(path) : path;
            SyntaxTree tree = locator.FindTree(relativePath);
            if (tree == null)
            {
                return WriteError($"{relativePath}는 해석한 게임 코드(Project/Assets/Scripts의 .cs, Tests/ 제외)가 아니다.", null, EXIT_SYMBOL_NOT_FOUND);
            }

            List<ISymbol> symbols = locator.FindSymbolsAt(tree, line, name);
            if (symbols.Count == 0)
            {
                return WriteError($"{relativePath}:{line}에서 이름이 {name}인 심볼을 찾지 못했다.", null, EXIT_SYMBOL_NOT_FOUND);
            }

            if (symbols.Count > 1)
            {
                List<string> candidates = new List<string>();
                foreach (ISymbol symbol in symbols)
                {
                    candidates.Add(SymbolLocator.FormatSymbol(symbol));
                }

                return WriteError($"{relativePath}:{line}에 이름이 {name}인 심볼이 여럿이다. 후보의 선언 위치로 다시 찾는다.", candidates, EXIT_SYMBOL_NOT_FOUND);
            }

            ReferenceFinder finder = new ReferenceFinder(locator);
            SymbolReport target = CreateReport(locator, finder, symbols[0], null);
            ReferenceReport report = new ReferenceReport
            {
                Target = target,
                Warnings = source.Warnings,
                Summary = new ReportSummary { ReferenceCount = target.References.Count },
            };
            Console.WriteLine(JsonSerializer.Serialize(report, JSON_OPTIONS));
            return EXIT_SUCCESS;
        }

        private static SymbolReport CreateReport(SymbolLocator locator, ReferenceFinder finder, ISymbol symbol, bool? isSignatureChanged)
        {
            return new SymbolReport
            {
                Symbol = SymbolLocator.FormatSymbol(symbol),
                Name = SymbolLocator.GetLookupName(symbol),
                Kind = SymbolLocator.GetKindName(symbol),
                At = locator.FormatDeclaration(symbol),
                SignatureChanged = isSignatureChanged,
                References = finder.Find(symbol),
            };
        }

        private static int WriteError(string message, List<string> candidates, int exitCode)
        {
            ErrorReport report = new ErrorReport { Error = message, Candidates = candidates };
            Console.WriteLine(JsonSerializer.Serialize(report, JSON_OPTIONS));
            return exitCode;
        }

        private static string FindRepositoryRoot(string start)
        {
            DirectoryInfo directory = new DirectoryInfo(start);
            while (directory != null)
            {
                if (File.Exists(Path.Combine(directory.FullName, "CLAUDE.md")) && Directory.Exists(Path.Combine(directory.FullName, "Project")))
                {
                    return directory.FullName;
                }

                directory = directory.Parent;
            }

            return null;
        }

        private static string ReadOption(string[] args, string name)
        {
            for (int index = 0; index < args.Length - 1; index++)
            {
                if (args[index] == name)
                {
                    return args[index + 1];
                }
            }

            return null;
        }

        /// <summary>
        /// 옵션 뒤에서 다음 옵션(--로 시작) 전까지의 값을 모두 읽는다.
        /// </summary>
        private static List<string> ReadListOption(string[] args, string name)
        {
            List<string> values = new List<string>();
            int index = Array.IndexOf(args, name);
            if (index < 0)
            {
                return values;
            }

            for (index++; index < args.Length && !args[index].StartsWith("--", StringComparison.Ordinal); index++)
            {
                values.Add(args[index]);
            }

            return values;
        }
    }
}
