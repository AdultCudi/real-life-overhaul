using System;

namespace RealLifeOverhaul.Careers
{
    /// <summary>
    /// The Campus list's switch "Hide completed": kept on this computer with the game's settings (PlayerPrefs), as the starred designs are, never in the save and never sent, so
    /// it stays as the player left it in both interfaces and in every save. Cost: one read the first time it is asked, one write when it is pressed.
    /// </summary>
    public static class CampusView
    {
        private const string Pref = "reallife.campus.hidecompleted";   // not a locale key: a dot, not an underscore

        private static int _hide = -1;   // -1 not read yet

        /// <summary>True while the passed courses are left off the list.</summary>
        public static bool HideCompleted
        {
            get
            {
                if (_hide < 0)
                {
                    try
                    {
                        _hide = UnityEngine.PlayerPrefs.GetInt(Pref, 0) != 0 ? 1 : 0;
                    }
                    catch (Exception)
                    {
                        _hide = 0;
                    }
                }
                return _hide == 1;
            }
        }

        /// <summary>The switch pressed: the other way, kept at once. Returns the state now.</summary>
        public static bool Flip()
        {
            _hide = HideCompleted ? 0 : 1;
            try
            {
                UnityEngine.PlayerPrefs.SetInt(Pref, _hide);
                UnityEngine.PlayerPrefs.Save();
            }
            catch (Exception)
            {
                // The switch holds for this session only; nothing else depends on it.
            }
            return _hide == 1;
        }
    }
}
