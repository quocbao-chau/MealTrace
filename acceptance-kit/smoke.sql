DO $$ BEGIN
 IF (SELECT count(*) FROM "__EFMigrationsHistory") <> 30 THEN RAISE EXCEPTION 'migration count'; END IF;
 IF (SELECT count(*) FROM "ServingVersions" WHERE "ServingId"='00000000-0000-0000-0000-000000000121') <> 2 THEN RAISE EXCEPTION 'serving history'; END IF;
 IF (SELECT count(*) FROM "SourceAllocations" WHERE "IngredientUseId"='00000000-0000-0000-0000-000000000127') <> 2 THEN RAISE EXCEPTION 'split sources'; END IF;
 IF (SELECT sum("Quantity") FROM "SourceAllocations" WHERE "IngredientUseId"='00000000-0000-0000-0000-000000000127') <> 1000 THEN RAISE EXCEPTION 'source balance'; END IF;
 IF (SELECT "MissingQuantity" FROM "IngredientUses" WHERE "Id"='00000000-0000-0000-0000-000000000126') <> 400 THEN RAISE EXCEPTION 'explicit gap'; END IF;
 IF (SELECT count(*) FROM "IngredientVersions" WHERE "IngredientId"='00000000-0000-0000-0000-000000000108') <> 2 THEN RAISE EXCEPTION 'nutrient pins'; END IF;
 IF (SELECT count(*) FROM "IngredientSourceEntryVersions" WHERE "SourceEntryId"='00000000-0000-0000-0000-000000000116') <> 2 THEN RAISE EXCEPTION 'physical source correction'; END IF;
 IF (SELECT count(*) FROM "SourceAllocations" WHERE "SourceEntryVersionId"='00000000-0000-0000-0000-000000000131') <> 1 THEN RAISE EXCEPTION 'corrected source pin'; END IF;
 IF (SELECT "PriorVersionId" FROM "ServingVersions" WHERE "Id"='00000000-0000-0000-0000-000000000123') <> '00000000-0000-0000-0000-000000000122' THEN RAISE EXCEPTION 'serving prior link'; END IF;
 IF (SELECT count(*) FROM "MonthlyReports") <> 0 THEN RAISE EXCEPTION 'API lifecycle must start empty'; END IF;
END $$;
SELECT 'SMOKE PASS';
