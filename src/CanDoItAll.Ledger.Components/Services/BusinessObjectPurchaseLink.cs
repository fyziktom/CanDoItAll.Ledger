using CanDoItAll.Ledger.BusinessObjects;
using CanDoItAll.Ledger.Core;

namespace CanDoItAll.Ledger.Components;

public static class BusinessObjectPurchaseLink {
    public static string PathFor(OutPoint outPoint)
        => $"/buy-bo/tx/{Uri.EscapeDataString(outPoint.TxId.Value)}/{outPoint.OutputIndex}";

    public static async Task<LedgerBusinessObjectHolding?> ResolveAsync(
        ILedgerReadClient client, LedgerAccountContext context, OutPoint source, Address seller, CancellationToken cancellationToken) {
        BusinessObjectId sourceId = BusinessObjectId.FromOutPoint(source.TxId, source.OutputIndex);
        LedgerBusinessObjectHolding? current = await client.GetBusinessObjectAsync(
            new LedgerBusinessObjectQuery(context, ObjectId: sourceId), cancellationToken).ConfigureAwait(false);
        if (current is not null) {
            return current;
        }

        var query = new LedgerBusinessObjectQuery(context, OwnerAddress: seller, Take: 2) { VersionObjectId = sourceId };
        IReadOnlyList<LedgerBusinessObjectHolding> versions = await client.QueryBusinessObjectsAsync(query, cancellationToken).ConfigureAwait(false);
        string path = PathFor(source);
        LedgerBusinessObjectHolding[] matches = versions.Where(holding =>
            BusinessObjectCommercePayloadBuilder.TryGetSaleTerms(holding.StateJson, out var terms)
            && terms is { Status: BusinessObjectSaleStatus.Listed }
            && string.Equals(terms.SharePath, path, StringComparison.Ordinal)
            && string.Equals(terms.SellerAddress, seller.Value, StringComparison.Ordinal)).ToArray();
        return matches.Length switch {
            0 => null,
            1 => matches[0],
            _ => throw new InvalidOperationException("More than one active listing advertises this purchase link.")
        };
    }
}
