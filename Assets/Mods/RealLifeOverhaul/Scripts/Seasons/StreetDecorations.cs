using System;
using System.Collections.Generic;
using GameSeasons = global::Seasons;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RealLifeOverhaul.Seasons
{
    /// <summary>
    /// The option that keeps the game's Christmas street decorations out of the city (<see cref="StreetDecorationRules"/>). The game
    /// loads them as one scene on top of the city, and its own seasonal decorations option already loads and unloads that scene in
    /// play (UI.Load.SeasonalSceneLoader), so the mod does the same two calls: unload the scene once when the option is off at the
    /// load or switched off, load it once when switched on, and unload it again once if the game's own option loads it while ours
    /// is off. Nothing in the game or the mod looks for these objects by name (the game names the scene only in its GameScenes and
    /// Season data). COST: nothing per frame; a scene event, and one walk of the scene's root objects when it goes.
    /// </summary>
    internal static class StreetDecorations
    {
        private static UnityEngine.Events.UnityAction<Scene, LoadSceneMode> _loaded;
        private static AsyncOperation _op;      // the load or unload in flight
        private static bool _again;             // the option changed while it flew
        private static bool _running;
        private static readonly List<GameObject> Roots = new List<GameObject>(32);

        /// <summary>The city part starts: the scene is taken out at the game's late "game loaded" call if the option is off.</summary>
        public static void Begin()
        {
            _running = true;
            _op = null;
            _again = false;
            _loaded = _loaded ?? Guard.Listener<Scene, LoadSceneMode>(OnSceneLoaded);
            SceneManager.sceneLoaded -= _loaded;
            SceneManager.sceneLoaded += _loaded;
            ScenePrewarm.AddLate("seasons: the game's Christmas street decorations kept out of the city (option)", () =>
            {
                if (!Settings.ChristmasStreet)
                {
                    Apply();
                }
                return true;
            });
        }

        /// <summary>The city part unloads.</summary>
        public static void End()
        {
            _running = false;
            _op = null;
            if (_loaded != null)
            {
                SceneManager.sceneLoaded -= _loaded;
            }
        }

        /// <summary>The option's own call, and the start: take the scene out or put it back as the option says.</summary>
        public static void Apply()
        {
            if (!_running)
            {
                return;
            }
            if (_op != null && !_op.isDone)
            {
                _again = true;   // done again when the one in flight is
                return;
            }
            _op = null;
            GameSeasons.Season season = GameSeasons.SeasonHelper.GetSeasonNonManipulated();
            bool christmas = season != null && season.hasSpecificScene && season.seasonName == GameSeasons.SeasonName.Christmas
                             && season.sceneName == StreetDecorationRules.SceneName;
            Scene scene = default;
            bool there = christmas && Find(out scene);
            switch (StreetDecorationRules.Decide(Settings.ChristmasStreet, PlayerPrefSettings.SeasonalDecorations, christmas, there))
            {
                case DecorationStep.Unload:
                    Unload(scene);
                    break;
                case DecorationStep.Load:
                    _op = SceneManager.LoadSceneAsync(StreetDecorationRules.SceneName, LoadSceneMode.Additive);
                    Follow();
                    break;
            }
        }

        private static bool Find(out Scene scene)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                scene = SceneManager.GetSceneAt(i);
                if (scene.name == StreetDecorationRules.SceneName && scene.isLoaded)
                {
                    return true;
                }
            }
            scene = default;
            return false;
        }

        // The game's own option switched on while ours is off: its load arrives and goes out again.
        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (_running && !Settings.ChristmasStreet && scene.name == StreetDecorationRules.SceneName)
            {
                Unload(scene);
            }
        }

        private static void Unload(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                return;
            }
            // Nothing of the scene stays in the game's culling lists or its list of trees once it is destroyed.
            scene.GetRootGameObjects(Roots);
            for (int i = 0; i < Roots.Count; i++)
            {
                SceneryTrees.Forget(Roots[i]);
            }
            Roots.Clear();
            _op = SceneManager.UnloadSceneAsync(scene);
            Follow();
        }

        private static void Follow()
        {
            if (_op != null)
            {
                _op.completed += Guard.Way<AsyncOperation>(Done);
            }
        }

        private static void Done(AsyncOperation op)
        {
            if (_op == op)
            {
                _op = null;
            }
            if (_again)
            {
                _again = false;
                Apply();
            }
        }
    }
}
