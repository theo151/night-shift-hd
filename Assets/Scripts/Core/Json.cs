using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace NightShift
{
    /// <summary>Minimal JSON reader (objects → Dictionary, arrays → List, numbers → double).</summary>
    public static class Json
    {
        public static object Parse(string s) { int i = 0; return Val(s, ref i); }
        static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
        static object Val(string s, ref int i)
        {
            Ws(s, ref i); char c = s[i];
            if (c == '{') { i++; var d = new Dictionary<string, object>(); Ws(s, ref i); if (s[i] == '}') { i++; return d; }
                while (true) { Ws(s, ref i); var k = Str(s, ref i); Ws(s, ref i); i++; d[k] = Val(s, ref i); Ws(s, ref i); if (s[i] == ',') { i++; continue; } i++; return d; } }
            if (c == '[') { i++; var l = new List<object>(); Ws(s, ref i); if (s[i] == ']') { i++; return l; }
                while (true) { l.Add(Val(s, ref i)); Ws(s, ref i); if (s[i] == ',') { i++; continue; } i++; return l; } }
            if (c == '"') return Str(s, ref i);
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
            if (s.Length - i >= 5 && string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
            int st = i; while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            return double.Parse(s.Substring(st, i - st), CultureInfo.InvariantCulture);
        }
        static string Str(string s, ref int i)
        {
            i++; var sb = new StringBuilder();
            while (s[i] != '"')
            {
                if (s[i] == '\\')
                {
                    i++; char e = s[i];
                    if (e == 'u') { sb.Append((char)int.Parse(s.Substring(i + 1, 4), NumberStyles.HexNumber)); i += 4; }
                    else sb.Append(e == 'n' ? '\n' : e == 't' ? '\t' : e == 'r' ? '\r' : e == 'b' ? '\b' : e == 'f' ? '\f' : e);
                }
                else sb.Append(s[i]);
                i++;
            }
            i++; return sb.ToString();
        }
        // accessors
        public static Dictionary<string, object> O(object o, string k) => (Dictionary<string, object>)((Dictionary<string, object>)o)[k];
        public static List<object> A(object o, string k) => (List<object>)((Dictionary<string, object>)o)[k];
        public static float F(object o, string k, float d = 0) { var dd = (Dictionary<string, object>)o; return dd.TryGetValue(k, out var v) && v is double x ? (float)x : d; }
        public static int I(object o, string k, int d = 0) { var dd = (Dictionary<string, object>)o; return dd.TryGetValue(k, out var v) && v is double x ? (int)x : d; }
        public static string S(object o, string k, string d = null) { var dd = (Dictionary<string, object>)o; return dd.TryGetValue(k, out var v) && v is string x ? x : d; }
        public static bool B(object o, string k) { var dd = (Dictionary<string, object>)o; return dd.TryGetValue(k, out var v) && v is bool x && x; }
        public static bool Has(object o, string k) => ((Dictionary<string, object>)o).ContainsKey(k) && ((Dictionary<string, object>)o)[k] != null;
        public static float[] Fa(object o, string k) { var l = A(o, k); var r = new float[l.Count]; for (int i = 0; i < r.Length; i++) r[i] = (float)(double)l[i]; return r; }
    }
}
