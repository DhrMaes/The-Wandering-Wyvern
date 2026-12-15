using DhrMaes.WanderingWyvern.Core.Models;
using DhrMaes.WanderingWyvern.Core.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DhrMaes.WanderingWyvern.Web.Tests;

[TestClass]
public sealed class CampaignIndexTests
{
    [TestMethod]
    public void CampaignTitle_UsesReadmeTitle_WhenReadmeIsPresent()
    {
        var readme = new CampaignDocument
        {
            RelativePath = "README.md",
            Title = "The Lost Crown of Neverwinter",
            HasExplicitTitle = true,
            FileName = "README"
        };

        var index = new CampaignIndex
        {
            Sessions = [],
            Npcs = [],
            Locations = [],
            Lore = [],
            Pcs = [],
            Items = [],
            Handouts = [],
            DocumentsByPath = new Dictionary<string, CampaignDocument>(StringComparer.OrdinalIgnoreCase)
            {
                ["README.md"] = readme
            }
        };

        Assert.AreEqual("The Lost Crown of Neverwinter", index.CampaignTitle);
        Assert.AreEqual(0, index.TotalEntityCount);
        Assert.IsNotNull(index.Readme);
        Assert.AreEqual("README.md", index.Readme.RelativePath);
    }

    [TestMethod]
    public void CampaignTitle_FallsBackToDefault_WhenReadmeIsNull()
    {
        var index = new CampaignIndex
        {
            Sessions = [],
            Npcs = [],
            Locations = [],
            Lore = [],
            Pcs = [],
            Items = [],
            Handouts = [],
            DocumentsByPath = new Dictionary<string, CampaignDocument>(StringComparer.OrdinalIgnoreCase)
        };

        Assert.AreEqual("The Wandering Wyvern", index.CampaignTitle);
        Assert.AreEqual(0, index.TotalEntityCount);
        Assert.IsNull(index.Readme);
    }

    [TestMethod]
    public void TotalEntityCount_SumsAllEntityCategories()
    {
        var dummyDocument = new CampaignDocument
        {
            RelativePath = "NPCs/alron/alron.md",
            Title = "Alron",
            HasExplicitTitle = true,
            FileName = "alron"
        };

        var entity = new CampaignEntity
        {
            Type = CampaignEntityType.Npc,
            Slug = "alron",
            Title = "Alron",
            RelativeFolderPath = "NPCs/alron",
            Documents = new Dictionary<string, CampaignDocument> { ["alron.md"] = dummyDocument },
            Images = []
        };

        var index = new CampaignIndex
        {
            Sessions = [],
            Npcs = [entity],
            Locations = [],
            Lore = [],
            Pcs = [],
            Items = [],
            Handouts = [],
            DocumentsByPath = new Dictionary<string, CampaignDocument>(StringComparer.OrdinalIgnoreCase)
            {
                ["NPCs/alron/alron.md"] = dummyDocument
            }
        };

        Assert.AreEqual(1, index.TotalEntityCount);
    }

    [TestMethod]
    public void CampaignEntity_CharacterPropertiesAndStandeeDetection_WorkCorrectly()
    {
        var dummyDoc = new CampaignDocument
        {
            RelativePath = "NPCs/robert/robert.md",
            Title = "Robert",
            HasExplicitTitle = true,
            FileName = "robert"
        };

        var logboekDoc = new CampaignDocument
        {
            RelativePath = "NPCs/robert/logboek.md",
            Title = "Logboek",
            HasExplicitTitle = true,
            FileName = "logboek"
        };

        var entity = new CampaignEntity
        {
            Type = CampaignEntityType.Npc,
            Slug = "robert",
            Title = "Robert",
            RelativeFolderPath = "NPCs/robert",
            Documents = new Dictionary<string, CampaignDocument>
            {
                ["robert"] = dummyDoc,
                ["logboek"] = logboekDoc
            },
            Images = ["NPCs/robert/robert.png", "NPCs/robert/robert-standee.png"],
            OtherFiles = ["NPCs/robert/robert-standee.pdf"]
        };

        Assert.IsTrue(entity.IsCharacter);
        Assert.AreEqual("NPCs/robert/robert.png", entity.PortraitImage);
        Assert.AreEqual(1, entity.StandeeImages.Count);
        Assert.AreEqual("NPCs/robert/robert-standee.png", entity.StandeeImages[0]);
        Assert.AreEqual(1, entity.OtherFiles.Count);
        Assert.AreEqual("NPCs/robert/robert-standee.pdf", entity.OtherFiles[0]);
        Assert.AreEqual(2, entity.Documents.Count);
    }

    [TestMethod]
    public async Task BuildAsync_ScansStatusEffectsFolderAndResolvesReferences()
    {
        var store = new InMemoryStore(new Dictionary<string, string>
        {
            ["StatusEffects/drakenkoorts/drakenkoorts.md"] = "# Drakenkoorts\n\n**Type Status:** Disease\n",
            ["StatusEffects/schaduwblinde.md"] = "# Schaduwblinde\n\n**Type Status:** Condition\n"
        });

        var builder = new CampaignIndexBuilder();
        var index = await builder.BuildAsync(store);

        Assert.AreEqual(2, index.StatusEffects.Count);
        Assert.AreEqual(2, index.TotalEntityCount);
        Assert.IsTrue(index.StatusEffects.All(e => e.Type == CampaignEntityType.StatusEffect));
        Assert.AreEqual("Drakenkoorts", index.StatusEffects[0].Title);
        Assert.AreEqual("Schaduwblinde", index.StatusEffects[1].Title);
        Assert.AreEqual(
            "StatusEffects/drakenkoorts/drakenkoorts.md",
            index.FindDocumentReference("StatusEffects/drakenkoorts")?.RelativePath);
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
