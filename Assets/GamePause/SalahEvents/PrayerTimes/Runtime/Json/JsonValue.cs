using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GamePause.SalahEvents.PrayerTimes.Json
{
    /// <summary>
    /// Small JSON reader and writer. This assembly does not reference UnityEngine, and JsonUtility cannot
    /// read the method file anyway: a night rule's value is a number, a name or a list, depending on the rule.
    /// A value is null, bool, double, string, <see cref="List{T}"/> or <see cref="JsonObject"/>.
    /// </summary>
    internal static class JsonText
    {
        private const int MaxDepth = 64;

        /// <exception cref="FormatException">Thrown when the text is not valid JSON.</exception>
        public static object Parse(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            int i = text.Length > 0 && text[0] == '\uFEFF' ? 1 : 0;
            object value = ReadValue(text, ref i, 0);
            SkipSpace(text, ref i);
            if (i != text.Length) throw Error("unexpected text after the end", i);
            return value;
        }

        /// <exception cref="FormatException">Thrown when the text is not a JSON object.</exception>
        public static JsonObject ParseObject(string text)
        {
            return Parse(text) as JsonObject ?? throw new FormatException("Invalid JSON: an object was expected.");
        }

        public static string Write(object value)
        {
            var output = new StringBuilder();
            WriteValue(output, value);
            return output.ToString();
        }

        private static object ReadValue(string s, ref int i, int depth)
        {
            if (depth > MaxDepth) throw Error("nested too deeply", i);
            SkipSpace(s, ref i);
            if (i >= s.Length) throw Error("unexpected end", i);
            switch (s[i])
            {
                case '{': return ReadObject(s, ref i, depth);
                case '[': return ReadList(s, ref i, depth);
                case '"': return ReadString(s, ref i);
                case 't': ReadWord(s, ref i, "true"); return true;
                case 'f': ReadWord(s, ref i, "false"); return false;
                case 'n': ReadWord(s, ref i, "null"); return null;
                default: return ReadNumber(s, ref i);
            }
        }

        private static JsonObject ReadObject(string s, ref int i, int depth)
        {
            var result = new JsonObject();
            i++;
            SkipSpace(s, ref i);
            if (i < s.Length && s[i] == '}') { i++; return result; }
            while (true)
            {
                SkipSpace(s, ref i);
                string key = ReadString(s, ref i);
                SkipSpace(s, ref i);
                Expect(s, ref i, ':');
                result[key] = ReadValue(s, ref i, depth + 1);
                SkipSpace(s, ref i);
                if (i < s.Length && s[i] == ',') { i++; continue; }
                Expect(s, ref i, '}');
                return result;
            }
        }

        private static List<object> ReadList(string s, ref int i, int depth)
        {
            var result = new List<object>();
            i++;
            SkipSpace(s, ref i);
            if (i < s.Length && s[i] == ']') { i++; return result; }
            while (true)
            {
                result.Add(ReadValue(s, ref i, depth + 1));
                SkipSpace(s, ref i);
                if (i < s.Length && s[i] == ',') { i++; continue; }
                Expect(s, ref i, ']');
                return result;
            }
        }

        private static string ReadString(string s, ref int i)
        {
            Expect(s, ref i, '"');
            int start = i;
            while (i < s.Length && s[i] != '"' && s[i] != '\\') i++;
            if (i < s.Length && s[i] == '"') return s.Substring(start, i++ - start);

            var text = new StringBuilder(s, start, i - start, 64);
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') return text.ToString();
                if (c != '\\') { text.Append(c); continue; }
                if (i >= s.Length) break;
                c = s[i++];
                switch (c)
                {
                    case 'b': text.Append('\b'); break;
                    case 'f': text.Append('\f'); break;
                    case 'n': text.Append('\n'); break;
                    case 'r': text.Append('\r'); break;
                    case 't': text.Append('\t'); break;
                    case 'u':
                        if (i + 4 > s.Length || !ushort.TryParse(s.Substring(i, 4), NumberStyles.AllowHexSpecifier,
                                CultureInfo.InvariantCulture, out ushort code))
                        {
                            throw Error("bad \\u escape", i);
                        }
                        text.Append((char)code);
                        i += 4;
                        break;
                    case '"': case '\\': case '/': text.Append(c); break;
                    default: throw Error("bad escape", i);
                }
            }
            throw Error("unterminated string", i);
        }

        private static object ReadNumber(string s, ref int i)
        {
            int start = i;
            while (i < s.Length && (char.IsDigit(s[i]) || "+-.eE".IndexOf(s[i]) >= 0)) i++;
            if (!double.TryParse(s.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture, out double number))
            {
                throw Error("a value was expected", start);
            }
            return number;
        }

        private static void ReadWord(string s, ref int i, string word)
        {
            if (string.CompareOrdinal(s, i, word, 0, word.Length) != 0) throw Error("a value was expected", i);
            i += word.Length;
        }

        private static void Expect(string s, ref int i, char c)
        {
            if (i >= s.Length || s[i] != c) throw Error($"'{c}' was expected", i);
            i++;
        }

        private static void SkipSpace(string s, ref int i)
        {
            while (i < s.Length && (s[i] == ' ' || s[i] == '\n' || s[i] == '\r' || s[i] == '\t')) i++;
        }

        private static FormatException Error(string message, int position) =>
            new FormatException($"Invalid JSON at character {position}: {message}.");

        private static void WriteValue(StringBuilder o, object value)
        {
            switch (value)
            {
                case null: o.Append("null"); break;
                case bool b: o.Append(b ? "true" : "false"); break;
                case string text: WriteString(o, text); break;
                case int n: o.Append(n.ToString(CultureInfo.InvariantCulture)); break;
                case double d: o.Append(d.ToString("R", CultureInfo.InvariantCulture)); break;
                case JsonObject map:
                    o.Append('{');
                    bool first = true;
                    foreach (KeyValuePair<string, object> pair in map)
                    {
                        if (!first) o.Append(',');
                        first = false;
                        WriteString(o, pair.Key);
                        o.Append(':');
                        WriteValue(o, pair.Value);
                    }
                    o.Append('}');
                    break;
                case List<object> list:
                    o.Append('[');
                    for (int i = 0; i < list.Count; i++)
                    {
                        if (i > 0) o.Append(',');
                        WriteValue(o, list[i]);
                    }
                    o.Append(']');
                    break;
                default: throw new ArgumentException($"Cannot write a {value.GetType().Name} as JSON.");
            }
        }

        private static void WriteString(StringBuilder o, string text)
        {
            o.Append('"');
            foreach (char c in text)
            {
                if (c == '"' || c == '\\') o.Append('\\').Append(c);
                else if (c < ' ') o.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                else o.Append(c);
            }
            o.Append('"');
        }
    }

    /// <summary>A JSON object with typed access. A missing key and null are the same.</summary>
    internal sealed class JsonObject : Dictionary<string, object>
    {
        public JsonObject() : base(StringComparer.Ordinal)
        {
        }

        public string Text(string key) => Get<string>(key, null);
        public JsonObject Object(string key) => Get<JsonObject>(key, null);
        public List<object> List(string key) => Get<List<object>>(key, null);
        public bool Flag(string key, bool missing) => Get(key, missing);
        public double Number(string key, double missing) => Get(key, missing);
        public double? Number(string key) => Has(key) ? Get(key, 0.0) : (double?)null;
        public bool Has(string key) => TryGetValue(key, out object value) && value != null;

        /// <summary>A misspelled key, or one from a newer format, would otherwise silently leave the default.</summary>
        /// <exception cref="FormatException">Thrown when there is another key.</exception>
        public void AllowOnly(string where, params string[] known)
        {
            foreach (string key in Keys)
            {
                if (Array.IndexOf(known, key) < 0) throw new FormatException($"Unknown key in {where}: \"{key}\".");
            }
        }

        /// <exception cref="FormatException">Thrown when the value has another type.</exception>
        private T Get<T>(string key, T missing)
        {
            if (!TryGetValue(key, out object value) || value == null) return missing;
            return value is T typed ? typed : throw new FormatException($"\"{key}\" has the wrong type.");
        }
    }
}
