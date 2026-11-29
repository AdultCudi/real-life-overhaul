using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace RealLifeOverhaul
{
    /// <summary>What a move of a business did to the records of one feature.</summary>
    public struct RemapCount
    {
        public int Renamed;    // place fields and keys changed to the new place
        public int Dropped;    // records at the new building that were the replaced business's, taken out
    }

    /// <summary>
    /// The one way a feature's records follow a business to another building: every record a feature keeps under a business's place (a string field named Place, Place0, CopyPlace, OwnPlace and so on,
    /// or a dictionary keyed by the place) is given the new place. The game's moving company moves a business, its name, type and staff to another building, and a feature that keeps its records
    /// by the building's place would read the business as new, drop its records, or leave them at an empty building (the report: a firm that listed, moved and left the market). Where the business
    /// replaced another of the player's at the new building, that business's records at the place (a list element, a dictionary entry) are the replaced one's and go first. Only the objects of the
    /// mod are walked, once each, and only when a move is made: never per frame. Game-free, deterministic: lists keep their order.
    /// </summary>
    public static class PlaceRemap
    {
        // Objects told apart by reference, whatever their Equals says.
        private sealed class Same : IEqualityComparer<object>
        {
            public static readonly Same Instance = new Same();

            bool IEqualityComparer<object>.Equals(object a, object b) => ReferenceEquals(a, b);

            int IEqualityComparer<object>.GetHashCode(object o) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o);
        }

        private static readonly Dictionary<Type, FieldInfo[]> Fields = new Dictionary<Type, FieldInfo[]>();

        private static bool PlaceName(string name)
        {
            return name.StartsWith("Place", StringComparison.Ordinal) || name.EndsWith("Place", StringComparison.Ordinal);
        }

        // Types the walk looks inside: the mod's own, not strings, enums, primitives or the game's.
        private static bool Walks(Type t)
        {
            if (t.IsPrimitive || t.IsEnum || t == typeof(string) || t.IsPointer)
            {
                return false;
            }
            string ns = t.Namespace ?? string.Empty;
            return ns == "RealLifeOverhaul" || ns.StartsWith("RealLifeOverhaul.", StringComparison.Ordinal) || t.IsGenericType || t.IsArray;
        }

        private static FieldInfo[] FieldsOf(Type t)
        {
            if (!Fields.TryGetValue(t, out FieldInfo[] all))
            {
                var list = new List<FieldInfo>();
                for (Type at = t; at != null && at != typeof(object); at = at.BaseType)
                {
                    foreach (FieldInfo f in at.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    {
                        if (!f.IsLiteral && (f.FieldType == typeof(string) ? PlaceName(f.Name) : Walks(f.FieldType) || f.FieldType == typeof(object)))
                        {
                            list.Add(f);
                        }
                    }
                }
                all = list.ToArray();
                Fields[t] = all;
            }
            return all;
        }

        /// <summary>Gives every record under <paramref name="from"/> in the graph the place <paramref name="to"/>; with <paramref name="replaced"/>
        /// the records already at <paramref name="to"/> go first.</summary>
        public static RemapCount Apply(object root, string from, string to, bool replaced)
        {
            var n = new RemapCount();
            if (root != null && !string.IsNullOrEmpty(from) && !string.IsNullOrEmpty(to) && from != to)
            {
                Walk(root, from, to, replaced, new HashSet<object>(Same.Instance), ref n);
            }
            return n;
        }

        private static void Walk(object o, string from, string to, bool replaced, HashSet<object> seen, ref RemapCount n)
        {
            if (o == null || !Walks(o.GetType()) || !seen.Add(o))
            {
                return;
            }
            if (o is IDictionary map)
            {
                WalkMap(map, from, to, replaced, seen, ref n);
                return;
            }
            if (o is IList list)
            {
                if (replaced)
                {
                    for (int i = list.Count - 1; i >= 0; i--)
                    {
                        if (list[i] != null && HasPlace(list[i], to) && !HasPlace(list[i], from))
                        {
                            list.RemoveAt(i);
                            n.Dropped++;
                        }
                    }
                }
                for (int i = 0; i < list.Count; i++)
                {
                    object item = list[i];
                    Walk(item, from, to, replaced, seen, ref n);
                    if (item != null && item.GetType().IsValueType && !list.IsReadOnly)
                    {
                        list[i] = item;   // a record that is a struct was walked as a copy: put the changed one back
                    }
                }
                return;
            }
            if (o is IEnumerable && !(o is string))
            {
                foreach (object item in (IEnumerable)o)
                {
                    Walk(item, from, to, replaced, seen, ref n);
                }
                return;
            }
            foreach (FieldInfo f in FieldsOf(o.GetType()))
            {
                if (f.FieldType == typeof(string))
                {
                    if ((string)f.GetValue(o) == from && !f.IsInitOnly)
                    {
                        f.SetValue(o, to);
                        n.Renamed++;
                    }
                }
                else
                {
                    object inner = f.GetValue(o);
                    Walk(inner, from, to, replaced, seen, ref n);
                    if (inner != null && inner.GetType().IsValueType && !f.IsInitOnly)
                    {
                        f.SetValue(o, inner);
                    }
                }
            }
        }

        // The record's own place is the one given (its first place field).
        private static bool HasPlace(object o, string place)
        {
            if (o is string || o.GetType().IsPrimitive || !Walks(o.GetType()) || o is IEnumerable)
            {
                return false;
            }
            foreach (FieldInfo f in FieldsOf(o.GetType()))
            {
                if (f.FieldType == typeof(string) && f.Name == "Place")
                {
                    return (string)f.GetValue(o) == place;
                }
            }
            return false;
        }

        private static void WalkMap(IDictionary map, string from, string to, bool replaced, HashSet<object> seen, ref RemapCount n)
        {
            if (map.Keys.Count > 0 && FirstKeyIsString(map))
            {
                if (map.Contains(from))
                {
                    object value = map[from];
                    if (replaced || !map.Contains(to))
                    {
                        if (map.Contains(to))
                        {
                            n.Dropped++;
                        }
                        map.Remove(from);
                        map[to] = value;
                        n.Renamed++;
                    }
                }
            }
            var values = new List<object>(map.Count);
            foreach (object v in map.Values)
            {
                values.Add(v);
            }
            for (int i = 0; i < values.Count; i++)
            {
                Walk(values[i], from, to, replaced, seen, ref n);
            }
        }

        private static bool FirstKeyIsString(IDictionary map)
        {
            foreach (object k in map.Keys)
            {
                return k is string;
            }
            return false;
        }
    }
}
