using System.Text;
using System.Text.RegularExpressions;

namespace DhrMaes.WanderingWyvern.Core.Services;

public sealed record GeneratedEntityFile(string RelativePath, string Content);

public sealed class StatblockDefinition
{
    public string CreatureType { get; set; } = "Medium humanoid";
    public string ArmorClass { get; set; } = "10";
    public string HitPoints { get; set; } = "10";
    public string Speed { get; set; } = "30 ft.";
    public int Strength { get; set; } = 10;
    public int Dexterity { get; set; } = 10;
    public int Constitution { get; set; } = 10;
    public int Intelligence { get; set; } = 10;
    public int Wisdom { get; set; } = 10;
    public int Charisma { get; set; } = 10;
    public string SavingThrows { get; set; } = "";
    public string Skills { get; set; } = "";
    public string Senses { get; set; } = "Passive Perception 10";
    public string Languages { get; set; } = "";
    public string Immunities { get; set; } = "";
    public string Challenge { get; set; } = "";
    public string Traits { get; set; } = "";
    public string Actions { get; set; } = "";
    public string Reactions { get; set; } = "";
}

/// <summary>
/// Builds campaign-relative file paths and initial Markdown contents for newly created entities.
/// </summary>
public static class CampaignEntityFileBuilder
{
    private static readonly Regex AbilityTableRowRegex = new(
        @"\|\s*(?<str>\d+)(?:\s*\([^)]*\))?\s*\|\s*(?<dex>\d+)(?:\s*\([^)]*\))?\s*\|\s*(?<con>\d+)(?:\s*\([^)]*\))?\s*\|\s*(?<int>\d+)(?:\s*\([^)]*\))?\s*\|\s*(?<wis>\d+)(?:\s*\([^)]*\))?\s*\|\s*(?<cha>\d+)(?:\s*\([^)]*\))?\s*\|",
        RegexOptions.Compiled);

    private static readonly Regex StatblockHeadingRegex = new(
        @"^##\s+(?:Statblock(?:\s*\([^)]*\))?|Vaardigheden\s*/\s*Stat\s*block)\s*$",
        RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex NextH2HeadingRegex = new(
        @"^##\s+",
        RegexOptions.Multiline | RegexOptions.Compiled);

    public static string CreateSlug(string title)
    {
        return title.Trim()
            .ToLowerInvariant()
            .Replace(" ", "-")
            .Replace("/", "-")
            .Replace("\\", "-")
            .Replace("'", "")
            .Replace("\"", "")
            .Replace(":", "")
            .Replace("?", "")
            .Replace("!", "");
    }

    public static string FormatAbilityModifier(int score)
    {
        var mod = (int)Math.Floor((score - 10) / 2.0);
        return mod >= 0 ? $"+{mod}" : mod.ToString();
    }

    public static string FormatAbilityScore(int score) => $"{score} ({FormatAbilityModifier(score)})";

    public static IReadOnlyList<GeneratedEntityFile> BuildNpcFiles(
        string folderName,
        string title,
        bool isNamedNpc,
        string? npcClass = null,
        string? npcJob = null,
        string? npcRace = null,
        string? npcFaction = null,
        StatblockDefinition? statblock = null)
    {
        var trimmedTitle = title.Trim();
        var slug = CreateSlug(trimmedTitle);
        var folder = $"{folderName.TrimEnd('/')}/{slug}";
        var classText = string.IsNullOrWhiteSpace(npcClass) ? "N/A" : npcClass;
        var jobText = string.IsNullOrWhiteSpace(npcJob) ? "N/A" : npcJob;

        var content = $"# {trimmedTitle}\n\n";
        content += $"**Type NPC:** {(isNamedNpc ? "Named" : "Archetype")}\n";
        content += $"Basis: {classText}, {jobText}\n";
        if (!string.IsNullOrWhiteSpace(npcRace)) content += $"Ras: {npcRace}\n";
        if (!string.IsNullOrWhiteSpace(npcFaction)) content += $"Factie: {npcFaction}\n";
        content += "\n## Uiterlijk\n\n";
        content += "## Persoonlijkheid\n\n";
        content += "## Achtergrond\n\n";
        content += "## Geheimen\n\n";

        if (statblock is not null)
        {
            content += BuildStatblockMarkdown(statblock) + "\n";
        }
        else
        {
            content += "## Vaardigheden / Stat block\n\n";
        }

        var files = new List<GeneratedEntityFile>
        {
            new($"{folder}/{slug}.md", content)
        };

        if (isNamedNpc)
        {
            files.Add(new($"{folder}/logboek.md", $"# Logboek: {trimmedTitle}\n\n- \n"));
        }

        var raceLine = string.IsNullOrWhiteSpace(npcRace) ? "" : $"Race/Species: {npcRace}\n";
        var imagePromptContent = $@"# Image Generation Prompt

Aspect ratio: 3:4

Description: 
A high fantasy portrait of {trimmedTitle}.
Class / Social Standing: {classText}
Profession/Title: {jobText}
{raceLine}
Nameplate: The image should prominently feature a fantasy nameplate at the bottom with the text ""{trimmedTitle}"".";

        files.Add(new($"{folder}/{slug}.image-prompt.md", imagePromptContent));
        return files;
    }

    public static IReadOnlyList<GeneratedEntityFile> BuildPcFiles(
        string folderName,
        string title,
        string? playerName = null,
        string? pcRace = null,
        string? pcClass = null,
        string? pcSubclass = null,
        string? pcLevel = null,
        StatblockDefinition? statblock = null)
    {
        var trimmedTitle = title.Trim();
        var slug = CreateSlug(trimmedTitle);
        var folder = $"{folderName.TrimEnd('/')}/{slug}";

        var content = $"# {trimmedTitle}\n\n";
        content += $"Speler: {(string.IsNullOrWhiteSpace(playerName) ? "N/A" : playerName)}\n";
        content += $"Race: {(string.IsNullOrWhiteSpace(pcRace) ? "N/A" : pcRace)}\n";
        content += $"Class: {(string.IsNullOrWhiteSpace(pcClass) ? "N/A" : pcClass)}{(string.IsNullOrWhiteSpace(pcSubclass) ? "" : $" ({pcSubclass})")}\n";
        if (!string.IsNullOrWhiteSpace(pcLevel)) content += $"Level: {pcLevel}\n";
        content += "\n## Uiterlijk\n\n";
        content += "## Persoonlijkheid\n\n";
        content += "## Achtergrond / Backstory\n\n";
        content += "## Doelen\n\n";

        if (statblock is not null)
        {
            content += BuildStatblockMarkdown(statblock) + "\n";
        }

        return [new GeneratedEntityFile($"{folder}/{slug}.md", content)];
    }

    public static string BuildStatblockMarkdown(StatblockDefinition statblock)
    {
        var sb = new StringBuilder();
        sb.AppendLine("## Statblock (5e)");
        sb.AppendLine();

        var creatureType = string.IsNullOrWhiteSpace(statblock.CreatureType) ? "Medium humanoid" : statblock.CreatureType.Trim();
        var ac = string.IsNullOrWhiteSpace(statblock.ArmorClass) ? "10" : statblock.ArmorClass.Trim();
        var hp = string.IsNullOrWhiteSpace(statblock.HitPoints) ? "10" : statblock.HitPoints.Trim();
        var speed = string.IsNullOrWhiteSpace(statblock.Speed) ? "30 ft." : statblock.Speed.Trim();

        sb.AppendLine($"- **Grootte/Type:** {creatureType}");
        sb.AppendLine($"- **Armor Class:** {ac}");
        sb.AppendLine($"- **Hit Points:** {hp}");
        sb.AppendLine($"- **Speed:** {speed}");

        if (!string.IsNullOrWhiteSpace(statblock.SavingThrows))
            sb.AppendLine($"- **Saving Throws:** {statblock.SavingThrows.Trim()}");
        if (!string.IsNullOrWhiteSpace(statblock.Skills))
            sb.AppendLine($"- **Skills:** {statblock.Skills.Trim()}");
        if (!string.IsNullOrWhiteSpace(statblock.Immunities))
            sb.AppendLine($"- **Damage Immunities:** {statblock.Immunities.Trim()}");
        if (!string.IsNullOrWhiteSpace(statblock.Senses))
            sb.AppendLine($"- **Senses:** {statblock.Senses.Trim()}");
        if (!string.IsNullOrWhiteSpace(statblock.Languages))
            sb.AppendLine($"- **Languages:** {statblock.Languages.Trim()}");
        if (!string.IsNullOrWhiteSpace(statblock.Challenge))
            sb.AppendLine($"- **Challenge:** {statblock.Challenge.Trim()}");

        sb.AppendLine();
        sb.AppendLine("| STR | DEX | CON | INT | WIS | CHA |");
        sb.AppendLine("|:---:|:---:|:---:|:---:|:---:|:---:|");
        sb.AppendLine($"| {FormatAbilityScore(statblock.Strength)} | {FormatAbilityScore(statblock.Dexterity)} | {FormatAbilityScore(statblock.Constitution)} | {FormatAbilityScore(statblock.Intelligence)} | {FormatAbilityScore(statblock.Wisdom)} | {FormatAbilityScore(statblock.Charisma)} |");

        sb.AppendLine();
        sb.AppendLine("### Eigenschappen");
        AppendFormattedBullets(sb, statblock.Traits);

        sb.AppendLine();
        sb.AppendLine("### Acties");
        AppendFormattedBullets(sb, statblock.Actions);

        if (!string.IsNullOrWhiteSpace(statblock.Reactions))
        {
            sb.AppendLine();
            sb.AppendLine("### Reacties");
            AppendFormattedBullets(sb, statblock.Reactions);
        }

        return sb.ToString().TrimEnd();
    }

    public static string InsertOrReplaceStatblock(string existingMarkdown, StatblockDefinition statblock)
    {
        var statblockBlock = BuildStatblockMarkdown(statblock);
        if (string.IsNullOrWhiteSpace(existingMarkdown))
        {
            return statblockBlock + "\n";
        }

        var headingMatch = StatblockHeadingRegex.Match(existingMarkdown);
        if (!headingMatch.Success)
        {
            return existingMarkdown.TrimEnd() + "\n\n" + statblockBlock + "\n";
        }

        var sectionStart = headingMatch.Index;
        var afterHeading = sectionStart + headingMatch.Length;
        var nextH2 = NextH2HeadingRegex.Match(existingMarkdown, afterHeading);
        var sectionEnd = nextH2.Success ? nextH2.Index : existingMarkdown.Length;

        var prefix = existingMarkdown[..sectionStart].TrimEnd();
        var suffix = existingMarkdown[sectionEnd..].TrimStart();

        var result = string.IsNullOrEmpty(prefix)
            ? statblockBlock
            : prefix + "\n\n" + statblockBlock;

        if (!string.IsNullOrEmpty(suffix))
        {
            result += "\n\n" + suffix;
        }

        return result.TrimEnd() + "\n";
    }

    public static StatblockDefinition ParseStatblock(string? markdown)
    {
        var def = new StatblockDefinition();
        if (string.IsNullOrWhiteSpace(markdown))
        {
            return def;
        }

        var ext = CombatStatblockParser.ExtractExtendedStats(markdown);
        var acRaw = ExtractBulletField(markdown, "Armor Class", "AC", "Pantserklasse");
        var hpRaw = ExtractBulletField(markdown, "Hit Points", "HP", "Levenspunten");

        def.ArmorClass = !string.IsNullOrWhiteSpace(acRaw) ? acRaw : ext.ArmorClass.ToString();
        def.HitPoints = !string.IsNullOrWhiteSpace(hpRaw) ? hpRaw : ext.HitPoints.ToString();
        def.Speed = !string.IsNullOrWhiteSpace(ext.Speed) ? ext.Speed : "30 ft.";
        if (!string.IsNullOrWhiteSpace(ext.CreatureType)) def.CreatureType = ext.CreatureType;
        if (!string.IsNullOrWhiteSpace(ext.Senses)) def.Senses = ext.Senses;
        if (!string.IsNullOrWhiteSpace(ext.Immunities)) def.Immunities = ext.Immunities;

        def.SavingThrows = ExtractBulletField(markdown, "Saving Throws") ?? "";
        def.Skills = ExtractBulletField(markdown, "Skills") ?? "";
        def.Languages = ExtractBulletField(markdown, "Languages") ?? "";
        def.Challenge = ExtractBulletField(markdown, "Challenge", "CR") ?? "";

        var tableMatch = AbilityTableRowRegex.Match(markdown);
        if (tableMatch.Success)
        {
            if (int.TryParse(tableMatch.Groups["str"].Value, out var str)) def.Strength = str;
            if (int.TryParse(tableMatch.Groups["dex"].Value, out var dex)) def.Dexterity = dex;
            if (int.TryParse(tableMatch.Groups["con"].Value, out var con)) def.Constitution = con;
            if (int.TryParse(tableMatch.Groups["int"].Value, out var intl)) def.Intelligence = intl;
            if (int.TryParse(tableMatch.Groups["wis"].Value, out var wis)) def.Wisdom = wis;
            if (int.TryParse(tableMatch.Groups["cha"].Value, out var cha)) def.Charisma = cha;
        }

        var actions = CombatStatblockParser.ExtractActions(markdown);
        var traits = actions.Where(a => a.Type == "Eigenschap").Select(a => $"{a.Name}: {a.Description}");
        var actList = actions.Where(a => a.Type is "Actie" or "Bonus Actie" or "Spreuken" or "Legendarisch")
            .Select(a => $"{a.Name}: {a.Description}");
        var reactions = actions.Where(a => a.Type == "Reactie").Select(a => $"{a.Name}: {a.Description}");

        def.Traits = string.Join("\n", traits);
        def.Actions = string.Join("\n", actList);
        def.Reactions = string.Join("\n", reactions);

        return def;
    }

    private static string? ExtractBulletField(string markdown, params string[] fieldNames)
    {
        var escaped = string.Join("|", fieldNames.Select(Regex.Escape));
        var match = Regex.Match(
            markdown,
            $@"^[ \t]*(?:[-*]\s+)?(?:\*\*|__)?(?:{escaped})[:.]?(?:\*\*|__)?[:\s]+(?<val>[^\r\n|]+)",
            RegexOptions.Multiline | RegexOptions.IgnoreCase);

        return match.Success ? match.Groups["val"].Value.Trim() : null;
    }

    private static void AppendFormattedBullets(StringBuilder sb, string? rawLines)
    {
        if (string.IsNullOrWhiteSpace(rawLines))
            return;

        foreach (var rawLine in rawLines.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.Trim();
            if (string.IsNullOrWhiteSpace(line))
                continue;

            if (line.StartsWith("- **", StringComparison.Ordinal) || line.StartsWith("* **", StringComparison.Ordinal))
            {
                sb.AppendLine(line);
                continue;
            }

            line = line.TrimStart('-', '*', ' ');
            var colonIndex = line.IndexOf(':');
            if (colonIndex > 0 && colonIndex < line.Length - 1)
            {
                var name = line[..colonIndex].Trim().Trim('*');
                var body = line[(colonIndex + 1)..].Trim();
                sb.AppendLine($"- **{name}:** {body}");
            }
            else
            {
                sb.AppendLine($"- {line}");
            }
        }
    }
}
