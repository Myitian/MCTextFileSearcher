using System.Collections.Frozen;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;

class Program
{
    static readonly FrozenSet<string> zipExtensions = FrozenSet.Create(StringComparer.OrdinalIgnoreCase,
        ".zip",
        ".jar");
    static readonly FrozenSet<string> textExtensions = FrozenSet.Create(StringComparer.OrdinalIgnoreCase,
        ".txt",
        ".json",
        ".json5",
        ".jsonc",
        ".properties",
        ".xml",
        ".yml",
        ".yaml",
        ".toml",
        ".csv",
        ".tsv",
        ".snbt",
        ".mcmeta",
        ".mcfunction",
        ".lang");
    static readonly EnumerationOptions enumerationOptions = new()
    {
        IgnoreInaccessible = true,
        MatchType = MatchType.Simple,
        RecurseSubdirectories = true
    };
    static string indentChars = "        ";
    static void Main()
    {
        Console.ResetColor();
        Console.InputEncoding = Encoding.UTF8;
        Console.OutputEncoding = Encoding.UTF8;

        Console.Out.WriteLine("Path:");
        string path = Console.ReadLine().AsSpan().Trim().Trim('"').ToString();
        Console.Out.WriteLine("Pattern:");
        string pattern = Console.ReadLine() ?? "";

        Console.Out.WriteLine("Results:");
        List<string> packNames = [];
        bool found = false;
        foreach (FileInfo file in File.Exists(path) ?
            [new FileInfo(path)] :
            new DirectoryInfo(path).EnumerateFiles("*", enumerationOptions))
        {
            try
            {
                string fileName = file.FullName;
                if (zipExtensions.Contains(file.Extension))
                {
                    using ZipArchive zip = ZipFile.OpenRead(fileName);
                    packNames.Add(fileName);
                    if (Find(zip, pattern, packNames))
                        found = true;
                    packNames.Clear();
                }
                else if (textExtensions.Contains(file.Extension))
                {
                    using StreamReader sr = new(fileName);
                    if (Find(sr, pattern, fileName, packNames))
                        found = true;
                }
            }
            catch { }
        }
        if (!found)
            ConsoleOutWriteLine(ConsoleColor.Red, "No result");
    }
    static bool Find(ZipArchive zip, string pattern, List<string> packNames, int printedPackNames = 0)
    {
        bool found = false;
        foreach (ZipArchiveEntry entry in zip.Entries)
        {
            try
            {
                string path = entry.FullName;
                if (Find(entry, pattern, packNames, printedPackNames))
                {
                    printedPackNames = packNames.Count;
                    found = true;
                }
            }
            catch { }
        }
        return found;
    }
    static bool Find(ZipArchiveEntry entry, string pattern, List<string> packNames, int printedPackNames = 0)
    {
        bool found = false;
        try
        {
            string path = entry.FullName;
            string ext = Path.GetExtension(path);
            if (zipExtensions.Contains(ext))
            {
                int last = packNames.Count;
                packNames.Add(path);
                using ZipArchive zip = new(entry.Open(), ZipArchiveMode.Read, false);
                if (Find(zip, pattern, packNames, printedPackNames))
                    found = true;
                packNames.RemoveAt(last);
            }
            else if (textExtensions.Contains(ext))
            {
                using StreamReader sr = new(entry.Open());
                if (Find(sr, pattern, path, packNames, printedPackNames))
                    found = true;
            }
        }
        catch { }
        return found;
    }
    static bool Find(StreamReader reader, string pattern, string fileName, List<string> packNames, int printedPackNames = 0)
    {
        bool found = false;
        try
        {
            int lineNumber = 0;
            while (reader.ReadLine() is string line)
            {
                lineNumber++;
                if (line.Contains(pattern))
                {
                    if (!found)
                    {
                        int indent = printedPackNames * 2;
                        foreach (string packName in CollectionsMarshal.AsSpan(packNames)[printedPackNames..])
                        {
                            ConsoleOutWriteIndent(indent);
                            ConsoleOutWrite(ConsoleColor.Cyan, "pack ");
                            ConsoleOutWrite(ConsoleColor.Yellow, $"\"{packName}\"");
                            ConsoleOutWriteLine(ConsoleColor.Gray, ":");
                            indent += 2;
                        }
                        ConsoleOutWriteIndent(indent);
                        ConsoleOutWrite(ConsoleColor.Cyan, "file ");
                        ConsoleOutWrite(ConsoleColor.Yellow, $"\"{fileName}\"");
                        ConsoleOutWriteLine(ConsoleColor.Gray, ":");
                        found = true;
                    }
                    ConsoleOutWrite(ConsoleColor.Magenta, "    line ");
                    ConsoleOutWrite(ConsoleColor.Green, $"{lineNumber,5}");
                    ConsoleOutWrite(ConsoleColor.Gray, ":");
                    ConsoleOutWriteLine(ConsoleColor.White, line);
                }
            }
        }
        catch { }
        return found;
    }
    static void ConsoleOutWrite(ConsoleColor color, string text)
    {
        Console.ForegroundColor = color;
        Console.Out.Write(text);
        Console.ResetColor();
    }
    static void ConsoleOutWriteLine(ConsoleColor color, string text)
    {
        Console.ForegroundColor = color;
        Console.Out.WriteLine(text);
        Console.ResetColor();
    }
    static void ConsoleOutWriteIndent(int count)
    {
        if (indentChars.Length < count)
            indentChars = new(' ', count);
        Console.Out.Write(indentChars.AsSpan(0, count));
    }
}