using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

internal static class CapsuleTest
{
    private static int passed;
    private static int failed;

    private static int Main()
    {
        Run("valid schema and inclusive bounds", TestValidSchemaAndPayload);
        Run("invalid bounds", TestInvalidBounds);
        Run("wrong types", TestWrongTypes);
        Run("duplicate strings", TestDuplicateStrings);
        Run("blocked links and references", TestBlockedLinks);
        Run("missing keys", TestMissingKeys);
        Run("control characters", TestControls);

        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }

    private static void Run(string name, Action test)
    {
        try
        {
            test();
            passed++;
            Console.WriteLine("PASS " + name);
        }
        catch (Exception ex)
        {
            failed++;
            Console.WriteLine("FAIL " + name + ": " + ex.Message);
        }
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private static void AssertInvalid(string json, string label)
    {
        try
        {
            Capsule.Parse(json);
        }
        catch (InvalidDataException)
        {
            return;
        }
        catch (Exception ex)
        {
            throw new Exception(label + ": expected InvalidDataException, got " + ex.GetType().Name);
        }
        throw new Exception(label + ": expected InvalidDataException, parse succeeded");
    }

    private static string[][] BaseLines()
    {
        return new string[][]
        {
            new string[] { "head alpha", "head bravo", "head charlie" },
            new string[] { "horn alpha", "horn bravo", "horn charlie" },
            new string[] { "ear alpha", "ear bravo", "ear charlie" },
            new string[] { "cheek alpha", "cheek bravo", "cheek charlie" },
            new string[] { "hand alpha", "hand bravo", "hand charlie" },
            new string[] { "idle alpha", "idle bravo", "idle charlie" },
            new string[] { "finish alpha", "finish bravo", "finish charlie" },
            new string[] { "return alpha", "return bravo", "return charlie" }
        };
    }

    private static string Q(string value)
    {
        StringBuilder b = new StringBuilder();
        b.Append('"');
        for (int i = 0; i < value.Length; i++)
        {
            char ch = value[i];
            if (ch == '"') b.Append("\\\"");
            else if (ch == '\\') b.Append("\\\\");
            else if (ch < 0x20 || ch > 0x7e) b.Append("\\u").Append(((int)ch).ToString("x4"));
            else b.Append(ch);
        }
        b.Append('"');
        return b.ToString();
    }

    private static string JsonArray(string[] values)
    {
        StringBuilder b = new StringBuilder("[");
        for (int i = 0; i < values.Length; i++)
        {
            if (i > 0) b.Append(',');
            b.Append(Q(values[i]));
        }
        b.Append(']');
        return b.ToString();
    }

    private static string[] RawRows(string[][] rows)
    {
        string[] raw = new string[rows.Length];
        for (int i = 0; i < rows.Length; i++) raw[i] = JsonArray(rows[i]);
        return raw;
    }

    private static string BuildRawJson(string[] kinds, string[] rawValues)
    {
        if (kinds.Length != rawValues.Length) throw new ArgumentException("kind/raw length mismatch");
        StringBuilder b = new StringBuilder("{");
        for (int i = 0; i < kinds.Length; i++)
        {
            if (i > 0) b.Append(',');
            b.Append(Q(kinds[i])).Append(':').Append(rawValues[i]);
        }
        b.Append('}');
        return b.ToString();
    }

    private static string BuildJson(string[][] rows)
    {
        return BuildRawJson(Capsule.Kinds, RawRows(rows));
    }

    private static string JsonWithRaw(int kindIndex, string rawValue)
    {
        string[] raw = RawRows(BaseLines());
        raw[kindIndex] = rawValue;
        return BuildRawJson(Capsule.Kinds, raw);
    }

    private static void TestValidSchemaAndPayload()
    {
        JavaScriptSerializer serializer = new JavaScriptSerializer();
        Dictionary<string, object> schema = serializer.DeserializeObject(Capsule.Schema()) as Dictionary<string, object>;
        Assert(schema != null, "schema is not an object");
        Assert((string)schema["type"] == "object", "schema type");
        Assert((bool)schema["additionalProperties"] == false, "schema additionalProperties");

        object[] required = schema["required"] as object[];
        Assert(required != null && required.Length == Capsule.Kinds.Length, "schema required length");
        HashSet<string> requiredSet = new HashSet<string>();
        foreach (object item in required)
        {
            string key = item as string;
            Assert(key != null, "schema required key type");
            Assert(requiredSet.Add(key), "schema duplicate required key");
        }

        Dictionary<string, object> properties = schema["properties"] as Dictionary<string, object>;
        Assert(properties != null && properties.Count == Capsule.Kinds.Length, "schema properties count");
        foreach (string kind in Capsule.Kinds)
        {
            Assert(requiredSet.Contains(kind), "schema required missing " + kind);
            Dictionary<string, object> spec = properties[kind] as Dictionary<string, object>;
            Assert(spec != null, "schema property missing " + kind);
            Assert((string)spec["type"] == "array", "schema property type " + kind);
            Assert(Convert.ToInt32(spec["minItems"]) == 3, "schema minItems " + kind);
            Assert(Convert.ToInt32(spec["maxItems"]) == 3, "schema maxItems " + kind);
            Dictionary<string, object> items = spec["items"] as Dictionary<string, object>;
            Assert(items != null && (string)items["type"] == "string", "schema item type " + kind);
        }

        string[][] rows = BaseLines();
        rows[0][0] = "  head alpha  ";
        rows[0][1] = "abc";
        rows[0][2] = new string('z', 36);

        Capsule capsule = Capsule.Parse(BuildJson(rows));
        Assert(capsule.Count == 24, "valid line count");
        Assert(capsule.Lines.Count == Capsule.Kinds.Length, "valid kind count");
        for (int i = 0; i < Capsule.Kinds.Length; i++)
        {
            string kind = Capsule.Kinds[i];
            Assert(capsule.Lines.ContainsKey(kind), "valid missing kind " + kind);
            string[] lines = capsule.Lines[kind];
            Assert(lines != null && lines.Length == 3, "valid lines length " + kind);
            for (int j = 0; j < 3; j++)
            {
                Assert(lines[j] == rows[i][j].Trim(), "valid trimmed value " + kind + " " + j);
            }
        }
    }

    private static void TestInvalidBounds()
    {
        AssertInvalid("", "empty input");
        AssertInvalid("   ", "whitespace input");

        string[][] rows = BaseLines();
        rows[0][0] = "ab";
        AssertInvalid(BuildJson(rows), "line below minimum length");

        rows = BaseLines();
        rows[0][0] = "   ";
        AssertInvalid(BuildJson(rows), "blank line after trim");

        rows = BaseLines();
        rows[0][0] = new string('a', 37);
        AssertInvalid(BuildJson(rows), "line above maximum length");

        rows = BaseLines();
        rows[0] = new string[] { "head alpha", "head bravo" };
        AssertInvalid(BuildJson(rows), "array below minimum items");

        rows = BaseLines();
        rows[0] = new string[] { "head alpha", "head bravo", "head charlie", "head delta" };
        AssertInvalid(BuildJson(rows), "array above maximum items");

        AssertInvalid(new string(' ', 12001) + BuildJson(BaseLines()), "payload above maximum length");
    }

    private static void TestWrongTypes()
    {
        AssertInvalid("[]", "top-level array");
        AssertInvalid("null", "top-level null");
        AssertInvalid("\"text\"", "top-level string");
        AssertInvalid("123", "top-level number");
        AssertInvalid("true", "top-level boolean");

        AssertInvalid(JsonWithRaw(0, "\"not an array\""), "kind value as string");
        AssertInvalid(JsonWithRaw(0, "{}"), "kind value as object");
        AssertInvalid(JsonWithRaw(0, "null"), "kind value as null");
        AssertInvalid(JsonWithRaw(0, "7"), "kind value as number");
        AssertInvalid(JsonWithRaw(0, "true"), "kind value as boolean");
        AssertInvalid(JsonWithRaw(1, "\"wrong kind\""), "non-first kind wrong type");

        AssertInvalid(JsonWithRaw(0, "[\"head alpha\", 42, \"head charlie\"]"), "line as number");
        AssertInvalid(JsonWithRaw(0, "[\"head alpha\", true, \"head charlie\"]"), "line as boolean");
        AssertInvalid(JsonWithRaw(0, "[\"head alpha\", null, \"head charlie\"]"), "line as null");
        AssertInvalid(JsonWithRaw(0, "[\"head alpha\", {}, \"head charlie\"]"), "line as object");
        AssertInvalid(JsonWithRaw(0, "[\"head alpha\", [], \"head charlie\"]"), "line as array");
    }

    private static void TestDuplicateStrings()
    {
        string[][] rows = BaseLines();
        rows[0][1] = rows[0][0];
        AssertInvalid(BuildJson(rows), "duplicate within one kind");

        rows = BaseLines();
        rows[0][2] = " " + rows[0][0] + " ";
        AssertInvalid(BuildJson(rows), "trimmed duplicate within one kind");

        rows = BaseLines();
        rows[1][2] = "  " + rows[0][0] + "  ";
        AssertInvalid(BuildJson(rows), "trimmed duplicate across kinds");
    }

    private static void TestBlockedLinks()
    {
        string[] blocked = new string[]
        {
            "http://a.io",
            "https://a.io",
            "HTTP://A.IO",
            "ftp://a.io",
            "www.a.io",
            "WWW.A.IO",
            "a@b.co",
            "a/bcd",
            "a\\bcd",
            "C:drive",
            "sk-test123",
            "abc123456"
        };

        for (int i = 0; i < blocked.Length; i++)
        {
            string token = blocked[i];
            string trimmed = token.Trim();
            Assert(trimmed.Length >= 3 && trimmed.Length <= 36, "blocked token outside line bounds: " + i);
            string[][] rows = BaseLines();
            rows[0][0] = token;
            AssertInvalid(BuildJson(rows), "blocked marker " + i + " " + token);
        }
    }

    private static void TestMissingKeys()
    {
        string[][] rows = BaseLines();
        int count = Capsule.Kinds.Length;
        for (int omitted = 0; omitted < count; omitted++)
        {
            string[] kinds = new string[count - 1];
            string[] raw = new string[count - 1];
            int p = 0;
            for (int i = 0; i < count; i++)
            {
                if (i == omitted) continue;
                kinds[p] = Capsule.Kinds[i];
                raw[p] = JsonArray(rows[i]);
                p++;
            }
            AssertInvalid(BuildRawJson(kinds, raw), "missing key " + Capsule.Kinds[omitted]);
        }

        string valid = BuildJson(BaseLines());
        string extra = valid.Substring(0, valid.Length - 1) + ",\"extra\":[]}";
        AssertInvalid(extra, "extra key");
    }

    private static void TestControls()
    {
        string[] controls = new string[]
        {
            "\u0000ab",
            "\u0001ab",
            "a\tbc",
            "a\nbc",
            "\u001fab",
            "\u007fab",
            "\u202eab"
        };

        for (int i = 0; i < controls.Length; i++)
        {
            string token = controls[i];
            Assert(token.Trim().Length >= 3, "control token below line bounds: " + i);
            string[][] rows = BaseLines();
            rows[0][0] = token;
            AssertInvalid(BuildJson(rows), "control character case " + i);
        }
    }
}
