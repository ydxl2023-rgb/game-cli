using System; using System.Linq; using Newtonsoft.Json.Linq;
public static class Comparator { public static bool Compare(JToken a,JToken b,JArray changes,string path) { return JsonNumbersEqual(a,b,changes,path); }
    private static bool Near(float first, float second) { return first == second || Math.Abs(first - second) <= 0.00001f * Math.Max(1f, Math.Abs(second)); }
    private static bool JsonNumbersEqual(JToken actual, JToken expected)
    {
        return JsonNumbersEqual(actual, expected, null, "");
    }

    /// <summary>Compares native data with only proven zero/default and exact Inspector label mappings.</summary>
    /// <param name="actual">Actual Unity component subtree.</param>
    /// <param name="expected">Frozen original subtree.</param>
    /// <param name="normalizations">Optional record of every permitted mapping.</param>
    /// <param name="path">Exact source field path being compared.</param>
    /// <returns>Whether all semantic values and all other fields agree.</returns>
    private static bool JsonNumbersEqual(JToken actual, JToken expected, JArray normalizations, string path)
    {
        if (actual == null || expected == null)
            return actual == expected;

        if (expected is JObject expectedObject)
        {
            if (!(actual is JObject actualObject))
                return false;

            if (expectedObject.Count == 2 && actualObject.Count == 1
                && ZeroInteger(expectedObject["m_FileID"]) && ZeroInteger(expectedObject["m_PathID"])
                && ZeroInteger(actualObject["instanceID"]))
            {
                normalizations?.Add(new JObject { ["path"] = path, ["kind"] = "zeroPPtrToZeroInstance",
                    ["reason"] = "The original null asset pointer and native null instance have the same identity.",
                    ["expected"] = expectedObject.DeepClone(), ["actual"] = actualObject.DeepClone() });
                return true;
            }

            foreach (var extra in actualObject.Properties().Where(property => expectedObject[property.Name] == null))
            {
                if (EditorLabel(extra, path))
                {
                    normalizations?.Add(new JObject { ["path"] = path + "/" + extra.Name,
                        ["kind"] = "absentSourceInspectorLabelToEditorDefault", ["actual"] = extra.Value.DeepClone(),
                        ["reason"] = "This exact default labels an Inspector control and is not particle custom data." });
                    continue;
                }

                bool curveKey = expectedObject["time"] != null && expectedObject["value"] != null
                    && expectedObject["inSlope"] != null && expectedObject["outSlope"] != null;
                if (!curveKey || extra.Name != "tangentMode" || !ZeroInteger(extra.Value))
                    return false;

                normalizations?.Add(new JObject { ["path"] = path + "/tangentMode",
                    ["kind"] = "absentSourceTangentModeToEditorZero", ["actual"] = extra.Value.DeepClone(),
                    ["reason"] = "The Editor adds a zero tangent mode to an otherwise identical original curve key." });
            }

            return expectedObject.Properties().All(property => JsonNumbersEqual(actualObject[property.Name],
                property.Value, normalizations, path + "/" + property.Name));
        }
        if (expected is JArray expectedArray)
        {
            if (!(actual is JArray actualArray) || actualArray.Count != expectedArray.Count)
                return false;

            for (int index = 0; index < expectedArray.Count; index++)
                if (!JsonNumbersEqual(actualArray[index], expectedArray[index], normalizations, path + "/" + index))
                    return false;

            return true;
        }
        if (expected.Type == JTokenType.Float || expected.Type == JTokenType.Integer)
            return (actual.Type == JTokenType.Float || actual.Type == JTokenType.Integer)
                && Near((float)actual, (float)expected);

        return JToken.DeepEquals(actual, expected);
    }

    /// <summary>Requires an exact integer zero for pointer and Editor-default representation mappings.</summary>
    /// <param name="value">Actual or original serialized pointer/default field.</param>
    /// <returns>Whether the field is present and represents integer zero.</returns>
    private static bool ZeroInteger(JToken value)
    {
        return value != null && value.Type == JTokenType.Integer && (long)value == 0;
    }

    /// <summary>Recognizes only the exact additional default Inspector labels on CustomDataModule itself.</summary>
    /// <param name="property">An actual field absent from the original object.</param>
    /// <param name="path">Exact module path.</param>
    /// <returns>Whether this is an approved display label with its exact expected value.</returns>
    private static bool EditorLabel(JProperty property, string path)
    {
        if (!path.EndsWith("/CustomDataModule", StringComparison.Ordinal) || property.Value.Type != JTokenType.String)
            return false;

        if (property.Name == "colorLabel0" || property.Name == "colorLabel1")
            return (string)property.Value == "Color";

        string[] labels = { "X", "Y", "Z", "W" };
        for (int stream = 0; stream < 2; stream++)
            for (int component = 0; component < labels.Length; component++)
                if (property.Name == "vectorLabel" + stream + "_" + component)
                    return (string)property.Value == labels[component];

        return false;
    }
}