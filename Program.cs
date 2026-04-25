using System;
using System.IO;
using System.Linq;
using YamlDotNet.RepresentationModel;

namespace Umber;

static class Program
{
    static int Main(string[] args)
    {
        string? fileRef = null;
        string? chartVersion = null;

        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-f") fileRef = args[i + 1];
            else if (args[i] == "-c") chartVersion = args[i + 1];
        }

        if (string.IsNullOrWhiteSpace(fileRef) || !File.Exists(fileRef))
        {
            Console.WriteLine("Template file not found.");
            return 1;
        }

        if (string.IsNullOrWhiteSpace(chartVersion))
        {
            Console.WriteLine("No chart versions specified.");
            return 1;
        }

        var charts = chartVersion.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Where(a => a.Contains('='))
            .Select(c =>
            {
                var s = c.Split('=', 2, StringSplitOptions.RemoveEmptyEntries);
                return (Name: s[0], Version: s[1]);
            })
            .ToList();

        var yaml = new YamlStream();
        using (var file = File.OpenText(fileRef))
        {
            yaml.Load(file);
        }

        var mapping = (YamlMappingNode)yaml.Documents[0].RootNode;
        var dependencies = (YamlSequenceNode)mapping.Children[new YamlScalarNode("dependencies")];

        foreach (var dependency in dependencies)
        {
            var name = dependency["name"].ToString();
            var chart = charts.FirstOrDefault(c => c.Name == name);

            if (chart != default)
            {
                ((YamlScalarNode)dependency["version"]).Value = chart.Version;
            }
        }

        using var output = File.OpenWrite(fileRef);
        output.SetLength(0);
        using var sw = new StreamWriter(output);
        yaml.Save(sw, false);

        return 0;
    }
}
