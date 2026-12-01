using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;

namespace QuietGrove.ComponentMap
{
    /// <summary>
    /// 필드 하나의 세 축 판정.
    /// </summary>
    public sealed class FieldVerdict
    {
        public IFieldSymbol Field { get; init; }

        // 누가 넣나: 에디터 / 코드
        public string Source { get; init; }

        // 누가 읽나: Logic / View / 둘 다 / Core만 / 없음
        public string Reader { get; init; }

        // 판 중에 바뀌나: 바뀜 / 안 바뀜
        public string Change { get; init; }

        public List<string> ReadFiles { get; init; }

        public List<string> RuntimeWriteFiles { get; init; }

        public string Key => $"{Source} · {Reader} · {Change}";
    }

    /// <summary>
    /// 접근 기록을 필드별 세 축 판정으로 바꿔, 필드끼리 판정이 다른(섞인) 컴포넌트를 먼저 보여 준다.
    /// </summary>
    public static class MarkdownReport
    {
        private static readonly string[] LOGIC_FOLDERS = { "Systems", "Utilities" };
        private static readonly string[] VIEW_FOLDERS = { "Presentation", "UserInterface" };

        private const string CORE_FOLDER = "Core";
        private const string SPAWN_SYSTEM_SUFFIX = "SpawnSystem.cs";

        public static string Write(ProjectSource source, AccessCollection accesses)
        {
            Dictionary<INamedTypeSymbol, List<AccessRecord>> recordsByComponent = GroupByComponent(accesses);

            List<INamedTypeSymbol> mixedComponents = new List<INamedTypeSymbol>();
            Dictionary<string, List<INamedTypeSymbol>> uniformGroups = new Dictionary<string, List<INamedTypeSymbol>>();
            Dictionary<INamedTypeSymbol, List<FieldVerdict>> verdictsByComponent = new Dictionary<INamedTypeSymbol, List<FieldVerdict>>(SymbolEqualityComparer.Default);

            foreach (INamedTypeSymbol component in accesses.Components)
            {
                List<AccessRecord> records = recordsByComponent.TryGetValue(component, out List<AccessRecord> found) ? found : new List<AccessRecord>();
                List<FieldVerdict> verdicts = GetInstanceFields(component).Select(field => Judge(component, field, records)).ToList();
                verdictsByComponent.Add(component, verdicts);
                if (verdicts.Count == 0)
                {
                    continue;
                }

                if (verdicts.Select(verdict => verdict.Key).Distinct().Count() > 1)
                {
                    mixedComponents.Add(component);
                    continue;
                }

                string key = verdicts[0].Key;
                if (!uniformGroups.TryGetValue(key, out List<INamedTypeSymbol> group))
                {
                    group = new List<INamedTypeSymbol>();
                    uniformGroups.Add(key, group);
                }

                group.Add(component);
            }

            StringBuilder builder = new StringBuilder();
            builder.AppendLine("# 컴포넌트 지도");
            builder.AppendLine();
            builder.AppendLine($"`Tools/ComponentMap`이 {DateTime.Now:yyyy-MM-dd}에 만든 기록이다. 판정 기준은 `Tools/ComponentMap/README.md`에 있다.");
            builder.AppendLine();
            builder.AppendLine("필드마다 세 축을 판정하고, 한 컴포넌트 안에서 필드끼리 판정이 다르면 **섞인 컴포넌트**로 본다.");
            builder.AppendLine();
            builder.AppendLine("- 누가 넣나: 에디터(직렬화되는 필드) / 코드");
            builder.AppendLine("- 누가 읽나: 필드를 읽는 곳이 Logic(`Systems`·`Utilities`) / View(`Presentation`·`UserInterface`) / 둘 다 / Core만 / 없음");
            builder.AppendLine("- 바뀌나: Logic이 생성(`~SpawnSystem`) 밖에서 필드에 쓰면 바뀜");
            builder.AppendLine();
            foreach (string warning in source.Warnings)
            {
                builder.AppendLine($"> 경고: {warning}");
                builder.AppendLine();
            }

            builder.AppendLine($"컴포넌트 {accesses.Components.Count}개 중 섞인 것 {mixedComponents.Count}개, 섞이지 않은 것 {accesses.Components.Count - mixedComponents.Count}개.");
            builder.AppendLine();

            builder.AppendLine("## 섞인 컴포넌트");
            builder.AppendLine();
            foreach (INamedTypeSymbol component in mixedComponents.OrderBy(component => component.Name, StringComparer.Ordinal))
            {
                WriteMixedComponent(builder, component, verdictsByComponent[component], recordsByComponent);
            }

            builder.AppendLine("## 섞이지 않은 컴포넌트");
            builder.AppendLine();
            builder.AppendLine("| 누가 넣나 · 누가 읽나 · 바뀌나 | 수 | 컴포넌트 |");
            builder.AppendLine("|---|---|---|");
            foreach (KeyValuePair<string, List<INamedTypeSymbol>> group in uniformGroups.OrderByDescending(pair => pair.Value.Count).ThenBy(pair => pair.Key, StringComparer.Ordinal))
            {
                string names = string.Join(", ", group.Value.OrderBy(component => component.Name, StringComparer.Ordinal).Select(component => $"`{component.Name}`"));
                builder.AppendLine($"| {group.Key} | {group.Value.Count} | {names} |");
            }

            builder.AppendLine();
            List<string> wholeWriteNotes = new List<string>();
            foreach (INamedTypeSymbol component in accesses.Components.Where(component => !mixedComponents.Contains(component, SymbolEqualityComparer.Default)))
            {
                List<string> wholeWriteFiles = GetRuntimeWholeWriteFiles(recordsByComponent, component);
                if (wholeWriteFiles.Count > 0)
                {
                    wholeWriteNotes.Add($"- `{component.Name}`: {string.Join(", ", wholeWriteFiles.Select(file => $"`{file}`"))}");
                }
            }

            if (wholeWriteNotes.Count > 0)
            {
                builder.AppendLine("### 통째로 바뀌는 곳이 있는 컴포넌트");
                builder.AppendLine();
                builder.AppendLine("Logic이 생성 밖에서 컴포넌트 전체에 쓰는 곳(대입, `ref` 인자)이다. 어느 필드가 바뀌는지는 알 수 없어 필드 판정에 넣지 않았다.");
                builder.AppendLine();
                foreach (string note in wholeWriteNotes)
                {
                    builder.AppendLine(note);
                }

                builder.AppendLine();
            }

            return builder.ToString();
        }

        private static void WriteMixedComponent(StringBuilder builder, INamedTypeSymbol component, List<FieldVerdict> verdicts, Dictionary<INamedTypeSymbol, List<AccessRecord>> recordsByComponent)
        {
            List<string> mixedAxes = new List<string>();
            if (verdicts.Select(verdict => verdict.Source).Distinct().Count() > 1)
            {
                mixedAxes.Add("누가 넣나");
            }

            if (verdicts.Select(verdict => verdict.Reader).Distinct().Count() > 1)
            {
                mixedAxes.Add("누가 읽나");
            }

            if (verdicts.Select(verdict => verdict.Change).Distinct().Count() > 1)
            {
                mixedAxes.Add("바뀌나");
            }

            builder.AppendLine($"### `{component.Name}`");
            builder.AppendLine();
            builder.AppendLine($"섞인 축: {string.Join(", ", mixedAxes)}");
            builder.AppendLine();
            builder.AppendLine("| 필드 | 누가 넣나 | 누가 읽나 | 바뀌나 |");
            builder.AppendLine("|---|---|---|---|");
            foreach (FieldVerdict verdict in verdicts)
            {
                builder.AppendLine($"| `{verdict.Field.Name}` | {verdict.Source} | {verdict.Reader} | {verdict.Change} |");
            }

            builder.AppendLine();
            List<string> wholeWriteFiles = GetRuntimeWholeWriteFiles(recordsByComponent, component);
            if (wholeWriteFiles.Count > 0)
            {
                builder.AppendLine($"통째로 바뀌는 곳: {string.Join(", ", wholeWriteFiles.Select(file => $"`{file}`"))}");
                builder.AppendLine();
            }

            builder.AppendLine("<details>");
            builder.AppendLine("<summary>근거: 필드를 읽는 파일과 바꾸는 파일</summary>");
            builder.AppendLine();
            foreach (FieldVerdict verdict in verdicts)
            {
                string readFiles = verdict.ReadFiles.Count == 0 ? "없음" : string.Join(", ", verdict.ReadFiles.Select(file => $"`{file}`"));
                string writeFiles = verdict.RuntimeWriteFiles.Count == 0 ? "없음" : string.Join(", ", verdict.RuntimeWriteFiles.Select(file => $"`{file}`"));
                builder.AppendLine($"- `{verdict.Field.Name}`");
                builder.AppendLine($"  - 읽는 곳: {readFiles}");
                builder.AppendLine($"  - 바꾸는 곳: {writeFiles}");
            }

            builder.AppendLine();
            builder.AppendLine("</details>");
            builder.AppendLine();
        }

        private static FieldVerdict Judge(INamedTypeSymbol component, IFieldSymbol field, List<AccessRecord> records)
        {
            List<AccessRecord> fieldRecords = records.Where(record => record.FieldName == field.Name).ToList();
            List<AccessRecord> reads = fieldRecords.Where(record => record.Kind == AccessKind.Read).ToList();
            List<AccessRecord> runtimeWrites = fieldRecords.Where(record => record.Kind == AccessKind.Write && IsRuntimeLogic(record.FilePath)).ToList();

            return new FieldVerdict
            {
                Field = field,
                Source = IsSerializable(component) && !IsNonSerialized(field) ? "에디터" : "코드",
                Reader = DescribeReader(reads),
                Change = runtimeWrites.Count > 0 ? "바뀜" : "안 바뀜",
                ReadFiles = reads.Select(record => record.FilePath).Distinct().OrderBy(path => path, StringComparer.Ordinal).ToList(),
                RuntimeWriteFiles = runtimeWrites.Select(record => record.FilePath).Distinct().OrderBy(path => path, StringComparer.Ordinal).ToList(),
            };
        }

        private static string DescribeReader(List<AccessRecord> reads)
        {
            bool isReadByLogic = reads.Any(record => LOGIC_FOLDERS.Contains(GetTopFolder(record.FilePath)));
            bool isReadByView = reads.Any(record => VIEW_FOLDERS.Contains(GetTopFolder(record.FilePath)));
            if (isReadByLogic && isReadByView)
            {
                return "둘 다";
            }

            if (isReadByLogic)
            {
                return "Logic";
            }

            if (isReadByView)
            {
                return "View";
            }

            if (reads.Any(record => GetTopFolder(record.FilePath) == CORE_FOLDER))
            {
                return "Core만";
            }

            return "없음";
        }

        private static List<string> GetRuntimeWholeWriteFiles(Dictionary<INamedTypeSymbol, List<AccessRecord>> recordsByComponent, INamedTypeSymbol component)
        {
            if (!recordsByComponent.TryGetValue(component, out List<AccessRecord> records))
            {
                return new List<string>();
            }

            return records
                .Where(record => record.FieldName == null && record.Kind == AccessKind.Write && IsRuntimeLogic(record.FilePath))
                .Select(record => record.FilePath)
                .Distinct()
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToList();
        }

        private static bool IsRuntimeLogic(string filePath)
        {
            return LOGIC_FOLDERS.Contains(GetTopFolder(filePath)) && !filePath.EndsWith(SPAWN_SYSTEM_SUFFIX, StringComparison.Ordinal);
        }

        private static IEnumerable<IFieldSymbol> GetInstanceFields(INamedTypeSymbol component)
        {
            return component.GetMembers().OfType<IFieldSymbol>().Where(field => !field.IsStatic && !field.IsConst && !field.IsImplicitlyDeclared);
        }

        private static bool IsSerializable(INamedTypeSymbol component)
        {
            return component.GetAttributes().Any(attribute => attribute.AttributeClass?.Name == "SerializableAttribute");
        }

        private static bool IsNonSerialized(IFieldSymbol field)
        {
            return field.GetAttributes().Any(attribute => attribute.AttributeClass?.Name == "NonSerializedAttribute");
        }

        private static Dictionary<INamedTypeSymbol, List<AccessRecord>> GroupByComponent(AccessCollection accesses)
        {
            Dictionary<INamedTypeSymbol, List<AccessRecord>> result = new Dictionary<INamedTypeSymbol, List<AccessRecord>>(SymbolEqualityComparer.Default);
            foreach (AccessRecord record in accesses.Records)
            {
                if (!result.TryGetValue(record.Component, out List<AccessRecord> list))
                {
                    list = new List<AccessRecord>();
                    result.Add(record.Component, list);
                }

                list.Add(record);
            }

            return result;
        }

        private static string GetTopFolder(string filePath)
        {
            int slash = filePath.IndexOf('/');
            return slash < 0 ? "" : filePath.Substring(0, slash);
        }
    }
}
