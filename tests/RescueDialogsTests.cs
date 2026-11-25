// Run with: dotnet run --project tests/RescueDialogs.Tests.csproj
// Minimal game API doubles keep the regression checks independent of native DLLs.
using System;
using DistinguishedServiceRedux;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.Party;

internal static class RescueDialogsTests
{
    private static int checks;

    private static void Assert(bool condition, string message)
    {
        checks++;
        if (!condition) throw new Exception(message);
    }

    private static Hero ForeignPrisoner()
    {
        Campaign.Current.CurrentConversationContext = ConversationContext.FreeOrCapturePrisonerHero;
        var hero = new Hero
        {
            IsPrisoner = true,
            Occupation = Occupation.Wanderer,
            Clan = new Clan(),
            PartyBelongedToAsPrisoner = new PartyBase()
        };
        Hero.OneToOneConversationHero = hero;
        return hero;
    }

    public static void Main()
    {
        var starter = new CampaignGameStarter();
        PromotedHeroRescueDialogs.AddDialogs(starter);
        Assert(starter.Id == "dsr_liberate_foreign_wanderer", "Register a distinct rescue greeting");
        Assert(starter.Input == "start" && starter.Output == "liberate_player_choice",
            "A rescued foreign wanderer must reach native release/capture choices, not close_window");
        Assert(starter.Text == "DistServ_dialog.rescue", "Use the external localized greeting");
        Assert(starter.Priority > 0, "The rescue greeting must take precedence over native fallback");
        Assert(starter.Consequence == null, "Do not release a hero before the player makes a choice");

        var hero = ForeignPrisoner();
        Assert(starter.Condition(), "A foreign promoted prisoner needs a rescue route");
        Assert(hero.IsPrisoner, "Evaluating a greeting must not mutate captivity");

        hero.Clan = Clan.PlayerClan;
        Assert(!starter.Condition(), "Preserve the player's native companion rescue conversation");

        hero = ForeignPrisoner();
        hero.Occupation = Occupation.Lord;
        Assert(!starter.Condition(), "Preserve the native lord rescue conversation");

        hero = ForeignPrisoner();
        hero.IsPrisoner = false;
        Assert(!starter.Condition(), "A released hero must no longer enter this conversation");

        hero = ForeignPrisoner();
        hero.PartyBelongedToAsPrisoner = PartyBase.MainParty;
        Assert(!starter.Condition(), "Do not treat the player's own prisoners as rescued captives");

        hero = ForeignPrisoner();
        hero.Clan = null;
        Assert(!starter.Condition(), "Do not redirect unassigned wanderers into clan-based native dialogue");

        ForeignPrisoner();
        Hero.OneToOneConversationHero = null;
        Assert(!starter.Condition(), "Non-hero conversations must be ignored safely");

        foreach (var context in new[] { ConversationContext.Default, ConversationContext.CapturedLord, ConversationContext.PartyEncounter })
        {
            ForeignPrisoner();
            Campaign.Current.CurrentConversationContext = context;
            Assert(!starter.Condition(), "Preserve normal/captured-enemy dialogue: " + context);
        }

        Console.WriteLine("PASS: " + checks + " rescue dialogue regression checks");
    }
}

namespace TaleWorlds.CampaignSystem.Conversation
{
    public enum ConversationContext { Default, FreeOrCapturePrisonerHero, CapturedLord, PartyEncounter }
}

namespace TaleWorlds.CampaignSystem.Party
{
    public class PartyBase { public static PartyBase MainParty = new PartyBase(); }
}

namespace TaleWorlds.CampaignSystem
{
    public enum Occupation { Lord, Wanderer }
    public class Clan { public static Clan PlayerClan = new Clan(); }
    public class Hero
    {
        public static Hero OneToOneConversationHero;
        public bool IsPrisoner;
        public Occupation Occupation;
        public Clan Clan;
        public PartyBase PartyBelongedToAsPrisoner;
    }
    public class Campaign
    {
        public static Campaign Current = new Campaign();
        public ConversationContext CurrentConversationContext;
    }
    public class CampaignGameStarter
    {
        public string Id, Input, Output, Text;
        public int Priority;
        public Func<bool> Condition;
        public Action Consequence;
        public void AddDialogLine(string id, string input, string output, string text,
            Func<bool> condition, Action consequence, int priority)
        {
            Id = id; Input = input; Output = output; Text = text;
            Condition = condition; Consequence = consequence; Priority = priority;
        }
    }
}

namespace TaleWorlds.Core
{
    public static class GameTexts
    {
        public static object FindText(string id, string variation) => id + "." + variation;
    }
}
