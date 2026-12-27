using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RandomForestGame.Scripts.QuestCore
{

    // Task driven npc disposition change 

    public enum TriggerType
    {
        Dialogue=0,
        Item=1,
        Task=2,
        Quest=3
    }

    public struct DispositionEvent()
    {
        public bool DTrigger { get; set; } = false; // is triggered by this task?
        public TriggerType Type { get; set; }
        public string NpcName { get; set; } = default(string); // name of npc

        public SByte DChange { get; set; } = 0; // amt of disposition to change
    };

    public record class Task{

        public string Title { get; set; } 
        public TaskType Type { get; set; }
        public bool Finished { get; set; } = false;
        public string ItemName { get; set; }
        public string EntityName { get; set; }
        public int Amount { get; set; } = 0;
        public bool HasDependency { get; set; }
        public string DependencyName { get; set; }

        public Task Dependency { get; set; } = null;

        public bool Optional { get; set; } = false;  // Future use

        public int DualID { get; set; }

        public DispositionEvent Event { get; set; } = default(DispositionEvent);


        public Task(string title,TaskType type)
        {
            Title = title;
            Type = type;
        }


    }
}
