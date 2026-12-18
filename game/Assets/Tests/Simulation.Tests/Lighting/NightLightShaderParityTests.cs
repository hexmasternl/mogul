using System.Collections.Generic;
using System.IO;
using Mogul.Presentation.Lighting;
using Mogul.Simulation.Lighting;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Tests.Lighting
{
    /// <summary>
    /// MogulNightLights.hlsl against NightLightRules on a shared sample table (game-play-building-night-lights task 3.1,
    /// design D1). The GPU comparison needs a graphics device: it is inconclusive under -nographics.
    /// </summary>
    public sealed class NightLightShaderParityTests
    {
        private const string ComputePath = "Assets/Tests/Simulation.Tests/Lighting/NightLightParity.compute";
        private const string HlslPath = "Assets/Mogul/Presentation/Shaders/MogulNightLights.hlsl";

        private struct Sample
        {
            public NightLightClass Class;
            public uint Seed;
            public float Window;
            public float Sun;
            public float Hours;
        }

        private static List<Sample> Table()
        {
            var table = new List<Sample>();
            var suns = new[] { 20f, 0.4f, -0.2f, -1.1f, -2.6f, -3.9f, -4.7f, -5.3f, -12f };
            var hours = new[] { 3f, 6.9f, 7.2f, 8f, 10.9f, 11.4f, 11.6f, 12.5f, 15.1f, 15.6f, 19f };
            var windows = new[] { 0f, 1f / 65536f, 0.125f, 0.3711f, 0.5f, 0.8125f, 1f };
            for (var c = 0; c <= 4; c++)
            {
                for (var s = 1; s <= 4; s++)
                {
                    var seed = NightLightRules.BuildingSeed(c, s * 7919);
                    foreach (var sun in suns)
                    {
                        foreach (var h in hours)
                        {
                            foreach (var w in windows)
                            {
                                table.Add(new Sample { Class = (NightLightClass)c, Seed = seed, Window = w, Sun = sun, Hours = h });
                            }
                        }
                    }
                }
            }

            return table;
        }

        [Test]
        public void HlslUsesTheSameHashAndSaltsAsTheRules()
        {
            var hlsl = File.ReadAllText(Path.Combine(ProjectPaths.Project, HlslPath));
            foreach (var token in new[] { "747796405u", "2891336453u", "277803737u", ">> 28u) + 4u", ">> 22u", "0xFFFFFFu) / 16777216.0",
                         "0x9e3779b9u", "0x5bd1e995u", "0x27d4eb2fu", "0x165667b1u", "0x7feb352du", "lerp(0.8, 1.0", "windowKey * 31u + buildingSeed", "round(windowSeed * 65536.0)", "userValue >> 8" })
            {
                StringAssert.Contains(token, hlsl);
            }
        }

        [Test]
        public void GpuMatchesTheRules_OnTheSampleTable()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || !SystemInfo.supportsComputeShaders)
            {
                Assert.Inconclusive("No graphics device (-nographics): the GPU side of the sample table is not evaluated.");
            }

            var shader = AssetDatabase.LoadAssetAtPath<ComputeShader>(ComputePath);
            Assert.That(shader, Is.Not.Null);
            var tuning = NightLightTuning.Default;
            NightLightGlobals.TuningVectors(tuning, 1f, 1f, out var a, out var b, out var c, out var d);
            shader.SetVector("_MogulNightTuningA", a);
            shader.SetVector("_MogulNightTuningB", b);
            shader.SetVector("_MogulNightTuningC", c);
            shader.SetVector("_MogulNightTuningD", d);
            shader.SetVector("_MogulNightSun", new Vector4(0f, 0f, 1f, 0f));

            var table = Table();
            var keys = new uint[table.Count * 4];
            var inputs = new float[table.Count * 4];
            for (var i = 0; i < table.Count; i++)
            {
                keys[i * 4] = (uint)table[i].Class;
                keys[i * 4 + 1] = table[i].Seed;
                inputs[i * 4] = table[i].Window;
                inputs[i * 4 + 1] = table[i].Sun;
                inputs[i * 4 + 2] = table[i].Hours;
            }

            using var keyBuffer = new ComputeBuffer(table.Count, 16);
            using var inputBuffer = new ComputeBuffer(table.Count, 16);
            using var resultBuffer = new ComputeBuffer(table.Count, 16);
            keyBuffer.SetData(keys);
            inputBuffer.SetData(inputs);
            var kernel = shader.FindKernel("Evaluate");
            shader.SetBuffer(kernel, "_Keys", keyBuffer);
            shader.SetBuffer(kernel, "_Inputs", inputBuffer);
            shader.SetBuffer(kernel, "_Results", resultBuffer);
            shader.SetInt("_Count", table.Count);
            shader.Dispatch(kernel, (table.Count + 63) / 64, 1, 1);
            var results = new float[table.Count * 4];
            resultBuffer.GetData(results);

            var worst = 0f;
            for (var i = 0; i < table.Count; i++)
            {
                var s = table[i];
                var level = NightLightRules.Level(s.Class, s.Seed, s.Window, s.Sun, NightLightRules.HoursSinceNoon(s.Hours + 12f), tuning);
                var share = NightLightRules.ExpectedShare(s.Class, s.Seed, s.Sun, NightLightRules.HoursSinceNoon(s.Hours + 12f), tuning);
                worst = Mathf.Max(worst, Mathf.Abs(level - results[i * 4]), Mathf.Abs(share - results[i * 4 + 1]));
                Assert.That(results[i * 4], Is.EqualTo(level).Within(0.01f), $"level, sample {i}: {s.Class} seed {s.Seed} window {s.Window} sun {s.Sun} hours {s.Hours}");
                Assert.That(results[i * 4 + 1], Is.EqualTo(share).Within(0.01f), $"share, sample {i}");
                var entrance = NightLightRules.EntranceLevel(s.Class, s.Seed, s.Sun, NightLightRules.HoursSinceNoon(s.Hours + 12f), tuning);
                Assert.That(results[i * 4 + 2], Is.EqualTo(entrance).Within(0.01f), $"entrance, sample {i}");
                Assert.That(results[i * 4 + 3], Is.EqualTo(NightLightRules.WarmthT(s.Window, -0.1f)).Within(0.001f), $"warmth, sample {i}");
            }

            Debug.Log($"[NightLights] shader parity: {table.Count} samples, worst difference {worst:0.00000}");
        }
    }
}
