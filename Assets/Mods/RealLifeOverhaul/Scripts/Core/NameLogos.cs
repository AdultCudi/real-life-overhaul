using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Enums;
using Extensions;
using Helpers;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// A logo for each named business of the city whose name the game has none for. The game finds a business's picture by
    /// its name (LogoHelper.GetBusinessLogoTexture: its own files, or a mod's folder) and shows its "not found" picture, a
    /// question mark on a white oval, wherever there is none: on every billboard the ads pass to the business (AdManager
    /// draws from every business in the city) and on its wide and square signs. The names the mod gives the shops of the
    /// districts and the leases of Uptown are in no file of the game's, so those pictures stood all over the city.
    /// Each such name is drawn once a session by the game's own logo maker (the look from the name, <see cref="NameLogoRules"/>),
    /// and the game's own cache is told the result as the maker's own call tells it for any business: the maker stores
    /// its pictures only under a key the cache already holds, so a small stand-in is put there first, the maker replaces it,
    /// and one it never replaced is taken out again. Then the billboards showing the business and its signs are drawn again.
    /// Nothing is saved or sent (the pictures are in the game's temporary folder, drawn again each session); a player's
    /// own business is the game's to draw and is never touched. Fails, the picture stays as the game has it.
    /// COST: a pass over the city's registrations every ten seconds that reads each distinct name once (a set lookup), and
    /// one logo at a time, three small pictures each; nothing per frame.
    /// </summary>
    internal static class NameLogos
    {
        private const string Folder = "RealLifeOverhaul/Logos1";   // under the game's temporary folder; the number changes if the logos' look does
        private const int ScanEvery = 10;                          // seconds between passes over the registrations
        private const int GiveUp = 30;                             // seconds a logo may take before it is let go

        private static readonly LogoSize[] Sizes = { LogoSize.SquareSign, LogoSize.Billboard, LogoSize.WideSign };   // the three the maker draws

        private sealed class Want
        {
            public string Name;
            public string Type;
            public string Path;
            public readonly Texture2D[] Holders = new Texture2D[3];   // the stand-ins put under its keys, until the maker replaces them
        }

        private static readonly HashSet<string> Seen = new HashSet<string>(StringComparer.Ordinal);   // names looked at in this city
        private static readonly List<Want> Todo = new List<Want>(16);
        private static readonly List<string> Shapes = new List<string>(16);
        private static Want _making;
        private static CityManager _city;
        private static int _tick;
        private static int _waited;
        private static int _drawn, _failedLogos;
        private static bool _failed;

        private static IDictionary _cache;           // the game's LogoHelper.BusinessLogos
        private static ConstructorInfo _key;         // its key: (name, size, player's business)
        private static ConstructorInfo _entry;       // its entry: (texture, the loader's handle)
        private static PropertyInfo _texture;        // the entry's picture
        private static object _noHandle;             // the loader's handle for none

        internal static int Count => _drawn;

        /// <summary>Called once a second by SpecialNames: looks over the city's businesses now and then, and has one logo drawn at a time.</summary>
        internal static void Keep()
        {
            if (_failed)
            {
                return;
            }
            try
            {
                CityManager city = InstanceBehavior<CityManager>.Instance;
                GameInstance save = SaveGameManager.Current;
                if (city == null || save == null || GameManager.isCitySceneBeingUnloaded)
                {
                    return;
                }
                if (!ReferenceEquals(city, _city))
                {
                    Forget();   // a city just loaded: what the last one left is let go
                    _city = city;
                }
                if (_making != null)
                {
                    if (++_waited > GiveUp)
                    {
                        Undo(_making);
                        _failedLogos++;
                        SpecialBuildings.Logger?.Warn("Logos: the game's logo maker did not finish the logo of " + _making.Name + " in " + GiveUp + " s; its signs keep the game's picture.");
                        _making = null;
                    }
                    return;
                }
                if (_tick++ % ScanEvery == 0)
                {
                    Scan(save);
                }
                if (Todo.Count > 0 && BusinessLogoGenerator.Instance != null)
                {
                    Make(Todo[0]);
                    Todo.RemoveAt(0);
                }
            }
            catch (Exception e) when (Guard.StandsDown(e, "the logos of the mod's businesses"))
            {
                _failed = true;
            }
            catch (Exception e)
            {
                _failed = true;
                SpecialBuildings.Logger?.Error(e);
                SpecialBuildings.Logger?.Warn("Logos: the logos of the mod's businesses could not be kept after the error above; their signs keep the game's picture.");
                Forget();
            }
        }

        /// <summary>The city is going, or a new one came: the stand-ins of a logo not finished are taken out, and the names looked at are forgotten.</summary>
        internal static void Forget()
        {
            if (_making != null)
            {
                try
                {
                    Undo(_making);
                }
                catch (Exception e)
                {
                    SpecialBuildings.Logger?.Error(e);
                }
            }
            _making = null;
            _city = null;
            _tick = 0;
            _waited = 0;
            Seen.Clear();
            Todo.Clear();
        }

        // Every named business that is not the player's, to let or empty: each distinct name once.
        private static void Scan(GameInstance save)
        {
            List<BuildingRegistration> all = save.BuildingRegistrations;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                BuildingRegistration reg = all[i];
                if (reg == null || !NameLogoRules.Wants(reg.BusinessName, reg.businessTypeName, reg.RentedByPlayer, reg.AvailableForRent))
                {
                    continue;
                }
                if (Seen.Add(reg.BusinessName) && !HasLogo(reg.BusinessName))
                {
                    Todo.Add(new Want { Name = reg.BusinessName, Type = reg.businessTypeName });
                }
            }
        }

        // As the game looks: a mod's folder of logos by the name, else its own files under that key.
        private static bool HasLogo(string name)
        {
            string safe = LogoHelper.GetBusinessNamePathSafe(name);
            if (string.IsNullOrEmpty(safe))
            {
                return true;   // a name of no letters a folder can hold: nothing is drawn for it
            }
            string size = LogoSize.SquareSign.ToString();
            if (File.Exists(Path.Combine(LogoHelper.GetModdedBusinessLogosFolder(), safe, size + ".jpg")))
            {
                return true;
            }
            string key = "BusinessLogos/" + safe + "/" + size;
            return AddressableChecksHelper.IsValidAddressableKey(key + ".jpg") || AddressableChecksHelper.IsValidAddressableKey(key + ".png");
        }

        private static void Make(Want want)
        {
            if (!Open())
            {
                _failed = true;
                SpecialBuildings.Logger?.Warn("Logos: the game's logo cache is not as expected; the mod's businesses keep the game's picture.");
                return;
            }
            Shapes.Clear();
            List<string> own = null;
            try
            {
                own = BusinessTypeHelper.GetData(want.Type)?.logoShapes;
            }
            catch (Exception)
            {
                own = null;   // a type the game does not know: the game's shapes
            }
            List<string> icons = LogoHelper.AvailableIcons;
            for (int i = 0; own != null && i < own.Count; i++)
            {
                if (NameLogoRules.Usable(own[i]) && (icons == null || icons.Contains(own[i])))
                {
                    Shapes.Add(own[i]);
                }
            }
            for (int i = 0; Shapes.Count == 0 && icons != null && i < icons.Count; i++)
            {
                if (NameLogoRules.Usable(icons[i]))
                {
                    Shapes.Add(icons[i]);
                }
            }
            FrontStyle s = NameLogoRules.Style(want.Name, Shapes);
            Shapes.Clear();
            var settings = new LogoSettings
            {
                logoShape = s.Shape,
                font = (FontFace)s.Font,
                backgroundColor = new Color(s.BackR, s.BackG, s.BackB),
                fontColor = new Color(s.TextR, s.TextG, s.TextB),
                logoColor = new Color(s.MarkR, s.MarkG, s.MarkB)
            };
            want.Path = Path.Combine(Application.temporaryCachePath, Folder,
                LogoHelper.GetBusinessNamePathSafe(want.Name) + "-" + FrontSignRules.Mark(want.Name, s).ToString("x8", System.Globalization.CultureInfo.InvariantCulture));
            if (Picture(LogoSize.SquareSign, want.Name) != null && Picture(LogoSize.Billboard, want.Name) != null && Picture(LogoSize.WideSign, want.Name) != null)
            {
                return;   // drawn before this load: the game keeps its pictures for the whole session, and signs may be showing them
            }
            for (int i = 0; i < Sizes.Length; i++)
            {
                object key = _key.Invoke(new object[] { want.Name, Sizes[i], false });
                if (_cache.Contains(key))
                {
                    continue;   // the game has one already: the maker's picture is not stored over it
                }
                Texture2D holder = new Texture2D(2, 2) { hideFlags = HideFlags.HideAndDontSave, name = want.Name };   // destroyed by the maker's store or by Undo
                want.Holders[i] = holder;
                _cache[key] = _entry.Invoke(new object[] { holder, _noHandle });
            }
            _making = want;
            _waited = 0;
            // Not a player's business: the game stores the pictures under the keys above and writes into the folder given only.
            BusinessLogoGenerator.Create(want.Name, settings, want.Path, false, Guard.Listener(() => Made(want)));
        }

        private static void Made(Want want)
        {
            try
            {
                if (!ReferenceEquals(_making, want))
                {
                    return;   // let go already
                }
                _making = null;
                bool stored = true;
                for (int i = 0; i < Sizes.Length; i++)
                {
                    stored &= want.Holders[i] == null || !ReferenceEquals(Picture(Sizes[i], want.Name), want.Holders[i]);
                }
                if (!stored)
                {
                    Undo(want);
                    _failedLogos++;
                    SpecialBuildings.Logger?.Warn("Logos: the game's logo maker gave no picture for " + want.Name + "; its signs keep the game's picture.");
                    return;
                }
                _drawn++;
                SpecialBuildings.Logger?.Info("Logos: " + want.Name + " had no logo in the game's files; the game's logo maker drew one (" + _drawn + " this session).");
                Redraw(want.Name);
            }
            catch (Exception e)
            {
                _failedLogos++;
                SpecialBuildings.Logger?.Error(e);
            }
        }

        // The billboards showing the business and the signs of its buildings, drawn again with the picture the game's cache now holds.
        private static void Redraw(string name)
        {
            CityManager city = _city;
            if (city == null)
            {
                return;
            }
            city.UpdateBillboardsFromBusiness(name);
            CityBuildingController[] all = GameDlc.Open(city);   // the game's list and what a DLC keeps, as the mod's other passes read it
            for (int i = 0; all != null && i < all.Length; i++)
            {
                CityBuildingController c = all[i];
                if (c != null && c.buildingRegistration != null && c.buildingRegistration.BusinessName == name)
                {
                    FrontSigns.Refresh(c);   // the game's own call, then the mod's front where the building has one
                }
            }
        }

        // The stand-ins of a logo not drawn are taken out, so the game's cache holds none and the game's picture shows as before.
        private static void Undo(Want want)
        {
            for (int i = 0; i < Sizes.Length; i++)
            {
                Texture2D holder = want.Holders[i];
                want.Holders[i] = null;
                if (holder == null)
                {
                    continue;
                }
                object key = _key.Invoke(new object[] { want.Name, Sizes[i], false });
                if (_cache.Contains(key) && ReferenceEquals(Texture(_cache[key]), holder))
                {
                    _cache.Remove(key);
                }
                UnityEngine.Object.Destroy(holder);
            }
        }

        private static Texture2D Picture(LogoSize size, string name)
        {
            object key = _key.Invoke(new object[] { name, size, false });
            return _cache.Contains(key) ? Texture(_cache[key]) : null;
        }

        private static Texture2D Texture(object entry)
        {
            return entry != null ? _texture.GetValue(entry) as Texture2D : null;
        }

        // The game's cache, its key and its entry, found once; false if any is not as the mod expects.
        private static bool Open()
        {
            if (_cache != null)
            {
                return true;
            }
            FieldInfo field = GameContract.LogoCache.Field;
            if (field == null || !field.IsStatic || !field.FieldType.IsGenericType)
            {
                return false;
            }
            Type[] types = field.FieldType.GetGenericArguments();
            if (types.Length != 2 || !(field.GetValue(null) is IDictionary cache))
            {
                return false;
            }
            ConstructorInfo key = types[0].GetConstructor(new[] { typeof(string), typeof(LogoSize), typeof(bool) });
            PropertyInfo texture = types[1].GetProperty("Texture", BindingFlags.Public | BindingFlags.Instance);
            ConstructorInfo entry = null;
            foreach (ConstructorInfo c in types[1].GetConstructors())
            {
                ParameterInfo[] p = c.GetParameters();
                if (p.Length == 2 && p[0].ParameterType == typeof(Texture2D) && p[1].ParameterType.IsValueType)
                {
                    entry = c;
                }
            }
            if (key == null || entry == null || texture == null || texture.PropertyType != typeof(Texture2D))
            {
                return false;
            }
            _key = key;
            _entry = entry;
            _texture = texture;
            _noHandle = Activator.CreateInstance(entry.GetParameters()[1].ParameterType);
            _cache = cache;
            return true;
        }
    }
}
