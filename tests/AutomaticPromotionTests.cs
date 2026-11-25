// Run with: dotnet run --project tests/AutomaticPromotion.Tests.csproj
// Compile the production event handlers with minimal game API doubles.
using System;
using System.Collections.Generic;
using DistinguishedServiceRedux;
using DistinguishedServiceRedux.settings;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;

internal static class AutomaticPromotionTests
{
    private static int checks;
    private static readonly CharacterObject Before = new CharacterObject();
    private static readonly CharacterObject After = new CharacterObject();

    private static PromotionManager Reset(int soldiers, int slots = 10)
    {
        Settings.Instance = new Settings { UpgradeToHero = true };
        Clan.PlayerClan = new Clan { CompanionLimit = slots };
        MobileParty.MainParty = new MobileParty();
        MobileParty.MainParty.MemberRoster.Count = soldiers;
        After.Qualified = true;
        return new PromotionManager();
    }

    private static void AssertState(PromotionManager manager, int heroes, int soldiers, string scenario)
    {
        checks++;
        var roster = MobileParty.MainParty.MemberRoster;
        if (manager.CreatedHeroes != heroes || roster.Count != soldiers || roster.RemovalCalls != heroes)
            throw new Exception("Incorrect conversion: " + scenario);
    }

    public static void Main()
    {
        var pm = Reset(0);
        pm.UpgradeToHero(Before, After, 5);
        AssertState(pm, 0, 0, "upgraded troops all transferred/dismissed or upgraded further");

        pm = Reset(2);
        pm.UpgradeToHero(Before, After, 5);
        AssertState(pm, 2, 0, "only part of the upgrade history remains in the final party");

        pm = Reset(5);
        pm.UpgradeToHero(Before, After, 1);
        AssertState(pm, 1, 4, "never promote more than the reported upgrade count");

        pm = Reset(3, 1);
        pm.UpgradeToHero(Before, After, 3);
        AssertState(pm, 1, 2, "stop when the companion limit is reached");

        pm = Reset(3, 0);
        pm.UpgradeToHero(Before, After, 3);
        AssertState(pm, 0, 3, "full companion roster must not delete any soldiers");

        pm = Reset(3, 0);
        Settings.Instance.IgnoreCompanionLimit = true;
        pm.UpgradeToHero(Before, After, 3);
        AssertState(pm, 3, 0, "honor Ignore Companion Limit");

        pm = Reset(2);
        pm.SuccessfulCreationsBeforeFailure = 0;
        pm.UpgradeToHero(Before, After, 2);
        AssertState(pm, 0, 2, "failed hero creation must preserve the soldier");

        pm = Reset(3);
        pm.SuccessfulCreationsBeforeFailure = 1;
        pm.UpgradeToHero(Before, After, 3);
        AssertState(pm, 1, 2, "remove only successfully promoted soldiers");

        pm = Reset(2);
        After.Qualified = false;
        pm.UpgradeToHero(Before, After, 2);
        AssertState(pm, 0, 2, "unqualified destination troop");

        pm = Reset(2);
        pm.UpgradeToHero(Before, After, 0);
        pm.UpgradeToHero(Before, After, -1);
        AssertState(pm, 0, 2, "zero and negative event amounts");

        pm = Reset(2);
        Settings.Instance.UpgradeToHero = false;
        pm.UpgradeToHero(Before, After, 2);
        pm.RecruitAsHero(After, 2);
        AssertState(pm, 0, 2, "disabled option affects both event handlers immediately");
        Settings.Instance.UpgradeToHero = true;
        pm.UpgradeToHero(Before, After, 2);
        AssertState(pm, 2, 0, "option can be enabled in the same campaign");

        pm = Reset(1);
        pm.RecruitAsHero(After, 3);
        AssertState(pm, 1, 0, "recruitment also clamps to actual soldiers");

        pm = Reset(1);
        pm.UpgradeToHero(Before, After, 1);
        pm.UpgradeToHero(Before, After, 1);
        AssertState(pm, 1, 0, "a repeated event cannot consume an absent troop");

        pm = Reset(2);
        MobileParty.MainParty.MemberRoster.AfterRemoval = () => MobileParty.MainParty.MemberRoster.Count = 0;
        pm.UpgradeToHero(Before, After, 2);
        AssertState(pm, 1, 0, "recheck the live roster before each conversion");

        Console.WriteLine("PASS: " + checks + " automatic promotion scenarios");
    }
}

namespace DistinguishedServiceRedux
{
    partial class PromotionManager
    {
        public int CreatedHeroes;
        public int SuccessfulCreationsBeforeFailure = int.MaxValue;
        public static bool IsSoldierQualified(CharacterObject troop) => troop != null && troop.Qualified;
        public bool PromoteUnit(CharacterObject troop)
        {
            if (CreatedHeroes >= SuccessfulCreationsBeforeFailure) return false;
            CreatedHeroes++;
            Clan.PlayerClan.Companions.Add(new Hero());
            return true;
        }
    }
}

namespace DistinguishedServiceRedux.settings
{
    public class Settings
    {
        public static Settings Instance = new Settings();
        public bool UpgradeToHero;
        public bool IgnoreCompanionLimit;
    }
}

namespace TaleWorlds.CampaignSystem
{
    public class CharacterObject { public bool Qualified = true; }
    public class Hero { }
    public class Clan
    {
        public static Clan PlayerClan = new Clan();
        public List<Hero> Companions = new List<Hero>();
        public int CompanionLimit;
    }
}

namespace TaleWorlds.CampaignSystem.Party
{
    public class TroopRoster
    {
        public int Count;
        public int RemovalCalls;
        public Action AfterRemoval;
        public int GetTroopCount(CharacterObject troop) => Count;
        public void RemoveTroop(CharacterObject troop, int amount)
        {
            if (Count <= 0 || amount != 1) throw new Exception("Invalid troop removal");
            Count--;
            RemovalCalls++;
            AfterRemoval?.Invoke();
        }
    }
    public class MobileParty
    {
        public static MobileParty MainParty = new MobileParty();
        public TroopRoster MemberRoster = new TroopRoster();
    }
}
