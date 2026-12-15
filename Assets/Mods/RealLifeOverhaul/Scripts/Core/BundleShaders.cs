using System;
using System.Collections.Generic;
using BAModAPI;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The shaders' check of a bundle of the mod's as it is read (<see cref="BundleShaderRules"/>). Each loader calls
    /// <see cref="Check"/> once with what it read, behind the loading screen, before any of it is used. A material that came
    /// in the bundle is given the game's own shader of its name, with its properties, keywords and render queue kept, since
    /// the one it brought is built for Windows alone; one that the game has no shader for is named in the line, which is a
    /// warning then. The line is written whatever Developer diagnostics says: it answers a report of pink or missing
    /// things from a player's log. Cost: once a bundle a session; nothing a frame and nothing kept.
    /// </summary>
    public static class BundleShaders
    {
        private const string ErrorShader = "Hidden/InternalErrorShader";   // what the engine draws pink with, and what a material without its shader reads as

        /// <summary>
        /// Checks one bundle: <paramref name="read"/> is what its loader read of it (null for a bundle read piece by piece),
        /// <paramref name="drawnWith"/> the game's shader its pieces' material is made from (null for clips, and for pieces
        /// worn on copies of the game's own materials).
        /// </summary>
        public static void Check(IModLogger logger, string bundle, AssetBundle file, UnityEngine.Object[] read, string drawnWith)
        {
            try
            {
                Checked(logger, bundle, file, read, drawnWith);
            }
            catch (Exception e)
            {
                logger?.Warn("Shaders check (" + bundle + "): could not be made (" + e.GetType().Name + ": " + e.Message + "); nothing of the bundle was changed.");
            }
        }

        private static void Checked(IModLogger logger, string bundle, AssetBundle file, UnityEngine.Object[] read, string drawnWith)
        {
            ShaderMatch m = Match(read, null);
            int unsupported = m.Unsupported, repointed = m.Repointed, left = m.Left;
            string names = m.Names;
            int named = 0;
            string[] list = file != null && read == null ? file.GetAllAssetNames() : null;   // a bundle read piece by piece: its list says whether it names any
            for (int i = 0; list != null && i < list.Length; i++)
            {
                named += BundleShaderRules.BringsShader(list[i]) ? 1 : 0;
            }
            Shader with = drawnWith != null ? Shader.Find(drawnWith) : null;
            bool drawn = drawnWith == null || Draws(with);
            string line = BundleShaderRules.Line(bundle, m.Materials, m.Shaders, unsupported, repointed, left, names, drawn,
                BundleShaderRules.With(drawnWith, with != null, Draws(with), named),
                SystemInfo.graphicsDeviceType.ToString(), SystemInfo.graphicsDeviceName, SystemInfo.operatingSystem, GameBuild.Running);
            if (BundleShaderRules.Passes(left, drawn))
            {
                Meta.Dev.Always(logger, line);
            }
            else
            {
                logger?.Warn(line);
            }
        }

        /// <summary>
        /// What <see cref="Match"/> found in what it was given: how many materials and distinct shaders, how many shaders this graphics
        /// device does not draw, how many were repointed to the game's own, how many materials are left on one that is not drawn (and
        /// their names), and every material it looked at (<see cref="Worn"/>).
        /// </summary>
        public readonly struct ShaderMatch
        {
            public readonly int Materials, Shaders, Unsupported, Repointed, Left;
            public readonly string Names;
            public readonly List<Material> Worn;

            public ShaderMatch(int materials, int shaders, int unsupported, int repointed, int left, string names, List<Material> worn)
            {
                Materials = materials;
                Shaders = shaders;
                Unsupported = unsupported;
                Repointed = repointed;
                Left = left;
                Names = names;
                Worn = worn;
            }
        }

        /// <summary>One material drawn with another shader, as it was before: what <see cref="Restore"/> puts back.</summary>
        public readonly struct ShaderSwap
        {
            public readonly Material Material;
            public readonly Shader Was;
            public readonly string[] Keywords;
            public readonly int Queue;

            public ShaderSwap(Material material, Shader was, string[] keywords, int queue)
            {
                Material = material;
                Was = was;
                Keywords = keywords;
                Queue = queue;
            }
        }

        // The shaders in memory by name, read once for a batch of matches (Begin to End) and not at all unless a name needs it.
        private static Dictionary<string, List<Shader>> _book;
        private static bool _bookOpen;

        /// <summary>
        /// Opens a batch of matches that share one look through the shaders in memory (twelve cars would otherwise search twelve times).
        /// Call <see cref="End"/> when the batch is done. Behind the loading screen only, as every search of the scene is.
        /// </summary>
        public static void Begin()
        {
            _bookOpen = true;
            _book = null;
        }

        /// <summary>Closes the batch: the shaders read for it are let go.</summary>
        public static void End()
        {
            _bookOpen = false;
            _book = null;
        }

        /// <summary>
        /// Gives every material that <paramref name="read"/> holds or wears (a GameObject's renderers' shared materials) the game's own shader
        /// of its name, as <see cref="Check"/> does, and counts what it found; nothing is logged. With <paramref name="swaps"/> every material
        /// changed is recorded before it is, for <see cref="Restore"/>.
        /// </summary>
        public static ShaderMatch Match(UnityEngine.Object[] read, List<ShaderSwap> swaps)
        {
            var materials = new List<Material>(4);
            for (int i = 0; read != null && i < read.Length; i++)
            {
                Gather(read[i], materials);
            }
            var came = new List<Shader>(materials.Count);   // what each material came with, before any is changed
            for (int i = 0; i < materials.Count; i++)
            {
                came.Add(materials[i].shader);
            }
            var shaders = new List<Shader>(2);       // as the bundle brought them, each once
            int unsupported = 0, repointed = 0, left = 0;
            string names = null;
            for (int i = 0; i < came.Count; i++)
            {
                if (came[i] != null && !shaders.Contains(came[i]))
                {
                    shaders.Add(came[i]);
                    unsupported += Draws(came[i]) ? 0 : 1;
                    repointed += Replaced(came[i], materials, came, swaps) ? 1 : 0;
                }
            }
            for (int i = 0; i < materials.Count; i++)
            {
                if (!Draws(materials[i].shader))
                {
                    left++;
                    names = (names != null ? names + ", " : string.Empty) + materials[i].name;
                }
            }
            return new ShaderMatch(materials.Count, shaders.Count, unsupported, repointed, left, names, materials);
        }

        /// <summary>
        /// Puts materials back as <see cref="Match"/> found them: shader, keywords and render queue. A material in <paramref name="keep"/> is not touched
        /// and its swap goes into <paramref name="kept"/> instead (a material two cars wear stays matched while either is dealt in). Clears the list.
        /// </summary>
        public static void Restore(List<ShaderSwap> swaps, HashSet<Material> keep, List<ShaderSwap> kept)
        {
            for (int i = 0; swaps != null && i < swaps.Count; i++)
            {
                ShaderSwap s = swaps[i];
                if (s.Material == null)
                {
                    continue;   // its scene was unloaded with it: nothing to put back
                }
                if (keep != null && keep.Contains(s.Material))
                {
                    kept?.Add(s);
                    continue;
                }
                if (s.Was != null)
                {
                    s.Material.shader = s.Was;
                }
                if (s.Keywords != null)
                {
                    s.Material.shaderKeywords = s.Keywords;
                }
                if (s.Material.renderQueue != s.Queue)
                {
                    s.Material.renderQueue = s.Queue;
                }
            }
            swaps?.Clear();
        }

        // A material itself, or every material a model in the bundle wears.
        private static void Gather(UnityEngine.Object asset, List<Material> into)
        {
            if (asset is Material material)
            {
                if (!into.Contains(material))
                {
                    into.Add(material);
                }
            }
            else if (asset is GameObject model)
            {
                foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (Material worn in renderer.sharedMaterials)
                    {
                        if (worn != null && !into.Contains(worn))
                        {
                            into.Add(worn);
                        }
                    }
                }
            }
        }

        // Every material that came with this shader given the game's own of its name (else the game's that gives the same
        // look, where one is written down); true when none of them keeps the bundle's.
        private static bool Replaced(Shader brought, List<Material> materials, List<Shader> came, List<ShaderSwap> swaps)
        {
            Shader own = Own(brought.name, brought) ?? Own(BundleShaderRules.Fallback(brought.name), brought);
            if (own == null)
            {
                return false;
            }
            for (int i = 0; i < materials.Count; i++)
            {
                if (ReferenceEquals(came[i], brought))
                {
                    Point(materials[i], brought, own, swaps);
                }
            }
            return true;
        }

        // The game's shader of a name, one this graphics device runs and never the bundle's own: by name, and where the name
        // finds the bundle's own copy (the engine keeps the two under one name), among every shader in memory, once.
        private static Shader Own(string name, Shader not)
        {
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }
            Shader found = Shader.Find(name);
            if (found != null && !ReferenceEquals(found, not) && Draws(found))
            {
                return found;
            }
            List<Shader> same = _bookOpen ? Book(name) : null;
            if (same != null)
            {
                for (int i = 0; i < same.Count; i++)
                {
                    if (same[i] != null && !ReferenceEquals(same[i], not) && Draws(same[i]))
                    {
                        return same[i];
                    }
                }
                return null;
            }
            foreach (Shader shader in SceneFinds.InMemory<Shader>("shaders: the game's own shader of a bundle material's name looked for among those in memory (behind the loading screen)"))
            {
                if (shader != null && !ReferenceEquals(shader, not) && shader.name == name && Draws(shader))
                {
                    return shader;
                }
            }
            return null;
        }

        // The shaders in memory of one name, from the batch's one search.
        private static List<Shader> Book(string name)
        {
            if (_book == null)
            {
                _book = new Dictionary<string, List<Shader>>(64, StringComparer.Ordinal);
                foreach (Shader shader in SceneFinds.InMemory<Shader>("shaders: every shader in memory read once for a batch of other mods' cars (behind the loading screen)"))
                {
                    if (shader == null || string.IsNullOrEmpty(shader.name))
                    {
                        continue;
                    }
                    if (!_book.TryGetValue(shader.name, out List<Shader> list))
                    {
                        _book[shader.name] = list = new List<Shader>(1);
                    }
                    list.Add(shader);
                }
            }
            return _book.TryGetValue(name, out List<Shader> found) ? found : new List<Shader>(0);
        }

        // The material drawn with another shader, everything else of it kept: its properties stay by name, its keywords are
        // set again and a render queue of its own is put back (one it only had from its old shader is the new shader's to give).
        private static void Point(Material m, Shader was, Shader shader, List<ShaderSwap> swaps)
        {
            int queue = m.renderQueue;
            bool own = queue != was.renderQueue;
            string[] keywords = m.shaderKeywords;
            swaps?.Add(new ShaderSwap(m, was, keywords, queue));
            m.shader = shader;
            m.shaderKeywords = keywords;
            if (own && m.renderQueue != queue)
            {
                m.renderQueue = queue;
            }
        }

        private static bool Draws(Shader shader)
        {
            return shader != null && shader.isSupported && shader.name != ErrorShader;
        }
    }
}
