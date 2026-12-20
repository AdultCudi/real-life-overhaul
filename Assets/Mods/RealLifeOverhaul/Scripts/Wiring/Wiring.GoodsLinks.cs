using RealLifeOverhaul.Goods;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// The goods and the rivals' books (Core/RivalBooks): the passes that take a day's costs off a rival shop's day (suppliers,
        /// deliveries, spoilage) wait until what the shop earned with the goods is in it.
        /// </summary>
        internal static class GoodsLinks
        {
            internal static void Connect()
            {
                RivalBooks.Owed = () => GoodsDirector.Owes;
            }

            internal static void Disconnect()
            {
                RivalBooks.Owed = null;
            }
        }
    }
}
