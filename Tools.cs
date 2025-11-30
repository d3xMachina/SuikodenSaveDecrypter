using LitJson;

namespace SuikodenSaveDecrypter;

public static class Tools
{
    public static string FormatJson(string json, bool prettify)
    {
        JsonData jsonData = JsonMapper.ToObject(json);
        var jsonWriter = new JsonWriter()
        {
            PrettyPrint = prettify,
            IndentValue = 2
        };

        JsonMapper.ToJson(jsonData, jsonWriter);
        return jsonWriter.ToString().Trim();
    }
}
