using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RandomForestGame.Scripts.QuestCore
{
    public record class Task{

        public string Title { get; set; } 
        public TaskType Type { get; set; }
        public bool Finished { get; set; }
        public string ItemName { get; set; }
        public string EntityName { get; set; }
        public int Amount { get; set; } = 0;
        public bool HasDependency { get; set; }
        public string DependencyName { get; set; }

        public Task Dependency { get; set; } = null;


        public Task(string title,TaskType type)
        {
            Title = title;
            Type = type;
        }


    }
}
