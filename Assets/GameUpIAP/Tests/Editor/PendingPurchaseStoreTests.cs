using NUnit.Framework;

namespace GameUp.IAP.Tests
{
    /// <summary>Doanh thu IAP: log đúng một lần cho mỗi lượt bấm mua, kể cả khi được duyệt ở phiên sau.</summary>
    public class PendingPurchaseStoreTests
    {
        private const string ProductId = "gameup.test.product";

        [SetUp]
        [TearDown]
        public void ClearStore() => PendingPurchaseStore.Clear(ProductId);

        [Test]
        public void TryTake_ReturnsTrueOnlyOncePerPurchase()
        {
            PendingPurchaseStore.MarkStarted(ProductId, 7);

            Assert.IsTrue(PendingPurchaseStore.TryTake(ProductId, out int? level));
            Assert.AreEqual(7, level);
            Assert.IsFalse(PendingPurchaseStore.TryTake(ProductId, out _));
        }

        [Test]
        public void TryTake_WithoutLevel_ReturnsNullLevel()
        {
            PendingPurchaseStore.MarkStarted(ProductId, null);

            Assert.IsTrue(PendingPurchaseStore.TryTake(ProductId, out int? level));
            Assert.IsNull(level);
        }

        [Test]
        public void TryTake_IgnoresOrdersNeverStartedByUser()
        {
            Assert.IsFalse(PendingPurchaseStore.TryTake(ProductId, out _));
            Assert.IsFalse(PendingPurchaseStore.TryTake(null, out _));
        }

        [Test]
        public void Clear_ForgetsFailedPurchase()
        {
            PendingPurchaseStore.MarkStarted(ProductId, 1);
            PendingPurchaseStore.Clear(ProductId);

            Assert.IsFalse(PendingPurchaseStore.TryTake(ProductId, out _));
        }
    }
}
