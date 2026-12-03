using System.Linq;
using Mogul.Presentation.Viewing;
using NUnit.Framework;

namespace Mogul.Tests.Viewing
{
    /// <summary>The Camera action map (navigation task 3.1, design §8).</summary>
    public sealed class CameraInputActionsTests
    {
        [Test]
        public void TheGeneratedClassHasTheCameraMapWithAllEightActions()
        {
            var actions = new MogulInputActions();
            try
            {
                var map = actions.asset.FindActionMap("Camera", throwIfNotFound: true);
                CollectionAssert.AreEqual(
                    new[] { "Point", "Drag", "Orbit", "TiltModifier", "Zoom", "Move", "Rotate", "Tilt" },
                    map.actions.Select(a => a.name));
                Assert.That(actions.Camera.Point, Is.Not.Null, "the wrapper exposes the map");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(actions.asset); // the generated Dispose() uses Destroy, which edit mode refuses
            }
        }

        [TestCase("Point", "<Pointer>/position")]
        [TestCase("Drag", "<Mouse>/leftButton")]
        [TestCase("Orbit", "<Mouse>/rightButton", "<Mouse>/middleButton")]
        [TestCase("TiltModifier", "<Keyboard>/ctrl")]
        [TestCase("Zoom", "<Mouse>/scroll/y")]
        [TestCase("Move", "<Keyboard>/w", "<Keyboard>/s", "<Keyboard>/a", "<Keyboard>/d", "<Keyboard>/upArrow", "<Keyboard>/downArrow", "<Keyboard>/leftArrow", "<Keyboard>/rightArrow")]
        [TestCase("Rotate", "<Keyboard>/q", "<Keyboard>/e")]
        [TestCase("Tilt", "<Keyboard>/f", "<Keyboard>/r")]
        public void BindingsMatchTheDesign(string action, params string[] paths)
        {
            var actions = new MogulInputActions();
            try
            {
                var bound = actions.asset.FindAction("Camera/" + action, throwIfNotFound: true).bindings
                    .Where(b => !b.isComposite).Select(b => b.path).ToArray();
                CollectionAssert.AreEquivalent(paths, bound);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(actions.asset); // the generated Dispose() uses Destroy, which edit mode refuses
            }
        }
    }
}
