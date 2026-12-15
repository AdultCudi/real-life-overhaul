# Real company names

## In a sentence

An option that tells the mod's made up companies by names the player writes in a text file on their own computer: the stock market's companies and tickers, the tech firms and their clients, the tycoons' holding companies, investors, cleaning firms, studios, dealers, professional firms and the places the mod stands. Only words on the screen change. The mod ships no real company name anywhere, in code, texts, docs or tests: the player's file is the only source of one.

## Where the code is

- `Scripts/Core/RealNamesRules.cs`: game-free. `RealNamesRules` reads the file and writes the one the options page makes. `RealNamesBook` holds the maps and answers `Shown`, `ShownTicker` and `Text`.
- `Scripts/Core/RealNamesGame.cs`: the one place that touches the disc (`persistentDataPath/RealLifeOverhaul/RealNames/RealNames.txt`), Explorer and the notices.
- `Scripts/Wiring/RealNamesTables.cs`: game-free. Reads every table of company names of the mod's features into the book, once. The offline checks run this very registration.
- `Scripts/Wiring/Wiring.RealNamesLinks.cs`: adds the two tables that need the game's side (the tech towers and the rival builders) and registers. The mod's start (`RealLifeOverhaulMod`) and each load call it, so the options page can make the file in the main menu too.
- The sinks, where a text on its way to the screen is told: `Core/GameUi/InfoBox.Parts.cs`, `UiClone.cs`, `DataTable.cs`, `Ui/UiView.Slots.cs`, `Outlook/OutlookKit.cs`, `Planner/PlannerTable.cs` and `PlannerWeek.cs`, `Tech/Sites/SiteProps.cs` (lettering on a wall), `Careers/DeskGame.cs` (`Label`: every title and line on the game's work panel, so a desk session's panel reads as its card does) and `Core/GameUi/WorldPanel.cs` (the mod's own panels), `Core/GameConfirm.cs` (every question box of the mod: `Told` on the heading and body, from keys and from data, before the box measures them), `Social/Flare/FlareKit.cs` (the old Flare's setter and measure, and a company author's name in `FlareApp.Shown.cs`), `Core/MapPlaces.Names.cs` and `MapPlaces.cs` (a marker's plate, the destination and the card's fallback; the plates are written again when the book's stamp moves), and the mod's notices through a handler first on the game's notification event (`RealNamesGame.Hook`; the notice that quotes a refused line is left as the player wrote it). Buildings: `SpecialNameBook.NameAt` and `SpecialBuildings.TenantsOf` tell the names the card, plates, map list and signs read.
- Checks: `RealLifeOverhaul.Build/EconomyCheck/RealNamesChecks.cs`, run in the default pass and by `--real-names`.

## How it works

The mod writes every company's name as it always did: in every model, save, key, seed and in what Going Public shares. A name is told only when a text is built for the screen. `RealNamesBook.Text(line)` replaces every whole-word occurrence of a name or ticker of the mod in the line, the longest first, from a map made from the file. Nothing a save or the network carries is mapped, so a save loads the same whatever the file says, the same market runs on every machine, and a guest who has no file sees the original names.

- `Text` keeps the told form of the last 512 lines of up to 160 characters (a table scrolled in view binds the same names again and again), cleared whenever the names change, so a bound row allocates nothing. The notice that names a refused line quotes it with `<`, `>`, `{`, `}` and control characters written as `?`.
- Off, `Text` is one flag test and no file is read. The map is made when the option is on and the file gives a name.
- The file has three parts. `[Tech]` and `[Listed]` give one name a line, the largest company first (by revenue, then id). `[Listed]` skips the tech firms `[Tech]` named. `[Names]` gives `Original = New name | TICKER` pairs and beats the lists. A line before any part counts as `[Names]`.
- A line is left out, and counted, when its name is empty, longer than 40 characters, holds `<`, `>`, `{`, `}`, `|` or a control character, is already another company's name, is or holds the original name of any company or ticker of the mod (so telling a name twice changes nothing), or its ticker is not 1 to 6 letters, digits or dots, or is taken. A pair whose left side is no company counts as unknown, and a list line beyond the companies there are is extra.
- Limits: 128 KB and 2,000 lines are read, the rest is ignored and said once.
- The button "Your company names file" makes the folder and, when there is none, the file: a note, the three parts, and `[Names]` with every original name by group, largest first, and nothing on the right. It never overwrites a file. A made file read back gives nothing taken and nothing left out.
- The file is read when the game starts, at each load (behind the loading screen, in `RealNamesLinks.Connect`), when the option is switched on and on the button "Read the names file again". It is never polled or watched.
- A change calls `RealNamesBook.Changed`, which has the special buildings' card, plates and search list written again. Pages open already are told when they are rebuilt (reopen them). Lettering made on a wall changes at the next load.

## What it does not change

- The game's own companies, people's names, the player's own company.
- Anything saved, keyed, seeded, compared or shared. A notice's saved copy in the game's own list keeps the words it showed. A text the game keeps in a phone thread (a contact's organisation in a networking text) is written with the mod's own name, so a save never holds a name from the player's file.
- Names the game writes itself: the cards of the mod's Uptown shops (their registration keeps the original name), its bank statement lines and the game's own dialogue boxes (the mod's question boxes are told).

## Going Public

Nothing is sent, saved or changed for another player. The maps are local to a machine, made from the player's own file, and only text that is built for this machine's screen is mapped.

## Per frame cost

None. Nothing here has an `Update`. A text is told once as it is built.

## Test paths

- Options, Tests, "Try sample company names": made up sample names are put in memory for the session. A second press takes them away. The file is never written.
- Developer diagnostics: one log line a read (`Real names: ... names taken ... lines left out`) and one for each of the first five lines left out.

## Texts

`reallife_real_names_*` in `Locales`: the option, the two buttons, the notices, the reasons a line is left out, the file's note and its headings, the group names, and the Guide page `reallife_guide_real_names` with its about line.
