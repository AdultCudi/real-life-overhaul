using System;
using System.Collections.Generic;
using UnityEngine;

namespace RealLifeOverhaul.Goods
{
    /// <summary>
    /// On a good that is put down (a potted flower, a tub, a bottle). The game makes it from the mod's copy of its own flower or
    /// gift (GoodsGame.Looks); this gives it the good's own model, at its Start, which is after the game has gone over a new
    /// item's materials. While the models are still being read it waits in a list the goods' director empties when they are;
    /// without them it stays the game's flower or gift and works the same. The models' materials end with the city, so nothing
    /// is kept on the sleeping copy: each object made is dressed itself. COST: nothing per frame; one swap an object.
    /// </summary>
    public sealed class GoodsLook : MonoBehaviour
    {
        private const string Caster = "Shadow Caster";   // the game's own child of an item's mesh, made as the item wakes, which casts its shadow
        private const string Copy = "(Clone)";
        private const float Least = 0.04f;               // metres: no side of a good's box is thinner, so it can be pointed at

        private static readonly FeatureGuard LookGuard = Guard.For("goods", "GoodsLook", typeof(GoodsLook));
        private static readonly List<GoodsLook> Waiting = new List<GoodsLook>(32);
        private static readonly Material[] One = new Material[1];

        private bool _waits;

        /// <summary>Goods made while the models were still being read.</summary>
        public static int Pending => Waiting.Count;

        private void Start()
        {
            try
            {
                Dress();
            }
            catch (Exception e)
            {
                Guard.Fail(LookGuard, e, this);
            }
        }

        private void OnDestroy()
        {
            if (_waits)
            {
                _waits = false;
                Waiting.Remove(this);
            }
        }

        /// <summary>The models are read (or failed): every good that waited is dressed, or left as it is. Called by the director's look.</summary>
        public static void DressWaiting()
        {
            for (int i = Waiting.Count - 1; i >= 0; i--)
            {
                GoodsLook look = Waiting[i];
                Waiting.RemoveAt(i);
                if (look == null)
                {
                    continue;
                }
                look._waits = false;
                try
                {
                    look.Dress();
                }
                catch (Exception e)
                {
                    Guard.Fail(LookGuard, e, look);
                }
            }
        }

        private void Dress()
        {
            if (LookGuard.Off)
            {
                return;
            }
            if (!PropLibrary.Settled)
            {
                if (!_waits)
                {
                    _waits = true;
                    Waiting.Add(this);
                }
                return;
            }
            GoodDef good = Good();
            if (good == null || !PropLibrary.TryGet(good.Prop, out Mesh mesh, out Material material) || mesh == null || material == null)
            {
                return;   // no model: the game's own flower or gift stays
            }
            if (!Swap(transform, mesh, material, true))
            {
                return;
            }
            var box = GetComponent<BoxCollider>();
            if (box != null)
            {
                Bounds b = mesh.bounds;
                box.center = b.center;
                box.size = new Vector3(Mathf.Max(Least, b.size.x), Mathf.Max(Least, b.size.y), Mathf.Max(Least, b.size.z));
            }
        }

        // The good this object is: by the name the game's own component carries, else by the object's own.
        private GoodDef Good()
        {
            var item = GetComponent<ItemController>();
            GoodDef good = item != null ? GoodsCatalogue.Of(item.itemName) : null;
            if (good != null)
            {
                return good;
            }
            string id = name;
            if (id.EndsWith(Copy, StringComparison.Ordinal))
            {
                id = id.Substring(0, id.Length - Copy.Length);
            }
            return GoodsCatalogue.ById(id.ToLowerInvariant());
        }

        /// <summary>
        /// Gives an object that draws a mesh the model's mesh and material, and its shadow's object the same mesh. With
        /// <paramref name="own"/> (an item of the mod's, never a place on a shelf, whose material other places share) the game's
        /// copy of the material it drew with before, made when it went over the new item's shaders, is destroyed with the swap.
        /// False for an object that draws no mesh.
        /// </summary>
        internal static bool Swap(Transform at, Mesh mesh, Material material, bool own)
        {
            var filter = at.GetComponent<MeshFilter>();
            var draw = at.GetComponent<MeshRenderer>();
            if (filter == null || draw == null)
            {
                return false;
            }
            Material was = draw.sharedMaterial;
            filter.sharedMesh = mesh;
            One[0] = material;
            draw.sharedMaterials = One;
            if (own && was != null && !ReferenceEquals(was, material) && was.name.EndsWith(" (Instance)", StringComparison.Ordinal))
            {
                Destroy(was);
            }
            Transform caster = at.Find(Caster);
            if (caster != null)
            {
                var casterFilter = caster.GetComponent<MeshFilter>();
                var casterDraw = caster.GetComponent<MeshRenderer>();
                if (casterFilter != null && casterDraw != null)
                {
                    casterFilter.sharedMesh = mesh;
                    One[0] = casterDraw.sharedMaterial != null ? casterDraw.sharedMaterial : material;
                    casterDraw.sharedMaterials = One;
                }
            }
            One[0] = null;
            return true;
        }
    }
}
