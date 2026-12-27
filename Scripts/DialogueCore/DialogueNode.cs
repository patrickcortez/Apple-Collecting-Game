using Godot;
using RandomForestGame.Scripts.DialogueCore.Component;
using RandomForestGame.Scripts.QuestCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RandomForestGame.Scripts.DialogueCore
{
    // For each dialogue nods/branch
    public class DialogueNode
    {
        public string Name { get; set; }

        public string[] Lines { get; set; }
        public string[] Responses { get; set; }

        public bool GiveQuest { get; set; } = false;

        // if dialogue node has a requirement before being visible
        public Requirement Dependency { get; set; }  // Requirement{ Required (boolean),Title }

        public DispositionEvent Event { get; set; } // character Disposition change, via dialogues

    }
}
