using System.Collections.Generic;

/// <summary>Pure C# money, stock, inventory, quest, and idempotent checkout state.</summary>
public sealed class PapayaShopState
{
    public const int StartingCash = 50;
    public const int PapayaPrice = 20;
    public const int StartingStock = 5;

    private readonly HashSet<string> completedTransactions = new HashSet<string>();

    public int Cash { get; private set; }
    public int PapayaInBag { get; private set; }
    public int Stock { get; private set; }
    public bool QuestAccepted { get; private set; }
    public bool QuestComplete { get; private set; }
    public bool ReadyToTurnIn { get { return QuestAccepted && !QuestComplete && PapayaInBag >= 1; } }

    public bool AcceptQuest()
    {
        if (QuestAccepted || QuestComplete) return false;
        QuestAccepted = true;
        return true;
    }

    public bool TurnInQuest()
    {
        if (!ReadyToTurnIn) return false;
        PapayaInBag--;
        QuestComplete = true;
        return true;
    }

    public PapayaShopState() { Reset(); }

    public void Reset()
    {
        QuestAccepted = false;
        QuestComplete = false;
        Cash = StartingCash;
        PapayaInBag = 0;
        Stock = StartingStock;
        completedTransactions.Clear();
    }

    public void GrantIngredientMoney() => Cash += PapayaPrice;

    public bool TryExchangeIngredientForMeal(int mealPrice)
    {
        if (!ReadyToTurnIn || mealPrice < 0 || Cash < mealPrice) return false;
        if (!TurnInQuest()) return false;
        Cash -= mealPrice;
        return true;
    }

    public ShopPurchaseResult TryPurchase(int quantity, string transactionId)
    {
        if (string.IsNullOrWhiteSpace(transactionId)) return ShopPurchaseResult.InvalidTransaction;
        if (!QuestAccepted) return ShopPurchaseResult.QuestNotAccepted;
        if (completedTransactions.Contains(transactionId)) return ShopPurchaseResult.Duplicate;
        if (quantity <= 0) return ShopPurchaseResult.InvalidQuantity;
        if (quantity > Stock) return ShopPurchaseResult.OutOfStock;
        long total = (long)quantity * PapayaPrice;
        if (total > Cash) return ShopPurchaseResult.NotEnoughMoney;

        // Record only successful checkouts so the same request cannot charge twice.
        completedTransactions.Add(transactionId);
        Cash -= (int)total;
        PapayaInBag += quantity;
        Stock -= quantity;
        return ShopPurchaseResult.Success;
    }
}

public enum ShopPurchaseResult
{
    Success,
    Duplicate,
    InvalidTransaction,
    QuestNotAccepted,
    InvalidQuantity,
    NotEnoughMoney,
    OutOfStock
}
