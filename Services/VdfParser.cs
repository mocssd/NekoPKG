// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
using System.IO;
using System.Text;

namespace NekoPKG.Services;

/// <summary>
/// 轻量 Valve KeyValues（VDF / ACF）解析器。独立实现，仅用于读取 Steam 库配置与应用清单。
/// </summary>
public static class VdfParser
{
    public static Dictionary<string, object> ParseFile(string path)
    {
        var text = File.ReadAllText(path, Encoding.UTF8);
        return Parse(text);
    }

    public static Dictionary<string, object> Parse(string text)
    {
        var tokens = Tokenize(text);
        int index = 0;
        return ParseObject(tokens, ref index);
    }

    private static List<string> Tokenize(string text)
    {
        var tokens = new List<string>();
        int i = 0;
        while (i < text.Length)
        {
            char c = text[i];
            if (char.IsWhiteSpace(c))
            {
                i++;
                continue;
            }
            if (c == '/' && i + 1 < text.Length && text[i + 1] == '/')
            {
                while (i < text.Length && text[i] != '\n') i++;
                continue;
            }
            if (c == '{' || c == '}')
            {
                tokens.Add(c.ToString());
                i++;
                continue;
            }
            if (c == '"')
            {
                var sb = new StringBuilder();
                i++;
                while (i < text.Length)
                {
                    char ch = text[i];
                    if (ch == '\\' && i + 1 < text.Length)
                    {
                        char next = text[i + 1];
                        sb.Append(next switch
                        {
                            'n' => '\n',
                            't' => '\t',
                            'r' => '\r',
                            _ => next
                        });
                        i += 2;
                        continue;
                    }
                    if (ch == '"')
                    {
                        i++;
                        break;
                    }
                    sb.Append(ch);
                    i++;
                }
                tokens.Add(sb.ToString());
                continue;
            }
            // 未加引号的 token
            int start = i;
            while (i < text.Length && !char.IsWhiteSpace(text[i]) && text[i] != '{' && text[i] != '}' && text[i] != '"')
                i++;
            tokens.Add(text[start..i]);
        }
        return tokens;
    }

    private static Dictionary<string, object> ParseObject(List<string> tokens, ref int index)
    {
        var dict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        while (index < tokens.Count)
        {
            string key = tokens[index++];
            if (key == "}")
                break;
            if (key == "{")
                continue;
            if (index >= tokens.Count)
                break;
            if (tokens[index] == "{")
            {
                index++;
                dict[key] = ParseObject(tokens, ref index);
            }
            else
            {
                dict[key] = tokens[index++];
            }
        }
        return dict;
    }

    public static object? Get(this Dictionary<string, object> dict, string key)
        => dict.TryGetValue(key, out var value) ? value : null;

    public static string? GetString(this Dictionary<string, object> dict, string key)
        => dict.TryGetValue(key, out var value) && value is string s ? s : null;

    public static Dictionary<string, object>? GetObject(this Dictionary<string, object> dict, string key)
        => dict.TryGetValue(key, out var value) && value is Dictionary<string, object> d ? d : null;

    public static Dictionary<string, object>? RootSection(this Dictionary<string, object> root, string name)
        => root.GetObject(name);

    /// <summary>读取 libraryfolders.vdf 中所有库路径（兼容新旧两种格式）。</summary>
    public static List<string> ParseLibraryFolders(string vdfPath)
    {
        var result = new List<string>();
        if (!File.Exists(vdfPath)) return result;
        try
        {
            var root = ParseFile(vdfPath);
            var section = root.RootSection("libraryfolders") ?? root.RootSection("LibraryFolders");
            if (section == null)
            {
                // 少数情况：根节点本身就是 section
                section = root;
            }
            foreach (var pair in section)
            {
                string key = pair.Key;
                if (key.Equals("contentstatsid", StringComparison.OrdinalIgnoreCase) ||
                    key.Equals("timenextstatsreport", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (pair.Value is Dictionary<string, object> lib)
                {
                    var p = lib.GetString("path");
                    if (!string.IsNullOrWhiteSpace(p))
                        result.Add(NormalizePath(p));
                }
                else if (pair.Value is string s && (int.TryParse(key, out _) || s.Contains(':')))
                {
                    // 旧版格式："1" "D:\\SteamLibrary"
                    result.Add(NormalizePath(s));
                }
            }
        }
        catch
        {
            // 忽略损坏的 VDF，由上层记录日志
        }
        return result.Where(p => !string.IsNullOrWhiteSpace(p)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    public static string NormalizePath(string path)
    {
        var p = path.Trim().Trim('"').Replace('/', '\\');
        try
        {
            return Path.GetFullPath(p).TrimEnd('\\');
        }
        catch
        {
            return p.TrimEnd('\\');
        }
    }
}