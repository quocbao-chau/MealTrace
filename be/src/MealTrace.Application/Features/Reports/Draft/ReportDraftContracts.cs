namespace MealTrace.Application.Features.Reports.Draft;

/// <summary>All input rows must be captured from one consistent read before calculation.</summary>
public sealed record DraftScope(DateOnly PeriodStart, DateOnly PeriodEnd,
    IReadOnlyList<Guid> ClassIds, IReadOnlyList<string> MealTypes);

public sealed record DraftSettlement(Guid VersionId, Guid MealDayId, DateOnly Date, string MealType,
    Guid ClassId, int Version, int SettledPortions, string SettledBy, DateTimeOffset SettledAt);

public sealed record DraftServing(Guid VersionId, Guid MealDayId, DateOnly Date, string MealType,
    Guid ClassId, int Version, int ServedPortions, Guid RecordedById, DateTimeOffset RecordedAt,
    IReadOnlyList<DraftServedDish> Dishes);

public sealed record DraftServedDish(Guid Id, Guid RecipeVersionId, IReadOnlyList<DraftIngredientUse> IngredientUses);

/// <summary>NutrientVersionId is provenance only. Nutrition is deliberately uncalculated until the actual-use contract is integrated.</summary>
public sealed record DraftIngredientUse(Guid Id, Guid IngredientId, Guid? NutrientVersionId,
    decimal Quantity, string Unit, IReadOnlyList<DraftSourceAllocation> Allocations, DraftSourceGap? SourceGap);

/// <summary>Physical receipt evidence and frozen supplier details. Nutrient SourceRef cannot populate this record.</summary>
public sealed record DraftSourceAllocation(Guid Id, Guid SourceEntryVersionId, Guid SupplierRevisionId,
    string SupplierName, string? SupplierReference, DateOnly ReferenceDate, decimal Quantity, string Unit);

public sealed record DraftSourceGap(decimal Quantity, string Unit, string Reason);

public sealed record DraftInputs(DraftScope Scope, IReadOnlyList<DraftSettlement> Settlements,
    IReadOnlyList<DraftServing> Servings);

public enum DraftState { Draft }

public sealed record DraftResult(DraftState State, DraftScope Scope, int SettledPortions, int ServedPortions,
    bool HasSourceGap, bool HasNutritionGap, IReadOnlyList<DraftMealLine> Meals);

public sealed record DraftMealLine(Guid MealDayId, DateOnly Date, string MealType, Guid ClassId,
    Guid SettlementVersionId, int SettlementVersion, int SettledPortions, string SettledBy, DateTimeOffset SettledAt,
    Guid ServingVersionId, int ServingVersion, int ServedPortions, Guid RecordedById, DateTimeOffset RecordedAt,
    IReadOnlyList<DraftDishLine> Dishes);

public sealed record DraftDishLine(Guid Id, Guid RecipeVersionId, IReadOnlyList<DraftUseLine> IngredientUses);

public sealed record DraftUseLine(Guid Id, Guid IngredientId, Guid? NutrientVersionId,
    decimal QuantityGrams, IReadOnlyList<DraftAllocationLine> Allocations, DraftGapLine? SourceGap);

public sealed record DraftAllocationLine(Guid Id, Guid SourceEntryVersionId, Guid SupplierRevisionId,
    string SupplierName, string? SupplierReference, DateOnly ReferenceDate, decimal QuantityGrams);

public sealed record DraftGapLine(decimal QuantityGrams, string Reason);

public enum DraftErrorCode
{
    InvalidScope, InvalidIdentity, InvalidVersion, DuplicateVersion, ConflictingReference,
    MissingSettlement, MissingServing, InvalidQuantity, UnsupportedUnit, SourceBalance,
    InvalidSource, InvalidStructure
}

public sealed class DraftCalculationException(DraftErrorCode code, string field, string message) : Exception(message)
{
    public DraftErrorCode Code { get; } = code;
    public string Field { get; } = field;
}
