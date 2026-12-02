using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Mogul.Tests
{
    /// <summary>Guards the layer rules from docs/engine.md §5.</summary>
    public sealed class AssemblyBoundaryTests
    {
        private static readonly string[] Mathematics = { "Unity.Mathematics", "Unity.Collections", "Unity.Burst" };

        private static readonly string[] Presentation3D =
        {
            "Unity.RenderPipelines.Universal.Runtime", "Unity.RenderPipelines.Core.Runtime",
            "Unity.Splines", "Unity.Cinemachine", "Unity.InputSystem",
        };

        /// <summary>Allowed references per layer. <c>null</c> means anything (Editor).</summary>
        private static readonly Dictionary<string, HashSet<string>> Allowed = new()
        {
            ["Mogul.Simulation"] = new HashSet<string>(Mathematics),
            ["Mogul.Presentation"] = new HashSet<string>(Mathematics.Concat(Presentation3D).Append("Mogul.Simulation")),
            ["Mogul.UI"] = new HashSet<string>(Mathematics.Append("Mogul.Simulation").Append("Unity.InputSystem")),
            ["Mogul.Tools"] = new HashSet<string>(Mathematics.Concat(Presentation3D)
                .Concat(new[] { "Mogul.Simulation", "Mogul.Presentation", "Mogul.UI" })),
            ["Mogul.Editor"] = null,
        };

        private static Dictionary<string, JObject> LoadLayerAsmdefs()
        {
            var result = new Dictionary<string, JObject>();
            foreach (var path in Directory.GetFiles(ProjectPaths.MogulAssets, "Mogul.*.asmdef", SearchOption.AllDirectories))
            {
                var json = JObject.Parse(File.ReadAllText(path));
                result[(string)json["name"]] = json;
            }

            return result;
        }

        [Test]
        public void EveryLayerAssemblyExists()
        {
            var asmdefs = LoadLayerAsmdefs();
            CollectionAssert.AreEquivalent(Allowed.Keys, asmdefs.Keys);
        }

        [Test]
        public void ReferencesStayInsideTheAllowedGraph()
        {
            var violations = new List<string>();
            foreach (var (name, json) in LoadLayerAsmdefs())
            {
                if (!Allowed.TryGetValue(name, out var allowed))
                {
                    violations.Add($"{name}: unknown layer assembly");
                    continue;
                }

                if (allowed == null)
                {
                    continue;
                }

                foreach (var reference in json["references"]?.Values<string>() ?? Enumerable.Empty<string>())
                {
                    if (reference.StartsWith("GUID:", StringComparison.Ordinal))
                    {
                        violations.Add($"{name}: reference by GUID ({reference}); use assembly names so this test can check them");
                    }
                    else if (!allowed.Contains(reference))
                    {
                        violations.Add($"{name} must not reference {reference}");
                    }
                }
            }

            Assert.IsEmpty(violations, string.Join("\n", violations));
        }

        [Test]
        public void EditorAssemblyIsEditorOnly()
        {
            var editor = LoadLayerAsmdefs()["Mogul.Editor"];
            CollectionAssert.AreEqual(new[] { "Editor" }, editor["includePlatforms"]!.Values<string>().ToArray());
        }

        [Test]
        public void SimulationHasNoUnityObjects()
        {
            var simulation = AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == "Mogul.Simulation");
            var offenders = simulation.GetTypes()
                .Where(t => typeof(UnityEngine.Object).IsAssignableFrom(t))
                .Select(t => t.FullName)
                .ToList();

            Assert.IsEmpty(offenders, "Simulation types must be plain C#: " + string.Join(", ", offenders));
        }
    }
}
