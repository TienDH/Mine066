using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShopBuyTorchButton : MonoBehaviour
{
    public int pricePerPack = 20;
    public int amountPerPack = 5;
    public Button buyButton;
    public TextMeshProUGUI priceText;

    void Start()
    {
        priceText.text = $"{pricePerPack}";
        buyButton.onClick.AddListener(Buy);
    }

    void Buy()
    {
        var wallet = PlayerWallet.Instance;
        if (!wallet) return;

        if (wallet.Gold >= pricePerPack)
        {
            wallet.AddGold(-pricePerPack);
            TorchInventory.Instance.Add(amountPerPack);
            // tuỳ chọn: hiệu ứng mua thành công
        }
        else
        {
            // tuỳ chọn: hiệu ứng không đủ tiền
            Debug.Log("Không đủ vàng!");
        }
    }
}
