using System;
using System.Collections.Generic;
using RPG2D.Features.PlayerData;
using RPG2D.Features.Shop;
using Xunit;

namespace RPG2D.Tests
{
    public sealed class ShopDataTests
    {
        private static ItemDatabase CreateItemDatabase()
        {
            const string json = """
                {
                  "schemaVersion": 1,
                  "items": [
                    {
                      "id": "item_a",
                      "type": "Consumable",
                      "name": "Đồ A",
                      "description": "Vật phẩm A.",
                      "stackable": true,
                      "maxStackSize": 20
                    },
                    {
                      "id": "health_potion",
                      "type": "Consumable",
                      "name": "Bình máu",
                      "description": "Hồi máu.",
                      "stackable": true,
                      "maxStackSize": 2
                    },
                    {
                      "id": "ancient_key",
                      "type": "Quest",
                      "name": "Chìa khóa cổ",
                      "description": "Vật phẩm nhiệm vụ.",
                      "stackable": false,
                      "maxStackSize": 1
                    }
                  ]
                }
                """;

            return ItemDatabase.FromJson(json);
        }

        private static ShopDefinition CreateShop()
        {
            const string json = """
                {
                  "id": "test_shop",
                  "name": "Cửa hàng thử nghiệm",
                  "items": [
                    {
                      "itemId": "item_a",
                      "price": 100,
                      "stock": 5
                    }
                  ],
                  "buybackPrices": [
                    {
                      "itemId": "health_potion",
                      "price": 40
                    }
                  ]
                }
                """;

            return ShopDatabase.FromJson(json);
        }

        [Fact]
        public void ConfirmSelection_WhenPurchaseSucceeds_UpdatesPlayerDataAndStock()
        {
            ItemDatabase itemDatabase = CreateItemDatabase();
            PlayerData playerData = new(500);
            ShopDefinition shop = CreateShop();
            ShopData shopData = new(shop, playerData, itemDatabase, new ShopState());

            shopData.ChangeQuantity(1);
            ShopDataOutcome outcome = shopData.ConfirmSelection();

            Assert.Equal(ShopDataOutcome.None, outcome);
            Assert.Equal(300, playerData.Currency);
            Assert.Equal(2, playerData.GetItemQuantity("item_a"));
            Assert.Equal(3, shopData.Items[0].Stock);
            Assert.Equal(5, shop.Items[0].Stock);
            Assert.Equal(ShopFeedbackKind.PurchaseSucceeded, shopData.Feedback.Kind);
        }

        [Fact]
        public void Items_WhenSelling_GroupsInventoryStacksByItemId()
        {
            ItemDatabase itemDatabase = CreateItemDatabase();
            Item potion = GetItem(itemDatabase, "health_potion");
            PlayerData playerData = new();
            Assert.True(playerData.TryAddItem(potion, 3));

            ShopData shopData = new(CreateShop(), playerData, itemDatabase, new ShopState(), ShopMode.Selling);
            Assert.Equal(ShopMode.Selling, shopData.Mode);


            Assert.Single(shopData.Items);
            Assert.Equal("health_potion", shopData.Items[0].ItemId);
            Assert.Equal(3, shopData.Items[0].OwnedQuantity);
            Assert.True(shopData.Items[0].IsAvailable);
        }

        [Fact]
        public void ConfirmSelection_WhenSaleSucceeds_RemovesSelectedQuantityAndAddsCurrency()
        {
            ItemDatabase itemDatabase = CreateItemDatabase();
            Item potion = GetItem(itemDatabase, "health_potion");
            PlayerData playerData = new();
            Assert.True(playerData.TryAddItem(potion, 3));

            ShopData shopData = new(CreateShop(), playerData, itemDatabase, new ShopState(), ShopMode.Selling);

            shopData.ChangeQuantity(1);
            ShopDataOutcome outcome = shopData.ConfirmSelection();

            Assert.Equal(ShopDataOutcome.None, outcome);
            Assert.Equal(80, playerData.Currency);
            Assert.Equal(1, playerData.GetItemQuantity("health_potion"));
            Assert.Equal(1, shopData.Items[0].OwnedQuantity);
            Assert.Equal(ShopFeedbackKind.SaleSucceeded, shopData.Feedback.Kind);
        }

        [Fact]
        public void ConfirmSelection_WhenItemIsNotAccepted_LeavesPlayerDataUnchanged()
        {
            ItemDatabase itemDatabase = CreateItemDatabase();
            Item key = GetItem(itemDatabase, "ancient_key");
            PlayerData playerData = new(25);
            Assert.True(playerData.TryAddItem(key, 1));

            ShopData shopData = new(CreateShop(), playerData, itemDatabase, new ShopState(), ShopMode.Selling);

            shopData.ConfirmSelection();

            Assert.Equal(25, playerData.Currency);
            Assert.Equal(1, playerData.GetItemQuantity("ancient_key"));
            Assert.Equal(ShopFeedbackKind.ItemNotAccepted, shopData.Feedback.Kind);
            Assert.False(shopData.Items[0].IsAvailable);
        }

        [Fact]
        public void ConfirmSelection_WhenExitOptionIsSelected_ReturnsLeaveRequest()
        {
            ItemDatabase itemDatabase = CreateItemDatabase();
            PlayerData playerData = new();
            ShopData shopData = new(CreateShop(), playerData, itemDatabase, new ShopState());

            shopData.MoveSelection(1);

            Assert.Equal(ShopDataOutcome.LeaveRequested, shopData.ConfirmSelection());
        }

        [Fact]
        public void ConfirmSelection_WhenPurchaseLeavesLessStock_ClampsQuantityForNextPurchase()
        {
            ItemDatabase itemDatabase = CreateItemDatabase();
            PlayerData playerData = new(1000);
            ShopData shopData = new(CreateShop(), playerData, itemDatabase, new ShopState());

            shopData.ChangeQuantity(1);
            shopData.ChangeQuantity(1);
            shopData.ChangeQuantity(1);

            Assert.Equal(4, shopData.SelectedQuantity);

            shopData.ConfirmSelection();

            Assert.Equal(1, shopData.Items[0].Stock);
            Assert.Equal(1, shopData.SelectedQuantity);
            Assert.Equal(4, shopData.Feedback.Quantity);

            shopData.ConfirmSelection();

            Assert.Equal(0, shopData.Items[0].Stock);
            Assert.Equal(5, playerData.GetItemQuantity("item_a"));
            Assert.Equal(500, playerData.Currency);
            Assert.Equal(1, shopData.Feedback.Quantity);
        }

        [Fact]
        public void ShopData_WhenBuying_ExposesCatalogAndPlayerData()
        {
            ItemDatabase itemDatabase = CreateItemDatabase();
            PlayerData playerData = new(500);
            ShopData shopData = new(CreateShop(), playerData, itemDatabase, new ShopState());


            Assert.Equal("Cửa hàng thử nghiệm", shopData.ShopName);
            Assert.Equal(ShopMode.Buying, shopData.Mode);
            Assert.Equal(500, shopData.Currency);
            Assert.Single(shopData.Items);
            Assert.Equal("item_a", shopData.Items[0].ItemId);
            Assert.Equal(5, shopData.Items[0].Stock);
            Assert.Equal(1, shopData.SelectedQuantity);
        }


        [Fact]
        public void ShopData_WhenReopened_ReusesRemainingSessionStock()
        {
            ItemDatabase itemDatabase = CreateItemDatabase();
            PlayerData playerData = new(1000);
            ShopDefinition shop = CreateShop();
            ShopState shopState = new();
            ShopData firstVisit = new(shop, playerData, itemDatabase, shopState);

            firstVisit.ConfirmSelection();

            ShopData reopened = new(shop, playerData, itemDatabase, shopState);

            Assert.Equal(4, reopened.Items[0].Stock);
            Assert.Equal(5, shop.Items[0].Stock);
        }

        [Fact]
        public void ShopState_WhenDefinitionAddsItem_PreservesExistingStockAndUsesNewDefault()
        {
            ShopState shopState = new();
            ShopDefinition original = CreateShop();
            shopState.GetOrInitializeStock(original);
            shopState.DecrementStock(original, "item_a", 2);
            ShopDefinition updated = ShopDatabase.FromJson("""
                {
                  "id": "test_shop",
                  "name": "Cửa hàng thử nghiệm",
                  "items": [
                    { "itemId": "item_a", "price": 100, "stock": 9 },
                    { "itemId": "item_b", "price": 200, "stock": 7 }
                  ],
                  "buybackPrices": []
                }
                """);

            IReadOnlyDictionary<string, int> stock = shopState.GetOrInitializeStock(updated);

            Assert.Equal(3, stock["item_a"]);
            Assert.Equal(7, stock["item_b"]);
        }

        [Fact]
        public void ShopState_WhenDefinitionRemovesItem_ExistingShopDataCannotPurchaseIt()
        {
            ItemDatabase itemDatabase = CreateItemDatabase();
            PlayerData playerData = new(500);
            ShopState shopState = new();
            ShopDefinition original = CreateShop();
            ShopData existingShopData = new(original, playerData, itemDatabase, shopState);
            List<string> warnings = new();
            shopState.WarningRaised += warnings.Add;
            ShopDefinition updated = ShopDatabase.FromJson("""
                {
                  "id": "test_shop",
                  "name": "Cửa hàng thử nghiệm",
                  "items": [],
                  "buybackPrices": []
                }
                """);

            IReadOnlyDictionary<string, int> stock = shopState.GetOrInitializeStock(updated);

            Assert.Empty(stock);
            Assert.Contains(warnings, warning => warning.Contains("removed item 'item_a'"));
            Assert.Empty(shopState.GetOrInitializeStock(original));
            Assert.Equal(0, shopState.GetStock(original, "item_a"));

            existingShopData.ConfirmSelection();

            Assert.Equal(500, playerData.Currency);
            Assert.Equal(0, playerData.GetItemQuantity("item_a"));
            Assert.Equal(ShopFeedbackKind.Error, existingShopData.Feedback.Kind);
        }

        [Fact]
        public void ShopState_WhenRemovedItemIsReintroducedByFullCatalog_InitializesNewDefault()
        {
            ShopState shopState = new();
            ShopDefinition original = CreateShop();
            shopState.GetOrInitializeStock(original);
            shopState.DecrementStock(original, "item_a", 2);
            ShopDefinition withoutItem = ShopDatabase.FromJson("""
                {
                  "id": "test_shop",
                  "name": "Cửa hàng thử nghiệm",
                  "items": [],
                  "buybackPrices": []
                }
                """);
            shopState.GetOrInitializeStock(withoutItem);

            ShopDefinition reintroduced = ShopDatabase.FromJson("""
                {
                  "id": "test_shop",
                  "name": "Cửa hàng thử nghiệm",
                  "items": [
                    { "itemId": "item_a", "price": 100, "stock": 8 }
                  ],
                  "buybackPrices": []
                }
                """);
            shopState.ReconcileDefinitions(new[] { reintroduced });

            Assert.Equal(8, shopState.GetStock(reintroduced, "item_a"));
        }

        [Fact]
        public void ShopState_WhenAuthoredMaximumDecreases_ClampsStockAndWarns()
        {
            ShopState shopState = new();
            ShopDefinition original = CreateShop();
            shopState.GetOrInitializeStock(original);
            shopState.DecrementStock(original, "item_a", 1);
            List<string> warnings = new();
            shopState.WarningRaised += warnings.Add;
            ShopDefinition updated = ShopDatabase.FromJson("""
                {
                  "id": "test_shop",
                  "name": "Cửa hàng thử nghiệm",
                  "items": [
                    { "itemId": "item_a", "price": 100, "stock": 2 }
                  ],
                  "buybackPrices": []
                }
                """);

            IReadOnlyDictionary<string, int> stock = shopState.GetOrInitializeStock(updated);

            Assert.Equal(2, stock["item_a"]);
            Assert.Contains(warnings, warning => warning.Contains("Clamped runtime stock"));
        }

        [Fact]
        public void ShopState_WhenTwoShopIdsDiffer_KeepsTheirStockIndependent()
        {
            ShopState shopState = new();
            ShopDefinition firstShop = CreateShop();
            ShopDefinition secondShop = ShopDatabase.FromJson("""
                {
                  "id": "second_shop",
                  "name": "Cửa hàng thứ hai",
                  "items": [
                    { "itemId": "item_a", "price": 100, "stock": 10 }
                  ],
                  "buybackPrices": []
                }
                """);

            shopState.GetOrInitializeStock(firstShop);
            shopState.GetOrInitializeStock(secondShop);
            shopState.DecrementStock(firstShop, "item_a", 1);

            Assert.Equal(4, shopState.GetStock(firstShop, "item_a"));
            Assert.Equal(10, shopState.GetStock(secondShop, "item_a"));
        }

        [Fact]
        public void ShopState_WhenCurrentCatalogRemovesShopId_DiscardsStaleShopAndWarns()
        {
            ShopState shopState = new();
            shopState.GetOrInitializeStock(CreateShop());
            List<string> warnings = new();
            shopState.WarningRaised += warnings.Add;

            shopState.ReconcileDefinitions(Array.Empty<ShopDefinition>());

            Assert.False(shopState.ContainsShop("test_shop"));
            Assert.Contains(warnings, warning => warning.Contains("removed shop 'test_shop'"));
        }

        [Fact]
        public void ShopState_WhenDecrementWouldMakeStockNegative_RejectsWithoutChangingStock()
        {
            ShopState shopState = new();
            ShopDefinition shop = CreateShop();
            shopState.GetOrInitializeStock(shop);

            Assert.Throws<InvalidOperationException>(
                () => shopState.DecrementStock(shop, "item_a", 6)
            );

            Assert.Equal(5, shopState.GetStock(shop, "item_a"));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => shopState.DecrementStock(shop, "item_a", 0)
            );
        }

        [Fact]
        public void ConfirmSelection_WhenPurchaseFails_LeavesPlayerAndRuntimeStockUnchanged()
        {
            ItemDatabase itemDatabase = CreateItemDatabase();
            PlayerData playerData = new(0);
            ShopDefinition shop = CreateShop();
            ShopState shopState = new();
            ShopData shopData = new(shop, playerData, itemDatabase, shopState);

            shopData.ConfirmSelection();

            Assert.Equal(0, playerData.Currency);
            Assert.Equal(0, playerData.GetItemQuantity("item_a"));
            Assert.Equal(5, shopState.GetStock(shop, "item_a"));
            Assert.Equal(5, shop.Items[0].Stock);
            Assert.Equal(ShopFeedbackKind.Error, shopData.Feedback.Kind);
        }


        [Fact]
        public void ShopState_WhenAuthoredDefinitionContainsNegativeStock_RejectsIt()
        {
            ShopState shopState = new();
            ShopDefinition shop = CreateShop();
            shop.Items[0].Stock = -1;

            Assert.Throws<InvalidOperationException>(
                () => shopState.GetOrInitializeStock(shop)
            );
        }



        [Fact]
        public void ConfirmSelection_WhenStockIsZero_RejectsPurchaseWithoutMutation()
        {
            ItemDatabase itemDatabase = CreateItemDatabase();
            PlayerData playerData = new(1000);
            ShopDefinition shop = CreateShopWithStock(0);
            ShopState shopState = new();
            ShopData shopData = new(shop, playerData, itemDatabase, shopState);

            shopData.ChangeQuantity(1);
            shopData.ConfirmSelection();

            Assert.Equal(1, shopData.SelectedQuantity);
            Assert.Equal(1000, playerData.Currency);
            Assert.Equal(0, playerData.GetItemQuantity("item_a"));
            Assert.Equal(0, shopState.GetStock(shop, "item_a"));
            Assert.Equal(ShopFeedbackKind.Error, shopData.Feedback.Kind);
        }

        [Fact]
        public void ConfirmSelection_WhenCurrencyIsInsufficient_LeavesPlayerAndStockUnchanged()
        {
            ItemDatabase itemDatabase = CreateItemDatabase();
            PlayerData playerData = new(99);
            ShopDefinition shop = CreateShop();
            ShopState shopState = new();
            ShopData shopData = new(shop, playerData, itemDatabase, shopState);

            shopData.ConfirmSelection();

            Assert.Equal(99, playerData.Currency);
            Assert.Equal(0, playerData.GetItemQuantity("item_a"));
            Assert.Equal(5, shopState.GetStock(shop, "item_a"));
            Assert.Equal(ShopFeedbackKind.Error, shopData.Feedback.Kind);
            Assert.Contains("không đủ tiền", shopData.Feedback.Message);
        }

        [Fact]
        public void ConfirmSelection_WhenInventoryRejectsItem_LeavesCurrencyAndStockUnchanged()
        {
            ItemDatabase itemDatabase = CreateItemDatabase();
            PlayerData playerData = new(500);
            Item incompatibleItem = new ConsumableItem
            {
                Id = "item_a",
                Name = "Định nghĩa cũ",
                Stackable = true,
                MaxStackSize = 10
            };
            Assert.True(playerData.TryAddItem(incompatibleItem, 1));

            ShopDefinition shop = CreateShop();
            ShopState shopState = new();
            ShopData shopData = new(shop, playerData, itemDatabase, shopState);

            shopData.ConfirmSelection();

            Assert.Equal(500, playerData.Currency);
            Assert.Equal(1, playerData.GetItemQuantity("item_a"));
            Assert.Equal(5, shopState.GetStock(shop, "item_a"));
            Assert.Equal(ShopFeedbackKind.Error, shopData.Feedback.Kind);
            Assert.Contains("Inventory", shopData.Feedback.Message);
        }

        [Fact]
        public void ConfirmSelection_WhenItemIsMissingFromDatabase_DoesNotConsumeStock()
        {
            ItemDatabase itemDatabase = CreateItemDatabase();
            PlayerData playerData = new(500);
            ShopDefinition shop = ShopDatabase.FromJson("""
                {
                  "id": "test_shop",
                  "name": "Cửa hàng thử nghiệm",
                  "items": [
                    { "itemId": "missing_item", "price": 100, "stock": 5 }
                  ],
                  "buybackPrices": []
                }
                """);
            ShopState shopState = new();
            ShopData shopData = new(shop, playerData, itemDatabase, shopState);

            Assert.False(shopData.Items[0].IsAvailable);
            shopData.ConfirmSelection();

            Assert.Equal(500, playerData.Currency);
            Assert.Equal(0, playerData.GetItemQuantity("missing_item"));
            Assert.Equal(5, shopState.GetStock(shop, "missing_item"));
            Assert.Equal(ShopFeedbackKind.Error, shopData.Feedback.Kind);
        }

        [Fact]
        public void ShopState_WhenShopIdAndItemIdDifferOnlyByCase_SharesRuntimeStock()
        {
            ShopState shopState = new();
            ShopDefinition original = CreateShop();
            shopState.GetOrInitializeStock(original);
            shopState.DecrementStock(original, "item_a", 2);
            ShopDefinition sameIdentityWithDifferentCase = ShopDatabase.FromJson("""
                {
                  "id": "TEST_SHOP",
                  "name": "Cửa hàng cùng định danh",
                  "items": [
                    { "itemId": "ITEM_A", "price": 100, "stock": 9 }
                  ],
                  "buybackPrices": []
                }
                """);

            Assert.Equal(3, shopState.GetStock(sameIdentityWithDifferentCase, "ITEM_A"));
            Assert.Equal(3, shopState.GetStock(original, "item_a"));
        }

        [Fact]
        public void ShopState_WhenRemovedShopIsAccessed_ReturnsNoStockAndCannotBePurchased()
        {
            ItemDatabase itemDatabase = CreateItemDatabase();
            PlayerData playerData = new(500);
            ShopDefinition removedShop = CreateShop();
            ShopState shopState = new();
            ShopData existingShopData = new(removedShop, playerData, itemDatabase, shopState);
            List<string> warnings = new();
            shopState.WarningRaised += warnings.Add;

            shopState.ReconcileDefinitions(Array.Empty<ShopDefinition>());

            Assert.Empty(shopState.GetOrInitializeStock(removedShop));
            Assert.Equal(0, shopState.GetStock(removedShop, "item_a"));
            Assert.False(shopState.ContainsShop("test_shop"));

            existingShopData.ConfirmSelection();

            Assert.Equal(500, playerData.Currency);
            Assert.Equal(0, playerData.GetItemQuantity("item_a"));
            Assert.Equal(ShopFeedbackKind.Error, existingShopData.Feedback.Kind);
            Assert.Contains(
                warnings,
                warning => warning.Contains("removed shop 'test_shop'", StringComparison.OrdinalIgnoreCase)
            );
            Assert.Throws<InvalidOperationException>(
                () => shopState.DecrementStock(removedShop, "item_a", 1)
            );
        }

        [Fact]
        public void ShopState_WhenRemovedShopIsReintroducedByCatalog_InitializesNewStock()
        {
            ShopState shopState = new();
            ShopDefinition removedShop = CreateShop();
            shopState.GetOrInitializeStock(removedShop);
            shopState.DecrementStock(removedShop, "item_a", 2);
            shopState.ReconcileDefinitions(Array.Empty<ShopDefinition>());

            ShopDefinition reintroducedShop = ShopDatabase.FromJson("""
                {
                  "id": "test_shop",
                  "name": "Cửa hàng được thêm lại",
                  "items": [
                    { "itemId": "item_a", "price": 100, "stock": 8 }
                  ],
                  "buybackPrices": []
                }
                """);

            shopState.ReconcileDefinitions(new[] { reintroducedShop });

            Assert.True(shopState.ContainsShop("test_shop"));
            Assert.Equal(8, shopState.GetStock(reintroducedShop, "item_a"));
        }

        [Fact]
        public void ShopState_WhenCatalogContainsInvalidDefinition_DoesNotPartiallyReconcile()
        {
            ShopState shopState = new();
            ShopDefinition existingShop = CreateShop();
            shopState.GetOrInitializeStock(existingShop);
            shopState.DecrementStock(existingShop, "item_a", 1);
            ShopDefinition invalidShop = CreateShop();
            invalidShop.Id = "invalid_shop";
            invalidShop.Items[0].Stock = -1;

            Assert.Throws<InvalidOperationException>(
                () => shopState.ReconcileDefinitions(new[] { invalidShop })
            );

            Assert.True(shopState.ContainsShop("test_shop"));
            Assert.False(shopState.ContainsShop("invalid_shop"));
            Assert.Equal(4, shopState.GetStock(existingShop, "item_a"));
        }

        private static ShopDefinition CreateShopWithStock(int stock)
        {
            return ShopDatabase.FromJson($$"""
                {
                  "id": "test_shop",
                  "name": "Cửa hàng thử nghiệm",
                  "items": [
                    { "itemId": "item_a", "price": 100, "stock": {{stock}} }
                  ],
                  "buybackPrices": []
                }
                """);
        }

        private static Item GetItem(ItemDatabase itemDatabase, string itemId)
        {
            Assert.True(itemDatabase.TryGetItem(itemId, out Item item));
            return item;
        }
    }
}
