ALTER TABLE "Player" ADD COLUMN "RealmProfileId" INTEGER;

CREATE TABLE "SeasonDefinition" (
	"SeasonId"	TEXT NOT NULL UNIQUE,
	"Name"	TEXT NOT NULL,
	"Status"	TEXT NOT NULL,
	"Summary"	TEXT,
	"StartsAtUtc"	INTEGER NOT NULL,
	"EndsAtUtc"	INTEGER NOT NULL,
	"CreatedAtUtc"	INTEGER NOT NULL,
	"UpdatedAtUtc"	INTEGER NOT NULL,
	PRIMARY KEY("SeasonId")
);

CREATE TABLE "RealmProfile" (
	"RealmProfileId"	INTEGER NOT NULL UNIQUE,
	"AccountId"	INTEGER NOT NULL,
	"RealmType"	INTEGER NOT NULL,
	"SeasonId"	TEXT,
	"DisplayName"	TEXT,
	"PlayerDbGuid"	INTEGER,
	"CreatedAtUtc"	INTEGER NOT NULL,
	"LastPlayedAtUtc"	INTEGER NOT NULL,
	"MigrationState"	INTEGER NOT NULL,
	PRIMARY KEY("RealmProfileId")
);

CREATE INDEX "IX_Player_RealmProfileId" ON "Player" ("RealmProfileId");
CREATE INDEX "IX_RealmProfile_AccountId" ON "RealmProfile" ("AccountId");
CREATE UNIQUE INDEX "UX_RealmProfile_Account_Eternal" ON "RealmProfile" ("AccountId", "RealmType") WHERE "SeasonId" IS NULL;
CREATE UNIQUE INDEX "UX_RealmProfile_Account_Season" ON "RealmProfile" ("AccountId", "RealmType", "SeasonId") WHERE "SeasonId" IS NOT NULL;

INSERT INTO "RealmProfile" (
	"AccountId",
	"RealmType",
	"SeasonId",
	"DisplayName",
	"PlayerDbGuid",
	"CreatedAtUtc",
	"LastPlayedAtUtc",
	"MigrationState"
)
SELECT
	"Id",
	0,
	NULL,
	'Eternal',
	"Id",
	CAST(strftime('%s','now') AS INTEGER),
	0,
	0
FROM "Account";

UPDATE "Player"
SET "RealmProfileId" = (
	SELECT "RealmProfileId"
	FROM "RealmProfile"
	WHERE "RealmProfile"."AccountId" = "Player"."DbGuid"
	  AND "RealmProfile"."RealmType" = 0
	  AND "RealmProfile"."SeasonId" IS NULL
	LIMIT 1
);
