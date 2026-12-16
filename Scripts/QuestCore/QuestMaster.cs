using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace RandomForestGame.Scripts.QuestCore
{
    internal static class QuestMaster
    {
        public static Quest GetQuest(string QuestFile)
        {
            try
            {
                
                string Content = "";

                using(FileAccess access = FileAccess.Open(QuestFile, FileAccess.ModeFlags.Read))
                {
                    Content = access.GetAsText();
                }

                return JsonSerializer.Deserialize<Quest>(Content);
            }catch(JsonException ex)
            {
                GD.PrintErr("Quest path:",QuestFile," Failed to parse quest : ",ex);
                return new Quest() { Name="Failed JSON Parsing", Tasks = [ new("Fix Issue to proceed!",TaskType.Bug) ] };
            }
        }
    }
}
