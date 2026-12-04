using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GoRogue.DiceNotation;

namespace CrablikeRemix.GameObjects
{
    public class Shop
    {
        public float SellRate;
        public Dictionary<string, float> PriceIndex;
        public Shop(Entity entity)
        {
            PriceIndex = new Dictionary<string, float>();

            foreach (var item in entity.Inventory)
            {
                var priceRate = Dice.Roll("80+1d40") / 100.0f;

                if (entity.Name == "remora merchant")
                {
                    // Remora have higher prices
                    priceRate *= 2.5f;
                }
                else if (entity.Name == "snailfish merchant")
                {
                    // Snailfish have even higher prices
                    priceRate *= 3.5f;
                }
                PriceIndex[item.ID] = priceRate;
            }

            SellRate = Dice.Roll("30+1d40") / 100.0f;
        }

        public Shop(ShopData shopData)
        {
            SellRate = shopData.SellRate;

            PriceIndex = new Dictionary<string, float>();
            foreach (var price in shopData.PriceIndex)
            {
                PriceIndex[price.ID] = price.PriceRate;
            }
        }
    }
}
