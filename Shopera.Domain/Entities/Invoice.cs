using Shopera.Domain.Common;
using Shopera.Domain.Enums;
using Shopera.Domain.Events;

namespace Shopera.Domain.Entities;

/// <summary>Invoice aggregate root. Paid state is only entered after a verified payment result.</summary>
public sealed class Invoice : AggregateRoot<int>
{
    private readonly List<InvoiceDetail> _invoiceDetails = [];

    private Invoice() { } // EF Core

    public int OrderId { get; private set; }
    public decimal TotalAmount { get; private set; }
    public DateTime InvoiceDate { get; private set; }
    public InvoiceStatus Status { get; private set; } = InvoiceStatus.Pending;
    public Order Order { get; private set; } = null!;
    public IReadOnlyCollection<InvoiceDetail> InvoiceDetails => _invoiceDetails.AsReadOnly();

    public static Invoice CreateForOrder(Order order, decimal totalAmount)
    {
        ArgumentNullException.ThrowIfNull(order);
        if (order.Id <= 0) throw new DomainException("Order must be persisted before creating its invoice.");
        if (totalAmount < 0m) throw new DomainException("Invoice amount cannot be negative.");
        return new Invoice
        {
            OrderId = order.Id,
            Order = order,
            TotalAmount = decimal.Round(totalAmount, 2, MidpointRounding.ToEven),
            InvoiceDate = DateTime.UtcNow,
            Status = InvoiceStatus.Pending
        };
    }

    public InvoiceDetail AddLine(int productId, int quantity, decimal unitPrice)
    {
        if (Status != InvoiceStatus.Pending)
            throw new DomainException("Only a pending invoice can be modified.");
        var detail = InvoiceDetail.Create(this, productId, quantity, unitPrice);
        _invoiceDetails.Add(detail);
        RecalculateTotal();
        return detail;
    }

    public void RemoveLine(int invoiceDetailId)
    {
        if (Status != InvoiceStatus.Pending)
            throw new DomainException("Only a pending invoice can be modified.");
        var detail = _invoiceDetails.SingleOrDefault(x => x.Id == invoiceDetailId)
            ?? throw new DomainException("Invoice detail was not found.");
        _invoiceDetails.Remove(detail);
        RecalculateTotal();
    }

    public void UpdateLine(int invoiceDetailId, int productId, int quantity, decimal unitPrice)
    {
        if (Status != InvoiceStatus.Pending)
            throw new DomainException("Only a pending invoice can be modified.");
        var detail = _invoiceDetails.SingleOrDefault(x => x.Id == invoiceDetailId)
            ?? throw new DomainException("Invoice detail was not found.");
        detail.Update(productId, quantity, unitPrice);
        RecalculateTotal();
    }

    public void RecalculateTotal() =>
        TotalAmount = decimal.Round(_invoiceDetails.Sum(x => x.TotalPrice), 2, MidpointRounding.ToEven);

    public void MarkAsPaid()
    {
        if (Status != InvoiceStatus.Pending)
            throw new DomainException("Only a pending invoice can be paid.");
        ChangeStatus(InvoiceStatus.Paid);
    }

    public void Cancel()
    {
        if (Status == InvoiceStatus.Paid)
            throw new DomainException("A paid invoice cannot be cancelled.");
        if (Status == InvoiceStatus.Cancelled)
            return;
        ChangeStatus(InvoiceStatus.Cancelled);
    }

    public void EnsureCanBeDeleted()
    {
        if (Status != InvoiceStatus.Pending)
            throw new DomainException("Only a pending invoice can be deleted.");
    }

    private void ChangeStatus(InvoiceStatus status)
    {
        var previous = Status;
        Status = status;
        AddDomainEvent(new InvoiceStatusChangedDomainEvent(Id, previous, status, DateTime.UtcNow));
    }
}
