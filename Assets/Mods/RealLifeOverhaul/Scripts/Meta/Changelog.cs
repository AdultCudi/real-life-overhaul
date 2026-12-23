using System;
using System.Reflection;
using System.Text;
using Localizor;

namespace RealLifeOverhaul.Meta
{
    /// <summary>
    /// What changed in each released version, newest first, for the Guide's "What's new" page. A version is MAJOR.MINOR.PATCH:
    /// a feature raises MINOR, a fix alone PATCH, and MAJOR is the maintainer's decision for a release large enough to be
    /// named one (1.0.0, the living economy). MINOR and PATCH each stay under 100 (<see cref="VersionRules.PartMost"/>).
    ///
    /// A new version is four edits, and the build fails if the first three disagree (the csproj's CheckVersion target):
    /// &lt;Version&gt; in RealLifeOverhaul.csproj, <see cref="Latest"/>, Version in ModManifest.asset, and a row at the top of
    /// <see cref="All"/> with its two texts in en.json (reallife_changes_ with major and two digits of minor, then the patch:
    /// 0.2.0 is "002_0", 0.5.12 is "005_12", 1.0.0 is "100_0"; the same with _title). Work merged before the number is set
    /// goes in the row of order <see cref="Unnumbered"/>. EconomyCheck's VersionChecks holds every row's order and key to
    /// its version by <see cref="VersionRules"/>.
    /// </summary>
    public static class Changelog
    {
        /// <summary>The version this table was last brought up to; used when the assembly carries no version of its own.</summary>
        public const string Latest = "1.0.56";

        /// <summary>Order of a row for work merged after the last numbered version: above the newest numbered row, below the next one.</summary>
        public const int Unnumbered = 100565;   // Latest's order + 5: it moves up with Latest

        public sealed class Entry
        {
            public readonly int Order;          // (major * 100 + minor) * 1000 + patch * 10: 0.1.1 is 1010, 0.5.12 is 5120, 1.0.0 is 100000
            public readonly string TitleKey;
            public readonly string TextKey;

            public Entry(int order, string titleKey, string textKey)
            {
                Order = order;
                TitleKey = titleKey;
                TextKey = textKey;
            }
        }

        public static readonly Entry[] All =
        {
            new Entry(Unnumbered, "reallife_changes_next_title", "reallife_changes_next"),
            new Entry(100560, "reallife_changes_100_56_title", "reallife_changes_100_56"),
            new Entry(100550, "reallife_changes_100_55_title", "reallife_changes_100_55"),
            new Entry(100540, "reallife_changes_100_54_title", "reallife_changes_100_54"),
            new Entry(100530, "reallife_changes_100_53_title", "reallife_changes_100_53"),
            new Entry(100520, "reallife_changes_100_52_title", "reallife_changes_100_52"),
            new Entry(100510, "reallife_changes_100_51_title", "reallife_changes_100_51"),
            new Entry(100500, "reallife_changes_100_50_title", "reallife_changes_100_50"),
            new Entry(100490, "reallife_changes_100_49_title", "reallife_changes_100_49"),
            new Entry(100480, "reallife_changes_100_48_title", "reallife_changes_100_48"),
            new Entry(100470, "reallife_changes_100_47_title", "reallife_changes_100_47"),
            new Entry(100460, "reallife_changes_100_46_title", "reallife_changes_100_46"),
            new Entry(100450, "reallife_changes_100_45_title", "reallife_changes_100_45"),
            new Entry(100440, "reallife_changes_100_44_title", "reallife_changes_100_44"),
            new Entry(100430, "reallife_changes_100_43_title", "reallife_changes_100_43"),
            new Entry(100420, "reallife_changes_100_42_title", "reallife_changes_100_42"),
            new Entry(100410, "reallife_changes_100_41_title", "reallife_changes_100_41"),
            new Entry(100400, "reallife_changes_100_40_title", "reallife_changes_100_40"),
            new Entry(100390, "reallife_changes_100_39_title", "reallife_changes_100_39"),
            new Entry(100380, "reallife_changes_100_38_title", "reallife_changes_100_38"),
            new Entry(100370, "reallife_changes_100_37_title", "reallife_changes_100_37"),
            new Entry(100360, "reallife_changes_100_36_title", "reallife_changes_100_36"),
            new Entry(100350, "reallife_changes_100_35_title", "reallife_changes_100_35"),
            new Entry(100340, "reallife_changes_100_34_title", "reallife_changes_100_34"),
            new Entry(100330, "reallife_changes_100_33_title", "reallife_changes_100_33"),
            new Entry(100320, "reallife_changes_100_32_title", "reallife_changes_100_32"),
            new Entry(100310, "reallife_changes_100_31_title", "reallife_changes_100_31"),
            new Entry(100300, "reallife_changes_100_30_title", "reallife_changes_100_30"),
            new Entry(100290, "reallife_changes_100_29_title", "reallife_changes_100_29"),
            new Entry(100280, "reallife_changes_100_28_title", "reallife_changes_100_28"),
            new Entry(100270, "reallife_changes_100_27_title", "reallife_changes_100_27"),
            new Entry(100260, "reallife_changes_100_26_title", "reallife_changes_100_26"),
            new Entry(100250, "reallife_changes_100_25_title", "reallife_changes_100_25"),
            new Entry(100240, "reallife_changes_100_24_title", "reallife_changes_100_24"),
            new Entry(100230, "reallife_changes_100_23_title", "reallife_changes_100_23"),
            new Entry(100220, "reallife_changes_100_22_title", "reallife_changes_100_22"),
            new Entry(100210, "reallife_changes_100_21_title", "reallife_changes_100_21"),
            new Entry(100200, "reallife_changes_100_20_title", "reallife_changes_100_20"),
            new Entry(100190, "reallife_changes_100_19_title", "reallife_changes_100_19"),
            new Entry(100180, "reallife_changes_100_18_title", "reallife_changes_100_18"),
            new Entry(100170, "reallife_changes_100_17_title", "reallife_changes_100_17"),
            new Entry(100160, "reallife_changes_100_16_title", "reallife_changes_100_16"),
            new Entry(100150, "reallife_changes_100_15_title", "reallife_changes_100_15"),
            new Entry(100140, "reallife_changes_100_14_title", "reallife_changes_100_14"),
            new Entry(100130, "reallife_changes_100_13_title", "reallife_changes_100_13"),
            new Entry(100120, "reallife_changes_100_12_title", "reallife_changes_100_12"),
            new Entry(100110, "reallife_changes_100_11_title", "reallife_changes_100_11"),
            new Entry(100100, "reallife_changes_100_10_title", "reallife_changes_100_10"),
            new Entry(100090, "reallife_changes_100_9_title", "reallife_changes_100_9"),
            new Entry(100080, "reallife_changes_100_8_title", "reallife_changes_100_8"),
            new Entry(100070, "reallife_changes_100_7_title", "reallife_changes_100_7"),
            new Entry(100060, "reallife_changes_100_6_title", "reallife_changes_100_6"),
            new Entry(100050, "reallife_changes_100_5_title", "reallife_changes_100_5"),
            new Entry(100040, "reallife_changes_100_4_title", "reallife_changes_100_4"),
            new Entry(100030, "reallife_changes_100_3_title", "reallife_changes_100_3"),
            new Entry(100020, "reallife_changes_100_2_title", "reallife_changes_100_2"),
            new Entry(100010, "reallife_changes_100_1_title", "reallife_changes_100_1"),
            new Entry(100000, "reallife_changes_100_0_title", "reallife_changes_100_0"),
            new Entry(63110, "reallife_changes_063_11_title", "reallife_changes_063_11"),
            new Entry(63100, "reallife_changes_063_10_title", "reallife_changes_063_10"),
            new Entry(63090, "reallife_changes_063_9_title", "reallife_changes_063_9"),
            new Entry(63080, "reallife_changes_063_8_title", "reallife_changes_063_8"),
            new Entry(63070, "reallife_changes_063_7_title", "reallife_changes_063_7"),
            new Entry(63060, "reallife_changes_063_6_title", "reallife_changes_063_6"),
            new Entry(63050, "reallife_changes_063_5_title", "reallife_changes_063_5"),
            new Entry(63040, "reallife_changes_063_4_title", "reallife_changes_063_4"),
            new Entry(63030, "reallife_changes_063_3_title", "reallife_changes_063_3"),
            new Entry(63020, "reallife_changes_063_2_title", "reallife_changes_063_2"),
            new Entry(63010, "reallife_changes_063_1_title", "reallife_changes_063_1"),
            new Entry(63000, "reallife_changes_063_0_title", "reallife_changes_063_0"),
            new Entry(62000, "reallife_changes_062_0_title", "reallife_changes_062_0"),
            new Entry(61030, "reallife_changes_061_3_title", "reallife_changes_061_3"),
            new Entry(61020, "reallife_changes_061_2_title", "reallife_changes_061_2"),
            new Entry(61010, "reallife_changes_061_1_title", "reallife_changes_061_1"),
            new Entry(61000, "reallife_changes_061_0_title", "reallife_changes_061_0"),
            new Entry(60020, "reallife_changes_060_2_title", "reallife_changes_060_2"),
            new Entry(60010, "reallife_changes_060_1_title", "reallife_changes_060_1"),
            new Entry(60000, "reallife_changes_060_0_title", "reallife_changes_060_0"),
            new Entry(59000, "reallife_changes_059_0_title", "reallife_changes_059_0"),
            new Entry(58000, "reallife_changes_058_0_title", "reallife_changes_058_0"),
            new Entry(57020, "reallife_changes_057_2_title", "reallife_changes_057_2"),
            new Entry(57010, "reallife_changes_057_1_title", "reallife_changes_057_1"),
            new Entry(57000, "reallife_changes_057_0_title", "reallife_changes_057_0"),
            new Entry(56020, "reallife_changes_056_2_title", "reallife_changes_056_2"),
            new Entry(56010, "reallife_changes_056_1_title", "reallife_changes_056_1"),
            new Entry(56000, "reallife_changes_056_0_title", "reallife_changes_056_0"),
            new Entry(55000, "reallife_changes_055_0_title", "reallife_changes_055_0"),
            new Entry(54000, "reallife_changes_054_0_title", "reallife_changes_054_0"),
            new Entry(53010, "reallife_changes_053_1_title", "reallife_changes_053_1"),
            new Entry(53000, "reallife_changes_053_0_title", "reallife_changes_053_0"),
            new Entry(52010, "reallife_changes_052_1_title", "reallife_changes_052_1"),
            new Entry(52000, "reallife_changes_052_0_title", "reallife_changes_052_0"),
            new Entry(51000, "reallife_changes_051_0_title", "reallife_changes_051_0"),
            new Entry(50000, "reallife_changes_050_0_title", "reallife_changes_050_0"),
            new Entry(49000, "reallife_changes_049_0_title", "reallife_changes_049_0"),
            new Entry(48000, "reallife_changes_048_0_title", "reallife_changes_048_0"),
            new Entry(47010, "reallife_changes_047_1_title", "reallife_changes_047_1"),
            new Entry(47000, "reallife_changes_047_0_title", "reallife_changes_047_0"),
            new Entry(46000, "reallife_changes_046_0_title", "reallife_changes_046_0"),
            new Entry(45000, "reallife_changes_045_0_title", "reallife_changes_045_0"),
            new Entry(44000, "reallife_changes_044_0_title", "reallife_changes_044_0"),
            new Entry(43000, "reallife_changes_043_0_title", "reallife_changes_043_0"),
            new Entry(42000, "reallife_changes_042_0_title", "reallife_changes_042_0"),
            new Entry(41010, "reallife_changes_041_1_title", "reallife_changes_041_1"),
            new Entry(41000, "reallife_changes_041_0_title", "reallife_changes_041_0"),
            new Entry(40060, "reallife_changes_040_6_title", "reallife_changes_040_6"),
            new Entry(40050, "reallife_changes_040_5_title", "reallife_changes_040_5"),
            new Entry(40040, "reallife_changes_040_4_title", "reallife_changes_040_4"),
            new Entry(40030, "reallife_changes_040_3_title", "reallife_changes_040_3"),
            new Entry(40020, "reallife_changes_040_2_title", "reallife_changes_040_2"),
            new Entry(40010, "reallife_changes_040_1_title", "reallife_changes_040_1"),
            new Entry(40000, "reallife_changes_040_0_title", "reallife_changes_040_0"),
            new Entry(39020, "reallife_changes_039_2_title", "reallife_changes_039_2"),
            new Entry(39010, "reallife_changes_039_1_title", "reallife_changes_039_1"),
            new Entry(39000, "reallife_changes_039_0_title", "reallife_changes_039_0"),
            new Entry(38010, "reallife_changes_038_1_title", "reallife_changes_038_1"),
            new Entry(38000, "reallife_changes_038_0_title", "reallife_changes_038_0"),
            new Entry(37010, "reallife_changes_037_1_title", "reallife_changes_037_1"),
            new Entry(37000, "reallife_changes_037_0_title", "reallife_changes_037_0"),
            new Entry(36010, "reallife_changes_036_1_title", "reallife_changes_036_1"),
            new Entry(36000, "reallife_changes_036_0_title", "reallife_changes_036_0"),
            new Entry(35000, "reallife_changes_035_0_title", "reallife_changes_035_0"),
            new Entry(34000, "reallife_changes_034_0_title", "reallife_changes_034_0"),
            new Entry(33010, "reallife_changes_033_1_title", "reallife_changes_033_1"),
            new Entry(33000, "reallife_changes_033_0_title", "reallife_changes_033_0"),
            new Entry(32050, "reallife_changes_032_5_title", "reallife_changes_032_5"),
            new Entry(32040, "reallife_changes_032_4_title", "reallife_changes_032_4"),
            new Entry(32030, "reallife_changes_032_3_title", "reallife_changes_032_3"),
            new Entry(32020, "reallife_changes_032_2_title", "reallife_changes_032_2"),
            new Entry(32010, "reallife_changes_032_1_title", "reallife_changes_032_1"),
            new Entry(32000, "reallife_changes_032_0_title", "reallife_changes_032_0"),
            new Entry(31000, "reallife_changes_031_0_title", "reallife_changes_031_0"),
            new Entry(30020, "reallife_changes_030_2_title", "reallife_changes_030_2"),
            new Entry(30010, "reallife_changes_030_1_title", "reallife_changes_030_1"),
            new Entry(30000, "reallife_changes_030_0_title", "reallife_changes_030_0"),
            new Entry(29030, "reallife_changes_029_3_title", "reallife_changes_029_3"),
            new Entry(29020, "reallife_changes_029_2_title", "reallife_changes_029_2"),
            new Entry(29010, "reallife_changes_029_1_title", "reallife_changes_029_1"),
            new Entry(29000, "reallife_changes_029_0_title", "reallife_changes_029_0"),
            new Entry(28040, "reallife_changes_028_4_title", "reallife_changes_028_4"),
            new Entry(28030, "reallife_changes_028_3_title", "reallife_changes_028_3"),
            new Entry(28020, "reallife_changes_028_2_title", "reallife_changes_028_2"),
            new Entry(28010, "reallife_changes_028_1_title", "reallife_changes_028_1"),
            new Entry(28000, "reallife_changes_028_0_title", "reallife_changes_028_0"),
            new Entry(27070, "reallife_changes_027_7_title", "reallife_changes_027_7"),
            new Entry(27060, "reallife_changes_027_6_title", "reallife_changes_027_6"),
            new Entry(27050, "reallife_changes_027_5_title", "reallife_changes_027_5"),
            new Entry(27040, "reallife_changes_027_4_title", "reallife_changes_027_4"),
            new Entry(27030, "reallife_changes_027_3_title", "reallife_changes_027_3"),
            new Entry(27020, "reallife_changes_027_2_title", "reallife_changes_027_2"),
            new Entry(27010, "reallife_changes_027_1_title", "reallife_changes_027_1"),
            new Entry(27000, "reallife_changes_027_0_title", "reallife_changes_027_0"),
            new Entry(26000, "reallife_changes_026_0_title", "reallife_changes_026_0"),
            new Entry(25020, "reallife_changes_025_2_title", "reallife_changes_025_2"),
            new Entry(25010, "reallife_changes_025_1_title", "reallife_changes_025_1"),
            new Entry(25000, "reallife_changes_025_0_title", "reallife_changes_025_0"),
            new Entry(24000, "reallife_changes_024_0_title", "reallife_changes_024_0"),
            new Entry(23000, "reallife_changes_023_0_title", "reallife_changes_023_0"),
            new Entry(22000, "reallife_changes_022_0_title", "reallife_changes_022_0"),
            new Entry(21010, "reallife_changes_021_1_title", "reallife_changes_021_1"),
            new Entry(21000, "reallife_changes_021_0_title", "reallife_changes_021_0"),
            new Entry(20000, "reallife_changes_020_0_title", "reallife_changes_020_0"),
            new Entry(19020, "reallife_changes_019_2_title", "reallife_changes_019_2"),
            new Entry(19010, "reallife_changes_019_1_title", "reallife_changes_019_1"),
            new Entry(19000, "reallife_changes_019_0_title", "reallife_changes_019_0"),
            new Entry(18000, "reallife_changes_018_0_title", "reallife_changes_018_0"),
            new Entry(17020, "reallife_changes_017_2_title", "reallife_changes_017_2"),
            new Entry(17010, "reallife_changes_017_1_title", "reallife_changes_017_1"),
            new Entry(17000, "reallife_changes_017_0_title", "reallife_changes_017_0"),
            new Entry(16000, "reallife_changes_016_0_title", "reallife_changes_016_0"),
            new Entry(15030, "reallife_changes_015_3_title", "reallife_changes_015_3"),
            new Entry(15020, "reallife_changes_015_2_title", "reallife_changes_015_2"),
            new Entry(15010, "reallife_changes_015_1_title", "reallife_changes_015_1"),
            new Entry(15000, "reallife_changes_015_0_title", "reallife_changes_015_0"),
            new Entry(14000, "reallife_changes_014_0_title", "reallife_changes_014_0"),
            new Entry(13000, "reallife_changes_013_0_title", "reallife_changes_013_0"),
            new Entry(12040, "reallife_changes_012_4_title", "reallife_changes_012_4"),
            new Entry(12030, "reallife_changes_012_3_title", "reallife_changes_012_3"),
            new Entry(12020, "reallife_changes_012_2_title", "reallife_changes_012_2"),
            new Entry(12010, "reallife_changes_012_1_title", "reallife_changes_012_1"),
            new Entry(12000, "reallife_changes_012_0_title", "reallife_changes_012_0"),
            new Entry(11040, "reallife_changes_011_4_title", "reallife_changes_011_4"),
            new Entry(11030, "reallife_changes_011_3_title", "reallife_changes_011_3"),
            new Entry(11020, "reallife_changes_011_2_title", "reallife_changes_011_2"),
            new Entry(11010, "reallife_changes_011_1_title", "reallife_changes_011_1"),
            new Entry(11000, "reallife_changes_011_0_title", "reallife_changes_011_0"),
            new Entry(10040, "reallife_changes_010_4_title", "reallife_changes_010_4"),
            new Entry(10030, "reallife_changes_010_3_title", "reallife_changes_010_3"),
            new Entry(10020, "reallife_changes_010_2_title", "reallife_changes_010_2"),
            new Entry(10010, "reallife_changes_010_1_title", "reallife_changes_010_1"),
            new Entry(10000, "reallife_changes_010_0_title", "reallife_changes_010_0"),
            new Entry(9140, "reallife_changes_009_14_title", "reallife_changes_009_14"),
            new Entry(9130, "reallife_changes_009_13_title", "reallife_changes_009_13"),
            new Entry(9120, "reallife_changes_009_12_title", "reallife_changes_009_12"),
            new Entry(9110, "reallife_changes_009_11_title", "reallife_changes_009_11"),
            new Entry(9100, "reallife_changes_009_10_title", "reallife_changes_009_10"),
            new Entry(9090, "reallife_changes_009_9_title", "reallife_changes_009_9"),
            new Entry(9080, "reallife_changes_009_8_title", "reallife_changes_009_8"),
            new Entry(9070, "reallife_changes_009_7_title", "reallife_changes_009_7"),
            new Entry(9060, "reallife_changes_009_6_title", "reallife_changes_009_6"),
            new Entry(9050, "reallife_changes_009_5_title", "reallife_changes_009_5"),
            new Entry(9040, "reallife_changes_009_4_title", "reallife_changes_009_4"),
            new Entry(9030, "reallife_changes_009_3_title", "reallife_changes_009_3"),
            new Entry(9020, "reallife_changes_009_2_title", "reallife_changes_009_2"),
            new Entry(9010, "reallife_changes_009_1_title", "reallife_changes_009_1"),
            new Entry(9000, "reallife_changes_009_0_title", "reallife_changes_009_0"),
            new Entry(8020, "reallife_changes_008_2_title", "reallife_changes_008_2"),
            new Entry(8010, "reallife_changes_008_1_title", "reallife_changes_008_1"),
            new Entry(8000, "reallife_changes_008_0_title", "reallife_changes_008_0"),
            new Entry(7080, "reallife_changes_007_8_title", "reallife_changes_007_8"),
            new Entry(7070, "reallife_changes_007_7_title", "reallife_changes_007_7"),
            new Entry(7060, "reallife_changes_007_6_title", "reallife_changes_007_6"),
            new Entry(7050, "reallife_changes_007_5_title", "reallife_changes_007_5"),
            new Entry(7040, "reallife_changes_007_4_title", "reallife_changes_007_4"),
            new Entry(7030, "reallife_changes_007_3_title", "reallife_changes_007_3"),
            new Entry(7020, "reallife_changes_007_2_title", "reallife_changes_007_2"),
            new Entry(7010, "reallife_changes_007_1_title", "reallife_changes_007_1"),
            new Entry(7000, "reallife_changes_007_0_title", "reallife_changes_007_0"),
            new Entry(6020, "reallife_changes_006_2_title", "reallife_changes_006_2"),
            new Entry(6010, "reallife_changes_006_1_title", "reallife_changes_006_1"),
            new Entry(6000, "reallife_changes_006_0_title", "reallife_changes_006_0"),
            new Entry(5000, "reallife_changes_005_0_title", "reallife_changes_005_0"),
            new Entry(4090, "reallife_changes_004_9_title", "reallife_changes_004_9"),
            new Entry(4080, "reallife_changes_004_8_title", "reallife_changes_004_8"),
            new Entry(4070, "reallife_changes_004_7_title", "reallife_changes_004_7"),
            new Entry(4060, "reallife_changes_004_6_title", "reallife_changes_004_6"),
            new Entry(4050, "reallife_changes_004_5_title", "reallife_changes_004_5"),
            new Entry(4040, "reallife_changes_004_4_title", "reallife_changes_004_4"),
            new Entry(4030, "reallife_changes_004_3_title", "reallife_changes_004_3"),
            new Entry(4020, "reallife_changes_004_2_title", "reallife_changes_004_2"),
            new Entry(4010, "reallife_changes_004_1_title", "reallife_changes_004_1"),
            new Entry(4000, "reallife_changes_004_0_title", "reallife_changes_004_0"),
            new Entry(3090, "reallife_changes_003_9_title", "reallife_changes_003_9"),
            new Entry(3080, "reallife_changes_003_8_title", "reallife_changes_003_8"),
            new Entry(3070, "reallife_changes_003_7_title", "reallife_changes_003_7"),
            new Entry(3060, "reallife_changes_003_6_title", "reallife_changes_003_6"),
            new Entry(3050, "reallife_changes_003_5_title", "reallife_changes_003_5"),
            new Entry(3040, "reallife_changes_003_4_title", "reallife_changes_003_4"),
            new Entry(3030, "reallife_changes_003_3_title", "reallife_changes_003_3"),
            new Entry(3020, "reallife_changes_003_2_title", "reallife_changes_003_2"),
            new Entry(3010, "reallife_changes_003_1_title", "reallife_changes_003_1"),
            new Entry(3000, "reallife_changes_003_0_title", "reallife_changes_003_0"),
            new Entry(2040, "reallife_changes_002_4_title", "reallife_changes_002_4"),
            new Entry(2030, "reallife_changes_002_3_title", "reallife_changes_002_3"),
            new Entry(2020, "reallife_changes_002_2_title", "reallife_changes_002_2"),
            new Entry(2010, "reallife_changes_002_1_title", "reallife_changes_002_1"),
            new Entry(2000, "reallife_changes_002_0_title", "reallife_changes_002_0"),
            new Entry(1060, "reallife_changes_001_6_title", "reallife_changes_001_6"),
            new Entry(1050, "reallife_changes_001_5_title", "reallife_changes_001_5"),
            new Entry(1040, "reallife_changes_001_4_title", "reallife_changes_001_4"),
            new Entry(1030, "reallife_changes_001_3_title", "reallife_changes_001_3"),
            new Entry(1020, "reallife_changes_001_2_title", "reallife_changes_001_2"),
            new Entry(1010, "reallife_changes_001_1_title", "reallife_changes_001_1"),
            new Entry(1000, "reallife_changes_001_title", "reallife_changes_001")
        };

        private static string _version;

        /// <summary>The running mod's version: the assembly's when it was built with one (the dotnet build), otherwise <see cref="Latest"/>.</summary>
        public static string Version
        {
            get
            {
                if (_version == null)
                {
                    _version = Latest;
                    try
                    {
                        Version built = typeof(Changelog).Assembly.GetName().Version;
                        if (built != null && (built.Major > 0 || built.Minor > 0))
                        {
                            _version = built.Major + "." + built.Minor + "." + Math.Max(0, built.Build);
                        }
                    }
                    catch (Exception)
                    {
                        // The table's own number stands.
                    }
                }
                return _version;
            }
        }

        private static string _betaTag;
        private static bool _betaRead;

        /// <summary>
        /// The tag of a beta build ("beta.1"), or null for a public one. A beta is built with -p:BetaTag=beta.1 (steam_beta.py), which
        /// puts "0.61.0-beta.1" in the DLL's informational version; the numeric <see cref="Version"/> stays 0.61.0, so saves, the
        /// version compare and the network see the number alone. Read once, from the assembly.
        /// </summary>
        public static string BetaTag
        {
            get
            {
                if (!_betaRead)
                {
                    _betaRead = true;
                    try
                    {
                        object[] found = typeof(Changelog).Assembly.GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false);
                        string info = found.Length > 0 ? ((AssemblyInformationalVersionAttribute)found[0]).InformationalVersion : null;
                        _betaTag = BetaRules.TagOf(info);
                    }
                    catch (Exception)
                    {
                        // No tag: a public build.
                    }
                }
                return _betaTag;
            }
        }

        /// <summary>True in the beta copy of the mod (the unlisted Workshop item for testers).</summary>
        public static bool IsBeta => BetaTag != null;

        /// <summary>The version as the player and a bug report read it: "0.61.0-beta.1" in a beta, <see cref="Version"/> otherwise.</summary>
        public static string Shown => IsBeta ? Version + "-" + BetaTag : Version;

        /// <summary>Compares two versions number by number; a missing part counts as 0 (<see cref="VersionRules.Compare"/>, which is checked offline).</summary>
        public static int Compare(string a, string b)
        {
            return VersionRules.Compare(a, b);
        }

        /// <summary>The whole table as the guide prints it.</summary>
        public static string Page()
        {
            var text = new StringBuilder();
            foreach (Entry entry in All)
            {
                text.Append("# ").Append(entry.TitleKey.GetLocalization()).Append('\n');
                string day = ReleaseDates.Words(entry.Order, key => key.GetLocalization());
                if (day != null)
                {
                    text.Append(day).Append('\n');
                }
                text.Append(entry.TextKey.GetLocalization()).Append("\n\n");
            }
            return text.ToString();
        }
    }
}
