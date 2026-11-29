using System.Diagnostics.CodeAnalysis;

namespace MealTrace.Application.Features.Reports.Draft;

/// <summary>Pure actual-source draft calculation. Inputs are supplied by a future consistent-read adapter.</summary>
public static class ReportDraftCalculator
{
    private readonly record struct MealKey(Guid MealDayId, Guid ClassId);

    public static DraftResult Calculate(DraftInputs input)
    {
        try { return CalculateCore(input); }
        catch (OverflowException)
        {
            throw new DraftCalculationException(DraftErrorCode.InvalidQuantity, "quantity",
                "Supplied totals exceed decimal or integer range.");
        }
    }

    private static DraftResult CalculateCore(DraftInputs input)
    {
        if (input is null || input.Scope is null || input.Settlements is null || input.Servings is null)
            Fail(DraftErrorCode.InvalidStructure, "inputs", "Scope, settlements and servings are required.");
        var scope = input.Scope;
        if (scope.PeriodStart == default || scope.PeriodEnd == default || scope.PeriodEnd < scope.PeriodStart ||
            scope.ClassIds is null || scope.MealTypes is null || scope.ClassIds.Count == 0 || scope.MealTypes.Count == 0 ||
            scope.ClassIds.Any(id => id == Guid.Empty) || scope.MealTypes.Any(string.IsNullOrWhiteSpace) ||
            scope.MealTypes.Any(type => type != type.Trim()) ||
            scope.ClassIds.Distinct().Count() != scope.ClassIds.Count ||
            scope.MealTypes.Distinct(StringComparer.Ordinal).Count() != scope.MealTypes.Count)
            Fail(DraftErrorCode.InvalidScope, "scope", "Period and unique nonempty class and meal selections are required.");

        var selectedClasses = scope.ClassIds.ToHashSet();
        var selectedTypes = scope.MealTypes.ToHashSet(StringComparer.Ordinal);
        var settlements = new Dictionary<MealKey, DraftSettlement>();
        var settlementIds = new HashSet<Guid>();
        var settlementVersions = new HashSet<(MealKey, int)>();
        var mealMetadata = new Dictionary<Guid, (DateOnly Date, string Type)>();
        foreach (var row in input.Settlements)
        {
            if (row is null) Fail(DraftErrorCode.InvalidStructure, "settlements", "Null settlement row.");
            CheckMeal(row.MealDayId, row.Date, row.MealType, row.ClassId, scope, selectedClasses, selectedTypes, mealMetadata);
            CheckId(row.VersionId, "settlement.versionId");
            if (row.Version < 1) Fail(DraftErrorCode.InvalidVersion, "settlement.version", "Version must be positive.");
            if (string.IsNullOrWhiteSpace(row.SettledBy) || row.SettledAt == default)
                Fail(DraftErrorCode.InvalidSource, "settlement.provenance", "Settlement actor and time are required.");
            if (row.SettledPortions < 0) Fail(DraftErrorCode.InvalidQuantity, "settlement.settledPortions", "Portions cannot be negative.");
            if (!settlementIds.Add(row.VersionId) || !settlementVersions.Add((new(row.MealDayId, row.ClassId), row.Version)))
                Fail(DraftErrorCode.DuplicateVersion, "settlements", "Settlement identity or meal/class version is duplicated.");
            var key = new MealKey(row.MealDayId, row.ClassId);
            if (!settlements.TryGetValue(key, out var current) || row.Version > current.Version)
                settlements[key] = row;
        }

        var servings = new Dictionary<MealKey, DraftServing>();
        var servingIds = new HashSet<Guid>();
        var servingVersions = new HashSet<(MealKey, int)>();
        foreach (var row in input.Servings)
        {
            if (row is null) Fail(DraftErrorCode.InvalidStructure, "servings", "Null serving row.");
            CheckMeal(row.MealDayId, row.Date, row.MealType, row.ClassId, scope, selectedClasses, selectedTypes, mealMetadata);
            CheckId(row.VersionId, "serving.versionId");
            CheckId(row.RecordedById, "serving.recordedById");
            if (row.RecordedAt == default)
                Fail(DraftErrorCode.InvalidSource, "serving.recordedAt", "Serving time is required.");
            if (row.Version < 1) Fail(DraftErrorCode.InvalidVersion, "serving.version", "Version must be positive.");
            if (row.ServedPortions < 0) Fail(DraftErrorCode.InvalidQuantity, "serving.servedPortions", "Portions cannot be negative.");
            if (!servingIds.Add(row.VersionId) || !servingVersions.Add((new(row.MealDayId, row.ClassId), row.Version)))
                Fail(DraftErrorCode.DuplicateVersion, "servings", "Serving identity or meal/class version is duplicated.");
            var key = new MealKey(row.MealDayId, row.ClassId);
            if (!servings.TryGetValue(key, out var current) || row.Version > current.Version)
                servings[key] = row;
        }

        if (settlements.Count == 0)
            Fail(DraftErrorCode.MissingSettlement, "settlements", "Selected meals require settlement rows.");
        if (servings.Count == 0)
            Fail(DraftErrorCode.MissingServing, "servings", "Selected meals require actual serving rows.");
        if (settlements.Keys.Except(servings.Keys).Any())
            Fail(DraftErrorCode.MissingServing, "servings", "A selected settled meal/class has no actual serving.");
        if (servings.Keys.Except(settlements.Keys).Any())
            Fail(DraftErrorCode.MissingSettlement, "settlements", "A selected actual serving has no settlement.");

        var dishIds = new HashSet<Guid>();
        var useIds = new HashSet<Guid>();
        var allocationIds = new HashSet<Guid>();
        var sources = new Dictionary<Guid, (Guid SupplierRevisionId, string SupplierName, string? SupplierReference, DateOnly ReferenceDate)>();
        var meals = settlements.Values.OrderBy(s => s.Date).ThenBy(s => s.MealType, StringComparer.Ordinal)
            .ThenBy(s => s.ClassId).ThenBy(s => s.MealDayId).Select(s =>
            {
                var serving = servings[new(s.MealDayId, s.ClassId)];
                if (serving.Dishes is null || serving.Dishes.Count == 0)
                    Fail(DraftErrorCode.MissingServing, "serving.dishes", "Actual serving requires at least one served dish.");
                var dishes = serving.Dishes.Select(d => BuildDish(d, dishIds, useIds, allocationIds, sources))
                    .OrderBy(d => d.Id).ToArray();
                return new DraftMealLine(s.MealDayId, s.Date, s.MealType, s.ClassId,
                    s.VersionId, s.Version, s.SettledPortions, s.SettledBy, s.SettledAt, serving.VersionId, serving.Version,
                    serving.ServedPortions, serving.RecordedById, serving.RecordedAt, Array.AsReadOnly(dishes));
            }).ToArray();
        return new(DraftState.Draft,
            new(scope.PeriodStart, scope.PeriodEnd, Array.AsReadOnly(scope.ClassIds.Order().ToArray()),
                Array.AsReadOnly(scope.MealTypes.Order(StringComparer.Ordinal).ToArray())),
            checked(meals.Sum(m => m.SettledPortions)), checked(meals.Sum(m => m.ServedPortions)),
            meals.SelectMany(m => m.Dishes).SelectMany(d => d.IngredientUses).Any(u => u.SourceGap is not null),
            meals.SelectMany(m => m.Dishes).SelectMany(d => d.IngredientUses).Any(u => u.NutrientVersionId is null),
            Array.AsReadOnly(meals));
    }

    private static DraftDishLine BuildDish(DraftServedDish dish, HashSet<Guid> dishIds,
        HashSet<Guid> useIds, HashSet<Guid> allocationIds,
        Dictionary<Guid, (Guid SupplierRevisionId, string SupplierName, string? SupplierReference, DateOnly ReferenceDate)> sources)
    {
        if (dish is null || dish.IngredientUses is null || dish.IngredientUses.Count == 0)
            Fail(DraftErrorCode.InvalidStructure, "dish.ingredientUses", "A served dish requires actual ingredient uses.");
        CheckId(dish.Id, "dish.id");
        CheckId(dish.RecipeVersionId, "dish.recipeVersionId");
        if (!dishIds.Add(dish.Id)) Fail(DraftErrorCode.ConflictingReference, "dish.id", "Dish ID is reused.");
        var uses = dish.IngredientUses.Select(u => BuildUse(u, useIds, allocationIds, sources)).OrderBy(u => u.Id).ToArray();
        return new(dish.Id, dish.RecipeVersionId, Array.AsReadOnly(uses));
    }

    private static DraftUseLine BuildUse(DraftIngredientUse use, HashSet<Guid> useIds, HashSet<Guid> allocationIds,
        Dictionary<Guid, (Guid SupplierRevisionId, string SupplierName, string? SupplierReference, DateOnly ReferenceDate)> sources)
    {
        if (use is null || use.Allocations is null)
            Fail(DraftErrorCode.InvalidStructure, "use.allocations", "Actual use and allocations are required.");
        CheckId(use.Id, "use.id");
        CheckId(use.IngredientId, "use.ingredientId");
        if (use.NutrientVersionId == Guid.Empty)
            Fail(DraftErrorCode.InvalidIdentity, "use.nutrientVersionId", "Nutrient version ID cannot be empty.");
        if (!useIds.Add(use.Id)) Fail(DraftErrorCode.ConflictingReference, "use.id", "Use ID is reused.");
        var grams = Grams(use.Quantity, use.Unit, "use.quantity");
        var sourceIds = new HashSet<Guid>();
        var allocations = use.Allocations.Select(a =>
        {
            if (a is null) Fail(DraftErrorCode.InvalidStructure, "allocation", "Null source allocation.");
            CheckId(a.Id, "allocation.id");
            CheckId(a.SourceEntryVersionId, "allocation.sourceEntryVersionId");
            CheckId(a.SupplierRevisionId, "allocation.supplierRevisionId");
            if (!allocationIds.Add(a.Id) || !sourceIds.Add(a.SourceEntryVersionId))
                Fail(DraftErrorCode.ConflictingReference, "allocation", "Allocation or source entry version is duplicated within a use.");
            if (string.IsNullOrWhiteSpace(a.SupplierName) || a.ReferenceDate == default)
                Fail(DraftErrorCode.InvalidSource, "allocation.supplier", "Frozen supplier name and receipt date are required.");
            var snapshot = (a.SupplierRevisionId, a.SupplierName, a.SupplierReference, a.ReferenceDate);
            if (sources.TryGetValue(a.SourceEntryVersionId, out var prior) && prior != snapshot)
                Fail(DraftErrorCode.ConflictingReference, "allocation.sourceEntryVersionId",
                    "One physical source version has conflicting frozen supplier details.");
            sources[a.SourceEntryVersionId] = snapshot;
            return new DraftAllocationLine(a.Id, a.SourceEntryVersionId, a.SupplierRevisionId,
                a.SupplierName, a.SupplierReference, a.ReferenceDate, Grams(a.Quantity, a.Unit, "allocation.quantity"));
        }).OrderBy(a => a.SourceEntryVersionId).ThenBy(a => a.Id).ToArray();
        DraftGapLine? gap = null;
        if (use.SourceGap is { } sourceGap)
        {
            if (string.IsNullOrWhiteSpace(sourceGap.Reason))
                Fail(DraftErrorCode.InvalidSource, "use.sourceGap.reason", "Source gap requires a reason.");
            gap = new(Grams(sourceGap.Quantity, sourceGap.Unit, "use.sourceGap.quantity"), sourceGap.Reason);
        }
        if (Math.Abs(grams - checked(allocations.Sum(a => a.QuantityGrams) + (gap?.QuantityGrams ?? 0))) > 0.001m)
            Fail(DraftErrorCode.SourceBalance, "use", "Allocated grams plus explicit source gap must equal actual use within 0.001g.");
        return new(use.Id, use.IngredientId, use.NutrientVersionId, grams, Array.AsReadOnly(allocations), gap);
    }

    private static decimal Grams(decimal quantity, string unit, string field)
    {
        if (unit is not ("g" or "kg")) Fail(DraftErrorCode.UnsupportedUnit, field, "Only g and kg can be converted to grams.");
        if (quantity <= 0) Fail(DraftErrorCode.InvalidQuantity, field, "Actual quantity must be positive.");
        var grams = checked(quantity * (unit == "kg" ? 1000m : 1m));
        if (decimal.Round(grams, 3) != grams)
            Fail(DraftErrorCode.InvalidQuantity, field, "Quantity must be exact to 0.001g.");
        return grams;
    }

    private static void CheckMeal(Guid mealDayId, DateOnly date, string mealType, Guid classId, DraftScope scope,
        HashSet<Guid> classes, HashSet<string> types, Dictionary<Guid, (DateOnly, string)> metadata)
    {
        CheckId(mealDayId, "mealDayId");
        CheckId(classId, "classId");
        if (date < scope.PeriodStart || date > scope.PeriodEnd || !classes.Contains(classId) ||
            mealType is null || !types.Contains(mealType))
            Fail(DraftErrorCode.InvalidScope, "meal", "Supplied meal is outside the selected period, class or meal type.");
        if (metadata.TryGetValue(mealDayId, out var existing) && existing != (date, mealType))
            Fail(DraftErrorCode.ConflictingReference, "mealDayId", "Meal day ID has conflicting date or meal type.");
        metadata[mealDayId] = (date, mealType);
    }

    private static void CheckId(Guid id, string field)
    {
        if (id == Guid.Empty) Fail(DraftErrorCode.InvalidIdentity, field, "Version and provenance IDs must be nonempty.");
    }

    [DoesNotReturn]
    private static void Fail(DraftErrorCode code, string field, string message) =>
        throw new DraftCalculationException(code, field, message);
}
