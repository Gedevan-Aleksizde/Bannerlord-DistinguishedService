using MathNet.Numerics.Random;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Extensions;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace DistinguishedServiceRedux.ext
{
    public static class HeroExt
    {
        public static void CheckInitialLevel(this Hero hero)
        {
            hero.SetupDefaultPoints();
            hero.SetInitialLevelFromSkills();
            hero.CheckLevel();
            hero.SetInitialFocusAndAttributePoints();
        }
        public static void SetupDefaultPoints(this Hero hero)
        {
            hero.HeroDeveloper.UnspentFocusPoints = (hero.Level - 1) * Campaign.Current.Models.CharacterDevelopmentModel.FocusPointsPerLevel + Campaign.Current.Models.CharacterDevelopmentModel.FocusPointsAtStart;
            hero.HeroDeveloper.UnspentAttributePoints = (hero.Level - 1) / Campaign.Current.Models.CharacterDevelopmentModel.LevelsPerAttributePoint + Campaign.Current.Models.CharacterDevelopmentModel.AttributePointsAtStart;
        }
        public static void SetInitialLevelFromSkills(this Hero hero)
        {
            int b = (int)Skills.All.Sum((SkillObject s) => 2f * MathF.Pow(hero.GetSkillValue(s), 2.2f)) - 2000;
            // hero.HeroDeveloper.TotalXp = MathF.Max(1, b);
            hero.HeroDeveloper.SetInitialLevel(hero.Level);

        }
        public static void CheckLevel(this Hero hero)
        {
            bool flag = false;
            int totalXp = hero.HeroDeveloper.TotalXp;
            while (!flag)
            {
                int xpRequiredForLevel = hero.HeroDeveloper.GetXpRequiredForLevel(hero.Level + 1);
                if (xpRequiredForLevel != Campaign.Current.Models.CharacterDevelopmentModel.GetMaxSkillPoint() && totalXp >= xpRequiredForLevel)
                {
                    hero.Level++;
                }
                else
                {
                    flag = true;
                }
            }
        }
        public static void SetInitialFocusAndAttributePoints(this Hero hero)
        {
            foreach (CharacterAttribute item in Attributes.All)
            {
                int attributeValue = hero.GetAttributeValue(item);
                hero.HeroDeveloper.UnspentAttributePoints -= attributeValue;
                if (attributeValue == 0)
                {
                    hero.HeroDeveloper.AddAttribute(item, 1);
                }
            }
            if (hero.HeroDeveloper.UnspentAttributePoints < 0) hero.HeroDeveloper.UnspentAttributePoints = 0;

            foreach (SkillObject item2 in Skills.All)
            {
                hero.HeroDeveloper.UnspentFocusPoints -= hero.HeroDeveloper.GetFocus(item2);
                hero.HeroDeveloper.InitializeSkillXp(item2);
            }
            if (hero.HeroDeveloper.UnspentFocusPoints < 0)
            {
                hero.HeroDeveloper.UnspentFocusPoints = 0;
            }
        }
        public static MBReadOnlyList<PerkObject> GetOneAvailablePerkForEachPerkPair(this Hero hero)
        {
            MBList<PerkObject> mBList = new();
            foreach (PerkObject item in PerkObject.All)
            {
                SkillObject skill = item.Skill;
                if ((float)hero.GetSkillValue(skill) >= item.RequiredSkillValue && !hero.GetPerkValue(item) && (item.AlternativePerk == null || !hero.GetPerkValue(item.AlternativePerk)) && !mBList.Contains(item.AlternativePerk))
                {
                    mBList.Add(item);
                }
            }

            return mBList;
        }
        public static void DevelopCharacterStats(this Hero hero)
        {
            hero.DistributeUnspentAttributePoints();
            hero.DistributeUnspentFocusPoints();
            hero.SelectPerks();
        }
        /// <summary>
        /// distribute all unspent attribute points ordered by maximal of the related skill points
        /// </summary>
        /// <param name="hero"></param>
        private static void DistributeUnspentAttributePoints(this Hero hero)
        {
            while (hero.HeroDeveloper.UnspentAttributePoints > 0)
            {
                CharacterAttribute? characterAttribute = null;
                float previousMaxValue = float.MinValue;
                foreach (CharacterAttribute attr in Attributes.All)
                {
                    int attributeValue = hero.GetAttributeValue(attr);
                    if (attributeValue >= Campaign.Current.Models.CharacterDevelopmentModel.MaxAttribute)
                    {
                        continue;
                    }
                    float value = 0f;
                    if (attributeValue == 0)
                    {
                        value = float.MaxValue;
                    }
                    else
                    {
                        foreach (SkillObject skill in Skills.All.Where(x => new List<CharacterAttribute>(x.Attributes).Contains(attr)))
                        {
                            float skillPointMargin = MathF.Max(0f, (float)(75 + hero.GetSkillValue(skill)) - Campaign.Current.Models.CharacterDevelopmentModel.CalculateLearningLimit(hero.CharacterAttributes, hero.HeroDeveloper.GetFocus(skill), skill).ResultNumber);
                            value += skillPointMargin;
                        }
                        int maxOtherAttibute = 1;
                        foreach (CharacterAttribute attr2 in Attributes.All)
                        {
                            if (attr2 != attr)
                            {
                                int attributeValue2 = hero.GetAttributeValue(attr2);
                                if (maxOtherAttibute < attributeValue2)
                                {
                                    maxOtherAttibute = attributeValue2;
                                }
                            }
                        }
                        float relativeAttributeFactor = MathF.Sqrt((float)maxOtherAttibute / (float)attributeValue);
                        value *= relativeAttributeFactor;
                    }
                    if (value > previousMaxValue)
                    {
                        previousMaxValue = value;
                        characterAttribute = attr;
                    }
                }
                if (characterAttribute != null)
                {
                    hero.HeroDeveloper.AddAttribute(characterAttribute, 1);
                    continue;
                }
                break;
            }
        }
        /// <summary>
        /// Distribute all the unspent focus points depending on the skill learning limits
        /// </summary>
        /// <param name="hero"></param>
        private static void DistributeUnspentFocusPoints(this Hero hero)
        {
            while (hero.HeroDeveloper.UnspentFocusPoints > 0)
            {
                SkillObject? skillObject = null;
                float num = float.MinValue;
                foreach (SkillObject so in Skills.All)
                {
                    if (hero.HeroDeveloper.CanAddFocusToSkill(so))
                    {
                        int focus = hero.HeroDeveloper.GetFocus(so);
                        float num2 = (float)hero.GetSkillValue(so) - Campaign.Current.Models.CharacterDevelopmentModel.CalculateLearningLimit(hero.CharacterAttributes, focus, so).ResultNumber;
                        if (num2 > num)
                        {
                            num = num2;
                            skillObject = so;
                        }
                    }
                }
                if (skillObject != null)
                {
                    hero.HeroDeveloper.AddFocus(skillObject, 1);
                    continue;
                }
                break;
            }
        }
        private static void SelectPerks(this Hero hero)
        {
            foreach (PerkObject item in hero.GetOneAvailablePerkForEachPerkPair())
            {
                if (item.AlternativePerk != null)
                {
                    if (new MersenneTwister().NextDouble() < 0.5f)
                    {
                        hero.HeroDeveloper.AddPerk(item);
                    }
                    else
                    {
                        hero.HeroDeveloper.AddPerk(item.AlternativePerk);
                    }
                }
                else
                {
                    hero.HeroDeveloper.AddPerk(item);
                }
            }
        }
    }
}
