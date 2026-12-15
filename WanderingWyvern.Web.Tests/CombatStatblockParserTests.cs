using DhrMaes.WanderingWyvern.Core.Models;
using DhrMaes.WanderingWyvern.Core.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DhrMaes.WanderingWyvern.Web.Tests;

[TestClass]
public sealed class CombatStatblockParserTests
{
    private const string SampleHookHorrorStatblock = """
        # Hook Horror
        *Large monstrosity, unaligned*

        - **Armor Class:** 15 (natural armor)
        - **Hit Points:** 75 (10d10 + 20)
        - **Speed:** 30 ft., climb 30 ft.

        | STR | DEX | CON | INT | WIS | CHA |
        |:---:|:---:|:---:|:---:|:---:|:---:|
        | 18 (+4) | 10 (+0) | 15 (+2) | 6 (-2) | 12 (+1) | 7 (-2) |

        ### Eigenschappen
        - **Echolocation:** The hook horror can't use its blindsight while deafened.
        - **Keen Hearing:** The hook horror has advantage on Wisdom (Perception) checks that rely on hearing.

        ### Acties
        - **Multiattack:** The hook horror makes two hook attacks.
        - **Hook:** *Melee Weapon Attack:* +6 to hit, reach 10 ft., one target. *Hit:* 11 (2d6 + 4) piercing damage.

        ### Reacties
        - **Uncanny Screech:** When taking damage, the hook horror emits a piercing screech.
        """;

    [TestMethod]
    public void ExtractStats_ParsesAcHpAndSpeedCorrectly()
    {
        var (ac, hp, speed) = CombatStatblockParser.ExtractStats(SampleHookHorrorStatblock);

        Assert.AreEqual(15, ac);
        Assert.AreEqual(75, hp);
        Assert.AreEqual("30 ft., climb 30 ft", speed);
    }

    [TestMethod]
    public void ExtractActions_ExtractsActionsTraitsAndReactions()
    {
        var actions = CombatStatblockParser.ExtractActions(SampleHookHorrorStatblock);

        Assert.IsTrue(actions.Count >= 4);

        // Traits
        var echolocation = actions.FirstOrDefault(a => a.Name == "Echolocation");
        Assert.IsNotNull(echolocation);
        Assert.AreEqual("Eigenschap", echolocation.Type);

        // Multiattack
        var multiattack = actions.FirstOrDefault(a => a.Name == "Multiattack");
        Assert.IsNotNull(multiattack);
        Assert.AreEqual("Actie", multiattack.Type);

        // Hook attack with +6 to hit and 2d6 + 4 piercing damage
        var hook = actions.FirstOrDefault(a => a.Name == "Hook");
        Assert.IsNotNull(hook);
        Assert.AreEqual("Actie", hook.Type);
        Assert.AreEqual("+6 to hit", hook.AttackBonus);
        Assert.IsNotNull(hook.Damage);
        StringAssert.Contains(hook.Damage, "2d6 + 4");

        // Reaction
        var screech = actions.FirstOrDefault(a => a.Name == "Uncanny Screech");
        Assert.IsNotNull(screech);
        Assert.AreEqual("Reactie", screech.Type);
    }

    [TestMethod]
    public void Participant_ApplyDamageAndHealing_CalculatesHpAccurately()
    {
        var p = new CombatParticipant
        {
            Name = "Thorkel",
            MaxHp = 40,
            CurrentHp = 40,
            TempHp = 10,
            ArmorClass = 16
        };

        // 5 damage absorbed by TempHP
        p.ApplyDamage(5);
        Assert.AreEqual(5, p.TempHp);
        Assert.AreEqual(40, p.CurrentHp);

        // 10 damage: absorbs 5 TempHP, 5 HP loss
        p.ApplyDamage(10);
        Assert.AreEqual(0, p.TempHp);
        Assert.AreEqual(35, p.CurrentHp);
        Assert.AreEqual(87.5, p.GetHpPercentage());

        // Healing
        p.ApplyHealing(10);
        Assert.AreEqual(40, p.CurrentHp);

        // Toggle condition
        p.ToggleCondition("Poisoned");
        Assert.IsTrue(p.Conditions.Contains("Poisoned"));
        p.ToggleCondition("Poisoned");
        Assert.IsFalse(p.Conditions.Contains("Poisoned"));
    }

    [TestMethod]
    public void ExtractActions_ParsesDutchHeadingsAndSpells()
    {
        const string dutchSheet = """
            # Schimmel-Tovenaar
            - **AC:** 13
            - **HP:** 32

            ### Aanvallen
            - **Sporenstaf:** *Melee Weapon Attack:* +4 om te raken. *Raak:* 1d6 + 2 bludgeoning schade.

            ### Spreuken
            - **Sporenbom:** Werpt een bal vol giftige sporen binnen 30 ft.
            """;

        var actions = CombatStatblockParser.ExtractActions(dutchSheet);
        Assert.AreEqual(2, actions.Count);

        var staff = actions.FirstOrDefault(a => a.Name == "Sporenstaf");
        Assert.IsNotNull(staff);
        Assert.AreEqual("Actie", staff.Type);
        Assert.AreEqual("+4 to hit", staff.AttackBonus);
        StringAssert.Contains(staff.Damage, "1d6 + 2");

        var bomb = actions.FirstOrDefault(a => a.Name == "Sporenbom");
        Assert.IsNotNull(bomb);
        Assert.AreEqual("Spreuken", bomb.Type);
    }

    [TestMethod]
    public void ExtractActions_ParsesCampaignBulletedStatblocks()
    {
        const string campaignSheet = """
            # Hook Horror
            ## Statblock (5e)
            - **Grootte/Type:** Large Monstrosity, Neutral
            - **AC:** 15 (natuurlijke bepantsering) | **HP:** 75 (10d10 + 20) | **Speed:** 30 ft, Climb 30 ft
            - **Senses:** Blindsight 60 ft, Passieve Perception 15
            - **Echolocation:** Kan niet vertrouwen op Blindsight wanneer doof.
            - **Keen Hearing:** Advantage op gehoor-checks.
            - **Acties:**
              - *Multiattack:* Maakt twee Hook aanvallen.
              - *Hook:* Melee Weapon Attack: +6 to hit, reach 10 ft., 2d6 + 4 piercing damage.
            """;

        var ext = CombatStatblockParser.ExtractExtendedStats(campaignSheet);
        Assert.AreEqual(15, ext.ArmorClass);
        Assert.AreEqual(75, ext.HitPoints);
        Assert.AreEqual("30 ft, Climb 30 ft", ext.Speed);
        Assert.AreEqual("Large Monstrosity, Neutral", ext.CreatureType);
        Assert.AreEqual("Blindsight 60 ft, Passieve Perception 15", ext.Senses);

        var actions = CombatStatblockParser.ExtractActions(campaignSheet);
        Assert.AreEqual(4, actions.Count);

        var echolocation = actions.FirstOrDefault(a => a.Name == "Echolocation");
        Assert.IsNotNull(echolocation);
        Assert.AreEqual("Eigenschap", echolocation.Type);

        var multiattack = actions.FirstOrDefault(a => a.Name == "Multiattack");
        Assert.IsNotNull(multiattack);
        Assert.AreEqual("Actie", multiattack.Type);

        var hook = actions.FirstOrDefault(a => a.Name == "Hook");
        Assert.IsNotNull(hook);
        Assert.AreEqual("+6 to hit", hook.AttackBonus);
        StringAssert.Contains(hook.Damage, "2d6 + 4");
    }

    [TestMethod]
    public void Participant_DeathSaves_ResetWhenHealed()
    {
        var p = new CombatParticipant
        {
            Name = "Perseus",
            MaxHp = 25,
            CurrentHp = 0,
            DeathSaveSuccesses = 2,
            DeathSaveFailures = 1
        };

        Assert.IsTrue(p.IsDefeated);

        // Healing brings PC back and clears death saves
        p.ApplyHealing(5);
        Assert.AreEqual(5, p.CurrentHp);
        Assert.IsFalse(p.IsDefeated);
        Assert.AreEqual(0, p.DeathSaveSuccesses);
        Assert.AreEqual(0, p.DeathSaveFailures);
    }

    [TestMethod]
    public void CombatState_NextTurn_SkipsDeadMonstersAndAdvancesRound()
    {
        var hero = new CombatParticipant { Name = "Hero", IsPlayerCharacter = true, MaxHp = 20, CurrentHp = 20 };
        var goblin = new CombatParticipant { Name = "Goblin", IsPlayerCharacter = false, MaxHp = 10, CurrentHp = 0 };
        var orc = new CombatParticipant { Name = "Orc", IsPlayerCharacter = false, MaxHp = 15, CurrentHp = 15 };

        var combat = new CombatState
        {
            IsActive = true,
            Round = 1,
            ActiveParticipantIndex = 0,
            Participants = [hero, goblin, orc]
        };

        Assert.IsTrue(goblin.IsDead);

        // Skips dead Goblin and goes to Orc in Round 1
        var wrapped = combat.NextTurn();
        Assert.IsFalse(wrapped);
        Assert.AreEqual(1, combat.Round);
        Assert.AreEqual("Orc", combat.GetActiveParticipant()?.Name);

        // Wraps past end to Hero in Round 2
        wrapped = combat.NextTurn();
        Assert.IsTrue(wrapped);
        Assert.AreEqual(2, combat.Round);
        Assert.AreEqual("Hero", combat.GetActiveParticipant()?.Name);
    }

    [TestMethod]
    public void CombatState_NextTurn_KeepsDownedPcForDeathSaves_UntilThreeFailures()
    {
        var downedPc = new CombatParticipant
        {
            Name = "Perseus",
            IsPlayerCharacter = true,
            MaxHp = 20,
            CurrentHp = 0,
            DeathSaveFailures = 2
        };
        var monster = new CombatParticipant
        {
            Name = "Goblin",
            IsPlayerCharacter = false,
            MaxHp = 10,
            CurrentHp = 10
        };

        var combat = new CombatState
        {
            IsActive = true,
            Round = 1,
            ActiveParticipantIndex = 1,
            Participants = [downedPc, monster]
        };

        // PC with < 3 death save failures still gets a turn to roll death saves
        Assert.IsTrue(downedPc.IsDefeated);
        Assert.IsFalse(downedPc.IsDead);
        var wrapped = combat.NextTurn();
        Assert.IsTrue(wrapped);
        Assert.AreEqual(2, combat.Round);
        Assert.AreEqual("Perseus", combat.GetActiveParticipant()?.Name);

        // Once PC reaches 3 death save failures, they are dead and skipped
        downedPc.DeathSaveFailures = 3;
        Assert.IsTrue(downedPc.IsDead);

        combat.NextTurn(); // moves to Goblin
        Assert.AreEqual("Goblin", combat.GetActiveParticipant()?.Name);

        wrapped = combat.NextTurn(); // skips dead Perseus, wraps to Goblin in Round 3
        Assert.IsTrue(wrapped);
        Assert.AreEqual(3, combat.Round);
        Assert.AreEqual("Goblin", combat.GetActiveParticipant()?.Name);
    }

    [TestMethod]
    public void CombatState_PreviousTurn_SkipsDeadParticipants()
    {
        var deadGoblin = new CombatParticipant { Name = "Dead Goblin", IsPlayerCharacter = false, MaxHp = 10, CurrentHp = 0 };
        var hero = new CombatParticipant { Name = "Hero", IsPlayerCharacter = true, MaxHp = 20, CurrentHp = 20 };
        var deadOrc = new CombatParticipant { Name = "Dead Orc", IsPlayerCharacter = false, MaxHp = 15, CurrentHp = 0 };
        var mage = new CombatParticipant { Name = "Mage", IsPlayerCharacter = true, MaxHp = 12, CurrentHp = 12 };

        var combat = new CombatState
        {
            IsActive = true,
            Round = 2,
            ActiveParticipantIndex = 1, // Hero
            Participants = [deadGoblin, hero, deadOrc, mage]
        };

        // Previous from Hero in Round 2 skips Dead Goblin and Dead Orc, landing on Mage in Round 1
        combat.PreviousTurn();
        Assert.AreEqual(1, combat.Round);
        Assert.AreEqual("Mage", combat.GetActiveParticipant()?.Name);

        // Previous from Mage in Round 1 skips Dead Orc, landing on Hero in Round 1
        combat.PreviousTurn();
        Assert.AreEqual(1, combat.Round);
        Assert.AreEqual("Hero", combat.GetActiveParticipant()?.Name);

        // Previous from Hero in Round 1 does not move to Dead Goblin or Round 0
        combat.PreviousTurn();
        Assert.AreEqual(1, combat.Round);
        Assert.AreEqual("Hero", combat.GetActiveParticipant()?.Name);
    }

    [TestMethod]
    public void CombatState_NextTurn_DoesNotHangWhenAllParticipantsAreDead()
    {
        var goblin = new CombatParticipant { Name = "Goblin", IsPlayerCharacter = false, MaxHp = 10, CurrentHp = 0 };
        var combat = new CombatState
        {
            IsActive = true,
            Round = 1,
            ActiveParticipantIndex = 0,
            Participants = [goblin]
        };

        var wrapped = combat.NextTurn();
        Assert.IsTrue(wrapped);
        Assert.AreEqual(2, combat.Round);
        Assert.AreEqual(0, combat.ActiveParticipantIndex);
    }
}
