using System.Collections;
using System.Linq;
using Mogul.Presentation.Session;
using Mogul.Presentation.Visitors;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>Visitors drawn by the game (game-play-visitor-spawning 7.2).</summary>
    public sealed class VisitorRenderSourceTests : HudFixture
    {
        [UnityTest]
        public IEnumerator ASkier_IsDrawnWhereItSkis_AndAGuestInAHotel_IsNot()
        {
            yield return NewGame();
            var runner = SimulationRunner.Current;
            var session = runner.Session;
            var source = runner.GetComponent<VisitorRenderSource>();
            Assert.IsNotNull(source, "the runner draws the visitors");

            var field = session.Field;
            var at = new float2(field.WidthMetres * 0.5f, field.DepthMetres * 0.5f);
            session.AddHotel(HotelCatalogue.IdOf(HotelSize.Small, HotelVariant.Regular), 18, at);
            var group = session.SpawnTestVisitors().Stay;
            Assert.IsNotNull(group);
            var guest = session.Visitors.Registry.Find(group.Members[0]);
            var skier = session.Visitors.Registry.Find(group.Members[1]);
            guest.State = VisitorState.InAccommodation;
            var slope = at + new float2(30f, 200f);
            skier.State = VisitorState.Skiing;
            skier.Position = skier.PreviousPosition = slope;
            yield return null;
            source.Fill();

            var drawn = source.DrawnIds.ToList();
            CollectionAssert.Contains(drawn, skier.Id, "the skier is drawn");
            CollectionAssert.DoesNotContain(drawn, guest.Id, "a guest in the hotel is not");
            var instance = source.Instances.ToArray().First(i => i.Id == skier.Id);
            Assert.Less(math.distance(new float2(instance.Position.x, instance.Position.z), slope), 0.5f, "where it skis");
            var ground = Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(field.AltitudeAt(slope.x, slope.y));
            Assert.AreEqual(ground, instance.Position.y, 0.05f, "on the snow");
            Assert.AreEqual(skier.Appearance.PackedColours, instance.Colours, "in its own colours");
        }
    }
}
