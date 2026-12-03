using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Mogul.Simulation.Viewing;
using NUnit.Framework;

namespace Mogul.Tests.Viewing
{
    /// <summary>The camera contracts the UI uses stay plain C# (navigation task 1.6).</summary>
    public sealed class ViewingContractTests
    {
        [Test]
        public void ViewingTypesUseNoUnityEngineTypes()
        {
            var types = typeof(ICameraControls).Assembly.GetTypes()
                .Where(t => t.Namespace == "Mogul.Simulation.Viewing")
                .ToList();
            CollectionAssert.IsSupersetOf(types.Select(t => t.Name),
                new[] { "ICameraControls", "CameraControls", "IPointerOverUi", "PointerOverUi", "CameraView", "CameraLimits", "CameraRigMath", "CameraViewText", "PlayArea", "PlayAreaDefinition", "AreaDefinition" });

            const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            var offenders = new List<string>();
            foreach (var type in types)
            {
                var used = type.GetFields(all).Select(f => f.FieldType)
                    .Concat(type.GetProperties(all).Select(p => p.PropertyType))
                    .Concat(type.GetMethods(all).SelectMany(m => m.GetParameters().Select(p => p.ParameterType).Append(m.ReturnType)));
                offenders.AddRange(used.Where(IsUnityEngine).Select(u => $"{type.Name} uses {u.FullName}"));
            }

            Assert.IsEmpty(offenders, string.Join("\n", offenders));
        }

        [Test]
        public void TheRegistriesStartEmptyAndCanBeCleared()
        {
            CameraControls.Current = null;
            PointerOverUi.Current = null;
            Assert.IsNull(CameraControls.Current);
            Assert.IsFalse(PointerOverUi.Check(default), "no HUD means nothing is over the UI");
        }

        private static bool IsUnityEngine(Type type)
        {
            while (type.HasElementType)
            {
                type = type.GetElementType();
            }

            return type.Namespace != null && type.Namespace.StartsWith("UnityEngine", StringComparison.Ordinal);
        }
    }
}
