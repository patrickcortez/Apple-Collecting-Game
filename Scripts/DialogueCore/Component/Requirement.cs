using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RandomForestGame.Scripts.DialogueCore.Component
{
    public enum RequirementType
    {
        Quest=0,
        Task=1
    }
    public struct Requirement
    {
        public  bool Required { get; set; }

        public string Title { get; set; }
        public RequirementType Type { get; set; }

    }
}
