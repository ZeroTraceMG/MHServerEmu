-- Initialize a new database file using the current schema version

PRAGMA user_version=7;
PRAGMA journal_mode=WAL;

CREATE TABLE "Account" (
	"Id"	INTEGER NOT NULL UNIQUE,
	"Email"	TEXT NOT NULL UNIQUE,
	"PlayerName"	TEXT NOT NULL UNIQUE,
	"PasswordHash"	BLOB NOT NULL,
	"Salt"	BLOB NOT NULL,
	"UserLevel"	INTEGER NOT NULL,
	"Flags"	INTEGER NOT NULL,
	PRIMARY KEY("Id")
);

CREATE TABLE "Player" (
	"DbGuid"	INTEGER NOT NULL UNIQUE,
	"RealmProfileId"	INTEGER,
	"ArchiveData"	BLOB,
	"StartTarget"	INTEGER,
	"AOIVolume"	INTEGER,
	"GazillioniteBalance"	INTEGER,
	"LastLogoutTime"	INTEGER,
	PRIMARY KEY("DbGuid")
);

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
	FOREIGN KEY("AccountId") REFERENCES "Account"("Id") ON DELETE CASCADE,
	FOREIGN KEY("SeasonId") REFERENCES "SeasonDefinition"("SeasonId") ON DELETE SET NULL,
	PRIMARY KEY("RealmProfileId")
);

CREATE TABLE "Avatar" (
	"DbGuid"	INTEGER NOT NULL UNIQUE,
	"ContainerDbGuid"	INTEGER,
	"InventoryProtoGuid"	INTEGER,
	"Slot"	INTEGER,
	"EntityProtoGuid"	INTEGER,
	"ArchiveData"	BLOB,
	FOREIGN KEY("ContainerDbGuid") REFERENCES "Player"("DbGuid") ON DELETE CASCADE,
	PRIMARY KEY("DbGuid")
);

CREATE TABLE "TeamUp" (
	"DbGuid"	INTEGER NOT NULL UNIQUE,
	"ContainerDbGuid"	INTEGER,
	"InventoryProtoGuid"	INTEGER,
	"Slot"	INTEGER,
	"EntityProtoGuid"	INTEGER,
	"ArchiveData"	BLOB,
	FOREIGN KEY("ContainerDbGuid") REFERENCES "Player"("DbGuid") ON DELETE CASCADE,
	PRIMARY KEY("DbGuid")
);

CREATE TABLE "Item" (
	"DbGuid"	INTEGER NOT NULL UNIQUE,
	"ContainerDbGuid"	INTEGER,
	"InventoryProtoGuid"	INTEGER,
	"Slot"	INTEGER,
	"EntityProtoGuid"	INTEGER,
	"ArchiveData"	BLOB,
	FOREIGN KEY("ContainerDbGuid") REFERENCES "Player"("DbGuid") ON DELETE CASCADE,
	FOREIGN KEY("ContainerDbGuid") REFERENCES "Avatar"("DbGuid") ON DELETE CASCADE,
	FOREIGN KEY("ContainerDbGuid") REFERENCES "TeamUp"("DbGuid") ON DELETE CASCADE,
	PRIMARY KEY("DbGuid")
);

CREATE TABLE "ControlledEntity" (
	"DbGuid"	INTEGER NOT NULL UNIQUE,
	"ContainerDbGuid"	INTEGER,
	"InventoryProtoGuid"	INTEGER,
	"Slot"	INTEGER,
	"EntityProtoGuid"	INTEGER,
	"ArchiveData"	BLOB,
	FOREIGN KEY("ContainerDbGuid") REFERENCES "Avatar"("DbGuid") ON DELETE CASCADE,
	PRIMARY KEY("DbGuid")
);

CREATE TABLE "Guild" (
	"Id"	INTEGER NOT NULL UNIQUE,
	"Name"	TEXT NOT NULL UNIQUE,
	"Motd"	TEXT NOT NULL,
	"CreatorDbGuid"	INTEGER,
	"CreationTime"	INTEGER,
	PRIMARY KEY("Id")
);

CREATE TABLE "GuildMember" (
	"PlayerDbGuid"	INTEGER NOT NULL UNIQUE,
	"GuildId"	INTEGER NOT NULL,
	"Membership"	INTEGER NOT NULL,
	FOREIGN KEY("PlayerDbGuid") REFERENCES "Account"("Id") ON DELETE CASCADE,
	FOREIGN KEY("GuildId") REFERENCES "Guild"("Id") ON DELETE CASCADE,
	PRIMARY KEY("PlayerDbGuid")
);

CREATE INDEX "IX_Avatar_ContainerDbGuid" ON "Avatar" ("ContainerDbGuid");
CREATE INDEX "IX_TeamUp_ContainerDbGuid" ON "TeamUp" ("ContainerDbGuid");
CREATE INDEX "IX_Item_ContainerDbGuid" ON "Item" ("ContainerDbGuid");
CREATE INDEX "IX_ControlledEntity_ContainerDbGuid" ON "ControlledEntity" ("ContainerDbGuid");
CREATE INDEX "IX_Player_RealmProfileId" ON "Player" ("RealmProfileId");
CREATE INDEX "IX_RealmProfile_AccountId" ON "RealmProfile" ("AccountId");
CREATE UNIQUE INDEX "UX_RealmProfile_Account_Eternal" ON "RealmProfile" ("AccountId", "RealmType") WHERE "SeasonId" IS NULL;
CREATE UNIQUE INDEX "UX_RealmProfile_Account_Season" ON "RealmProfile" ("AccountId", "RealmType", "SeasonId") WHERE "SeasonId" IS NOT NULL;
