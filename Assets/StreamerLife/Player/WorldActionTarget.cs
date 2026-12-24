using UnityEngine;

namespace StreamerLifeTrue
{
    public enum ApartmentAction { Workstation, Delivery, TestHomeDoor, FridgeDoor=10, FridgeFood=11, SleepBed=12 }

    // Add this only to real interactable objects, not a room or parent containing unrelated props.
    public sealed class WorldActionTarget : MonoBehaviour
    {
        public ApartmentAction Action { get; private set; }
        public static void Bind(Transform root, ApartmentAction action)
        {
            if (root == null) return;
            var target = root.GetComponent<WorldActionTarget>() ?? root.gameObject.AddComponent<WorldActionTarget>();
            target.Action = action;
        }

        public static WorldActionTarget Aim(Camera camera)
        {
            using var measured=ApartmentPerf.Interaction.Auto();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            ApartmentPerf.ActualRays++;
#endif
            var eye = camera.transform;
            // Exactly the first solid surface blocks the ray, including decorative props and walls.
            if (!Physics.Raycast(eye.position, eye.forward, out var hit, 1.8f,
                ApartmentWalker.SolidMask, QueryTriggerInteraction.Ignore)) return null;
            return hit.collider.GetComponentInParent<WorldActionTarget>();
        }
    }
}
