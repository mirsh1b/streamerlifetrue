using System;

namespace StreamerLifeTrue
{
    // Shared physical food projection and first-hit reach. No extra interact distance,
    // invisible proxy in front of the fridge, or bypass of the collider ray.
    internal static class FridgeAccessGeometry
    {
        // The chamber opens toward local +X. Its top slab ends at X=-1.36.
        // A standing eye (Y≈1.675) could not see the old centre at -1.55 from within
        // one metre: its ray reached through the upper slab. Keep every tray/utensil
        // inside the real cavity but move the food row 85 mm toward the opening.
        public const float ShelfX=-1.465f,ShelfY=.563f,ShelfZ=1.35f;
        public const float PortionY=.027f,Reach=1f;
        public static float PortionLateral(int slot)=>(slot-1)*.105f;
        public static float PortionDepth(int slot)=>slot==1?-.021f:0;
        public static bool WithinReach(float dx,float dz)=>dx*dx+dz*dz<=Reach*Reach;
    }
}
