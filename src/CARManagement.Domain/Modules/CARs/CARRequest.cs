using CARManagement.Domain.Common;

namespace CARManagement.Domain.Modules.CARs;

public sealed class CARRequest : BaseEntity
{
    public string ReferenceNumber { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string RootCause { get; private set; } = string.Empty;
    public string CorrectiveAction { get; private set; } = string.Empty;
    public string? PreventiveAction { get; private set; }
    public CARStatus Status { get; private set; } = CARStatus.Draft;
    public Guid InitiatorId { get; private set; }
    public Guid? DepartmentId { get; private set; }
    public Guid? CurrentApproverId { get; private set; }
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    private CARRequest() { }

    public CARRequest(string referenceNumber, string title, string description, Guid initiatorId, Guid? departmentId)
    {
        ReferenceNumber = referenceNumber;
        Title = title;
        Description = description;
        InitiatorId = initiatorId;
        DepartmentId = departmentId;
    }

    public void Submit(Guid approverId)
    {
        if (Status != CARStatus.Draft && Status != CARStatus.ReturnedForCorrection)
            throw new InvalidOperationException("Only draft or corrected requests can be submitted.");
        Status = CARStatus.PendingApproval;
        CurrentApproverId = approverId;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Approve(Guid approverId)
    {
        EnsureCurrentApprover(approverId);
        Status = CARStatus.Approved;
        CurrentApproverId = null;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Reject(Guid approverId)
    {
        EnsureCurrentApprover(approverId);
        Status = CARStatus.Rejected;
        CurrentApproverId = null;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void ReturnForCorrection(Guid approverId)
    {
        EnsureCurrentApprover(approverId);
        Status = CARStatus.ReturnedForCorrection;
        CurrentApproverId = null;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    private void EnsureCurrentApprover(Guid approverId)
    {
        if (Status != CARStatus.PendingApproval)
            throw new InvalidOperationException("The request is not awaiting approval.");
        if (CurrentApproverId != approverId)
            throw new UnauthorizedAccessException("The user is not the current approver.");
    }
}
