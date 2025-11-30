using CommandLine;
using CommandLine.Text;
using System.Text;

namespace SuikodenSaveDecrypter;

internal class Program
{
    private class CommonOptions
    {
        [Option('i', "input", Required = true, HelpText = "Input save file to read.")]
        public string InputFile { get; set; } = "";

        [Option('o', "output", Required = true, HelpText = "Output save file to write.")]
        public string OutputFile { get; set; } = "";
    }

    [Verb("decrypt", HelpText = "Decrypt the save file to a json.")]
    private class DecryptOptions : CommonOptions
    {
        [Option('p', "prettify", HelpText = "Indent the json.")]
        public bool Prettify { get; set; }

        [Usage]
        public static IEnumerable<Example> Examples
        {
            get
            {
                yield return new("Decrypt a save file in a formatted json", new DecryptOptions { InputFile = "Data1", OutputFile = "Data1.json", Prettify = true });
            }
        }
    }

    [Verb("encrypt", HelpText = "Encrypt the save file from a json.")]
    private class EncryptOptions : CommonOptions
    {
        [Usage]
        public static IEnumerable<Example> Examples
        {
            get
            {
                yield return new("Encrypt a save file", new EncryptOptions { InputFile = "Data1.json", OutputFile = "Data1" });
            }
        }
    }

    public static void ShowHeader()
    {
        Console.WriteLine(HeadingInfo.Default);
        Console.WriteLine(CopyrightInfo.Default);
        Console.WriteLine();
    }

    private static int Main(string[] args)
    {
        var parser = new Parser(config => config.HelpWriter = null);
        var result = parser.ParseArguments<DecryptOptions, EncryptOptions>(args);
        var exitCode = result.MapResult(
            (DecryptOptions options) => RunDecrypt(options),
            (EncryptOptions options) => RunEncrypt(options),
            errors => DisplayHelp(result, errors)
        );

        return exitCode;
    }

    private static int RunEncrypt(EncryptOptions options)
    {
        ShowHeader();

        if (!File.Exists(options.InputFile))
        {
            Console.Error.WriteLine($"Input file {options.InputFile} does not exist.");
            return 1;
        }

        try
        {
            var json = File.ReadAllText(options.InputFile, Encoding.UTF8);
            if (string.IsNullOrEmpty(json))
            {
                throw new InvalidDataException("Save file is empty");
            }

            json = Tools.FormatJson(json, false);
            var encryptedContent = Crypto.Encrypt(json);

            File.WriteAllText(options.OutputFile, encryptedContent, Encoding.UTF8);
            Console.WriteLine($"Save encrypted at {options.OutputFile}.");
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Failed to encrypt the save: {ex}");
            return 1;
        }

        return 0;
    }

    private static int RunDecrypt(DecryptOptions options)
    {
        ShowHeader();

        if (!File.Exists(options.InputFile))
        {
            Console.Error.WriteLine($"Input file {options.InputFile} does not exist.");
            return 1;
        }

        try
        {
            var content = File.ReadAllText(options.InputFile, Encoding.UTF8);
            if (string.IsNullOrEmpty(content))
            {
                throw new InvalidDataException("Save file is empty");
            }

            var json = Crypto.Decrypt(content);
            json = Tools.FormatJson(json, options.Prettify);

            File.WriteAllText(options.OutputFile, json, Encoding.UTF8);
            Console.WriteLine($"Save decrypted at {options.OutputFile}.");
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Failed to decrypt the save: {ex}");
            return 1;
        }

        return 0;
    }

    private static int DisplayHelp(ParserResult<object> parserResult, IEnumerable<Error> errors)
    {
        var helpText = HelpText.AutoBuild(parserResult,
            h =>
            {
                h.AddDashesToOption = true;
                h.AdditionalNewLineAfterOption = false;
                h.AddNewLineBetweenHelpSections = true;
                h.AutoVersion = false;
                h.AutoHelp = false;

                return h;
            },
            e => e,
            true
        );

        Console.WriteLine(helpText);

        var exitCode = errors.IsHelp() || errors.IsVersion() ? -1 : -2;
        return exitCode;
    }
}