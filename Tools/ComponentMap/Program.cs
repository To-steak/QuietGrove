using System;
using System.IO;

namespace QuietGrove.ComponentMap
{
    /// <summary>
    /// 게임 코드를 읽어 컴포넌트마다 읽고, 쓰고, 넘기는 곳을 모아 Markdown 표로 낸다.
    /// 사용법: dotnet run --project Tools/ComponentMap -- [--output 경로]
    /// </summary>
    public static class Program
    {
        private const string DEFAULT_OUTPUT_FOLDER = "Docs/ComponentMap";

        public static int Main(string[] args)
        {
            string repositoryRoot = FindRepositoryRoot(Directory.GetCurrentDirectory());
            if (repositoryRoot == null)
            {
                Console.Error.WriteLine("저장소 루트(CLAUDE.md가 있는 폴더)를 찾지 못했다. 저장소 안에서 실행한다.");
                return 1;
            }

            string outputPath = ReadOption(args, "--output")
                ?? Path.Combine(repositoryRoot, DEFAULT_OUTPUT_FOLDER, $"{DateTime.Now:yyyy-MM-dd}-component-map.md");

            ProjectSource source = ProjectSource.Load(repositoryRoot);
            foreach (string warning in source.Warnings)
            {
                Console.Error.WriteLine("경고: " + warning);
            }

            AccessCollection accesses = AccessCollector.Collect(source);
            string markdown = MarkdownReport.Write(source, accesses);

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath)));
            File.WriteAllText(outputPath, markdown);
            Console.WriteLine($"컴포넌트 {accesses.Components.Count}개, 접근 {accesses.Records.Count}곳 → {outputPath}");
            return 0;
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
    }
}
