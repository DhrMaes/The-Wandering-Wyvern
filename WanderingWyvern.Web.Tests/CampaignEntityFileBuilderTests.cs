using DhrMaes.WanderingWyvern.Core.Models;
using DhrMaes.WanderingWyvern.Core.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DhrMaes.WanderingWyvern.Web.Tests;

[TestClass]
public sealed class CampaignEntityFileBuilderTests
{
    [TestMethod]
    public void BuildNpcFiles_NamedNpc_CreatesFilesInOwnSubdirectory()
    {
        var files = CampaignEntityFileBuilder.BuildNpcFiles(
            folderName: "NPCs",
            title: "Robert",
            isNamedNpc: true,
            npcClass: "First Class (Rijk/Machtig)",
            npcJob: "Boekhandelaar",
            npcRace: "Mens",
            npcFaction: "De Harpers");

        CollectionAssert.AreEqual(
            new[]
            {
                "NPCs/robert/robert.md",
                "NPCs/robert/logboek.md",
                "NPCs/robert/robert.image-prompt.md"
            },
            files.Select(f => f.RelativePath).ToArray());

        var meta = EntityMetadataExtractor.Extract(files[0].Content, CampaignEntityType.Npc);
        Assert.IsTrue(meta.Any(m => m.Label == "Type" && m.Value == "Named"));
        Assert.IsTrue(meta.Any(m => m.Label == "Klasse" && m.Value == "First Class (Rijk/Machtig)"));
        Assert.IsTrue(meta.Any(m => m.Label == "Beroep" && m.Value == "Boekhandelaar"));
    }

    [TestMethod]
    public async Task BuildNpcFiles_GenericArchetype_CreatesFilesInOwnSubdirectory_AndIndexesAsSingleEntity()
    {
        var files = CampaignEntityFileBuilder.BuildNpcFiles(
            folderName: "NPCs",
            title: "Guardian of Peace",
            isNamedNpc: false,
            npcClass: "Second Class (Middenklasse)",
            npcJob: "Wachter");

        CollectionAssert.AreEqual(
            new[]
            {
                "NPCs/guardian-of-peace/guardian-of-peace.md",
                "NPCs/guardian-of-peace/guardian-of-peace.image-prompt.md"
            },
            files.Select(f => f.RelativePath).ToArray());

        var meta = EntityMetadataExtractor.Extract(files[0].Content, CampaignEntityType.Npc);
        Assert.IsTrue(meta.Any(m => m.Label == "Type" && m.Value == "Archetype"));

        var store = new InMemoryStore(files.ToDictionary(f => f.RelativePath, f => f.Content));
        var index = await new CampaignIndexBuilder().BuildAsync(store);

        Assert.AreEqual(1, index.Npcs.Count);
        Assert.AreEqual("NPCs/guardian-of-peace", index.Npcs[0].RelativeFolderPath);
        Assert.AreEqual("Guardian of Peace", index.Npcs[0].Title);
        Assert.AreEqual(2, index.Npcs[0].Documents.Count);
    }

    [TestMethod]
    public void FormatAbilityScore_FormatsPositiveZeroAndNegativeModifiers()
    {
        Assert.AreEqual("8 (-1)", CampaignEntityFileBuilder.FormatAbilityScore(8));
        Assert.AreEqual("9 (-1)", CampaignEntityFileBuilder.FormatAbilityScore(9));
        Assert.AreEqual("10 (+0)", CampaignEntityFileBuilder.FormatAbilityScore(10));
        Assert.AreEqual("11 (+0)", CampaignEntityFileBuilder.FormatAbilityScore(11));
        Assert.AreEqual("16 (+3)", CampaignEntityFileBuilder.FormatAbilityScore(16));
    }

    [TestMethod]
    public void BuildNpcAndPcFiles_WithStatblock_GenerateParseable5eMarkdown()
    {
        var statblock = new StatblockDefinition
        {
            CreatureType = "Medium humanoid (elf)",
            ArmorClass = "15 (studded leather)",
            HitPoints = "32 (5d8 + 10)",
            Speed = "35 ft.",
            Strength = 10,
            Dexterity = 16,
            Constitution = 14,
            Intelligence = 12,
            Wisdom = 13,
            Charisma = 8,
            Senses = "Darkvision 60 ft., Passive Perception 13",
            Traits = "Fey Ancestry: Advantage op saving throws tegen charmed.",
            Actions = "Rapier: Melee Weapon Attack: +5 to hit, reach 5 ft., one target. Hit: 1d8 + 3 piercing damage."
        };

        var npcFiles = CampaignEntityFileBuilder.BuildNpcFiles(
            folderName: "NPCs",
            title: "Elara",
            isNamedNpc: true,
            npcClass: "Second Class (Middenklasse)",
            npcJob: "Verkenner",
            statblock: statblock);

        var npcMarkdown = npcFiles[0].Content;
        Assert.IsFalse(npcMarkdown.Contains("## Vaardigheden / Stat block", StringComparison.Ordinal));
        StringAssert.Contains(npcMarkdown, "## Statblock (5e)");
        StringAssert.Contains(npcMarkdown, "| 10 (+0) | 16 (+3) | 14 (+2) | 12 (+1) | 13 (+1) | 8 (-1) |");

        var npcExt = CombatStatblockParser.ExtractExtendedStats(npcMarkdown);
        Assert.AreEqual(15, npcExt.ArmorClass);
        Assert.AreEqual(32, npcExt.HitPoints);
        Assert.AreEqual("35 ft", npcExt.Speed);
        Assert.AreEqual("Medium humanoid (elf)", npcExt.CreatureType);

        var npcActions = CombatStatblockParser.ExtractActions(npcMarkdown);
        Assert.IsTrue(npcActions.Any(a => a.Name == "Fey Ancestry" && a.Type == "Eigenschap"));
        Assert.IsTrue(npcActions.Any(a => a.Name == "Rapier" && a.AttackBonus == "+5 to hit"));

        var pcFiles = CampaignEntityFileBuilder.BuildPcFiles(
            folderName: "PCs",
            title: "Thorin",
            playerName: "Jan",
            pcRace: "Dwarf",
            pcClass: "Fighter",
            pcLevel: "4",
            statblock: statblock);

        Assert.AreEqual("PCs/thorin/thorin.md", pcFiles[0].RelativePath);
        StringAssert.Contains(pcFiles[0].Content, "## Statblock (5e)");
        var pcExt = CombatStatblockParser.ExtractExtendedStats(pcFiles[0].Content);
        Assert.AreEqual(15, pcExt.ArmorClass);
        Assert.AreEqual(32, pcExt.HitPoints);
    }

    [TestMethod]
    public void InsertOrReplaceStatblock_ReplacesPlaceholderOrExistingAndRoundTrips()
    {
        var initialNpc = CampaignEntityFileBuilder.BuildNpcFiles("NPCs", "Vesper", isNamedNpc: true)[0].Content;
        var initialStatblock = new StatblockDefinition
        {
            CreatureType = "Medium humanoid",
            ArmorClass = "14",
            HitPoints = "27",
            Speed = "30 ft.",
            Strength = 14,
            Dexterity = 12,
            Constitution = 13,
            Intelligence = 10,
            Wisdom = 11,
            Charisma = 9,
            SavingThrows = "Str +4, Con +3",
            Skills = "Athletics +4",
            Senses = "Passive Perception 10",
            Languages = "Common",
            Immunities = "Poison",
            Challenge = "1 (200 XP)",
            Traits = "Brave: Advantage tegen frightened.",
            Actions = "Longsword: Melee Weapon Attack: +4 to hit, reach 5 ft., one target. Hit: 1d8 + 2 slashing damage.",
            Reactions = "Parry: +2 AC tegen één melee aanval."
        };

        var withStatblock = CampaignEntityFileBuilder.InsertOrReplaceStatblock(initialNpc, initialStatblock);
        Assert.IsFalse(withStatblock.Contains("## Vaardigheden / Stat block", StringComparison.Ordinal));
        StringAssert.Contains(withStatblock, "## Statblock (5e)");

        var parsed = CampaignEntityFileBuilder.ParseStatblock(withStatblock);
        Assert.AreEqual("Medium humanoid", parsed.CreatureType);
        Assert.AreEqual("14", parsed.ArmorClass);
        Assert.AreEqual("27", parsed.HitPoints);
        Assert.AreEqual("30 ft", parsed.Speed);
        Assert.AreEqual(14, parsed.Strength);
        Assert.AreEqual(12, parsed.Dexterity);
        Assert.AreEqual(13, parsed.Constitution);
        Assert.AreEqual(10, parsed.Intelligence);
        Assert.AreEqual(11, parsed.Wisdom);
        Assert.AreEqual(9, parsed.Charisma);
        Assert.AreEqual("Str +4, Con +3", parsed.SavingThrows);
        Assert.AreEqual("Athletics +4", parsed.Skills);
        Assert.AreEqual("Common", parsed.Languages);
        Assert.AreEqual("Poison", parsed.Immunities);
        Assert.AreEqual("1 (200 XP)", parsed.Challenge);
        StringAssert.Contains(parsed.Traits, "Brave:");
        StringAssert.Contains(parsed.Actions, "Longsword:");
        StringAssert.Contains(parsed.Reactions, "Parry:");

        // Updating an existing statblock preserves any section after it
        var docWithTrailingSection = withStatblock + "\n## Notities\nBelangrijke info\n";
        parsed.ArmorClass = "16";
        var updated = CampaignEntityFileBuilder.InsertOrReplaceStatblock(docWithTrailingSection, parsed);
        StringAssert.Contains(updated, "- **Armor Class:** 16");
        StringAssert.Contains(updated, "## Notities\nBelangrijke info");
        Assert.AreEqual(1, updated.Split("## Statblock (5e)").Length - 1);
    }

    private sealed class InMemoryStore(Dictionary<string, string> files) : ICampaignContentStore
    {
        public Task<IReadOnlyList<string>> ListFilesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<string>>(files.Keys.ToList());

        public Task<string> ReadTextAsync(string relativePath, CancellationToken cancellationToken = default) =>
            Task.FromResult(files[relativePath]);

        public Task<bool> ExistsAsync(string relativePath, CancellationToken cancellationToken = default) =>
            Task.FromResult(files.ContainsKey(relativePath));

        public Task AppendTextAsync(string relativePath, string content, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task WriteTextAsync(string relativePath, string content, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
