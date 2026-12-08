using System.Collections.Generic;
using Mogul.Simulation.Visitors.Appearance;
using UnityEngine;

namespace Mogul.Presentation.Visitors
{
    /// <summary>Where and how one rider is drawn on their carrier this frame.</summary>
    public struct RiderPlacement
    {
        /// <summary>World position of the character origin.</summary>
        public Vector3 Origin;

        public float Yaw;
        public bool Mirror;
        public float HeightScale;

        /// <summary>The world point the rider holds on to (T-bar bar middle, Button disc, chair sitting point).</summary>
        public Vector3 RidingPoint;
    }

    /// <summary>
    /// A drawn lift that can seat riders on its carriers (game-play-real-time-motion design §3): the lift view, which
    /// knows where it drew each carrier this frame with the lift's interpolation.
    /// </summary>
    public interface ILiftRiderAnchor
    {
        /// <summary>The riding pose of the lift type without the sport suffix: Ride_Button, Ride_TBar or Ride_Chair.</summary>
        string RidePose { get; }

        /// <summary>
        /// Places rider number <paramref name="place"/> (0 first) of carrier <paramref name="carrier"/>; false when the
        /// carrier was not drawn carrying riders this frame.
        /// </summary>
        bool TryPlace(int carrier, int place, VisitorSport sport, float heightScale, out RiderPlacement placement);
    }

    /// <summary>The lift views that seat riders, by lift id. Views register while they show a running lift.</summary>
    public static class LiftRiderAnchors
    {
        private static readonly Dictionary<int, ILiftRiderAnchor> Anchors = new Dictionary<int, ILiftRiderAnchor>();

        public static void Register(int liftId, ILiftRiderAnchor anchor) => Anchors[liftId] = anchor;

        public static void Unregister(int liftId, ILiftRiderAnchor anchor)
        {
            if (Anchors.TryGetValue(liftId, out var current) && ReferenceEquals(current, anchor))
            {
                Anchors.Remove(liftId);
            }
        }

        public static bool TryGet(int liftId, out ILiftRiderAnchor anchor) => Anchors.TryGetValue(liftId, out anchor);

        /// <summary>
        /// A rider whose <paramref name="pointInRider"/> (character space) holds <paramref name="ridingPoint"/>, upright and
        /// facing <paramref name="forward"/> (horizontal): the T-bar and Button lift riders.
        /// </summary>
        public static RiderPlacement OnRidingPoint(Vector3 ridingPoint, Vector3 forward, Vector3 pointInRider, bool mirror, float heightScale)
        {
            forward.y = 0f;
            forward = forward.sqrMagnitude > 1e-8f ? forward.normalized : Vector3.forward;
            var right = new Vector3(forward.z, 0f, -forward.x);
            var attach = VisitorAttachPoints.AtRidingPoint(Vector3.zero, pointInRider, mirror, heightScale);
            var p = attach.Position;
            return new RiderPlacement
            {
                Origin = ridingPoint + right * p.x + Vector3.up * p.y + forward * p.z,
                Yaw = Mathf.Atan2(forward.x, forward.z) + attach.Yaw,
                Mirror = mirror,
                HeightScale = heightScale,
                RidingPoint = ridingPoint,
            };
        }

        /// <summary>A rider on place <paramref name="place"/> of a chair drawn with <paramref name="chairToWorld"/>.</summary>
        public static RiderPlacement OnChair(Matrix4x4 chairToWorld, int seats, int place, VisitorSport sport, float heightScale)
        {
            var attach = VisitorAttachPoints.Chair(seats, place);
            var (origin, yaw) = attach.ToWorld(chairToWorld);
            return new RiderPlacement
            {
                Origin = origin,
                Yaw = yaw,
                Mirror = false,
                HeightScale = VisitorAttachPoints.ChairRideScale(sport, heightScale),
                RidingPoint = origin,
            };
        }
    }
}
