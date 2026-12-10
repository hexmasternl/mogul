using System.Collections.Generic;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>
    /// Glide legs on the T-bar loop (game-play-piste-lift-connections 6.2): from the lift exit to the slope's official
    /// start point, the run between the official points, and from the official end point to the queue entrance.
    /// </summary>
    public sealed class GlideLegTests
    {
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static long At(double hour) => VisitorSystem.At(Day, hour);

        [Test]
        public void TheTBarLoop_GlidesFromTheExitAndToTheQueue_AndRunsBetweenTheOfficialPoints()
        {
            var (system, world) = VisitorSim.HotelWorld();
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            for (var i = 0; i < 3; i++)
            {
                system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 4, 7, At(7.0));
            }

            foreach (var v in system.Registry.All)
            {
                v.Skill = VisitorSkill.Intermediate;
            }

            var net = world.Network;
            Assert.AreEqual(NetworkLiftKind.Tow, net.Lifts[1].Kind, "the loop's lift is a tow lift");
            var slope = net.Slopes[1];
            var topZone = net.Zones[slope.StartZoneId];
            var bottomZone = net.Zones[slope.EndZoneId];
            var skiing = new Dictionary<int, bool>();
            var gliding = new Dictionary<int, int>(); // visitor → the node of its glide
            var glidesOntoThePiste = 0;
            var glidesToTheQueue = 0;
            var runsEnded = 0;
            var queuedAfterAGlide = 0;

            VisitorSim.Run(system, world, At(8.0), At(11.0), 1, _ =>
            {
                foreach (var v in system.Registry.All)
                {
                    skiing.TryGetValue(v.Id, out var wasSkiing);
                    if (wasSkiing && v.State != VisitorState.Skiing)
                    {
                        runsEnded++;
                    }

                    if (v.State == VisitorState.Skiing)
                    {
                        var e = net.Edge(v.Edge);
                        Assert.GreaterOrEqual(v.Along, slope.OfficialStart - 0.01f, "the run starts at the official start point");
                        Assert.AreEqual(NetworkEdgeKind.Slope, e.Kind);
                    }

                    if (gliding.TryGetValue(v.Id, out var glideNode) && !VisitorSystem.IsGliding(v)
                        && net.Nodes[glideNode].Kind == NetworkNodeKind.LiftBase
                        && (v.State == VisitorState.Queueing || v.State == VisitorState.Riding))
                    {
                        queuedAfterAGlide++;
                    }

                    gliding.Remove(v.Id);
                    if (VisitorSystem.IsGliding(v))
                    {
                        var to = net.Nodes[v.Node];
                        if (to.Kind == NetworkNodeKind.Zone)
                        {
                            glidesOntoThePiste++;
                            Assert.Less(math.distance(v.WalkTarget, slope.OfficialStartPoint), 0.01f, "the glide ends at the official start point");
                            Assert.LessOrEqual(math.distance(v.Position, topZone.Centre), topZone.Radius + 0.5f, "gliding inside the top zone");
                        }
                        else
                        {
                            Assert.AreEqual(NetworkNodeKind.LiftBase, to.Kind);
                            glidesToTheQueue++;
                            Assert.Less(math.distance(v.WalkTarget, net.Lifts[1].Entrance), 0.01f, "the glide ends at the queue entrance");
                            Assert.LessOrEqual(math.distance(v.Position, bottomZone.Centre), bottomZone.Radius + 0.5f, "gliding inside the bottom zone");
                        }

                        gliding[v.Id] = v.Node;
                    }

                    Assert.AreNotEqual(VisitorState.Stuck, v.State, "nobody gets stuck on the loop");
                    skiing[v.Id] = v.State == VisitorState.Skiing;
                }
            });

            Assert.Greater(runsEnded, 0, "visitors skied the slope");
            Assert.Greater(glidesOntoThePiste, 0, "visitors glided from the exit onto the piste");
            Assert.Greater(glidesToTheQueue, 0, "visitors glided from the official end point to the queue");
            Assert.Greater(queuedAfterAGlide, 0, "a glide to the base ends in the queue");
        }

        [Test]
        public void AGlide_MovesAtTheGlideSpeed()
        {
            var tuning = VisitorTuning.CreateDefault();
            Assert.AreEqual(4f, tuning.GlideSpeed);
            Assert.Greater(tuning.GlideSpeed, tuning.WalkSpeed, "gliding on skis is faster than walking");
        }
    }
}
