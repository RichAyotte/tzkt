using System.Buffers.Binary;
using System.Numerics;
using Netezos.Encoding;
using Tzkt.Sync.Protocols;

namespace Tzkt.Sync.UnitTests.Protocols
{
    public class PagedLedgerTests
    {
        const int PageId = 2;
        const int FirstTokenId = PageId * 1024;

        static byte[] Key(BigInteger pageId) => new MichelineInt(pageId).ToBytes();

        // Each owner is a protocol address index written as one 4-byte big-endian slot; 0 is the no-owner slot.
        static byte[] Page(params uint[] owners)
        {
            var bytes = new byte[owners.Length * 4];
            for (int i = 0; i < owners.Length; i++)
                BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(i * 4), owners[i]);
            return new MichelineBytes(bytes).ToBytes();
        }

        static List<OwnerSlotChange> Parse(byte[]? prev, byte[]? next)
            => BigMaps.ParseOwnerPage(Key(PageId), prev, next);

        [Fact]
        public void MintIntoEmptySlot()
        {
            var changes = Parse(Page(7, 0), Page(7, 9));

            Assert.Equal([new OwnerSlotChange(FirstTokenId + 1, null, 9)], changes);
        }

        [Fact]
        public void MintIntoNewPage()
        {
            var changes = Parse(null, Page(5));

            Assert.Equal([new OwnerSlotChange(FirstTokenId, null, 5)], changes);
        }

        [Fact]
        public void MoveBetweenOwners()
        {
            var changes = Parse(Page(7, 8), Page(7, 3));

            Assert.Equal([new OwnerSlotChange(FirstTokenId + 1, 8, 3)], changes);
        }

        [Fact]
        public void BurnToNoOwnerSlot()
        {
            var changes = Parse(Page(7, 8), Page(0, 8));

            Assert.Equal([new OwnerSlotChange(FirstTokenId, 7, null)], changes);
        }

        [Fact]
        public void SeveralSlotsInOneUpdate()
        {
            var changes = Parse(Page(1, 2, 0, 4), Page(0, 6, 3, 4));

            Assert.Equal(
            [
                new OwnerSlotChange(FirstTokenId, 1, null),
                new OwnerSlotChange(FirstTokenId + 1, 2, 6),
                new OwnerSlotChange(FirstTokenId + 2, null, 3),
            ], changes);
        }

        [Fact]
        public void PageGrownByPadding()
        {
            var changes = Parse(Page(7, 8), Page(7, 8, 0, 0, 9));

            Assert.Equal([new OwnerSlotChange(FirstTokenId + 4, null, 9)], changes);
        }

        [Fact]
        public void RemovedPageBurnsEveryOwnedSlot()
        {
            var changes = Parse(Page(7, 0, 8), null);

            Assert.Equal(
            [
                new OwnerSlotChange(FirstTokenId, 7, null),
                new OwnerSlotChange(FirstTokenId + 2, 8, null),
            ], changes);
        }

        [Fact]
        public void UnchangedPageYieldsNothing()
        {
            Assert.Empty(Parse(Page(7, 8), Page(7, 8)));
        }

        [Fact]
        public void HighestIndexIsUnsigned()
        {
            var changes = Parse(Page(0), Page(uint.MaxValue));

            Assert.Equal([new OwnerSlotChange(FirstTokenId, null, uint.MaxValue)], changes);
        }
    }
}
