using BaseLib.Config;

namespace CoopTrade.CoopTradeCode;

// Shown in the game's mod settings. In multiplayer only the host's values count.
public class TradeConfig : SimpleModConfig
{
    [ConfigSlider(0, 100, 5)]
    public static double GoldLossPercent { get; set; } = 20;

    [ConfigSlider(0, 100, 5)]
    public static double PotionGoldPrice { get; set; } = 20;

    [ConfigSlider(0, 100, 5)]
    public static double EnergyLossPercent { get; set; } = 50;

    // Relic swaps have to be of equal worth, see Trade.RelicValue.
    public static bool RelicRarityMatching { get; set; } = true;
}
