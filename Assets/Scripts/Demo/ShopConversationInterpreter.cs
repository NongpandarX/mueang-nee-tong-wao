using System;
using System.Globalization;
using System.Text.RegularExpressions;

/// <summary>Pure C# rule-based Thai/Isan shop dialogue with pending turn context.</summary>
public sealed class ShopConversationInterpreter
{
    private bool awaitingItem;
    private bool awaitingQuantity;

    public bool HasPendingOrder { get { return awaitingItem || awaitingQuantity; } }

    public void Reset()
    {
        awaitingItem = false;
        awaitingQuantity = false;
    }

    /// <summary>Interpret one utterance and apply a validated checkout to the supplied state.</summary>
    public string Process(string rawText, PapayaShopState shop)
    {
        if (shop == null) throw new ArgumentNullException("shop");
        string text = Normalize(rawText);
        if (text.Length == 0)
            return "พี่บัวฟังไม่ชัดจ้ะ ลองพูดใหม่อีกครั้งนะ";

        if (Has(text, "ยกเลิก", "ไม่เอาแล้ว", "ไม่เอา", "พอแล้ว", "ช่างมัน", "เลิกก่อน"))
        {
            Reset();
            return "ยกเลิกรายการให้แล้วจ้ะ ไม่ได้หักเงินนะ";
        }
        if (Has(text, "ราคา", "เท่าไหร่", "เท่าไร", "กี่บาท", "บาทละ", "คิดเงินเท่า"))
            return "มะละกอลูกละ " + PapayaShopState.PapayaPrice + " บาทจ้ะ";

        bool saysBuy = Has(text, "ซื้อ", "ขอ", "เอา", "อยากได้", "รับ");
        bool saysPapaya = Has(text, "มะละกอ", "บักหุ่ง", "บักฮุ่ง", "หมากหุ่ง");
        int quantity;
        bool hasQuantity = TryReadQuantity(text, out quantity);

        if (saysPapaya && (saysBuy || awaitingItem || awaitingQuantity))
        {
            awaitingItem = false;
            awaitingQuantity = true;
        }
        else if (saysBuy && !saysPapaya && !awaitingQuantity)
        {
            awaitingItem = true;
            return "อยากซื้ออะไรจ๊ะ? ร้านพี่บัวมีมะละกอนะ";
        }
        else if (!awaitingItem && !awaitingQuantity && saysPapaya)
        {
            awaitingQuantity = true;
        }
        else if (!awaitingItem && !awaitingQuantity)
        {
            return "พี่บัวฟังไม่เข้าใจจ้ะ ลองบอกว่าจะซื้ออะไร หรือถามราคาก็ได้นะ";
        }

        if (!hasQuantity)
            return awaitingItem
                ? "อยากซื้ออะไรจ๊ะ? ร้านพี่บัวมีมะละกอนะ"
                : "เอาจักลูกจ๊ะ? บอกจำนวนเป็นลูกได้เลย";

        if (awaitingItem && !saysPapaya)
            return "จะซื้อผลไม้อะไรจ๊ะ? ตอนนี้ร้านมีมะละกอนะ";
        if (!awaitingQuantity)
        {
            if (saysPapaya) awaitingQuantity = true;
            else return "จะซื้ออะไรจ๊ะ? ร้านพี่บัวมีมะละกอนะ";
        }

        if (quantity <= 0)
        {
            Reset();
            return "จำนวนต้องมากกว่าศูนย์นะจ๊ะ ลองบอกจำนวนใหม่";
        }

        ShopPurchaseResult result = shop.TryPurchase(quantity, Guid.NewGuid().ToString("N"));
        Reset();
        switch (result)
        {
            case ShopPurchaseResult.Success:
                return "ซื้อบักหุ่ง " + quantity + " ลูกเรียบร้อยจ้ะ จ่าย " +
                    (quantity * PapayaShopState.PapayaPrice) + " บาท" +
                    (shop.ReadyToTurnIn ? " นำไปส่งให้ผู้มอบภารกิจได้เลย" : "");
            case ShopPurchaseResult.QuestNotAccepted:
                return "ไปรับภารกิจกับผู้มอบภารกิจก่อนนะจ๊ะ";
            case ShopPurchaseResult.NotEnoughMoney:
                return "เงินไม่พอจ้ะ มี " + shop.Cash + " บาท ซื้อได้ไม่เกิน " +
                    (shop.Cash / PapayaShopState.PapayaPrice) + " ลูก";
            case ShopPurchaseResult.OutOfStock:
                return "มะละกอมีไม่พอจ้ะ ตอนนี้เหลือ " + shop.Stock + " ลูก";
            case ShopPurchaseResult.InvalidQuantity:
                return "จำนวนต้องมากกว่าศูนย์นะจ๊ะ ลองบอกจำนวนใหม่";
            default:
                return "ทำรายการไม่สำเร็จ ลองพูดใหม่อีกครั้งนะจ๊ะ";
        }
    }

    private static string Normalize(string input)
    {
        if (String.IsNullOrWhiteSpace(input)) return String.Empty;
        return Regex.Replace(input.Trim().ToLowerInvariant(), @"[\s\p{P}\p{S}]+", "");
    }

    private static bool Has(string text, params string[] words)
    {
        for (int i = 0; i < words.Length; i++)
            if (text.IndexOf(words[i], StringComparison.Ordinal) >= 0) return true;
        return false;
    }

    private static bool TryReadQuantity(string text, out int quantity)
    {
        Match digits = Regex.Match(text, @"\d+");
        if (digits.Success && Int32.TryParse(digits.Value, NumberStyles.None,
                CultureInfo.InvariantCulture, out quantity)) return true;

        string[] tens = { "เก้าสิบ", "แปดสิบ", "เจ็ดสิบ", "หกสิบ", "ห้าสิบ", "สี่สิบ", "สามสิบ", "ยี่สิบ" };
        int[] tenValues = { 90, 80, 70, 60, 50, 40, 30, 20 };
        for (int i = 0; i < tens.Length; i++)
        {
            int at = text.IndexOf(tens[i], StringComparison.Ordinal);
            if (at >= 0)
            {
                string suffix = text.Substring(at + tens[i].Length);
                int ones;
                quantity = tenValues[i] + (TryReadOnes(suffix, out ones) ? ones : 0);
                return true;
            }
        }

        // Handle common hundreds such as "หนึ่งร้อย"; quantities above shop limits
        // still receive the appropriate stock/funds validation response.
        int hundredAt = text.IndexOf("ร้อย", StringComparison.Ordinal);
        if (hundredAt >= 0)
        {
            string prefix = text.Substring(0, hundredAt);
            int hundreds = 1;
            if (!TryReadOnes(prefix, out hundreds)) hundreds = 1;
            int remainder;
            string suffix = text.Substring(hundredAt + "ร้อย".Length);
            quantity = hundreds * 100 + (TryReadThaiTensOrOnes(suffix, out remainder) ? remainder : 0);
            return true;
        }

        if (text.Contains("สิบ"))
        {
            int tensPrefix = text.IndexOf("สิบ", StringComparison.Ordinal);
            int multiplier = 1;
            TryReadOnes(text.Substring(0, tensPrefix), out multiplier);
            int ones;
            quantity = multiplier * 10 + (TryReadOnes(text.Substring(tensPrefix + "สิบ".Length), out ones) ? ones : 0);
            return true;
        }

        return TryReadOnes(text, out quantity);
    }

    private static bool TryReadThaiTensOrOnes(string text, out int quantity)
    {
        string[] tens = { "เก้าสิบ", "แปดสิบ", "เจ็ดสิบ", "หกสิบ", "ห้าสิบ", "สี่สิบ", "สามสิบ", "ยี่สิบ" };
        int[] values = { 90, 80, 70, 60, 50, 40, 30, 20 };
        for (int i = 0; i < tens.Length; i++)
            if (text.Contains(tens[i])) { quantity = values[i]; return true; }
        if (text.Contains("สิบ")) { quantity = 10; return true; }
        return TryReadOnes(text, out quantity);
    }

    private static bool TryReadOnes(string text, out int number)
    {
        string[] names = { "ศูนย์", "หนึ่ง", "นึง", "นึน", "เอ็ด", "สอง", "ยี่", "สาม", "สี่", "ห้า", "หก", "เจ็ด", "แปด", "เก้า" };
        int[] values = { 0, 1, 1, 1, 1, 2, 2, 3, 4, 5, 6, 7, 8, 9 };
        for (int i = 0; i < names.Length; i++)
        {
            if (text.IndexOf(names[i], StringComparison.Ordinal) >= 0)
            {
                number = values[i];
                return true;
            }
        }
        number = 0;
        return false;
    }
}
