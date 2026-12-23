using System;
using UnityEngine;

namespace StreamerLifeTrue
{
    // One world unit = one metre. The capsule, not the camera, owns walking collision.
    public sealed class ApartmentWalker : MonoBehaviour
    {
        public const float EyeHeight = 1.65f;
        public const float Height = 1.77f;
        public const float Radius = .255f;
        public const int SolidMask = Physics.DefaultRaycastLayers;
        public Camera Eyes { get; private set; }
        public event Action<Vector3> Stepped;

        CharacterController capsule;
        Vector2 planarVelocity;
        float fallSpeed, stepDistance, yaw, pitch;
        bool skipMouse;
        public bool IsWalking => capsule != null && capsule.enabled;

        public static ApartmentWalker Build(Transform parent, Transform start)
        {
            var body = new GameObject("Игрок");
            body.layer = 2; // Ignore Raycast: interaction probes and occupancy casts exclude self.
            body.transform.SetParent(parent, false);
            var walker = body.AddComponent<ApartmentWalker>();
            walker.capsule = body.AddComponent<CharacterController>();
            walker.capsule.height = Height;
            walker.capsule.radius = Radius;
            walker.capsule.center = Vector3.up * (Height * .5f);
            walker.capsule.stepOffset = .17f;
            walker.capsule.slopeLimit = 44f;
            walker.capsule.skinWidth = .018f;
            walker.capsule.minMoveDistance = 0f;
            var eye = new GameObject("Камера игрока");
            eye.tag = "MainCamera";
            eye.transform.SetParent(body.transform, false);
            walker.Eyes = eye.AddComponent<Camera>();
            walker.Eyes.nearClipPlane = .045f;
            walker.Eyes.farClipPlane = 90f;
            walker.Eyes.fieldOfView = 64f;
            eye.AddComponent<AudioListener>();
            walker.Place(start.position, start.rotation.eulerAngles.y);
            return walker;
        }

        public void Place(Vector3 feet, float newYaw, float newPitch = 0f)
        {
            capsule.enabled = false;
            transform.SetPositionAndRotation(feet, Quaternion.Euler(0, newYaw, 0));
            yaw = newYaw; pitch = Mathf.Clamp(newPitch, -85f, 85f);
            Eyes.transform.SetLocalPositionAndRotation(Vector3.up * EyeHeight, Quaternion.Euler(pitch,0,0));
            capsule.enabled = true;
            Stop();
        }

        public void FreezeBody()
        {
            capsule.enabled = false;
            Stop();
        }

        public void Stop()
        {
            planarVelocity = Vector2.zero; fallSpeed = -1.5f; stepDistance = 0f; skipMouse = true;
        }

        public void Move(float delta, float sensitivity)
        {
            using var measured=ApartmentPerf.Walk.Auto();
            if (!IsWalking || delta <= 0f) return;
            float previousYaw=yaw,previousPitch=pitch;
            if(!skipMouse)
            {
                yaw=Mathf.Repeat(yaw+Input.GetAxisRaw("Mouse X")*sensitivity,360f);
                pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*sensitivity,-85f,85f);
            }
            bool restore=skipMouse;skipMouse=false;
            // Do not dirty the Transform/collider and camera with an unchanged orientation on every
            // idle frame. Restore on place/resume, then only apply genuine look-axis changes.
            if(restore||yaw!=previousYaw)transform.rotation=Quaternion.Euler(0f,yaw,0f);
            if(restore||pitch!=previousPitch)Eyes.transform.localRotation=Quaternion.Euler(pitch,0f,0f);
            // Key polling avoids dependence on a project's customised analog axis curves.
            var input = new Vector2((Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0),
                (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0));
            var target = Vector2.ClampMagnitude(input, 1f) * 1.78f;
            var body=transform;var right=body.right;var forward=body.forward;
            var remaining = Mathf.Min(delta, .12f); // Don't clip across the room after an OS stall.
            while (remaining > .00001f)
            {
                var dt = Mathf.Min(remaining, 1f / 60f);
                remaining -= dt;
                planarVelocity = Vector2.MoveTowards(planarVelocity, target, (target == Vector2.zero ? 15f : 11f) * dt);
                fallSpeed = capsule.isGrounded ? -1.5f : Mathf.Max(-14f, fallSpeed - 12f * dt);
                var from=body.position;
                var velocity=right*planarVelocity.x+forward*planarVelocity.y;
                var contact = capsule.Move((velocity + Vector3.up * fallSpeed) * dt);
                if ((contact & CollisionFlags.Below) == 0) { stepDistance = 0; continue; }
                var moved=Vector3.ProjectOnPlane(body.position-from,Vector3.up).magnitude;
                if (moved < .0008f || planarVelocity.sqrMagnitude < .04f) continue;
                stepDistance += moved;
                if (stepDistance >= .73f)
                {
                    stepDistance -= .73f;
                    Stepped?.Invoke(transform.position + Vector3.up * .03f);
                }
            }
        }

        public static bool TryFreeFloor(Vector3 near, out Vector3 floor)
        {
            floor = near;
            if (!Physics.Raycast(near + Vector3.up * .28f, Vector3.down, out var hit, .65f,
                SolidMask, QueryTriggerInteraction.Ignore) || hit.normal.y < .8f) return false;
            // Keep a small clearance above floor, test the full player envelope, not just point occupancy.
            floor = hit.point + Vector3.up * .025f;
            return !Physics.CheckCapsule(floor + Vector3.up * (Radius + .01f),
                floor + Vector3.up * (Height - Radius), Radius, SolidMask, QueryTriggerInteraction.Ignore);
        }
    }
}
