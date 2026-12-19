using System;
using System.Collections;
using System.Collections.Generic;
using BigAmbitions.Items;
using UnityEngine;
using UnityEngine.Events;

namespace RealLifeOverhaul.Goods
{
    /// <summary>
    /// On each of the game's five shelves that can show the goods (GoodsGame.Looks hands the game its copies of them). The game
    /// shows what a shelf is stocked with by switching on the child of its "ItemsVisuals" named after the good, and fills that
    /// child's own children as the stock rises; it has no such child for a good of the mod's. This makes one the first time the
    /// shelf is stocked with a good: the places of the game's own good of the kind (the row of the shelf's plan), thinned, each
    /// drawing the good's model sized to the place. Only a shelf that holds a good pays for it, and only for that good.
    /// It joins the game's call for "this shelf's stock changed" before the shelf itself where it can (its Start runs first),
    /// so the game finds the child the moment it looks; where it cannot, it asks the shelf to look again. A shelf handed
    /// another record of itself later (the game's "this item is ready") joins that one's call instead.
    /// COST: nothing per frame; a text comparison when a shelf's stock changes; a dozen objects once for a shelf that shows a good.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class GoodsShelf : MonoBehaviour
    {
        public const string Visuals = "ItemsVisuals";
        private const float Fit = 0.95f;      // of a place: the model stands a little clear of its neighbours
        private const float Largest = 1.2f;   // times its own size: a small pot is not blown up to fill the place of a box of flowers

        private static readonly FeatureGuard ShelfGuard = Guard.For("goods", "GoodsShelf", typeof(GoodsShelf));
        private static readonly List<GoodsShelf> Waiting = new List<GoodsShelf>(8);
        private static readonly Quaternion Turned = Quaternion.Euler(0f, 180f, 0f);

        private ShelfController _shelf;
        private ShelfPlan _plan;
        private Transform _visuals;
        private ItemInstance _joined;
        private Action _changed;
        private UnityAction _given;
        private List<Transform> _plain;   // rows made while the models were still being read: dressed when they are
        private bool _waits;

        /// <summary>Shelves whose rows wait for the models.</summary>
        public static int Pending => Waiting.Count;

        private void Start()
        {
            try
            {
                if (!Found())
                {
                    return;   // not one of the five shelves after all
                }
                _changed = Guard.Wrap(ShelfGuard, Changed);
                _given = Guard.Listener(Join);
                _shelf.onItemInitialized.AddListener(_given);
                Join();
            }
            catch (Exception e)
            {
                Guard.Fail(ShelfGuard, e, this);
            }
        }

        // The shelf, its plan and the place its goods stand in, looked up once. False for a shelf that is not one of the five.
        private bool Found()
        {
            if (_shelf == null)
            {
                _shelf = GetComponent<ShelfController>();
                _plan = _shelf != null ? GoodsGame.PlanOf(_shelf.itemName) : null;
                _visuals = transform.Find(Visuals);
            }
            return _plan != null && _visuals != null;
        }

        /// <summary>
        /// A shelf of a rival's shop is to sell a good by hand (GoodsGame.Stand): its row is made now, before the game looks for
        /// it, whether or not this shelf has woken yet. True when the shelf can show the good's kind.
        /// </summary>
        public bool Offer(GoodDef good)
        {
            try
            {
                if (good == null || !Found() || GoodsGame.RowOf(_plan, good.Kind) == null)
                {
                    return false;
                }
                Row(good);
                return Shows(good);
            }
            catch (Exception e)
            {
                Guard.Fail(ShelfGuard, e, this);
                return false;
            }
        }

        // True when the shelf has a row for the good, which the game finds by the good's id.
        private bool Shows(GoodDef good)
        {
            for (int c = 0; c < _visuals.childCount; c++)
            {
                if (string.Equals(_visuals.GetChild(c).name, good.Id, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        // The shelf has its record (the game's item instance), or another one: its call for a change of stock is joined, and a
        // good it already holds gets its row. A shelf shown in a list or a design has no record and nothing on it.
        private void Join()
        {
            ItemInstance instance = _shelf != null ? _shelf.ItemInstance : null;
            if (ReferenceEquals(instance, _joined))
            {
                return;
            }
            if (_joined != null)
            {
                _joined.RemoveCallFromOnItemsInCargoUpdated(_changed);
            }
            _joined = instance;
            if (instance == null)
            {
                return;
            }
            instance.AddCallToOnItemsInCargoUpdated(_changed);
            GoodDef good = Stocked();
            if (good != null)
            {
                Row(good);
                if (isActiveAndEnabled)
                {
                    StartCoroutine(Guard.Routine(LookAgain()));
                }
            }
        }

        private void OnDestroy()
        {
            if (_shelf != null && _given != null)
            {
                _shelf.onItemInitialized.RemoveListener(_given);
            }
            if (_joined != null && _changed != null)
            {
                _joined.RemoveCallFromOnItemsInCargoUpdated(_changed);
            }
            _joined = null;
            if (_waits)
            {
                _waits = false;
                Waiting.Remove(this);
            }
        }

        // The shelf's stock changed (the game's own call): a good it is stocked with for the first time gets its row, and the
        // shelf looks again, which finds the row. Every later change of the same stock ends at the first comparison.
        private void Changed()
        {
            GoodDef good = Stocked();
            if (good != null && Row(good) && _shelf != null)
            {
                _shelf.UpdateVisuals();
            }
        }

        // A frame after the shelf woke with a good on it: every Start has run, and the shelf shows the row whichever ran first.
        private IEnumerator LookAgain()
        {
            yield return null;
            if (_shelf != null && Stocked() != null)
            {
                _shelf.UpdateVisuals();
            }
        }

        // The good of the mod's this shelf is stocked with, or null: its one cargo's name, as the game reads a shelf's stock.
        private GoodDef Stocked()
        {
            ItemInstance instance = _joined;
            if (instance == null || instance.cargoInstances == null || instance.cargoInstances.Count != 1 || instance.cargoInstances[0] == null)
            {
                return null;
            }
            return GoodsCatalogue.Of(instance.cargoInstances[0].itemName);
        }

        // Makes the shelf's row of a good if it has none yet; true when it was made now.
        private bool Row(GoodDef good)
        {
            if (ShelfGuard.Off || _visuals == null)
            {
                return false;
            }
            for (int c = 0; c < _visuals.childCount; c++)
            {
                if (string.Equals(_visuals.GetChild(c).name, good.Id, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }
            ShelfRow plan = GoodsGame.RowOf(_plan, good.Kind);
            Transform from = null;
            for (int c = 0; plan != null && c < _visuals.childCount && from == null; c++)
            {
                Transform t = _visuals.GetChild(c);
                from = string.Equals(t.name, plan.Container, StringComparison.OrdinalIgnoreCase) && t.childCount > 0 ? t : null;
            }
            if (from == null)
            {
                return false;   // a build of the game whose shelf has no such places: it shows the good as its own box
            }
            var made = new GameObject(good.Id);
            made.SetActive(false);   // the shelf switches on the row it shows
            made.layer = from.gameObject.layer;
            Transform row = made.transform;
            row.SetParent(_visuals, false);
            row.localPosition = from.localPosition;
            row.localRotation = from.localRotation;
            row.localScale = from.localScale;
            int count = from.childCount, keep = Math.Min(count, Math.Max(1, plan.Places)), last = -1;
            for (int c = 0; c < count; c++)
            {
                int slot = (int)((long)c * keep / count);   // exactly "keep" places stay, evenly spread: a place stays when its slot is a new one
                if (slot == last)
                {
                    continue;
                }
                last = slot;
                Transform place = from.GetChild(c);
                Instantiate(place, row).name = place.name;
            }
            if (!Dress(row, good, _plan.BothSides))
            {
                (_plain ?? (_plain = new List<Transform>(2))).Add(row);
                if (!_waits)
                {
                    _waits = true;
                    Waiting.Add(this);
                }
            }
            return true;
        }

        /// <summary>The models are read (or failed): every row that waited is dressed, or left as the game's good. Called by the director's look.</summary>
        public static void DressWaiting()
        {
            for (int i = Waiting.Count - 1; i >= 0; i--)
            {
                GoodsShelf shelf = Waiting[i];
                Waiting.RemoveAt(i);
                if (shelf == null)
                {
                    continue;
                }
                shelf._waits = false;
                try
                {
                    for (int r = 0; shelf._plain != null && r < shelf._plain.Count; r++)
                    {
                        Transform row = shelf._plain[r];
                        GoodDef good = row != null ? GoodsCatalogue.ById(row.name) : null;
                        if (good != null)
                        {
                            Dress(row, good, shelf._plan.BothSides);
                        }
                    }
                    shelf._plain = null;
                }
                catch (Exception e)
                {
                    Guard.Fail(ShelfGuard, e, shelf);
                }
            }
        }

        // Each place of a row draws the good's model, sized to the place, standing where the game's good stood and looking to the
        // shelf's front (or, on a shelf with two sides, to the side it stands on). False while the models are still being read; true
        // once dressed, or when there is no model and the game's own good stays.
        private static bool Dress(Transform row, GoodDef good, bool bothSides)
        {
            if (!PropLibrary.Settled)
            {
                return false;
            }
            if (!PropLibrary.TryGet(good.Prop, out Mesh mesh, out Material material) || mesh == null || material == null)
            {
                return true;
            }
            Bounds model = mesh.bounds;
            Vector3 foot = new Vector3(model.center.x, model.min.y, model.center.z);
            float wide = Mathf.Max(0.001f, Mathf.Max(model.size.x, model.size.z)), high = Mathf.Max(0.001f, model.size.y);
            for (int c = 0; c < row.childCount; c++)
            {
                Transform place = row.GetChild(c);
                var filter = place.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null || ReferenceEquals(filter.sharedMesh, mesh))
                {
                    continue;
                }
                Bounds was = filter.sharedMesh.bounds;
                float scale = Mathf.Min(Largest, Mathf.Min(Mathf.Max(was.size.x, was.size.z) / wide, was.size.y / high) * Fit);
                Vector3 stood = new Vector3(was.center.x, was.min.y, was.center.z);
                Vector3 own = place.localScale;
                if (!GoodsLook.Swap(place, mesh, material, false))
                {
                    continue;
                }
                // The model's foot goes where the game's good's foot was, whatever point each mesh is made around.
                Vector3 at = place.localPosition + place.localRotation * Vector3.Scale(own, stood);
                Quaternion looks = bothSides && at.z < 0f ? Turned : Quaternion.identity;
                place.localRotation = looks;
                place.localPosition = at - looks * Vector3.Scale(own, foot * scale);
                place.localScale = own * scale;
            }
            return true;
        }
    }
}
