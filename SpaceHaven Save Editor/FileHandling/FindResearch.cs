using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Xml;
using SpaceHaven_Save_Editor.Data;
using SpaceHaven_Save_Editor.References;

namespace SpaceHaven_Save_Editor.FileHandling
{
    public static class FindResearch
    {
        public static ObservableCollection<ResearchItem> ReadResearchItems(XmlNode researchRootNode)
        {
            var researchNodes = researchRootNode.SelectNodes(".//l[@techId]");
            var researchItems = new ObservableCollection<ResearchItem>();
            if (researchNodes == null) return researchItems;

            foreach (XmlNode researchNode in researchNodes)
            {
                // Use the first stage that has a blocksDone node (stage 1 for most techs).
                var blocksNode = researchNode.SelectSingleNode(".//blocksDone");
                if (blocksNode == null)
                    continue;

                if (!int.TryParse(Utilities.GetAttributeValue(researchNode, "techId"), out var idResult)
                    || !int.TryParse(Utilities.GetAttributeValue(blocksNode, "level1"), out var level1Result)
                    || !int.TryParse(Utilities.GetAttributeValue(blocksNode, "level2"), out var level2Result)
                    || !int.TryParse(Utilities.GetAttributeValue(blocksNode, "level3"), out var level3Result))
                    continue;

                researchItems.Add(new ResearchItem(idResult, level1Result, level2Result, level3Result)
                {
                    ResearchXmlNode = researchNode
                });
            }

            return researchItems;
        }

        /// <summary>
        ///     Writes research progress back to the save. Values are clamped to the lab points a stage
        ///     requires; a stage is marked done once all three levels are complete.
        /// </summary>
        public static void WriteResearchItems(ObservableCollection<ResearchItem> researchItems)
        {
            foreach (var item in researchItems)
            {
                if (item.ResearchXmlNode == null) continue;

                IdCollection.ResearchStageCosts.TryGetValue(item.ResearchItemId, out var costs);
                var stageNodes = item.ResearchXmlNode.SelectNodes(".//stageStates/l[@stage]");
                if (stageNodes == null) continue;

                var index = 0;
                foreach (XmlNode stageNode in stageNodes)
                {
                    var blocksNode = stageNode.SelectSingleNode("blocksDone");
                    if (blocksNode == null)
                    {
                        index++;
                        continue;
                    }

                    var cost = costs != null && index < costs.Length ? costs[index] : null;
                    var values = new[] {item.Basic, item.Intermediate, item.Advanced};

                    for (var i = 0; i < 3; i++)
                    {
                        var value = Math.Max(0, values[i]);
                        if (cost != null) value = Math.Min(value, cost[i]);
                        blocksNode.Attributes![$"level{i + 1}"]!.Value = value.ToString();
                    }

                    var done = cost != null && Enumerable.Range(0, 3).All(i => values[i] >= cost[i]);
                    stageNode.Attributes!["done"]!.Value = done ? "true" : "false";
                    index++;
                }
            }
        }
    }
}