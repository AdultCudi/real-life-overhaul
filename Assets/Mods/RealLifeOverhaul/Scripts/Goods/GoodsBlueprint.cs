using System;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace RealLifeOverhaul.Goods
{
    /// <summary>
    /// The goods in a blueprint's file (docs/features/goods.md), game-free so the offline checks read files of the game's own
    /// shape. A layout says for each shelf what it is set to and for each sign what it shows, and the game puts those names into
    /// a shop without asking whether it has such an item: in a game without the goods an installation firm takes its money, trips
    /// over the name, and comes back for more the next day. So a blueprint that is saved names the game's own good each good
    /// stands in for, and keeps the good's name beside it in a field of the piece that the game carries into the shop and shows
    /// on no shelf or sign (<see cref="Mark"/>). Where the goods trade, the piece is set to its good again from that
    /// (<see cref="Back"/>); everywhere else the blueprint is a blueprint of the game's.
    /// </summary>
    public static class GoodsBlueprint
    {
        public const string Mark = "worldSpaceTextValue";   // a piece's own text: the game writes and reads it for every piece and shows it on a job board alone

        /// <summary>
        /// A layout's file without a good's name where the game would trip over it, everything else of it as it was; null when
        /// there is nothing to change, so a blueprint without goods is not written again. A name kept beside a shelf that was set
        /// to something else since goes. A good put down as furniture stays: the game takes out a piece it does not know itself.
        /// </summary>
        public static string Clean(string json)
        {
            if (string.IsNullOrEmpty(json) || json.IndexOf(GoodsCatalogue.Prefix, StringComparison.Ordinal) < 0)
            {
                return null;
            }
            JObject layout;
            using (var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None })   // a name that looks like a date stays as it is written
            {
                layout = JObject.Load(reader);
            }
            bool changed = false;
            var items = layout["Items"] as JArray;
            for (int i = 0; items != null && i < items.Count; i++)
            {
                changed |= items[i] is JObject piece && Clean(piece);
            }
            return changed ? layout.ToString(Formatting.Indented) : null;
        }

        private static bool Clean(JObject piece)
        {
            var stock = (piece["playerItemPurchaserSettings"] as JObject)?["itemName"] as JValue;
            var shown = piece["linkedItemName"] as JValue;   // a sign's alone
            GoodDef onSign = GoodsCatalogue.Of(Text(shown)), onShelf = GoodsCatalogue.Of(Text(stock));
            string mark = Text(piece[Mark] as JValue);
            if (onSign == null && onShelf == null)
            {
                GoodDef was = GoodsCatalogue.Of(mark);
                if (was == null || Text(shown) == GoodsCatalogue.StandIn(was) || Text(stock) == GoodsCatalogue.StandIn(was))
                {
                    return false;
                }
                piece[Mark] = string.Empty;
                return true;
            }
            if (onSign != null)
            {
                shown.Value = GoodsCatalogue.StandIn(onSign);
            }
            if (onShelf != null)
            {
                stock.Value = GoodsCatalogue.StandIn(onShelf);
            }
            if (string.IsNullOrEmpty(mark) || GoodsCatalogue.Is(mark))
            {
                piece[Mark] = (onSign ?? onShelf).Item;
            }
            return true;
        }

        private static string Text(JValue value)
        {
            return value != null ? value.Value as string : null;
        }

        /// <summary>
        /// What a piece that a blueprint put into a shop is set to where the goods trade: the good kept beside it, as long as the
        /// piece still names the good's stand-in and holds none of it. Null for a piece with no good beside it, and for one that
        /// was set to something else or stocked since.
        /// </summary>
        public static string Back(string mark, string named, int held)
        {
            GoodDef good = GoodsCatalogue.Of(mark);
            return good != null && held <= 0 && named == GoodsCatalogue.StandIn(good) ? good.Item : null;
        }
    }
}
