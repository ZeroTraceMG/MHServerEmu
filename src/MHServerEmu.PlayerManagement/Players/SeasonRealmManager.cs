using MHServerEmu.Core.System;
using MHServerEmu.DatabaseAccess;
using MHServerEmu.DatabaseAccess.Models;

namespace MHServerEmu.PlayerManagement.Players
{
    public static class SeasonRealmManager
    {
        private static readonly IdGenerator PlayerIdGenerator = new(IdType.Player, 0);

        public static IReadOnlyList<DBRealmProfile> GetRealmProfiles(DBAccount account)
        {
            List<DBRealmProfile> realmProfiles = new();
            IDBManager.Instance.GetRealmProfiles(account.Id, realmProfiles);
            return realmProfiles;
        }

        public static DBRealmProfile GetOrCreateEternalRealm(DBAccount account)
        {
            if (IDBManager.Instance.TryGetRealmProfile(account.Id, RealmType.Eternal, null, out DBRealmProfile realmProfile))
                return realmProfile;

            realmProfile = new(account.Id, RealmType.Eternal, null, "Eternal", account.Id);
            IDBManager.Instance.InsertRealmProfile(realmProfile);
            IDBManager.Instance.TryGetRealmProfile(account.Id, RealmType.Eternal, null, out realmProfile);
            return realmProfile;
        }

        public static bool SetActiveRealm(DBAccount account, RealmType realmType, string seasonId = null)
        {
            if (account == null)
                return false;

            DBRealmProfile realmProfile = null;

            if (realmType == RealmType.Eternal)
            {
                realmProfile = GetOrCreateEternalRealm(account);
                seasonId = null;
            }
            else if (string.IsNullOrWhiteSpace(seasonId) == false)
            {
                if (IDBManager.Instance.TryGetRealmProfile(account.Id, RealmType.Seasonal, seasonId, out realmProfile) == false)
                    return false;
            }

            if (realmProfile == null)
                return false;

            account.ActiveRealmProfileId = realmProfile.RealmProfileId;
            account.ActiveRealmType = realmProfile.RealmType;
            account.ActiveSeasonId = realmProfile.SeasonId;
            return true;
        }

        public static DBRealmProfile ResolveActiveRealm(DBAccount account)
        {
            if (account == null)
                return null;

            if (account.ActiveRealmProfileId.HasValue)
            {
                foreach (DBRealmProfile realmProfile in GetRealmProfiles(account))
                {
                    if (realmProfile.RealmProfileId == account.ActiveRealmProfileId.Value)
                        return realmProfile;
                }
            }

            if (account.ActiveRealmType == RealmType.Seasonal && string.IsNullOrWhiteSpace(account.ActiveSeasonId) == false)
            {
                if (IDBManager.Instance.TryGetRealmProfile(account.Id, RealmType.Seasonal, account.ActiveSeasonId, out DBRealmProfile seasonalRealmProfile))
                    return seasonalRealmProfile;
            }

            DBRealmProfile eternalRealmProfile = GetOrCreateEternalRealm(account);
            account.ActiveRealmProfileId = eternalRealmProfile?.RealmProfileId;
            account.ActiveRealmType = RealmType.Eternal;
            account.ActiveSeasonId = null;
            return eternalRealmProfile;
        }

        public static DBRealmProfile CreateSeasonalRealm(DBAccount account, DBSeasonDefinition seasonDefinition, string displayName = null)
        {
            if (seasonDefinition == null)
                return null;

            if (IDBManager.Instance.TryGetRealmProfile(account.Id, RealmType.Seasonal, seasonDefinition.SeasonId, out DBRealmProfile existingRealmProfile))
                return existingRealmProfile;

            long seasonalPlayerDbGuid = unchecked((long)PlayerIdGenerator.Generate());
            DBRealmProfile realmProfile = new(account.Id, RealmType.Seasonal, seasonDefinition.SeasonId, displayName ?? seasonDefinition.Name, seasonalPlayerDbGuid);
            IDBManager.Instance.InsertRealmProfile(realmProfile);
            IDBManager.Instance.TryGetRealmProfile(account.Id, RealmType.Seasonal, seasonDefinition.SeasonId, out existingRealmProfile);
            return existingRealmProfile;
        }

        public static DBSeasonDefinition GetActiveSeasonDefinition()
        {
            foreach (DBSeasonDefinition seasonDefinition in GetSeasonDefinitions())
            {
                if (seasonDefinition?.Status?.Equals("active", StringComparison.OrdinalIgnoreCase) == true)
                    return seasonDefinition;
            }

            return null;
        }

        public static DBRealmProfile ResolveDefaultLoginRealm(DBAccount account)
        {
            if (account == null)
                return null;

            DBSeasonDefinition activeSeasonDefinition = GetActiveSeasonDefinition();
            if (activeSeasonDefinition != null)
            {
                DBRealmProfile seasonalRealmProfile = CreateSeasonalRealm(account, activeSeasonDefinition);
                if (seasonalRealmProfile != null)
                {
                    account.ActiveRealmProfileId = seasonalRealmProfile.RealmProfileId;
                    account.ActiveRealmType = seasonalRealmProfile.RealmType;
                    account.ActiveSeasonId = seasonalRealmProfile.SeasonId;
                    return seasonalRealmProfile;
                }
            }

            DBRealmProfile eternalRealmProfile = GetOrCreateEternalRealm(account);
            account.ActiveRealmProfileId = eternalRealmProfile?.RealmProfileId;
            account.ActiveRealmType = RealmType.Eternal;
            account.ActiveSeasonId = null;
            return eternalRealmProfile;
        }

        public static IReadOnlyList<DBSeasonDefinition> GetSeasonDefinitions()
        {
            List<DBSeasonDefinition> seasonDefinitions = new();
            IDBManager.Instance.GetSeasonDefinitions(seasonDefinitions);
            return seasonDefinitions;
        }

        public static bool SaveSeasonDefinition(DBSeasonDefinition seasonDefinition)
        {
            return IDBManager.Instance.SaveSeasonDefinition(seasonDefinition);
        }
    }
}
