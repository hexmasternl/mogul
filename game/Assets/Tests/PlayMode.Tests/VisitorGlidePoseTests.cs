using System.Collections;
using System.Linq;
using Mogul.Presentation.Session;
using Mogul.Presentation.Visitors;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>A visitor gliding through a zone is drawn skiing (game-play-piste-lift-connections 6.2).</summary>
    public sealed class VisitorGlidePoseTests : HudFixture
    {
        [UnityTest]
        public IEnumerator AGlider_IsDrawnInTheSkiingPose_AndAWalkerIsNot()
        {
            yield return NewGame();
            var runner = SimulationRunner.Current;
            var session = runner.Session;
            var source = runner.GetComponent<VisitorRenderSource>();
            var field = session.Field;
            var at = new float2(field.WidthMetres * 0.5f, field.DepthMetres * 0.5f);
            session.AddHotel(HotelCatalogue.IdOf(HotelSize.Small, HotelVariant.Regular), 18, at);
            var group = session.SpawnTestVisitors().Stay;
            var skier = session.Visitors.Registry.Find(group.Members[0]);
            var glider = session.Visitors.Registry.Find(group.Members[1]);
            glider.Sport = skier.Sport;
            skier.State = VisitorState.Skiing;
            skier.Position = skier.PreviousPosition = at + new float2(30f, 200f);
            glider.State = VisitorState.Walking;
            glider.WalkPurpose = VisitorSystem.Glide;
            glider.Position = glider.PreviousPosition = glider.WalkTarget = at + new float2(-30f, 200f);
            Assert.AreEqual("Run_Straight", VisitorRenderSource.GroundPose(glider));
            yield return null;
            source.Fill();

            int ClipOf(Visitor v) => source.Instances.ToArray().First(i => i.Id == v.Id).Clip;
            Assert.AreEqual(ClipOf(skier), ClipOf(glider), "the glide is drawn with the skiing clip");

            glider.WalkPurpose = 0; // walking to a node on foot
            Assert.AreEqual("Walk_Carry", VisitorRenderSource.GroundPose(glider));
            source.Fill();
            Assert.AreNotEqual(ClipOf(skier), ClipOf(glider), "a walker is not drawn skiing");
        }
    }
}
