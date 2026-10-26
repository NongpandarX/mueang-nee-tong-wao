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
    public bool QuestComplete { get { return PapayaInBag >= 1; } }

    public PapayaShopState() { Reset(); }

    public void Reset()
    {
        Cash = StartingCash;
        PapayaInBag = 0;
        Stock = StartingStock;
        completedTransactions.Clear();
    }

    public ShopPurchaseResult TryPurchase(int quantity, string transactionId)
    {
        if (string.IsNullOrWhiteSpace(transactionId)) return ShopPurchaseResult.InvalidTransaction;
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
    InvalidQuantity,
    NotEnoughMoney,
    OutOfStock
}
