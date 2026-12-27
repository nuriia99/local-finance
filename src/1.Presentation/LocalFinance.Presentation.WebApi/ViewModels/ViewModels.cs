using LocalFinance.Application.Contracts.Backup;
using LocalFinance.Application.Contracts.Dashboard;
using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Application.Contracts.Imports;
using LocalFinance.Application.Contracts.Ledgers;
using LocalFinance.Application.Contracts.Profiles;
using LocalFinance.Application.Contracts.Recurring;
using LocalFinance.Application.Contracts.Rules;
using LocalFinance.Application.Contracts.Suggestions;
using LocalFinance.Domain.Accounts;
using LocalFinance.Domain.Recurring;
using LocalFinance.Domain.Transactions;

namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class DashboardViewModel
{
    public IReadOnlyList<ProfileDto> Profiles { get; init; } = [];

    public IReadOnlyList<Guid> SelectedProfileIds { get; init; } = [];

    public DashboardDto? Dashboard { get; init; }

    public UpdateStatusDto? UpdateStatus { get; init; }

    public IReadOnlyList<RecurringPlanDto> RecurringPlans { get; init; } = [];

    public string? Error { get; init; }
}

public sealed class ImportsViewModel
{
    public IReadOnlyList<AccountDto> Accounts { get; init; } = [];

    public IReadOnlyList<InstitutionDto> Institutions { get; init; } = [];
}

public sealed class ImportPreviewViewModel
{
    public required PdfImportPreviewDto Preview { get; init; }
}

public sealed class UpdatesViewModel
{
    public required UpdateStatusDto Status { get; init; }
}

public sealed class BackupViewModel
{
    public required BackupStatusDto Status { get; init; }
}

public sealed class ProfilesViewModel
{
    public IReadOnlyList<ProfileDto> Profiles { get; init; } = [];
}

public sealed class LedgerRowViewModel
{
    public required LedgerDto Ledger { get; init; }

    public IReadOnlyList<JointShareDto> Shares { get; init; } = [];
}

public sealed class LedgersViewModel
{
    public IReadOnlyList<LedgerRowViewModel> Ledgers { get; init; } = [];

    public IReadOnlyList<ProfileDto> RealProfiles { get; init; } = [];
}

public sealed class AccountRowViewModel
{
    public required AccountDto Account { get; init; }

    public string LedgerName { get; init; } = string.Empty;

    public string? InstitutionName { get; init; }
}

public sealed class AccountsViewModel
{
    public IReadOnlyList<AccountRowViewModel> Accounts { get; init; } = [];

    public IReadOnlyList<LedgerDto> Ledgers { get; init; } = [];

    public IReadOnlyList<InstitutionDto> Institutions { get; init; } = [];
}

public sealed class CategoryRowViewModel
{
    public required CategoryDto Category { get; init; }

    public string LedgerName { get; init; } = string.Empty;
}

public sealed class CategoriesViewModel
{
    public IReadOnlyList<CategoryRowViewModel> Categories { get; init; } = [];

    public IReadOnlyList<LedgerDto> Ledgers { get; init; } = [];

    public IReadOnlyList<CategorySuggestionDto> Suggestions { get; init; } = [];

    public string? SuggestionError { get; init; }
}

public sealed class RecurringViewModel
{
    public IReadOnlyList<RecurringPlanDto> Plans { get; init; } = [];

    public IReadOnlyList<RecurringCandidateDto> Candidates { get; init; } = [];

    public IReadOnlyList<LedgerDto> Ledgers { get; init; } = [];

    public IReadOnlyList<AccountDto> Accounts { get; init; } = [];

    public IReadOnlyList<CategoryDto> Categories { get; init; } = [];
}

public sealed class RulesViewModel
{
    public IReadOnlyList<CategorizationRuleDto> Rules { get; init; } = [];

    public IReadOnlyList<LedgerDto> Ledgers { get; init; } = [];

    public IReadOnlyList<CategoryDto> Categories { get; init; } = [];
}

public sealed class CreateRecurringPlanFormModel
{
    public Guid LedgerId { get; set; }

    public RecurringPlanKind Kind { get; set; } = RecurringPlanKind.Expense;

    public string Name { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public int DayOfMonth { get; set; } = 1;

    public DateOnly StartDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    public DateOnly NextDueDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    public Guid? FromAccountId { get; set; }

    public Guid? ToAccountId { get; set; }

    public Guid? CategoryId { get; set; }

    public bool IsJointContribution { get; set; }
}

public sealed class CreateRuleFormModel
{
    public Guid LedgerId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string MatchPattern { get; set; } = string.Empty;

    public Guid CategoryId { get; set; }

    public int Priority { get; set; }
}

public sealed class TransactionRowViewModel
{
    public required TransactionDto Transaction { get; init; }

    public string LedgerName { get; init; } = string.Empty;

    public string AccountName { get; init; } = string.Empty;

    public string? CategoryName { get; init; }
}

public sealed class TransactionsViewModel
{
    public IReadOnlyList<TransactionRowViewModel> Transactions { get; init; } = [];

    public IReadOnlyList<AccountDto> Accounts { get; init; } = [];

    public IReadOnlyList<CategoryDto> Categories { get; init; } = [];

    public IReadOnlyList<LedgerDto> Ledgers { get; init; } = [];
}

public sealed class ExpenseFormModel
{
    public Guid AccountId { get; set; }

    public Guid? CategoryId { get; set; }

    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    public string Description { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string Kind { get; set; } = "expense";
}

public sealed class TransferFormModel
{
    public Guid FromAccountId { get; set; }

    public Guid ToAccountId { get; set; }

    public TransferKind TransferKind { get; set; } = TransferKind.Internal;

    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    public string Description { get; set; } = string.Empty;

    public decimal Amount { get; set; }
}

public sealed class AccountFormModel
{
    public Guid LedgerId { get; set; }

    public Guid? InstitutionId { get; set; }

    public string Name { get; set; } = string.Empty;

    public AccountType Type { get; set; } = AccountType.Checking;

    public decimal OpeningBalance { get; set; }
}

public sealed class CreateJointFormModel
{
    public string Name { get; set; } = string.Empty;

    public Guid Member1Id { get; set; }

    public Guid Member2Id { get; set; }

    public int Share1Percent { get; set; } = 50;

    public int Share2Percent { get; set; } = 50;
}

public sealed class ChangeSharesFormModel
{
    public Guid LedgerId { get; set; }

    public Guid Member1Id { get; set; }

    public Guid Member2Id { get; set; }

    public int Share1Percent { get; set; }

    public int Share2Percent { get; set; }

    public DateOnly EffectiveDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
}
