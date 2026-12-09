using System;

// Faults found in Scripts/Law and Scripts/Leisure, held as text of their sources (the code is the game's): the precinct an arrest or a
// court hold takes the player to is the one nearest where they were in the city, not nearest the inside of a building; the
// choices an ended activity showed gone from the next panel; a refused selfie not kept for a later plain press of photo mode; and
// the ambient loops stopped when the feature is switched off by faults, not left playing at their last volume.
internal static partial class Program
{
    private static void LawFixes()
    {
        string custody = ModSource(@"Law\Custody.cs");
        string holds = ModSource(@"Law\Custody.Holds.cs");
        string begin = MemberText(custody, "private void Begin(int charges, int paid, VehicleComponent patrol)");
        string hold = MemberText(holds, "public static bool Hold(float hours, string reasonKey, int bail, Action released)");
        Check(begin.Contains("_precincts.Nearest(PlayerHelper.GetCityPosition())") && !begin.Contains("PlayerHelper.GetPosition()")
              && hold.Contains("LawDirector.Inside ?? custody._precincts.Nearest(PlayerHelper.GetCityPosition())") && !hold.Contains("PlayerHelper.GetPosition()"),
            "law fix: an arrest and a court hold take the precinct nearest the city position (the door of the building the player is in), station first");

        string screen = ModSource(@"Leisure\LeisureScreen.cs");
        string hide = MemberText(screen, "public void HideActivity()");
        Check(hide.Contains("_choices = null;") && hide.Contains("Array.Clear(_choiceArgs, 0, _choiceArgs.Length);") && hide.Contains("_pressArgs = null;"),
            "leisure fix: an ended activity's choices go with the key that said they were drawn, so the next panel without choices shows none");

        string photo = ModSource(@"Leisure\Photo\PhotoMode.cs");
        string update = MemberText(photo, "private void OnUpdate()");
        string test = MemberText(photo, "public void Test()");
        int take = update.IndexOf("selfie = _armedSelfie;", StringComparison.Ordinal);
        int enter = update.IndexOf("Enter();", StringComparison.Ordinal);
        Check(take > 0 && enter > take && update.IndexOf("_armedSelfie = false;", take, StringComparison.Ordinal) > take && update.Contains("if (selfie && Active)")
              && !update.Contains("_armedSelfie && Active") && test.Contains("_armedSelfie = false;"),
            "photo fix: a selfie request is taken with the armed request, before photo mode may refuse it, and a test is never a selfie");

        string sound = ModSource(@"Leisure\Sound\LeisureSound.cs");
        string frame = MemberText(sound, "private void Update()");
        string stop = MemberText(sound, "private void StopLayers()");
        string fail = MemberText(sound, "private void Fail(Exception e)");
        int silence = frame.IndexOf("Silence();", StringComparison.Ordinal);
        Check(silence > 0 && frame.IndexOf("enabled = false;", StringComparison.Ordinal) > silence && fail.Contains("StopLayers();")
              && stop.Contains("_layer[i].Stop();") && stop.Contains("_volume[i] = 0f;") && stop.Contains("Unhook();")
              && MemberText(sound, "public static void Silence()").Contains("sound.StopLayers();")
              && ModSource(@"Meta\FeatureList.Life.cs").Contains("Leisure.LeisureSound.Silence();"),
            "leisure fix: the ambient loops are stopped and the radio's listener given back when the feature is switched off by faults, before the sound is disabled");
    }
}
