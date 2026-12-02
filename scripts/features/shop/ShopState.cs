using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace RPG2D.Features.Shop
{
    /// <summary>
    /// Owns mutable shop stock for one application session.
    /// Authored ShopDefinition values are defaults and are never modified.
    /// </summary>
    public sealed class ShopState
    {
        private readonly Dictionary<string, Dictionary<string, int>> _stockByShop =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _removedShopIds =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, HashSet<string>> _removedItemIdsByShop =
            new(StringComparer.OrdinalIgnoreCase);

        public event Action<string>? WarningRaised;

        public IReadOnlyDictionary<string, int> GetOrInitializeStock(ShopDefinition definition)
        {
            ValidateDefinition(definition);

            if (_removedShopIds.Contains(definition.Id))
            {
                return new ReadOnlyDictionary<string, int>(
                    new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
                );
            }

            if (!_stockByShop.TryGetValue(definition.Id, out Dictionary<string, int>? stockByItem))
            {
                stockByItem = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                _stockByShop.Add(definition.Id, stockByItem);
            }

            HashSet<string> currentItemIds = new(StringComparer.OrdinalIgnoreCase);
            foreach (ShopItemDefinition item in definition.Items)
            {
                currentItemIds.Add(item.ItemId);
            }

            HashSet<string> removedItemIds = GetOrCreateRemovedItemIds(definition.Id);
            foreach (string staleItemId in stockByItem.Keys
                .Where(itemId => !currentItemIds.Contains(itemId))
                .ToArray())
            {
                stockByItem.Remove(staleItemId);
                removedItemIds.Add(staleItemId);
                Warn($"Ignoring stale stock for removed item '{staleItemId}' in shop '{definition.Id}'.");
            }

            foreach (ShopItemDefinition item in definition.Items)
            {
                if (removedItemIds.Contains(item.ItemId))
                {
                    continue;
                }

                if (!stockByItem.TryGetValue(item.ItemId, out int currentStock))
                {
                    stockByItem.Add(item.ItemId, item.Stock);
                    continue;
                }

                if (currentStock < 0)
                {
                    throw new InvalidOperationException(
                        $"Shop '{definition.Id}' has negative runtime stock for '{item.ItemId}'."
                    );
                }

                if (currentStock > item.Stock)
                {
                    stockByItem[item.ItemId] = item.Stock;
                    Warn(
                        $"Clamped runtime stock for '{item.ItemId}' in shop '{definition.Id}' " +
                        $"from {currentStock} to authored maximum {item.Stock}."
                    );
                }
            }

            return new ReadOnlyDictionary<string, int>(
                new Dictionary<string, int>(stockByItem, StringComparer.OrdinalIgnoreCase)
            );
        }

        public int GetStock(ShopDefinition definition, string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                return 0;
            }

            IReadOnlyDictionary<string, int> stock = GetOrInitializeStock(definition);
            if (stock.TryGetValue(itemId, out int quantity))
            {
                return quantity;
            }

            Warn($"Item '{itemId}' is not part of the current definition for shop '{definition.Id}'.");
            return 0;
        }

        public void DecrementStock(ShopDefinition definition, string itemId, int quantity)
        {
            if (quantity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(quantity));
            }

            GetOrInitializeStock(definition);
            if (_removedShopIds.Contains(definition.Id))
            {
                throw new InvalidOperationException(
                    $"Shop '{definition.Id}' was removed from the current shop catalog."
                );
            }

            Dictionary<string, int> stockByItem = _stockByShop[definition.Id];
            if (!stockByItem.TryGetValue(itemId, out int currentStock))
            {
                throw new InvalidOperationException(
                    $"Item '{itemId}' is not part of shop '{definition.Id}'."
                );
            }

            if (currentStock < 0)
            {
                throw new InvalidOperationException(
                    $"Shop '{definition.Id}' has negative runtime stock for '{itemId}'."
                );
            }

            if (currentStock < quantity)
            {
                throw new InvalidOperationException(
                    $"Shop '{definition.Id}' does not have {quantity} units of '{itemId}' in stock."
                );
            }

            stockByItem[itemId] = currentStock - quantity;
        }

        /// <summary>
        /// Reconciles all known shops against the complete current definition set.
        /// Removed shop IDs are discarded and reported; pass the full catalog, not one shop.
        /// </summary>
        public void ReconcileDefinitions(IEnumerable<ShopDefinition> definitions)
        {
            ArgumentNullException.ThrowIfNull(definitions);
            List<ShopDefinition> currentDefinitions = definitions.ToList();
            HashSet<string> currentShopIds = new(StringComparer.OrdinalIgnoreCase);

            foreach (ShopDefinition definition in currentDefinitions)
            {
                ValidateDefinition(definition);
                if (!currentShopIds.Add(definition.Id))
                {
                    throw new ArgumentException(
                        "Current shop definitions must have unique, non-empty IDs.",
                        nameof(definitions)
                    );
                }
            }

            foreach (ShopDefinition definition in currentDefinitions)
            {
                _removedShopIds.Remove(definition.Id);
                if (_removedItemIdsByShop.TryGetValue(
                    definition.Id,
                    out HashSet<string>? removedItemIds
                ))
                {
                    foreach (ShopItemDefinition item in definition.Items)
                    {
                        removedItemIds.Remove(item.ItemId);
                    }

                    if (removedItemIds.Count == 0)
                    {
                        _removedItemIdsByShop.Remove(definition.Id);
                    }
                }
            }

            foreach (string staleShopId in _stockByShop.Keys
                .Where(shopId => !currentShopIds.Contains(shopId))
                .ToArray())
            {
                _stockByShop.Remove(staleShopId);
                _removedShopIds.Add(staleShopId);
                Warn($"Ignoring stale runtime stock for removed shop '{staleShopId}'.");
            }

            foreach (ShopDefinition definition in currentDefinitions)
            {
                GetOrInitializeStock(definition);
            }
        }

        public bool ContainsShop(string shopId)
        {
            return !string.IsNullOrWhiteSpace(shopId) && _stockByShop.ContainsKey(shopId);
        }

        private HashSet<string> GetOrCreateRemovedItemIds(string shopId)
        {
            if (!_removedItemIdsByShop.TryGetValue(
                shopId,
                out HashSet<string>? removedItemIds
            ))
            {
                removedItemIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                _removedItemIdsByShop.Add(shopId, removedItemIds);
            }

            return removedItemIds;
        }

        private static void ValidateDefinition(ShopDefinition definition)
        {
            ArgumentNullException.ThrowIfNull(definition);
            if (string.IsNullOrWhiteSpace(definition.Id) || definition.Items == null)
            {
                throw new ArgumentException(
                    "Shop definition requires an ID and item list.",
                    nameof(definition)
                );
            }

            HashSet<string> itemIds = new(StringComparer.OrdinalIgnoreCase);
            foreach (ShopItemDefinition item in definition.Items)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.ItemId) || item.Stock < 0)
                {
                    throw new InvalidOperationException(
                        $"Shop '{definition.Id}' contains an invalid stock definition."
                    );
                }

                if (!itemIds.Add(item.ItemId))
                {
                    throw new InvalidOperationException(
                        $"Shop '{definition.Id}' contains duplicate item ID '{item.ItemId}'."
                    );
                }
            }
        }

        private void Warn(string message)
        {
            WarningRaised?.Invoke(message);
        }
    }
}
