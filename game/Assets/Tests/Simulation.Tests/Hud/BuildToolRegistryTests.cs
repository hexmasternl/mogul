using System;
using Mogul.UI.Build;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>A build tool that records what the registry asks of it.</summary>
    public sealed class FakeBuildTool : IBuildTool
    {
        public string Id => "fake";

        public string Label => "Fake";

        public bool IsActive { get; private set; }

        public int Begins { get; private set; }

        public VisualElement Layer { get; private set; }

        public event Action Ended;

        public void Begin(VisualElement layer)
        {
            Begins++;
            Layer = layer;
            IsActive = true;
            layer?.Add(new VisualElement { name = "fake-tool-ui" });
        }

        public void End()
        {
            if (!IsActive)
            {
                return;
            }

            IsActive = false;
            Ended?.Invoke();
        }
    }

    /// <summary>The build tool registry (spec build-menu; game-player-hud task 5.1).</summary>
    public sealed class BuildToolRegistryTests
    {
        [Test]
        public void NothingRegistered_NothingAvailable_AndNothingStarts()
        {
            var registry = new BuildToolRegistry();
            foreach (BuildCategory category in Enum.GetValues(typeof(BuildCategory)))
            {
                Assert.IsFalse(registry.IsAvailable(category), category.ToString());
                Assert.IsNull(registry.ToolFor(category));
                Assert.IsFalse(registry.Start(category), "an unavailable category does not start");
            }

            Assert.IsNull(registry.Active);
        }

        [Test]
        public void Register_MakesOnlyThatCategoryAvailable_AndRaisesRegistered()
        {
            var registry = new BuildToolRegistry();
            BuildCategory? raised = null;
            registry.Registered += c => raised = c;
            var tool = new FakeBuildTool();
            registry.Register(BuildCategory.Lifts, tool);

            Assert.AreEqual(BuildCategory.Lifts, raised);
            Assert.IsTrue(registry.IsAvailable(BuildCategory.Lifts));
            Assert.AreSame(tool, registry.ToolFor(BuildCategory.Lifts));
            Assert.IsFalse(registry.IsAvailable(BuildCategory.Slopes));
            Assert.IsFalse(registry.IsAvailable(BuildCategory.Accommodation));
        }

        [Test]
        public void RegisteringTheSameToolTwice_RaisesOnce()
        {
            var registry = new BuildToolRegistry();
            var count = 0;
            registry.Registered += _ => count++;
            var tool = new FakeBuildTool();
            registry.Register(BuildCategory.Lifts, tool);
            registry.Register(BuildCategory.Lifts, tool);
            Assert.AreEqual(1, count);
        }

        [Test]
        public void Start_BeginsTheTool_InTheToolLayer_AndMakesItActive()
        {
            var registry = new BuildToolRegistry { ToolLayer = new VisualElement() };
            var tool = new FakeBuildTool();
            registry.Register(BuildCategory.Lifts, tool);
            var changes = 0;
            registry.ActiveToolChanged += () => changes++;

            Assert.IsTrue(registry.Start(BuildCategory.Lifts));
            Assert.AreSame(tool, registry.Active);
            Assert.AreEqual(BuildCategory.Lifts, registry.ActiveCategory);
            Assert.AreEqual(1, tool.Begins);
            Assert.AreSame(registry.ToolLayer, tool.Layer);
            Assert.AreEqual(1, changes);
        }

        [Test]
        public void WhileAToolRuns_NoOtherStarts()
        {
            var registry = new BuildToolRegistry();
            var lifts = new FakeBuildTool();
            var slopes = new FakeBuildTool();
            registry.Register(BuildCategory.Lifts, lifts);
            registry.Register(BuildCategory.Slopes, slopes);
            registry.Start(BuildCategory.Lifts);

            Assert.IsFalse(registry.Start(BuildCategory.Slopes));
            Assert.IsFalse(registry.Start(BuildCategory.Lifts));
            Assert.AreEqual(0, slopes.Begins);
            Assert.AreEqual(1, lifts.Begins);
        }

        [Test]
        public void ToolEnding_ClearsActive_AndTheLayer_AndRaisesChanged()
        {
            var registry = new BuildToolRegistry { ToolLayer = new VisualElement() };
            var tool = new FakeBuildTool();
            registry.Register(BuildCategory.Lifts, tool);
            registry.Start(BuildCategory.Lifts);
            Assert.AreEqual(1, registry.ToolLayer.childCount);
            var changes = 0;
            registry.ActiveToolChanged += () => changes++;

            tool.End();
            Assert.IsNull(registry.Active);
            Assert.AreEqual(0, registry.ToolLayer.childCount, "the tool's UI is gone");
            Assert.AreEqual(1, changes);

            tool.End();
            Assert.AreEqual(1, changes, "a second End changes nothing");
            Assert.IsTrue(registry.Start(BuildCategory.Lifts), "the tool can start again");
            Assert.AreEqual(2, tool.Begins);
        }

        [Test]
        public void Publish_SetsCurrent_AndRaisesReady()
        {
            var registry = new BuildToolRegistry();
            BuildToolRegistry seen = null;
            void OnReady(BuildToolRegistry r) => seen = r;
            BuildToolRegistry.Ready += OnReady;
            try
            {
                BuildToolRegistry.Publish(registry);
                Assert.AreSame(registry, BuildToolRegistry.Current);
                Assert.AreSame(registry, seen);
            }
            finally
            {
                BuildToolRegistry.Ready -= OnReady;
                BuildToolRegistry.Publish(null);
            }

            Assert.IsNull(BuildToolRegistry.Current);
        }
    }
}
