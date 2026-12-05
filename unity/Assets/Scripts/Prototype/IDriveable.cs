using System;
using UnityEngine;

namespace Prototype
{
    /// <summary>Anything the player can get into and drive. Implemented by vehicle controllers.</summary>
    public interface IDriveable
    {
        /// <summary>Root transform of the vehicle.</summary>
        Transform VehicleTransform { get; }
        /// <summary>Where the player is parented while driving.</summary>
        Transform SeatTransform { get; }
        /// <summary>Preferred exit point (feet position) on the left side.</summary>
        Transform LeftDoorExit { get; }
        /// <summary>Fallback exit point on the right side.</summary>
        Transform RightDoorExit { get; }
        /// <summary>Last-resort exit point above the roof.</summary>
        Transform RoofExit { get; }
        /// <summary>Transform the follow camera should track while driving.</summary>
        Transform CameraTarget { get; }
        /// <summary>Follow-camera distance while driving.</summary>
        float CameraDistance { get; }
        /// <summary>Follow-camera pivot height while driving.</summary>
        float CameraHeight { get; }
        /// <summary>Raised when the speed (km/h, rounded) changes; used by the speedometer.</summary>
        event Action<float> OnSpeedChanged;
        /// <summary>True while a driver is inside.</summary>
        bool IsOccupied { get; }

        /// <summary>Enables or disables driver control.</summary>
        void SetOccupied(bool occupied);
        /// <summary>Gas/reverse, -1..1 (touch or UI hook).</summary>
        void SetThrottle(float value);
        /// <summary>Brake, 0..1 (touch or UI hook).</summary>
        void SetBrake(float value);
        /// <summary>Steering, -1..1 (touch or UI hook).</summary>
        void SetSteer(float value);
        /// <summary>Handbrake held (touch or UI hook).</summary>
        void SetHandbrake(bool held);
    }
}
