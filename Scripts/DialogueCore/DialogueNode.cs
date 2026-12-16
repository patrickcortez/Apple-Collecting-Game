using Godot;
using RandomForestGame.Scripts.DialogueCore.Component;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RandomForestGame.Scripts.DialogueCore
{
    // For each dialogue
    public class DialogueNode
    {
        public string Name { get; set; }

        public string[] Lines { get; set; }
        public string[] Responses { get; set; }

        public bool GiveQuest { get; set; } = false;

        // if dialogue node has a requirement before being visible
        public Requirement Dependency { get; } = default(Requirement); // Requirement{ Required (boolean),Title }

        // if dialogue node triggers a change in overall dialogue
        public DialogueChange ChangeNode { get; } = default(DialogueChange); // For changing NPC dialogues based on response or Quest Finished

    }
}
