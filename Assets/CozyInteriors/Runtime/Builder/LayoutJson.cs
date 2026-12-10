using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace CozyInteriors
{
    /// <summary>RoomLayout to and from JSON (schema version 1). Write uses a fixed key order, metres rounded to 1 mm and the invariant culture,
    /// so the same layout always gives the same bytes. Read never throws; it also accepts NaN and Infinity, which hand-edited files contain.</summary>
    public static class LayoutJson
    {
        /// <summary>Start of the skipped line written when a layout holds more than BuilderSettings.MaxItems items.</summary>
        public const string LimitPrefix = "Items past the limit:";
        /// <summary>Largest wall segment or surface index a layout may name; larger values are skipped and listed.</summary>
        public const int MaxIndex = 4095;

        static string I(int v) => v.ToString(CultureInfo.InvariantCulture);

        /// <summary>The layout as JSON text.</summary>
        public static string Write(RoomLayout l)
        {
            var sb = new StringBuilder(128 + l.items.Count * 96);
            sb.Append("{\n  \"format\": \"").Append(RoomLayout.Format).Append("\",\n  \"version\": ").Append(I(RoomLayout.Version)).Append(",\n");
            sb.Append("  \"shell\": "); Str(sb, l.shell); sb.Append(",\n");
            sb.Append("  \"theme\": "); Str(sb, l.theme); sb.Append(",\n");
            sb.Append("  \"floor\": "); Str(sb, l.floor); sb.Append(",\n");
            sb.Append("  \"wall\": "); Str(sb, l.wall); sb.Append(",\n");
            sb.Append("  \"walls\": [");
            for (int i = 0; i < l.walls.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append('[').Append(I(l.walls[i].segment)).Append(", "); Str(sb, l.walls[i].finish); sb.Append(']');
            }
            sb.Append("],\n  \"items\": [");
            for (int i = 0; i < l.items.Count; i++)
            {
                var it = l.items[i];
                sb.Append(i > 0 ? ",\n    " : "\n    ").Append("{ \"id\": "); Str(sb, it.id);
                sb.Append(", \"p\": ["); Num(sb, it.p.x); sb.Append(", "); Num(sb, it.p.y); sb.Append(", "); Num(sb, it.p.z);
                sb.Append("], \"r\": ").Append(I(it.r)).Append(", \"on\": ").Append(I(it.on));
                if (it.on >= 0) sb.Append(", \"s\": ").Append(I(it.s));
                if (it.w >= 0) sb.Append(", \"w\": ").Append(I(it.w));
                sb.Append(" }");
            }
            sb.Append(l.items.Count > 0 ? "\n  ]\n}\n" : "]\n}\n");
            return sb.ToString();
        }

        static void Str(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (var c in s ?? "")
            {
                if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                else if (c < ' ' || c > '~') sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                else sb.Append(c);
            }
            sb.Append('"');
        }

        /// <summary>Metres to 1 mm, no trailing zeros, never "-0". Non-finite values write 0 and the rest is clamped to MaxCoordinate, as Read does.</summary>
        static void Num(StringBuilder sb, float v)
        {
            v = float.IsFinite(v) ? Mathf.Clamp(v, -BuilderSettings.MaxCoordinate, BuilderSettings.MaxCoordinate) : 0f;
            long mm = (long)Math.Round(v * 1000.0, MidpointRounding.AwayFromZero);
            if (mm < 0) { sb.Append('-'); mm = -mm; }
            sb.Append((mm / 1000).ToString(CultureInfo.InvariantCulture));
            long f = mm % 1000;
            if (f == 0) return;
            sb.Append('.');
            if (f < 100) sb.Append('0');
            if (f < 10) sb.Append('0');
            while (f % 10 == 0) f /= 10;
            sb.Append(f.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>Metres rounded to 1 mm, as Write stores them.</summary>
        public static float Round(float v) => (float)(Math.Round(v * 1000.0, MidpointRounding.AwayFromZero) / 1000.0);

        /// <summary>Reads a layout. Unknown format, a newer version or malformed JSON give an error; bad values are clamped and listed; items
        /// that point at a missing parent, beyond the 2,000 limit or without an id are skipped and listed. Ids, surfaces and wall segments are
        /// checked by the builder, which knows the catalogue and the shell.</summary>
        public static LoadResult Read(string json)
        {
            var res = new LoadResult();
            try { ReadInto(json, res); }
            catch (FormatException e) { res.error = "Not valid JSON: " + e.Message; }
            catch (Exception e) { res.error = "Could not read the layout: " + e.Message; }
            if (res.error != null) res.layout = null;
            return res;
        }

        static void ReadInto(string json, LoadResult res)
        {
            if (string.IsNullOrWhiteSpace(json)) { res.error = "The layout is empty."; return; }
            var root = new Parser(json).Document() as Dictionary<string, object>;
            if (root == null) { res.error = "Not a CozyRoom layout: the text is not a JSON object."; return; }
            if (!(Get(root, "format") is string format) || format != RoomLayout.Format) { res.error = "Not a CozyRoom layout: format is missing or wrong."; return; }
            if (!(Get(root, "version") is double version) || double.IsNaN(version)) { res.error = "The layout has no version number."; return; }
            if (version > RoomLayout.Version) { res.error = $"The layout is version {version.ToString(CultureInfo.InvariantCulture)}; this builder reads version {RoomLayout.Version}. Update Cozy Interiors to load it."; return; }
            if (version < 1) { res.error = $"Unknown layout version {version.ToString(CultureInfo.InvariantCulture)}."; return; }

            var l = new RoomLayout
            {
                shell = Get(root, "shell") as string ?? "",
                theme = Get(root, "theme") as string ?? "",
                floor = Get(root, "floor") as string ?? "",
                wall = Get(root, "wall") as string ?? "",
            };
            if (Get(root, "walls") is List<object> walls)
                for (int k = 0; k < walls.Count; k++)
                {
                    if (walls[k] is List<object> e && e.Count == 2 && e[0] is double seg && IsWhole(seg) && seg >= 0 && seg <= MaxIndex && e[1] is string f)
                        l.walls.Add(new WallFinish { segment = (int)seg, finish = f });
                    else res.skipped.Add($"walls entry {k}: not [segment, finish].");
                }

            var items = Get(root, "items") as List<object> ?? new List<object>();
            var newIndex = new int[items.Count];
            for (int k = 0; k < items.Count; k++)
            {
                newIndex[k] = -1;
                if (k >= BuilderSettings.MaxItems)
                {
                    res.skipped.Add($"{LimitPrefix} items {BuilderSettings.MaxItems + 1} to {items.Count} were not loaded; a layout holds at most {BuilderSettings.MaxItems} items.");
                    break;
                }
                if (!(items[k] is Dictionary<string, object> o) || !(Get(o, "id") is string id) || id.Length == 0)
                {
                    res.skipped.Add($"Item {k}: no id.");
                    continue;
                }
                string who = $"Item {k} ({id})";
                var it = new LayoutItem { id = id, source = k };

                int on = -1;
                if (Get(o, "on") is double dOn)
                {
                    if (!IsWhole(dOn) || dOn < -1 || dOn >= k) { res.skipped.Add($"{who}: on {Show(dOn)} does not point at an earlier item."); continue; }
                    on = (int)dOn;
                    if (on >= 0 && newIndex[on] < 0) { res.skipped.Add($"{who}: the item it stands on was skipped."); continue; }
                }
                it.on = on >= 0 ? newIndex[on] : -1;
                if (Get(o, "s") is double dS)
                {
                    if (!IsWhole(dS) || dS < 0 || dS > MaxIndex) { res.skipped.Add($"{who}: s {Show(dS)} is not a surface index."); continue; }
                    it.s = (int)dS;
                }
                if (Get(o, "w") is double dW)
                {
                    if (!IsWhole(dW) || dW < -1 || dW > MaxIndex) { res.skipped.Add($"{who}: w {Show(dW)} is not a wall index."); continue; }
                    it.w = (int)dW;
                }

                var p = Vector3.zero;
                if (Get(o, "p") is List<object> pl && pl.Count == 3 && pl[0] is double && pl[1] is double && pl[2] is double)
                {
                    bool bad = false;
                    for (int a = 0; a < 3; a++)
                    {
                        double v = (double)pl[a];
                        if (double.IsNaN(v)) { v = 0; bad = true; }
                        else if (v > BuilderSettings.MaxCoordinate || v < -BuilderSettings.MaxCoordinate) { v = Math.Sign(v) * BuilderSettings.MaxCoordinate; bad = true; }
                        p[a] = Round((float)v);
                    }
                    if (bad) res.clamped.Add($"{who}: position out of range, clamped to {Show(p.x)} {Show(p.y)} {Show(p.z)}.");
                }
                else res.clamped.Add($"{who}: no position, set to 0 0 0.");
                it.p = p;

                if (Get(o, "r") is double dr)
                {
                    if (double.IsNaN(dr) || double.IsInfinity(dr)) { dr = 0; res.clamped.Add($"{who}: turn is not a number, set to 0."); }
                    it.r = (int)(((Math.Round(dr) % 360) + 360) % 360);
                }
                newIndex[k] = l.items.Count;
                l.items.Add(it);
            }
            res.layout = l;
        }

        static bool IsWhole(double d) => !double.IsNaN(d) && !double.IsInfinity(d) && Math.Abs(d - Math.Round(d)) < 1e-9;
        static string Show(double d) => d.ToString("0.###", CultureInfo.InvariantCulture);
        static object Get(Dictionary<string, object> o, string key) => o.TryGetValue(key, out var v) ? v : null;

        /// <summary>Small JSON reader: objects, arrays, strings, numbers (plus NaN and Infinity), true, false, null.</summary>
        sealed class Parser
        {
            static readonly System.Text.RegularExpressions.Regex WellFormed = new System.Text.RegularExpressions.Regex(@"^-?\d+(\.\d+)?([eE][+-]?\d+)?$");
            readonly string s;
            int i, depth;
            public Parser(string text) { s = text; }

            FormatException Fail(string what) => new FormatException($"{what} at character {i}.");

            public object Document()
            {
                var v = Value();
                Ws();
                if (i < s.Length) throw Fail("Extra text after the end");
                return v;
            }

            void Ws() { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

            object Value()
            {
                Ws();
                if (i >= s.Length) throw Fail("Unexpected end");
                char c = s[i];
                if (c == '{' || c == '[')
                {
                    if (++depth > 64) throw Fail("Nested too deep");
                    var v = c == '{' ? (object)Obj() : Arr();
                    depth--;
                    return v;
                }
                switch (c)
                {
                    case '"': return Str();
                    case 't': Word("true"); return true;
                    case 'f': Word("false"); return false;
                    case 'n': Word("null"); return null;
                    case 'N': Word("NaN"); return double.NaN;
                    case 'I': Word("Infinity"); return double.PositiveInfinity;
                }
                if (c == '-' && i + 1 < s.Length && s[i + 1] == 'I') { i++; Word("Infinity"); return double.NegativeInfinity; }
                if (c == '-' || (c >= '0' && c <= '9')) return Number();
                throw Fail($"Unexpected '{c}'");
            }

            void Word(string w)
            {
                if (string.CompareOrdinal(s, i, w, 0, w.Length) != 0) throw Fail("Unknown word");
                i += w.Length;
            }

            double Number()
            {
                int start = i;
                while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
                var text = s.Substring(start, i - start);
                if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var d)) return d;
                // a well-formed number past double range (1e400) reads as infinity, so the clamp path lists it instead of rejecting the file
                if (WellFormed.IsMatch(text)) return text[0] == '-' ? double.NegativeInfinity : double.PositiveInfinity;
                throw Fail("Bad number");
            }

            string Str()
            {
                i++; // opening quote
                StringBuilder sb = null;
                int start = i;
                while (true)
                {
                    if (i >= s.Length) throw Fail("Unclosed string");
                    char c = s[i];
                    if (c == '"') break;
                    if (c != '\\') { sb?.Append(c); i++; continue; }
                    if (sb == null) sb = new StringBuilder().Append(s, start, i - start);
                    if (++i >= s.Length) throw Fail("Unclosed string");
                    char e = s[i++];
                    switch (e)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        case 'r': sb.Append('\r'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'u':
                            if (i + 4 > s.Length || !int.TryParse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var u)) throw Fail("Bad escape");
                            sb.Append((char)u); i += 4; break;
                        default: sb.Append(e); break;
                    }
                }
                var r = sb != null ? sb.ToString() : s.Substring(start, i - start);
                i++;
                return r;
            }

            List<object> Arr()
            {
                i++;
                var list = new List<object>();
                Ws();
                if (i < s.Length && s[i] == ']') { i++; return list; }
                while (true)
                {
                    list.Add(Value());
                    Ws();
                    if (i >= s.Length) throw Fail("Unclosed array");
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == ']') { i++; return list; }
                    throw Fail("Expected , or ]");
                }
            }

            Dictionary<string, object> Obj()
            {
                i++;
                var d = new Dictionary<string, object>(StringComparer.Ordinal);
                Ws();
                if (i < s.Length && s[i] == '}') { i++; return d; }
                while (true)
                {
                    Ws();
                    if (i >= s.Length || s[i] != '"') throw Fail("Expected a key");
                    var k = Str();
                    Ws();
                    if (i >= s.Length || s[i] != ':') throw Fail("Expected :");
                    i++;
                    d[k] = Value();
                    Ws();
                    if (i >= s.Length) throw Fail("Unclosed object");
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == '}') { i++; return d; }
                    throw Fail("Expected , or }");
                }
            }
        }
    }
}
