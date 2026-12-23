using System;
using System.Collections.Generic;
using System.Reflection;
using BAModAPI;
using Player.HUD.ItemWarningIcons;
using UnityEngine;
using UnityEngine.Pool;

namespace RealLifeOverhaul.Careers
{
    /// <summary>
    /// The game's own icon over each university classroom door for its room's course (CampusRules.MarkOf), from the game's pool,
    /// the doors told not to mark the game's courses (and, where asked, told so again when the marks are cleared: the doors of the game's own school). The cost: once
    /// a second on a floor, five lookups.
    /// </summary>
    internal sealed class CampusMarks
    {
        private static FieldInfo _poolField, _activeField;
        private static MethodInfo _visuals;
        private static bool _resolved, _works;
        private static readonly Dictionary<WarningIconType, (Sprite icon, Sprite background, bool pointer)> Pictures = new Dictionary<WarningIconType, (Sprite, Sprite, bool)>(4);

        private readonly IModLogger _logger;
        private readonly ItemController[] _doors;
        private readonly ItemWarningIcon[] _icons;
        private readonly WarningIconType[] _types;
        private readonly bool[] _flags;      // each door's own alwaysShowWarningIcon as it was found, to give back
        private readonly bool _giveBack;

        /// <param name="slots">How many doors it marks at once: a floor's rooms, or the school's study desks.</param>
        /// <param name="giveBack">True for doors that outlast the marks (the game's own school): Clear puts each door's own flag back and lets the game draw its icon again.</param>
        public CampusMarks(IModLogger logger, int slots = CampusRules.RoomsPerFloor, bool giveBack = false)
        {
            _logger = logger;
            _giveBack = giveBack;
            _doors = new ItemController[slots];
            _icons = new ItemWarningIcon[slots];
            _types = new WarningIconType[slots];
            _flags = new bool[slots];
        }

        /// <summary>The game's icon for a mark of a room.</summary>
        public static WarningIconType IconOf(RoomMark mark)
        {
            switch (mark)
            {
                case RoomMark.Soon: return WarningIconType.Action;
                case RoomMark.Enrolled: return WarningIconType.Info;
                case RoomMark.Completed: return WarningIconType.Completed;
                default: return WarningIconType.None;
            }
        }

        /// <summary>Puts a room's mark over its door (from 0), or takes it away; nothing if it is already so.</summary>
        public void Set(int room, ItemController door, RoomMark mark)
        {
            if (room < 0 || room >= _doors.Length || door == null)
            {
                return;
            }
            ItemWarningIconManager manager = InstanceBehavior<ItemWarningIconManager>.Instance;
            if (manager == null)
            {
                return;
            }
            if (!ReferenceEquals(_doors[room], door))
            {
                _doors[room] = door;
                _icons[room] = null;
                _types[room] = WarningIconType.None;
                _flags[room] = door.alwaysShowWarningIcon;
                door.alwaysShowWarningIcon = false;   // the game's mark of its own course is not put back (its manager reads this first)
                manager.HideWarningIcon(door);
            }
            WarningIconType type = IconOf(mark);
            Dictionary<int, ItemWarningIcon> active = Active(manager);
            int key = door.GetHashCode();
            bool ours = active != null && _icons[room] != null && active.TryGetValue(key, out ItemWarningIcon there) && ReferenceEquals(there, _icons[room]);
            if (ours && _types[room] == type)
            {
                return;
            }
            if (ours || (active != null && active.ContainsKey(key)))
            {
                manager.HideWarningIcon(door);   // the game's own way: back to its pool
            }
            _icons[room] = null;
            _types[room] = type;
            if (type == WarningIconType.None || active == null)
            {
                return;
            }
            ItemWarningIcon icon = Take(type);
            if (icon == null)
            {
                return;
            }
            icon.linkedItemController = door;
            active[key] = icon;
            _icons[room] = icon;
            if (Meta.Dev.Verbose)
            {
                _logger?.Info("Careers check (university room mark): room " + (room + 1) + " marked " + mark + " (the game's " + type + " icon): PASS");
            }
        }

        /// <summary>
        /// One of the game's icons out of its pool, for a place the caller keeps it over itself (<see cref="DeskMark"/>): the
        /// game's manager does not know of it and never moves it. Null where the game's pieces are not as expected.
        /// </summary>
        internal ItemWarningIcon Take(WarningIconType type)
        {
            ItemWarningIconManager manager = InstanceBehavior<ItemWarningIconManager>.Instance;
            ObjectPool<ItemWarningIcon> pool = manager != null ? Pool(manager) : null;
            if (pool == null || !Picture(manager, type, out (Sprite icon, Sprite background, bool pointer) look))
            {
                return null;
            }
            ItemWarningIcon icon = pool.Get();
            icon.linkedItemController = null;
            icon.icon.sprite = look.icon;
            icon.background.sprite = look.background;
            icon.Pointer.SetActive(look.pointer);
            icon.currentIconType = type;
            return icon;
        }

        /// <summary>An icon of <see cref="Take"/> back to the game's pool; nothing if the city has gone with it.</summary>
        internal void Give(ItemWarningIcon icon)
        {
            ItemWarningIconManager manager = InstanceBehavior<ItemWarningIconManager>.Instance;
            ObjectPool<ItemWarningIcon> pool = icon != null && manager != null ? Pool(manager) : null;
            pool?.Release(icon);
        }

        /// <summary>Every room's mark taken away (the doors are kept by the game until it leaves the building);
        /// with <c>giveBack</c>, each door's own flag too, so its own icon returns at once.</summary>
        public void Clear()
        {
            ItemWarningIconManager manager = InstanceBehavior<ItemWarningIconManager>.Instance;
            for (int r = 0; r < _doors.Length; r++)
            {
                if (_icons[r] != null && manager != null && _doors[r] != null)
                {
                    manager.HideWarningIcon(_doors[r]);
                }
                if (_giveBack && _doors[r] != null)
                {
                    _doors[r].alwaysShowWarningIcon = _flags[r];
                    if (manager != null)
                    {
                        manager.UpdateWarningIcon(_doors[r]);
                    }
                }
                _doors[r] = null;
                _icons[r] = null;
                _types[r] = WarningIconType.None;
            }
        }

        /// <summary>The player has left: the game has let every icon go with the building.</summary>
        public void Forget()
        {
            Array.Clear(_doors, 0, _doors.Length);
            Array.Clear(_icons, 0, _icons.Length);
            Array.Clear(_types, 0, _types.Length);
        }

        private bool Resolve()
        {
            if (_resolved)
            {
                return _works;
            }
            _resolved = true;
            try
            {
                _poolField = GameContract.IconPool.Field;   // the game's private pieces, resolved once (Core/GameContract)
                _activeField = GameContract.IconsActive.Field;
                _visuals = GameContract.IconVisuals.Method;
                _works = _poolField != null && _activeField != null && _visuals != null
                         && typeof(ObjectPool<ItemWarningIcon>).IsAssignableFrom(_poolField.FieldType) && typeof(Dictionary<int, ItemWarningIcon>).IsAssignableFrom(_activeField.FieldType);
            }
            catch (Exception e)
            {
                _logger?.Error(e);
                _works = false;
            }
            if (!_works)
            {
                _logger?.Warn("Careers: the game's icons over items are not as this version expects; the university's classroom doors go without a mark.");
            }
            return _works;
        }

        private Dictionary<int, ItemWarningIcon> Active(ItemWarningIconManager manager)
        {
            return Resolve() ? _activeField.GetValue(manager) as Dictionary<int, ItemWarningIcon> : null;
        }

        private ObjectPool<ItemWarningIcon> Pool(ItemWarningIconManager manager)
        {
            return Resolve() ? _poolField.GetValue(manager) as ObjectPool<ItemWarningIcon> : null;
        }

        // The game's own pictures for an icon type, asked of its manager once a type.
        private bool Picture(ItemWarningIconManager manager, WarningIconType type, out (Sprite icon, Sprite background, bool pointer) look)
        {
            if (Pictures.TryGetValue(type, out look) && look.icon != null && look.background != null)
            {
                return true;
            }
            try
            {
                object made = _visuals.Invoke(manager, new object[] { type });
                if (made is ValueTuple<Sprite, Sprite, bool> tuple && tuple.Item1 != null && tuple.Item2 != null)
                {
                    look = (tuple.Item1, tuple.Item2, tuple.Item3);
                    Pictures[type] = look;
                    return true;
                }
            }
            catch (Exception e)
            {
                _logger?.Error(e);
            }
            look = default;
            return false;
        }
    }
}
