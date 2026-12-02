using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Infrastructure.Persistence;
using System.Globalization;

namespace ShipmentERP.Infrastructure.Services;

/// <summary>Uses SQL Server sequences: concurrency-safe and never blocks other transactions.</summary>
internal sealed class DocumentNumberGenerator : IDocumentNumberGenerator
{
    private static readonly Dictionary<DocumentSequence, string> Prefixes = new()
    {
        [DocumentSequence.ShipmentRequest] = "SR",
        [DocumentSequence.Quotation] = "QT",
        [DocumentSequence.SalesOrder] = "SO",
        [DocumentSequence.Shipment] = "SH",
        [DocumentSequence.PurchaseRequest] = "PR",
        [DocumentSequence.PurchaseOrder] = "PO",
        [DocumentSequence.CustomerInvoice] = "INV",
        [DocumentSequence.VendorInvoice] = "VINV",
        [DocumentSequence.Payment] = "PAY"
    };

    private const char Separator = '-';
    private const string SequenceNumberFormat = "D6";

    private readonly AppDbContext _db;
    private readonly TimeProvider _timeProvider;

    public DocumentNumberGenerator(AppDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    public async Task<string> NextAsync(DocumentSequence sequence, CancellationToken cancellationToken = default)
    {
        var connection = _db.Database.GetDbConnection();
        var openedHere = connection.State != System.Data.ConnectionState.Open;
        if (openedHere)
            await _db.Database.OpenConnectionAsync(cancellationToken);

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = Sql.NextValueFor(Schemas.Numbering, sequence.ToString());
            command.Transaction = _db.Database.CurrentTransaction?.GetDbTransaction();

            var value = Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken));
            var year = _timeProvider.GetUtcNow().Year;
            return string.Join(Separator, Prefixes[sequence], year, value.ToString(SequenceNumberFormat, CultureInfo.InvariantCulture));
        }
        finally
        {
            if (openedHere)
                await _db.Database.CloseConnectionAsync();
        }
    }
}
