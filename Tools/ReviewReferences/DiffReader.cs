using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace QuietGrove.ReviewReferences
{
    /// <summary>
    /// <c>git diff --unified=0</c>를 읽어 파일마다 commit 쪽에서 바뀐 줄 묶음을 낸다.
    /// </summary>
    public static class DiffReader
    {
        private const string NEW_FILE_PREFIX = "+++ ";
        private const string OLD_FILE_PREFIX = "--- ";
        private const string HUNK_PREFIX = "@@ ";
        private const string NULL_FILE = "/dev/null";

        /// <summary>
        /// base..commit에서 files가 바뀐 줄 묶음을 읽는다. commit에서 지워진 파일은 deletedFiles에 담는다.
        /// </summary>
        public static List<ChangedHunk> Read(string repositoryRoot, string baseCommit, string commit, List<string> files, List<string> deletedFiles)
        {
            List<string> arguments = new List<string>
            {
                "-c", "core.quotepath=false",
                "diff", "--unified=0", "--no-color", "--no-ext-diff", "--no-renames",
                baseCommit, commit, "--",
            };
            arguments.AddRange(files);

            string output = RunGit(repositoryRoot, arguments);
            return Parse(output, deletedFiles);
        }

        /// <summary>
        /// diff 출력을 줄 묶음으로 나눈다.
        /// </summary>
        public static List<ChangedHunk> Parse(string diffOutput, List<string> deletedFiles)
        {
            List<ChangedHunk> hunks = new List<ChangedHunk>();
            string oldFile = null;
            string newFile = null;

            foreach (string rawLine in diffOutput.Split('\n'))
            {
                string line = rawLine.TrimEnd('\r');
                if (line.StartsWith(OLD_FILE_PREFIX, StringComparison.Ordinal))
                {
                    oldFile = StripSidePrefix(line.Substring(OLD_FILE_PREFIX.Length));
                    continue;
                }

                if (line.StartsWith(NEW_FILE_PREFIX, StringComparison.Ordinal))
                {
                    newFile = StripSidePrefix(line.Substring(NEW_FILE_PREFIX.Length));
                    if (newFile == null && oldFile != null)
                    {
                        deletedFiles.Add(oldFile);
                    }

                    continue;
                }

                if (newFile == null || !line.StartsWith(HUNK_PREFIX, StringComparison.Ordinal))
                {
                    continue;
                }

                ChangedHunk hunk = ParseHunkHeader(line, newFile);
                if (hunk != null)
                {
                    hunks.Add(hunk);
                }
            }

            return hunks;
        }

        /// <summary>
        /// <c>@@ -a,b +c,d @@</c>에서 commit 쪽(+c,d)을 읽는다. d가 없으면 1줄이다.
        /// </summary>
        private static ChangedHunk ParseHunkHeader(string line, string filePath)
        {
            int plusIndex = line.IndexOf(" +", StringComparison.Ordinal);
            if (plusIndex < 0)
            {
                return null;
            }

            int endIndex = line.IndexOf(' ', plusIndex + 2);
            if (endIndex < 0)
            {
                return null;
            }

            string range = line.Substring(plusIndex + 2, endIndex - plusIndex - 2);
            string[] parts = range.Split(',');
            if (!int.TryParse(parts[0], out int startLine))
            {
                return null;
            }

            int lineCount = 1;
            if (parts.Length > 1 && !int.TryParse(parts[1], out lineCount))
            {
                return null;
            }

            return new ChangedHunk { FilePath = filePath, StartLine = startLine, LineCount = lineCount };
        }

        /// <summary>
        /// <c>a/경로</c>, <c>b/경로</c>에서 앞의 쪽 표시를 떼고, <c>/dev/null</c>이면 null을 돌려준다.
        /// </summary>
        private static string StripSidePrefix(string path)
        {
            if (path == NULL_FILE)
            {
                return null;
            }

            int tabIndex = path.IndexOf('\t');
            if (tabIndex >= 0)
            {
                path = path.Substring(0, tabIndex);
            }

            if (path.StartsWith("a/", StringComparison.Ordinal) || path.StartsWith("b/", StringComparison.Ordinal))
            {
                return path.Substring(2);
            }

            return path;
        }

        private static string RunGit(string repositoryRoot, List<string> arguments)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo("git")
            {
                WorkingDirectory = repositoryRoot,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
            };
            foreach (string argument in arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }

            using Process process = Process.Start(startInfo);
            string output = process.StandardOutput.ReadToEnd();
            string error = process.StandardError.ReadToEnd();
            process.WaitForExit();
            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException("git diff 실패: " + error.Trim());
            }

            return output;
        }
    }
}
