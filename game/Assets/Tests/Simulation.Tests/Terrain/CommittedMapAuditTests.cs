using Mogul.Editor.Maps;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;

namespace Mogul.Tests.Terrain
{
    /// <summary>
    /// The full audit against the committed map (design §8): heights from <c>BaseHeights.bytes</c>, trees and
    /// rocks from the tiles, tracks and shacks from <c>BaseMap.asset</c>. Catches a hand edit or a stale asset.
    /// </summary>
    public sealed class CommittedMapAuditTests
    {
        private static BaseMapDefinition _definition;
        private static HeightField _field;

        private static BaseMapDefinition Definition =>
            _definition ??= AssetDatabase.LoadAssetAtPath<BaseMapDefinition>(BaseMapWriter.Folder + "BaseMap.asset");

        private static HeightField Field => _field ??= Definition.LoadHeightField();

        private static AuditSamples Samples() => new AuditSamples(Field, new MapRegions(Definition.Settings.Settings));

        [Test]
        public void TheCommittedMapPassesTheFullAudit()
        {
            Assert.That(Definition, Is.Not.Null, "BaseMap.asset");
            Assert.That(Definition.AuditPassed, Is.True, "the audit passed when the map was written");
            Assert.That(Definition.SettingsHash, Is.EqualTo(BaseMapSettingsAsset.Hash(Definition.Settings.Settings)), "written from the committed settings");
            Assert.That(Definition.GeneratorVersion, Is.EqualTo(BaseMapSettings.GeneratorVersion), "written by this generator version");

            var report = MapAudit.Run(Samples(), Definition.BuildCover());
            Assert.That(report.Passed, Is.True, report.ToString());
        }

        [Test]
        public void ATreeMovedAboveTheTreelineFailsTheAudit()
        {
            var cover = Definition.BuildCover();
            Assert.That(cover.Trees.Count, Is.GreaterThan(1000));

            // A copy of the data with one tree moved to open mountain ground above 2,200 m.
            var high = FindGround(a => a > Mogul.Simulation.Terrain.MapProfile.Base.Treeline + 100f);
            var tree = cover.Trees[0];
            tree.Position = high;
            cover.Trees[0] = tree;

            var report = MapAudit.Run(Samples(), cover);
            Assert.That(report[MapAudit.Treeline].Passed, Is.False, report.ToString());
            Assert.That(report.Passed, Is.False);
        }

        private static float2 FindGround(System.Func<float, bool> altitude)
        {
            var field = Field;
            for (var z = field.SizeZ / 2; z < field.SizeZ; z += 16)
            {
                for (var x = field.SizeX / 4; x < field.SizeX * 3 / 4; x += 16)
                {
                    var p = new float2(x, z) * field.Spacing;
                    if (altitude(field.AltitudeAt(p.x, p.y)) && field.SteepnessAt(p.x, p.y) < 30f)
                    {
                        return p;
                    }
                }
            }

            throw new AssertionException("no such ground on the map");
        }
    }
}
