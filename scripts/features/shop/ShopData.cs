using System;
using System.Collections.Generic;
using RPG2D.Features.PlayerData;
using PlayerDataState = RPG2D.Features.PlayerData.PlayerData;

namespace RPG2D.Features.Shop
{
    public enum ShopMode
    {
        Buying,
        Selling
    }

    public enum ShopDataOutcome
    {
        None,
        LeaveRequested
    }

    public enum ShopFeedbackKind
    {
        None,
        Error,
        ItemNotAccepted,
        PurchaseSucceeded,
        SaleSucceeded,
        CurrencyAdded,
        CurrencyAddFailed,
        CurrencySpent,
        CurrencySpendFailed
    }

    public sealed class ShopFeedback
    {
        public ShopFeedback(
            ShopFeedbackKind kind,
            string message = "",
            string itemName = "",
            int quantity = 0,
            long amount = 0
        )
        {
            Kind = kind;
            Message = message;
            ItemName = itemName;
            Quantity = quantity;
            Amount = amount;
        }

        public ShopFeedbackKind Kind { get; }
        public string Message { get; }
        public string ItemName { get; }
        public int Quantity { get; }
        public long Amount { get; }

        public static ShopFeedback None => new(ShopFeedbackKind.None);
    }

    public sealed class ShopItemOption
    {
        public ShopItemOption(
            string itemId,
            Item? item,
            int unitPrice,
            int stock,
            int ownedQuantity,
            bool isAvailable
        )
        {
            ItemId = itemId;
            Item = item;
            UnitPrice = unitPrice;
            Stock = stock;
            OwnedQuantity = ownedQuantity;
            IsAvailable = isAvailable;
        }

        public string ItemId { get; }
        public Item? Item { get; }
        public int UnitPrice { get; }
        public int Stock { get; }
        public int OwnedQuantity { get; }
        public bool IsAvailable { get; }
    }

    public sealed class ShopData
    {
        private const int DebugCurrencyAmount = 1000;

        private readonly ShopDefinition _shop;
        private readonly PlayerDataState _playerData;
        private readonly ItemDatabase _itemDatabase;
        private readonly ShopState _shopState;

        private readonly ShopMode _mode;
        private int _selectedIndex;
        private int _selectedQuantity = 1;
        private ShopFeedback _feedback = ShopFeedback.None;

        public ShopData(
            ShopDefinition shop,
            PlayerDataState playerData,
            ItemDatabase itemDatabase,
            ShopState shopState,
            ShopMode mode = ShopMode.Buying
        )
        {
            _shop = shop ?? throw new ArgumentNullException(nameof(shop));
            _playerData = playerData ?? throw new ArgumentNullException(nameof(playerData));
            _itemDatabase = itemDatabase ?? throw new ArgumentNullException(nameof(itemDatabase));
            _shopState = shopState ?? throw new ArgumentNullException(nameof(shopState));
            _shopState.GetOrInitializeStock(_shop);

            if (!Enum.IsDefined(mode))
            {
                throw new ArgumentOutOfRangeException(nameof(mode));
            }

            _mode = mode;
        }

        public string ShopName => _shop.Name;
        public ShopMode Mode => _mode;
        public IReadOnlyList<ShopItemOption> Items => BuildItems().AsReadOnly();
        public int SelectedIndex => _selectedIndex;
        public int SelectedQuantity => _selectedQuantity;
        public int Currency => _playerData.Currency;
        public ShopFeedback Feedback => _feedback;

        public void MoveSelection(int direction)
        {
            int optionCount = BuildItems().Count + 1;
            if (optionCount <= 0 || direction == 0)
            {
                return;
            }

            int nextIndex = _selectedIndex + direction;
            _selectedIndex = ((nextIndex % optionCount) + optionCount) % optionCount;
            _selectedQuantity = 1;
            _feedback = ShopFeedback.None;
        }

        public void SelectItem(int index)
        {
            int itemCount = BuildItems().Count;
            if (index < 0 || index > itemCount)
            {
                return;
            }

            _selectedIndex = index;
            _selectedQuantity = 1;
            _feedback = ShopFeedback.None;
        }

        public void ChangeQuantity(int direction)
        {
            List<ShopItemOption> items = BuildItems();
            if (direction == 0 || _selectedIndex < 0 || _selectedIndex >= items.Count)
            {
                return;
            }

            ShopItemOption option = items[_selectedIndex];
            if (!option.IsAvailable)
            {
                return;
            }

            int maximumQuantity = _mode == ShopMode.Buying
                ? option.Stock
                : option.OwnedQuantity;
            long nextQuantity = (long)_selectedQuantity + direction;

            if (nextQuantity < 1 || nextQuantity > maximumQuantity)
            {
                return;
            }

            _selectedQuantity = (int)nextQuantity;
            _feedback = ShopFeedback.None;
        }

        public ShopDataOutcome ConfirmSelection()
        {
            List<ShopItemOption> items = BuildItems();
            if (_selectedIndex == items.Count)
            {
                return ShopDataOutcome.LeaveRequested;
            }

            if (_selectedIndex < 0 || _selectedIndex >= items.Count)
            {
                return ShopDataOutcome.None;
            }

            if (_mode == ShopMode.Buying)
            {
                ConfirmPurchase();
            }
            else
            {
                ConfirmSale(items[_selectedIndex]);
            }

            return ShopDataOutcome.None;
        }

        public void AdjustCurrency(bool increase)
        {
            if (increase)
            {
                _feedback = _playerData.TryAddCurrency(DebugCurrencyAmount)
                    ? new ShopFeedback(
                        ShopFeedbackKind.CurrencyAdded,
                        amount: DebugCurrencyAmount
                    )
                    : new ShopFeedback(ShopFeedbackKind.CurrencyAddFailed);
                return;
            }

            _feedback = _playerData.TrySpendCurrency(DebugCurrencyAmount)
                ? new ShopFeedback(
                    ShopFeedbackKind.CurrencySpent,
                    amount: DebugCurrencyAmount
                )
                : new ShopFeedback(
                    ShopFeedbackKind.CurrencySpendFailed,
                    amount: DebugCurrencyAmount
                );
        }

        private List<ShopItemOption> BuildItems()
        {
            return _mode == ShopMode.Buying
                ? BuildPurchaseItems()
                : BuildOwnedItems();
        }

        private List<ShopItemOption> BuildPurchaseItems()
        {
            List<ShopItemOption> items = new();
            IReadOnlyDictionary<string, int> runtimeStock = _shopState.GetOrInitializeStock(_shop);

            foreach (ShopItemDefinition shopItem in _shop.Items)
            {
                bool hasItem = _itemDatabase.TryGetItem(shopItem.ItemId, out Item item);
                items.Add(
                    new ShopItemOption(
                        shopItem.ItemId,
                        hasItem ? item : null,
                        shopItem.Price,
                        runtimeStock.TryGetValue(shopItem.ItemId, out int stock) ? stock : 0,
                        0,
                        hasItem
                    )
                );
            }

            return items;
        }

        private List<ShopItemOption> BuildOwnedItems()
        {
            List<ShopItemOption> items = new();
            Dictionary<string, int> optionIndexes = new(StringComparer.OrdinalIgnoreCase);

            foreach (PlayerItemStack stack in _playerData.Inventory)
            {
                if (optionIndexes.TryGetValue(stack.ItemId, out int existingIndex))
                {
                    ShopItemOption existingOption = items[existingIndex];
                    items[existingIndex] = new ShopItemOption(
                        existingOption.ItemId,
                        existingOption.Item,
                        existingOption.UnitPrice,
                        existingOption.Stock,
                        existingOption.OwnedQuantity + stack.Quantity,
                        existingOption.IsAvailable
                    );
                    continue;
                }

                int buybackPrice = _shop.TryGetBuybackPrice(stack.ItemId, out int configuredPrice)
                    ? configuredPrice
                    : 0;

                optionIndexes.Add(stack.ItemId, items.Count);
                items.Add(
                    new ShopItemOption(
                        stack.ItemId,
                        stack.Item,
                        buybackPrice,
                        0,
                        stack.Quantity,
                        buybackPrice > 0
                    )
                );
            }

            return items;
        }

        private void ConfirmPurchase()
        {
            ShopItemDefinition shopItem = _shop.Items[_selectedIndex];
            if (!_itemDatabase.TryGetItem(shopItem.ItemId, out Item item))
            {
                _feedback = new ShopFeedback(
                    ShopFeedbackKind.Error,
                    "Không tìm thấy dữ liệu vật phẩm."
                );
                return;
            }

            int availableStock = _shopState.GetStock(_shop, shopItem.ItemId);
            if (availableStock < _selectedQuantity)
            {
                _feedback = new ShopFeedback(
                    ShopFeedbackKind.Error,
                    "Số lượng hàng trong cửa hàng không đủ."
                );
                return;
            }

            int purchasedQuantity = _selectedQuantity;
            if (!_playerData.TryPurchaseItem(
                item,
                shopItem.Price,
                purchasedQuantity,
                out string failureReason
            ))
            {
                _feedback = new ShopFeedback(ShopFeedbackKind.Error, failureReason);
                return;
            }

            _shopState.DecrementStock(_shop, shopItem.ItemId, purchasedQuantity);
            int remainingStock = _shopState.GetStock(_shop, shopItem.ItemId);
            if (remainingStock > 0)
            {
                _selectedQuantity = Math.Min(_selectedQuantity, remainingStock);
            }

            _feedback = new ShopFeedback(
                ShopFeedbackKind.PurchaseSucceeded,
                itemName: item.Name,
                quantity: purchasedQuantity
            );
        }

        private void ConfirmSale(ShopItemOption option)
        {
            if (!option.IsAvailable)
            {
                _feedback = new ShopFeedback(ShopFeedbackKind.ItemNotAccepted);
                return;
            }

            int quantity = _selectedQuantity;
            long totalRevenue = (long)option.UnitPrice * quantity;
            string soldItemId = option.ItemId;
            string soldItemName = option.Item?.Name ?? option.ItemId;

            if (!_playerData.TrySellItem(
                soldItemId,
                option.UnitPrice,
                quantity,
                out string failureReason
            ))
            {
                _feedback = new ShopFeedback(ShopFeedbackKind.Error, failureReason);
                return;
            }

            _feedback = new ShopFeedback(
                ShopFeedbackKind.SaleSucceeded,
                itemName: soldItemName,
                quantity: quantity,
                amount: totalRevenue
            );

            List<ShopItemOption> updatedItems = BuildOwnedItems();
            int preferredIndex = updatedItems.FindIndex(
                item => string.Equals(
                    item.ItemId,
                    soldItemId,
                    StringComparison.OrdinalIgnoreCase
                )
            );
            _selectedIndex = preferredIndex >= 0
                ? preferredIndex
                : Math.Min(_selectedIndex, updatedItems.Count);
            _selectedQuantity = 1;
        }
    }
}
