using System.Collections.Generic;
using UnityEngine;

namespace ModelSwapTools
{
    /// <summary>
    /// Hides the old model a swap tool replaces. Switching its renderers off is not enough: some old animations key
    /// Renderer.m_Enabled (the Grub's roll, the old pistol's idle and shoot) and would switch them back on in play.
    /// So the renderer components are removed. The objects, meshes, colliders and animators stay, so hit boxes,
    /// ragdolls and fire points work as before, and an animation curve for a missing renderer is simply ignored.
    /// </summary>
    internal static class OldModelParts
    {
        public static void RemoveRenderers(IEnumerable<Renderer> renderers)
        {
            foreach (Renderer renderer in new List<Renderer>(renderers))
            {
                if (renderer != null)
                {
                    Object.DestroyImmediate(renderer);
                }
            }
        }
    }
}
