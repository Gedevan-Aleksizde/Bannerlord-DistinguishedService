using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;

namespace DistinguishedServiceRedux
{
    internal static class PromotedHeroRescueDialogs
    {
        internal static void AddDialogs(CampaignGameStarter starter)
        {
            // Native rescue greetings cover lords and the player's companions only.
            // Reuse its choice/acknowledgement chain so the native release consequence
            // ends captivity before PlayerEncounter checks for remaining prisoners.
            starter.AddDialogLine(
                "dsr_liberate_foreign_wanderer",
                "start",
                "liberate_player_choice",
                GameTexts.FindText("DistServ_dialog", "rescue").ToString(),
                CanRescueConversationHero,
                null,
                100);
        }

        internal static bool CanRescueConversationHero()
        {
            if (Campaign.Current.CurrentConversationContext != ConversationContext.FreeOrCapturePrisonerHero)
                return false;

            Hero hero = Hero.OneToOneConversationHero;
            return hero != null
                && hero.IsPrisoner
                && hero.Occupation == Occupation.Wanderer
                && hero.Clan != null
                && hero.Clan != Clan.PlayerClan
                && hero.PartyBelongedToAsPrisoner != PartyBase.MainParty;
        }
    }
}
