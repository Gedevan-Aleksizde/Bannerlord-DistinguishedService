using System;
using DistinguishedServiceRedux.settings;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;

namespace DistinguishedServiceRedux
{
    partial class PromotionManager
    {
        public void RecruitAsHero(CharacterObject troop, int amount)
        {
            PromoteAvailableTroops(troop, amount);
        }

        public void UpgradeToHero(CharacterObject upgradeFromTroop, CharacterObject upgradeToTroop, int number)
        {
            // Upgrade events describe the screen's history, not its final roster.
            PromoteAvailableTroops(upgradeToTroop, number);
        }

        private void PromoteAvailableTroops(CharacterObject troop, int requestedCount)
        {
            var settings = Settings.Instance;
            if (settings == null || !settings.UpgradeToHero || requestedCount <= 0 || !IsSoldierQualified(troop))
                return;

            var roster = MobileParty.MainParty.MemberRoster;
            int count = Math.Min(requestedCount, roster.GetTroopCount(troop));
            for (int i = 0; i < count; i++)
            {
                if (roster.GetTroopCount(troop) <= 0)
                    break;
                if (!settings.IgnoreCompanionLimit && Clan.PlayerClan.Companions.Count >= Clan.PlayerClan.CompanionLimit)
                    break;
                if (!PromoteUnit(troop))
                    break;

                // Consume only soldiers whose replacement hero was actually created.
                roster.RemoveTroop(troop, 1);
            }
        }
    }
}
